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
        /// <summary>
        /// Longest wait for the response to a Base ID request.
        /// </summary>
        internal static readonly TimeSpan BaseIdTimeout = TimeSpan.FromSeconds(10);
        /// <summary>
        /// Clock measuring the silences of the link and the delay of a Base ID request, replaced in tests.
        /// </summary>
        internal TimeProvider TimeProvider { get; init; } = TimeProvider.System;
        private readonly object _sendSignal = new();
        private readonly object _baseIdLock = new();
        /// <summary>
        /// The Base ID request waiting for its response, shared by every caller; guarded by <see cref="_baseIdLock"/>.
        /// </summary>
        private TaskCompletionSource<List<byte>?>? _baseIdRequest;
        /// <summary>
        /// Ends the pending request after <see cref="BaseIdTimeout"/>; guarded by <see cref="_baseIdLock"/>.
        /// </summary>
        private ITimer? _baseIdTimer;
        /// <summary>
        /// Command of the pending request and how far it went to the link; guarded by <see cref="_baseIdLock"/>.
        /// </summary>
        private Packet? _baseIdCommand;
        private CommandProgress _baseIdProgress;
        /// <summary>
        /// Base ID read while the command was being written; guarded by <see cref="_baseIdLock"/>.
        /// </summary>
        private List<byte>? _baseIdReadDuringWrite;
        /// <summary>
        /// True from the loss of the frame boundaries to the next valid frame; used by the receiving thread only.
        /// </summary>
        private protected bool _resynchronizing;

        private enum CommandProgress { Queued, BeingWritten, Written }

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

        /// <summary>
        /// Whether a UTE teach-in query is answered, once the Base ID is known. Active by default without a
        /// callback; with a callback, inactive until set to true.
        /// </summary>
        public bool TeachIn { get => _TeachIn; set => _TeachIn = value; }

        /// <param name="callback">Receives each packet; without it they are queued in <see cref="Receive"/>.</param>
        /// <param name="teachIn">Initial value of <see cref="TeachIn"/>; null for its default.</param>
        public Communicator(Action<Packet>? callback = null, bool? teachIn = null)
        {

            //  Create an event to stop the thread
            _Buffer = new List<byte>();
            _Transmit = new ConcurrentQueue<Packet>();
            _Receive = new ConcurrentQueue<Packet>();
            // Set the callback method
            _Callback = callback;
            // Internal variable for the Base ID of the module.
            _BaseId = null;
            //  Should new messages be learned automatically? A teach-in response pairs a device: with a
            //  callback, the caller has to ask for it.
            // TODO: Not sure if we should use CO_WR_LEARNMODE??
            _TeachIn = teachIn ?? callback is null;
        }

        /// <summary>
        /// Takes the next packet to send, null when there is none. The caller writes it: a pending Base ID request
        /// considers its command as written from now on.
        /// </summary>
        public Packet? GetFromSendQueue()
        {
            var packet = TakeFromSendQueue();
            if (packet != null)
            {
                ConfirmWritten(packet);
            }

            return packet;
        }

        /// <summary>
        /// <see cref="GetFromSendQueue"/> for a caller which calls <see cref="ConfirmWritten"/> after the write.
        /// </summary>
        private protected Packet? TakeFromSendQueue()
        {
            // Get message from send queue, if one exists
            if (!_Transmit.TryDequeue(out var packet))
            {
                return null;
            }

            logger?.LogInformation("Sending packet");
            logger?.LogDebug(packet.ToString());
            lock (_baseIdLock)
            {
                if (packet == _baseIdCommand)
                {
                    _baseIdProgress = CommandProgress.BeingWritten;
                }
            }

            return packet;
        }

        /// <summary>
        /// Records that a taken packet is on the link: from now on a response can end the Base ID request it asks.
        /// </summary>
        private protected void ConfirmWritten(Packet packet)
        {
            TaskCompletionSource<List<byte>?>? request;
            List<byte>? baseId;
            lock (_baseIdLock)
            {
                if (packet != _baseIdCommand)
                {
                    return;
                }

                _baseIdProgress = CommandProgress.Written;
                request = _baseIdRequest;
                baseId = _baseIdReadDuringWrite;
            }

            if (baseId != null)
            {
                EndBaseIdRequest(baseId, request);
            }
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
        /// A pending Base ID request ends without a Base ID.
        /// </summary>
        public void Stop()
        {
            // Only the first request raises the event, whichever thread makes it.
            if (Interlocked.Exchange(ref _stopRequested, 1) == 0)
            {
                SignalSender();
                EndBaseIdRequest(null);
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
                // Bytes before the sync byte are about to be skipped.
                if (_Buffer.Count > 0 && _Buffer[0] != 0x55)
                {
                    _resynchronizing = true;
                }

                var (status, buffer, packet) = Packet.ParseMsg(_Buffer);
                // Keep only the remainder whatever the status, as the Python reference does: a rejected frame
                // or a throwing callback must not make the same bytes be parsed again.
                _Buffer = buffer;
                // If message is incomplete -> break the loop
                if (status == PARSE_RESULT.INCOMPLETE)
                {
                    return status;
                }

                if (status == PARSE_RESULT.CRC_MISMATCH)
                {
                    _resynchronizing = true;
                }

                // If message is OK, add it to receive queue or send to the callback method
                if (status == PARSE_RESULT.OK && packet != null)
                {
                    var resynchronized = _resynchronizing;
                    // Before the delivery: the callback may throw.
                    _resynchronizing = false;
                    Deliver(packet, resynchronized);
                }
            }
        }

        private void Deliver(Packet packet, bool resynchronized)
        {
            packet.Received = DateTime.Now;
            // Before the callback, which may be slow or throw.
            if (!resynchronized)
            {
                CompleteBaseIdRequest(packet);
            }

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

            TaskCompletionSource<List<byte>?>? request;
            lock (_baseIdLock)
            {
                if (_baseIdProgress == CommandProgress.BeingWritten)
                {
                    _baseIdReadDuringWrite ??= response.ResponseData;
                }

                if (_baseIdProgress != CommandProgress.Written)
                {
                    return;
                }

                request = _baseIdRequest;
            }

            EndBaseIdRequest(response.ResponseData, request);
        }

        /// <summary>
        /// Ends the pending request, if any, with this Base ID or without one. Response, delay, stop and a value set
        /// by hand may race: only the first one finds the request. <paramref name="expected"/> keeps a late timer off a newer request.
        /// </summary>
        private void EndBaseIdRequest(List<byte>? baseId, object? expected = null)
        {
            TaskCompletionSource<List<byte>?> request;
            lock (_baseIdLock)
            {
                if (_baseIdRequest is null || (expected != null && expected != _baseIdRequest))
                {
                    return;
                }

                request = DetachBaseIdRequest()!;
                if (baseId != null)
                {
                    _BaseId = baseId;
                }
            }

            request.SetResult(baseId);
        }

        /// <summary>
        /// Removes the pending request and its timer; to call under <see cref="_baseIdLock"/>. The caller gives the
        /// result once the lock is released.
        /// </summary>
        private TaskCompletionSource<List<byte>?>? DetachBaseIdRequest()
        {
            var request = _baseIdRequest;
            _baseIdRequest = null;
            _baseIdTimer?.Dispose();
            _baseIdTimer = null;
            _baseIdCommand = null;
            _baseIdProgress = CommandProgress.Queued;
            _baseIdReadDuringWrite = null;
            return request;
        }

        /// <summary>
        /// Gives the Base ID of the module without blocking, asking the module for it if it is not known yet.
        /// The request is sent by the processing loop and its response also reaches the callback or
        /// <see cref="Receive"/>. A response ends the request only once the command is written (one read during the
        /// write is kept until then), and not if it is the first frame read after a resynchronization (bytes skipped,
        /// wrong checksum, frame cut by a silence): after a null result, call again. Calls made while a request is
        /// pending share it. Do not wait for the result inside the callback: it runs while receiving.
        /// </summary>
        /// <returns>The 4 bytes of the Base ID, or the value set in <see cref="BaseId"/> meanwhile; null without a valid response within 10 s of the request, or on stop.</returns>
        public Task<List<byte>?> RequestBaseIdAsync()
        {
            TaskCompletionSource<List<byte>?> request;
            Packet command;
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
                _baseIdTimer = TimeProvider.CreateTimer(
                    pending => EndBaseIdRequest(null, pending), request, BaseIdTimeout, Timeout.InfiniteTimeSpan);
                // COMMON_COMMAND 0x08: CO_RD_IDBASE.
                command = _baseIdCommand = new Packet(PACKET.COMMON_COMMAND, [0x08]);
            }

            Send(command);
            // Read after the request is registered: either Stop() sees the request or this sees the stop.
            if (StopFlag)
            {
                EndBaseIdRequest(null, request);
            }

            return request.Task;
        }

        /// <summary>
        /// Base ID of the module, null while unknown. Reading it sends nothing: see <see cref="RequestBaseIdAsync"/>.
        /// A value set by hand wins over the module: a pending request ends with it, and the response received
        /// afterwards does not replace it.
        /// </summary>
        public List<byte>? BaseId
        {
            get => _BaseId;
            // Sets the Base ID manually, only for testing purposes.
            set
            {
                TaskCompletionSource<List<byte>?>? request = null;
                lock (_baseIdLock)
                {
                    _BaseId = value;
                    if (value != null)
                    {
                        request = DetachBaseIdRequest();
                    }
                }

                request?.SetResult(value);
            }
        }

    }
}
