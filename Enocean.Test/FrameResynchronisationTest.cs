using Enocean.Core.Constants;
using Enocean.Core.Packets;

namespace Enocean.Test
{
    /// <summary>
    /// A stray sync byte or a corrupted length must not swallow the valid frames that follow: the announced
    /// length is trusted only once the header CRC is right.
    /// </summary>
    [TestClass]
    [TestCategory("BUG-202612231624")]
    public class FrameResynchronisationTest
    {
        // The longest wait: 65,797 bytes announced.
        private static readonly byte[] LongestLength = [0x55, 0xFF, 0xFF, 0xFF, 0x01, 0x00];

        [TestMethod]
        public void ParseMsg_StraySyncByteThenFrame_DropsOnlyTheStrayByteThenDecodesTheFrame()
        {
            // Arrange
            var frame = Esp3.RadioFrame();
            byte[] bytes = [.. Esp3.Noise, 0x55, .. frame];
            var buffer = bytes.ToList();

            // Act
            var (status, rest, packet) = Packet.ParseMsg(buffer);
            var (nextStatus, nextRest, next) = Packet.ParseMsg(rest);

            // Assert
            Assert.AreEqual(PARSE_RESULT.CRC_MISMATCH, status);
            Assert.IsNull(packet);
            CollectionAssert.AreEqual(frame, rest);
            CollectionAssert.AreEqual(bytes, buffer);
            Assert.AreEqual(PARSE_RESULT.OK, nextStatus);
            CollectionAssert.AreEqual(Esp3.RadioData, next!.Data);
            Assert.IsEmpty(nextRest);
        }

        [TestMethod]
        [DataRow(1, DisplayName = "data length, high byte")]
        [DataRow(2, DisplayName = "data length, low byte")]
        [DataRow(3, DisplayName = "optional length")]
        [DataRow(4, DisplayName = "packet type")]
        [DataRow(5, DisplayName = "header CRC")]
        public void ParseMsg_CorruptedHeader_IsRejectedAsSoonAsItsSixBytesAreReceived(int corruptedIndex)
        {
            // Arrange
            var header = Esp3.Corrupt(Esp3.RadioFrame(), corruptedIndex)[..6];

            // Act
            var (before, kept, _) = Packet.ParseMsg([.. header[..5]]);
            var (status, rest, packet) = Packet.ParseMsg([.. header]);

            // Assert
            Assert.AreEqual(PARSE_RESULT.INCOMPLETE, before);
            CollectionAssert.AreEqual(header[..5], kept);
            Assert.AreEqual(PARSE_RESULT.CRC_MISMATCH, status);
            CollectionAssert.AreEqual(header[1..], rest);
            Assert.IsNull(packet);
        }

        [TestMethod, Timeout(10_000)]
        [DynamicData(nameof(Disturbances))]
        public void Parse_DisturbanceThenFrame_DeliversTheFrameAtOnce(string name, byte[] disturbance)
        {
            // Arrange
            var received = new List<Packet>();
            var com = new CommunicatorForTest(received.Add);
            com.Buffer.AddRange([.. disturbance, .. Esp3.RadioFrame()]);

            // Act
            var status = com.Parse();

            // Assert
            Assert.AreEqual(PARSE_RESULT.INCOMPLETE, status, name);
            Assert.HasCount(1, received, name);
            CollectionAssert.AreEqual(Esp3.RadioData, received[0].Data, name);
            CollectionAssert.AreEqual(Esp3.RadioOptional, received[0].Optional, name);
            Assert.IsEmpty(com.Buffer, name);
        }

        [TestMethod, Timeout(10_000)]
        [DynamicData(nameof(Disturbances))]
        public void Parse_DisturbanceThenFrameByteByByte_DeliversTheFrameWithItsLastByte(string name, byte[] disturbance)
        {
            // Arrange
            byte[] stream = [.. disturbance, .. Esp3.RadioFrame()];
            var received = new List<Packet>();
            var com = new CommunicatorForTest(received.Add);

            for (var index = 0; index < stream.Length; index++)
            {
                // Act
                com.Buffer.Add(stream[index]);
                var status = com.Parse();

                // Assert
                Assert.AreEqual(PARSE_RESULT.INCOMPLETE, status, $"{name}, byte {index}");
                Assert.HasCount(index == stream.Length - 1 ? 1 : 0, received, $"{name}, byte {index}");
            }

            CollectionAssert.AreEqual(Esp3.RadioData, received[0].Data, name);
            Assert.IsEmpty(com.Buffer, name);
        }

        [TestMethod, Timeout(10_000)]
        public void ParseMsg_AnyBytes_ConsumesAtLeastOneByteUntilIncomplete()
        {
            for (var seed = 0; seed < 500; seed++)
            {
                // Arrange: sync bytes are frequent and the announced lengths small, so that every outcome occurs.
                byte[] values = [0x55, 0x55, 0x00, 0x00, 0x01, 0x02, 0xFF];
                var buffer = Esp3.Random(seed, 200).Select(value => values[value % values.Length]).ToList();

                // Act
                var (status, rest, _) = Packet.ParseMsg(buffer);
                while (status != PARSE_RESULT.INCOMPLETE)
                {
                    // Assert
                    Assert.IsLessThan(buffer.Count, rest.Count, $"seed {seed}");
                    buffer = rest;
                    (status, rest, _) = Packet.ParseMsg(buffer);
                }
            }
        }

        [TestMethod, Timeout(10_000)]
        public void Parse_OnlySyncBytes_TerminatesAndKeepsLessThanAHeader()
        {
            // Arrange
            var com = new CommunicatorForTest();
            com.Buffer.AddRange(Enumerable.Repeat<byte>(0x55, 4096));

            // Act
            var status = com.Parse();

            // Assert
            Assert.AreEqual(PARSE_RESULT.INCOMPLETE, status);
            CollectionAssert.AreEqual(Enumerable.Repeat<byte>(0x55, 5).ToList(), com.Buffer);
        }

        private static IEnumerable<(string Name, byte[] Disturbance)> Disturbances() =>
        [
            ("stray sync byte", [0x55]),
            ("stray sync byte in noise", [.. Esp3.Noise, 0x55, .. Esp3.Noise]),
            ("several stray sync bytes", [0x55, 0x55, 0x55]),
            ("header announcing the longest frame", LongestLength),
            ("data length, high byte", Esp3.Corrupt(Esp3.RadioFrame(), 1)),
            ("data length, low byte", Esp3.Corrupt(Esp3.RadioFrame(), 2)),
            ("optional length", Esp3.Corrupt(Esp3.RadioFrame(), 3)),
            ("frame cut after its header CRC was corrupted", Esp3.Corrupt(Esp3.RadioFrame(), 5)[..12]),
        ];
    }
}
