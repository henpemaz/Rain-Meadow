using HUD;
using UnityEngine;

namespace RainMeadow.Arena.Nightcat
{
    // basically camo timer but grenade timer instead
    public class NightcatKnifeMeter : HudPart
    {
        private const int Segments = 24;
        private const float FallbackRadius = 28f;
        private const float PerimeterRadius = 34f;
        private const float PerimeterThickness = 2f;
        private const float ChargingPerimeterAlpha = 0.5f;
        private const int IdleFadeTicks = 200;
        private const float ReadyBrightBoost = 0.4f;
        private const float ChargingDim = 0.55f;
        private const float MinBrightness = 0.6f;
        private const float ChargingMinBrightness = 0.4f;

        public AbstractCreature owner;
        public FSprite[] segments = new FSprite[Segments];
        private readonly KunaiGauge? gauge;
        public Vector2 pos;
        public float fade;
        public float lastFade;
        public float karmaFade = 1f;
        public float lastKarmaFade = 1f;
        public float radius = FallbackRadius;
        public float fraction;
        public float lastFraction;
        public float pulse;
        public float lastPulse;
        public bool ready;
        public Color baseColor = Color.white;
        public Color chargeColor = Color.white * ChargingDim;
        private int stateKey = -1;
        private int stableTicks;

        public static void Apply()
        {
            On.Player.Update += Player_Update;
        }

        private static void Player_Update(On.Player.orig_Update orig, Player self, bool eu)
        {
            orig(self, eu);
            if (!NightcatKnife.TryGetState(self, out _) || self.room?.game?.cameras == null || self.room.game.cameras.Length == 0)
            {
                return;
            }
            var hud = self.room.game.cameras[0].hud;
            if (hud == null)
            {
                return;
            }
            for (int i = 0; i < hud.parts.Count; i++)
            {
                if (hud.parts[i] is NightcatKnifeMeter meter && meter.owner == self.abstractCreature && !meter.slatedForDeletion)
                {
                    return;
                }
            }
            // todo: this is boring and dumb
            hud.AddPart(new NightcatKnifeMeter(hud, self.abstractCreature));
        }

        public NightcatKnifeMeter(HUD.HUD hud, AbstractCreature owner)
            : base(hud)
        {
            this.owner = owner;
            float segmentWidth = 3f;
            float segmentLength = 6f;
            if (RainMeadow.isArenaMode(out _))
            {
                // make it cool, no karma symbol to deal with
                gauge = new KunaiGauge(hud.fContainers[1]);
                segmentWidth = 2f * (PerimeterRadius + PerimeterThickness * 0.5f) * Mathf.Tan(Mathf.PI / Segments);
                segmentLength = PerimeterThickness;
            }
            for (int i = 0; i < Segments; i++)
            {
                var sprite = new FSprite("pixel")
                {
                    scaleX = segmentWidth,
                    scaleY = segmentLength,
                    alpha = 0f,
                };
                segments[i] = sprite;
                hud.fContainers[1].AddChild(sprite);
            }
            pos = ComputePos();
            if (owner.GetOnlineCreature() is OnlineCreature oc && owner.realizedCreature is Player p)
            {
                Color.RGBToHSV(NightcatKnife.KnifeColor(p, oc), out float h, out float s, out float v);
                float baseV = Mathf.Max(v, MinBrightness);
                baseColor = Color.HSVToRGB(h, s, baseV);
                chargeColor = Color.HSVToRGB(h, s, Mathf.Max(baseV * ChargingDim, ChargingMinBrightness));
            }
        }

        private Vector2 ComputePos()
        {
            var options = hud.rainWorld.options;
            if (RainMeadow.isArenaMode(out _))
            {
                return new Vector2(
                    Mathf.Max(55.01f, options.SafeScreenOffset.x + 22.51f),
                    Mathf.Max(45.01f, options.SafeScreenOffset.y + 22.51f)
                );
            }
            if (hud.karmaMeter != null)
            {
                return hud.karmaMeter.pos;
            }
            return new Vector2(
                Mathf.Max(55.01f, options.SafeScreenOffset.x + 22.51f),
                Mathf.Max(45.01f, options.SafeScreenOffset.y + 22.51f)
            );
        }

        private float ComputeRadius()
        {
            if (gauge != null)
            {
                return PerimeterRadius;
            }
            if (hud.karmaMeter != null)
            {
                return hud.karmaMeter.Radius + 26f;
            }
            return FallbackRadius;
        }

        public override void Update()
        {
            base.Update();
            lastFade = fade;
            lastKarmaFade = karmaFade;
            lastPulse = pulse;
            lastFraction = fraction;

            var player = owner.realizedCreature as Player;
            if (player == null || player.dead || owner.slatedForDeletion || !NightcatKnife.TryGetState(player, out var state))
            {
                slatedForDeletion = true;
                return;
            }

            pos = ComputePos();
            radius = ComputeRadius();
            karmaFade = !RainMeadow.isArenaMode(out _) && hud.karmaMeter != null ? hud.karmaMeter.fade : 1f;
            ready = state.Ready;
            fraction = state.CooldownFraction;
            pulse += 0.06f;

            int key = ready ? 1 : 0;
            if (key != stateKey)
            {
                stateKey = key;
                stableTicks = 0;
                if (!RainMeadow.isArenaMode(out _) && hud.karmaMeter != null)
                {
                    hud.karmaMeter.forceVisibleCounter = Mathf.Max(hud.karmaMeter.forceVisibleCounter, 120);
                }
            }
            else
            {
                stableTicks++;
            }

            float target = 1f;
            if (hud.HideGeneralHud)
            {
                target = 0f;
            }
            else if (!RainMeadow.isArenaMode(out _) && ready && stableTicks > IdleFadeTicks)
            {
                target = 0f;
            }
            fade = Mathf.MoveTowards(fade, target, 0.05f);
        }

        public override void Draw(float timeStacker)
        {
            float f = Mathf.Lerp(lastFade, fade, timeStacker) * Mathf.Lerp(lastKarmaFade, karmaFade, timeStacker);
            float frac = Mathf.Lerp(lastFraction, fraction, timeStacker);
            float pul = 0.5f + 0.5f * Mathf.Sin(Mathf.Lerp(lastPulse, pulse, timeStacker) * Mathf.PI * 2f);

            Color lit;
            int litCount;
            if (ready)
            {
                lit = Color.Lerp(baseColor, Color.Lerp(baseColor, Color.white, ReadyBrightBoost), pul);
                litCount = Segments;
            }
            else
            {
                lit = chargeColor;
                litCount = Mathf.FloorToInt(frac * Segments);
            }

            float litAlpha = 1f;
            if (gauge != null)
            {
                gauge.Draw(pos, ready ? 1f : frac, lit, f);
                litCount = Segments;
                litAlpha = ready ? 1f : ChargingPerimeterAlpha;
            }

            Color unlit = new Color(0.25f, 0.25f, 0.25f);
            for (int i = 0; i < Segments; i++)
            {
                float angle = i * (360f / Segments);
                Vector2 dir = new Vector2(Mathf.Sin(angle * Mathf.Deg2Rad), Mathf.Cos(angle * Mathf.Deg2Rad));
                var s = segments[i];
                s.SetPosition(pos + dir * radius);
                s.rotation = angle;
                // its lit
                bool isLit = i < litCount;
                s.color = isLit ? lit : unlit;
                s.alpha = f * (isLit ? litAlpha : 0.45f);
            }
        }

        public override void ClearSprites()
        {
            base.ClearSprites();
            gauge?.RemoveFromContainer();
            for (int i = 0; i < segments.Length; i++)
            {
                segments[i].RemoveFromContainer();
            }
        }
    }
}
