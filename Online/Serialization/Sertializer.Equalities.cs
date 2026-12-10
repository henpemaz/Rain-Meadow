using System;
using System.Collections.Generic;
using System.Linq;

namespace RainMeadow
{
    public partial class Serializer
    {
        public static bool EqualSerialization(Dictionary<int, List<string>> dict1, Dictionary<int, List<string>> dict2)
        {
            if (dict1.Count != dict2.Count) return false;
            foreach (var item in dict1)
            {
                if (!dict2.ContainsKey(item.Key)) return false;
                if (!item.Value.SequenceEqual(dict2[item.Key])) return false;
            }
            return true;
        }
    }
}
