using Enocean.Core;
using Enocean.Core.Communicators;
using Enocean.Core.Constants;
using Enocean.Core.EEps;
using Enocean.Core.Packets;

namespace Enocean.Test
{
    [TestClass]
    public class TeachInTest
    {
        private static readonly List<byte> ModuleBaseId = [0xFF, 0x87, 0xCA, 0x00];

        // UTE teach-in query sent by 05:91:62:C6, the frame of ute_in_2.
        private static readonly List<byte> UteTeachInFrame =
        [
            0x55, 0x00, 0x0D, 0x07, 0x01, 0xFD,
            0xD4, 0xA0, 0x01, 0x46, 0x00, 0x00, 0x05, 0xD2, 0x05, 0x91, 0x62, 0xC6, 0x00,
            0x00, 0xFF, 0xFF, 0xFF, 0xFF, 0x30, 0x00,
            0x6C
        ];

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            var e = new EEP();
        }

        [TestMethod, Timeout(100)]
        public void ute_in()
        {
            var communicator_base_id = new List<byte> { 0xDE, 0xAD, 0xBE, 0xEF };

            var (status, buf, packet) = Packet.ParseMsg(
                    new List<byte> {
                    0x55,
                    0x00, 0x0D, 0x07, 0x01,
                    0xFD,
                    0xD4, 0xA0, 0xFF, 0x3E, 0x00, 0x01, 0x01, 0xD2, 0x01, 0x94, 0xE3, 0xB9, 0x00,
                    0x01, 0xFF, 0xFF, 0xFF, 0xFF, 0x40, 0x00,
                    0xAB }
                    );

            Assert.IsTrue(((UTETeachInPacket)packet!).SenderToHex == "01:94:E3:B9");
            Assert.IsTrue(((UTETeachInPacket)packet!).Unidirectional is false);
            Assert.IsTrue(((UTETeachInPacket)packet!).Bidirectional is true);
            Assert.IsTrue(((UTETeachInPacket)packet!).ResponseExpected is true);
            Assert.IsTrue(((UTETeachInPacket)packet!).NumberOfChannels == 0xFF);
            Assert.IsTrue(((UTETeachInPacket)packet!).RorgManufacturer == 0x3E);
            Assert.IsTrue(((UTETeachInPacket)packet!).RorgOfEep == RORG.VLD);
            Assert.IsTrue(((UTETeachInPacket)packet!).RorgFunc == 0x01);
            Assert.IsTrue(((UTETeachInPacket)packet!).RorgType == 0x01);
            Assert.IsTrue(((UTETeachInPacket)packet!).TeachIn is true);
            Assert.IsTrue(((UTETeachInPacket)packet!).Delete is false);
            Assert.IsTrue(((UTETeachInPacket)packet!).Learn is true);
            Assert.IsTrue(((UTETeachInPacket)packet!).ContainsEep is true);

            var response_packet = ((UTETeachInPacket)packet!).CreateResponsePacket(communicator_base_id);
            Assert.IsTrue(response_packet.SenderToHex == "DE:AD:BE:EF");
            Assert.IsTrue(response_packet.DestinationToHex == "01:94:E3:B9");

            Assert.IsTrue(response_packet.BitData.Skip(response_packet.BitData.Length - DB6.BIT_5).Take(2)[0]
                == UTETeachInPacket.TEACHIN_ACCEPTED[0]);
            Assert.IsTrue(response_packet.BitData.Skip(response_packet.BitData.Length - DB6.BIT_5).Take(2)[1]
                == UTETeachInPacket.TEACHIN_ACCEPTED[1]);

            var t1 = response_packet.Data[2..7];
            var t2 = packet.Data[2..7];
            for (int i = 0; i < t1.Count; i++)
            {
                Assert.IsTrue(t1[i] == t2[i]);
            }
        }

        [TestMethod(), Timeout(100)]
        public void ute_in_2()
        {
            var communicator_base_id = new List<byte> { 0x05, 0xA1, 0xDB, 0xFC };

            var (status, buf, packet) = Packet.ParseMsg(
                    new List<byte> {
                    0x55,
                    0x00, 0x0D, 0x07, 0x01,
                    0xFD,
                    0xD4,
                    0xA0,0x01,0x46,0x00,0x00,0x05,0xD2,
                    0x05,0x91,0x62,0xC6,
                    0x00,
                    0x00,
                    0xFF,0xFF,0xFF,0xFF,
                    0x30,
                    0x00,
                    0x6C }
                    );

            var response_packet = ((UTETeachInPacket)packet!).CreateResponsePacket(communicator_base_id);
            Assert.IsTrue(response_packet.SenderToHex == "05:A1:DB:FC");
            Assert.IsTrue(response_packet.DestinationToHex == "05:91:62:C6");
            Assert.IsTrue(response_packet.Status == 0x30);

        }

        [TestMethod, Timeout(1000), TestCategory("AC25"), TestCategory("UC10-E1")]
        public void AC25_UC10_E1_CallbackWithoutExplicitTeachIn_QueuesNoResponse()
        {
            // Arrange
            var received = new List<Packet>();
            var com = new CommunicatorForTest(received.Add) { BaseId = ModuleBaseId };
            com.Buffer.AddRange(UteTeachInFrame);

            // Act
            com.Parse();

            // Assert
            Assert.IsEmpty(com.Transmit);
            Assert.IsFalse(com.TeachIn);
            Assert.HasCount(1, received);
            Assert.IsInstanceOfType<UTETeachInPacket>(received[0]);
        }

        // The class applications use: its constructor must not activate the teach-in on their behalf.
        [TestMethod, Timeout(1000), TestCategory("AC25"), TestCategory("UC10-E1")]
        public void AC25_UC10_E1_SerialCommunicatorWithCallback_QueuesNoResponse()
        {
            // Arrange
            var received = new List<Packet>();
            var com = new SimulatedSerialCommunicator(received.Add) { BaseId = ModuleBaseId };

            // Act
            com.SimulateData([.. UteTeachInFrame]);

            // Assert
            Assert.IsEmpty(com.Transmit);
            Assert.HasCount(1, received);
            Assert.IsInstanceOfType<UTETeachInPacket>(received[0]);
        }

        [TestMethod, Timeout(1000), TestCategory("AC26"), TestCategory("UC10-nominal")]
        [DataRow(true, DisplayName = "activated at creation")]
        [DataRow(false, DisplayName = "activated afterwards")]
        public void AC26_UC10_CallbackWithExplicitTeachIn_QueuesOneResponseToTheSender(bool atCreation)
        {
            // Arrange
            var received = new List<Packet>();
            Communicator com = atCreation
                ? new TeachInCommunicator(received.Add)
                : new CommunicatorForTest(received.Add) { TeachIn = true };
            com.BaseId = ModuleBaseId;
            com.Buffer.AddRange(UteTeachInFrame);

            // Act
            com.Parse();

            // Assert
            var response = (RadioPacket)com.Transmit.Single();
            Assert.AreEqual("FF:87:CA:00", response.SenderToHex);
            Assert.AreEqual("05:91:62:C6", response.DestinationToHex);
            Assert.HasCount(1, received);
        }

        // Without a callback the switch keeps its former behaviour, turning it off included.
        [TestMethod, Timeout(1000)]
        public void Parse_WithoutCallbackAndTeachInTurnedOffAtCreation_QueuesNoResponse()
        {
            // Arrange
            var com = new SilentCommunicator { BaseId = ModuleBaseId };
            com.Buffer.AddRange(UteTeachInFrame);

            // Act
            com.Parse();

            // Assert
            Assert.IsEmpty(com.Transmit);
            Assert.HasCount(1, com.Receive);
        }

        [TestMethod, Timeout(1000), TestCategory("UC10-E2")]
        public void UC10_E2_ExplicitTeachInWithUnknownBaseId_QueuesNoResponse()
        {
            // Arrange
            var received = new List<Packet>();
            var com = new CommunicatorForTest(received.Add) { TeachIn = true };
            com.Buffer.AddRange(UteTeachInFrame);

            // Act
            com.Parse();

            // Assert
            Assert.IsEmpty(com.Transmit);
            Assert.HasCount(1, received);
        }

        private sealed class TeachInCommunicator(Action<Packet> callback) : Communicator(callback, teachIn: true);

        private sealed class SilentCommunicator() : Communicator(teachIn: false);
    }
}