using Enocean.Core.Constants;

namespace Enocean.Test
{
    /// <summary>
    /// ESP3 frames built without the library: a wrong CRC or length in Enocean.Core cannot hide in the expected bytes.
    /// </summary>
    internal static class Esp3
    {
        /// <summary>Data telegram A5 (DB0.3 set: no teach-in), one 0x55 inside the data.</summary>
        public static readonly byte[] RadioData = [0xA5, 0x00, 0x00, 0x55, 0x08, 0x01, 0x81, 0xB7, 0x44, 0x00];

        public static readonly byte[] RadioOptional = [0x01, 0xFF, 0xFF, 0xFF, 0xFF, 0x2D, 0x00];

        /// <summary>Bytes without any sync byte, its neighbours included.</summary>
        public static readonly byte[] Noise = [0x00, 0x54, 0x56, 0xFF];

        /// <summary>CRC8, polynomial 0x07, computed bit by bit.</summary>
        public static byte Crc(IEnumerable<byte> bytes)
        {
            var crc = 0;
            foreach (var value in bytes)
            {
                crc ^= value;
                for (var bit = 0; bit < 8; bit++)
                {
                    crc = ((crc & 0x80) != 0 ? (crc << 1) ^ 0x07 : crc << 1) & 0xFF;
                }
            }

            return (byte)crc;
        }

        public static byte[] Frame(PACKET type, byte[] data, byte[]? optional = null)
        {
            optional ??= [];
            byte[] header = [(byte)(data.Length >> 8), (byte)data.Length, (byte)optional.Length, (byte)type];
            byte[] body = [.. data, .. optional];
            return [0x55, .. header, Crc(header), .. body, Crc(body)];
        }

        public static byte[] RadioFrame() => Frame(PACKET.RADIO_ERP1, RadioData, RadioOptional);

        /// <summary>The frame with one byte changed.</summary>
        public static byte[] Corrupt(byte[] frame, int index)
        {
            byte[] corrupted = [.. frame];
            corrupted[index] ^= 0x01;
            return corrupted;
        }

        public static byte[] Random(int seed, int length)
        {
            var bytes = new byte[length];
            new System.Random(seed).NextBytes(bytes);
            return bytes;
        }

        /// <summary>Zeroes after the first byte: a valid teach-in position for 4BS and UTE.</summary>
        public static byte[] Payload(byte first, int length)
        {
            var data = new byte[length];
            if (length > 0)
            {
                data[0] = first;
            }

            return data;
        }

        public static string Hex(IEnumerable<byte> bytes) => BitConverter.ToString(bytes.ToArray()).Replace('-', ':');
    }
}
