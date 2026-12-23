using Enocean.Core.Constants;
using Enocean.Core.Packets;

namespace Enocean.Test
{
    /// <summary>
    /// An RPS telegram has 7 data bytes: RORG, data, sender (4) and status. A shorter one has no real sender.
    /// </summary>
    [TestClass]
    [TestCategory("BUG-202612231624")]
    public class RpsMinimumLengthTest
    {
        private static readonly byte[] RpsData = [0xF6, 0x50, 0x00, 0x29, 0x89, 0x79, 0x30];

        [TestMethod]
        [DataRow(1, 0, DisplayName = "RORG alone")]
        [DataRow(1, 7, DisplayName = "RORG alone, with optional data")]
        [DataRow(6, 0, DisplayName = "one byte short")]
        [DataRow(6, 7, DisplayName = "one byte short, with optional data")]
        public void ParseMsg_RpsBelowSevenDataBytes_IsRejectedAndConsumed(int length, int optionalLength)
        {
            // Arrange
            var following = Esp3.RadioFrame();
            var frame = Esp3.Frame(PACKET.RADIO_ERP1, RpsData[..length], Esp3.RadioOptional[..optionalLength]);

            // Act
            var (status, rest, packet) = Packet.ParseMsg([.. frame, .. following]);

            // Assert
            Assert.AreEqual(PARSE_RESULT.TOO_SHORT, status);
            CollectionAssert.AreEqual(following, rest);
            Assert.IsNull(packet);
        }

        [TestMethod]
        [DataRow(0, DisplayName = "without optional data")]
        [DataRow(7, DisplayName = "with optional data")]
        public void ParseMsg_RpsOfSevenDataBytes_IsDecodedWithItsSenderAndStatus(int optionalLength)
        {
            // Act
            var (status, rest, packet) = Packet.ParseMsg([.. Esp3.Frame(PACKET.RADIO_ERP1, RpsData, Esp3.RadioOptional[..optionalLength])]);

            // Assert
            Assert.AreEqual(PARSE_RESULT.OK, status);
            Assert.IsEmpty(rest);
            var radio = Assert.IsInstanceOfType<RadioPacket>(packet);
            Assert.AreEqual(RORG.RPS, radio.Rorg);
            CollectionAssert.AreEqual(RpsData[2..6], radio.Sender);
            Assert.AreEqual(0x30, radio.Status);
        }

        [TestMethod, Timeout(1000)]
        public void Parse_ShortRpsThenCompleteRps_DeliversOnlyTheCompleteOne()
        {
            // Arrange
            var received = new List<Packet>();
            var com = new CommunicatorForTest(received.Add);
            com.Buffer.AddRange([.. Esp3.Frame(PACKET.RADIO_ERP1, RpsData[..1]), .. Esp3.Frame(PACKET.RADIO_ERP1, RpsData)]);

            // Act
            var status = com.Parse();

            // Assert
            Assert.AreEqual(PARSE_RESULT.INCOMPLETE, status);
            Assert.HasCount(1, received);
            CollectionAssert.AreEqual(RpsData, received[0].Data);
            Assert.IsEmpty(com.Buffer);
        }
    }
}
