using BenchmarkDotNet.Attributes;
using Enocean.Core.Communicators;
using Enocean.Core.Constants;
using Enocean.Core.Packets;

namespace Enocean.Benchmarks;

/// <summary>
/// One call of <see cref="Communicator.Parse"/> on a buffer holding several frames, without logger.
/// </summary>
public class CommunicatorParseBenchmarks
{
    private readonly CountingCommunicator _communicator = new();
    private List<byte> _tenFrames = [];
    private List<byte> _burst = [];

    [GlobalSetup]
    public void Setup()
    {
        _tenFrames = Frames.Radio(10);
        _burst = Frames.Radio(170);

        Check(_tenFrames, 10);
        Check(_burst, 170);
    }

    [Benchmark]
    public PARSE_RESULT M3_Parse_10Frames() => Parse(_tenFrames);

    [Benchmark]
    public PARSE_RESULT M4_Parse_170Frames() => Parse(_burst);

    // Parse never modifies the list it is given (locked by a test): the same one is handed over at each call,
    // so that no copy of it is measured.
    private PARSE_RESULT Parse(List<byte> buffer)
    {
        _communicator.Buffer = buffer;
        return _communicator.Parse();
    }

    // Parsed twice: a Parse that emptied the given list would otherwise be measured on an empty buffer.
    private void Check(List<byte> buffer, int frames)
    {
        var before = _communicator.Delivered;
        Parse(buffer);
        Parse(buffer);
        if (_communicator.Delivered - before != 2 * frames)
        {
            throw new InvalidOperationException($"Expected {2 * frames} packets, got {_communicator.Delivered - before}.");
        }
    }

    private sealed class CountingCommunicator : Communicator
    {
        private readonly Counter _counter;

        public CountingCommunicator() : this(new Counter())
        {
        }

        private CountingCommunicator(Counter counter) : base(counter.Add) => _counter = counter;

        public long Delivered => _counter.Count;

        private sealed class Counter
        {
            public long Count { get; private set; }

            public void Add(Packet packet) => Count++;
        }
    }
}
