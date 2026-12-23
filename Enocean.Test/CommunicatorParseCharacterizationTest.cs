using Enocean.Core.Constants;
using Enocean.Core.Packets;

namespace Enocean.Test
{
    /// <summary>
    /// Freezes what <see cref="Enocean.Core.Communicators.Communicator.Parse"/> does today, before the
    /// optimisation of the frame splitting.
    /// </summary>
    [TestClass]
    [TestCategory("PERF-202612231506")]
    public class CommunicatorParseCharacterizationTest
    {
        private static readonly byte[] First = Esp3.Frame(PACKET.COMMON_COMMAND, [0x01, 0x55, 0x02]);
        private static readonly byte[] Second = Esp3.RadioFrame();
        private static readonly byte[] Third = Esp3.Frame(PACKET.EVENT, [0x04, 0x07]);
        private static readonly byte[] Partial = Esp3.Frame(PACKET.RESPONSE, [0x00, 0xFF, 0x87, 0xCA, 0x00])[..9];
        private static readonly byte[] PartialEnd = Esp3.Frame(PACKET.RESPONSE, [0x00, 0xFF, 0x87, 0xCA, 0x00])[9..];

        [TestMethod, TestCategory("AC10")]
        public void Parse_ValidAndRejectedFrames_DeliversTheValidOnesInOrderAndKeepsTheIncompleteRest()
        {
            // Arrange
            var received = new List<Packet>();
            var com = new CommunicatorForTest(received.Add);
            com.Buffer.AddRange(
            [
                .. Esp3.Noise, .. First,
                .. Esp3.Corrupt(Second, 5),
                .. Esp3.Noise, .. Second,
                .. Esp3.Corrupt(Second, 23),
                .. Esp3.Frame(PACKET.RESPONSE, []),
                .. Third,
                .. Esp3.Noise, .. Partial
            ]);

            // Act
            var status = com.Parse();

            // Assert
            Assert.AreEqual(PARSE_RESULT.INCOMPLETE, status);
            CollectionAssert.AreEqual(new[] { Signature(First), Signature(Second), Signature(Third) }, received.Select(Signature).ToList());
            CollectionAssert.AreEqual(Partial, com.Buffer);
            Assert.IsEmpty(com.Receive);

            // The rest is completed later.
            com.Buffer.AddRange(PartialEnd);
            Assert.AreEqual(PARSE_RESULT.INCOMPLETE, com.Parse());
            Assert.HasCount(4, received);
            Assert.IsInstanceOfType<ResponsePacket>(received[3]);
            Assert.IsEmpty(com.Buffer);
        }

        [TestMethod, TestCategory("AC10")]
        public void Parse_WithoutCallback_QueuesThePacketsInOrder()
        {
            // Arrange
            var com = new CommunicatorForTest();
            com.Buffer.AddRange([.. First, .. Second, .. Third]);

            // Act
            com.Parse();

            // Assert
            CollectionAssert.AreEqual(new[] { Signature(First), Signature(Second), Signature(Third) }, com.Receive.Select(Signature).ToList());
            Assert.IsEmpty(com.Buffer);
        }

        [TestMethod, TestCategory("AC10"), Timeout(10_000)]
        public void Parse_FourKilobytesOfFrames_DeliversEveryOneAndKeepsTheHalfFrame()
        {
            // Arrange
            var frames = Enumerable.Range(0, 170)
                .Select(rank => Esp3.Frame(PACKET.COMMON_COMMAND, [(byte)rank, .. Esp3.Random(rank, 16)]))
                .ToList();
            var received = new List<Packet>();
            var com = new CommunicatorForTest(received.Add);
            com.Buffer.AddRange(frames.SelectMany(frame => frame));
            com.Buffer.AddRange(Second[..12]);

            // Act
            com.Parse();

            // Assert
            CollectionAssert.AreEqual(frames.Select(Signature).ToList(), received.Select(Signature).ToList());
            CollectionAssert.AreEqual(Second[..12], com.Buffer);
        }

        [TestMethod, TestCategory("AC10")]
        [DataRow(new byte[0], DisplayName = "nothing")]
        [DataRow(new byte[] { 0x00, 0x54, 0x56 }, DisplayName = "noise")]
        public void Parse_NoSyncByteAfterTheLastFrame_EmptiesTheBuffer(byte[] after)
        {
            // Arrange
            var com = new CommunicatorForTest();
            com.Buffer.AddRange([.. Second, .. after]);

            // Act
            com.Parse();

            // Assert
            Assert.HasCount(1, com.Receive);
            Assert.IsEmpty(com.Buffer);
        }

        [TestMethod, TestCategory("AC8")]
        public void Parse_ListGivenToBuffer_IsNeverModified()
        {
            // Arrange
            byte[] bytes = [.. Esp3.Noise, .. First, .. Second, .. Partial];
            var given = bytes.ToList();
            var com = new CommunicatorForTest { Buffer = given };

            // Act
            com.Parse();

            // Assert
            CollectionAssert.AreEqual(bytes, given);
            CollectionAssert.AreEqual(Partial, com.Buffer);
        }

        [TestMethod, TestCategory("AC11"), Timeout(10_000)]
        public void Parse_StreamCutInChunksOfAnySize_DeliversTheSamePacketsInOrder()
        {
            var (stream, expected, _) = Stream();

            for (var size = 1; size <= stream.Length; size++)
            {
                // Act
                var (received, rest) = Feed(stream.Chunk(size));

                // Assert
                CollectionAssert.AreEqual(expected, received, $"chunks of {size}");
                CollectionAssert.AreEqual(Partial, rest, $"chunks of {size}");
            }
        }

        [TestMethod, TestCategory("AC11"), Timeout(10_000)]
        public void Parse_StreamCutAtRandomPlaces_DeliversTheSamePacketsInOrder()
        {
            var (stream, expected, _) = Stream();

            for (var seed = 0; seed < 200; seed++)
            {
                // Arrange
                var random = new Random(seed);
                var chunks = new List<byte[]>();
                for (var start = 0; start < stream.Length;)
                {
                    var end = Math.Min(stream.Length, start + random.Next(0, 40));
                    chunks.Add(stream[start..end]);
                    start = end;
                }

                // Act
                var (received, rest) = Feed(chunks);

                // Assert
                CollectionAssert.AreEqual(expected, received, $"seed {seed}");
                CollectionAssert.AreEqual(Partial, rest, $"seed {seed}");
            }
        }

        [TestMethod, TestCategory("AC11"), Timeout(10_000)]
        public void Parse_StreamByteByByte_DeliversEachPacketWithItsLastByte()
        {
            // Arrange
            var (stream, expected, lastBytes) = Stream();
            var received = new List<Packet>();
            var com = new CommunicatorForTest(received.Add);
            var deliveredAt = new List<int>();

            for (var index = 0; index < stream.Length; index++)
            {
                // Act
                com.Buffer.Add(stream[index]);
                Assert.AreEqual(PARSE_RESULT.INCOMPLETE, com.Parse());
                if (received.Count > deliveredAt.Count)
                {
                    deliveredAt.Add(index);
                }
            }

            // Assert
            CollectionAssert.AreEqual(expected, received.Select(Signature).ToList());
            CollectionAssert.AreEqual(lastBytes, deliveredAt);
            CollectionAssert.AreEqual(Partial, com.Buffer);
        }

        [TestMethod, TestCategory("AC12")]
        public void Parse_CallbackThrows_PropagatesItAndLeavesTheNextFramesForTheNextCall()
        {
            // Arrange
            var failure = new InvalidOperationException("callback failure");
            var received = new List<Packet>();
            var com = new CommunicatorForTest(packet =>
            {
                received.Add(packet);
                if (received.Count == 1)
                {
                    throw failure;
                }
            });
            com.Buffer.AddRange([.. Esp3.Noise, .. First, .. Esp3.Noise, .. Second, .. Partial]);

            // Act
            var thrown = Assert.ThrowsExactly<InvalidOperationException>(() => com.Parse());

            // Assert
            Assert.AreSame(failure, thrown);
            CollectionAssert.AreEqual((byte[])[.. Esp3.Noise, .. Second, .. Partial], com.Buffer);
            com.Parse();
            CollectionAssert.AreEqual(new[] { Signature(First), Signature(Second) }, received.Select(Signature).ToList());
            CollectionAssert.AreEqual(Partial, com.Buffer);
        }

        [TestMethod, TestCategory("AC12")]
        public void Parse_DuringTheCallback_BufferNoLongerHoldsTheCurrentFrame()
        {
            // Arrange
            var seen = new List<byte[]>();
            CommunicatorForTest com = null!;
            com = new CommunicatorForTest(_ => seen.Add([.. com.Buffer]));
            com.Buffer.AddRange([.. First, .. Esp3.Noise, .. Second, .. Partial]);

            // Act
            com.Parse();

            // Assert
            Assert.HasCount(2, seen);
            CollectionAssert.AreEqual((byte[])[.. Esp3.Noise, .. Second, .. Partial], seen[0]);
            CollectionAssert.AreEqual(Partial, seen[1]);
        }

        [TestMethod, TestCategory("AC12")]
        public void Parse_BytesAppendedByTheCallback_AreParsedByTheSameCall()
        {
            // Arrange: the callback completes the second frame.
            var received = new List<Packet>();
            CommunicatorForTest com = null!;
            com = new CommunicatorForTest(packet =>
            {
                received.Add(packet);
                if (received.Count == 1)
                {
                    com.Buffer.AddRange(Second[10..]);
                }
            });
            com.Buffer.AddRange([.. First, .. Second[..10]]);

            // Act
            com.Parse();

            // Assert
            CollectionAssert.AreEqual(new[] { Signature(First), Signature(Second) }, received.Select(Signature).ToList());
            Assert.IsEmpty(com.Buffer);
        }

        [TestMethod, TestCategory("AC12")]
        public void Parse_BufferReplacedByTheCallback_ParsesTheNewContentOnly()
        {
            // Arrange
            var received = new List<Packet>();
            CommunicatorForTest com = null!;
            com = new CommunicatorForTest(packet =>
            {
                received.Add(packet);
                if (received.Count == 1)
                {
                    com.Buffer = [.. Third];
                }
            });
            com.Buffer.AddRange([.. First, .. Second]);

            // Act
            com.Parse();

            // Assert
            CollectionAssert.AreEqual(new[] { Signature(First), Signature(Third) }, received.Select(Signature).ToList());
            Assert.IsEmpty(com.Buffer);
        }

        [TestMethod, TestCategory("AC12")]
        public void Parse_CalledAgainFromTheCallback_DeliversEachFrameOnce()
        {
            // Arrange
            var received = new List<Packet>();
            CommunicatorForTest com = null!;
            com = new CommunicatorForTest(packet =>
            {
                received.Add(packet);
                // Bounded: a frame left in the buffer would otherwise recurse until the test host crashes.
                if (received.Count < 10)
                {
                    com.Parse();
                }
            });
            com.Buffer.AddRange([.. First, .. Second, .. Third]);

            // Act
            com.Parse();

            // Assert
            CollectionAssert.AreEqual(new[] { Signature(First), Signature(Second), Signature(Third) }, received.Select(Signature).ToList());
            Assert.IsEmpty(com.Buffer);
        }

        // Noise, rejected frames of each kind and a data length above 255, ending with an incomplete frame.
        private static (byte[] Stream, List<string> Expected, List<int> LastBytes) Stream()
        {
            var large = Esp3.Frame(PACKET.COMMON_COMMAND, Esp3.Random(5, 300), [0x55, 0x55]);
            var stream = new List<byte>();
            var expected = new List<string>();
            var lastBytes = new List<int>();

            void Valid(byte[] frame)
            {
                stream.AddRange(frame);
                expected.Add(Signature(frame));
                lastBytes.Add(stream.Count - 1);
            }

            stream.AddRange(Esp3.Noise);
            Valid(First);
            stream.AddRange(Esp3.Corrupt(Second, 5));
            Valid(Second);
            stream.AddRange(Esp3.Noise);
            Valid(large);
            stream.AddRange(Esp3.Frame(PACKET.RESPONSE, []));
            stream.AddRange(Esp3.Corrupt(large, large.Length - 1));
            Valid(Third);
            stream.AddRange(Partial);

            return ([.. stream], expected, lastBytes);
        }

        private static (List<string> Received, List<byte> Left) Feed(IEnumerable<byte[]> chunks)
        {
            var received = new List<string>();
            var com = new CommunicatorForTest(packet => received.Add(Signature(packet)));
            foreach (var chunk in chunks)
            {
                com.Buffer.AddRange(chunk);
                Assert.AreEqual(PARSE_RESULT.INCOMPLETE, com.Parse());
            }

            return (received, com.Buffer);
        }

        private static string Signature(Packet packet) =>
            $"{(int)packet.PacketType}|{Esp3.Hex(packet.Data)}|{Esp3.Hex(packet.Optional)}";

        // The same signature read in the bytes of a valid frame.
        private static string Signature(byte[] frame)
        {
            var data = 6 + (frame[1] << 8 | frame[2]);
            return $"{frame[4]}|{Esp3.Hex(frame[6..data])}|{Esp3.Hex(frame[data..(data + frame[3])])}";
        }
    }
}
