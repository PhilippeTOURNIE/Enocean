using Enocean.Core.Constants;
using Enocean.Core.Packets;
using Microsoft.Extensions.Logging;
using System.Reflection;

namespace Enocean.Test
{
    /// <summary>
    /// Freezes the log of the frame splitting. The logger of <see cref="Packet"/> is static: the class runs alone
    /// and puts the previous logger back. The steps after a wrong header CRC were changed on purpose by BUG-202612231624.
    /// </summary>
    [TestClass]
    [TestCategory("PERF-202612231506")]
    [DoNotParallelize]
    public class ParseLogCharacterizationTest
    {
        private const string HeaderError = "Header CRC error!";
        private const string DataError = "Data CRC error!";
        private static readonly FieldInfo LoggerField =
            typeof(Packet).GetField("logger", BindingFlags.NonPublic | BindingFlags.Static)!;

        private readonly RecordingLogger _log = new(LogLevel.Trace);
        private ILogger? _previous;

        [TestInitialize]
        public void PlugTheLogger()
        {
            _previous = (ILogger?)LoggerField.GetValue(null);
            Packet.SetLogger(_log);
        }

        [TestCleanup]
        public void RestoreTheLogger() => Packet.SetLogger(_previous);

        [TestMethod, TestCategory("AC13")]
        [DataRow(new byte[0], DisplayName = "empty buffer")]
        [DataRow(new byte[] { 0x00, 0x54, 0x56 }, DisplayName = "noise")]
        public void ParseMsg_NoSyncByte_WritesNothing(byte[] noise)
        {
            // Act
            Packet.ParseMsg(noise.ToList());

            // Assert
            Assert.IsEmpty(_log.Entries);
        }

        [TestMethod, TestCategory("AC13")]
        public void ParseMsg_ValidFrameAfterNoise_WritesTheWholeBufferInHexadecimal()
        {
            // Arrange
            byte[] buffer = [.. Esp3.Noise, .. Esp3.RadioFrame(), 0x11, 0x22];

            // Act
            Packet.ParseMsg(buffer.ToList());

            // Assert
            AssertLog(Dump(buffer));
        }

        [TestMethod, TestCategory("AC13")]
        [DataRow(1)]
        [DataRow(3)]
        [DataRow(4)]
        [DataRow(23)]
        public void ParseMsg_IncompleteFrame_WritesTheHexadecimalDumpOnly(int received)
        {
            // Arrange
            byte[] buffer = [.. Esp3.Noise, .. Esp3.RadioFrame()[..received]];

            // Act
            Packet.ParseMsg(buffer.ToList());

            // Assert
            AssertLog(Dump(buffer));
        }

        [TestMethod, TestCategory("AC13")]
        [DataRow(new int[] { 5 }, HeaderError, DisplayName = "header CRC")]
        [DataRow(new int[] { 23 }, DataError, DisplayName = "data CRC")]
        [DataRow(new int[] { 5, 23 }, HeaderError, DisplayName = "both, header first")]
        public void ParseMsg_CrcError_WritesTheDumpThenOneError(int[] corrupted, string message)
        {
            // Arrange
            byte[] buffer = [.. Esp3.Noise, .. corrupted.Aggregate(Esp3.RadioFrame(), Esp3.Corrupt)];

            // Act
            Packet.ParseMsg(buffer.ToList());

            // Assert
            AssertLog(Dump(buffer), (LogLevel.Error, message));
        }

        [TestMethod, TestCategory("AC13")]
        [DataRow(PACKET.RESPONSE, 0, 7, DisplayName = "empty response")]
        [DataRow(PACKET.EVENT, 0, 0, DisplayName = "empty event")]
        [DataRow(PACKET.RADIO_ERP1, 6, 7, DisplayName = "short radio frame")]
        public void ParseMsg_TooShortFrame_WritesTheDumpThenTheStructuredError(PACKET type, int length, int optionalLength)
        {
            // Arrange
            var buffer = Esp3.Frame(type, Esp3.Payload(0xA5, length), Esp3.RadioOptional[..optionalLength]);

            // Act
            Packet.ParseMsg(buffer.ToList());

            // Assert
            AssertLog(Dump(buffer), (LogLevel.Error,
                $"Frame too short, rejected: packet type {type}, data length {length}, optional length {optionalLength}"));
            CollectionAssert.AreEqual(
                new[]
                {
                    KeyValuePair.Create("PacketType", (object?)type),
                    KeyValuePair.Create("DataLength", (object?)length),
                    KeyValuePair.Create("OptionalLength", (object?)optionalLength),
                    KeyValuePair.Create("{OriginalFormat}",
                        (object?)"Frame too short, rejected: packet type {PacketType}, data length {DataLength}, optional length {OptionalLength}")
                },
                _log.States[1]);
        }

        [TestMethod, TestCategory("AC13")]
        public void ParseMsg_TooShortFrameWithWrongDataCrc_WritesTheCrcErrorOnly()
        {
            // Arrange
            var buffer = Esp3.Corrupt(Esp3.Frame(PACKET.RESPONSE, [], [0x01]), 6);

            // Act
            Packet.ParseMsg(buffer.ToList());

            // Assert
            AssertLog(Dump(buffer), (LogLevel.Error, DataError));
        }

        [TestMethod, TestCategory("AC13")]
        public void Parse_SeveralFrames_WritesOneDumpOfTheRemainingBufferPerAttempt()
        {
            // Arrange: each step of the splitting starts at one of these parts, or after a rejected sync byte.
            var wrongHeader = Esp3.Corrupt(Esp3.RadioFrame(), 5);
            var secondSync = Array.LastIndexOf(wrongHeader, (byte)0x55);
            byte[][] parts =
            [
                [.. Esp3.Noise, .. Esp3.RadioFrame()],
                [.. Esp3.Noise, .. wrongHeader],
                Esp3.Frame(PACKET.COMMON_COMMAND, [0x08]),
                Esp3.Corrupt(Esp3.RadioFrame(), 23),
                [.. Esp3.Noise, .. Esp3.RadioFrame()[..12]]
            ];
            string Remaining(int step) => Esp3.Hex(parts.Skip(step).SelectMany(part => part));
            var com = new CommunicatorForTest(_ => { });
            com.Buffer.AddRange(parts.SelectMany(part => part));

            // Act
            com.Parse();

            // Assert
            AssertLog(
                (LogLevel.Information, Remaining(0)),
                (LogLevel.Information, Remaining(1)),
                (LogLevel.Error, HeaderError),
                (LogLevel.Information, $"{Esp3.Hex(wrongHeader[1..])}:{Remaining(2)}"),
                (LogLevel.Error, HeaderError),
                (LogLevel.Information, $"{Esp3.Hex(wrongHeader[(secondSync + 1)..])}:{Remaining(2)}"),
                (LogLevel.Information, Remaining(3)),
                (LogLevel.Error, DataError),
                (LogLevel.Information, Remaining(4)));
        }

        [TestMethod, TestCategory("AC13")]
        public void Parse_NoiseAfterTheLastFrame_WritesNoDumpForIt()
        {
            // Arrange
            byte[] buffer = [.. Esp3.RadioFrame(), .. Esp3.Noise];
            var com = new CommunicatorForTest(_ => { });
            com.Buffer.AddRange(buffer);

            // Act
            com.Parse();

            // Assert
            AssertLog(Dump(buffer));
        }

        [TestMethod, TestCategory("AC13")]
        public void ParseMsg_LoggerFromWarningLevel_StillReceivesTheErrors()
        {
            // Arrange
            var log = new RecordingLogger(LogLevel.Warning);
            Packet.SetLogger(log);

            // Act
            Packet.ParseMsg([.. Esp3.RadioFrame()]);
            Packet.ParseMsg([.. Esp3.Corrupt(Esp3.RadioFrame(), 23)]);

            // Assert
            CollectionAssert.AreEqual(new[] { (LogLevel.Error, DataError) }, log.Entries);
        }

        [TestMethod, TestCategory("AC13")]
        public void ParseMsg_LoggerFromInformationLevel_ReceivesTheDump()
        {
            // Arrange
            var log = new RecordingLogger(LogLevel.Information);
            Packet.SetLogger(log);
            var buffer = Esp3.RadioFrame();

            // Act
            Packet.ParseMsg(buffer.ToList());

            // Assert
            CollectionAssert.AreEqual(new[] { Dump(buffer) }, log.Entries);
        }

        private static (LogLevel, string) Dump(byte[] buffer) => (LogLevel.Information, Esp3.Hex(buffer));

        private void AssertLog(params (LogLevel, string)[] expected) =>
            CollectionAssert.AreEqual(expected, _log.Entries, string.Join(" / ", _log.Entries));

        /// <summary>Keeps what a logger of this minimum level would write.</summary>
        private sealed class RecordingLogger(LogLevel minimum) : ILogger
        {
            public List<(LogLevel, string)> Entries { get; } = [];

            public List<List<KeyValuePair<string, object?>>> States { get; } = [];

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => logLevel >= minimum;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                if (!IsEnabled(logLevel))
                {
                    return;
                }

                Entries.Add((logLevel, formatter(state, exception)));
                States.Add(state is IEnumerable<KeyValuePair<string, object?>> values ? [.. values] : []);
            }
        }
    }
}
