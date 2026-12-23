using Enocean.Core;
using Enocean.Core.Constants;

namespace Enocean.Benchmarks;

/// <summary>
/// ESP3 frames of 24 bytes (10 data, 7 optional), drawn from a fixed seed.
/// </summary>
internal static class Frames
{
    /// <summary>A5 data telegrams: DB0.3 set, so no teach-in decoding.</summary>
    public static List<byte> Radio(int count) => Build(PACKET.RADIO_ERP1, count);

    /// <summary>Same bytes under a packet type without its own decoding.</summary>
    public static List<byte> Undecoded(int count) => Build(PACKET.COMMON_COMMAND, count);

    private static List<byte> Build(PACKET type, int count)
    {
        var random = new Random(202612231);
        var frames = new List<byte>(count * 24);
        for (var rank = 0; rank < count; rank++)
        {
            var values = new byte[8];
            random.NextBytes(values);
            byte[] header = [0x00, 0x0A, 0x07, (byte)type];
            byte[] body =
            [
                0xA5, values[0], values[1], values[2], (byte)(values[3] | 0x08), values[4], values[5], values[6], values[7], 0x00,
                0x01, 0xFF, 0xFF, 0xFF, 0xFF, 0x2D, 0x00
            ];
            frames.AddRange([0x55, .. header, CRC8.Calc(header), .. body, CRC8.Calc(body)]);
        }

        return frames;
    }
}
