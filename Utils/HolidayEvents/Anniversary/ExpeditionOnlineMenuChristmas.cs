using Menu;
using UnityEngine;

namespace RainMeadow
{
    public partial class ExpeditionOnlineMenu
    {
        private MenuLabel? christmasLabel;

        void SetupChristmasLabel()
        {
            if (lobbyLabel == null) return;
            christmasLabel = new MenuLabel(this, lobbyLabel, Translate("5 Pebbles Stole Christmas"), new Vector2(-85f, 35f), new Vector2(280f, 30f), true);
            christmasLabel.label.color = new Color(0.85f, 0.15f, 0.15f);
            lobbyLabel.subObjects.Add(christmasLabel);
        }

        void UpdateChristmasLabel()
        {
            if (christmasLabel == null) return;
            christmasLabel.label.alpha = SantasListChallenge.EventMode() ? 1f : 0f;
        }
    }
}
