using Menu.Remix;
using Menu.Remix.MixedUI;
using System.Text.RegularExpressions;
using UnityEngine;

namespace RainMeadow.UI.Components
{
    public class OpSteamIdBox : OpTypeBox
    {
        public OpSteamIdBox(ConfigurableBase config, Vector2 pos, float sizeX) : base(config, pos, sizeX)
        {
            accept = Accept.StringASCII;
            allowSpace = false;
        }

        public override string value
        {
            get => base.value;
            set
            {
                if (string.IsNullOrEmpty(value))
                {
                    base.value = value;
                    return;
                }
                foreach (char c in value)
                {
                    if (c < '0' || c > '9') return;
                }
                base.value = value;
            }
        }

        public override bool CopyFromClipboard(string value)
        {
            if (value == null) return false;
            string text = value.Trim();
            Match match = Regex.Match(text, @"7656119\d{10}");
            string cleaned = match.Success ? match.Value : Regex.Replace(text, @"\D", "");
            if (cleaned.Length == 0) return false;
            return base.CopyFromClipboard(cleaned);
        }
    }
}
