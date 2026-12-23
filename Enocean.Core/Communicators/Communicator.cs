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
        private readonly object _baseIdLock = new();
        /// <summary>
        /// The Base ID request waiting for its response, shared by every caller; guarded by <see cref="_baseIdLock"/>.
        /// </summary>
        private TaskCompletionSource<List<byte>?>? _baseIdRequest;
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
            // Before the callback, which may be slow or throw.
            CompleteBaseIdRequest(packet);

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

        /// <summary>
        /// Takes the Base ID from the response to the pending request, if this packet is one.
        /// </summary>
        private void CompleteBaseIdRequest(Packet packet)
        {
            if (packet is not ResponsePacket { Response: (int)RETURN_CODE.OK, ResponseData.Count: 4 } response)
            {
                return;
            }

            TaskCompletionSource<List<byte>?> request;
            lock (_baseIdLock)
            {
                if (_baseIdRequest is null)
                {
                    return;
                }

                request = _baseIdRequest;
                _baseIdRequest = null;
                _BaseId = response.ResponseData;
            }

            request.SetResult(response.ResponseData);
        }

        /// <summary>
        /// Gives the Base ID of the module without blocking, asking the module for it if it is not known yet.
        /// The request is sent by the processing loop and its response also reaches the callback or
        /// <see cref="Receive"/>. Calls made while a request is pending share it. Do not wait for the result
        /// inside the callback: it runs while receiving.
        /// </summary>
        public Task<List<byte>?> RequestBaseIdAsync()
        {
            TaskCompletionSource<List<byte>?> request;
            lock (_baseIdLock)
            {
                if (_BaseId != null)
                {
                    return Task.FromResult<List<byte>?>(_BaseId);
                }

                if (_baseIdRequest != null)
                {
                    return _baseIdRequest.Task;
                }

                // Asynchronous continuations: the caller's code must not run on the receiving thread.
                request = _baseIdRequest = new(TaskCreationOptions.RunContinuationsAsynchronously);
            }

            // COMMON_COMMAND 0x08: CO_RD_IDBASE.
            Send(new Packet(PACKET.COMMON_COMMAND, [0x08]));
            return request.Task;
        }

        /// <summary>
        /// Base ID of the module, null while unknown. Reading it sends nothing: see <see cref="RequestBaseIdAsync"/>.
        /// </summary>
        public List<byte>? BaseId
        {
            get => _BaseId;
            // Sets the Base ID manually, only for testing purposes.
            set => _BaseId = value;
        }

    }
}
