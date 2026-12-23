using Enocean.Core.Constants;
using System.Xml;
using System.Xml.Serialization;

namespace Enocean.Core.EEps
{
    /// <summary>
    /// Read-only content of EEP.xml, embedded in the library, shared by decoding and discovery.
    /// </summary>
    internal sealed class EepCatalog
    {
        public static readonly Lazy<EepCatalog> Default = new(() =>
        {
            using var stream = typeof(EepCatalog).Assembly.GetManifestResourceStream("EEP.xml");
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

        /// <exception cref="InvalidDataException">The content is absent, truncated or holds no telegram.</exception>
        public static EepCatalog Load(Stream? stream)
        {
            if (stream is null)
            {
                throw new InvalidDataException("EEP.xml is missing from the library.");
            }

            Telegrams? document;
            try
            {
                document = new XmlSerializer(typeof(Telegrams)).Deserialize(stream) as Telegrams;
            }
            catch (Exception e) when (e is InvalidOperationException or XmlException)
            {
                throw new InvalidDataException("EEP.xml cannot be read.", e);
            }

            if (document is null || document.Telegram.Count == 0)
            {
                throw new InvalidDataException("EEP.xml holds no telegrams.");
            }

            return new EepCatalog(document.Telegram);
        }

        public Profile? Find(RORG rorg, int func, int type)
        {
            return _profiles.GetValueOrDefault((rorg, func, type));
        }
    }
}
