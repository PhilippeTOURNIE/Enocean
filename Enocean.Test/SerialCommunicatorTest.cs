using Enocean.Core.Constants;
using Enocean.Core.EEps;
using Enocean.Core.Packets;
using System.Diagnostics;

namespace Enocean.Test
{
    [TestClass]
    public class SerialCommunicatorTest
    {
        private static readonly TimeSpan StopDeadline = TimeSpan.FromSeconds(1);
        private static readonly TimeSpan SafetyDeadline = TimeSpan.FromSeconds(10);

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            var e = new EEP();
        }

        [TestMethod, TestCategory("AC7"), TestCategory("UC6-nominal")]
        public async Task AC7_Stop_WhileRunning_RunEndsWithinOneSecond()
        {
            // Arrange
            var com = new SimulatedSerialCommunicator();
            com.Send(ReadBaseIdRequest());
            var run = Start(com);
            await com.FirstWrite.WaitAsync(SafetyDeadline);

            // Act
            com.Stop();

            // Assert
            await run.WaitAsync(StopDeadline);
            Assert.IsTrue(com.StopFlag);
        }

        [TestMethod, TestCategory("UC6-A1")]
        public async Task UC6_A1_Stop_BeforeRun_RunEndsWithoutSendingAnyPacket()
        {
            // Arrange
            var com = new SimulatedSerialCommunicator();
            com.Send(ReadBaseIdRequest());
            com.Stop();

            // Act
            await Start(com).WaitAsync(StopDeadline);

            // Assert
            Assert.AreEqual(0, com.Written.Count);
            Assert.AreEqual(1, com.Transmit.Count);
        }

        [TestMethod, TestCategory("UC6-A2")]
        public async Task UC6_A2_Stop_Twice_RaisesStopOnceAndSendsNoPendingPacket()
        {
            // Arrange
            var com = new SimulatedSerialCommunicator();
            var stops = 0;
            com.StopFlagEvent += (_, _) => Interlocked.Increment(ref stops);
            com.Send(ReadBaseIdRequest());
            com.Stop();

            // Act
            com.Stop();
            await Start(com).WaitAsync(StopDeadline);

            // Assert
            Assert.AreEqual(1, stops);
            Assert.AreEqual(0, com.Written.Count);
            Assert.AreEqual(1, com.Transmit.Count);
        }

        [TestMethod, TestCategory("UC4-nominal")]
        public async Task UC4_Run_QueuedPacket_WritesBuiltFrame()
        {
            // Arrange
            var com = new SimulatedSerialCommunicator();
            var packet = ReadBaseIdRequest();
            com.Send(packet);
            var run = Start(com);

            // Act
            await com.FirstWrite.WaitAsync(SafetyDeadline);
            com.Stop();
            await run.WaitAsync(SafetyDeadline);

            // Assert
            Assert.AreEqual(1, com.Written.Count);
            CollectionAssert.AreEqual(packet.Build(), com.Written.Single().ToList());
        }

        [TestMethod, TestCategory("UC4-E2")]
        public async Task UC4_E2_Run_WriteError_StopsCommunicator()
        {
            // Arrange
            var com = new SimulatedSerialCommunicator { FailOnWrite = true };
            com.Send(ReadBaseIdRequest());

            // Act
            await Start(com).WaitAsync(SafetyDeadline);

            // Assert
            Assert.IsTrue(com.StopFlag);
        }

        [TestMethod, TestCategory("UC1-nominal")]
        public void UC1_HandleDataReceived_IntactFrame_QueuesPacket()
        {
            // Arrange
            var com = new SimulatedSerialCommunicator();

            // Act
            com.SimulateData(ReadBaseIdRequest().Build().ToArray());

            // Assert
            Assert.AreEqual(1, com.Receive.Count);
        }

        [TestMethod, TestCategory("UC1-E1")]
        public void UC1_E1_HandleDataReceived_PortError_StopsCommunicator()
        {
            // Arrange
            var com = new SimulatedSerialCommunicator { FailOnRead = true };

            // Act
            com.SimulateData([]);

            // Assert
            Assert.IsTrue(com.StopFlag);
        }

        [TestMethod, TestCategory("AC13"), TestCategory("UC8-nominal")]
        public async Task AC13_Run_EmptySendQueueForFiveSeconds_UsesLessThan250MillisecondsOfProcessorTime()
        {
            // Arrange
            var com = new SimulatedSerialCommunicator();
            com.Send(ReadBaseIdRequest());
            var run = Start(com);
            await com.FirstWrite.WaitAsync(SafetyDeadline);

            // Act: real time, the processor use of the loop being what is measured.
            var before = com.LoopProcessorTime();
            await Task.Delay(TimeSpan.FromSeconds(5));
            var used = com.LoopProcessorTime() - before;
            com.Stop();
            await run.WaitAsync(SafetyDeadline);

            // Assert
            Assert.IsLessThan(TimeSpan.FromMilliseconds(250), used);
        }

        [TestMethod, TestCategory("AC14"), TestCategory("UC8-nominal")]
        [DataRow(true, DisplayName = "Send")]
        [DataRow(false, DisplayName = "Transmit.Enqueue")]
        public async Task AC14_Run_PacketDepositedAfterOneSecondAtRest_IsWrittenWithin100Milliseconds(bool throughSend)
        {
            // Arrange
            var com = new SimulatedSerialCommunicator();
            var packet = ReadBaseIdRequest();
            var run = Start(com);
            await Task.Delay(TimeSpan.FromSeconds(1));

            // Act
            var deposited = Stopwatch.GetTimestamp();
            if (throughSend)
            {
                com.Send(packet);
            }
            else
            {
                com.Transmit.Enqueue(packet);
            }

            await com.FirstWrite.WaitAsync(SafetyDeadline);
            com.Stop();
            await run.WaitAsync(SafetyDeadline);

            // Assert
            Assert.IsLessThan(TimeSpan.FromMilliseconds(100), Stopwatch.GetElapsedTime(deposited, com.FirstWriteTimestamp));
        }

        // AC14 rests 1 s, a delay a slower idle wait may happen to end with; here the packet is deposited just
        // after the loop went back to rest, so the whole wait is measured.
        [TestMethod, Timeout(5000), TestCategory("UC8-nominal")]
        public async Task UC8_Run_PacketEnqueuedAsTheLoopGoesBackToRest_IsWrittenWithin100Milliseconds()
        {
            // Arrange
            var com = new SimulatedSerialCommunicator();
            com.Send(ReadBaseIdRequest());
            var run = Start(com);
            await com.FirstWrite.WaitAsync(SafetyDeadline);
            // Lets the loop find its queue empty; were it still busy, the packet would only leave sooner.
            await Task.Delay(TimeSpan.FromMilliseconds(10));

            // Act
            var deposited = Stopwatch.GetTimestamp();
            com.Transmit.Enqueue(ReadBaseIdRequest());
            var written = SpinWait.SpinUntil(() => com.Written.Count == 2, SafetyDeadline);
            var delay = Stopwatch.GetElapsedTime(deposited);
            com.Stop();
            await run.WaitAsync(SafetyDeadline);

            // Assert
            Assert.IsTrue(written);
            Assert.IsLessThan(TimeSpan.FromMilliseconds(100), delay);
        }

        [TestMethod, TestCategory("UC8-nominal")]
        public async Task UC8_Stop_AtRest_RunEndsWithinOneSecond()
        {
            // Arrange
            var com = new SimulatedSerialCommunicator();
            var run = Start(com);
            await Task.Delay(TimeSpan.FromSeconds(1));

            // Act
            com.Stop();

            // Assert
            await run.WaitAsync(StopDeadline);
        }

        private static Packet ReadBaseIdRequest() => new(PACKET.COMMON_COMMAND, [0x08]);

        private static Task Start(SimulatedSerialCommunicator com) =>
            Task.Factory.StartNew(com.Run, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
    }
}
