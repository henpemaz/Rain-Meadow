using System.Runtime.CompilerServices;
using RWCustom;
using UnityEngine;

namespace RainMeadow.Arena.Nightcat
{
    public static class NightcatKnife
    {

        // SO MANY THINGS THAT NEED TO BE MANAGED RAAAAAAA
        public const int TicksPerSecond = 40;

        // update cloudradius for managing the sizing of the other visual effects
        public const float CloudRadius = 155f;
        public const float InkFit = 0.8f;
        public const float InkReferenceRadius = 280f;
        public const float InkReferenceSpread = 110f;
        public const int RadiusMinPct = 50;
        public const int RadiusMaxPct = 200;
        public const int RadiusDefaultPct = 100;
        public static float InkScaleFor(float radius) => radius / InkReferenceRadius * InkFit;
        public static float InkSpreadFor(float radius) => InkReferenceSpread * InkScaleFor(radius);
        public static float RadiusFor(int pct) => CloudRadius * Mathf.Clamp(pct, RadiusMinPct, RadiusMaxPct) / 100f;

        // useful for seeing damage aoe
        public static bool DebugShowPoisonRadius = false;
        // i hate starting two clients
        public static bool DebugPoisonSelf = false;
        public const int DeathTicks = 240;
        public const float RecoverySeconds = 2f;
        public static float ExposureDecay => DeathTicks / (RecoverySeconds * TicksPerSecond - PoisonVisionOverlay.FadeOutTicks);
        public const int CooldownMinSec = 3;
        public const int CooldownMaxSec = 120;
        public const float VisionFloor = 0.4f;
        public const int DurationMinSec = 3;
        public const int DurationMaxSec = 30;
        public const int DurationDefaultSec = 10;
        public const float RunSpeedFactor = 0.65f;
        public static Color PoisonGreen = new Color(0.35f, 0.85f, 0.15f);

        public const int DrawTicks = 16;
        public const float KnifeDamage = 0f;
        public const float KnifeScale = 0.25f;
        public static readonly Color BladeTint = Color.white;
        public const float BladeLengthFrac = 0.6f;
        public const float BladeHalfWidthFrac = 0.15f;
        public const float BladeWidestFrac = 0.35f;
        public const float ShaftHalfWidthFrac = 0.05f;
        public const float FallbackKnifeLength = 40f;
        public const float DotCenterFrac = 0.115f;
        public const float DotRadiusFrac = 0.12f;
        public const int DotSegments = 12;
        public const int KnifeBodyVertices = 7;
        public const float ShoulderFrac = 0.5f - BladeLengthFrac;
        public const float WidestFrac = ShoulderFrac + BladeWidestFrac * BladeLengthFrac;

        public static float KnifeLength
        {
            get
            {
                if (Futile.atlasManager.DoesContainElementWithName("SmallSpear"))
                {
                    return Futile.atlasManager.GetElementWithName("SmallSpear").sourcePixelSize.y;
                }
                return FallbackKnifeLength;
            }
        }


        public static float BodyHalfWidthFrac(float yFrac)
        {
            if (yFrac <= ShoulderFrac)
            {
                return ShaftHalfWidthFrac;
            }
            if (yFrac <= WidestFrac)
            {
                return Mathf.Lerp(ShaftHalfWidthFrac, BladeHalfWidthFrac, Mathf.InverseLerp(ShoulderFrac, WidestFrac, yFrac));
            }
            return Mathf.Lerp(BladeHalfWidthFrac, 0f, Mathf.InverseLerp(WidestFrac, 0.5f, yFrac));
        }

        // behold, the kunai
        public static TriangleMesh MakeKnifeMesh()
        {
            float length = KnifeLength;
            float half = length * 0.5f;
            float shoulder = half - BladeLengthFrac * length;
            float widestY = shoulder + BladeWidestFrac * BladeLengthFrac * length;
            float bladeHalf = BladeHalfWidthFrac * length;
            float shaftHalf = ShaftHalfWidthFrac * length;
            var tris = new TriangleMesh.Triangle[5 + DotSegments];
            tris[0] = new(0, 1, 2);
            tris[1] = new(1, 2, 3);
            tris[2] = new(2, 3, 4);
            tris[3] = new(3, 4, 5);
            tris[4] = new(4, 5, 6);
            for (int i = 0; i < DotSegments; i++)
            {
                tris[5 + i] = new(KnifeBodyVertices, KnifeBodyVertices + 1 + i, KnifeBodyVertices + 1 + (i + 1) % DotSegments);
            }
            var mesh = new TriangleMesh("Futile_White", tris, true);
            mesh.MoveVertice(0, new Vector2(0f, half));
            mesh.MoveVertice(1, new Vector2(-bladeHalf, widestY));
            mesh.MoveVertice(2, new Vector2(bladeHalf, widestY));
            mesh.MoveVertice(3, new Vector2(-shaftHalf, shoulder));
            mesh.MoveVertice(4, new Vector2(shaftHalf, shoulder));
            mesh.MoveVertice(5, new Vector2(-shaftHalf, -half));
            mesh.MoveVertice(6, new Vector2(shaftHalf, -half));
            var dotCenter = new Vector2(0f, DotCenterFrac * length);
            float dotRadius = DotRadiusFrac * length;
            mesh.MoveVertice(KnifeBodyVertices, dotCenter);
            for (int i = 0; i < DotSegments; i++)
            {
                float theta = 2f * Mathf.PI * i / DotSegments;
                mesh.MoveVertice(KnifeBodyVertices + 1 + i, dotCenter + dotRadius * new Vector2(Mathf.Cos(theta), Mathf.Sin(theta)));
            }
            return mesh;
        }

        public static void ColorKnifeMesh(TriangleMesh mesh, Color blade, Color dot, float alpha, int bodyVertices = KnifeBodyVertices)
        {
            if (mesh.verticeColors == null)
            {
                return;
            }
            blade.a = alpha;
            dot.a = alpha;
            for (int i = 0; i < mesh.verticeColors.Length; i++)
            {
                mesh.verticeColors[i] = i < bodyVertices ? blade : dot;
            }
            mesh.Refresh();
        }

        // mark bombs for tracking
        private static readonly ConditionalWeakTable<AbstractPhysicalObject, KnifeMark> markedKnives = new();
        private static readonly ConditionalWeakTable<AbstractCreature, NightcatState> states = new();

        public static void Apply()
        {
            On.Player.Update += Player_Update;
            On.PlayerGraphics.Update += PlayerGraphics_Update;
            On.Weapon.ChangeMode += Weapon_ChangeMode;
            On.Weapon.Thrown += Weapon_Thrown;
            On.Spear.Update += Spear_Update;
            On.Spear.InitiateSprites += Spear_InitiateSprites;
            On.Spear.DrawSprites += Spear_DrawSprites;
            On.Player.ThrownSpear += Player_ThrownSpear;
            On.Player.Grabability += Player_Grabability;
            On.Spear.HitSomething += Spear_HitSomething_KunaiNoDamage;
            On.Spear.HitSomethingWithoutStopping += Spear_HitSomethingWithoutStopping;
            PoisonEffects.Apply();
            PoisonCloudVisuals.Apply();
            NightcatKnifeMeter.Apply();
            NightcatKnifeTail.Apply();
            NightcatMask.Apply();
        }

        public static int DurationSeconds()
        {
            if (RainMeadow.isArenaMode(out var arena))
            {
                return Mathf.Clamp(arena.nightcatPoisonDuration, DurationMinSec, DurationMaxSec);
            }
            return Mathf.Clamp(
                RainMeadow.rainMeadowOptions.ArenaNightcatPoisonDuration.Value,
                DurationMinSec,
                DurationMaxSec
            );
        }

        public static int RadiusPercent()
        {
            if (RainMeadow.isArenaMode(out var arena))
            {
                return Mathf.Clamp(arena.nightcatPoisonRadius, RadiusMinPct, RadiusMaxPct);
            }
            return Mathf.Clamp(
                RainMeadow.rainMeadowOptions.ArenaNightcatPoisonRadius.Value,
                RadiusMinPct,
                RadiusMaxPct
            );
        }

        public static int CooldownSeconds()
        {
            if (RainMeadow.isArenaMode(out var arena))
            {
                return Mathf.Clamp(arena.nightcatBombCooldown, CooldownMinSec, CooldownMaxSec);
            }
            return Mathf.Clamp(
                RainMeadow.rainMeadowOptions.ArenaNightcatBombCooldown.Value,
                CooldownMinSec,
                CooldownMaxSec
            );
        }

        public static bool ChangesEnabled => !RainMeadow.isArenaMode(out var arena) || arena.nightcatChangesEnabled;

        // bruh why does the smoke tank frames
        public static bool SimpleVfx => RainMeadow.isArenaMode(out var arena) && arena.arenaClientSettings?.nightcatSimpleVfx == true;

        public static bool IsActiveNightcat(Player p)
        {
            if (!ChangesEnabled)
            {
                return false;
            }
            if (p == null || p.SlugCatClass != SlugcatStats.Name.Night || p.dead)
            {
                return false;
            }
            if (OnlineManager.lobby == null)
            {
                return false;
            }
            if (!RainMeadow.isArenaMode(out _) && !RainMeadow.isStoryMode(out _))
            {
                return false;
            }
            return p.abstractCreature.GetOnlineCreature()?.isMine == true;
        }

        public static NightcatState StateOf(AbstractCreature ac) => states.GetValue(ac, _ => new NightcatState());

        public static bool TryGetState(Player p, out NightcatState state)
        {
            state = null!;
            if (!IsActiveNightcat(p))
            {
                return false;
            }
            state = StateOf(p.abstractCreature);
            return true;
        }

        public static bool IsNightcatKnife(AbstractPhysicalObject apo)
        {
            if (apo == null)
            {
                return false;
            }
            if (markedKnives.TryGetValue(apo, out _))
            {
                return true;
            }
            return apo.GetOnlineObject(out var opo) && opo != null && opo.TryGetData<NightcatKnifeData>(out _);
        }

        public class KnifeMark
        {
            public NightcatKnifeData data = new();
            public bool attached;
            public bool bursted;
            public bool impact;
            public Vector2 dir;
            public AbstractCreature? thrower;
        }

        public static bool TryGetKnifeData(AbstractPhysicalObject apo, out NightcatKnifeData data)
        {
            if (apo.GetOnlineObject(out var opo) && opo != null && opo.TryGetData<NightcatKnifeData>(out data))
            {
                return true;
            }
            if (markedKnives.TryGetValue(apo, out var mark))
            {
                data = mark.data;
                return true;
            }
            data = null!;
            return false;
        }

        private static void Player_Update(On.Player.orig_Update orig, Player self, bool eu)
        {
            if (TryGetState(self, out var pre) && pre.swallowSwap)
            {
                self.swallowAndRegurgitateCounter = 0;
            }
            orig(self, eu);
            if (!TryGetState(self, out var state))
            {
                return;
            }
            if (state.cooldownTicks > 0)
            {
                state.cooldownTicks--;
            }
            if (!self.input[0].pckp)
            {
                state.swallowSwap = false;
            }
            UpdateDraw(self, state);
            var online = self.abstractCreature.GetOnlineCreature();
            if (online != null)
            {
                if (!online.TryGetData<NightcatAvatarData>(out var avatarData))
                {
                    avatarData = online.AddData(new NightcatAvatarData());
                }
                avatarData.knifeReady = state.TailVisible;
            }
        }

        private static bool CanDraw(Player p, NightcatState state)
        {
            if (!state.Ready || p.room == null || p.inShortcut || !p.Consious || p.stun > 0)
            {
                return false;
            }
            if (!p.input[0].pckp || p.FreeHand() == -1)
            {
                return false;
            }
            for (int i = 0; i < p.grasps.Length; i++)
            {
                var held = p.grasps[i]?.grabbed;
                if (held == null)
                {
                    continue;
                }
                if (held is IPlayerEdible edible && edible.Edible)
                {
                    return false;
                }
            }
            return true;
        }

        private static void UpdateDraw(Player p, NightcatState state)
        {
            if (!CanDraw(p, state))
            {
                state.drawTicks = 0;
                return;
            }
            state.drawTicks++;
            if (state.drawTicks >= DrawTicks)
            {
                state.drawTicks = 0;
                DrawKnife(p, state);
            }
        }

        private static void DrawKnife(Player p, NightcatState state)
        {
            int hand = p.FreeHand();
            if (hand == -1)
            {
                return;
            }
            var apo = CreateKnife(p);
            if (apo == null || apo.realizedObject is not Spear spear)
            {
                return;
            }
            if (p.graphicsModule is PlayerGraphics graphics)
            {
                spear.firstChunk.HardSetPosition(graphics.hands[hand].pos);
            }
            p.SlugcatGrab(spear, hand);
            spear.PickedUp(p);
            state.StartCooldown(CooldownSeconds());
            state.swallowSwap = true;
            p.swallowAndRegurgitateCounter = 0;
        }

        private static void PlayerGraphics_Update(On.PlayerGraphics.orig_Update orig, PlayerGraphics self)
        {
            if (self.owner is Player p && TryGetState(p, out var state) && state.drawTicks > 0 && state.Ready)
            {
                int hand = p.FreeHand();
                if (hand != -1)
                {
                    self.hands[hand].reachingForObject = true;
                    self.hands[hand].absoluteHuntPos = NightcatKnifeTail.TailPoint(self, 1f, out _);
                }
            }
            orig(self);
        }

        public static AbstractSpear? CreateKnife(Player p)
        {
            var room = p.room;
            if (room == null)
            {
                return null;
            }
            var apo = new AbstractSpear(
                room.world,
                null,
                p.abstractCreature.pos,
                room.game.GetNewID(),
                false
            );
            apo.rippleLayer = p.abstractPhysicalObject.rippleLayer;
            apo.rippleBothSides = p.abstractPhysicalObject.rippleBothSides;
            var mark = new KnifeMark();
            var creatorOnline = p.abstractCreature.GetOnlineCreature();
            mark.data.creator = creatorOnline?.id;
            mark.data.durationSec = DurationSeconds();
            mark.data.radiusPct = RadiusPercent();
            mark.data.color = KnifeColor(p, creatorOnline);
            markedKnives.Add(apo, mark);
            room.abstractRoom.AddEntity(apo);
            apo.RealizeInRoom();
            if (apo.realizedObject is not Spear spear)
            {
                RainMeadow.Error($"Nightcat knife {apo} did not realize");
                DestroyKnife(apo);
                return null;
            }
            spear.spearDamageBonus = KnifeDamage;
            TryAttachKnifeData(apo, mark);
            RainMeadow.Debug($"Nightcat knife {apo} created by {p.abstractCreature}");
            return apo;
        }

        private static void TryAttachKnifeData(AbstractPhysicalObject apo, KnifeMark mark)
        {
            if (mark.attached || !apo.GetOnlineObject(out var opo) || opo == null)
            {
                return;
            }
            if (!opo.TryGetData<NightcatKnifeData>(out _))
            {
                opo.AddData(mark.data);
            }
            mark.attached = true;
        }

        private static void Spear_DrawSprites(
            On.Spear.orig_DrawSprites orig,
            Spear self,
            RoomCamera.SpriteLeaser sLeaser,
            RoomCamera rCam,
            float timeStacker,
            Vector2 camPos
        )
        {
            orig(self, sLeaser, rCam, timeStacker, camPos);
            if (sLeaser.sprites == null || sLeaser.sprites.Length == 0 || sLeaser.sprites[0] == null)
            {
                return;
            }
            if (!IsNightcatKnife(self.abstractPhysicalObject) || !TryGetKnifeData(self.abstractPhysicalObject, out var data))
            {
                return;
            }
            var blade = sLeaser.sprites[0];
            if (blade is not TriangleMesh && sLeaser.sprites.Length == 1)
            {
                self.reinitiateSpritesOnDraw = true;
            }
            blade.scale = KnifeScale;
            if (blade is TriangleMesh tm)
            {
                ColorKnifeMesh(tm, BladeTint, data.color, 1f);
            }
            else
            {
                blade.color = BladeTint;
            }
        }

        private static void Spear_InitiateSprites(
            On.Spear.orig_InitiateSprites orig,
            Spear self,
            RoomCamera.SpriteLeaser sLeaser,
            RoomCamera rCam
        )
        {
            orig(self, sLeaser, rCam);
            if (
                sLeaser.sprites == null
                || sLeaser.sprites.Length != 1
                || sLeaser.sprites[0] is TriangleMesh
                || !IsNightcatKnife(self.abstractPhysicalObject)
            )
            {
                return;
            }
            sLeaser.sprites[0].RemoveFromContainer();
            sLeaser.sprites[0] = MakeKnifeMesh();
            self.AddToContainer(sLeaser, rCam, null);
        }

        private static Player.ObjectGrabability Player_Grabability(On.Player.orig_Grabability orig, Player self, PhysicalObject obj)
        {
            var result = orig(self, obj);
            if (result == Player.ObjectGrabability.BigOneHand && obj is Spear && IsNightcatKnife(obj.abstractPhysicalObject))
            {
                return Player.ObjectGrabability.OneHand;
            }
            return result;
        }


        private static void Player_ThrownSpear(On.Player.orig_ThrownSpear orig, Player self, Spear spear)
        {
            orig(self, spear);
            if (IsNightcatKnife(spear.abstractPhysicalObject))
            {
                spear.spearDamageBonus = KnifeDamage;
            }
        }

        private static bool Spear_HitSomething_KunaiNoDamage(On.Spear.orig_HitSomething orig, Spear self, SharedPhysics.CollisionResult result, bool eu)
        {
            if (result.obj is not Creature || !IsNightcatKnife(self.abstractPhysicalObject))
            {
                return orig(self, result, eu);
            }
            float saved = self.spearDamageBonus;
            self.spearDamageBonus = 0f;
            try
            {
                return orig(self, result, eu);
            }
            finally
            {
                self.spearDamageBonus = saved;
            }
        }

        private static void Spear_HitSomethingWithoutStopping(
            On.Spear.orig_HitSomethingWithoutStopping orig,
            Spear self,
            PhysicalObject obj,
            BodyChunk chunk,
            PhysicalObject.Appendage appendage
        )
        {
            if (!IsNightcatKnife(self.abstractPhysicalObject) || obj is not Creature crit)
            {
                orig(self, obj, chunk, appendage);
                return;
            }
            if (
                obj.abstractPhysicalObject.rippleLayer != self.abstractPhysicalObject.rippleLayer
                && !obj.abstractPhysicalObject.rippleBothSides
                && !self.abstractPhysicalObject.rippleBothSides
            )
            {
                return;
            }
            if (self.thrownBy != null)
            {
                crit.SetKillTag(self.thrownBy.abstractCreature);
            }
            crit.Stun(80);
        }

        public static Color KnifeColor(Player p, OnlineCreature? oc)
        {
            if (oc != null && oc.TryGetData<SlugcatCustomization>(out var customization))
            {
                return customization.bodyColor;
            }
            return PlayerGraphics.SlugcatColor(p.playerState.slugcatCharacter);
        }

        public static void SpawnPoisonBurst(
            Room room,
            Vector2 pos,
            int durationSec,
            int radiusPct,
            Color color,
            AbstractCreature? creator,
            int rippleLayer,
            AbstractCreature? knifeOwner
        )
        {
            int durationTicks = Mathf.Clamp(durationSec, DurationMinSec, DurationMaxSec) * TicksPerSecond;
            room.AddObject(new PoisonCloud(pos, durationTicks, color, creator, rippleLayer, radiusPct, knifeOwner));
            var tint = PoisonCloud.TintFor(color);
            room.AddObject(new Explosion.ExplosionLight(pos, 160f, 1f, 5, tint));
            for (int i = 0; i < 8; i++)
            {
                room.AddObject(
                    new Spark(
                        pos,
                        Custom.RNV() * Mathf.Lerp(4f, 14f, UnityEngine.Random.value),
                        Color.Lerp(tint, Color.white, UnityEngine.Random.value * 0.5f),
                        null,
                        11,
                        28
                    )
                );
            }
            // i'd rather use a different sound but how does one make "explosion but its poison"?
            room.PlaySound(SoundID.Puffball_Eplode, pos);
        }

        private static void Weapon_Thrown(
            On.Weapon.orig_Thrown orig,
            Weapon self,
            Creature thrownBy,
            Vector2 thrownPos,
            Vector2? firstFrameTraceFromPos,
            IntVector2 throwDir,
            float frc,
            bool eu
        )
        {
            orig(self, thrownBy, thrownPos, firstFrameTraceFromPos, throwDir, frc, eu);
            if (self is not Spear || thrownBy == null)
            {
                return;
            }
            var apo = self.abstractPhysicalObject;
            if (!IsNightcatKnife(apo))
            {
                return;
            }
            if (apo.GetOnlineObject(out var opo) && opo != null && !opo.isMine)
            {
                return;
            }
            markedKnives.GetValue(apo, _ => new KnifeMark()).thrower = thrownBy.abstractCreature;
        }

        private static void Weapon_ChangeMode(On.Weapon.orig_ChangeMode orig, Weapon self, Weapon.Mode newMode)
        {
            var before = self.mode;
            orig(self, newMode);
            if (before != Weapon.Mode.Thrown || self.mode == Weapon.Mode.Thrown || self is not Spear spear)
            {
                return;
            }
            var apo = self.abstractPhysicalObject;
            if (!IsNightcatKnife(apo) || !apo.GetOnlineObject(out var opo) || opo == null || !opo.isMine)
            {
                return;
            }
            var mark = markedKnives.GetValue(apo, _ => new KnifeMark());
            if (mark.bursted || mark.impact)
            {
                return;
            }
            mark.impact = true;
            var vel = spear.firstChunk.vel;
            mark.dir = vel.sqrMagnitude > 1f ? vel.normalized : spear.throwDir.ToVector2();
        }

        private static void Spear_Update(On.Spear.orig_Update orig, Spear self, bool eu)
        {
            orig(self, eu);
            if (!markedKnives.TryGetValue(self.abstractPhysicalObject, out var mark))
            {
                return;
            }
            if (!mark.attached)
            {
                TryAttachKnifeData(self.abstractPhysicalObject, mark);
            }
            if (mark.impact && !mark.bursted)
            {
                BurstKnife(self, mark);
            }
        }

        private static void BurstKnife(Spear spear, KnifeMark mark)
        {
            mark.bursted = true;
            var apo = spear.abstractPhysicalObject;
            var room = spear.room;
            if (room != null && TryGetKnifeData(apo, out var data))
            {
                Vector2 pos = spear.firstChunk.pos;
                if (spear.mode == Weapon.Mode.StuckInWall)
                {
                    pos = (spear.stuckInWall ?? pos) - mark.dir * 10f;
                }
                var creatorOnline = data.creator?.FindEntity(true) as OnlineCreature;
                OnlineCreature? cloudCreator = mark.thrower?.GetOnlineCreature() ?? creatorOnline;
                SpawnPoisonBurst(room, pos, data.durationSec, data.radiusPct, data.color, cloudCreator?.creature ?? mark.thrower, apo.rippleLayer, creatorOnline?.creature);
                OnlineEntity? sender = null;
                if (apo.GetOnlineObject(out var opo) && opo != null)
                {
                    sender = cloudCreator != null && cloudCreator.currentlyJoinedResource == opo.currentlyJoinedResource
                        ? cloudCreator
                        : opo;
                }
                else if (cloudCreator != null && cloudCreator.currentlyJoinedResource is RoomSession)
                {
                    sender = cloudCreator;
                }
                sender?.BroadcastRPCInRoom(
                    NightcatRPCs.KnifeBurst,
                    cloudCreator,
                    creatorOnline,
                    room.abstractRoom.index,
                    pos,
                    data.durationSec,
                    data.radiusPct,
                    data.color,
                    apo.rippleLayer
                );
            }
            DestroyKnife(apo);
        }

        private static void DestroyKnife(AbstractPhysicalObject apo)
        {
            var real = apo.realizedObject;
            if (real != null)
            {
                for (int i = real.grabbedBy.Count - 1; i >= 0; i--)
                {
                    real.grabbedBy[i]?.Release();
                }
                real.Destroy();
                real.RemoveFromRoom();
            }
            apo.Destroy();
            apo.Room?.RemoveEntity(apo);
        }
    }
}
