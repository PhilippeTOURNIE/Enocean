using Enocean.Core.Communicators;
using Enocean.Core.Packets;
using System.Collections.Concurrent;
using System.Diagnostics;

namespace Enocean.Test
{
    /// <summary>
    /// SerialCommunicator whose link is simulated in memory: no serial port is ever opened.
    /// </summary>
    internal sealed class SimulatedSerialCommunicator : SerialCommunicator
    {
        private readonly TaskCompletionSource _firstWrite = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private byte[] _incoming = [];
        private long _firstWriteTimestamp;

        public SimulatedSerialCommunicator(Action<Packet>? callback = null) : base("SIMULATED", callback)
        {
        }

        public ConcurrentQueue<byte[]> Written { get; } = new();

        public Task FirstWrite => _firstWrite.Task;

        /// <summary>
        /// <see cref="Stopwatch"/> timestamp of the first write, valid once <see cref="FirstWrite"/> has completed.
        /// </summary>
        public long FirstWriteTimestamp => Volatile.Read(ref _firstWriteTimestamp);

        public bool FailOnWrite { get; init; }

        public bool FailOnRead { get; init; }

        public void SimulateData(byte[] data)
        {
            _incoming = data;
            HandleDataReceived();
        }

        protected override void WriteFrame(byte[] frame)
        {
            if (FailOnWrite)
            {
                throw new IOException("Simulated write error");
            }

            Interlocked.CompareExchange(ref _firstWriteTimestamp, Stopwatch.GetTimestamp(), 0);
            Written.Enqueue(frame);
            _firstWrite.TrySetResult();
        }

        protected override byte[] ReadAvailable()
        {
            if (FailOnRead)
            {
                throw new IOException("Simulated read error");
            }

            var data = _incoming;
            _incoming = [];
            return data;
        }
    }
}
