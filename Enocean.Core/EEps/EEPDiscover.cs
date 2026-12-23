using Enocean.Core.Constants;

namespace Enocean.Core.EEps
{
    public partial class EEP
    {
        /// <summary>
        /// Type descriptions of a RORG, grouped by func. Null for an unknown RORG.
        /// </summary>
        /// <exception cref="InvalidDataException">EEP.xml cannot be read.</exception>
        public Dictionary<string, Dictionary<string, string>>? DiscoverFromRorg(RORG rorg)
        {
            var telegram = catalog.Value.Telegrams.FirstOrDefault(t => (RORG)Utils.FromHexStringToInt(t.Rorg!) == rorg);
            if (telegram != null)
            {
                return telegram.Profiles.ToDictionary(
                     t => t.Func!,
                     t => t.Profile.ToDictionary(
                           profil => profil.Type!,
                           profil => profil.Description!));
            }

            return null;
        }
        /// <summary>
        /// Func and type descriptions of a profile; the func description alone for an unknown type.
        /// Null for an unknown RORG or func.
        /// </summary>
        /// <exception cref="InvalidDataException">EEP.xml cannot be read.</exception>
        public string? DiscoverFromRorg(RORG rorg, int rorgFunc, int rorgFype)
        {
            var telegram = catalog.Value.Telegrams.FirstOrDefault(t => (RORG)Utils.FromHexStringToInt(t.Rorg!) == rorg);
            if (telegram != null)
            {
                var funp = telegram.Profiles.FirstOrDefault(p => Utils.FromHexStringToInt(p.Func!) == rorgFunc);
                if (funp != null)
                {
                    return $"{funp.Description}  {funp.Profile.FirstOrDefault(p => Utils.FromHexStringToInt(p.Type!) == rorgFype)?.Description}";
                }
            }

            return null;
        }
    }
}
