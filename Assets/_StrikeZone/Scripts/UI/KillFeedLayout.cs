using System;
using System.Globalization;
using UnityEngine;

namespace StrikeZone
{
    public static class KillFeedLayout
    {
        public const int Rows = 4;
        public const float Lifetime = 5.6f, Width = 390, NameWidth = 154, Height = 31;

        public static float Opacity(float age, bool reduced) =>
            reduced ? 1 : Mathf.Min(Mathf.Clamp01(age / .16f + .18f), Mathf.Clamp01((Lifetime - age) / .42f));

        public static string FitAlias(string alias, float width, Func<string, float> measure)
        {
            if (string.IsNullOrEmpty(alias) || measure(alias) <= width) return alias ?? "";
            int[] letters = StringInfo.ParseCombiningCharacters(alias);
            for (int i = letters.Length - 1; i > 0; i--)
            {
                string cropped = alias.Substring(0, letters[i]).TrimEnd() + "…";
                if (measure(cropped) <= width) return cropped;
            }
            return alias.Substring(0, letters.Length > 1 ? letters[1] : alias.Length) + "…";
        }

        public static Texture Icon(WeaponSpec weapon) => weapon.icon?.texture;
    }
}
