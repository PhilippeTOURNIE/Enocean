using Enocean.Core.Constants;
using Enocean.Core.EEps;
using Enocean.Core.Packets;
using System.Globalization;

namespace Enocean.Test
{
    /// <summary>
    /// Behaviour that must stay identical to the reference Python library (rule R6).
    /// </summary>
    [TestClass]
    public class ReferenceBehaviourTest
    {
        // A5-02-05 temperature telegram of AC1, raw TMP = 0x55.
        private static readonly byte[] TemperatureFrame =
        {
            0x55, 0x00, 0x0A, 0x07, 0x01, 0xEB,
            0xA5, 0x00, 0x00, 0x55, 0x08, 0x01, 0x81, 0xB7, 0x44, 0x00,
            0x01, 0xFF, 0xFF, 0xFF, 0xFF, 0x2D, 0x00,
            0x75
        };

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            var e = new EEP();
        }

        [TestMethod, TestCategory("AC8"), TestCategory("UC2-nominal")]
        public void AC8_ParseEep_ReferenceFrameWithA50205_ReturnsTemperature()
        {
            // Arrange
            var packet = ParseTemperatureFrame();

            // Act
            var values = packet.ParseEEP(0x02, 0x05);

            // Assert
            CollectionAssert.AreEqual(new[] { "TMP" }, values.Keys.ToArray());
            Assert.AreEqual(26.7, double.Parse(values["TMP"].value!, CultureInfo.CurrentCulture), 0.05);
            Assert.AreEqual("85", values["TMP"].raw_value);
            Assert.AreEqual("°C", values["TMP"].unit);
        }

        [TestMethod, TestCategory("AC9"), TestCategory("UC4-nominal")]
        public void AC9_Create_A50205Temperature_BuildsReferenceBytes()
        {
            // Arrange
            var sender = new List<byte> { 0x01, 0x81, 0xB7, 0x44 };
            var values = new Dictionary<string, object> { ["TMP"] = 26.6667 };

            // Act
            var frame = Packet.Create(PACKET.RADIO_ERP1, RORG.BS4, 0x02, 0x05, sender: sender, kwargs: values).Build();

            // Assert
            CollectionAssert.AreEqual(
                new List<byte>
                {
                    0x55, 0x00, 0x0A, 0x07, 0x01, 0xEB,
                    0xA5, 0x00, 0x00, 0x55, 0x08, 0x01, 0x81, 0xB7, 0x44, 0x00,
                    0x03, 0xFF, 0xFF, 0xFF, 0xFF, 0xFF, 0x00,
                    0x5C
                },
                frame);
        }

        [TestMethod, TestCategory("AC10"), TestCategory("UC5-nominal")]
        public void AC10_Parse_UteTeachInAfterBaseIdRead_QueuesOneResponse()
        {
            // Arrange: the module answers the Base ID request while the getter waits (about 2 s).
            var communicator = new CommunicatorForTest();
            communicator.Buffer.AddRange(TemperatureFrame);
            communicator.Parse();
            var answering = SimulatedModule.AnswerNextRequest(communicator, [0xFF, 0x87, 0xCA, 0x00]);
            CollectionAssert.AreEqual(new List<byte> { 0xFF, 0x87, 0xCA, 0x00 }, communicator.BaseId);
            answering.GetAwaiter().GetResult();
            // Reading the Base ID queued the CO_RD_IDBASE request: remove it before counting responses.
            var request = communicator.GetFromSendQueue();
            Assert.AreEqual(PACKET.COMMON_COMMAND, request?.PacketType);
            Assert.AreEqual(0, communicator.Transmit.Count);
            communicator.Buffer.AddRange(new byte[]
            {
                0x55, 0x00, 0x0D, 0x07, 0x01, 0xFD,
                0xD4, 0xA0, 0x01, 0x46, 0x00, 0x00, 0x05, 0xD2, 0x05, 0x91, 0x62, 0xC6, 0x00,
                0x00, 0xFF, 0xFF, 0xFF, 0xFF, 0x30, 0x00,
                0x6C
            });

            // Act
            communicator.Parse();

            // Assert
            Assert.AreEqual(1, communicator.Transmit.Count);
            var response = (RadioPacket)communicator.GetFromSendQueue()!;
            Assert.AreEqual("FF:87:CA:00", response.SenderToHex);
            Assert.AreEqual("05:91:62:C6", response.DestinationToHex);
            CollectionAssert.AreEqual(
                new List<byte> { 0xD4, 0x91, 0x01, 0x46, 0x00, 0x00, 0x05, 0xD2, 0xFF, 0x87, 0xCA, 0x00, 0x30 },
                response.Data);
            CollectionAssert.AreEqual(
                new List<byte> { 0x03, 0x05, 0x91, 0x62, 0xC6, 0xFF, 0x00 },
                response.Optional);
        }

        [TestMethod, TestCategory("UC2-E2")]
        public void UC2_E2_ParseEep_UnknownProfile_ReturnsNoValue()
        {
            // Arrange
            var packet = ParseTemperatureFrame();

            // Act
            var unknownType = packet.ParseEEP(0x02, 0xFF);
            var unknownFunc = packet.ParseEEP(0xFF, 0x05);
            var unknownRorg = packet.EEPObject.FindProfil(packet.BitData, RORG.MSC, 0x02, 0x05);

            // Assert
            Assert.AreEqual(0, unknownType.Count);
            Assert.AreEqual(0, unknownFunc.Count);
            Assert.IsNull(unknownRorg);
            // The empty results do not come from a catalogue that was not loaded.
            Assert.IsTrue(packet.SelectEEP(0x02, 0x05));
        }

        [TestMethod, TestCategory("UC2-E2")]
        public void UC2_E2_ParseEep_UnknownProfileAfterKnownOne_ReturnsNoValue()
        {
            // Arrange
            var packet = ParseTemperatureFrame();
            packet.ParseEEP(0x02, 0x05);

            // Act
            var values = packet.ParseEEP(0x02, 0xFF);

            // Assert
            Assert.AreEqual(0, values.Count);
        }

        [TestMethod, TestCategory("UC2-E2")]
        public void UC2_E2_SetEep_AfterUnknownProfileSelection_ThrowsAndLeavesPacketUnchanged()
        {
            // Arrange: a known profile first, which must not be written to once an unknown one is selected.
            var packet = ParseTemperatureFrame();
            Assert.IsTrue(packet.SelectEEP(0x02, 0x05));
            Assert.IsFalse(packet.SelectEEP(0x02, 0xFF));
            var data = packet.Data.ToList();
            var status = packet.Status;

            // Act
            Assert.ThrowsExactly<InvalidOperationException>(
                () => packet.SetEEP(new Dictionary<string, object> { ["TMP"] = 10.0 }));

            // Assert
            CollectionAssert.AreEqual(data, packet.Data);
            Assert.AreEqual(status, packet.Status);
        }

        private static Packet ParseTemperatureFrame()
        {
            var (status, _, packet) = Packet.ParseMsg(TemperatureFrame.ToList());
            Assert.AreEqual(PARSE_RESULT.OK, status);
            return packet!;
        }
    }
}
