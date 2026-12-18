using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using MoreSlugcats;
using RainMeadow.Arena.ArenaOnlineGameModes.ArenaChallengeModeNS;
using RWCustom;
using UnityEngine;

namespace RainMeadow;

public partial class RainMeadow
{
    public static bool sSpawningAvatar;
    public static bool sSpawningNonTransferable;
    public void PlayerHooks()
    {
        On.RainWorldGame.SpawnPlayers_bool_bool_bool_bool_WorldCoordinate += RainWorldGame_SpawnPlayers_bool_bool_bool_bool_WorldCoordinate; // Personas are set as non-transferable

        On.Player.ctor += Player_ctor;
        IL.Player.ctor += Player_ctor3;
        On.Player.GetInitialSlugcatClass += Player_GetInitialSlugcatClass;
        new Hook(typeof(Player).GetProperty("slugcatStats").GetGetMethod(), this.Player_slugcatStats);
        new Hook(typeof(Player).GetProperty("slugcatStats").GetGetMethod(), this.Player_slugcatStatsGourmandBack);
        IL.Player.Update += Player_Update;
        On.Player.Update += Player_Update1;
        On.Player.Die += PlayerOnDie;
        On.Player.Destroy += Player_Destroy;
        On.Player.Grabability += PlayerOnGrabability;
        On.Player.GrabUpdate += Player_GrabUpdate1;
        IL.Player.GrabUpdate += Player_GrabUpdate;
        IL.Player.GrabUpdate += Player_GrabUpdate_FixSpearmasterNeedles;
        IL.Player.GrabUpdate += Player_GrabUpdate_MonkShieldDrop;
        IL.Player.SwallowObject += Player_SwallowObject;
        On.Player.Regurgitate += Player_Regurgitate;
        On.Player.ThrowObject += Player_ThrowObject;
        On.Player.IsObjectThrowable += Player_IsObjectThrowable;
        On.Player.CanIPickThisUp += Player_CanIPickThisUp;
        On.Player.SpitUpCraftedObject += Player_SpitUpCraftedObject;
        IL.Player.Collide += Player_Collide;
        On.Player.SlugSlamConditions += Player_SlugSlamConditions;
        IL.Player.ClassMechanicsArtificer += Player_ClassMechanicsArtificer;
        IL.Player.PyroDeath += PhysicalObject_Explode;
        On.Player.CanMaulCreature += Player_CanMaulCreature;
        On.Player.AddFood += Player_AddFood;
        On.Player.AddQuarterFood += Player_AddQuarterFood;
        On.Player.SubtractFood += Player_SubtractFood;
        On.Player.FoodInRoom_bool += Player_FoodInRoom;
        On.Mushroom.BitByPlayer += Mushroom_BitByPlayer;
        On.KarmaFlower.BitByPlayer += KarmaFlower_BitByPlayer;
        On.PlayerGraphics.DrawSprites += PlayerGraphics_DrawSprites1;

        On.SlugcatHand.Update += SlugcatHand_Update;
        On.Player.GetHeldItemDirection += Player_GetHeldItemDirection;
        On.AbstractCreature.ctor += AbstractCreature_ctor;
        On.Player.ShortCutColor += Player_ShortCutColor;
        On.Player.checkInput += Player_checkInput;
        On.Weapon.HitSomethingWithoutStopping += Weapon_HitSomethingWithoutStopping;
        IL.Player.ThrowObject += Player_ThrowObject1;
        On.Player.SlugOnBack.Update += SlugOnBack_Update;
        On.PlayerCarryableItem.PickedUp += PlayerCarryableItem_PickedUp;
        IL.Player.checkInput += Player_checkInput_IgnoreIfCarryingSlugNPC;

        On.SlugcatStats.HiddenOrUnplayableSlugcat += SlugcatStatsOnHiddenOrUnplayableSlugcat;
        On.PlayerGraphics.DefaultSlugcatColor += PlayerGraphics_DefaultSlugcatColor;
        On.SlugcatHand.EngageInMovement += SlugcatHand_EngageInMovement;

        On.Player.GrabUpdate += Player_GrabUpdatePiggyBack;
        On.Player.CanIPutDeadSlugOnBack += Player_CanIPutDeadSlugOnBack;
        On.Player.CanEatMeat += Player_CanEatMeat;
        new Hook(typeof(Player).GetProperty("rippleLevel").GetGetMethod(), this.Player_SetRippleLevel);
        new Hook(typeof(Player).GetProperty("CanLevitate").GetGetMethod(), this.Player_SetLevitate);
        new Hook(typeof(Player).GetProperty("camoLimit").GetGetMethod(), this.Player_SetCamoDuration);
        new Hook(typeof(Player).GetProperty("maxRippleLevel").GetGetMethod(), this.Player_SetRippleLevel);
        new Hook(typeof(Watcher.CamoMeter).GetProperty("Unlocked").GetGetMethod(), this.CamoMeter_SetCamoMeter);
        new Hook(typeof(Watcher.CamoMeter).GetProperty("ForceShow").GetGetMethod(), this.CamoMeter_SetCamoMeter);
        new Hook(typeof(Player).GetProperty("CanSpawnDynamicWarpPoints").GetGetMethod(), this.Player_CanSpawnDynamicWarpPoints);

        On.Player.TickLevitation_bool += (On.Player.orig_TickLevitation_bool orig, Player self, bool levitateUp) =>
        {
            WatcherOverrideForLevitation = true;
            orig(self, levitateUp);
            WatcherOverrideForLevitation = false;
        };
        On.Player.MovementUpdate += (On.Player.orig_MovementUpdate orig, Player self, bool eu) =>
        {
            WatcherOverrideRippleLevel = true;
            orig(self, eu);
            WatcherOverrideRippleLevel = false;
        };
        On.Player.WatcherUpdate += (On.Player.orig_WatcherUpdate orig, Player self) =>
        {
            WatcherOverrideRippleLevel = true;
            orig(self);
            WatcherOverrideRippleLevel = false;
        };
        IL.Player.WatcherUpdate += Player_WatcherUpdate;
        IL.Player.CamoUpdate += Player_CamoUpdate;
        On.Player.ToggleCamo += Player_ToggleCamo;
        IL.Player.TransitionRippleUpdate += Player_TransitionRippleUpdate;

        On.Player.SetMalnourished += Player_SetMalnourished;
        new Hook(typeof(Player).GetProperty(nameof(Player.Malnourished)).GetGetMethod(), Player_get_Malnourished);

        // get tired and slam other players if we have gourmand our back
        IL.Player.SlugSlamConditions += GourmandOnBackMechanics;
        IL.Player.ClassMechanicsGourmand += GourmandOnBackMechanics;

        // use saints toungue if we have saint on our back.
        On.Player.UpdateMSC += Player_UpdateMSC;
        IL.Player.SlugOnBack.GraphicsModuleUpdated += SlugOnBack_GraphicsModuleUpdated;

        new Hook(typeof(Player).GetProperty(nameof(Player.CanPutSlugToBack)).GetGetMethod(), DisablePutOnBackWithSpearMasterAbility);
        new Hook(typeof(Player).GetProperty(nameof(Player.CanPutSpearToBack)).GetGetMethod(), DisablePutOnBackWithSpearMasterAbility);
        new Hook(typeof(Player).GetProperty(nameof(Player.CanRetrieveSlugFromBack)).GetGetMethod(), DisablePutOnBackWithSpearMasterAbility);
        new Hook(typeof(Player).GetProperty(nameof(Player.CanRetrieveSpearFromBack)).GetGetMethod(), DisablePutOnBackWithSpearMasterAbility);
        new Hook(typeof(Player).GetProperty(nameof(Player.CanRetrieveSpearFromBack)).GetGetMethod(), DisablePutOnBackWithSpearMasterAbility);
        new Hook(
            typeof(RainWorldGame).GetProperty(nameof(RainWorldGame.ActiveRippleLayer)).GetGetMethod(),
            this.RainWorldGame_ActiveRippleLayer_GetActiveRippleLayerForLocalPlayer
        );

        IL.Spear.HitSomething += Spear_HitSomething;
        On.Spear.ChangeMode += Spear_ChangeMode_RemoveDeflectMark;
        IL.Player.ClassMechanicsArtificer += Player_ClassMechanicsArtificer_OnWeaponParried;

        // IL.Player.GrabUpdate += Player_SynchronizeSocialEventDrop;
        // IL.Player.TossObject += Player_SynchronizeSocialEventDrop;
        // IL.Player.ReleaseObject += Player_SynchronizeSocialEventDrop;

        On.Player.ProcessDebugInputs += Player_ProcessDebugInputs;

        IL.MudUtils.UpdateMudSprite += MudUtils_UpdateMudSprite_DontDisplayMudInRippleSpace;
    }

    private void MudUtils_UpdateMudSprite_DontDisplayMudInRippleSpace(ILContext il)
    {
        try
        {
            ILCursor cursor = new ILCursor(il);
            if (cursor.TryGotoNext(MoveType.Before,
                x => x.MatchCallvirt(typeof(FNode).GetProperty(nameof(FNode.isVisible)).GetSetMethod())))
            {
                cursor.MoveAfterLabels();
                cursor.Emit(OpCodes.Ldarg_0);
                cursor.EmitDelegate((bool orig, Creature creature) =>
                {
                    // Debug($"Is mud of [{creature}/{creature.abstractCreature?.GetOnlineCreature()}] visible ? <{orig}><{creature.abstractCreature?.rippleLayer}><{creature.abstractCreature?.world?.game?.ActiveRippleLayer}>");
                    return orig
                        && creature.abstractCreature?.rippleLayer == 0
                        && creature.abstractCreature?.world?.game?.ActiveRippleLayer == 0;
                });
            }
            else
            {
                RainMeadow.Error("Couldn't find IL hook :<");
            }
        }
        catch (Exception e)
        {
            RainMeadow.Error("Error while IL hooking : " + e);
        }
    }

    public int RainWorldGame_ActiveRippleLayer_GetActiveRippleLayerForLocalPlayer(
        Func<RainWorldGame, int> orig,
        RainWorldGame self
    )
    {
        // Check the local player instead of the first player if online
        if (OnlineManager.lobby is not null)
        {
            int playerIndex = self.Players.FindIndex(x => x.IsLocal());
            AbstractCreature? myPlayer = playerIndex >= 0 ? self.Players[playerIndex] : null;
            if (self.session == null || myPlayer is null)
            {
                return 0;
            }
            return myPlayer.rippleLayer;
        }
        return orig(self);
    }

    private void Player_ProcessDebugInputs(On.Player.orig_ProcessDebugInputs orig, Player self)
    {
        if (OnlineManager.lobby != null && !self.abstractPhysicalObject.IsLocal()) return;
        orig(self);
    }

    // sync Artificer's parry. Cmon she needs it.
    public static void PlayArtiParryCustomSound(Weapon weapon)
    {
        weapon.room.PlaySound(SoundID.Spear_Bounce_Off_Creauture_Shell, weapon.firstChunk, false, 1.2f, 2f);
    }
    private void Player_ClassMechanicsArtificer_OnWeaponParried(ILContext il)
    {
        try
        {
            ILCursor cursor = new ILCursor(il);

            cursor.GotoNext(moveType: MoveType.After,
                i => i.MatchCallvirt<Weapon>(nameof(Weapon.SetRandomSpin))
            );
            // There's one occurence for the randomSpin and it's when a weapon is being deflected !

            cursor.Emit(OpCodes.Ldarg_0);
            cursor.Emit(OpCodes.Ldloc, 11);
            cursor.Emit(OpCodes.Ldloc, 23);
            cursor.EmitDelegate((Player player, List<Weapon> weapons, int i) =>
            {
                Weapon weapon = weapons[i]; // we grab the weapon from the local variables
                if (OnlineManager.lobby != null && i == 0) { PlayArtiParryCustomSound(weapon); } // play only in Meadow, not in local

                if (weapon.abstractPhysicalObject.GetOnlineObject() is not OnlinePhysicalObject onlineWeapon
                    || onlineWeapon.isMine // We don't need to do anything if the spear is ours
                    || player.abstractCreature.GetOnlineCreature() is not OnlineCreature onlineCreature
                    || !onlineCreature.isMine) return; // We don't fire if the parry isn't from the client

                RainMeadow.Debug($"ARTI PARRY !! {onlineCreature}, {onlineWeapon}, {onlineWeapon.owner}, Frame {Mathf.RoundToInt(ARTI_PARRY_MAX_COOLDOWN - player.pyroParryCooldown + 1)}");

                RealizedWeaponState? realizedWeaponState = GetAppropriateWeaponState(onlineWeapon);
                if (realizedWeaponState is null)
                {
                    RainMeadow.Error($"Failed to create the appropriate weapon state for obj {onlineWeapon}");
                    return;
                }

                onlineWeapon.Lock("parry", onlineWeapon.owner.InvokeRPC(RPCs.Weapon_CreatureDeflect, onlineWeapon, realizedWeaponState, true, i != 0));
                foreach (OnlinePlayer otherplayer in onlineWeapon.roomSession?.participants ?? [])
                {
                    if (otherplayer is not null && otherplayer != onlineWeapon.owner && !otherplayer.isMe)
                    {
                        otherplayer.InvokeRPC(RPCs.Weapon_CreatureDeflect, onlineWeapon, realizedWeaponState, true, i != 0);
                    }
                }
            });
        }
        catch (Exception e)
        {
            RainMeadow.Error(e);
        }
    }

    // sync Spear Deflect of creatures, notably by Gourmand, since sometimes creature.SpearStick() is too conditionnal to be 
    private void Spear_ChangeMode_RemoveDeflectMark(On.Spear.orig_ChangeMode orig, Spear self, Weapon.Mode newMode)
    {
        orig(self, newMode);
        if (newMode != Weapon.Mode.Free
            && self.abstractPhysicalObject.GetOnlineObject() is OnlinePhysicalObject onlineWeapon
            && onlineWeapon.IsLocked("deflected"))
        {
            onlineWeapon.ClearLock("deflected"); // remove deflect lock when not free anymore, avoiding latent lock junk
        }
    }
    private void Spear_HitSomething(ILContext il)
    {
        try
        {
            var cursor = new ILCursor(il);
            cursor.GotoNext(moveType: MoveType.After,
                i => i.MatchLdarg(0),
                i => i.MatchCallvirt<Weapon>(nameof(Weapon.SetRandomSpin))
            );
            // We go to the very end of the code, where if a weapon has not met the hitting criteria, it'll be deflected.

            cursor.Emit(OpCodes.Ldarg_0);
            cursor.Emit(OpCodes.Ldarg_1);
            cursor.EmitDelegate((Weapon weapon, SharedPhysics.CollisionResult result) =>
            {
                if (weapon.abstractPhysicalObject.GetOnlineObject() is OnlinePhysicalObject onlineWeapon
                    && result.obj is Creature target
                    && target.abstractCreature.GetOnlineCreature() is OnlineCreature onlineCreature)
                {
                    if (!onlineCreature.isMine)
                    {
                        // spear was already deflected, if an RPC comes in, we'll ignore it
                        onlineWeapon.Lock("deflected"); // Locking manually is abit sketchy, but it's kind of my only way.
                        RainMeadow.Debug($"{onlineCreature} deflected {onlineWeapon} that isn't mine ! Will ignore the RPC incoming.");
                    }
                    else if (!onlineWeapon.isMine) // We don't need to do anything if the spear is ours
                    {
                        // We limit that to only the case where the creature is yours but the spear isn't
                        RealizedWeaponState? realizedWeaponState = GetAppropriateWeaponState(onlineWeapon);
                        if (realizedWeaponState is null)
                        {
                            RainMeadow.Error($"Failed to create the appropriate weapon state for obj {onlineWeapon}");
                            return;
                        }

                        onlineWeapon.Lock("parry", onlineWeapon.owner.InvokeRPC(RPCs.Weapon_CreatureDeflect, onlineWeapon, realizedWeaponState, false, false));

                        foreach (OnlinePlayer player in onlineWeapon.roomSession?.participants ?? [])
                        {
                            if (player is not null && player != onlineWeapon.owner && !player.isMe)
                            {
                                player.InvokeRPC(RPCs.Weapon_CreatureDeflect, onlineWeapon, realizedWeaponState, false, false);
                            }
                        }
                    }
                }
            });
        }
        catch (Exception e)
        {
            Logger.LogError(e);
        }
    }

    public bool BottomPlayerUsingSpearmasterAbility(Player spearmaster, out Player user)
    {
        user = null!;
        if (OnlineManager.lobby == null) return false;
        if (!ModManager.MSC) return false;
        if (spearmaster.SlugCatClass != MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName.Spear) return false;

        if (GetBottomPlayer(spearmaster, MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName.Spear, out var bottom))
        {
            if (bottom.input[0].pckp && (bottom.input[0].y > 0))
            {
                user = bottom;
                return true;
            }
        }

        return false;
    }

    public bool DisablePutOnBackWithSpearMasterAbility(Func<Player, bool> orig, Player self)
    {
        bool orig_result = orig(self);
        if (OnlineManager.lobby != null) return orig_result;
        if (BottomPlayerUsingSpearmasterAbility(self, out _))
        {
            return false;
        }

        return orig_result;
    }

    // Used to override normal ripple level
    public static bool WatcherOverrideRippleLevel = false;
    // And for the "levitation calculation" ticks so we levitate like we had ripple lvl. 10
    public static bool WatcherOverrideForLevitation = false;

    private float Player_SetRippleLevel(Func<Player, float> orig, Player self)
    {
        if (isStoryMode(out var storyGameMode) && self.slugcatStats.name == Watcher.WatcherEnums.SlugcatStatsName.Watcher && storyGameMode.currentCampaign != Watcher.WatcherEnums.SlugcatStatsName.Watcher)
        {
            if (WatcherOverrideForLevitation) return 10f;
            if (WatcherOverrideRippleLevel) return 4f;
        }
        return orig(self);
    }
    private bool CamoMeter_SetCamoMeter(Func<Watcher.CamoMeter, bool> orig, Watcher.CamoMeter self)
    {
        if (isStoryMode(out var storyGameMode) && self.Player.slugcatStats.name == Watcher.WatcherEnums.SlugcatStatsName.Watcher && storyGameMode.currentCampaign != Watcher.WatcherEnums.SlugcatStatsName.Watcher)
        {
            return true;
        }
        return orig(self);
    }
    // This is funky. Can't seem to ever get it to only be true when airborne
    private bool Player_SetLevitate(Func<Player, bool> orig, Player self)
    {
        if (isStoryMode(out var storyGameMode) && self.slugcatStats.name == Watcher.WatcherEnums.SlugcatStatsName.Watcher && storyGameMode.currentCampaign != Watcher.WatcherEnums.SlugcatStatsName.Watcher)
        {
            return true;
        }
        return orig(self);
    }
    private float Player_SetCamoDuration(Func<Player, float> orig, Player self)
    {
        if (isStoryMode(out var storyGameMode) && self.slugcatStats.name == Watcher.WatcherEnums.SlugcatStatsName.Watcher && storyGameMode.currentCampaign != Watcher.WatcherEnums.SlugcatStatsName.Watcher)
        {
            return 1500f;
        }
        return orig(self);
    }
    private bool Player_CanSpawnDynamicWarpPoints(Func<Player, bool> orig, Player self)
    {
        if (isStoryMode(out var storyGameMode) && self.slugcatStats.name == Watcher.WatcherEnums.SlugcatStatsName.Watcher && storyGameMode.currentCampaign != Watcher.WatcherEnums.SlugcatStatsName.Watcher)
        {
            return false;
        }

        if (isArenaMode(out var arena) && arena.voidMasterEnabled)
        {
            return true;
        }


        return orig(self);
    }
    private void Player_ToggleCamo(On.Player.orig_ToggleCamo orig, Player self)
    {
        bool lastRippleState = self.room.game.cameras[0].lastRippleState;
        orig(self);
        if (!self.IsLocal(out _))
            self.room.game.cameras[0].lastRippleState = lastRippleState;
    }
    private void Player_TransitionRippleUpdate(ILContext il)
    {
        try
        {
            ILCursor c = new(il);
            ILLabel label = null;
            c.GotoNext(x => x.MatchLdarg(0), x => x.MatchLdfld<Player>(nameof(Player.isCamo)), x => x.MatchBrfalse(out label));
            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate(delegate (Player self)
            {
                return self.IsLocal(out _);
            });
            //if ripplespace avaliable, plays exiting ripple space animation when player isnt local.
            //its stupid how roomcamera doesnt use FullScreen Ripple and uses the transition ripple when player transitions to ripple screen
            //fsRipple only is used for the next rooms you enter if camera.lastRippleState is true. ToggleCamo hook prevents it being set true by non-local player
            c.Emit(OpCodes.Brfalse, label);
        }
        catch (Exception ex)
        {
            Error(ex);
        }
    }

    private void Player_CamoUpdate(ILContext il)
    {
        try
        {
            ILCursor c = new(il);
            ILLabel label = null;

            // We look for: self.rippleData (check if null/false)
            while (c.TryGotoNext(MoveType.After,
                x => x.MatchLdarg(0),                           // Load 'self'
                x => x.MatchLdfld<Player>("rippleData"),        // Load field 'rippleData'
                x => x.MatchBrfalse(out label)                  // Branch if null (capture the jump target)
            ))
            {
                c.Emit(OpCodes.Ldarg_0); // Load self again for the IsLocal check
                c.EmitDelegate<Func<Player, bool>>((self) =>
                {
                    return self.IsLocal();
                });
                c.Emit(OpCodes.Brfalse, label);
            }
        }
        catch (Exception ex)
        {
            Error(ex);
        }
    }

    private void Player_WatcherUpdate(ILContext il)
    {
        try
        {
            ILCursor c = new(il);
            ILLabel label = null;
            c.GotoNext(x => x.MatchLdsfld<ModManager>(nameof(ModManager.Watcher)), x => x.MatchBrfalse(out label));
            c.EmitDelegate(delegate ()
            {
                return isArenaMode(out _);
            });
            c.Emit(OpCodes.Brtrue, label); //skip sharing ripple layer with Players[0] which is host in arena

            c.GotoNext(MoveType.After, x => x.MatchLdarg(0), x => x.MatchCall<Player>("get_rippleLevel"), x => x.MatchLdcR4(0), x => x.MatchBleUn(out label));
            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate(delegate (Player player)
            {
                return isArenaMode(out _);
            });
            c.Emit(OpCodes.Brtrue, label); // Don't glow in arena mode

            c.GotoNext(MoveType.After, x => x.MatchLdarg(0), x => x.MatchCall<Player>("get_rippleLevel"), x => x.MatchLdcR4(5), x => x.MatchBltUn(out label));
            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate(delegate (Player player)
            {
                return player.IsLocal(out _); //dont play ripple music
            });
            c.Emit(OpCodes.Brfalse, label);
        }
        catch (Exception ex)
        {
            Error(ex);
        }
    }

    delegate bool orig_get_Malnourished(Player self);
    bool Player_get_Malnourished(orig_get_Malnourished orig, Player self)
    {
        if (OnlineManager.lobby != null && !self.isNPC)
        {
            if (slugcatStatsPerPlayer.TryGetValue(self, out var stats))
            {
                return stats.malnourished || stats.malnourishedByCreature;
            }
        }

        return orig(self);

    }



    void Player_SetMalnourished(On.Player.orig_SetMalnourished orig, Player self, bool m, bool malnourishedByCreature)
    {
        if (OnlineManager.lobby == null || self.isNPC)
        {
            orig(self, m, malnourishedByCreature);
            return;
        }

        var previous = self.slugcatStats;
        bool starving = malnourishedByCreature ? previous.malnourished : m;
        bool drained = malnourishedByCreature ? m : m && previous.malnourishedByCreature;
        var stats = new SlugcatStats(self.SlugCatClass, starving || drained);
        slugcatStatsPerPlayer.Remove(self);
        slugcatStatsPerPlayer.Add(self, stats);
        orig(self, m, malnourishedByCreature);
        // Vanilla reads the previous flags from the session stats, which online players do not share.
        stats.malnourished = starving;
        stats.malnourishedByCreature = drained;
        stats.foodToHibernate = starving ? stats.maxFood : SlugcatStats.SlugcatFoodMeter(stats.name).y;
    }
    private void SlugOnBack_GraphicsModuleUpdated(ILContext ctx)
    {
        try
        {
            ILCursor c = new(ctx);

            c.GotoNext(MoveType.After,
                //                 41	0078	ldarg.0
                // 42	0079	ldc.i4.0
                // 43	007A	call	instance void Player/SlugOnBack::ChangeOverlap(bool)
                x => x.MatchLdarg(0),
                x => x.MatchLdcI4(0),
                x => x.MatchCall<Player.SlugOnBack>(nameof(Player.SlugOnBack.ChangeOverlap))
            );

            c.Emit(OpCodes.Ldarg_0);
            c.Emit(OpCodes.Ldarg_2);
            c.EmitDelegate((Player.SlugOnBack self, bool eu) =>
            {
                if (OnlineManager.lobby != null && HasSlugcatClassOnBack(self.owner, MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName.Saint, out Player saint_player))
                {
                    Player bottom;
                    if (!GetBottomPlayer(self.owner, null, out bottom))
                    {
                        bottom = self.owner;
                    }
                    if (saint_player!.tongue.Attached && self.owner.onBack == null && bottom.IsLocal())
                    {
                        Vector2 moveTo = Vector2.Lerp(self.owner.bodyChunks[0].pos, self.slugcat.bodyChunks[0].pos - Custom.DirVec(self.owner.bodyChunks[1].pos, self.owner.bodyChunks[0].pos) * 14f, 0.75f);
                        Vector2 moveTo2 = Vector2.Lerp(self.owner.bodyChunks[1].pos, self.slugcat.bodyChunks[1].pos - Custom.DirVec(self.owner.bodyChunks[1].pos, self.owner.bodyChunks[0].pos) * 14f, 0.75f);
                        self.owner.bodyChunks[0].MoveFromOutsideMyUpdate(eu, moveTo);
                        self.owner.bodyChunks[1].MoveFromOutsideMyUpdate(eu, moveTo2);
                        float mass_ratio = (self.owner.bodyChunks[0].mass / self.slugcat.bodyChunks[1].mass) / 2f;
                        var offset = self.slugcat.bodyChunks[1].vel - self.owner.bodyChunks[0].vel;
                        self.owner.bodyChunks[0].vel += offset;
                        self.owner.bodyChunks[1].vel += offset;
                        self.slugcat.bodyChunks[1].vel -= offset * mass_ratio;
                        return true;
                    }
                }
                return false;
            });

            c.Emit(OpCodes.Ret);
            c.Index = c.Index - 1;
            c.Emit(OpCodes.Brfalse, c.Next.Next);



        }
        catch (Exception except)
        {
            RainMeadow.Error(except);
        }

    }
    private void Player_UpdateMSC(On.Player.orig_UpdateMSC orig, Player self)
    {
        orig(self);
        if (isArenaMode(out var arena))
        {
            if (self.SlugCatClass == MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName.Saint)
            {
                if (!arena.sainot)
                {
                    if (!arena.countdownInitiatedHoldFire)
                    {

                        if (self.monkAscension == false && self.godTimer != self.maxGodTime)
                        {

                            if (self.tongue.mode == Player.Tongue.Mode.Retracted && (self.input[0].x != 0 || self.input[0].y != 0 || self.input[0].jmp))
                            {
                                self.godTimer += 0.8f;
                            }
                            else
                            {
                                self.godTimer -= 0.8f;
                            }
                        }

                    }

                }

            }
        }
        if (OnlineManager.lobby != null && HasSlugcatClassOnBack(self, MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName.Saint, out Player saint_player))
        {
            if (self.tongue is not null && self.tongue.Attached)
            {
                self.tongue.Release();
            }


            if (self.IsLocal() && self.onBack == null)
            {
                if (!saint_player!.tongue.Attached)
                {
                    if (!MoreSlugcats.MMF.cfgOldTongue.Value && self.input[0].jmp && !self.input[1].jmp && !self.input[0].pckp && self.canJump <= 0 && self.bodyMode != Player.BodyModeIndex.Crawl && self.animation != Player.AnimationIndex.ClimbOnBeam && self.animation != Player.AnimationIndex.AntlerClimb && self.animation != Player.AnimationIndex.HangFromBeam
                            && saint_player!.SaintTongueCheck() &&
                            self.bodyMode != Player.BodyModeIndex.CorridorClimb && !self.corridorDrop &&
                            self.bodyMode != Player.BodyModeIndex.ClimbIntoShortCut && self.bodyMode != Player.BodyModeIndex.WallClimb &&
                            self.bodyMode != Player.BodyModeIndex.Swimming && self.animation != Player.AnimationIndex.VineGrab &&
                            self.animation != Player.AnimationIndex.ZeroGPoleGrab)
                    {
                        Vector2 vector = new Vector2((float)self.flipDirection, 0.7f);
                        Vector2 normalized = vector.normalized;
                        if (self.input[0].y > 0)
                        {
                            normalized = new Vector2(0f, 1f);
                        }
                        normalized = (normalized + self.mainBodyChunk.vel.normalized * 0.2f).normalized;
                        saint_player!.tongue.Shoot(normalized);
                    }
                }


                if (saint_player!.tongue.Attached)
                {
                    if (self.input[0].jmp && !self.input[1].jmp && saint_player!.tongueAttachTime >= 2)
                    {
                        float num = Mathf.Lerp(1f, 1.15f, self.Adrenaline);
                        if (self.grasps[0] != null && self.HeavyCarry(self.grasps[0].grabbed) && !(self.grasps[0].grabbed is Cicada))
                        {
                            num += Mathf.Min(Mathf.Max(0f, self.grasps[0].grabbed.TotalMass - 0.2f) * 1.5f, 1.3f);
                        }

                        self.bodyChunks[0].vel.y = 8f * num;
                        self.bodyChunks[1].vel.y = 7f * num;
                        self.jumpBoost = 8f;
                        saint_player!.tongue.Release();
                    }


                    if (self.input[0].y > 0)
                    {
                        saint_player!.tongue.decreaseRopeLength(3f);
                    }

                    if (saint_player!.input[0].x == 0)
                    {
                        saint_player!.input[0].x = self.input[0].x;
                    }

                    if (self.input[0].y < 0)
                    {
                        saint_player!.tongue.increaseRopeLength(3f);
                    }
                }
            }
        }
    }

    private void GourmandOnBackMechanics(ILContext ctx)
    {
        // generic hook for when somebody has gourmand on there back
        try
        {
            ILCursor c = new(ctx);

            // converts all 
            // this.SlugCatClass <some operator> MoreSlugcatsEnums.SlugcatStatsName.Gourmand)
            // this.SlugCatClass <some operator> MoreSlugcatsEnums.SlugcatStatsName.Gourmand) || this.slugonback.slugcat.SlugCatClass <some operator> MoreSlugcatsEnums.SlugcatStatsName.Gourmand)

            Mono.Cecil.MethodReference comparison = null!;
            int overriden_count = 0;
            while (c.TryGotoNext(MoveType.After,
                x => x.MatchLdarg(0),
                x => x.MatchLdfld<Player>(nameof(Player.SlugCatClass)),
                x => x.MatchLdsfld<MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName>(nameof(MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName.Gourmand)),
                x => x.MatchCall(out comparison)
            ))
            {
                overriden_count++;
                if (comparison.Name == "op_Equality")
                {
                    c.Emit(OpCodes.Ldarg, 0);
                    c.EmitDelegate(static (bool result, Player p) =>
                    {
                        return result || ((OnlineManager.lobby != null) && HasSlugcatClassOnBack(p, MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName.Gourmand, out _));
                    });
                }
                else if (comparison.Name == "op_Inequality")
                {
                    c.Emit(OpCodes.Ldarg, 0);
                    c.EmitDelegate(static (bool result, Player p) =>
                    {
                        return result && !((OnlineManager.lobby != null) && HasSlugcatClassOnBack(p, MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName.Gourmand, out _));
                    });
                }
                else
                {
                    RainMeadow.Error($"No comparison implementation for {comparison.Name}");
                }
            }

            RainMeadow.Debug($"Overriden {overriden_count} comparisons in {ctx.Method.Name}");
        }
        catch (Exception except)
        {
            RainMeadow.Error(except);
        }




    }

    public static bool HasSlugcatClassOnBack(Player player, SlugcatStats.Name name, out Player? onback)
    {
        onback = null;
        int i = 25;

        List<Player?> checked_players = new List<Player?> { null };

        while (player != null && ((--i) >= 0)) // builtin hard limit to prevent infinite loops.
        {
            if (player.slugOnBack is null) break;
            player = player.slugOnBack.slugcat;
            if (checked_players.Contains(player)) break;
            checked_players.Add(player);

            if (player.SlugCatClass == name)
            {
                onback = player;
            }
        }

        return onback != null;
    }

    public static bool GetBottomPlayer(Player player, SlugcatStats.Name? Ignoreclass, out Player bottom)
    {
        bottom = null;
        int i = 25;
        var tempBottom = player;
        while ((--i) >= 0)
        {
            if (tempBottom.onBack is null) break;
            tempBottom = tempBottom.onBack;
            // somebody is already acting as the backpack mechanic guy.
            if ((tempBottom.SlugCatClass == Ignoreclass) && (tempBottom.onBack != null))
            {
                return false;
            }
        }

        if (tempBottom != player)
        {
            bottom = tempBottom;
        }

        return bottom != null;
    }


    private Vector2 Player_GetHeldItemDirection(On.Player.orig_GetHeldItemDirection orig, Player self, int hand)
    {
        if (OnlineManager.lobby != null && self.handPointing == hand && self.graphicsModule is PlayerGraphics playerGraphics && self.grasps[hand].grabbed is Spear)
        {
            // scary math below
            var vector = Custom.DegToVec(Custom.AimFromOneVectorToAnother(self.firstChunk.pos, playerGraphics.hands[hand].pos));
            return vector;
            //Old second-step vector math. I believe this is supposed to be a basic rotation interpolate, but spearDir does *not* appear to do what it says on the tin, so it just breaks when walking. Keeping a copy commented in case I've misdiagnosed and it needs a revert.
            //return Vector3.Slerp(vector, Custom.DegToVec(90f + (80f + Mathf.Cos((float)(self.animationFrame + (self.leftFoot ? 9 : 3)) / 12f * 2f * (float)Math.PI) * 4f * playerGraphics.spearDir) * playerGraphics.spearDir), Mathf.Abs(playerGraphics.spearDir));
        }
        return orig(self, hand);
    }

    private bool Player_IsObjectThrowable(On.Player.orig_IsObjectThrowable orig, Player self, PhysicalObject obj)
    {
        if (isArenaMode(out var arenaOnline)
            && arenaOnline.arenaMonkShield
            && self.SlugCatClass == SlugcatStats.Name.Yellow)
        {
            // if we got two of them bad boys
            if (obj is DangleFruit && !self.isNPC)
            {
                for (int i = 0; i < self.grasps.Length; i++)
                {
                    if (self.grasps[i]?.grabbed is PhysicalObject other
                        && other != obj
                        && other is not DangleFruit
                        && orig(self, other))
                    {
                        return false;
                    }
                }
            }
        }
        return orig(self, obj);
    }

    private void SlugcatHand_Update(On.SlugcatHand.orig_Update orig, SlugcatHand self)
    {
        if (OnlineManager.lobby != null && self.owner.owner is Player player)
        {

            if (player.graphicsModule is PlayerGraphics playerGraphics && player.handPointing != -1)
            {
                playerGraphics.hands[player.handPointing].reachingForObject = true;
            }
            orig(self);

            int dir = player.ThrowDirection;
            if (dir != 0
                && self.limbNumber >= 0
                && self.limbNumber < player.grasps.Length
                && isArenaMode(out var arenaOnline)
                && arenaOnline.arenaMonkShield
                && player.SlugCatClass == SlugcatStats.Name.Yellow
                && !player.isNPC)
            {
                int shieldLimb = -1;
                for (int i = 0; i < player.grasps.Length; i++)
                {
                    if (player.grasps[i]?.grabbed is DangleFruit)
                    {
                        shieldLimb = i;
                        break;
                    }
                }

                if (shieldLimb == self.limbNumber)
                {
                    self.relativeHuntPos.x = Mathf.Abs(self.relativeHuntPos.x) * dir;
                }
                else if (shieldLimb >= 0 && player.grasps[self.limbNumber]?.grabbed != null)
                {
                    self.relativeHuntPos.x = -Mathf.Abs(self.relativeHuntPos.x) * dir;
                }
            }
        }
        else
        {
            orig(self);
        }
    }

    public bool SlugcatHand_EngageInMovement(On.SlugcatHand.orig_EngageInMovement orig, global::SlugcatHand self)
    {
        if (OnlineManager.lobby != null)
        {
            if (self.owner.owner is Player slugcat && !slugcat.isNPC && slugcat.onBack != null)
            {
                (self.owner as PlayerGraphics)!.airborneCounter = 0; // fix for weird hand movement when on back.
            }
        }

        return orig(self);
    }

    public bool Player_CanEatMeat(On.Player.orig_CanEatMeat orig, Player self, Creature crit)
    {
        if (OnlineManager.lobby != null)
        {
            if (self.standing && self.CanPutSlugToBack)
            {
                if (crit is Player p && p.dead && self.CanIPutDeadSlugOnBack(p))
                {
                    return false;
                }
            }
        }
        return orig(self, crit);
    }

    bool Player_CanIPutDeadSlugOnBack(On.Player.orig_CanIPutDeadSlugOnBack orig, Player self, Player pickUpCandidate)
    {
        if (OnlineManager.lobby != null)
        {
            if (pickUpCandidate == null || pickUpCandidate.isNPC) return false;
            if (isArenaMode(out var arena) && !arena.piggyBack) return false;
            return true;
        }

        return orig(self, pickUpCandidate);
    }

    Color PlayerGraphics_DefaultSlugcatColor(On.PlayerGraphics.orig_DefaultSlugcatColor orig, SlugcatStats.Name name)
    {
        Color orig_color = orig(name);
        if (OnlineManager.lobby != null)
        {
            if (ModManager.MSC && name == MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName.Slugpup)
            {
                return new Color(0.467f, 0.867f, 0.812f);
            }
        }

        return orig_color;
    }


    // Player Quick Piggy Backing from Stick Together Co-Op by WillowWisp 
    private void Player_GrabUpdatePiggyBack(On.Player.orig_GrabUpdate orig, Player self, bool eu)
    {
        orig(self, eu);
        if (OnlineManager.lobby == null) return;
        if (!self.IsLocal()) return;
        if (!OnlineManager.lobby.gameMode.PlayersCanStack)
        {
            return;
        }
        if (isArenaMode(out var arena))
        {
            if (arena.countdownInitiatedHoldFire)
            {
                return;
            }
        }

        float range = 26 + self.bodyChunks[1].rad;
        if (self.input[0].pckp && !self.input[1].pckp && self.onBack == null && self.room != null &&
            !self.isNPC && !self.pyroJumpped && !self.submerged && self.standing && self.lowerBodyFramesOffGround > 0)
        {
            foreach (PhysicalObject obj in self.room.physicalObjects[self.collisionLayer])
            {
                if (obj is Player other)
                {
                    if (other == self) continue;
                    if (other.slugOnBack == null) continue;
                    if (other.abstractCreature.GetAllConnectedObjects().Contains(self.abstractCreature)) continue;
                    if (other.isNPC) continue;
                    if (!Custom.DistLess(self.bodyChunks[1].pos, other.bodyChunks[0].pos, range)) continue;
                    if (!other.Consious) continue;
                    // if (other.onBack != null) continue; // this is pretty funny


                    var viable = false;
                    viable = viable || other.standing;
                    viable = viable || other.animation == Player.AnimationIndex.SurfaceSwim;
                    viable = viable || other.animation == Player.AnimationIndex.GrapplingSwing;
                    if (!viable) continue;
                    var myobj = self.abstractCreature.GetOnlineCreature();
                    if (myobj is null)
                    {
                        RainMeadow.Error($"{self.abstractCreature} is trying to backpack but it has no online presence.");
                        continue;
                    }
                    var otherobj = other.abstractCreature.GetOnlineCreature();
                    if (otherobj is null)
                    {
                        RainMeadow.Error($"{self.abstractCreature} is trying to backpack {other.abstractCreature} but it has no online presence.");
                        continue;
                    }

                    otherobj.Lock("slugonback", otherobj.owner.InvokeRPC(otherobj.HopOnBack, myobj));
                    other.slugOnBack?.SlugToBack(self);
                    break;
                }
            }
        }
    }

    private void PlayerCarryableItem_PickedUp(On.PlayerCarryableItem.orig_PickedUp orig, PlayerCarryableItem self, Creature upPicker)
    {
        orig(self, upPicker);
    }

    // This is Abysmal and doesn't work 
    // void Player_SynchronizeSocialEventDrop(ILContext context) { 
    //     try {
    //         ILCursor cursor = new(context);
    //         int socialeventdrops_found = 0;
    //         while (cursor.TryGotoNext(MoveType.Before, 
    //             x => x.MatchCall(nameof(SocialEventRecognizer), nameof(SocialEventRecognizer.CreaturePutItemOnGround)))) {
    //             ++socialeventdrops_found;
    //             cursor.EmitDelegate(Player_CreaturePutItem);
    //             cursor.Emit(OpCodes.Br_S, 2); // Skip CreaturePutItemOnGround
    //         }

    //         RainMeadow.Debug($"{context.Method.Name}: Found {socialeventdrops_found} calls to {nameof(SocialEventRecognizer.CreaturePutItemOnGround)}");
    //     } catch (Exception except) {
    //         RainMeadow.Error(except);
    //     }
    // }


    private void Player_GrabUpdate1(On.Player.orig_GrabUpdate orig, Player self, bool eu)
    {
        // STOP AUTO EATING
        if (isArenaMode(out _)
            && !self.isNPC
            && self.input != null
            && self.input.Length > 0
            && !self.input[0].pckp
            && self.eatCounter <= 15)
        {
            self.eatCounter = 40;
        }

        orig(self, eu);
        // if (isArenaMode(out var _))
        if (OnlineManager.lobby != null)
        {
            if (self.grasps != null)
            {
                for (int i = 0; i < self.grasps.Length; i++)
                {
                    if (self.grasps[i] != null)
                    {
                        if (self.grasps[i].grabbed is Player pl && pl.input[0].thrw)
                        {
                            if (pl.isNPC) return;
                            self.grasps[i].Release();
                        }
                    }
                }
            }
        }
    }

    // Hide the Meadow mode slugcat so it doesn't appear in menus (e.g. arena)
    private bool SlugcatStatsOnHiddenOrUnplayableSlugcat(On.SlugcatStats.orig_HiddenOrUnplayableSlugcat orig, SlugcatStats.Name i)
    {
        if (Ext_SlugcatStatsName.AllMeadowExtSlugcats.Contains(i))
        {
            return true;
        }

        return orig(i);
    }

    private void SlugOnBack_Update(On.Player.SlugOnBack.orig_Update orig, Player.SlugOnBack self, bool eu)
    {
        orig(self, eu);
        if (OnlineManager.lobby != null && self.slugcat != null)
        {
            if (self.slugcat.isNPC) return;

            self.slugcat.standing = true; // SlugNPCs do this in there AI. but it looks right for all players.
            self.slugcat.animation = Player.AnimationIndex.GrapplingSwing; // jolly does this
            self.slugcat.immuneToFallDamage += 10;
            if (self.slugcat.IsLocal() && self.slugcat.input[0].jmp)
            {
                var myobj = self.slugcat.abstractCreature.GetOnlineCreature();
                if (myobj is not null)
                {
                    var otherobj = self.owner.abstractCreature.GetOnlineCreature();
                    if (otherobj is not null)
                    {
                        otherobj.Lock("slugonback", otherobj.owner.InvokeRPC(otherobj.HopOffBack, myobj));
                    }
                    else
                    {
                        RainMeadow.Error($"{self.slugcat.abstractCreature} is trying to backpack {self.slugcat.abstractCreature} but it has no online presence.");
                    }
                }
                else
                {
                    RainMeadow.Error($"{self.owner.abstractCreature} is trying to backpack but it has no online presence.");
                }

                Player slugcat = self.slugcat;
                self.DropSlug(); //NOTE: makes self.slugcat null!
                slugcat.jumpChunk = self.owner.mainBodyChunk;
                slugcat.JumpOnChunk();
                return;
            }

            if (self.owner.input[0].pckp && (self.owner.input[0].y > 0) && self.HasASlug)
            {
                self.counter = 0;
            }
        }
    }

    private void Player_checkInput_IgnoreIfCarryingSlugNPC(ILContext context)
    {
        try
        {
            var cursor = new ILCursor(context);
            // if (this.controller != null)
            cursor.GotoNext(MoveType.After,
                x => x.MatchLdarg(0),
                x => x.MatchLdfld<Player>(nameof(Player.controller))
                // x => x.MatchBrfalse
            );

            cursor.Emit(OpCodes.Ldarg_0);
            cursor.EmitDelegate((Player.PlayerController controller, Player self) =>
            {
                if (OnlineManager.lobby != null && isStoryMode(out var _))
                {
                    if (controller is OnlineController && self.isNPC)
                    {
                        if (self.grabbedBy.FirstOrDefault(x => x.grabber is Player) is not null) return null;
                        if (self.onBack is not null) return null;
                    }
                }

                return controller;
            });

            // Delegate inserted after this.input[0] = RWInput.PlayerInput(num);


        }
        catch (Exception e)
        {
            Logger.LogError(e);
        }
    }

    // Sain't:  Let 1) Saint throw spears 2) at normal velocity if toggled
    private void Player_ThrowObject1(ILContext il)
    {
        try
        {
            var c = new ILCursor(il);
            var skip = il.DefineLabel();
            var skip2 = il.DefineLabel();

            c.GotoNext(moveType: MoveType.After,
                i => i.MatchLdarg(0),
                i => i.MatchLdfld<Player>("SlugCatClass"),
                i => i.MatchLdsfld<MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName>("Saint"),
                i => i.MatchCall("ExtEnum`1<SlugcatStats/Name>", "op_Equality"),
                i => i.MatchBrfalse(out skip)
                );
            c.EmitDelegate(() => isArenaMode(out var arena) && arena.sainot);
            c.Emit(OpCodes.Brtrue, skip);

            c.GotoNext(moveType: MoveType.After,
            i => i.MatchLdfld<Creature.Grasp>("grabbed"),
            i => i.MatchIsinst<Rock>(),
            i => i.MatchBrfalse(out skip2)
            );
            c.EmitDelegate(() => isArenaMode(out var arena) && arena.sainot);
            c.Emit(OpCodes.Brtrue, skip);

            c.MarkLabel(skip);
        }
        catch (Exception e)
        {
            Logger.LogError(e);
        }

    }

    private void Weapon_HitSomethingWithoutStopping(On.Weapon.orig_HitSomethingWithoutStopping orig, Weapon self, PhysicalObject obj, BodyChunk chunk, PhysicalObject.Appendage appendage)
    {
        if (isStoryMode(out var _))
        {
            if (obj is Player)
            {
                if (self.thrownBy == (obj as Player) && obj.IsLocal() && self is Spear)
                {
                    return;
                }
            }
        }
        orig(self, obj, chunk, appendage);
    }

    private void Player_checkInput(On.Player.orig_checkInput orig, Player self)
    {
        if (OnlineManager.lobby != null)
        {
            var onlineEntity = self.abstractCreature?.GetOnlineObject();
            if (onlineEntity is not null)
            {
                if (onlineEntity.isMine)
                { // If we own the player we don't need a controller
                    if (self.controller is OnlineController)
                    {
                        self.controller = null;
                    }

                }
                else
                {
                    if (self.controller is null)
                    { // If we don't own the player we need a controller
                        self.controller = new OnlineController(onlineEntity, self);
                    }

                    // If we're being held by a local player. they should request ownership of us
                    if (self.isNPC)
                    {
                        if (self.onBack is not null)
                        {
                            if (self.onBack.IsLocal() && onlineEntity.isTransferable && !onlineEntity.isPending)
                            {
                                try
                                {
                                    onlineEntity.Request();
                                }
                                catch (Exception except)
                                {
                                    RainMeadow.Debug(except);
                                }
                            }
                        }
                    }
                }
            }
        }

        orig(self);
        if (OnlineManager.lobby != null)
        {
            if (self.controller is null && self.room.world.game.cameras[0]?.hud is HUD.HUD hud
                && (hud.textPrompt?.pausedMode is true
                    || RMOverlayHUDMenu.GetOverlay()?.isFocusedOnMenu is true
                    || (!self.isNPC && hud.parts.OfType<SpectatorHud>().Any(x => x.isActive)
                        && RainMeadow.rainMeadowOptions.StopMovementWhileSpectateOverlayActive.Value)))
            {
                GameplayOverrides.StopPlayerMovement(self);
            }

            if (isArenaMode(out var arena))
            {
                if (arena.countdownInitiatedHoldFire)
                {
                    GameplayOverrides.HoldFire(self);
                }
            }

            if (ModManager.MSC)
            {
                if (BottomPlayerUsingSpearmasterAbility(self, out _))
                {
                    self.input[0].pckp = true;
                }
            }

            if (!self.isNPC)
            {
                Player? grabbingplayer = self.grabbedBy.FirstOrDefault(x => x.grabber is Player)?.grabber as Player;
                if (grabbingplayer != null)
                {
                    if (!self.input[0].AnyDirectionalInput && !self.input[0].jmp)
                    {
                        self.input[0].x = grabbingplayer.input[0].x;
                        self.input[0].y = grabbingplayer.input[0].y;
                        if (grabbingplayer.bodyMode == Player.BodyModeIndex.Crawl && self.standing)
                        {
                            self.input[0].y = -1;
                        }
                        if (grabbingplayer.bodyMode == Player.BodyModeIndex.Stand && !self.standing)
                        {
                            self.input[0].y = 1;
                        }

                        self.input[0].jmp = grabbingplayer.input[0].jmp;
                    }
                }

            }
        }
    }

    private void Player_Update(ILContext il)
    {
        try
        {
            // don't call GameOver if player is not ours
            var c = new ILCursor(il);
            ILLabel skip = il.DefineLabel();
            c.GotoNext(
                i => i.MatchLdarg(0),
                i => i.MatchLdfld<UpdatableAndDeletable>("room"),
                i => i.MatchLdfld<Room>("game"),
                i => i.MatchLdarg(0),
                i => i.MatchLdfld<Player>("dangerGrasp"),
                i => i.MatchCallOrCallvirt<RainWorldGame>("GameOver")
                );
            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate((Player self) => self.abstractPhysicalObject.IsLocal());
            c.Emit(OpCodes.Brfalse, skip);
            c.Index += 6;
            c.MarkLabel(skip);

            // don't try teleporting remote players when using dev tools
            c.Index = 0;
            ILLabel skipDevTools = il.DefineLabel();
            c.GotoNext(MoveType.After,
                i => i.MatchLdstr("v"),
                i => i.MatchCallOrCallvirt<UnityEngine.Input>(nameof(UnityEngine.Input.GetKey)),
                i => i.MatchLdloc(33),
                i => i.MatchAnd(),
                i => i.MatchBrfalse(out skipDevTools));
            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate((Player self) => self.abstractPhysicalObject.IsLocal());
            c.Emit(OpCodes.Brfalse, skipDevTools);

            // don't try to pull remote players using dev tools
            c.Index = 0;
            ILLabel skipDevTools2 = il.DefineLabel();
            c.GotoNext(MoveType.After,
                i => i.MatchLdstr("w"),
                i => i.MatchCallOrCallvirt<UnityEngine.Input>(nameof(UnityEngine.Input.GetKey)),
                i => i.MatchLdloc(33),
                i => i.MatchAnd(),
                i => i.MatchBrfalse(out skipDevTools2));
            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate((Player self) => self.abstractPhysicalObject.IsLocal());
            c.Emit(OpCodes.Brfalse, skipDevTools2);

            // don't handle shelter for meadow and remote scugs
            c.Index = 0;
            ILLabel skipShelter = null;
            c.GotoNext(i => i.MatchCallOrCallvirt<ShelterDoor>("Close"));
            c.GotoPrev(MoveType.After,
                i => i.MatchCallOrCallvirt<AbstractRoom>("get_shelter"),
                i => i.MatchBrfalse(out skipShelter)
                );
            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate((Player self) =>
            {
                if (OnlineManager.lobby != null)
                {
                    if (OnlineManager.lobby.gameMode is MeadowGameMode) // meadow crashes with msc assuming slugpupbars is there
                        return false;
                    //if (OnlineManager.lobby.gameMode is StoryGameMode storyGameMode && storyGameMode.readyForWin)
                    //    return true;
                    if (!self.abstractCreature.IsLocal()) // don't shelter if remote
                        return false;
                }
                return true;
            });
            c.Emit(OpCodes.Brfalse, skipShelter);
        }
        catch (Exception e)
        {
            Logger.LogError(e);
        }
    }

    public static ConditionalWeakTable<Player, PlayerExtras> playerExtras = new();
    public class PlayerExtras
    {
        public bool afkSleep;
        public int manualSleepDownCounter;
        public int timeSinceShelterWakeup;


        public bool flightlocked;
        public int capeFlyCounter;
    }
    public int afkSleepRequiredTime = 1200;
    public int manualSleepRequiredTime = 200;

    private void Player_Update1(On.Player.orig_Update orig, Player self, bool eu)
    {




        if (OnlineManager.lobby != null && self.objectInStomach != null)
            self.objectInStomach.pos = self.abstractCreature.pos;
        if (isStoryMode(out var gameMode) && self.abstractCreature.IsLocal() && !self.isNPC && gameMode.readyResetClock != self.abstractCreature.world.game.clock)
        {
            gameMode.storyClientData.readyForWin = false;
            gameMode.readyResetClock = self.abstractCreature.world.game.clock;
        }
        float wasSleepCurlUp = self.sleepCurlUp;

        orig(self, eu);
        if (isStoryMode(out var story) && !self.inShortcut && OnlineManager.players.Count > 4)
        {
            if (self.room.abstractRoom.shelter || self.room.IsGateRoom())
            {
                if (!self.IsLocal() && self.collisionLayer != 0)
                {
                    self.room.ChangeCollisionLayerForObject(self, 0);

                }
            }
            else
            {
                if (!self.IsLocal() && self.collisionLayer != 1)
                {
                    self.room.ChangeCollisionLayerForObject(self, 1);

                }
            }
        }

        if (isArenaMode(out ArenaOnlineGameMode arena) && !self.inShortcut)
        {
            int[] disabledCollisionChallenges = [60, 68]; //27, 44, 45, 55, and 58 all also have problems with player spawns bumping each other into death pits, but they also include creatures, which we still want to collide with.
                                                          //60 also has danglefruit that we don't collide with but that matters less. Ideally we'd set up a "just don't collide with players" collision layer, but this works for now.
            if (arena.countdownInitiatedHoldFire || (ArenaChallengeMode.IsChallengeMode(out ArenaChallengeMode challenge) && disabledCollisionChallenges.Contains(challenge.challengeID)))
            {
                if (self.collisionLayer != 0)
                {
                    self.room.ChangeCollisionLayerForObject(self, 0);
                }
            }
            else
            {
                if (self.collisionLayer != 1)
                {
                    self.room.ChangeCollisionLayerForObject(self, 1);
                }
            }
        }

        if (OnlineManager.lobby != null && self.IsLocal() && ModManager.JollyCoop)
        {
            if (self.cameraSwitchDelay > 0) self.cameraSwitchDelay--;

            if (self.input[0].mp)
            {
                if (!self.input[1].mp)
                {
                    self.jollyButtonDown = false;
                    for (int i = 2; i < self.input.Length - 1; i++)
                    {
                        if (self.input[i].mp && !self.input[i + 1].mp)
                        {
                            self.jollyButtonDown = true;
                            self.cameraSwitchDelay = -1;
                        }
                    }
                }
            }
            else
            {
                self.jollyButtonDown = false;
            }

            if (!self.input[0].mp && self.input[1].mp && self.cameraSwitchDelay == -1)
            {
                int num = 0;
                self.jollyButtonDown = false;
                for (int j = 2; j < self.input.Length && self.input[j].mp; j++)
                {
                    num++;
                }

                if (num <= self.CameraInputDelay)
                {
                    self.cameraSwitchDelay = 5;
                }
            }

            if (self.cameraSwitchDelay == 0)
            {
                self.TriggerCameraSwitch();
                self.cameraSwitchDelay = -1;
            }
        }

        //Sleeping when AFK
        if (OnlineManager.lobby != null)
        {
            var extras = playerExtras.GetOrCreateValue(self);
            if (self.IsLocal() && !self.inShortcut) //When entering a shortcut, Player.Update() *should* exit way before it gets here, but, occasionally it just decides not to I guess.
            {
                if (self.sleepCounter > 0) { extras.timeSinceShelterWakeup = 0; }
                else { extras.timeSinceShelterWakeup++; }

                bool isInvalidInputPressed = self.input[0].y > 0 || self.input[0].x != 0 || self.input[0].jmp || self.input[0].thrw || self.input[0].pckp || self.input[0].spec;
                bool hasReleasedDownEarly = self.input[0].y == 0 && extras.manualSleepDownCounter < manualSleepRequiredTime;

                if (isInvalidInputPressed || hasReleasedDownEarly) { extras.manualSleepDownCounter = 0; }
                else if (self.input[0].y < 0) { extras.manualSleepDownCounter++; }

                if ((extras.timeSinceShelterWakeup > afkSleepRequiredTime || extras.timeSinceShelterWakeup > manualSleepRequiredTime) && //touchedNoInputCounter and stillInStartShelter are liars. STOP FALLING ASLEEP WHEN WAKING UP.
                    self.onBack == null && //Check we're not piggybacked onto someone else (hilarious but looked very wrong).
                    ( //Check if we can fit a sleeping animation (the animation checks double as a consiousness check).
                        (self.bodyMode == Player.BodyModeIndex.Stand && self.IsTileSolid(1, -1, -1) && self.IsTileSolid(1, 0, -1) && self.IsTileSolid(1, 1, -1)) ||
                        (self.bodyMode == Player.BodyModeIndex.Crawl && self.IsTileSolid(0, 0, -1) && self.IsTileSolid(1, 0, -1))
                    )
                    && (self.touchedNoInputCounter > afkSleepRequiredTime || extras.manualSleepDownCounter > manualSleepRequiredTime)
                )
                { extras.afkSleep = true; }
                else
                { extras.afkSleep = false; }
            }
            if (extras.afkSleep)
            {
                self.standing = false;
                self.sleepCurlUp = Mathf.Max(wasSleepCurlUp, self.sleepCurlUp); // prevent decay
                self.sleepCurlUp = Mathf.Min(1f, self.sleepCurlUp + 0.02f); // add up
            }
            if (self.sleepCurlUp > 0 && !self.Consious) //When stunned or dead, the vanilla code stops decaying sleepCurlUp so we need to handle it ourselves. Technically this fixes an esoteric vanilla bug too.
            {
                //RainMeadow.Debug("Wake up and smell the PAIN, slugcat!");
                self.sleepCurlUp = 0f;
            }
            if (ModManager.MSC && self.SlugCatClass == MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName.Spear && extras.afkSleep && self.sleepCurlUp == 1f)
            { //For reasons beyond my comprehension, PlayerBlink() has a weird, possibly unintended "else" that makes specifically Spearmaster *not* close their eyes during sleepCurlUp.
                self.Blink(2); //Vanilla only avoids this issue because sleepCounter also closes eyes directly using Blink(). We're not using sleepCounter, so Spearmaster needs this insomnia cure.
            }
        }

        if (OnlineManager.lobby != null && !(ModManager.MSC &&
            self.SlugCatClass == MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName.Saint &&
            (self.KarmaCap >= 9 || (self.room.game.session is ArenaGameSession &&
                self.room.game.GetArenaGameSession.arenaSitting.gameTypeSetup.gameType == DLCSharedEnums.GameTypeID.Challenge &&
                self.room.game.GetArenaGameSession.arenaSitting.gameTypeSetup.challengeMeta.ascended))) &&
                SpecialEvents.EventActiveInLobby<SpecialEvents.Anniversary>())
        {

            if (self.IsLocal())
            {
                if (self.graphicsModule is not null && RainMeadow.cosmeticed_avatars.TryGetValue(self.graphicsModule, out var cosmetic) && cosmetic is SlugcatCape && !self.isNPC)
                {
                    var extras = playerExtras.GetOrCreateValue(self);
                    if (!self.Consious)
                    {
                        extras.capeFlyCounter = 0;
                        extras.flightlocked = true;
                    }

                    IntVector2 zero = new IntVector2(0, 0);
                    if (self.canJump > 0 || self.canWallJump > 0 || self.canCorridorJump > 0)
                    {
                        extras.flightlocked = false;
                    }
                    else
                    {
                        if (self.input[0].pckp && self.input[0].jmp && !self.input[1].jmp && !extras.flightlocked)
                        {
                            extras.capeFlyCounter = 100;
                            extras.flightlocked = true;
                        }
                    }

                    if (extras.capeFlyCounter > 0)
                    {
                        extras.capeFlyCounter--;
                        IntVector2 flyDir = new IntVector2(self.input[0].x, self.input[0].y);
                        Player.BodyModeIndex[] bannedBodyModes = [
                            Player.BodyModeIndex.CorridorClimb,
                            Player.BodyModeIndex.ClimbingOnBeam,
                            Player.BodyModeIndex.WallClimb,
                            Player.BodyModeIndex.Swimming,
                            Player.BodyModeIndex.ClimbIntoShortCut
                        ];


                        if ((flyDir.x == 0 && flyDir.y == 0) || bannedBodyModes.Contains(self.bodyMode))
                        {
                            extras.capeFlyCounter = 0;
                        }
                        else
                        {
                            self.animation = Player.AnimationIndex.None;
                            self.mainBodyChunk.vel *= 0.8f;
                            self.mainBodyChunk.vel += flyDir.ToVector2().normalized * 2f;
                            self.airInLungs = 1f;
                            self.standing = false;
                            self.WeightedPush(0, 1, Custom.DirVec(self.bodyChunks[0].pos, self.bodyChunks[1].pos), 1.0f);
                            foreach (BodyChunk chunk in self.bodyChunks) chunk.vel.y += self.gravity * Mathf.Pow(((float)Mathf.Min(20, extras.capeFlyCounter)) / 20.0f, 1.4f);
                        }

                    }
                }
            }

        }
    }

    private UnityEngine.Color Player_ShortCutColor(On.Player.orig_ShortCutColor orig, Player self)
    {

        if (OnlineManager.lobby != null)
        {
            if (RainMeadow.creatureCustomizations.TryGetValue(self, out var custom))
            {
                var color = orig(self);
                custom.ModifyBodyColor(ref color);
                return color;
            }
        }
        return orig(self);
    }

    private void KarmaFlower_BitByPlayer(On.KarmaFlower.orig_BitByPlayer orig, KarmaFlower self, Creature.Grasp grasp, bool eu)
    {
        orig(self, grasp, eu);
        if (OnlineManager.lobby != null && OnlineManager.lobby.gameMode is StoryGameMode)
        {
            if (self.bites < 1)
            {
                if (!OnlineManager.lobby.isOwner)
                {
                    OnlineManager.lobby.owner.InvokeOnceRPC(StoryRPCs.ReinforceKarma);
                }
                foreach (OnlinePlayer player in OnlineManager.players)
                {
                    if (!player.isMe)
                    {
                        player.InvokeOnceRPC(StoryRPCs.PlayReinforceKarmaAnimation);
                    }
                }
            }
        }
    }

    private void PlayerGraphics_DrawSprites1(On.PlayerGraphics.orig_DrawSprites orig, PlayerGraphics self, RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, UnityEngine.Vector2 camPos)
    {
        if (OnlineManager.lobby != null)
        {
            try
            {
                orig(self, sLeaser, rCam, timeStacker, camPos);
            }
            catch (System.Exception e)
            {
                RainMeadow.Error(e);
            }
        }
        else
        {
            orig(self, sLeaser, rCam, timeStacker, camPos);
        }

    }

    private void Player_GrabUpdate(ILContext il)
    {
        try
        {
            // remote spearmaster don't spawn spear
            var c = new ILCursor(il);
            var skip = il.DefineLabel();
            c.GotoNext(
                i => i.MatchLdloc(16),
                i => i.MatchLdfld<PlayerGraphics.TailSpeckles>("spearProg"),
                i => i.MatchLdcR4(1),
                i => i.MatchBneUn(out skip)
                );
            c.GotoNext(
                i => i.MatchLdarg(0),
                i => i.MatchLdfld<UpdatableAndDeletable>("room"),
                i => i.MatchLdfld<Room>("world"),
                i => i.MatchLdnull(),
                i => i.MatchLdarg(0),
                i => i.MatchLdfld<UpdatableAndDeletable>("room"),
                i => i.MatchLdarg(0),
                i => i.MatchCallOrCallvirt<Creature>("get_mainBodyChunk"),
                i => i.MatchLdfld<BodyChunk>("pos"),
                i => i.MatchCallOrCallvirt<Room>("GetWorldCoordinate"),
                i => i.MatchLdarg(0),
                i => i.MatchLdfld<UpdatableAndDeletable>("room"),
                i => i.MatchLdfld<Room>("game"),
                i => i.MatchCallOrCallvirt<RainWorldGame>("GetNewID"),
                i => i.MatchLdcI4(0),
                i => i.MatchNewobj<AbstractSpear>()
                );
            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate((Player self) =>
            {
                if (BottomPlayerUsingSpearmasterAbility(self, out var bottom))
                {
                    return bottom.IsLocal();
                }


                return self.abstractPhysicalObject.IsLocal();
            });
            c.Emit(OpCodes.Brfalse, skip);
        }
        catch (Exception e)
        {
            Logger.LogError(e);
        }
    }

    private void Player_GrabUpdate_MonkShieldDrop(ILContext il)
    {
        try
        {
            var c = new ILCursor(il);
            c.GotoNext(MoveType.Before,
                i => i.MatchLdarg(1),
                i => i.MatchCallOrCallvirt<Player>(nameof(Player.ReleaseObject)));
            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate((int graspIndex, Player self) =>
            {
                if (graspIndex >= 0
                    && graspIndex < self.grasps.Length
                    && !self.isNPC
                    && self.SlugCatClass == SlugcatStats.Name.Yellow
                    && isArenaMode(out var arenaOnline)
                    && arenaOnline.arenaMonkShield
                    && self.grasps[graspIndex]?.grabbed is DangleFruit)
                {
                    for (int i = 0; i < self.grasps.Length; i++)
                    {
                        if (i != graspIndex && self.grasps[i] != null)
                        {
                            return i;
                        }
                    }
                }
                return graspIndex;
            });
        }
        catch (Exception e)
        {
            Logger.LogError(e);
        }
    }

    private void Player_GrabUpdate_FixSpearmasterNeedles(ILContext il)
    {
        try
        {
            // spearmaster needle set state before registering
            var c = new ILCursor(il);
            int loc = 0;
            c.GotoNext(moveType: MoveType.After,
                // AbstractSpear abstractSpear = new AbstractSpear(room.world, null, room.GetWorldCoordinate(base.mainBodyChunk.pos), room.game.GetNewID(), explosive: false);
                i => i.MatchLdarg(0),
                i => i.MatchLdfld<UpdatableAndDeletable>("room"),
                i => i.MatchLdfld<Room>("world"),
                i => i.MatchLdnull(),
                i => i.MatchLdarg(0),
                i => i.MatchLdfld<UpdatableAndDeletable>("room"),
                i => i.MatchLdarg(0),
                i => i.MatchCall<Creature>("get_mainBodyChunk"),
                i => i.MatchLdfld<BodyChunk>("pos"),
                i => i.MatchCallvirt<Room>("GetWorldCoordinate"),
                i => i.MatchLdarg(0),
                i => i.MatchLdfld<UpdatableAndDeletable>("room"),
                i => i.MatchLdfld<Room>("game"),
                i => i.MatchCallvirt<RainWorldGame>("GetNewID"),
                i => i.MatchLdcI4(0),
                i => i.MatchNewobj<AbstractSpear>(),
                i => i.MatchStloc(out loc)
                );
            c.Emit(OpCodes.Ldloc, loc);
            c.EmitDelegate((AbstractSpear asp) =>
            {
                if (OnlineManager.lobby != null)
                {
                    asp.needle = true;
                }
            });
            c.GotoNext(moveType: MoveType.After,
                // room.abstractRoom.AddEntity(abstractSpear);
                i => i.MatchLdarg(0),
                i => i.MatchLdfld<UpdatableAndDeletable>("room"),
                i => i.MatchCallvirt<Room>("get_abstractRoom"),
                i => i.MatchLdloc(19),
                i => i.MatchCallvirt<AbstractRoom>("AddEntity")
                );
            // unset again because RealizeInRoom will assume dead
            c.Emit(OpCodes.Ldloc, loc);
            c.EmitDelegate((AbstractSpear asp) =>
            {
                if (OnlineManager.lobby != null)
                {
                    asp.needle = false;
                }
            });

            c.GotoNext(MoveType.Before,
                x => x.MatchCall<Player>(nameof(Player.FreeHand)));
            var delegate_givespeartobottomplayer = (Player self) =>
            {

                if (OnlineManager.lobby != null)
                {
                    if (BottomPlayerUsingSpearmasterAbility(self, out var bottom))
                    {
                        return bottom;
                    }
                }
                return self;
            };
            c.GotoNext(MoveType.After,
                x => x.MatchCall<Player>(nameof(Player.FreeHand)));
            c.Emit(OpCodes.Ldarg_0);
            c.Emit(OpCodes.Ldloc, 19);
            c.EmitDelegate((int freehand, Player p, AbstractSpear spear) =>
            {
                if (OnlineManager.lobby != null)
                {
                    Player bottomplayer = delegate_givespeartobottomplayer(p);
                    if (bottomplayer != p)
                    {
                        if (bottomplayer.IsLocal())
                        {
                            freehand = bottomplayer.FreeHand();
                            if (freehand != -1 && bottomplayer.CanIPickThisUp(spear.realizedObject))
                                bottomplayer.SlugcatGrab(spear.realizedObject, freehand);
                        }
                        return -1;
                    }
                }

                return freehand;

            });
        }
        catch (Exception e)
        {
            Logger.LogError(e);
        }
    }

    public static bool sUpdateFood = true;
    private Player? addingQuarterFood;

    private void Player_AddQuarterFood(On.Player.orig_AddQuarterFood orig, Player self)
    {
        if (OnlineManager.lobby is null || !sUpdateFood)
        {
            orig(self);
            return;
        }

        if (!OnlinePhysicalObject.map.TryGetValue(self.abstractPhysicalObject, out var onlineEntity))
        {
            RainMeadow.Error("Player doesn't have OnlineEntity counterpart!!");
            orig(self);
            return;
        }

        if (!onlineEntity.isMine) return;

        var state = (isStoryMode(out _) && !self.isNPC) ? (PlayerState)self.abstractCreature.world.game.Players[0].state : (PlayerState)self.State;
        var origFood = state.foodInStomach * 4 + state.quarterFoodPoints;

        // The fourth quarter calls AddFood(1). Report the combined change from this hook.
        var previousPlayer = addingQuarterFood;
        addingQuarterFood = self;
        try
        {
            orig(self);
        }
        finally
        {
            addingQuarterFood = previousPlayer;
        }

        if (self.isNPC) return;
        if (!OnlineManager.lobby.isOwner && OnlineManager.lobby.gameMode is StoryGameMode)
        {
            var newFood = state.foodInStomach * 4 + state.quarterFoodPoints;
            if (newFood != origFood) OnlineManager.lobby.owner.InvokeRPC(StoryRPCs.ChangeFood, (short)(newFood - origFood));
        }

        // hack
        if (self.slugcatStats.malnourished && state.foodInStomach >= ((self.redsIllness != null) ? self.redsIllness.FoodToBeOkay : self.slugcatStats.maxFood))
        {
            if (self.redsIllness != null)
            {
                self.redsIllness.GetBetter();
                return;
            }
            if (!self.isSlugpup)
            {
                self.SetMalnourished(false);
            }
            if (self.playerState is MoreSlugcats.PlayerNPCState)
            {
                (self.playerState as MoreSlugcats.PlayerNPCState).Malnourished = false;
            }
        }
    }

    private void Player_AddFood(On.Player.orig_AddFood orig, Player self, int add)
    {
        if (OnlineManager.lobby is null || !sUpdateFood)
        {
            orig(self, add);
            return;
        }

        if (!OnlinePhysicalObject.map.TryGetValue(self.abstractPhysicalObject, out var onlineEntity))
        {
            RainMeadow.Error("Player doesn't have OnlineEntity counterpart!!");
            orig(self, add);
            return;
        }

        if (!onlineEntity.isMine) return;

        var state = (isStoryMode(out _) && !self.isNPC) ? (PlayerState)self.abstractCreature.world.game.Players[0].state : (PlayerState)self.State;
        var origFood = state.foodInStomach * 4 + state.quarterFoodPoints;

        orig(self, add);

        if (self.isNPC) return;
        if (addingQuarterFood != self && !OnlineManager.lobby.isOwner && OnlineManager.lobby.gameMode is StoryGameMode)
        {
            var newFood = state.foodInStomach * 4 + state.quarterFoodPoints;
            if (newFood != origFood) OnlineManager.lobby.owner.InvokeRPC(StoryRPCs.ChangeFood, (short)(newFood - origFood));
        }

        // hack
        if (self.slugcatStats.malnourished && state.foodInStomach >= ((self.redsIllness != null) ? self.redsIllness.FoodToBeOkay : self.slugcatStats.maxFood))
        {
            if (self.redsIllness != null)
            {
                self.redsIllness.GetBetter();
                return;
            }
            if (!self.isSlugpup)
            {
                self.SetMalnourished(false);
            }
            if (self.playerState is MoreSlugcats.PlayerNPCState)
            {
                (self.playerState as MoreSlugcats.PlayerNPCState).Malnourished = false;
            }
        }
    }

    private void Player_SubtractFood(On.Player.orig_SubtractFood orig, Player self, int add)
    {
        if (OnlineManager.lobby is null || !sUpdateFood)
        {
            orig(self, add);
            return;
        }

        if (!OnlinePhysicalObject.map.TryGetValue(self.abstractPhysicalObject, out var onlineEntity))
        {
            RainMeadow.Error("Player doesn't have OnlineEntity counterpart!!");
            orig(self, add);
            return;
        }

        if (!onlineEntity.isMine) return;

        var state = (isStoryMode(out _) && !self.isNPC) ? (PlayerState)self.abstractCreature.world.game.Players[0].state : (PlayerState)self.State;
        var origFood = state.foodInStomach * 4 + state.quarterFoodPoints;

        orig(self, add);

        if (self.isNPC) return;
        if (!OnlineManager.lobby.isOwner && OnlineManager.lobby.gameMode is StoryGameMode)
        {
            var newFood = state.foodInStomach * 4 + state.quarterFoodPoints;
            if (newFood != origFood) OnlineManager.lobby.owner.InvokeRPC(StoryRPCs.ChangeFood, (short)(newFood - origFood));
        }

        // hack
        if (self.slugcatStats.malnourished && state.foodInStomach >= ((self.redsIllness != null) ? self.redsIllness.FoodToBeOkay : self.slugcatStats.maxFood))
        {
            if (self.redsIllness != null)
            {
                self.redsIllness.GetBetter();
                return;
            }
            if (!self.isSlugpup)
            {
                self.SetMalnourished(false);
            }
            if (self.playerState is MoreSlugcats.PlayerNPCState)
            {
                (self.playerState as MoreSlugcats.PlayerNPCState).Malnourished = false;
            }
        }
    }

    private int Player_FoodInRoom(On.Player.orig_FoodInRoom_bool orig, Player self, bool eatAndDestroy)
    {
        if (OnlineManager.lobby != null && OnlineManager.lobby.gameMode is StoryGameMode)
        {
            if (self.dead)
            {
                return self.FoodInStomach;
            }
        }
        return orig(self, eatAndDestroy);
    }

    private void Mushroom_BitByPlayer(On.Mushroom.orig_BitByPlayer orig, Mushroom self, Creature.Grasp grasp, bool eu)
    {
        orig(self, grasp, eu);
        if (OnlineManager.lobby != null && !OnlineManager.lobby.isOwner && OnlineManager.lobby.gameMode is StoryGameMode)
        {
            if (!OnlinePhysicalObject.map.TryGetValue((grasp.grabber as Player).abstractPhysicalObject, out var onlineEntity)) throw new InvalidProgrammerException("Player doesn't have OnlineEntity counterpart!!");
            if (!onlineEntity.isMine) return;

            OnlineManager.lobby.owner.InvokeOnceRPC(StoryRPCs.AddMushroomCounter);
        }
    }

    private void AbstractCreature_ctor(On.AbstractCreature.orig_ctor orig, AbstractCreature self, World world, CreatureTemplate creatureTemplate, Creature realizedCreature, WorldCoordinate pos, EntityID ID)
    {
        orig(self, world, creatureTemplate, realizedCreature, pos, ID);
        if (OnlineManager.lobby != null)
        {
            if (creatureTemplate.TopAncestor().type == CreatureTemplate.Type.Slugcat && self.state == null) // please, have a state like all other creatures PLEASE
            {
                self.state = new PlayerState(self, 0, Ext_SlugcatStatsName.OnlineSessionPlayer, false);
            }
            if (ModManager.MSC && creatureTemplate.TopAncestor().type == MoreSlugcats.MoreSlugcatsEnums.CreatureTemplateType.SlugNPC && self.state == null)
            {
                self.state = new PlayerNPCState(self, 0);
                self.abstractAI = new SlugNPCAbstractAI(self.world, self);
            }
            if (self.state == null) { Error($"Missing state for {self} of type {creatureTemplate}"); }
        }
    }

    // Avatars are set as non-transferable
    private AbstractCreature RainWorldGame_SpawnPlayers_bool_bool_bool_bool_WorldCoordinate(On.RainWorldGame.orig_SpawnPlayers_bool_bool_bool_bool_WorldCoordinate orig, RainWorldGame self, bool player1, bool player2, bool player3, bool player4, WorldCoordinate location)
    {
        if (OnlineManager.lobby != null)
        {
            sSpawningAvatar = true;
            AbstractCreature ac = OnlineManager.lobby.gameMode.SpawnAvatar(self, location);
            if (ac == null) ac = orig(self, player1, player2, player3, player4, location);
            sSpawningAvatar = false;

            return ac;
        }
        return orig(self, player1, player2, player3, player4, location);
    }

    public static ConditionalWeakTable<Player, SlugcatStats> slugcatStatsPerPlayer = new();

    private void Player_ctor(On.Player.orig_ctor orig, Player self, AbstractCreature abstractCreature, World world)
    {
        orig(self, abstractCreature, world);
        if (OnlineManager.lobby != null)
        {
            if (!self.abstractPhysicalObject.IsLocal(out var oe))
            {
                self.controller = new OnlineController(oe, self); // remote player
            }
            else if (oe is null)
            {
                RainMeadow.Error("player entity not found for " + self + " " + self.abstractCreature);
            }

            // Allow glow for any non-watcher in watcher campaign
            if (isStoryMode(out var storyGameMode) && ModManager.Watcher && self.room.game.session is StoryGameSession storyGameSession && storyGameMode.currentCampaign == Watcher.WatcherEnums.SlugcatStatsName.Watcher && self.rippleLevel > 0f && self.room != null && self.AI == null)
            {
                storyGameSession.saveState.theGlow = true;
                self.glowing = storyGameSession.saveState.theGlow || self.room.game.setupValues.playerGlowing;
            }
        }
    }
    private void Player_ctor3(ILContext il)
    {
        //Don't dupe Inv eggs/singularity bombs per player.
        //Old: if (ModManager.MSC && SlugCatClass == MoreSlugcatsEnums.SlugcatStatsName.Sofanthiel && abstractCreature.Room.world.game.IsStorySession)
        //New: if (ModManager.MSC && SlugCatClass == MoreSlugcatsEnums.SlugcatStatsName.Sofanthiel && abstractCreature.Room.world.game.IsStorySession && isLocal())
        try
        {
            ILCursor cursor = new(il);
            ILLabel breakTo = cursor.DefineLabel();

            cursor.GotoNext(MoveType.After,
                x => x.MatchLdsfld(typeof(MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName), nameof(MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName.Sofanthiel)));
            cursor.GotoNext(MoveType.After,
                x => x.MatchCallvirt(typeof(RainWorldGame), "get_IsStorySession"),
                x => x.MatchBrfalse(out breakTo));

            cursor.Emit(OpCodes.Ldarg_0);
            cursor.EmitDelegate(delegate (Player self)
            {
                return self.IsLocal(out _);
            });
            cursor.Emit(OpCodes.Brfalse, breakTo);
        }
        catch (Exception ex) { RainMeadow.Error(ex); }
    }

    private void Player_GetInitialSlugcatClass(On.Player.orig_GetInitialSlugcatClass orig, Player self)
    {
        orig(self);

        if (OnlineManager.lobby != null)
        {
            if (self.abstractPhysicalObject.GetOnlineObject(out var oe))
            {
                if (oe.TryGetData<SlugcatCustomization>(out var customization))
                {
                    bool malnourished;
                    if (isStoryMode(out var _))
                    {
                        if (self.isNPC) malnourished = self.State is MoreSlugcats.PlayerNPCState state && state.Malnourished;
                        else malnourished = self.abstractCreature.world.game.GetStorySession.saveState.malnourished;
                    }
                    else
                    {
                        malnourished = self.slugcatStats?.malnourished ?? false;
                    }
                    slugcatStatsPerPlayer.Add(self, new SlugcatStats(customization.playingAs, malnourished));
                    self.SlugCatClass = customization.playingAs;
                }
                else
                {
                    RainMeadow.Debug("no SlugcatCustomization for " + oe);
                }
            }
            else
            {
                RainMeadow.Error("player entity not found for " + self + " " + self.abstractCreature);
            }
        }
    }

    private ConditionalWeakTable<SlugcatStats, GourmandDecorator> gourmand_decorators = new();
    class GourmandDecorator : SlugcatStats
    {
        SlugcatStats origin;
        public GourmandDecorator(SlugcatStats slugcatStats) : base(slugcatStats.name, slugcatStats.malnourished)
        {
            origin = slugcatStats;
            Update();
        }

        public void Update()
        {
            this.throwingSkill = origin.throwingSkill;
            this.generalVisibilityBonus = origin.generalVisibilityBonus;
            this.visualStealthInSneakMode = origin.visualStealthInSneakMode;
            this.lungsFac = origin.lungsFac;
            this.throwingSkill = origin.throwingSkill;
            this.malnourished = origin.malnourished;
            this.foodToHibernate = origin.foodToHibernate;
            this.maxFood = origin.maxFood;
            this.swimBoostCooldown = origin.swimBoostCooldown;
            this.swimBoostCost = origin.swimBoostCost;
            this.swimBoostForce = origin.swimBoostForce;
            this.swimBoostMinAir = origin.swimBoostMinAir;
            this.swimForceFac = origin.swimForceFac;

            this.bodyWeightFac = origin.bodyWeightFac + 1.35f;
            this.loudnessFac = origin.loudnessFac + 1.5f;
            this.poleClimbSpeedFac = 0.8f;
            this.corridorClimbSpeedFac = 0.86f;
            this.runspeedFac = 0.9f;
        }
    }


    private SlugcatStats Player_slugcatStatsGourmandBack(Func<Player, SlugcatStats> orig, Player self)
    {
        SlugcatStats stats = orig(self);
        if (OnlineManager.lobby != null && HasSlugcatClassOnBack(self, MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName.Gourmand, out _))
        {
            var gourmstats = gourmand_decorators.GetValue(stats, _stats => new GourmandDecorator(stats));
            gourmstats.Update();
            stats = gourmstats;
        }
        return stats;
    }
    private SlugcatStats Player_slugcatStats(Func<Player, SlugcatStats> orig, Player self)
    {
        if (OnlineManager.lobby != null)
        {
            if (!self.isNPC)
            {
                if (slugcatStatsPerPlayer.TryGetValue(self, out var slugcatStats))
                {
                    return slugcatStats;
                }
            }
        }

        return orig(self);
    }

    private void PlayerOnDie(On.Player.orig_Die orig, Player self)
    {
        if (OnlineManager.lobby == null)
        {
            orig(self);
            return;
        }

        if (OnlineManager.lobby.gameMode is MeadowGameMode) return; // do not run

        OnlineCreature? onlineCreature = self.abstractCreature.GetOnlineCreature();
        // player quit while a death event was running, or wait loop is processing
        if (onlineCreature is null)
        {
            orig(self);
            RainMeadow.Error("Player doesn't have an OnlineCreature counterpart!!");
            return;
        }
        // Remote avatars die when their owner's state says so, not from our local
        // simulation. Predicted deaths (weapon hits are simulated on the attacker's end
        // too) would get corrected by the next state and fake a revive on the HUD.
        if (!onlineCreature.isMine)
            return;

        if (isArenaMode(out ArenaOnlineGameMode arenaOnline))
        {
            arenaOnline.externalArenaGameMode.On_Player_Die(arenaOnline, orig, self);
            return;
        }

        Debug($"%%% DIE {onlineCreature}");
        orig(self);
    }

    private void Player_Destroy(On.Player.orig_Destroy orig, Player self)
    {
        if (OnlineManager.lobby == null)
        {
            orig(self);
            return;
        }

        if (self.slugOnBack is not null)
        {
            self.slugOnBack.DropSlug();
        }

        OnlinePhysicalObject.map.TryGetValue(self.abstractPhysicalObject, out var oe);
        RainMeadow.Debug($"%%% DESTROY {oe}");

        orig(self);
    }

    private Player.ObjectGrabability PlayerOnGrabability(On.Player.orig_Grabability orig, Player self, PhysicalObject obj)
    {
        if (!self.abstractPhysicalObject.IsLocal()) return Player.ObjectGrabability.CantGrab;

        if (isStoryMode(out var story))
        {
            if (obj is Player p && (p.playerState?.isPup ?? false) && (!(self.playerState?.isPup ?? false)) && p != self)
            {
                return Player.ObjectGrabability.OneHand; // pick up jolly pups
            }
        }


        return orig(self, obj);
    }

    private void Player_SwallowObject(ILContext il)
    {
        try
        {
            var c = new ILCursor(il);
            var skip = il.DefineLabel();
            c.GotoNext(moveType: MoveType.AfterLabel,
                i => i.MatchLdarg(0),
                i => i.MatchLdloc(0),
                i => i.MatchStfld<Player>("objectInStomach")
                );
            c.Emit(OpCodes.Ldarg_0);
            c.Emit(OpCodes.Ldloc_0);
            c.EmitDelegate((Player self, AbstractPhysicalObject objectInStomach) =>
            {
                if (OnlineManager.lobby != null && self.abstractPhysicalObject.GetOnlineObject(out var oe))
                {
                    if (!oe.isMine) return false;
                    if (objectInStomach.GetOnlineObject(out var oeInStomach))
                        oeInStomach.realized = false;  // don't release ownership
                }
                return true;
            });
            c.Emit(OpCodes.Brfalse, skip);
            c.Index = il.Instrs.Count - 1;
            c.GotoPrev(moveType: MoveType.After,
                i => i.MatchLdarg(0),
                i => i.MatchLdfld<Player>("objectInStomach"),
                i => i.MatchLdarg(0),
                i => i.MatchCallOrCallvirt<Creature>("get_abstractCreature"),
                i => i.MatchLdfld<AbstractWorldEntity>("pos"),
                i => i.MatchCallOrCallvirt<AbstractWorldEntity>("Abstractize")
                );
            // abstractize sets pos so we gotta unset it after
            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate((Player self) =>
            {
                if (OnlineManager.lobby != null && self.abstractPhysicalObject.GetOnlineObject(out var oe))
                {
                    // signal not-in-a-room
                    self.objectInStomach.InDen = true;
                    self.objectInStomach.pos.WashNode();
                }
            });
            c.MarkLabel(skip);
        }
        catch (Exception e)
        {
            Logger.LogError(e);
        }
    }

    private void Player_Regurgitate(On.Player.orig_Regurgitate orig, Player self)
    {
        if (OnlineManager.lobby != null && self.abstractPhysicalObject.GetOnlineObject(out var oe))
        {
            if (!oe.isMine) return; // prevent execution
            if (self.objectInStomach != null)
            {
                self.objectInStomach.pos = self.abstractCreature.pos; // so it picks up in room.addentity hook, otherwise skipped
                self.objectInStomach.InDen = false;
            }
        }
        orig(self);
    }

    private void Player_ThrowObject(On.Player.orig_ThrowObject orig, Player self, int grasp, bool eu)
    {
        if (!self.abstractPhysicalObject.IsLocal()) return;
        if (isArenaMode(out var arena))
        {
            if (self.grasps[grasp] == null)
            {
                return;
            }

            if (ModManager.MSC && self.grasps[grasp].grabbed is Spear && self.SlugCatClass == MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName.Sofanthiel && self.slugcatStats.throwingSkill == 0 && !arena.painCatThrows)
            {
                self.TossObject(grasp, eu);
                self.ReleaseGrasp(grasp);
                return;
            }
        }
        orig(self, grasp, eu);
    }

    private bool Player_CanIPickThisUp(On.Player.orig_CanIPickThisUp orig, Player self, PhysicalObject obj)
    {
        if (OnlineManager.lobby != null)
        {
            if (!self.isNPC)
            {
                if (obj.grabbedBy.Any(x => x.grabber is Player))
                {

                    if (obj.grabbedBy.Any(x => x.grabber is Player grabbingPlayer && grabbingPlayer.Stunned))
                    {
                        return orig(self, obj);
                    }
                }

                if (isStoryMode(out var story) && obj.grabbedBy.Any(x => x.grabber is Player grabbing_player && !grabbing_player.isNPC))

                    if (story.itemSteal)
                    {
                        return orig(self, obj);
                    }
                    else
                    {
                        return false;
                    }
                if (isArenaMode(out var arena))
                {
                    if (obj.grabbedBy.Any(x => x.grabber is Player))
                    {

                        if (arena.itemSteal)
                        {
                            return orig(self, obj);
                        }
                        else
                        {
                            return false;
                        }
                    }
                    if (obj is Player pl)
                    {
                        if (pl.dead || pl.Stunned)
                        {
                            if (pl.dead && !arena.enableCorpseGrab)// no grabbing period
                            {
                                return false;
                            }
                            ;
                            return orig(self, obj);
                        }
                    }

                }
            }

            if (obj is Player p)
            {
                if (!OnlineManager.lobby.gameMode.PlayersCanHandhold && !p.isNPC)
                {
                    return false;
                }
            }

        }
        return orig(self, obj);

    }

    private void Player_SpitUpCraftedObject(On.Player.orig_SpitUpCraftedObject orig, Player self)
    {
        if (!self.abstractPhysicalObject.IsLocal()) return;
        orig(self);
    }

    private void Player_Collide(ILContext il)
    {
        try
        {
            // if (!(otherObject as Creature).dead && (otherObject as Creature).abstractCreature.creatureTemplate.type != MoreSlugcatsEnums.CreatureTemplateType.SlugNPC && !(ModManager.CoopAvailable && flag4))
            //becomes
            // if (!(otherObject.FriendlyFireSafetyCandidate(me)) && !(otherObject as Creature).dead && (otherObject as Creature).abstractCreature.creatureTemplate.type != MoreSlugcatsEnums.CreatureTemplateType.SlugNPC && !(ModManager.CoopAvailable && flag4))
            var c = new ILCursor(il);
            var skip = il.DefineLabel();
            c.GotoNext(
                i => i.MatchLdarg(1),
                i => i.MatchIsinst<Creature>(),
                i => i.MatchBrfalse(out _)
                );
            c.GotoNext(
                i => i.MatchLdsfld<ModManager>("MSC"),
                i => i.MatchBrfalse(out _)
                );
            c.GotoNext(
                i => i.MatchLdarg(1),
                i => i.MatchIsinst<Creature>(),
                i => i.MatchCallOrCallvirt<Creature>("get_dead"),
                i => i.MatchBrtrue(out skip)
                );
            c.Emit(OpCodes.Ldarg_0);
            c.Emit(OpCodes.Ldarg_1);
            c.EmitDelegate((Creature me, Creature otherObject) => otherObject.FriendlyFireSafetyCandidate(me));
            c.Emit(OpCodes.Brtrue, skip);
        }
        catch (Exception e)
        {
            Logger.LogError(e);
        }
    }

    private bool Player_SlugSlamConditions(On.Player.orig_SlugSlamConditions orig, Player self, PhysicalObject otherObject)
    {
        if (otherObject is Creature c && c.FriendlyFireSafetyCandidate(self))
        {
            return false;
        }


        // check if it's somebody from below
        int i = 25;
        for (Player? bottom = self.onBack; bottom != null; bottom = bottom.onBack)
        {
            if (i-- <= 0) break;
            if (bottom == otherObject)
            {
                return false;
            }
        }

        // check if somebody from above aswell.
        i = 25;
        for (Player? top = self.slugOnBack?.slugcat; top != null; top = self.slugOnBack?.slugcat)
        {
            if (i-- <= 0) break;
            if (top == otherObject)
            {
                return false;
            }
        }


        return orig(self, otherObject);
    }

    private void Player_ClassMechanicsArtificer(ILContext il)
    {
        try
        {
            // if (this.SlugCatClass == MoreSlugcatsEnums.SlugcatStatsName.Artificer || (ExpeditionGame.explosivejump && !this.isSlugpup))
            // becomes
            // if (this.SlugCatClass == MoreSlugcatsEnums.SlugcatStatsName.Artificer || HasSlugcatClassOnBack() || ...
            var c = new ILCursor(il);
            c.GotoNext(MoveType.After,
                // 10	0017	ldarg.0
                // 11	0018	ldfld	class SlugcatStats/Name Player::SlugCatClass
                // 12	001D	ldsfld	class SlugcatStats/Name MoreSlugcats.MoreSlugcatsEnums/SlugcatStatsName::Artificer
                // 13	0022	call	bool class ExtEnum`1<class SlugcatStats/Name>::op_Equality(class ExtEnum`1<!0>, class ExtEnum`1<!0>)
                x => x.MatchLdarg(0),
                x => x.MatchLdfld<Player>(nameof(Player.SlugCatClass)),
                x => x.MatchLdsfld<MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName>(nameof(MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName.Artificer)),
                x => x.MatchCall(out _)
            );
            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate((bool isarti, Player self) =>
            {
                return isarti || HasSlugcatClassOnBack(self, MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName.Artificer, out _);
            });


            // bool flag3 = !ModManager.CoopAvailable || Custom.rainWorld.options.friendlyFire || !(room.physicalObjects[m][n] is Player player) || player.isNPC;
            //becomes
            // bool flag3 = (!isStoryMode(out _) && (!ModManager.CoopAvailable || Custom.rainWorld.options.friendlyFire)) || !(room.physicalObjects[m][n] is Player player) || player.isNPC;
            var skip = il.DefineLabel();
            c.GotoNext(MoveType.AfterLabel,
                i => i.MatchLdsfld<ModManager>("CoopAvailable"),
                i => i.MatchBrfalse(out _),
                i => i.MatchLdsfld("RWCustom.Custom", "rainWorld"),
                i => i.MatchLdfld<RainWorld>("options"),
                i => i.MatchLdfld<Options>("friendlyFire"),
                i => i.MatchBrtrue(out _)
                );
            c.EmitDelegate(() => (isStoryMode(out var story) && !story.friendlyFire) || (isArenaMode(out var arena) && (arena.countdownInitiatedHoldFire || arena.artiStunDistanceMult <= 0)));
            c.Emit(OpCodes.Brtrue, skip);
            c.Index += 6;
            c.MarkLabel(skip);


            // reset and scan
            c.Index = 0;
            // looking for the call to get_Value() from the cfgArtificerExplosionCapacity config
            while (c.TryGotoNext(MoveType.After,
                i => i.MatchLdsfld<MoreSlugcats.MoreSlugcats>(nameof(MoreSlugcats.MoreSlugcats.cfgArtificerExplosionCapacity))
            ))
            {
                // ignore type definition just override the value
                if (c.TryGotoNext(MoveType.After, i => i.MatchCallOrCallvirt(out _)))
                {
                    c.Emit(OpCodes.Ldarg_0);
                    c.EmitDelegate<Func<int, Player, int>>((originalValue, self) =>
                    {
                        if (RainMeadow.isArenaMode(out var arena))
                        {
                            return arena.artiExplosionCount;
                        }
                        return originalValue;
                    });
                }
            }
        }
        catch (Exception e)
        {
            Logger.LogError(e);
        }
    }


    private bool Player_CanMaulCreature(On.Player.orig_CanMaulCreature orig, Player self, Creature crit)
    {
        if (crit.FriendlyFireSafetyCandidate(self)) return false;
        if (isArenaMode(out var arena))
        {
            if (arena.disableMaul && crit is Player)
            {
                return false;
            }
        }
        return orig(self, crit);
    }
}
