using System.Collections.Generic;
using RainMeadow.Arena.ArenaOnlineGameModes.TeamBattle;
using RWCustom;
using Smoke;
using UnityEngine;

namespace RainMeadow.Arena.Nightcat
{
    public class PoisonVisionObscurer : VisionObscurer
    {
        public PoisonCloud cloud;

        public PoisonVisionObscurer(PoisonCloud cloud)
            : base(cloud.pos, cloud.maxRadius, cloud.maxRadius * 0.6f, 0f, cloud.rippleLayer)
        {
            this.cloud = cloud;
        }

        public override void Update(bool eu)
        {
            base.Update(eu);
            obscureFac = cloud.Strength;
            rad = cloud.Radius;
            if (cloud.slatedForDeletetion)
            {
                Destroy();
            }
        }
    }

    public class PoisonRadiusRing : CosmeticSprite
    {
        public const int Segments = 48;

        public PoisonCloud cloud;

        public PoisonRadiusRing(PoisonCloud cloud)
        {
            this.cloud = cloud;
            pos = cloud.pos;
            lastPos = pos;
        }

        public override void Update(bool eu)
        {
            base.Update(eu);
            pos = cloud.pos;
            if (cloud.slatedForDeletetion)
            {
                Destroy();
            }
        }

        public override void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
        {
            sLeaser.sprites = new FSprite[Segments];
            for (int i = 0; i < Segments; i++)
            {
                sLeaser.sprites[i] = new FSprite("pixel") { color = NightcatKnife.PoisonGreen, scaleX = 3f, scaleY = 3f };
            }
            AddToContainer(sLeaser, rCam, null);
        }

        public override void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
        {
            base.DrawSprites(sLeaser, rCam, timeStacker, camPos);
            if (sLeaser.sprites == null)
            {
                return;
            }
            bool show = NightcatKnife.DebugShowPoisonRadius;
            float radius = cloud.Radius;
            for (int i = 0; i < Segments; i++)
            {
                FSprite sprite = sLeaser.sprites[i];
                sprite.isVisible = show;
                if (!show)
                {
                    continue;
                }
                Vector2 at = pos + Custom.DegToVec(i * 360f / Segments) * radius - camPos;
                sprite.x = at.x;
                sprite.y = at.y;
            }
        }

        public override void AddToContainer(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, FContainer? newContatiner)
        {
            newContatiner ??= rCam.ReturnFContainer("HUD");
            foreach (FSprite sprite in sLeaser.sprites)
            {
                sprite.RemoveFromContainer();
                newContatiner.AddChild(sprite);
            }
        }
    }

    public class PoisonSimpleGlow : CosmeticSprite
    {
        public PoisonCloud cloud;
        private int lastPuffsSpawned;

        public PoisonSimpleGlow(PoisonCloud cloud)
        {
            this.cloud = cloud;
            pos = cloud.pos;
            lastPos = pos;
            lastPuffsSpawned = cloud.PuffsSpawned;
        }

        public override void Update(bool eu)
        {
            base.Update(eu);
            pos = cloud.pos;
            if (cloud.slatedForDeletetion)
            {
                Destroy();
            }
        }

        public override void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
        {
            sLeaser.sprites = new FSprite[1];
            sLeaser.sprites[0] = new FSprite("Futile_White") { shader = rCam.game.rainWorld.Shaders["FlatLight"] };
            AddToContainer(sLeaser, rCam, null);
        }

        public override void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
        {
            base.DrawSprites(sLeaser, rCam, timeStacker, camPos);
            if (sLeaser.sprites == null)
            {
                return;
            }
            FSprite sprite = sLeaser.sprites[0];
            if (cloud.PuffsSpawned != lastPuffsSpawned)
            {
                lastPuffsSpawned = cloud.PuffsSpawned;
                sprite.container?.AddChild(sprite);
            }
            Vector2 at = pos - camPos;
            sprite.x = at.x;
            sprite.y = at.y;
            float scale = cloud.Radius * 2.4f / 16f;
            sprite.scaleX = scale;
            sprite.scaleY = scale;
            sprite.color = cloud.Tint;
            sprite.alpha = cloud.Strength * 0.6f;
        }

        public override void AddToContainer(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, FContainer? newContatiner)
        {
            newContatiner ??= rCam.ReturnFContainer(PoisonCloudVisuals.PuffLayer);
            foreach (FSprite sprite in sLeaser.sprites)
            {
                sprite.RemoveFromContainer();
                newContatiner.AddChild(sprite);
            }
        }
    }

    public class PoisonCloud : UpdatableAndDeletable
    {
        public const int Emitters = 7;
        public const int WispsPerTick = 4;
        public const int WispLifeTicks = 60;
        public const int PuffInterval = 28;
        public const int PuffRetireAge = 350;
        public const int PuffFillTicks = 150;
        public const int PuffFadeBoost = 25;
        public const int FadeTicks = 60;
        public const int GrowTicks = 160;
        public const int FadeTailTicks = 25;
        public const float ReachCurve = 0.4f;


        // the poison should be less than the smoke for fairness
        public const float ReachFit = 0.70f;
        public const int CleanupTicks = 120;

        public Vector2 pos;
        public int durationTicks;
        public int age;
        public Color color;
        public AbstractCreature? creator;
        public OnlinePlayer? creatorOwner;
        public AbstractCreature? knifeOwner;
        public bool hostileThrow;
        public float maxRadius;
        public int rippleLayer;
        public PoisonVisionObscurer? obscurer;
        public PoisonRadiusRing? ring;
        public PoisonSimpleGlow? simpleGlow;
        public readonly bool simpleVfx;
        public BlackHaze[]? hazes;
        public Vector2[]? spots;
        public List<BlackHaze.BigBlackHaze> puffs = new();
        public HashSet<AbstractCreature> reportedRejections = new();
        private int puffsSpawned;
        public int PuffsSpawned => puffsSpawned;

        public PoisonCloud(Vector2 pos, int durationTicks, Color color, AbstractCreature? creator, int rippleLayer, int radiusPct, AbstractCreature? knifeOwner = null)
        {
            this.pos = pos;
            this.durationTicks = durationTicks;
            this.color = color;
            this.creator = creator;
            creatorOwner = creator?.GetOnlineCreature()?.owner;
            this.knifeOwner = knifeOwner;
            hostileThrow = IsHostileThrow(creator, knifeOwner);
            this.rippleLayer = rippleLayer;
            maxRadius = NightcatKnife.RadiusFor(radiusPct);
            Tint = TintFor(color);
            simpleVfx = NightcatKnife.SimpleVfx;
        }

        private static bool IsHostileThrow(AbstractCreature? creator, AbstractCreature? knifeOwner)
        {
            if (creator == null || knifeOwner == null || creator == knifeOwner)
            {
                return false;
            }
            var thrower = creator.GetOnlineCreature();
            if (thrower == null || !thrower.isAvatar)
            {
                return true;
            }
            return !(
                TeamBattleMode.IsTeamBattleMode(out _)
                && ArenaHelpers.CheckSameTeam(thrower.owner, knifeOwner.GetOnlineCreature()?.owner)
            );
        }

        public float Strength
        {
            get
            {
                float rise = Mathf.Clamp01(age / 30f);
                float fall = Mathf.Clamp01((durationTicks - age) / 80f);
                return Mathf.Min(rise, fall);
            }
        }

        // problem: the poison needs to be consistent with the smoke
        public float Radius
        {
            get
            {
                float grow = Mathf.Clamp01(age / (float)GrowTicks);
                float fade = Mathf.Clamp01((durationTicks - FadeTailTicks - age) / (float)(FadeTicks - FadeTailTicks));
                return maxRadius * ReachFit * Mathf.Pow(Mathf.Min(grow, fade), ReachCurve);
            }
        }

        public bool Active => age < durationTicks;

        public Color Tint { get; }

        public static Color TintFor(Color source)
        {
            Color.RGBToHSV(source, out float h, out float s, out float v);
            Color bright = Color.HSVToRGB(h, s, Mathf.Max(v, PoisonCloudVisuals.MinBrightness));
            return Color.Lerp(bright, NightcatKnife.PoisonGreen, PoisonCloudVisuals.GreenHint);
        }

        public bool Contains(Vector2 p, int layer)
        {
            return layer == rippleLayer && Custom.DistLess(p, pos, Radius);
        }

        private Vector2 EmitterSpot(int index)
        {
            if (index == 0)
            {
                return pos;
            }
            Vector2 dir = Custom.DegToVec(45f + (index - 1) * 360f / (Emitters - 1));
            for (float reach = NightcatKnife.InkSpreadFor(maxRadius); reach > 20f; reach -= NightcatKnife.InkSpreadFor(maxRadius) / 3f)
            {
                Vector2 spot = pos + dir * reach;
                if (!room.GetTile(spot).Solid)
                {
                    return spot;
                }
            }
            return pos;
        }

        private void SpawnPuff()
        {
            int at = puffsSpawned % Emitters;
            var puff = new BlackHaze.BigBlackHaze(spots![at], hazes![at], Random.value);
            room.AddObject(puff);
            puffs.Add(puff);
            puffsSpawned++;
        }

        private void Begin()
        {
            hazes = new BlackHaze[Emitters];
            spots = new Vector2[Emitters];
            for (int i = 0; i < Emitters; i++)
            {
                spots[i] = EmitterSpot(i);
                hazes[i] = new BlackHaze(room, spots[i]) { rippleLayer = rippleLayer };
                room.AddObject(hazes[i]);
                PoisonCloudVisuals.Register(hazes[i], this);
            }
            for (int i = 0; i < Emitters; i++)
            {
                SpawnPuff();
            }
            if (simpleVfx)
            {
                simpleGlow = new PoisonSimpleGlow(this);
                room.AddObject(simpleGlow);
            }
            obscurer = new PoisonVisionObscurer(this);
            room.AddObject(obscurer);
        }

        private bool InkGone()
        {
            for (int i = 0; i < puffs.Count; i++)
            {
                if (!puffs[i].slatedForDeletetion)
                {
                    return false;
                }
            }
            if (hazes != null)
            {
                for (int i = 0; i < hazes.Length; i++)
                {
                    if (hazes[i].particles.Count > 0)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        public override void Update(bool eu)
        {
            base.Update(eu);
            if (room == null)
            {
                return;
            }
            if (age == 0)
            {
                Begin();
            }
            if (hazes == null || spots == null)
            {
                return;
            }
            if (NightcatKnife.DebugShowPoisonRadius && ring == null)
            {
                ring = new PoisonRadiusRing(this);
                room.AddObject(ring);
            }
            for (int i = 0; i < Emitters; i++)
            {
                hazes[i].MoveTo(spots[i], eu);
            }
            if (age >= durationTicks)
            {
                obscurer?.Destroy();
                AgePuffs();
                age++;
                if (InkGone() || age >= durationTicks + CleanupTicks)
                {
                    Destroy();
                }
                return;
            }
            if (!simpleVfx && age < durationTicks - WispLifeTicks)
            {
                for (int i = 0; i < WispsPerTick; i++)
                {
                    hazes[(age * WispsPerTick + i) % Emitters].EmitSmoke(
                        Custom.RNV() * Mathf.Lerp(8f, 30f, Random.value) * NightcatKnife.InkScaleFor(maxRadius),
                        1f
                    );
                }
            }
            if (age > 0 && age % PuffInterval == 0 && age < durationTicks - PuffFillTicks)
            {
                SpawnPuff();
            }
            AgePuffs();
            PoisonEffects.ApplyFrom(this);
            age++;
        }

        private void AgePuffs()
        {
            bool closing = age >= durationTicks - FadeTicks;
            for (int i = 0; i < puffs.Count; i++)
            {
                var puff = puffs[i];
                if (puff.slatedForDeletetion)
                {
                    continue;
                }
                if (closing || puff.age > PuffRetireAge)
                {
                    puff.age += PuffFadeBoost;
                }
            }
        }

        public override void Destroy()
        {
            obscurer?.Destroy();
            ring?.Destroy();
            simpleGlow?.Destroy();
            if (hazes != null)
            {
                for (int i = 0; i < hazes.Length; i++)
                {
                    if (!hazes[i].slatedForDeletetion)
                    {
                        hazes[i].Destroy();
                    }
                }
            }
            for (int i = 0; i < puffs.Count; i++)
            {
                if (!puffs[i].slatedForDeletetion)
                {
                    puffs[i].Destroy();
                }
            }
            base.Destroy();
        }
    }
}
