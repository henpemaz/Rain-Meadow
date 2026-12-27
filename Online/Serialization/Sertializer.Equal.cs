using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RainMeadow
{
    public partial class Serializer
    {
        public static bool EqualHalf(float? f1, float? f2)
            => f1 is null 
                ? f2 is null 
                : f2 is not null && EqualHalf((float)f1, (float)f2);
        public static bool EqualHalf(float f1, float f2)
            => Mathf.FloatToHalf(f1) == Mathf.FloatToHalf(f2);
        public static bool EqualHalf(Vector2? v1, Vector2? v2)
            => v1 is null 
                ? v2 is null 
                : v2 is not null && EqualHalf((Vector2)v1, (Vector2)v2);
        public static bool EqualHalf(Vector2 v1, Vector2 v2)
            => Mathf.FloatToHalf(v1.x) == Mathf.FloatToHalf(v2.x)
                && Mathf.FloatToHalf(v1.y) == Mathf.FloatToHalf(v2.y);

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