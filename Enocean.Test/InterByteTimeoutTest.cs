using Enocean.Core.Communicators;
using Enocean.Core.Constants;
using Enocean.Core.Packets;
using Microsoft.Extensions.Logging;

namespace Enocean.Test
{
    /// <summary>
    /// An incomplete frame is abandoned once the link has been silent longer than the ESP3 inter-byte timeout.
    /// Time is simulated: no test waits.
    /// </summary>
    [TestClass]
    [TestCategory("BUG-202612231624")]
    public class InterByteTimeoutTest
    {
        private static readonly TimeSpan JustOver = SerialCommunicator.InterByteTimeout + TimeSpan.FromTicks(1);

        [TestMethod]
        [DynamicData(nameof(IncompleteFrames))]
        public void HandleDataReceived_IncompleteFrameThenSilence_DeliversTheNextFrameAtOnce(string name, byte[] incomplete)
        {
            // Arrange
            var received = new List<Packet>();
            var link = new TimedLink(received.Add);
            link.Receive(incomplete);

            // Act
            link.Clock.Advance(JustOver);
            link.Receive(Esp3.RadioFrame());

            // Assert
            Assert.HasCount(1, received, name);
            CollectionAssert.AreEqual(Esp3.RadioData, received[0].Data, name);
            Assert.IsEmpty(link.Buffer, name);
            Assert.HasCount(1, link.Warnings, name);
        }

        [TestMethod]
        public void HandleDataReceived_FrameCutByTheLongestAllowedSilences_IsDelivered()
        {
            // Arrange
            var received = new List<Packet>();
            var link = new TimedLink(received.Add);

            // Act
            foreach (var value in Esp3.RadioFrame())
            {
                link.Clock.Advance(SerialCommunicator.InterByteTimeout);
                link.Receive([value]);
            }

            // Assert
            Assert.HasCount(1, received);
            Assert.IsEmpty(link.Warnings);
        }

        [TestMethod]
        public void HandleDataReceived_SlowCallbackThenEndOfFrame_IsDelivered()
        {
            // Arrange
            var received = new List<Packet>();
            TimedLink link = null!;
            link = new TimedLink(packet =>
            {
                received.Add(packet);
                link.Clock.Advance(TimeSpan.FromSeconds(5));
            });
            var frame = Esp3.RadioFrame();

            // Act
            link.Receive([.. frame, .. frame[..10]]);
            link.Receive(frame[10..]);

            // Assert
            Assert.HasCount(2, received);
            Assert.IsEmpty(link.Warnings);
        }

        // SerialPort also raises DataReceived for the byte 0x1A, when nothing may be left to read:
        // Read then waits for the next byte.
        [TestMethod]
        public void HandleDataReceived_ReadWaitsForTheNextBytes_CountsTheWaitAsSilence()
        {
            // Arrange
            var received = new List<Packet>();
            var link = new TimedLink(received.Add);
            link.Receive(Esp3.RadioFrame()[..10]);

            // Act
            link.Receive(Esp3.RadioFrame(), readDuration: JustOver);

            // Assert
            Assert.HasCount(1, received);
            Assert.HasCount(1, link.Warnings);
        }

        [TestMethod]
        public void HandleDataReceived_SilenceWithoutIncompleteFrame_WritesNoWarning()
        {
            // Arrange
            var received = new List<Packet>();
            var link = new TimedLink(received.Add);

            // Act
            link.Receive(Esp3.RadioFrame());
            link.Clock.Advance(JustOver);
            link.Receive(Esp3.RadioFrame());

            // Assert
            Assert.HasCount(2, received);
            Assert.IsEmpty(link.Warnings);
        }

        [TestMethod]
        public void HandleDataReceived_CallbackThrewBeforeACompleteFrame_StillDeliversThatFrameAfterASilence()
        {
            // Arrange
            var received = new List<Packet>();
            var link = new TimedLink(packet =>
            {
                received.Add(packet);
                if (received.Count == 1)
                {
                    throw new InvalidOperationException("callback failure");
                }
            });
            var frame = Esp3.RadioFrame();
            link.Receive(Esp3.Noise);
            Assert.ThrowsExactly<InvalidOperationException>(() => link.Receive([.. frame, .. frame]));

            // Act
            link.Clock.Advance(JustOver);
            link.Receive(frame);

            // Assert
            Assert.HasCount(3, received);
            Assert.IsEmpty(link.Warnings);
        }

        [TestMethod]
        public void HandleDataReceived_ReadErrorAfterASilence_StopsAndKeepsTheBuffer()
        {
            // Arrange
            var link = new TimedLink(_ => { });
            var incomplete = Esp3.RadioFrame()[..10];
            link.Receive(incomplete);

            // Act
            link.Clock.Advance(JustOver);
            link.FailToRead();

            // Assert
            Assert.IsTrue(link.StopFlag);
            CollectionAssert.AreEqual(incomplete, link.Buffer);
            Assert.IsEmpty(link.Warnings);
        }

        private static IEnumerable<(string Name, byte[] Incomplete)> IncompleteFrames() =>
        [
            ("sync byte alone", [0x55]),
            ("header cut", Esp3.RadioFrame()[..5]),
            ("body cut", Esp3.RadioFrame()[..^1]),
            ("announced length longer than the next frame", Esp3.Frame(PACKET.RADIO_ERP1, Esp3.Payload(0xA5, 300))[..20]),
        ];

        /// <summary>
        /// SerialCommunicator without a serial port, on a clock that only moves when told to.
        /// </summary>
        private sealed class TimedLink : SerialCommunicator
        {
            private readonly WarningRecorder _log = new();
            private Func<byte[]> _read = () => [];

            public TimedLink(Action<Packet> callback) : base("SIMULATED", callback)
            {
                // Not given to the constructor, which would also plug it into every Packet of the process.
                logger = _log;
                TimeProvider = Clock;
            }

            public ManualClock Clock { get; } = new();

            public List<string> Warnings => _log.Messages;

            public void Receive(byte[] bytes, TimeSpan readDuration = default)
            {
                _read = () =>
                {
                    Clock.Advance(readDuration);
                    return bytes;
                };
                HandleDataReceived();
            }

            public void FailToRead()
            {
                _read = () => throw new IOException("Simulated read error");
                HandleDataReceived();
            }

            protected override byte[] ReadAvailable() => _read();
        }

        private sealed class ManualClock : TimeProvider
        {
            private long _ticks = 1;

            public override long TimestampFrequency => TimeSpan.TicksPerSecond;

            public override long GetTimestamp() => _ticks;

            public void Advance(TimeSpan duration) => _ticks += duration.Ticks;
        }

        private sealed class WarningRecorder : ILogger
        {
            public List<string> Messages { get; } = [];

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => logLevel == LogLevel.Warning;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                if (IsEnabled(logLevel))
                {
                    Messages.Add(formatter(state, exception));
                }
            }
        }
    }
}
