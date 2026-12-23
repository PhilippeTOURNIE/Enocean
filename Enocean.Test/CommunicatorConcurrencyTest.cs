using Enocean.Core.Constants;
using Enocean.Core.Packets;

namespace Enocean.Test
{
    [TestClass]
    public class CommunicatorConcurrencyTest
    {
        private const int DeadlineMilliseconds = 30_000;
        private static readonly TimeSpan SafetyDeadline = TimeSpan.FromMilliseconds(DeadlineMilliseconds - 5_000);

        [TestMethod, Timeout(DeadlineMilliseconds), TestCategory("AC5"), TestCategory("UC4-A1")]
        public async Task AC5_UC4_A1_Send_FromFourThreadsWhileRunning_WritesEachPacketOnceInSenderOrder()
        {
            // Arrange
            const int senders = 4;
            const int packetsPerSender = 2_500;
            var com = new SimulatedSerialCommunicator();
            var run = StartThread(com.Run);
            using var start = new Barrier(senders);

            try
            {
                // Act
                var sending = Enumerable.Range(0, senders).Select(sender => StartThread(() =>
                {
                    var packets = Enumerable.Range(0, packetsPerSender).Select(rank => Numbered((byte)sender, rank)).ToList();
                    start.SignalAndWait(SafetyDeadline);
                    packets.ForEach(packet => com.Send(packet));
                })).ToList();
                await Task.WhenAll(sending).WaitAsync(SafetyDeadline);
                SpinWait.SpinUntil(() => com.Written.Count >= senders * packetsPerSender, TimeSpan.FromSeconds(10));
            }
            finally
            {
                com.Stop();
            }

            await run.WaitAsync(SafetyDeadline);

            // Assert
            Assert.HasCount(senders * packetsPerSender, com.Written);
            // Data starts after the sync byte and the 5 header bytes: sender, then rank on 2 bytes.
            var ranksBySender = com.Written.ToLookup(frame => frame[6], frame => (frame[7] << 8) | frame[8]);
            var expectedRanks = Enumerable.Range(0, packetsPerSender).ToList();
            for (var sender = 0; sender < senders; sender++)
            {
                CollectionAssert.AreEqual(expectedRanks, ranksBySender[(byte)sender].ToList(), $"sender {sender}");
            }
        }

        [TestMethod, Timeout(DeadlineMilliseconds), TestCategory("AC6"), TestCategory("UC1-A2")]
        public async Task AC6_UC1_A2_Parse_WhileAnotherThreadConsumes_DeliversEachPacketOnce()
        {
            // Arrange
            const int frames = 1_000;
            var com = new CommunicatorForTest();
            var incoming = Enumerable.Range(0, frames).Select(rank => Numbered(0, rank).Build()).ToList();
            using var deadline = new CancellationTokenSource(SafetyDeadline);
            using var start = new Barrier(2);
            var ranks = new List<int>(frames);

            // Act
            var parsing = StartThread(() =>
            {
                start.SignalAndWait(SafetyDeadline);
                foreach (var frame in incoming)
                {
                    com.Buffer.AddRange(frame);
                    com.Parse();
                }
            });
            var consuming = StartThread(() =>
            {
                start.SignalAndWait(SafetyDeadline);
                while (true)
                {
                    deadline.Token.ThrowIfCancellationRequested();
                    // Read before dequeuing: an empty queue is final only if parsing had already ended.
                    var parsingEnded = parsing.IsCompleted;
                    if (com.Receive.TryDequeue(out var packet))
                    {
                        ranks.Add((packet.Data[1] << 8) | packet.Data[2]);
                    }
                    else if (parsingEnded)
                    {
                        return;
                    }
                }
            });
            await Task.WhenAll(parsing, consuming).WaitAsync(SafetyDeadline);

            // Assert
            CollectionAssert.AreEqual(Enumerable.Range(0, frames).ToList(), ranks);
        }

        private static Packet Numbered(byte sender, int rank) =>
            new(PACKET.COMMON_COMMAND, [sender, (byte)(rank >> 8), (byte)rank]);

        private static Task StartThread(Action action) =>
            Task.Factory.StartNew(action, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
    }
}
