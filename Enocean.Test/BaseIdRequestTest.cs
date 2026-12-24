using Enocean.Core.Communicators;
using Enocean.Core.Constants;
using Enocean.Core.Packets;
using Microsoft.Extensions.Time.Testing;
using System.Diagnostics;

namespace Enocean.Test
{
    /// <summary>
    /// Only a response received after the CO_RD_IDBASE request answers it, and asking never blocks.
    /// </summary>
    [TestClass]
    [TestCategory("BUG-202612231624")]
    public class BaseIdRequestTest
    {
        private static readonly byte[] ModuleBaseId = [0xFF, 0x87, 0xCA, 0x00];

        [TestMethod, Timeout(5000)]
        [DataRow(new byte[] { 0xFF, 0x87, 0xCA, 0x00 }, DisplayName = "another Base ID")]
        [DataRow(new byte[] { 0xFF, 0x80, 0x00, 0x01 }, DisplayName = "same bytes as the earlier response")]
        public async Task BaseId_ResponseAlreadyInTheQueue_TakesTheOneReceivedAfterTheRequest(byte[] answeredId)
        {
            // Arrange
            var com = new CommunicatorForTest();
            SimulatedModule.Answer(com, [0xFF, 0x80, 0x00, 0x01]);
            var earlier = com.Receive.Single();

            // Act
            var request = com.RequestBaseIdAsync();
            com.GetFromSendQueue();
            SimulatedModule.Answer(com, answeredId);
            var baseId = await request.WaitAsync(TimeSpan.FromSeconds(1));

            // Assert
            Assert.HasCount(2, com.Receive);
            Assert.AreEqual(1, com.Receive.Count(packet => ReferenceEquals(packet, earlier)));
            var answer = (ResponsePacket)com.Receive.Single(packet => !ReferenceEquals(packet, earlier));
            CollectionAssert.AreEqual(answeredId, baseId);
            // Same list, not only same bytes: tells the answer from an identical earlier response.
            Assert.AreSame(answer.ResponseData, baseId);
        }

        [TestMethod, Timeout(5000), TestCategory("AC16"), TestCategory("UC9-nominal")]
        public async Task AC16_UC9_RequestBaseIdAsync_WithCallbackAndRunningLoop_ReturnsTheModuleBaseId()
        {
            // Arrange
            var received = new List<Packet>();
            var com = new SimulatedSerialCommunicator(received.Add);
            var loop = Task.Run(com.Run);
            try
            {
                // Act
                var request = com.RequestBaseIdAsync();
                await com.FirstWrite.WaitAsync(TimeSpan.FromSeconds(2));
                com.SimulateData(SimulatedModule.BaseIdResponse(ModuleBaseId));
                var baseId = await request.WaitAsync(TimeSpan.FromSeconds(1));

                // Assert
                CollectionAssert.AreEqual(ModuleBaseId, baseId);
                Assert.HasCount(1, received);
                Assert.IsInstanceOfType<ResponsePacket>(received[0]);
                // CO_RD_IDBASE, written once: any other command would not be answered by a real module.
                CollectionAssert.AreEqual(Esp3.Frame(PACKET.COMMON_COMMAND, [0x08]), com.Written.Single());
            }
            finally
            {
                com.Stop();
                await loop;
            }
        }

        [TestMethod, Timeout(5000), TestCategory("AC18"), TestCategory("UC9-nominal")]
        public void AC18_UC9_RequestBaseIdAsync_SilentModule_ReturnsAtOnceAndStaysPending()
        {
            // Arrange
            var com = new CommunicatorForTest();
            var clock = Stopwatch.StartNew();

            // Act
            var request = com.RequestBaseIdAsync();

            // Assert
            Assert.IsLessThan(TimeSpan.FromMilliseconds(100), clock.Elapsed);
            Assert.IsFalse(request.IsCompleted);
            Assert.HasCount(1, com.Transmit);
        }

        [TestMethod, Timeout(5000), TestCategory("AC22"), TestCategory("UC9-A1")]
        public async Task AC22_UC9_A1_RequestBaseIdAsync_BaseIdAlreadyObtained_SendsNoNewRequest()
        {
            // Arrange
            var com = new CommunicatorForTest();
            var first = com.RequestBaseIdAsync();
            com.GetFromSendQueue();
            SimulatedModule.Answer(com, ModuleBaseId);
            await first.WaitAsync(TimeSpan.FromSeconds(1));
            com.Transmit.Clear();
            var clock = Stopwatch.StartNew();

            // Act
            var baseId = await com.RequestBaseIdAsync().WaitAsync(TimeSpan.FromSeconds(1));

            // Assert
            Assert.IsLessThan(TimeSpan.FromMilliseconds(100), clock.Elapsed);
            CollectionAssert.AreEqual(ModuleBaseId, baseId);
            Assert.IsEmpty(com.Transmit);
        }

        [TestMethod, Timeout(5000), TestCategory("AC23"), TestCategory("UC9-A2")]
        public async Task AC23_UC9_A2_RequestBaseIdAsync_WithoutCallback_KeepsEveryPacketInOrder()
        {
            // Arrange
            var com = new CommunicatorForTest();
            com.Buffer.AddRange(RadioFrame(0x0A));
            com.Buffer.AddRange(RadioFrame(0x0B));
            com.Parse();

            // Act
            var request = com.RequestBaseIdAsync();
            com.GetFromSendQueue();
            com.Buffer.AddRange(RadioFrame(0x0C));
            SimulatedModule.Answer(com, ModuleBaseId);
            var baseId = await request.WaitAsync(TimeSpan.FromSeconds(1));

            // Assert
            CollectionAssert.AreEqual(ModuleBaseId, baseId);
            var queued = com.Receive.ToArray();
            Assert.HasCount(4, queued);
            CollectionAssert.AreEqual(new byte[] { 0x0A, 0x0B, 0x0C }, queued.Take(3).Select(packet => packet.Data[1]).ToArray());
            Assert.IsInstanceOfType<ResponsePacket>(queued[3]);
        }

        [TestMethod, Timeout(5000), TestCategory("UC9-A4")]
        public async Task UC9_A4_RequestBaseIdAsync_TwoSimultaneousCalls_ShareOneRequest()
        {
            // Arrange
            var com = new CommunicatorForTest();
            using var start = new Barrier(2);
            Task<List<byte>?> Ask()
            {
                start.SignalAndWait();
                return com.RequestBaseIdAsync();
            }

            // Act
            var calls = new[] { Task.Factory.StartNew(Ask, TaskCreationOptions.LongRunning), Task.Factory.StartNew(Ask, TaskCreationOptions.LongRunning) };
            var requests = await Task.WhenAll(calls);
            var sent = com.Transmit.Count;
            com.GetFromSendQueue();
            SimulatedModule.Answer(com, ModuleBaseId);
            var results = await Task.WhenAll(requests).WaitAsync(TimeSpan.FromSeconds(1));

            // Assert
            Assert.AreEqual(1, sent);
            CollectionAssert.AreEqual(ModuleBaseId, results[0]);
            Assert.AreSame(results[0], results[1]);
        }

        [TestMethod, Timeout(5000), TestCategory("UC9-A4")]
        public async Task UC9_A4_RequestBaseIdAsync_JoiningAPendingRequest_DoesNotRestartTheTenSeconds()
        {
            // Arrange
            var clock = new FakeTimeProvider();
            var com = new CommunicatorForTest { TimeProvider = clock };
            var first = com.RequestBaseIdAsync();
            clock.Advance(TimeSpan.FromSeconds(6));
            var second = com.RequestBaseIdAsync();

            // Act
            clock.Advance(TimeSpan.FromSeconds(4));

            // Assert
            Assert.IsNull(await first.WaitAsync(TimeSpan.FromSeconds(1)));
            Assert.IsNull(await second.WaitAsync(TimeSpan.FromSeconds(1)));
            Assert.HasCount(1, com.Transmit);
        }

        [TestMethod, Timeout(5000), TestCategory("UC9-nominal")]
        public async Task UC9_RequestBaseIdAsync_BlockingContinuation_DoesNotHoldTheReception()
        {
            // Arrange: the caller's code, run as soon as possible after the result, blocks.
            var com = new CommunicatorForTest();
            using var release = new ManualResetEventSlim();
            var continuation = com.RequestBaseIdAsync().ContinueWith(
                _ => release.Wait(), CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
            com.GetFromSendQueue();

            // Act
            var reception = Task.Run(() => SimulatedModule.Answer(com, ModuleBaseId));
            try
            {
                // Assert
                await reception.WaitAsync(TimeSpan.FromSeconds(1));
                Assert.HasCount(1, com.Receive);
            }
            finally
            {
                release.Set();
                await continuation;
                await reception;
            }
        }

        [TestMethod, Timeout(5000), TestCategory("UC9-A5")]
        public async Task UC9_A5_RequestBaseIdAsync_FromTheCallback_ReturnsThenCompletes()
        {
            // Arrange
            Task<List<byte>?>? request = null;
            CommunicatorForTest com = null!;
            com = new CommunicatorForTest(_ => request ??= com.RequestBaseIdAsync());
            com.Buffer.AddRange(RadioFrame(0x0A));

            // Act
            com.Parse();
            com.GetFromSendQueue();
            SimulatedModule.Answer(com, ModuleBaseId);

            // Assert
            Assert.IsNotNull(request);
            CollectionAssert.AreEqual(ModuleBaseId, await request.WaitAsync(TimeSpan.FromSeconds(1)));
        }

        // The result is given before the callback runs: a failing callback cannot lose the Base ID.
        [TestMethod, Timeout(5000), TestCategory("UC9-nominal")]
        public async Task UC9_RequestBaseIdAsync_CallbackThrowsOnTheResponse_StillGivesTheBaseId()
        {
            // Arrange
            var com = new CommunicatorForTest(_ => throw new InvalidOperationException("callback failure"));
            var request = com.RequestBaseIdAsync();
            com.GetFromSendQueue();

            // Act
            Assert.ThrowsExactly<InvalidOperationException>(() => SimulatedModule.Answer(com, ModuleBaseId));

            // Assert
            CollectionAssert.AreEqual(ModuleBaseId, await request.WaitAsync(TimeSpan.FromSeconds(1)));
        }

        [TestMethod, Timeout(5000), TestCategory("AC19"), TestCategory("UC9-E1")]
        public async Task AC19_UC9_E1_RequestBaseIdAsync_SilentModule_EndsWithoutBaseIdAtTenSeconds()
        {
            // Arrange
            var clock = new FakeTimeProvider();
            var com = new CommunicatorForTest { TimeProvider = clock };
            var request = com.RequestBaseIdAsync();

            // Act
            clock.Advance(TimeSpan.FromSeconds(10) - TimeSpan.FromMilliseconds(1));
            var pendingJustBefore = !request.IsCompleted;
            clock.Advance(TimeSpan.FromMilliseconds(1));

            // Assert
            Assert.IsTrue(pendingJustBefore);
            Assert.IsNull(await request.WaitAsync(TimeSpan.FromSeconds(1)));
            Assert.IsNull(com.BaseId);
        }

        [TestMethod, Timeout(5000), TestCategory("AC19"), TestCategory("UC9-E2")]
        [DataRow(new byte[0], DisplayName = "no data")]
        [DataRow(new byte[] { 0xFF, 0x87, 0xCA, 0x00 }, DisplayName = "4 bytes")]
        public async Task AC19_UC9_E2_RequestBaseIdAsync_ErrorResponse_EndsWithoutBaseIdAtTenSeconds(byte[] data)
        {
            await AssertIgnoredResponse((byte)RETURN_CODE.ERROR, data);
        }

        [TestMethod, Timeout(5000), TestCategory("UC9-E2")]
        [DataRow(new byte[] { 0xFF, 0x87, 0xCA }, DisplayName = "3 bytes")]
        [DataRow(new byte[] { 0xFF, 0x87, 0xCA, 0x00, 0x01 }, DisplayName = "5 bytes")]
        public async Task UC9_E2_RequestBaseIdAsync_SuccessOfAnotherSize_EndsWithoutBaseIdAtTenSeconds(byte[] data)
        {
            await AssertIgnoredResponse((byte)RETURN_CODE.OK, data);
        }

        [TestMethod, Timeout(5000), TestCategory("AC20"), TestCategory("UC9-E3")]
        public async Task AC20_UC9_E3_Stop_WithAPendingRequest_EndsItWithoutBaseId()
        {
            // Arrange
            var clock = new FakeTimeProvider();
            var com = new CommunicatorForTest { TimeProvider = clock };
            var request = com.RequestBaseIdAsync();
            clock.Advance(TimeSpan.FromMilliseconds(200));
            var elapsed = Stopwatch.StartNew();

            // Act
            com.Stop();
            var baseId = await request.WaitAsync(TimeSpan.FromSeconds(1));

            // Assert
            Assert.IsLessThan(TimeSpan.FromMilliseconds(200), elapsed.Elapsed);
            Assert.IsNull(baseId);
        }

        [TestMethod, Timeout(5000), TestCategory("UC9-E3")]
        public async Task UC9_E3_RequestBaseIdAsync_AfterStop_EndsAtOnceAndLeavesTheCommandQueued()
        {
            // Arrange
            var com = new CommunicatorForTest { TimeProvider = new FakeTimeProvider() };
            com.Stop();

            // Act
            var request = com.RequestBaseIdAsync();

            // Assert
            Assert.IsTrue(request.IsCompleted);
            Assert.IsNull(await request);
            Assert.HasCount(1, com.Transmit);
        }

        [TestMethod, Timeout(5000), TestCategory("UC9-E4")]
        public async Task UC9_E4_RequestBaseIdAsync_WithoutLoop_EndsAtTenSecondsAndLeavesTheCommandQueued()
        {
            // Arrange
            var clock = new FakeTimeProvider();
            var com = new CommunicatorForTest { TimeProvider = clock };

            // Act
            var request = com.RequestBaseIdAsync();
            clock.Advance(TimeSpan.FromSeconds(10));

            // Assert
            Assert.IsNull(await request.WaitAsync(TimeSpan.FromSeconds(1)));
            Assert.HasCount(1, com.Transmit);
        }

        [TestMethod, Timeout(5000), TestCategory("AC21"), TestCategory("UC9-A3")]
        public async Task AC21_UC9_A3_RequestBaseIdAsync_AfterALateResponse_AsksAgainAndGivesTheNewBaseId()
        {
            // Arrange
            byte[] lateId = [0xFF, 0x80, 0x00, 0x01];
            var clock = new FakeTimeProvider();
            var com = new SimulatedSerialCommunicator { TimeProvider = clock };
            var loop = Task.Run(com.Run);
            try
            {
                var first = com.RequestBaseIdAsync();
                await com.FirstWrite.WaitAsync(TimeSpan.FromSeconds(2));
                clock.Advance(TimeSpan.FromSeconds(10));
                var firstResult = await first.WaitAsync(TimeSpan.FromSeconds(1));
                com.SimulateData(SimulatedModule.BaseIdResponse(lateId));
                var knownAfterLateResponse = com.BaseId;

                // Act
                var second = com.RequestBaseIdAsync();
                var written = SpinWait.SpinUntil(() => com.Written.Count == 2, TimeSpan.FromSeconds(2));
                com.SimulateData(SimulatedModule.BaseIdResponse(ModuleBaseId));
                var secondResult = await second.WaitAsync(TimeSpan.FromSeconds(1));

                // Assert
                Assert.IsNull(firstResult);
                Assert.IsNull(knownAfterLateResponse);
                Assert.IsTrue(written);
                CollectionAssert.AreEqual(ModuleBaseId, secondResult);
                // The late response is still delivered.
                Assert.HasCount(2, com.Receive);
            }
            finally
            {
                com.Stop();
                await loop;
            }
        }

        [TestMethod, Timeout(5000), TestCategory("UC9-nominal")]
        public async Task UC9_RequestBaseIdAsync_BaseIdSetWhilePending_KeepsItOverTheModuleResponse()
        {
            // Arrange
            byte[] manualId = [0xFF, 0x80, 0x00, 0x01];
            var com = new CommunicatorForTest { TimeProvider = new FakeTimeProvider() };
            var request = com.RequestBaseIdAsync();

            // Act
            com.GetFromSendQueue();
            com.BaseId = [.. manualId];
            SimulatedModule.Answer(com, ModuleBaseId);
            var baseId = await request.WaitAsync(TimeSpan.FromSeconds(1));

            // Assert
            CollectionAssert.AreEqual(manualId, baseId);
            CollectionAssert.AreEqual(manualId, com.BaseId);
            // The response is still delivered.
            Assert.HasCount(1, com.Receive);
        }

        [TestMethod, Timeout(5000), TestCategory("UC9-nominal")]
        public async Task UC9_RequestBaseIdAsync_BaseIdSetWhilePendingAndSilentModule_EndsAtOnceWithIt()
        {
            // Arrange
            byte[] manualId = [0xFF, 0x80, 0x00, 0x01];
            var com = new CommunicatorForTest { TimeProvider = new FakeTimeProvider() };
            var request = com.RequestBaseIdAsync();

            // Act: the clock never advances, so only the value set by hand can end the request.
            com.BaseId = [.. manualId];

            // Assert
            CollectionAssert.AreEqual(manualId, await request.WaitAsync(TimeSpan.FromSeconds(1)));
        }

        [TestMethod, Timeout(5000), TestCategory("UC9-E2")]
        public async Task UC9_RequestBaseIdAsync_ResponseBeforeTheCommandIsWritten_StaysPending()
        {
            // Arrange
            byte[] earlyId = [0xFF, 0x80, 0x00, 0x01];
            var com = new CommunicatorForTest { TimeProvider = new FakeTimeProvider() };
            var request = com.RequestBaseIdAsync();

            // Act
            SimulatedModule.Answer(com, earlyId);
            var pendingAfterEarlyResponse = !request.IsCompleted;
            com.GetFromSendQueue();
            SimulatedModule.Answer(com, ModuleBaseId);

            // Assert
            Assert.IsTrue(pendingAfterEarlyResponse);
            CollectionAssert.AreEqual(ModuleBaseId, await request.WaitAsync(TimeSpan.FromSeconds(1)));
            // The early response is still delivered.
            Assert.HasCount(2, com.Receive);
        }

        [TestMethod, Timeout(5000), TestCategory("UC9-nominal")]
        public async Task UC9_RequestBaseIdAsync_ResponseReadDuringTheWrite_EndsOnceTheCommandIsWritten()
        {
            // Arrange
            Task<List<byte>?>? request = null;
            var endedDuringTheWrite = true;
            SimulatedSerialCommunicator com = null!;
            com = new SimulatedSerialCommunicator
            {
                TimeProvider = new FakeTimeProvider(),
                DuringWrite = () =>
                {
                    com.SimulateData(SimulatedModule.BaseIdResponse(ModuleBaseId));
                    endedDuringTheWrite = request!.IsCompleted;
                },
            };
            request = com.RequestBaseIdAsync();

            // Act
            var loop = Task.Run(com.Run);
            try
            {
                var baseId = await request.WaitAsync(TimeSpan.FromSeconds(2));

                // Assert
                Assert.IsFalse(endedDuringTheWrite);
                CollectionAssert.AreEqual(ModuleBaseId, baseId);
            }
            finally
            {
                com.Stop();
                await loop;
            }
        }

        [TestMethod, Timeout(5000), TestCategory("UC9-E2")]
        [DataRow(new byte[] { 0x00, 0x12 }, DisplayName = "bytes before the sync byte")]
        [DataRow(new byte[] { 0x55, 0x00, 0x01, 0x00, 0x02, 0x00 }, DisplayName = "wrong header checksum")]
        [DataRow(new byte[] { 0x55, 0x00, 0x01, 0x00, 0x02, 0x65, 0x00, 0xFF }, DisplayName = "wrong data checksum")]
        public async Task UC9_RequestBaseIdAsync_ResponseReadAfterAResynchronization_StaysPending(byte[] unreadable)
        {
            // Arrange
            byte[] otherId = [0xFF, 0x80, 0x00, 0x01];
            var com = new CommunicatorForTest { TimeProvider = new FakeTimeProvider() };
            var request = com.RequestBaseIdAsync();
            com.GetFromSendQueue();
            com.Buffer.AddRange(unreadable);
            com.Parse();

            // Act
            SimulatedModule.Answer(com, otherId);
            var pendingAfterResynchronization = !request.IsCompleted;
            SimulatedModule.Answer(com, ModuleBaseId);

            // Assert
            Assert.IsTrue(pendingAfterResynchronization);
            CollectionAssert.AreEqual(ModuleBaseId, await request.WaitAsync(TimeSpan.FromSeconds(1)));
            Assert.HasCount(2, com.Receive);
        }

        [TestMethod, Timeout(5000), TestCategory("UC9-E2")]
        public async Task UC9_RequestBaseIdAsync_ResponseReadAfterAFrameCutBySilence_StaysPending()
        {
            // Arrange
            byte[] otherId = [0xFF, 0x80, 0x00, 0x01];
            var clock = new FakeTimeProvider();
            var com = new SimulatedSerialCommunicator { TimeProvider = clock };
            var request = com.RequestBaseIdAsync();
            com.GetFromSendQueue();
            com.SimulateData(RadioFrame(0x0A)[..8]);
            clock.Advance(TimeSpan.FromMilliseconds(101));

            // Act
            com.SimulateData(SimulatedModule.BaseIdResponse(otherId));
            var pendingAfterTheSilence = !request.IsCompleted;
            com.SimulateData(SimulatedModule.BaseIdResponse(ModuleBaseId));

            // Assert
            Assert.IsTrue(pendingAfterTheSilence);
            CollectionAssert.AreEqual(ModuleBaseId, await request.WaitAsync(TimeSpan.FromSeconds(1)));
            Assert.HasCount(2, com.Receive);
        }

        private static async Task AssertIgnoredResponse(byte returnCode, byte[] data)
        {
            // Arrange
            var clock = new FakeTimeProvider();
            var com = new CommunicatorForTest { TimeProvider = clock };
            var request = com.RequestBaseIdAsync();
            com.GetFromSendQueue();

            // Act
            com.Buffer.AddRange(Esp3.Frame(PACKET.RESPONSE, [returnCode, .. data]));
            com.Parse();
            clock.Advance(TimeSpan.FromSeconds(10) - TimeSpan.FromMilliseconds(1));
            var pendingJustBefore = !request.IsCompleted;
            clock.Advance(TimeSpan.FromMilliseconds(1));

            // Assert
            Assert.IsTrue(pendingJustBefore);
            Assert.IsNull(await request.WaitAsync(TimeSpan.FromSeconds(1)));
            Assert.IsNull(com.BaseId);
            Assert.HasCount(1, com.Receive);
        }

        private static byte[] RadioFrame(byte value) =>
            Esp3.Frame(PACKET.RADIO, [0xF6, value, 0x01, 0x81, 0xB7, 0x44, 0x30], [0x01, 0xFF, 0xFF, 0xFF, 0xFF, 0x2D, 0x00]);
    }

    /// <summary>
    /// The EnOcean module at the other end of the link.
    /// </summary>
    internal static class SimulatedModule
    {
        public static byte[] BaseIdResponse(byte[] baseId) =>
            Esp3.Frame(PACKET.RESPONSE, [(byte)RETURN_CODE.OK, .. baseId]);

        public static void Answer(Communicator com, byte[] baseId)
        {
            com.Buffer.AddRange(BaseIdResponse(baseId));
            com.Parse();
        }
    }
}
