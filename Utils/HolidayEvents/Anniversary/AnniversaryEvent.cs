using System;

namespace RainMeadow
{
    public static partial class SpecialEvents
    {
        public static Anniversary AnniversaryEvent = new();

        public class Anniversary : Event
        {
            public override DateTime? FirstEventDate => new(2024, 12, 20);

            public override int StartMonth => 12;
            public override int StartDay => 20;
            public override int EndDay => 30;

            public override string Name => Translate("Rain Meadow Anniversary");

            public override string GenerateMessage() => base.GenerateMessage() + "\r\n" + Translate("A new cosmetic color for Playtesters is available in Remix").Replace("<LINE>", "\r\n");
            
            public override bool CanShowLoginMessage()
            {
                if (!base.CanShowLoginMessage()) return false;
                if (RainMeadow.rainMeadowOptions.MeadowCoins.Value <= 0) return true;
                if (UnityEngine.Random.Range(0f, 1f) <= 0.545) return true;
                return false;
            }
        }
    }
}
