using Enocean.Core.Constants;
using Enocean.Core.Packets;

namespace Enocean.Test
{
    /// <summary>
    /// The data length of a built frame is written on two bytes, high byte first.
    /// </summary>
    [TestClass]
    [TestCategory("BUG-202612231624")]
    public class BuildLengthTest
    {
        [TestMethod]
        [DataRow(255, 0x00, 0xFF)]
        [DataRow(256, 0x01, 0x00)]
        [DataRow(300, 0x01, 0x2C)]
        [DataRow(65535, 0xFF, 0xFF)]
        public void Build_AnyDataLength_WritesItOnTwoBytes(int length, int high, int low)
        {
            // Arrange
            var data = Esp3.Random(1, length);

            // Act
            var frame = new Packet(PACKET.COMMON_COMMAND, [.. data], [.. Esp3.RadioOptional]).Build();

            // Assert
            Assert.AreEqual((byte)high, frame[1]);
            Assert.AreEqual((byte)low, frame[2]);
            CollectionAssert.AreEqual(Esp3.Frame(PACKET.COMMON_COMMAND, data, Esp3.RadioOptional), frame);
        }

        [TestMethod]
        [DataRow(255)]
        [DataRow(256)]
        [DataRow(300)]
        [DataRow(65535)]
        public void Build_ThenParseMsg_ReturnsTheSamePacket(int length)
        {
            // Arrange
            var sent = new Packet(PACKET.COMMON_COMMAND, [.. Esp3.Random(1, length)], [.. Esp3.RadioOptional]);

            // Act
            var (status, rest, received) = Packet.ParseMsg(sent.Build());

            // Assert
            Assert.AreEqual(PARSE_RESULT.OK, status);
            Assert.IsEmpty(rest);
            Assert.AreEqual(sent.PacketType, received!.PacketType);
            CollectionAssert.AreEqual(sent.Data, received.Data);
            CollectionAssert.AreEqual(sent.Optional, received.Optional);
        }
    }
}
