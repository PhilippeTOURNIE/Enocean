using Enocean.Core.Constants;
using Enocean.Core.Packets;

namespace Enocean.Test
{
    /// <summary>
    /// Freezes what <see cref="Packet.ParseMsg"/> does today, before the optimisation of the frame splitting.
    /// The cases of a wrong header CRC and of a short RPS were then changed on purpose by BUG-202612231624.
    /// </summary>
    [TestClass]
    [TestCategory("PERF-202612231506")]
    public class ParseMsgCharacterizationTest
    {
        private static readonly byte[] Tail = [0x11, 0x55, 0x22];

        [TestMethod, TestCategory("AC1")]
        [DataRow(new byte[0], DisplayName = "empty buffer")]
        [DataRow(new byte[] { 0x00 }, DisplayName = "one byte")]
        [DataRow(new byte[] { 0x54, 0x56, 0xAA, 0x00, 0xFF }, DisplayName = "neighbours of the sync byte")]
        public void ParseMsg_NoSyncByte_ReturnsIncompleteAndDropsEverything(byte[] noise)
        {
            // Arrange
            var buffer = noise.ToList();

            // Act
            var (status, rest, packet) = Packet.ParseMsg(buffer);

            // Assert
            Assert.AreEqual(PARSE_RESULT.INCOMPLETE, status);
            Assert.IsEmpty(rest);
            Assert.IsNull(packet);
            Assert.AreNotSame(buffer, rest);
        }

        [TestMethod, TestCategory("AC2")]
        public void ParseMsg_NoiseBeforeFrame_DecodesTheFrameAndKeepsWhatFollows()
        {
            // Act
            var (status, rest, packet) = Packet.ParseMsg([.. Esp3.Noise, .. Esp3.RadioFrame(), .. Tail]);

            // Assert
            Assert.AreEqual(PARSE_RESULT.OK, status);
            CollectionAssert.AreEqual(Esp3.RadioData, packet!.Data);
            CollectionAssert.AreEqual(Esp3.RadioOptional, packet.Optional);
            CollectionAssert.AreEqual(Tail, rest);
        }

        [TestMethod, TestCategory("AC2")]
        [DataRow(1)]
        [DataRow(4)]
        [DataRow(12)]
        [DataRow(23)]
        public void ParseMsg_NoiseBeforeIncompleteFrame_ReturnsTheRestFromTheSyncByte(int received)
        {
            // Arrange
            var partial = Esp3.RadioFrame()[..received];

            // Act
            var (status, rest, packet) = Packet.ParseMsg([.. Esp3.Noise, .. partial]);

            // Assert
            Assert.AreEqual(PARSE_RESULT.INCOMPLETE, status);
            CollectionAssert.AreEqual(partial, rest);
            Assert.IsNull(packet);
        }

        [TestMethod, TestCategory("AC2")]
        public void ParseMsg_StraySyncByteBeforeFrame_DropsOnlyTheNoiseAndThatByte()
        {
            // Arrange
            var frame = Esp3.RadioFrame();

            // Act
            var (status, rest, packet) = Packet.ParseMsg([.. Esp3.Noise, 0x55, .. frame]);

            // Assert
            Assert.AreEqual(PARSE_RESULT.CRC_MISMATCH, status);
            CollectionAssert.AreEqual(frame, rest);
            Assert.IsNull(packet);
        }

        [TestMethod, TestCategory("AC3")]
        [DataRow(new byte[] { 0x55 }, DisplayName = "sync byte alone")]
        [DataRow(new byte[] { 0x55, 0x00 }, DisplayName = "one header byte")]
        [DataRow(new byte[] { 0x55, 0x00, 0x0A }, DisplayName = "two header bytes")]
        [DataRow(new byte[] { 0x55, 0x00, 0x0A, 0x07 }, DisplayName = "lengths complete")]
        [DataRow(new byte[] { 0x55, 0xFF, 0xFF }, DisplayName = "huge length, truncated")]
        public void ParseMsg_TruncatedHeader_KeepsTheBytesFromTheSyncByte(byte[] header)
        {
            foreach (var noise in new[] { Array.Empty<byte>(), Esp3.Noise })
            {
                // Act
                var (status, rest, packet) = Packet.ParseMsg([.. noise, .. header]);

                // Assert
                Assert.AreEqual(PARSE_RESULT.INCOMPLETE, status);
                CollectionAssert.AreEqual(header, rest);
                Assert.IsNull(packet);
            }
        }

        [TestMethod, TestCategory("AC4"), Timeout(10_000)]
        [DataRow(PACKET.RADIO_ERP1, 10, 7, DisplayName = "radio frame")]
        [DataRow(PACKET.RESPONSE, 5, 0, DisplayName = "without optional data")]
        [DataRow(PACKET.COMMON_COMMAND, 0, 0, DisplayName = "without any data")]
        [DataRow(PACKET.COMMON_COMMAND, 300, 7, DisplayName = "length on two bytes")]
        [DataRow(PACKET.COMMON_COMMAND, 1, 255, DisplayName = "longest optional data")]
        public void ParseMsg_FrameTruncatedAtAnyLength_ReturnsIncompleteWithTheSameBytes(PACKET type, int dataLength, int optionalLength)
        {
            // Arrange
            var data = type == PACKET.RADIO_ERP1 ? Esp3.RadioData : Esp3.Random(1, dataLength);
            var optional = type == PACKET.RADIO_ERP1 ? Esp3.RadioOptional : Esp3.Random(2, optionalLength);
            var frame = Esp3.Frame(type, data, optional);

            for (var received = 1; received < frame.Length; received++)
            {
                // Act
                var (status, rest, packet) = Packet.ParseMsg([.. Esp3.Noise, .. frame[..received]]);

                // Assert
                Assert.AreEqual(PARSE_RESULT.INCOMPLETE, status, $"{received} bytes");
                CollectionAssert.AreEqual(frame[..received], rest, $"{received} bytes");
                Assert.IsNull(packet, $"{received} bytes");
            }

            // The last byte is enough, so the loop stopped just below the frame length.
            var (complete, after, _) = Packet.ParseMsg(frame.ToList());
            Assert.AreEqual(PARSE_RESULT.OK, complete);
            Assert.IsEmpty(after);
        }

        [TestMethod, TestCategory("AC4"), TestCategory("AC5")]
        [DataRow(5, PARSE_RESULT.CRC_MISMATCH, 1, DisplayName = "wrong header CRC")]
        [DataRow(23, PARSE_RESULT.INCOMPLETE, 0, DisplayName = "wrong data CRC")]
        public void ParseMsg_CorruptedFrameStillIncomplete_ChecksTheHeaderCrcButWaitsForTheDataCrc(int corruptedIndex, PARSE_RESULT expected, int dropped)
        {
            // Arrange
            var partial = Esp3.Corrupt(Esp3.RadioFrame(), corruptedIndex)[..23];

            // Act
            var (status, rest, _) = Packet.ParseMsg(partial.ToList());

            // Assert
            Assert.AreEqual(expected, status);
            CollectionAssert.AreEqual(partial[dropped..], rest);
        }

        [TestMethod, TestCategory("AC5")]
        [DataRow(4, DisplayName = "packet type")]
        [DataRow(5, DisplayName = "header CRC")]
        public void ParseMsg_CorruptedHeader_DropsOnlyTheNoiseAndTheSyncByte(int corruptedIndex)
        {
            // Arrange
            byte[] buffer = [.. Esp3.Corrupt(Esp3.RadioFrame(), corruptedIndex), .. Tail, .. Esp3.RadioFrame()];

            // Act
            var (status, rest, packet) = Packet.ParseMsg([.. Esp3.Noise, .. buffer]);

            // Assert
            Assert.AreEqual(PARSE_RESULT.CRC_MISMATCH, status);
            CollectionAssert.AreEqual(buffer[1..], rest);
            Assert.IsNull(packet);
        }

        [TestMethod, TestCategory("AC5")]
        [DataRow(6, DisplayName = "first data byte")]
        [DataRow(15, DisplayName = "last data byte")]
        [DataRow(16, DisplayName = "first optional byte")]
        [DataRow(22, DisplayName = "last optional byte")]
        [DataRow(23, DisplayName = "data CRC")]
        public void ParseMsg_CorruptedBody_ConsumesTheWholeFrameAndKeepsWhatFollows(int corruptedIndex)
        {
            // Arrange
            byte[] following = [.. Tail, .. Esp3.RadioFrame()];

            // Act
            var (status, rest, packet) = Packet.ParseMsg([.. Esp3.Noise, .. Esp3.Corrupt(Esp3.RadioFrame(), corruptedIndex), .. following]);

            // Assert
            Assert.AreEqual(PARSE_RESULT.CRC_MISMATCH, status);
            CollectionAssert.AreEqual(following, rest);
            Assert.IsNull(packet);
        }

        [TestMethod, TestCategory("AC5")]
        [DataRow(1, 0x01, DisplayName = "data length, high byte")]
        [DataRow(2, 0x03, DisplayName = "data length, low byte")]
        [DataRow(3, 0x02, DisplayName = "optional length")]
        public void ParseMsg_CorruptedLength_DropsOnlyTheSyncByteWhateverTheAnnouncedLength(int index, int announced)
        {
            // Arrange: enough bytes follow for any of the announced lengths.
            byte[] buffer = [.. Esp3.RadioFrame(), .. new byte[300]];
            buffer[index] = (byte)announced;

            // Act
            var (status, rest, _) = Packet.ParseMsg(buffer.ToList());

            // Assert
            Assert.AreEqual(PARSE_RESULT.CRC_MISMATCH, status);
            CollectionAssert.AreEqual(buffer[1..], rest);
        }

        [TestMethod, TestCategory("AC6")]
        [DataRow(PACKET.RADIO_ERP1, 0x00, 0, 7, DisplayName = "empty radio frame")]
        [DataRow(PACKET.RADIO_ERP1, 0xA5, 6, 7, DisplayName = "4BS one byte short")]
        [DataRow(PACKET.RADIO_ERP1, 0xD5, 6, 7, DisplayName = "1BS one byte short")]
        [DataRow(PACKET.RADIO_ERP1, 0xD4, 12, 7, DisplayName = "UTE one byte short")]
        [DataRow(PACKET.RADIO_ERP1, 0xD2, 7, 0, DisplayName = "VLD without optional data")]
        [DataRow(PACKET.RESPONSE, 0x00, 0, 0, DisplayName = "empty response")]
        [DataRow(PACKET.EVENT, 0x00, 0, 0, DisplayName = "empty event")]
        public void ParseMsg_FrameTooShort_ConsumesItAndKeepsWhatFollows(PACKET type, int first, int length, int optionalLength)
        {
            // Arrange
            var frame = Esp3.Frame(type, Esp3.Payload((byte)first, length), Esp3.RadioOptional[..optionalLength]);

            // Act
            var (status, rest, packet) = Packet.ParseMsg([.. frame, .. Tail]);

            // Assert
            Assert.AreEqual(PARSE_RESULT.TOO_SHORT, status);
            CollectionAssert.AreEqual(Tail, rest);
            Assert.IsNull(packet);
        }

        [TestMethod, TestCategory("AC6")]
        [DataRow(PACKET.RADIO_ERP1, 0xA5, 7, 7, DisplayName = "shortest 4BS")]
        [DataRow(PACKET.RADIO_ERP1, 0xD5, 7, 7, DisplayName = "shortest 1BS")]
        [DataRow(PACKET.RADIO_ERP1, 0xD4, 13, 7, DisplayName = "shortest UTE")]
        [DataRow(PACKET.RADIO_ERP1, 0xD2, 1, 1, DisplayName = "shortest VLD")]
        [DataRow(PACKET.RADIO_ERP1, 0xF6, 7, 0, DisplayName = "shortest RPS")]
        [DataRow(PACKET.RESPONSE, 0x00, 1, 0, DisplayName = "shortest response")]
        [DataRow(PACKET.EVENT, 0x00, 1, 0, DisplayName = "shortest event")]
        public void ParseMsg_ShortestAcceptedFrame_ReturnsAPacket(PACKET type, int first, int length, int optionalLength)
        {
            // Act
            var (status, _, packet) = Packet.ParseMsg(
                [.. Esp3.Frame(type, Esp3.Payload((byte)first, length), Esp3.RadioOptional[..optionalLength])]);

            // Assert
            Assert.AreEqual(PARSE_RESULT.OK, status);
            Assert.HasCount(length, packet!.Data);
        }

        [TestMethod, TestCategory("AC6")]
        [DataRow(5, 1, DisplayName = "header CRC, sync byte dropped")]
        [DataRow(6, 8, DisplayName = "data CRC, whole frame consumed")]
        public void ParseMsg_TooShortFrameWithWrongCrc_ReportsTheCrcFirst(int corruptedIndex, int consumed)
        {
            // Arrange: an empty response carrying one optional byte, at index 6.
            byte[] buffer = [.. Esp3.Corrupt(Esp3.Frame(PACKET.RESPONSE, [], [0x01]), corruptedIndex), .. Tail];

            // Act
            var (status, rest, _) = Packet.ParseMsg(buffer.ToList());

            // Assert
            Assert.AreEqual(PARSE_RESULT.CRC_MISMATCH, status);
            CollectionAssert.AreEqual(buffer[consumed..], rest);
        }

        [TestMethod, TestCategory("AC7")]
        [DataRow(PACKET.RADIO_ERP1, 0xA5, 10, typeof(RadioPacket), DisplayName = "4BS radio")]
        [DataRow(PACKET.RADIO_ERP1, 0xF6, 7, typeof(RadioPacket), DisplayName = "RPS radio")]
        [DataRow(PACKET.RADIO_ERP1, 0xD4, 13, typeof(UTETeachInPacket), DisplayName = "UTE teach-in")]
        [DataRow(PACKET.RESPONSE, 0x00, 5, typeof(ResponsePacket), DisplayName = "response")]
        [DataRow(PACKET.EVENT, 0x04, 3, typeof(EventPacket), DisplayName = "event")]
        [DataRow(PACKET.COMMON_COMMAND, 0x08, 1, typeof(Packet), DisplayName = "common command")]
        [DataRow(PACKET.RADIO_SUB_TEL, 0xD4, 5, typeof(Packet), DisplayName = "sub telegram")]
        [DataRow((PACKET)0x7F, 0xA5, 4, typeof(Packet), DisplayName = "unknown type")]
        [DataRow(PACKET.COMMON_COMMAND, 0x00, 0, typeof(Packet), DisplayName = "no data")]
        public void ParseMsg_ValidFrame_ReturnsItsSubtypeWithExactBytes(PACKET type, int first, int length, Type expected)
        {
            // Arrange
            var data = Esp3.Payload((byte)first, length);
            for (var index = 1; index < length; index++)
            {
                data[index] = (byte)index;
            }

            // Act
            var (status, rest, packet) = Packet.ParseMsg([.. Esp3.Frame(type, data, Esp3.RadioOptional), .. Tail]);

            // Assert
            Assert.AreEqual(PARSE_RESULT.OK, status);
            Assert.AreEqual(expected, packet!.GetType());
            Assert.AreEqual(type, packet.PacketType);
            CollectionAssert.AreEqual(data, packet.Data);
            CollectionAssert.AreEqual(Esp3.RadioOptional, packet.Optional);
            CollectionAssert.AreEqual(Tail, rest);
        }

        [TestMethod, TestCategory("AC7"), Timeout(10_000)]
        [DataRow(255, 7)]
        [DataRow(256, 0)]
        [DataRow(257, 7)]
        [DataRow(300, 255)]
        [DataRow(65535, 255)]
        public void ParseMsg_DataLengthOnTwoBytes_SplitsDataAndOptionalExactly(int dataLength, int optionalLength)
        {
            // Arrange
            var data = Esp3.Random(3, dataLength);
            var optional = Esp3.Random(4, optionalLength);

            // Act
            var (status, rest, packet) = Packet.ParseMsg([.. Esp3.Frame(PACKET.COMMON_COMMAND, data, optional), .. Tail]);

            // Assert
            Assert.AreEqual(PARSE_RESULT.OK, status);
            CollectionAssert.AreEqual(data, packet!.Data);
            CollectionAssert.AreEqual(optional, packet.Optional);
            CollectionAssert.AreEqual(Tail, rest);
        }

        [TestMethod, TestCategory("AC8")]
        public void ParseMsg_AnyOutcome_NeverModifiesTheGivenList()
        {
            // Arrange
            var frame = Esp3.RadioFrame();
            var buffers = new Dictionary<string, byte[]>
            {
                ["noise only"] = Esp3.Noise,
                ["truncated header"] = [0x55, 0x00],
                ["incomplete frame"] = frame[..12],
                ["noise then incomplete frame"] = [.. Esp3.Noise, .. frame[..12]],
                ["header CRC"] = [.. Esp3.Noise, .. Esp3.Corrupt(frame, 5), .. Tail],
                ["data CRC"] = [.. Esp3.Corrupt(frame, 23), .. Tail],
                ["too short"] = [.. Esp3.Frame(PACKET.RESPONSE, []), .. Tail],
                ["valid"] = [.. Esp3.Noise, .. frame, .. Tail],
            };

            foreach (var (name, bytes) in buffers)
            {
                var buffer = bytes.ToList();

                // Act
                var (_, rest, _) = Packet.ParseMsg(buffer);

                // Assert
                CollectionAssert.AreEqual(bytes, buffer, name);
                Assert.AreNotSame(buffer, rest, name);
            }
        }

        [TestMethod, TestCategory("AC8")]
        public void ParseMsg_ReturnedLists_CanBeModifiedWithoutAffectingEachOther()
        {
            // Arrange
            List<byte> buffer = [.. Esp3.RadioFrame(), .. Tail];
            var (_, rest, packet) = Packet.ParseMsg(buffer);
            var lists = new[] { buffer, rest, packet!.Data, packet.Optional };

            for (var changed = 0; changed < lists.Length; changed++)
            {
                var before = lists.Select(list => list.ToArray()).ToArray();

                // Act: overwrite every item, then grow the list.
                for (var index = 0; index < lists[changed].Count; index++)
                {
                    lists[changed][index] ^= 0xFF;
                }

                lists[changed].Add(0x99);

                // Assert
                for (var other = 0; other < lists.Length; other++)
                {
                    if (other != changed)
                    {
                        Assert.AreNotSame(lists[changed], lists[other], $"lists {changed} and {other}");
                        CollectionAssert.AreEqual(before[other], lists[other], $"list {changed} changed list {other}");
                    }
                }
            }
        }

        [TestMethod, TestCategory("AC8")]
        public void ParseMsg_FrameWithoutDataNorOptional_ReturnsTwoDistinctEmptyLists()
        {
            // Act
            var (_, rest, packet) = Packet.ParseMsg([.. Esp3.Frame(PACKET.COMMON_COMMAND, [])]);

            // Assert
            Assert.AreNotSame(packet!.Data, packet.Optional);
            Assert.AreNotSame(rest, packet.Data);
            Assert.AreNotSame(rest, packet.Optional);
        }

        [TestMethod, TestCategory("AC9")]
        public void ParseMsg_NullBuffer_ThrowsNullReferenceException()
        {
            Assert.ThrowsExactly<NullReferenceException>(() => Packet.ParseMsg((List<byte>)null!));
        }

        [TestMethod, TestCategory("AC9")]
        public void Parse_NullCommunicatorBuffer_ThrowsNullReferenceException()
        {
            // Arrange
            var com = new CommunicatorForTest { Buffer = null! };

            // Act and assert
            Assert.ThrowsExactly<NullReferenceException>(() => com.Parse());
        }
    }
}
