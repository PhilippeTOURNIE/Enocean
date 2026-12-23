using BenchmarkDotNet.Attributes;
using Enocean.Core.Communicators;
using Enocean.Core.Constants;
using Enocean.Core.Packets;
using Microsoft.Extensions.Logging;

namespace Enocean.Benchmarks;

/// <summary>
/// M1 with a logger whose minimum level is Warning. The logger of the library is static: BenchmarkDotNet runs
/// each case in its own process, so it does not reach the other benchmarks.
/// </summary>
public class LoggedParseMsgBenchmarks
{
    private List<byte> _radio = [];

    [GlobalSetup]
    public void Setup()
    {
        // The public way to plug a logger. The port is never opened.
        _ = new SerialCommunicator("BENCHMARK", logger: new WarningLogger());
        _radio = Frames.Radio(1);

        var (status, _, _) = Packet.ParseMsg(_radio);
        if (status != PARSE_RESULT.OK)
        {
            throw new InvalidOperationException($"Expected {PARSE_RESULT.OK}, got {status}.");
        }
    }

    [Benchmark]
    public (PARSE_RESULT, List<byte>, Packet?) M6_ParseMsg_RadioBs4Frame_WarningLogger() => Packet.ParseMsg(_radio);

    private sealed class WarningLogger : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Warning;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            // Nothing is written: a disabled level is dropped, and no error happens while measuring.
        }
    }
}
