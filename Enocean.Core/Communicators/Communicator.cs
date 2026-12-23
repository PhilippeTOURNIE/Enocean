using Enocean.Core.Constants;
using Enocean.Core.Packets;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace Enocean.Core.Communicators
{
    /// <summary>
    ///   Communicator base-class for EnOcean.
    ///   Not to be used directly, only serves as base class for SerialCommunicator etc.
    /// </summary>
    public abstract class Communicator
    {
        protected ILogger? logger;
        // Declare the delegate (if using non-generic pattern).
        public delegate void StopFlageEventHandler(object sender, EventArgs e);

        // Declare the event.
        public event StopFlageEventHandler? StopFlagEvent;
        private int _stopRequested;
        /// <summary>
        /// Longest wait of an idle loop: a packet enqueued straight into <see cref="Transmit"/> raises no signal.
        /// </summary>
        private static readonly TimeSpan IdleWait = TimeSpan.FromMilliseconds(25);
        private readonly object _sendSignal = new();
        protected List<byte> _Buffer;
        protected readonly ConcurrentQueue<Packet> _Transmit;
        protected readonly ConcurrentQueue<Packet> _Receive;
        protected readonly Action<Packet>? _Callback;
        protected List<byte>? _BaseId;
        public bool _TeachIn;

        /// <summary>
        /// Packets waiting to be sent, safe to fill and empty from several threads.
        /// </summary>
        public ConcurrentQueue<Packet> Transmit => _Transmit;
        /// <summary>
        /// Received packets when no callback is set, safe to consume while frames are parsed.
        /// </summary>
        public ConcurrentQueue<Packet> Receive => _Receive;
        public List<byte> Buffer { get => _Buffer; set => _Buffer = value; }
        /// <summary>
        /// True once a stop has been requested.
        /// </summary>
        public bool StopFlag => Volatile.Read(ref _stopRequested) != 0;

        public bool TeachIn { get => _TeachIn; set => _TeachIn = value; }

        public Communicator(Action<Packet>? callback = null, bool teachIn = true)
        {

            //  Create an event to stop the thread
            _Buffer = new List<byte>();
            _Transmit = new ConcurrentQueue<Packet>();
            _Receive = new ConcurrentQueue<Packet>();
            // Set the callback method
            _Callback = callback;
            // Internal variable for the Base ID of the module.
            _BaseId = null;
            //  Should new messages be learned automatically? Defaults to True.
            // TODO: Not sure if we should use CO_WR_LEARNMODE??
            _TeachIn = teachIn;
        }

        public Packet? GetFromSendQueue()
        {
            // Get message from send queue, if one exists
            if (!_Transmit.TryDequeue(out var packet))
            {
                return null;
            }

            logger?.LogInformation("Sending packet");
            logger?.LogDebug(packet.ToString());
            return packet;
        }

        /// <summary>
        /// Blocks while there is nothing to send and no stop requested, for <see cref="IdleWait"/> at most.
        /// </summary>
        private protected void WaitForPacket()
        {
            lock (_sendSignal)
            {
                // Read under the lock: a signal raised between these reads and the wait cannot be lost.
                if (_Transmit.IsEmpty && !StopFlag)
                {
                    Monitor.Wait(_sendSignal, IdleWait);
                }
            }
        }

        private void SignalSender()
        {
            lock (_sendSignal)
            {
                Monitor.PulseAll(_sendSignal);
            }
        }

        public bool Send(Packet packet)
        {
            if (packet == null)
            {
                logger?.LogError("Object to send must be an instance of Packet");
                return false;
            }
            _Transmit.Enqueue(packet);
            SignalSender();
            return true;
        }
        /// <summary>
        /// Requests a stop, from any thread. Only the first request raises <see cref="StopFlagEvent"/>.
        /// </summary>
        public void Stop()
        {
            // Only the first request raises the event, whichever thread makes it.
            if (Interlocked.Exchange(ref _stopRequested, 1) == 0)
            {
                SignalSender();
                StopFlagEvent?.Invoke(this, new EventArgs());
            }
        }

        /// <summary>
        /// Consumes every complete frame of <see cref="Buffer"/>, rejected ones included, and hands each valid
        /// packet to the callback or to <see cref="Receive"/>.
        /// </summary>
        /// <returns><see cref="PARSE_RESULT.INCOMPLETE"/> once no complete frame remains.</returns>
        public PARSE_RESULT Parse()
        {
            // Parses messages and puts them to receive queue
            // Loop while we get new messages
            while (true)
            {
                var (status, buffer, packet) = Packet.ParseMsg(_Buffer);
                // Keep only the remainder whatever the status, as the Python reference does: a rejected frame
                // or a throwing callback must not make the same bytes be parsed again.
                _Buffer = buffer;
                // If message is incomplete -> break the loop
                if (status == PARSE_RESULT.INCOMPLETE)
                {
                    return status;
                }

                // If message is OK, add it to receive queue or send to the callback method
                if (status == PARSE_RESULT.OK && packet != null)
                {
                    Deliver(packet);
                }
            }
        }

        private void Deliver(Packet packet)
        {
            packet.Received = DateTime.Now;

            if (packet is UTETeachInPacket teachInPacket && _TeachIn && _BaseId != null)
            {
                var responsePacket = teachInPacket.CreateResponsePacket(_BaseId);
                logger?.LogInformation($"Sending response to UTE teach-in. {responsePacket.SenderToHex}");
                Send(responsePacket);
            }

            if (_Callback == null)
            {
                _Receive.Enqueue(packet);
            }
            else
            {
                _Callback(packet);
            }

            logger?.LogDebug(packet.ToString());
        }

        public List<byte>? BaseId
        {
            get
            {
                // Fetches Base ID from the transmitter, if required. Otherwise returns the currently set Base ID.
                // If base id is already set, return it.
                if (_BaseId != null)
                {
                    return _BaseId;
                }

                // A response does not name its request: one received before the request cannot be its answer.
                // By reference: two packets with the same bytes are equal.
                var receivedBefore = new HashSet<Packet>(_Receive, ReferenceEqualityComparer.Instance);

                // Send COMMON_COMMAND 0x08, CO_RD_IDBASE request to the module
                Send(new Packet(PACKET.COMMON_COMMAND, new List<byte> { 0x08 }));

                // Loop over 10 times, to make sure we catch the response.
                // Thanks to timeout, shouldn't take more than a second.
                // Unfortunately, all other messages received during this time are ignored.
                for (int i = 0; i < 10; i++)
                {
                    if (!_Receive.TryDequeue(out var packet))
                    {
                        // Queue is empty, continue to the next iteration
                        continue;
                    }
                    // We're only interested in responses to the request in question.
                    if (packet.PacketType == PACKET.RESPONSE && packet is ResponsePacket && ((ResponsePacket)packet).Response == (int)RETURN_CODE.OK && ((ResponsePacket)packet).ResponseData.Count == 4 && !receivedBefore.Contains(packet))
                    {
                        // Base ID is set in the response data.
                        _BaseId = ((ResponsePacket)packet).ResponseData;
                        // Put packet back to the Queue, so the user can also react to it if required...
                        _Receive.Enqueue(packet);
                        break;
                    }
                    // Put other packets back to the Queue.
                    _Receive.Enqueue(packet);
                    Thread.Sleep(1000); // Simulate timeout
                }
                // Return the current Base ID (might be null).
                return _BaseId;
            }
            set
            {
                // Sets the Base ID manually, only for testing purposes. '''
                _BaseId = value;
            }
        }

    }
}
