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

            public override string GenerateMessage()
            {
                string message = base.GenerateMessage();
                if (CosmeticManager.AvailableCosmetics(OnlineManager.mePlayer.id).Count > 0) message += "\r\n" + Translate("A new cosmetic color for Playtesters is available in Remix").Replace("<LINE>", "\r\n");
                message += "\r\n" + Translate("You can encounter ??? during the event").Replace("<LINE>", "\r\n");
                return message;
            }
            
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
