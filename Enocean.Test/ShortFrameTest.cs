using Enocean.Core.Constants;
using Enocean.Core.Packets;
using System.Xml.Linq;

namespace Enocean.Test
{
    /// <summary>
    /// Frames with valid checksums but too short for their type or RORG: anyone in radio range can send them.
    /// </summary>
    [TestClass]
    public class ShortFrameTest
    {
        private static readonly List<byte> IntactData = [0xA5, 0x00, 0x00, 0x55, 0x08, 0x01, 0x81, 0xB7, 0x44, 0x00];
        private static readonly List<byte> IntactOptional = [0x01, 0xFF, 0xFF, 0xFF, 0xFF, 0x2D, 0x00];

        [TestMethod, Timeout(1000)]
        [DataRow(PACKET.RADIO_ERP1, new byte[] { 0xD4, 0xA0, 0x01, 0x81, 0xB7, 0x44, 0x00 }, 7, DisplayName = "UTE without teach-in payload")]
        [DataRow(PACKET.RADIO_ERP1, new byte[] { 0xD4, 0xA0, 0xFF, 0x3E, 0x00, 0x01, 0x01, 0x01, 0x94, 0xE3, 0xB9, 0x00 }, 7, DisplayName = "UTE one byte short")]
        [DataRow(PACKET.RADIO_ERP1, new byte[] { 0xA5, 0x01, 0x81, 0xB7, 0x44, 0x00 }, 7, DisplayName = "4BS without data byte")]
        [DataRow(PACKET.RADIO_ERP1, new byte[] { 0xD5, 0x01, 0x81, 0xB7, 0x44, 0x00 }, 7, DisplayName = "1BS without data byte")]
        [DataRow(PACKET.RADIO_ERP1, new byte[] { 0xD2, 0x01, 0x01, 0x81, 0xB7, 0x44, 0x00 }, 0, DisplayName = "VLD without optional data")]
        [DataRow(PACKET.RADIO_ERP1, new byte[0], 7, DisplayName = "empty radio frame")]
        [DataRow(PACKET.RESPONSE, new byte[0], 0, DisplayName = "empty response")]
        [DataRow(PACKET.EVENT, new byte[0], 0, DisplayName = "empty event")]
        public void Parse_TooShortFrame_RejectsAndConsumesItThenDeliversTheNextOne(PACKET type, byte[] data, int optionalLength)
        {
            // Arrange
            var received = new List<Packet>();
            var com = new CommunicatorForTest(received.Add);
            com.Buffer.AddRange(Frame(type, [.. data], IntactOptional[..optionalLength]));
            com.Buffer.AddRange(Frame(PACKET.RADIO_ERP1, IntactData, IntactOptional));

            // Act
            var status = com.Parse();

            // Assert
            Assert.AreEqual(PARSE_RESULT.INCOMPLETE, status);
            Assert.HasCount(1, received);
            CollectionAssert.AreEqual(IntactData, received[0].Data);
            Assert.IsEmpty(com.Buffer);
        }

        [TestMethod, Timeout(5000)]
        public void Parse_AnyDataLengthOfAnyTypeAndRorg_NeverThrowsAndDeliversTheNextFrame()
        {
            // Every first data byte matters to a radio frame only; the other packet types get one arbitrary value.
            var radio = Enum.GetValues<RORG>().Select(rorg => (Type: PACKET.RADIO_ERP1, First: (byte)rorg)).Append((PACKET.RADIO_ERP1, (byte)0x42));
            var others = Enum.GetValues<PACKET>().Distinct().Where(type => type != PACKET.RADIO_ERP1).Select(type => (Type: type, First: (byte)0x00));

            foreach (var (type, first) in radio.Concat(others))
            {
                for (var length = 0; length <= 20; length++)
                {
                    foreach (var optionalLength in new[] { 0, 1, 7 })
                    {
                        // Arrange
                        var received = new List<Packet>();
                        var com = new CommunicatorForTest(received.Add) { BaseId = [0xDE, 0xAD, 0xBE, 0xEF], TeachIn = true };
                        com.Buffer.AddRange(Frame(type, Payload(first, length), IntactOptional[..optionalLength]));
                        com.Buffer.AddRange(Frame(PACKET.RADIO_ERP1, IntactData, IntactOptional));
                        var frame = $"type {type}, first byte {first:X2}, data {length}, optional {optionalLength}";

                        // Act
                        var status = com.Parse();

                        // Assert
                        Assert.AreEqual(PARSE_RESULT.INCOMPLETE, status, frame);
                        CollectionAssert.AreEqual(IntactData, received[^1].Data, frame);
                        Assert.IsEmpty(com.Buffer, frame);
                    }
                }
            }
        }

        // A callback decodes with the profile it expects from the sender, whatever length was really received.
        [TestMethod, Timeout(5000)]
        public void ParseEep_ShortFrameWithAnyProfileOfItsRorg_DoesNotThrow()
        {
            foreach (var (rorg, func, type) in Profiles())
            {
                for (var length = 1; length <= 13; length++)
                {
                    // Arrange
                    var (_, _, packet) = Packet.ParseMsg(Frame(PACKET.RADIO_ERP1, Payload((byte)rorg, length), IntactOptional));
                    if (packet is null)
                    {
                        continue;
                    }

                    // Act
                    var values = packet.ParseEEP(func, type);

                    // Assert
                    Assert.IsNotNull(values);
                }
            }
        }

        [TestMethod, Timeout(1000)]
        public void ParseEep_FieldOutsideTheReceivedData_IsOmitted()
        {
            // Arrange: A5-02-05 reads TMP in the third of the four data bytes; only one was received.
            var (_, _, packet) = Packet.ParseMsg(Frame(PACKET.RADIO_ERP1, [0xA5, 0x08, 0x01, 0x81, 0xB7, 0x44, 0x00], IntactOptional));

            // Act
            var values = packet!.ParseEEP(0x02, 0x05);

            // Assert
            Assert.IsEmpty(values);
        }

        [TestMethod, Timeout(1000)]
        public void ParseEep_CompleteFrameOfProfileA51301_DecodesTheLatitude()
        {
            // Arrange: LAT(MSB) is the first four data bits; 0x08 marks a data telegram.
            var (_, _, packet) = Packet.ParseMsg(Frame(PACKET.RADIO_ERP1, [0xA5, 0xA0, 0x00, 0x00, 0x08, 0x01, 0x81, 0xB7, 0x44, 0x00], IntactOptional));

            // Act
            var values = packet!.ParseEEP(0x13, 0x01);

            // Assert
            Assert.AreEqual("10", values["LAT(MSB)"].raw_value);
        }

        private static List<byte> Frame(PACKET type, List<byte> data, List<byte> optional) => new Packet(type, data, optional).Build();

        // Zeroes keep the 4BS and UTE flags in their teach-in position, the longest decoding path.
        private static List<byte> Payload(byte first, int length)
        {
            var data = Enumerable.Repeat<byte>(0, length).ToList();
            if (length > 0)
            {
                data[0] = first;
            }

            return data;
        }

        private static IEnumerable<(RORG, int, int)> Profiles()
        {
            var assembly = typeof(Packet).Assembly;
            var name = assembly.GetManifestResourceNames().Single(n => n.EndsWith("EEP.xml", StringComparison.Ordinal));
            using var stream = assembly.GetManifestResourceStream(name)!;

            return XDocument.Load(stream).Descendants("profile")
                .Select(p => (
                    (RORG)Convert.ToInt32(p.Parent!.Parent!.Attribute("rorg")!.Value, 16),
                    Convert.ToInt32(p.Parent.Attribute("func")!.Value, 16),
                    Convert.ToInt32(p.Attribute("type")!.Value, 16)))
                .ToList();
        }
    }
}
