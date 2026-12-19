using UnityEngine;

namespace RainMeadow.Arena.Nightcat
{
    public class NightcatState
    {
        public int cooldownTicks;
        public int cooldownTotal;
        public int drawTicks;
        public bool swallowSwap;

        public bool Ready => cooldownTicks == 0;

        public bool TailVisible => Ready && drawTicks <= NightcatKnife.DrawTicks / 2;

        public float CooldownFraction =>
            cooldownTotal <= 0 ? 1f : Mathf.Clamp01(1f - (float)cooldownTicks / cooldownTotal);

        public void StartCooldown(int cooldownSec)
        {
            cooldownTotal = cooldownTicks = cooldownSec * NightcatKnife.TicksPerSecond;
        }
    }
}
