using System.Runtime.CompilerServices;
using UnityEngine;

namespace RainMeadow.Arena.Nightcat
{
    public class PoisonVisionOverlay : CosmeticSprite
    {
        public const int FadeOutTicks = 20;
        public const int RampInTicks = 10;
        public const float DarkenMin = 0.45f;
        public const float DarkenMax = 0.8f;
        public static readonly Color DarkenColor = new Color(0.02f, 0.16f, 0.04f);

        private static readonly ConditionalWeakTable<RoomCamera, PoisonVisionOverlay> overlays = new();

        public RoomCamera cam;
        public Player player;
        private float level;
        private float lastLevel;
        private float strength;
        private float lastStrength;
        private float inRamp;
        private float lastInRamp;
        private float fade = 1f;
        private float lastFade = 1f;

        public PoisonVisionOverlay(RoomCamera cam, Player player)
        {
            this.cam = cam;
            this.player = player;
        }

        public static void Ensure(RoomCamera cam, Player player)
        {
            if (cam.room == null)
            {
                return;
            }
            if (overlays.TryGetValue(cam, out var existing))
            {
                if (!existing.slatedForDeletetion && existing.player == player && existing.room == cam.room)
                {
                    return;
                }
                existing.Destroy();
                overlays.Remove(cam);
            }
            var overlay = new PoisonVisionOverlay(cam, player);
            overlays.Add(cam, overlay);
            cam.room.AddObject(overlay);
        }

        public override void Update(bool eu)
        {
            base.Update(eu);
            lastLevel = level;
            lastFade = fade;
            lastStrength = strength;
            lastInRamp = inRamp;
            float exposure = PoisonEffects.Current(player);
            if (
                player.slatedForDeletetion
                || player.dead
                || player.room != room
                || cam.room != room
                || cam.followAbstractCreature?.realizedCreature != player
            )
            {
                Destroy();
                return;
            }
            if (exposure > 0f)
            {
                strength = Mathf.Clamp01(exposure / NightcatKnife.DeathTicks);
                level = Mathf.Lerp(0.4f, 1f, strength);
                fade = 1f;
                inRamp = Mathf.Min(1f, inRamp + 1f / RampInTicks);
                return;
            }
            fade -= 1f / FadeOutTicks;
            if (fade <= 0f)
            {
                Destroy();
            }
        }

        public override void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
        {
            sLeaser.sprites = new FSprite[2];
            sLeaser.sprites[0] = new FSprite("Futile_White") { shader = rCam.game.rainWorld.Shaders["HeatDistortion"] };
            sLeaser.sprites[1] = new FSprite("Futile_White") { shader = rCam.game.rainWorld.Shaders["Basic"], color = DarkenColor };
            AddToContainer(sLeaser, rCam, null);
        }

        // darken as we approach death
        public override void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
        {
            base.DrawSprites(sLeaser, rCam, timeStacker, camPos);
            if (sLeaser.sprites == null || sLeaser.sprites.Length < 2)
            {
                return;
            }
            Vector2 size = rCam.sSize;
            float ramp = Mathf.Lerp(lastInRamp, inRamp, timeStacker) * Mathf.Lerp(lastFade, fade, timeStacker);
            float amount = Mathf.Lerp(lastStrength, strength, timeStacker);
            FSprite distort = sLeaser.sprites[0];
            distort.isVisible = rCam == cam && !RainMeadow.rainMeadowOptions.ReduceScreenDistortion.Value;
            distort.x = size.x / 2f;
            distort.y = size.y / 2f;
            distort.scaleX = size.x / 16f;
            distort.scaleY = size.y / 16f;
            distort.alpha = Mathf.Lerp(lastLevel, level, timeStacker) * ramp;
            FSprite darken = sLeaser.sprites[1];
            darken.isVisible = rCam == cam;
            darken.x = size.x / 2f;
            darken.y = size.y / 2f;
            darken.scaleX = size.x / 16f * 1.1f;
            darken.scaleY = size.y / 16f * 1.1f;
            darken.color = DarkenColor;
            darken.alpha = Mathf.Lerp(DarkenMin, DarkenMax, amount) * ramp;
        }

        public override void AddToContainer(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, FContainer? newContatiner)
        {
            for (int i = 0; i < sLeaser.sprites.Length; i++)
            {
                FContainer container = newContatiner ?? rCam.ReturnFContainer(i == 1 ? "Bloom" : "GrabShaders");
                sLeaser.sprites[i].RemoveFromContainer();
                container.AddChild(sLeaser.sprites[i]);
            }
        }
    }
}
