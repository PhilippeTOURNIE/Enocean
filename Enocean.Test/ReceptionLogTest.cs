using Enocean.Core.Communicators;
using Enocean.Core.Packets;
using Microsoft.Extensions.Logging;
using System.Reflection;

namespace Enocean.Test
{
    /// <summary>
    /// Received bytes are written once, when received, however many times the buffer is parsed.
    /// The constructor also plugs the logger into <see cref="Packet"/>, which is static: the previous one is put back.
    /// </summary>
    [TestClass]
    [TestCategory("BUG-202612231624")]
    [DoNotParallelize]
    public class ReceptionLogTest
    {
        private const string HeaderError = "Header CRC error!";
        private static readonly FieldInfo PacketLogger =
            typeof(Packet).GetField("logger", BindingFlags.NonPublic | BindingFlags.Static)!;

        private ILogger? _previous;

        [TestInitialize]
        public void KeepTheLogger() => _previous = (ILogger?)PacketLogger.GetValue(null);

        [TestCleanup]
        public void RestoreTheLogger() => Packet.SetLogger(_previous);

        [TestMethod, Timeout(10_000)]
        public void HandleDataReceived_OnlySyncBytes_LogSizeStaysProportionalToTheBytesReceived()
        {
            // Arrange
            const int count = 4096;
            var log = new CallRecorder(LogLevel.Information);
            var link = new LoggedLink(log);

            // Act
            link.Feed([.. Enumerable.Repeat<byte>(0x55, count)]);

            // Assert: three characters per byte, and at most one error line per byte.
            Assert.IsLessThan(count * (3L + HeaderError.Length), log.Calls.Sum(call => (long)call.Message.Length));
            Assert.AreEqual(1, log.Calls.Count(call => call.Level == LogLevel.Information));
        }

        [TestMethod]
        public void HandleDataReceived_FrameCutInSeveralReceptions_WritesEachByteOnce()
        {
            // Arrange
            var log = new CallRecorder(LogLevel.Information);
            var link = new LoggedLink(log);
            var frame = Esp3.RadioFrame();
            byte[][] parts = [[.. Esp3.Noise, .. frame[..3]], frame[3..10], frame[10..23], frame[23..]];

            // Act
            foreach (var part in parts)
            {
                link.Feed(part);
            }

            // Assert
            Assert.HasCount(1, link.Receive);
            CollectionAssert.AreEqual(parts.Select(Dump).ToList(), log.Calls);
        }

        [TestMethod]
        public void HandleDataReceived_SeveralFrames_WritesTheBytesThenTheErrors()
        {
            // Arrange
            var log = new CallRecorder(LogLevel.Information);
            var link = new LoggedLink(log);
            byte[] bytes = [.. Esp3.RadioFrame(), .. Esp3.Corrupt(Esp3.RadioFrame(), 23), .. Esp3.RadioFrame()];

            // Act
            link.Feed(bytes);

            // Assert
            CollectionAssert.AreEqual(new[] { Dump(bytes), (LogLevel.Error, "Data CRC error!") }, log.Calls);
        }

        [TestMethod]
        public void HandleDataReceived_IncompleteFrameThenSilence_WritesTheWarningThenTheNewBytes()
        {
            // Arrange
            var log = new CallRecorder(LogLevel.Information);
            var link = new LoggedLink(log);
            link.Feed(Esp3.RadioFrame()[..10]);
            log.Calls.Clear();

            // Act
            link.Clock.Advance(TimeSpan.FromMilliseconds(250));
            link.Feed(Esp3.RadioFrame());

            // Assert
            CollectionAssert.AreEqual(
                new[]
                {
                    (LogLevel.Warning, "Incomplete frame discarded: 10 bytes, then 250 ms of silence"),
                    Dump(Esp3.RadioFrame())
                },
                log.Calls);
        }

        [TestMethod]
        public void HandleDataReceived_EmptyRead_WritesNothing()
        {
            // Arrange
            var log = new CallRecorder(LogLevel.Information);
            var link = new LoggedLink(log);
            link.Feed(Esp3.RadioFrame()[..10]);
            log.Calls.Clear();

            // Act
            link.Feed([]);

            // Assert
            Assert.IsEmpty(log.Calls);
        }

        [TestMethod]
        public void HandleDataReceived_InformationLevelDisabled_DoesNotCallTheLogger()
        {
            // Arrange
            var log = new CallRecorder(LogLevel.Warning);
            var link = new LoggedLink(log);

            // Act
            link.Feed(Esp3.RadioFrame());

            // Assert
            Assert.IsEmpty(log.Calls.Where(call => call.Level == LogLevel.Information));
        }

        private static (LogLevel Level, string Message) Dump(byte[] bytes) => (LogLevel.Information, Esp3.Hex(bytes));

        /// <summary>SerialCommunicator without a serial port, on a clock that only moves when told to.</summary>
        private sealed class LoggedLink : SerialCommunicator
        {
            private byte[] _incoming = [];

            public LoggedLink(ILogger logger) : base("SIMULATED", logger: logger) => TimeProvider = Clock;

            public ManualClock Clock { get; } = new();

            public void Feed(byte[] bytes)
            {
                _incoming = bytes;
                HandleDataReceived();
            }

            protected override byte[] ReadAvailable() => _incoming;
        }

        private sealed class ManualClock : TimeProvider
        {
            private long _ticks = 1;

            public override long TimestampFrequency => TimeSpan.TicksPerSecond;

            public override long GetTimestamp() => _ticks;

            public void Advance(TimeSpan duration) => _ticks += duration.Ticks;
        }

        /// <summary>
        /// Keeps every call from Information up, a disabled level included: shows whether the caller checked the level.
        /// The Debug lines describe the packets, not the reception.
        /// </summary>
        private sealed class CallRecorder(LogLevel minimum) : ILogger
        {
            public List<(LogLevel Level, string Message)> Calls { get; } = [];

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => logLevel >= minimum;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                if (logLevel >= LogLevel.Information)
                {
                    Calls.Add((logLevel, formatter(state, exception)));
                }
            }
        }
    }
}
