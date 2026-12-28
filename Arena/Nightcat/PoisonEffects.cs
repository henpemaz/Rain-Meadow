using System;
using System.Runtime.CompilerServices;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using RainMeadow.Arena.ArenaOnlineGameModes.TeamBattle;
using UnityEngine;

namespace RainMeadow.Arena.Nightcat
{
    public static class PoisonEffects
    {
        private class Exposure
        {
            public float value;
            public int lastTouchTick = -1000;
            public int lastTickDecayed = -1000;
            public AbstractCreature? lastSource;
            public bool mushroomLogged;
        }

        private static readonly ConditionalWeakTable<Creature, Exposure> exposures = new();
        private static readonly ConditionalWeakTable<Creature, object> poisonKills = new();

        public static bool KilledByPoison(Creature c) => c != null && poisonKills.TryGetValue(c, out _);

        public static void Apply()
        {
            On.Creature.Update += Creature_Update;
            On.Player.Update += Player_Update;
            IL.Player.MovementUpdate += Player_MovementUpdate;
            IL.RoomCamera.Update += RoomCamera_Update;
        }

        // track poison ticks
        private static int Now(Creature c) => c.room?.game?.clock ?? 0;

        private static bool IsLocal(Creature c) => c.abstractCreature.GetOnlineCreature()?.isMine == true;

        // real? affect the hud
        private static bool IsRealPlayer(Creature c) => c is Player { isNPC: false };

        public static float Current(Creature c)
        {
            return exposures.TryGetValue(c, out var e) ? e.value : 0f;
        }

        public static bool Poisoned(Creature c) => Current(c) > 0f;

        private static bool ShouldAffect(Creature c, PoisonCloud cloud)
        {
            return RejectedBy(c, cloud) == null;
        }

        private static string? RejectedBy(Creature c, PoisonCloud cloud)
        {
            if (c == null || c.dead || c.room == null || c.room != cloud.room)
            {
                return "dead or in another room";
            }
            if (c.inShortcut)
            {
                return "in a shortcut";
            }
            if (c is Player p && !p.isNPC && RainMeadow.isArenaMode(out _) && AmoebaSummonBehavior.IsSafeFromAmoeba(p))
            {
                return "safe in den (arena)";
            }
            bool selfTest = NightcatKnife.DebugPoisonSelf
                && (c.abstractCreature == cloud.creator || c.abstractCreature == cloud.knifeOwner);
            if (((c.abstractCreature == cloud.creator && !cloud.hostileThrow) || c.abstractCreature == cloud.knifeOwner) && !selfTest)
            {
                return "is the cloud creator";
            }
            if (c.abstractCreature.rippleLayer != cloud.rippleLayer)
            {
                return "rippleLayer mismatch";
            }
            if (!IsLocal(c))
            {
                return "not local";
            }
            if (selfTest)
            {
                return null;
            }
            if (IsRealPlayer(c))
            {
                // dont poison teammates
                if (RainMeadow.isArenaMode(out var arena))
                {
                    if (c.FriendlyFireSafetyCandidate(null))
                    {
                        return "friendly fire (arena)";
                    }
                    if (
                        TeamBattleMode.IsTeamBattleMode(out _)
                        && !arena.friendlyFire
                        && !cloud.hostileThrow
                        && ArenaHelpers.CheckSameTeam(c.abstractCreature.GetOnlineCreature()?.owner, cloud.creatorOwner)
                    )
                    {
                        return "friendly fire (arena team)";
                    }
                    return null;
                }
                // dont poison friends unless they like it
                if (RainMeadow.isStoryMode(out var story))
                {
                    return story.friendlyFire ? null : "friendly fire (story)";
                }
                return "neither arena nor story";
            }
            return null;
        }

        private static bool IsViewed(Creature c)
        {
            var cams = c.room?.game?.cameras;
            return cams != null && cams.Length > 0 && cams[0]?.followAbstractCreature == c.abstractCreature;
        }

        public static bool InsideAnyCloud(Creature c)
        {
            if (c == null || c.room == null)
            {
                return false;
            }
            var updateList = c.room.updateList;
            for (int i = 0; i < updateList.Count; i++)
            {
                if (updateList[i] is PoisonCloud cloud && !cloud.slatedForDeletetion && AnyChunkInside(c, cloud))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool InsideFriendlyCloud(Creature? c)
        {
            if (c == null || c.room == null || c.dead)
            {
                return false;
            }
            var updateList = c.room.updateList;
            for (int i = 0; i < updateList.Count; i++)
            {
                if (
                    updateList[i] is PoisonCloud cloud
                    && !cloud.slatedForDeletetion
                    && cloud.Active
                    && !cloud.hostileThrow
                    && AnyChunkInside(c, cloud)
                    && (
                        cloud.creator == c.abstractCreature
                        || (
                            TeamBattleMode.IsTeamBattleMode(out _)
                            && ArenaHelpers.CheckSameTeam(c.abstractCreature.GetOnlineCreature()?.owner, cloud.creatorOwner)
                        )
                    )
                )
                {
                    return true;
                }
            }
            return false;
        }

        private static bool AnyChunkInside(Creature c, PoisonCloud cloud)
        {
            for (int i = 0; i < c.bodyChunks.Length; i++)
            {
                if (cloud.Contains(c.bodyChunks[i].pos, c.abstractCreature.rippleLayer))
                {
                    return true;
                }
            }
            return false;
        }

        public static void ApplyFrom(PoisonCloud cloud)
        {
            var room = cloud.room;
            if (room == null)
            {
                return;
            }
            var creatures = room.abstractRoom.creatures;
            for (int i = 0; i < creatures.Count; i++)
            {
                var c = creatures[i].realizedCreature;
                if (c == null || !AnyChunkInside(c, cloud))
                {
                    continue;
                }
                string? rejected = RejectedBy(c, cloud);
                if (rejected != null)
                {
                    if (IsRealPlayer(c) && (IsLocal(c) || IsViewed(c)) && cloud.reportedRejections.Add(c.abstractCreature))
                    {
                        RainMeadow.Debug(
                            $"Nightcat poison: {c.abstractCreature} is inside a cloud by {cloud.creator} but was rejected: {rejected}"
                        );
                    }
                    continue;
                }
                Touch(c, cloud);
            }
        }

        private static void Touch(Creature c, PoisonCloud cloud)
        {
            var e = exposures.GetValue(c, _ => new Exposure());
            int now = Now(c);
            if (e.lastTouchTick == now)
            {
                return;
            }
            if (e.value <= 0f)
            {
                e.mushroomLogged = false;
                if (IsRealPlayer(c))
                {
                    RainMeadow.Debug(
                        $"Nightcat poison: exposure episode started for {c.abstractCreature}, cloud creator {cloud.creator}, exposure {e.value + 1f}"
                    );
                }
            }
            e.value += 1f;
            e.lastTouchTick = now;
            e.lastSource = cloud.creator ?? e.lastSource;

            if (c is Player player)
            {
                player.sporeParticleTicks = Mathf.Max(player.sporeParticleTicks, 40);
                player.Blink(160);
                player.camoRechargePenalty = 160;
                if (player.aerobicLevel < 0.5f) player.aerobicLevel = 1;
            }
            if (!IsRealPlayer(c))
            {
                for (int i = 0; i < c.bodyChunks.Length; i++)
                {
                    c.bodyChunks[i].vel *= 0.85f;
                }
            }

            float threshold = IsRealPlayer(c)
                ? NightcatKnife.DeathTicks
                : NightcatKnife.DeathTicks * Mathf.Max(1f, c.Template.baseDamageResistance);
            if (e.value >= threshold)
            {
                if (e.lastSource != null)
                {
                    // rwse stat trackers be like, "that wasn't shown on the kill feed so it didn't happen"
                    c.SetKillTag(e.lastSource);
                }
                poisonKills.GetValue(c, _ => new object());
                c.Die();
            }
        }

        private static void Creature_Update(On.Creature.orig_Update orig, Creature self, bool eu)
        {
            orig(self, eu);
            if (!exposures.TryGetValue(self, out var e) || e.value <= 0f)
            {
                return;
            }
            int now = Now(self);
            if (e.lastTickDecayed == now)
            {
                return;
            }
            e.lastTickDecayed = now;
            if (e.lastTouchTick < now - 1)
            {
                e.value = Mathf.Max(0f, e.value - NightcatKnife.ExposureDecay);
            }
        }

        private static void Player_Update(On.Player.orig_Update orig, Player self, bool eu)
        {
            if (!Poisoned(self))
            {
                orig(self, eu);
                TickCamoPenalty(self);
                ApplyRemoteExhaustion(self);
                SyncPoisonFlag(self);
                return;
            }
            var stats = self.slugcatStats;
            float pole = stats.poleClimbSpeedFac;
            float corridor = stats.corridorClimbSpeedFac;
            stats.poleClimbSpeedFac = pole * NightcatKnife.RunSpeedFactor;
            stats.corridorClimbSpeedFac = corridor * NightcatKnife.RunSpeedFactor;
            try
            {
                orig(self, eu);
            }
            finally
            {
                stats.poleClimbSpeedFac = pole;
                stats.corridorClimbSpeedFac = corridor;
            }
            TickCamoPenalty(self);
            ApplyRemoteExhaustion(self);
            SyncPoisonFlag(self);
        }

        private static void TickCamoPenalty(Player p)
        {
            if (p.camoRechargePenalty > 0 && !(ModManager.Watcher && p.SlugCatClass == Watcher.WatcherEnums.SlugcatStatsName.Watcher))
            {
                p.camoRechargePenalty--;
            }
        }

        private static void ApplyRemoteExhaustion(Player p)
        {
            if (p.isNPC)
            {
                return;
            }
            var online = p.abstractCreature.GetOnlineCreature();
            if (online == null || online.isMine)
            {
                return;
            }
            if (!online.TryGetData<PoisonStatusData>(out var data) || !data.exhausted)
            {
                return;
            }
            p.exhausted = true;
            if (!p.lungsExhausted || p.animation == Player.AnimationIndex.SurfaceSwim)
            {
                p.swimCycle += 0.05f;
            }
        }

        private static void SyncPoisonFlag(Player self)
        {
            if (self.isNPC)
            {
                return;
            }
            var online = self.abstractCreature.GetOnlineCreature();
            if (online == null || !online.isMine)
            {
                return;
            }
            bool now = !self.dead && Poisoned(self);
            bool tired = !self.dead && self.camoRechargePenalty > 0 && self.exhausted;
            if (!online.TryGetData<PoisonStatusData>(out var data))
            {
                if (!now && !tired)
                {
                    return;
                }
                data = online.AddData(new PoisonStatusData());
            }
            data.poisoned = now;
            data.exhausted = tired;
        }

        public static bool ShowsPoisoned(AbstractCreature? ac)
        {
            if (ac == null)
            {
                return false;
            }
            var realized = ac.realizedCreature;
            if (realized == null || realized.dead)
            {
                return false;
            }
            var online = ac.GetOnlineCreature();
            if (online == null)
            {
                return false;
            }
            if (online.isMine)
            {
                return Poisoned(realized);
            }
            return online.TryGetData<PoisonStatusData>(out var data) && data.poisoned;
        }

        public const string PoisonIcon = "miscDangerSymbol";

        private static void Player_MovementUpdate(ILContext il)
        {
            try
            {
                var c = new ILCursor(il);
                c.GotoNext(
                    MoveType.After,
                    i => i.MatchLdcR4(1.5f),
                    i => i.MatchLdarg(0),
                    i => i.MatchCall<Player>("get_Adrenaline"),
                    i => i.MatchCall<Mathf>("Lerp"),
                    i => i.MatchMul(),
                    i => i.OpCode == OpCodes.Stind_R4,
                    i => i.OpCode == OpCodes.Ldloc_3,
                    i => i.MatchLdcR4(1f),
                    i => i.MatchLdcR4(1.2f)
                );
                c.Index -= 3;
                c.Emit(OpCodes.Ldarg_0);
                c.EmitDelegate<Action<Player>>(SlowRunSpeed);
            }
            catch (Exception e)
            {
                RainMeadow.Error(e);
            }
        }

        // ploink this, riv
        private static void SlowRunSpeed(Player p)
        {
            if (!Poisoned(p))
            {
                return;
            }
            p.dynamicRunSpeed[0] *= NightcatKnife.RunSpeedFactor;
            p.dynamicRunSpeed[1] *= NightcatKnife.RunSpeedFactor;
        }

        private static void RoomCamera_Update(ILContext il)
        {
            try
            {
                var c = new ILCursor(il);
                int patched = 0;
                while (
                    c.TryGotoNext(
                        MoveType.After,
                        i => i.MatchCallOrCallvirt<Player>("get_Adrenaline"),
                        i => i.MatchStfld<RoomCamera>("mushroomMode")
                    )
                )
                {
                    c.Emit(OpCodes.Ldarg_0);
                    c.EmitDelegate<Action<RoomCamera>>(ApplyPoisonMushroom);
                    patched++;
                }
                if (patched == 0)
                {
                    RainMeadow.Error("Nightcat RoomCamera.Update IL patch failed: mushroomMode store not found");
                }
                else
                {
                    RainMeadow.Debug($"Nightcat RoomCamera.Update IL patched {patched} site(s)");
                }
            }
            catch (Exception e)
            {
                RainMeadow.Error(e);
            }
        }

        private static void ApplyPoisonMushroom(RoomCamera self)
        {
            if (self.followAbstractCreature?.realizedCreature is not Player p || !IsLocal(p))
            {
                return;
            }
            float e = Current(p);
            if (e > 0f)
            {
                float level = Mathf.Lerp(NightcatKnife.VisionFloor, 1f, Mathf.Clamp01(e / NightcatKnife.DeathTicks));
                self.mushroomMode = Mathf.Max(self.mushroomMode, level);
                if (exposures.TryGetValue(p, out var exposure) && !exposure.mushroomLogged)
                {
                    exposure.mushroomLogged = true;
                    RainMeadow.Debug($"Nightcat poison: mushroomMode raised to {level:0.00} for {p.abstractCreature}");
                }
                PoisonVisionOverlay.Ensure(self, p);
            }
        }
    }
}
