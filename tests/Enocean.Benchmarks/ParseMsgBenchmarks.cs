using BenchmarkDotNet.Attributes;
using Enocean.Core.Constants;
using Enocean.Core.Packets;

namespace Enocean.Benchmarks;

/// <summary>
/// One call of <see cref="Packet.ParseMsg"/>, without logger.
/// </summary>
public class ParseMsgBenchmarks
{
    private List<byte> _radio = [];
    private List<byte> _incompleteHeader = [];
    private List<byte> _undecoded = [];

    [GlobalSetup]
    public void Setup()
    {
        _radio = Frames.Radio(1);
        _incompleteHeader = _radio.GetRange(0, 2);
        _undecoded = Frames.Undecoded(1);

        Check(_radio, PARSE_RESULT.OK);
        Check(_incompleteHeader, PARSE_RESULT.INCOMPLETE);
        Check(_undecoded, PARSE_RESULT.OK);
    }

    [Benchmark]
    public (PARSE_RESULT, List<byte>, Packet?) M1_ParseMsg_RadioBs4Frame() => Packet.ParseMsg(_radio);

    [Benchmark]
    public (PARSE_RESULT, List<byte>, Packet?) M2_ParseMsg_IncompleteHeader() => Packet.ParseMsg(_incompleteHeader);

    [Benchmark]
    public (PARSE_RESULT, List<byte>, Packet?) M5_ParseMsg_UndecodedFrame() => Packet.ParseMsg(_undecoded);

    // A benchmark measuring a rejected frame by mistake must not run.
    private static void Check(List<byte> buffer, PARSE_RESULT expected)
    {
        var (status, _, _) = Packet.ParseMsg(buffer);
        if (status != expected)
        {
            throw new InvalidOperationException($"Expected {expected}, got {status}.");
        }
    }
}
