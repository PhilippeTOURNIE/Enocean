using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;

namespace Enocean.Test
{
    /// <summary>
    /// Enocean.Core loaded again in a fresh, non collectible load context: its statics are virgin,
    /// as in a new process. Its types differ from the referenced ones, hence the reflection.
    /// </summary>
    internal sealed class IsolatedCore
    {
        private readonly Assembly _core;

        public IsolatedCore()
        {
            var context = new AssemblyLoadContext(nameof(IsolatedCore), isCollectible: false);
            _core = context.LoadFromAssemblyPath(Path.Combine(AppContext.BaseDirectory, "Enocean.Core.dll"));
        }

        /// <summary>
        /// Creates a CO_RD_IDBASE command packet. The first call is the first packet of the context.
        /// </summary>
        public object NewPacket()
        {
            var packetType = System.Enum.ToObject(CoreType("Enocean.Core.Constants.PACKET"), 0x05);
            return Activator.CreateInstance(CoreType("Enocean.Core.Packets.Packet"), packetType, new List<byte> { 0x08 }, new List<byte>())!;
        }

        /// <summary>
        /// Calls packet.EEPObject.DiscoverFromRorg(rorg).
        /// </summary>
        public Dictionary<string, Dictionary<string, string>>? Discover(object packet, int rorg)
        {
            return (Dictionary<string, Dictionary<string, string>>?)InvokeDiscover(packet, Rorg(rorg));
        }

        /// <summary>
        /// Calls packet.EEPObject.DiscoverFromRorg(rorg, func, type).
        /// </summary>
        public string? Discover(object packet, int rorg, int func, int type)
        {
            return (string?)InvokeDiscover(packet, Rorg(rorg), func, type);
        }

        /// <summary>
        /// Parses the frame, decodes it with the profile and returns the raw value of each shortcut.
        /// </summary>
        public Dictionary<string, string?> Decode(byte[] frame, int func, int type)
        {
            var parseMsg = CoreType("Enocean.Core.Packets.Packet").GetMethod("ParseMsg")!;
            var parsed = (ITuple)parseMsg.Invoke(null, new object[] { frame.ToList() })!;
            var packet = parsed[2]!;
            var parseEep = packet.GetType().GetMethod("ParseEEP")!;
            var values = (IDictionary)parseEep.Invoke(packet, new object?[] { func, type, null, null })!;

            return values.Keys.Cast<string>().ToDictionary(
                key => key,
                key => (string?)values[key]!.GetType().GetProperty("raw_value")!.GetValue(values[key]));
        }

        private Type CoreType(string fullName) => _core.GetType(fullName, throwOnError: true)!;

        private object Rorg(int value) => System.Enum.ToObject(CoreType("Enocean.Core.Constants.RORG"), value);

        private static object? InvokeDiscover(object packet, params object[] arguments)
        {
            var eep = packet.GetType().GetProperty("EEPObject")!.GetValue(packet)!;
            var method = eep.GetType().GetMethod("DiscoverFromRorg", arguments.Select(a => a.GetType()).ToArray())!;
            return method.Invoke(eep, arguments);
        }
    }
}
