using Enocean.Core.Communicators;
using Enocean.Core.Constants;
using Enocean.Core.Packets;

namespace Enocean.Test
{
    /// <summary>
    /// Only a response received after the CO_RD_IDBASE request answers it.
    /// </summary>
    [TestClass]
    [TestCategory("BUG-202612231624")]
    public class BaseIdRequestTest
    {
        // About 2 s per case: the getter pauses 1 s after each packet that is not the answer.
        [TestMethod, Timeout(10_000)]
        [DataRow(new byte[] { 0xFF, 0x87, 0xCA, 0x00 }, DisplayName = "another Base ID")]
        [DataRow(new byte[] { 0xFF, 0x80, 0x00, 0x01 }, DisplayName = "same bytes as the earlier response")]
        public async Task BaseId_ResponseAlreadyInTheQueue_TakesTheOneReceivedAfterTheRequest(byte[] answeredId)
        {
            // Arrange
            var com = new CommunicatorForTest();
            com.Buffer.AddRange(SimulatedModule.BaseIdResponse([0xFF, 0x80, 0x00, 0x01]));
            com.Parse();
            var earlier = com.Receive.Single();
            var answering = SimulatedModule.AnswerNextRequest(com, answeredId);

            // Act
            var baseId = com.BaseId;

            // Assert
            await answering;
            Assert.HasCount(2, com.Receive);
            Assert.AreEqual(1, com.Receive.Count(packet => ReferenceEquals(packet, earlier)));
            var answer = (ResponsePacket)com.Receive.Single(packet => !ReferenceEquals(packet, earlier));
            CollectionAssert.AreEqual(answeredId, baseId);
            // Same list, not only same bytes: tells the answer from an identical earlier response.
            Assert.AreSame(answer.ResponseData, baseId);
        }
    }

    /// <summary>
    /// The EnOcean module at the other end of the link, answering from its own thread.
    /// </summary>
    internal static class SimulatedModule
    {
        public static byte[] BaseIdResponse(byte[] baseId) =>
            Esp3.Frame(PACKET.RESPONSE, [(byte)RETURN_CODE.OK, .. baseId]);

        /// <summary>
        /// Sends the Base ID once a request is waiting in <see cref="Communicator.Transmit"/>, which must be empty
        /// at the call. The request stays there. The getter only waits while <see cref="Communicator.Receive"/>
        /// holds a packet: put one there first.
        /// </summary>
        public static Task AnswerNextRequest(Communicator com, byte[] baseId)
        {
            Assert.IsEmpty(com.Transmit);
            Assert.IsNotEmpty(com.Receive);

            return Task.Factory.StartNew(
                () =>
                {
                    Assert.IsTrue(SpinWait.SpinUntil(() => !com.Transmit.IsEmpty, TimeSpan.FromSeconds(5)), "no request");
                    com.Buffer.AddRange(BaseIdResponse(baseId));
                    com.Parse();
                },
                CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }
    }
}
