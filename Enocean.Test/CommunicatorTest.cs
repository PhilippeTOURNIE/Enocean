using Enocean.Core.Communicators;
using Enocean.Core.Constants;
using Enocean.Core.EEps;
using Enocean.Core.Packets;

namespace Enocean.Test
{
    public class CommunicatorForTest : Communicator
    {
        public CommunicatorForTest(Action<Packet>? callback = null) : base(callback)
        {

        }
    }

    [TestClass]
    public class CommunicatorTest
    {
        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            var e = new EEP();
        }

        [TestMethod, Timeout(100)]
        public void Buffer()
        {
            // Test buffer parsing for Communicator 
            var data = new List<byte>(){
            0x55,
            0x00, 0x0A, 0x07, 0x01,
            0xEB,
            0xA5, 0x00, 0x00, 0x55, 0x08, 0x01, 0x81, 0xB7, 0x44, 0x00,
            0x01, 0xFF, 0xFF, 0xFF, 0xFF, 0x2D, 0x00,
            0x75
            };

            var com = new CommunicatorForTest();
            com.Buffer.AddRange(data.Take(5));
            com.Parse();
            Assert.IsTrue(com.Receive.Count() == 0);
            com.Buffer.AddRange(data.Skip(5));
            com.Parse();
            Assert.IsTrue(com.Receive.Count() == 1);
        }

        [TestMethod, Timeout(100)]
        public void Send()
        {
            /// Test sending packets to Communicator
            var com = new CommunicatorForTest();
            Assert.IsTrue(com.Send(new RadioPacket(PACKET.COMMON_COMMAND, [0x08])) is true);
            Assert.IsTrue(com.Transmit.Count == 1);
            Assert.IsTrue(com.GetFromSendQueue() is Packet);
        }

        [TestMethod, Timeout(100)]
        public void Stop()
        {
            var com = new CommunicatorForTest();
            com.Stop();
            Assert.IsTrue(com.StopFlag);
        }

        public void callback(Packet a)
        {
            if (a.PacketType == PACKET.RADIO)
                return;
            return;
        }

        [TestMethod, Timeout(100)]
        public void CallBack()
        {
            var data = new List<byte>(){
            0x55,
            0x00, 0x0A, 0x07, 0x01,
            0xEB,
            0xA5, 0x00, 0x00, 0x55, 0x08, 0x01, 0x81, 0xB7, 0x44, 0x00,
            0x01, 0xFF, 0xFF, 0xFF, 0xFF, 0x2D, 0x00,
            0x75
            };

            var com = new CommunicatorForTest(callback);
            com.Buffer = data;
            com.Parse();
            Assert.IsTrue(com.Receive.Count == 0);

        }

        [TestMethod, Timeout(10000)]
        public void BaseId()
        {
            var com = new CommunicatorForTest();
            Assert.IsTrue(com.BaseId == null);

            var other_data = new List<byte>(){
            0x55,
            0x00, 0x0A, 0x07, 0x01,
            0xEB,
            0xA5, 0x00, 0x00, 0x55, 0x08, 0x01, 0x81, 0xB7, 0x44, 0x00,
            0x01, 0xFF, 0xFF, 0xFF, 0xFF, 0x2D, 0x00,
            0x75
            };
            var response_data = new List<byte>()
            {
            0x55,
            0x00, 0x05, 0x00, 0x02,
            0xCE,
            0x00, 0xFF, 0x87, 0xCA, 0x00,
            0xA3
            };

            com.Buffer.AddRange(other_data);
            com.Buffer.AddRange(response_data);
            com.Parse();
            var baseID = new List<byte> { 0xFF, 0x87, 0xCA, 0x00 };
            Assert.IsNotNull(com.BaseId);
            Assert.IsTrue(com.BaseId.SequenceEqual(baseID));

            Assert.IsTrue(com.Receive.Count() == 2);
        }

        private static readonly byte[] IntactFrame =
        [
            0x55,
            0x00, 0x0A, 0x07, 0x01,
            0xEB,
            0xA5, 0x00, 0x00, 0x55, 0x08, 0x01, 0x81, 0xB7, 0x44, 0x00,
            0x01, 0xFF, 0xFF, 0xFF, 0xFF, 0x2D, 0x00,
            0x75
        ];

        [TestMethod, Timeout(1000), TestCategory("AC1"), TestCategory("UC1-nominal")]
        public void AC1_UC1_Parse_IntactFrame_DeliversItOnceToTheCallback()
        {
            // Arrange
            var received = new List<Packet>();
            var com = new CommunicatorForTest(received.Add);
            com.Buffer.AddRange(IntactFrame);

            // Act
            com.Parse();

            // Assert
            Assert.HasCount(1, received);
            CollectionAssert.AreEqual(IntactFrame[6..16], received[0].Data);
            CollectionAssert.AreEqual(IntactFrame[16..23], received[0].Optional);
            Assert.IsEmpty(com.Receive);
        }

        // Both frames of AC1 carry the same data: only a lone corrupted frame shows that it is not delivered.
        [TestMethod, Timeout(1000), TestCategory("AC1"), TestCategory("UC1-A1")]
        [DataRow(23, DisplayName = "data checksum")]
        [DataRow(5, DisplayName = "header checksum")]
        public void AC1_UC1_A1_Parse_CorruptedFrameAlone_DeliversNothing(int corruptedIndex)
        {
            // Arrange
            byte[] corrupted = [.. IntactFrame];
            corrupted[corruptedIndex] = 0x00;
            var received = new List<Packet>();
            var com = new CommunicatorForTest(received.Add);
            com.Buffer.AddRange(corrupted);

            // Act
            com.Parse();

            // Assert
            Assert.IsEmpty(received);
            Assert.IsEmpty(com.Buffer);
        }

        [TestMethod, Timeout(1000), TestCategory("AC1"), TestCategory("UC1-A1")]
        [DataRow(23, DisplayName = "data checksum")]
        [DataRow(5, DisplayName = "header checksum")]
        public void AC1_UC1_A1_Parse_CorruptedThenIntactFrame_DeliversOnlyTheIntactPacket(int corruptedIndex)
        {
            // Arrange
            byte[] corrupted = [.. IntactFrame];
            corrupted[corruptedIndex] = 0x00;
            var received = new List<Packet>();
            var com = new CommunicatorForTest(received.Add);
            com.Buffer.AddRange(corrupted);
            com.Buffer.AddRange(IntactFrame);

            // Act
            var status = com.Parse();

            // Assert
            Assert.AreEqual(PARSE_RESULT.INCOMPLETE, status);
            Assert.HasCount(1, received);
            Assert.IsEmpty(com.Buffer);
        }

        [TestMethod, Timeout(1000)]
        public void UC1_Parse_CallbackThrows_DoesNotDeliverTheSameFrameAgain()
        {
            // Arrange
            var calls = 0;
            var com = new CommunicatorForTest(_ =>
            {
                calls++;
                throw new InvalidOperationException("callback failure");
            });
            com.Buffer.AddRange(IntactFrame);
            Assert.ThrowsExactly<InvalidOperationException>(() => com.Parse());

            // Act
            var status = com.Parse();

            // Assert
            Assert.AreEqual(PARSE_RESULT.INCOMPLETE, status);
            Assert.AreEqual(1, calls);
        }
    }
}
