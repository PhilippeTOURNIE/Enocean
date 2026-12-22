using Enocean.Core.Constants;
using System.Xml.Serialization;

namespace Enocean.Core.EEps
{
    /// <summary>
    /// Read-only content of EEP.xml, shared by decoding and discovery.
    /// </summary>
    internal sealed class EepCatalog
    {
        public static readonly Lazy<EepCatalog> Default = new(() =>
        {
            using var stream = new FileStream("EEP.xml", FileMode.Open, FileAccess.Read, FileShare.Read);
            return Load(stream);
        });

        private readonly Dictionary<(RORG Rorg, int Func, int Type), Profile> _profiles;

        private EepCatalog(List<Telegram> telegrams)
        {
            Telegrams = telegrams;
            _profiles = (from telegram in telegrams
                         from function in telegram.Profiles
                         from profile in function.Profile
                         select (Key: ((RORG)Utils.FromHexStringToInt(telegram.Rorg!),
                                       Utils.FromHexStringToInt(function.Func!),
                                       Utils.FromHexStringToInt(profile.Type!)),
                                 Profile: profile))
                        .ToDictionary(entry => entry.Key, entry => entry.Profile);
        }

        public IReadOnlyList<Telegram> Telegrams { get; }

        public static EepCatalog Load(Stream stream)
        {
            var document = new XmlSerializer(typeof(Telegrams)).Deserialize(stream) as Telegrams
                ?? throw new InvalidDataException("EEP.xml holds no telegrams.");

            return new EepCatalog(document.Telegram);
        }

        public Profile? Find(RORG rorg, int func, int type)
        {
            return _profiles.GetValueOrDefault((rorg, func, type));
        }
    }
}
