using Enocean.Core.Constants;
using Microsoft.Extensions.Logging;
using System.Collections;
using System.Globalization;

namespace Enocean.Core.EEps
{
    public partial class EEP
    {
        readonly Lazy<EepCatalog> catalog;
        ILogger? logger;

        /// <summary>
        /// Loads the profile catalogue at once.
        /// </summary>
        /// <exception cref="InvalidDataException">EEP.xml cannot be read.</exception>
        public EEP(ILogger? logger = null) : this(EepCatalog.Default, logger)
        {
            _ = catalog.Value;
        }

        /// <summary>
        /// The catalogue is loaded by the first operation that reads it.
        /// </summary>
        internal EEP(Lazy<EepCatalog> catalog, ILogger? logger)
        {
            this.catalog = catalog;
            this.logger = logger;
        }

        /// <summary>
        /// Find profile and data description, matching RORG, FUNC and TYPE
        /// </summary>
        /// <returns>Null for an unknown profile.</returns>
        /// <exception cref="InvalidDataException">EEP.xml cannot be read.</exception>
        public List<Data>? FindProfil(BitArray bitarray, RORG eep_rorg, int rorg_func, int rorg_type, int? direction = null, int? command = null)
        {
            var profile = catalog.Value.Find(eep_rorg, rorg_func, rorg_type);
            if (profile == null)
            {
                return null;
            }

            //  multiple commands can be defined, with the command id always in same location (per RORG-FUNC-TYPE).
            //  If commands are not set in EEP, or command is None,
            //  get the first data as a "best guess".
            if (command != null)
            {
                if (profile.Command == null)
                {
                    return profile.Data;
                }

                return profile.Data?.Where(e => e.Command == command.ToString()).ToList();
            }

            // extract data description
            // the direction tag is optional
            if (direction == null)
            {
                return profile.Data;
            }

            return profile.Data.Where(e => e.Direction == direction.ToString()).ToList();
        }

        /// <summary>
        /// Decodes the values described by the profile.
        /// </summary>
        /// <exception cref="InvalidDataException">EEP.xml cannot be read.</exception>
        public Dictionary<string, StateItem> GetValues(List<Data> profile, BitArray bitarray, BitArray status)
        {
            // An unreadable catalogue must be reported, even without a selected profile.
            _ = catalog.Value;

            // Get keys and values from bitarray
            if (profile == null)
            {
                return new();
            }

            var output = new Dictionary<string, StateItem>();
            foreach (var source in profile)
            {
                foreach (var value in source.Value)
                {
                    foreach (var item in GetValue(value, bitarray))
                    {
                        output[item.Key] = item.Value;
                    }
                }

                foreach (var en in source.Enum)
                {
                    foreach (var item in GetEnum(en, bitarray))
                    {
                        output[item.Key] = item.Value;
                    }
                }

                foreach (var st in source.Status)
                {
                    foreach (var item in GetBoolean(st, status))
                    {
                        output[item.Key] = item.Value;
                    }
                }
            }

            return output;
        }

        /// <summary>
        /// Get boolean value, based on the data in XML
        /// </summary>
        /// <param name="status"></param>
        /// <param name="bitarray"></param>
        /// <returns></returns>
        public Dictionary<string, StateItem> GetBoolean(Status status, BitArray bitarray)
        {
            var dico = new Dictionary<string, StateItem>();
            if (GetRaw(status, bitarray) is not int rawValue)
            {
                return dico;
            }

            dico.Add(
                status.Shortcut!,
                new StateItem()
                {
                    description = status.Description,
                    unit = "",
                    value = rawValue.ToString(),
                    raw_value = rawValue.ToString()
                }
            );

            return dico;
        }


        public Dictionary<string, StateItem> GetEnum(Enum en, BitArray bitarray)
        {
            if (GetRaw(en, bitarray) is not int rawValue)
            {
                return new();
            }

            string? description;
            var item = en.Item.FirstOrDefault(i => i.Value == rawValue);
            if (item == null)
            {
                description = GetRangeItem(en, rawValue)?.Description;
            }
            else
            {
                description = item.Description;
            }

            var dico = new Dictionary<string, StateItem>();
            dico.Add(
                en.Shortcut!,
                new StateItem()
                {
                    description = en.Description,
                    unit = en.Unit ?? "",
                    value = string.Format((description ?? "").Replace("{value}", "{0}"), rawValue),
                    raw_value = rawValue.ToString()
                }
            );

            return dico;
        }

        /// <summary>
        /// Get value, based on the data in XML
        /// </summary>
        /// <param name="value"></param>
        /// <param name="bitarray"></param>
        /// <returns></returns>
        public Dictionary<string, StateItem> GetValue(Value value, BitArray bitarray)
        {
            if (GetRaw(value, bitarray) is not int rawValue)
            {
                return new();
            }

            var rng = value.Range!;
            var rng_min = float.Parse(rng.Min!);
            var rng_max = float.Parse(rng.Max!);

            var scl = value.Scale!;
            var scl_min = float.Parse(scl.Min!, CultureInfo.InvariantCulture);
            var scl_max = float.Parse(scl.Max!, CultureInfo.InvariantCulture);

            var dico = new Dictionary<string, StateItem>();
            dico.Add(
                value.Shortcut!,
                new StateItem()
                {
                    description = value?.Description,
                    unit = value?.Unit ?? "",
                    value = ((scl_max - scl_min) / (rng_max - rng_min) * (rawValue - rng_min) + scl_min).ToString(),
                    raw_value = rawValue.ToString()
                }
            );

            return dico;
        }

        public static Rangeitem? GetRangeItem(Enum en, int rawValue)
        {
            foreach (var rangeitem in en.Rangeitem)
            {
                int start = int.Parse(rangeitem.Start!);
                int end = int.Parse(rangeitem.End!);
                if (rawValue >= start && rawValue <= end)
                {
                    return rangeitem;
                }
            }

            return null;
        }

        /// <summary>
        /// Get raw data as integer, based on offset and size
        /// </summary>
        /// <param name="raw"></param>
        /// <param name="bitArray"></param>
        /// <returns>Null when the field starts past the received data.</returns>
        private int? GetRaw(IRaw raw, BitArray bitArray)
        {
            string binaryString = "";
            var b = bitArray.Skip(raw.Offset).Take(raw.Size);
            for (int i = 0; i < b.Length; i++)
            {
                binaryString += b[i] ? '1' : '0';
            }

            if (binaryString.Length == 0)
            {
                return null;
            }

            return Convert.ToInt32(binaryString, 2);
        }


        /// <summary>
        /// put value into bit array
        /// </summary>
        private BitArray SetRaw(IRaw raw, int rawValue, BitArray bitArray)
        {
            for (int digit = 0; digit < raw.Size; digit++)
            {
                bitArray[raw.Offset + digit] = (rawValue >> raw.Size - digit - 1 & 0x01) != 0;
            }

            return bitArray;
        }


        /// <summary>
        /// Update data based on data contained in properties 
        /// </summary>
        /// <param name="profile"></param>
        /// <param name=""></param>
        /// <param name="status"></param>
        /// <param name=""></param>
        /// <exception cref="InvalidDataException">EEP.xml cannot be read.</exception>
        public (BitArray, BitArray) SetValues(List<Data> profile, BitArray data, BitArray status, Dictionary<string, object>? properties)
        {
            _ = catalog.Value;
            status.Reverse();
            // Update data based on data contained in properties
            if (profile is not null && properties is not null)
            {
                foreach (var item in properties)
                {
                    // find the given property from EEP
                    var value = profile.First().Value.FirstOrDefault(v => ((IRaw)v).Shortcut == item.Key);
                    if (value != null)
                    {
                        data = SetValue(value, Convert.ToSingle(item.Value), data);
                    }
                    var en = profile.First().Enum.FirstOrDefault(e => ((IRaw)e).Shortcut == item.Key);
                    if (en != null)
                    {
                        data = SetEnum(en, item.Value, data);
                    }
                    var st = profile.First().Status.FirstOrDefault(e => ((IRaw)e).Shortcut == item.Key);
                    if (st != null)
                    {
                        status = SetBoolean(st, item.Value, status);
                    }
                }
            }

            return (data, status);
        }

        /// <summary>
        /// set given numeric value to target field in bitarray 
        /// </summary>
        /// <param name="value"></param>
        /// <param name="value"></param>
        /// <param name="bitArray"></param>
        private BitArray SetValue(Value target, float value, BitArray bitarray)
        {
            var rng = target.Range!;
            var rng_min = float.Parse(rng.Min!);
            var rng_max = float.Parse(rng.Max!);

            var scl = target.Scale!;
            var scl_min = float.Parse(scl.Min!, CultureInfo.InvariantCulture);
            var scl_max = float.Parse(scl.Max!, CultureInfo.InvariantCulture);
            int raw_value = Convert.ToInt32((value - scl_min) * (rng_max - rng_min) / (scl_max - scl_min) + rng_min);

            // store value in bitfield
            return SetRaw(target, raw_value, bitarray);
        }

        /// <summary>
        /// set given enum value (by string or integer value) to target field in bitarray
        /// </summary>
        /// <param name="target"></param>
        /// <param name="value"></param>
        /// <param name="bitarray"></param>
        private BitArray SetEnum(Enum target, object value, BitArray bitarray)
        {
            // derive raw value
            int rawValue;
            if (value is int | value is byte)
            {
                // check whether this value exists
                var item = target.Item.FirstOrDefault(e => e.Value == Convert.ToInt32(value));
                if (item is not null)
                {

                    rawValue = Convert.ToInt32(item.Value);
                }
                else
                {
                    var rangeItem = GetRangeItem(target, Convert.ToInt32(value));
                    if (rangeItem != null)
                    {
                        rawValue = Convert.ToInt32(value);
                    }
                    else
                    {
                        logger?.LogError($"Enum value {value} not found in EEP.");
                        throw new Exception($"Enum value {value} not found in EEP.");
                    }
                }
            }
            else
            {
                var item = target.Item.FirstOrDefault(e => e.Description?.ToLower() == (value.ToString() ?? string.Empty).ToLower());
                if (item is not null)
                {
                    rawValue = item.Value;
                }
                else
                {
                    logger?.LogError($"Enum description for value '{value}' not found in EEP.");
                    throw new Exception($"Enum description for value '{value}' not found in EEP.");
                }
            }

            return SetRaw(target, rawValue, bitarray);
        }

        /// <summary>
        /// set given value to target bit in bitarray 
        /// </summary>
        /// <param name="target"></param>
        /// <param name="value"></param>
        /// <param name="status"></param>
        private BitArray SetBoolean(Status target, object value, BitArray bitarray)
        {
            bitarray[target.Offset] = (bool)value;
            return bitarray;
        }
    }
}
