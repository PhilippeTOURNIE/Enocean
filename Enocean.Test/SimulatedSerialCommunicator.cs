using Enocean.Core.Communicators;
using Enocean.Core.Packets;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;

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
        private int _loopThreadId;

        public SimulatedSerialCommunicator(Action<Packet>? callback = null) : base("SIMULATED", callback)
        {
        }

        public ConcurrentQueue<byte[]> Written { get; } = new();

        public Task FirstWrite => _firstWrite.Task;

        /// <summary>
        /// <see cref="Stopwatch"/> timestamp of the first write, valid once <see cref="FirstWrite"/> has completed.
        /// </summary>
        public long FirstWriteTimestamp => Volatile.Read(ref _firstWriteTimestamp);

        /// <summary>
        /// Processor time used so far by the thread running the loop, valid from <see cref="FirstWrite"/> until the loop ends.
        /// The rest of the test process (just-in-time compiler, garbage collector, test host) is not counted.
        /// </summary>
        public TimeSpan LoopProcessorTime()
        {
            var id = Volatile.Read(ref _loopThreadId);
            using var process = Process.GetCurrentProcess();
            return process.Threads.Cast<ProcessThread>().Single(thread => thread.Id == id).TotalProcessorTime;
        }

        public bool FailOnWrite { get; init; }

        public bool FailOnRead { get; init; }

        /// <summary>
        /// Runs while a frame is being written, before the write returns.
        /// </summary>
        public Action? DuringWrite { get; init; }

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
            Interlocked.CompareExchange(ref _loopThreadId, CurrentSystemThreadId(), 0);
            Written.Enqueue(frame);
            _firstWrite.TrySetResult();
            DuringWrite?.Invoke();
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

        /// <summary>
        /// Identifier of the calling thread as <see cref="ProcessThread.Id"/> gives it: Windows or Linux only.
        /// </summary>
        private static int CurrentSystemThreadId() => OperatingSystem.IsWindows()
            ? (int)GetCurrentThreadId()
            : int.Parse(Path.GetFileName(new FileInfo("/proc/thread-self").LinkTarget!));

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();
    }
}
