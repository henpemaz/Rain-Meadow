using System.Runtime.CompilerServices;
using RWCustom;
using Smoke;
using UnityEngine;

namespace RainMeadow.Arena.Nightcat
{
    // basicly a combo of the hazer, heat
    public static class PoisonCloudVisuals
    {
        public const string PuffLayer = "Water";
        public const string WispLayer = "Items";
        public const float TintStrength = 0.6f;
        public const float GlowStrength = 0.45f;
        public const float GreenHint = 0.1f;
        public const float MinBrightness = 0.55f;

        private static readonly ConditionalWeakTable<SmokeSystem, PoisonCloud> hazes = new();

        private static PoisonCloud? obscuringFor;

        private sealed class InkBatch
        {
            public readonly FContainer trails = new FContainer();
            public readonly FContainer blobs = new FContainer();
            public int generation = -1;
        }

        private static readonly ConditionalWeakTable<RoomCamera, InkBatch> batches = new();

        private static int generation;

        public static void Apply()
        {
            On.Smoke.BlackHaze.BigBlackHaze.Rad += BigBlackHaze_Rad;
            On.Smoke.BlackHaze.BigBlackHaze.InitiateSprites += BigBlackHaze_InitiateSprites;
            On.Smoke.BlackHaze.BigBlackHaze.DrawSprites += BigBlackHaze_DrawSprites;
            On.Smoke.BlackHaze.BlackHazeSegment.HybridDraw += BlackHazeSegment_HybridDraw;
            On.Smoke.BlackHaze.BlackHazeSegment.MyColor += BlackHazeSegment_MyColor;
            On.Smoke.BlackHaze.BigBlackHaze.BlackHazeVisionObscurer.Update += BlackHazeVisionObscurer_Update;
            On.Creature.Blind += Creature_Blind;
        }

        public static void Register(SmokeSystem smoke, PoisonCloud cloud)
        {
            hazes.Add(smoke, cloud);
            generation++;
        }

        public static PoisonCloud? Of(SmokeSystem? smoke)
        {
            return smoke != null && hazes.TryGetValue(smoke, out var cloud) ? cloud : null;
        }

        private static void PutInBatch(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
        {
            InkBatch batch = batches.GetValue(rCam, _ => new InkBatch());
            FContainer layer = rCam.ReturnFContainer(WispLayer);
            bool reattached = false;
            if (batch.trails.container != layer)
            {
                batch.trails.RemoveAllChildren();
                layer.AddChild(batch.trails);
                reattached = true;
            }
            if (batch.blobs.container != layer)
            {
                batch.blobs.RemoveAllChildren();
                layer.AddChild(batch.blobs);
                reattached = true;
            }
            if (reattached || batch.generation != generation)
            {
                layer.AddChild(batch.trails);
                layer.AddChild(batch.blobs);
                batch.generation = generation;
            }
            for (int i = 0; i < sLeaser.sprites.Length; i++)
            {
                FSprite sprite = sLeaser.sprites[i];
                FContainer target = i == 0 ? batch.trails : batch.blobs;
                if (sprite.container != target)
                {
                    target.AddChild(sprite);
                }
            }
        }

        private static float BigBlackHaze_Rad(
            On.Smoke.BlackHaze.BigBlackHaze.orig_Rad orig,
            BlackHaze.BigBlackHaze self,
            float timeStacker
        )
        {
            float rad = orig(self, timeStacker);
            var cloud = Of(self.smoke);
            return cloud == null ? rad : rad * NightcatKnife.InkScaleFor(cloud.maxRadius);
        }

        private static void BigBlackHaze_InitiateSprites(
            On.Smoke.BlackHaze.BigBlackHaze.orig_InitiateSprites orig,
            BlackHaze.BigBlackHaze self,
            RoomCamera.SpriteLeaser sLeaser,
            RoomCamera rCam
        )
        {
            orig(self, sLeaser, rCam);
            var cloud = Of(self.smoke);
            if (cloud == null || cloud.simpleVfx || sLeaser.sprites == null || sLeaser.sprites.Length != 1)
            {
                return;
            }
            FContainer container = sLeaser.sprites[0].container ?? rCam.ReturnFContainer(PuffLayer);
            System.Array.Resize(ref sLeaser.sprites, 2);
            sLeaser.sprites[1] = new FSprite("Futile_White") { shader = rCam.game.rainWorld.Shaders["FlatLight"] };
            container.AddChild(sLeaser.sprites[1]);
        }

        private static void BigBlackHaze_DrawSprites(
            On.Smoke.BlackHaze.BigBlackHaze.orig_DrawSprites orig,
            BlackHaze.BigBlackHaze self,
            RoomCamera.SpriteLeaser sLeaser,
            RoomCamera rCam,
            float timeStacker,
            Vector2 camPos
        )
        {
            orig(self, sLeaser, rCam, timeStacker, camPos);
            if (sLeaser.sprites == null)
            {
                return;
            }
            var cloud = Of(self.smoke);
            if (cloud != null && sLeaser.sprites.Length > 1)
            {
                FSprite haze = sLeaser.sprites[0];
                FSprite glow = sLeaser.sprites[1];
                glow.x = haze.x;
                glow.y = haze.y;
                glow.scaleX = haze.scaleX * 0.9f;
                glow.scaleY = haze.scaleY * 0.9f;
                glow.color = cloud.Tint;
                glow.alpha = haze.alpha * GlowStrength;
            }
        }

        private static void BlackHazeSegment_HybridDraw(
            On.Smoke.BlackHaze.BlackHazeSegment.orig_HybridDraw orig,
            BlackHaze.BlackHazeSegment self,
            RoomCamera.SpriteLeaser sLeaser,
            RoomCamera rCam,
            float timeStacker,
            Vector2 camPos,
            Vector2 aPos,
            Vector2 bPos,
            Color aCol,
            Color bCol,
            float aRad,
            float bRad
        )
        {
            orig(self, sLeaser, rCam, timeStacker, camPos, aPos, bPos, aCol, bCol, aRad, bRad);
            if (sLeaser.sprites == null || Of(self.owner) == null)
            {
                return;
            }
            PutInBatch(sLeaser, rCam);
        }

        private static Color BlackHazeSegment_MyColor(
            On.Smoke.BlackHaze.BlackHazeSegment.orig_MyColor orig,
            BlackHaze.BlackHazeSegment self,
            float timeStacker
        )
        {
            Color baseColor = orig(self, timeStacker);
            var cloud = Of(self.owner);
            return cloud == null ? baseColor : Color.Lerp(baseColor, cloud.Tint, TintStrength);
        }

        private static void BlackHazeVisionObscurer_Update(
            On.Smoke.BlackHaze.BigBlackHaze.BlackHazeVisionObscurer.orig_Update orig,
            BlackHaze.BigBlackHaze.BlackHazeVisionObscurer self,
            bool eu
        )
        {
            obscuringFor = Of(self.bigBlackHaze?.smoke);
            try
            {
                orig(self, eu);
            }
            finally
            {
                obscuringFor = null;
            }
        }

        private static void Creature_Blind(On.Creature.orig_Blind orig, Creature self, int blindness)
        {
            if (obscuringFor?.creator != null && ReferenceEquals(self.abstractCreature, obscuringFor.creator))
            {
                return;
            }
            orig(self, blindness);
        }
    }
}
