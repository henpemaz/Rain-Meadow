using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Kittehface.Framework20;
using Watcher;
using System.Runtime.Remoting.Messaging;
using UnityEngine;
using static RainMeadow.MeadowProgression;

namespace RainMeadow
{
    public partial class RainMeadow
    {
        static bool doneCutscene; // HACK: should keep track of local firstTimeRealized for RoomSpecificScripts

        // setup things
        // prevent creature spawns
        private void GameHooks()
        {
            On.Futile.OnApplicationQuit += Futile_OnApplicationQuit;
            On.RainWorldGame.ctor += RainWorldGame_ctor;
            IL.RainWorldGame.ctor += RainWorldGame_ctor2;
            On.StoryGameSession.ctor += StoryGameSession_ctor;
            IL.OverWorld.ctor += Overworld_ctor;
            On.RainWorldGame.RawUpdate += RainWorldGame_RawUpdate;
            IL.RainWorldGame.RawUpdate += RainWorldGame_RawUpdate1;
            On.RainWorldGame.ShutDownProcess += RainWorldGame_ShutDownProcess;
            IL.ShortcutHandler.SuckInCreature += ShortcutHandler_SuckInCreature;

            On.PlayerProgression.CopySaveFile += PlayerProgression_CopySaveFile;
            On.Menu.BackupManager.RestoreSaveFile += BackupManager_RestoreSaveFile;
            var writeFile = typeof(UserData).GetNestedType("OperableFile", BindingFlags.Public | BindingFlags.NonPublic)
                ?.GetMethod("Write_Default", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (writeFile != null)
                new Hook(writeFile, WriteOnlineSaveSlot);

            On.RegionState.AdaptWorldToRegionState += RegionState_AdaptWorldToRegionState;
            On.RegionState.InfectRegionRoomWithSentientRot += RegionState_InfectRegionRoomWithSentientRot;

            On.Room.ctor += Room_ctor;
            IL.Room.LoadFromDataString += Room_LoadFromDataString;
            IL.Room.Loaded += Room_Loaded;
            On.Room.Loaded += Room_LoadedCheck;
            IL.Room.SpawnPrinceBulb += Room_SpawnPrinceBulb;
            IL.Watcher.PrinceBehavior.Update += PrinceBehavior_Update;
            On.Watcher.PrinceBehavior.Update += PrinceBehavior_Update1;
            On.FliesRoomAI.MoveFlyToHive += MoveFlyToHive;
            On.Room.PlaceQuantifiedCreaturesInRoom += Room_PlaceQuantifiedCreaturesInRoom;

            On.RoomSettings.ctor_Room_string_Region_bool_bool_Timeline_RainWorldGame += RoomSettings_ctor_Room_string_Region_bool_bool_Timeline_RainWorldGame;
            IL.RoomSettings.ctor_Room_string_Region_bool_bool_Timeline_RainWorldGame += RoomSettings_ctor_Room_string_Region_bool_bool_Timeline_RainWorldGame1;

            On.RoomSpecificScript.AddRoomSpecificScript += RoomSpecificScript_AddRoomSpecificScript;

            IL.RoomSpecificScript.SS_E08GradientGravity.Update += RoomSpecificScript_SS_E08GradientGravity_Update;

            On.MoreSlugcats.MSCRoomSpecificScript.OE_GourmandEnding.Update += OE_GourmandEnding_Update;
            On.MoreSlugcats.MSCRoomSpecificScript.SpearmasterEnding.Update += SpearmasterEnding_Update;
            On.MoreSlugcats.MSCRoomSpecificScript.LC_FINAL.Update += LC_FINAL_Update;

            On.AntiGravity.BrokenAntiGravity.Update += AntiGravity_BrokenAntiGravity_Update;

            On.FliesWorldAI.AddFlyToSwarmRoom += FliesWorldAI_AddFlyToSwarmRoom;

            On.Options.GetSaveFileName_SavOrExp += Options_GetSaveFileName_SavOrExp;

            // can't pause it's online mom
            new Hook(typeof(RainWorldGame).GetProperty("GamePaused").GetGetMethod(), this.RainWorldGame_GamePaused);

            IL.RainWorldGame.Update += RainWorldGame_Update;
            On.RainWorldGame.Update += RainWorldGame_Update1;

            // Arena specific
            On.GameSession.AddPlayer += GameSession_AddPlayer;

            IL.Menu.SleepAndDeathScreen.GetDataFromGame += SleepAndDeathScreen_FixNullKarmaLadder;

            On.ProcessManager.CueAchievement += ProcessManager_CueAchievement;

            On.GlobalRain.InitDeathRain += GlobalRain_InitDeathRain;

            On.GameSession.ctor += GameSession_ctor_ClearChatOnNewSession;

            IL.Music.MultiplayerDJ.PlayNext += MultiplayerDJ_PlayNext;
        }

        // HACK but much easier than messing with the existing if statement
        private void MultiplayerDJ_PlayNext(ILContext il)
        {
            var c = new ILCursor(il);

            c.GotoNext(MoveType.Before,
                x => x.MatchLdloc(0),
                x => x.MatchLdlen(),
                x => x.MatchConvI4(),
                x => x.MatchLdcI4(1),
                x => x.MatchBle(out _));

            c.Emit(OpCodes.Ldloca, 0);
            c.EmitDelegate((ref string[] array) =>
            {
                if (array.Length == 1 && !string.IsNullOrWhiteSpace(array[0]))
                {
                    array = [array[0], array[0]];
                }
            });
        }

        private void GameSession_ctor_ClearChatOnNewSession(On.GameSession.orig_ctor orig, GameSession self, RainWorldGame game)
        {
            orig(self, game);
            if (OnlineManager.lobby is not null)
            {
                RMOverlayHUD.GetOverlay()?.chatHud?.ClearMessageFromClientOptions();
            }
        }

        private void RainWorldGame_RawUpdate1(ILContext il)
        {
            var c = new ILCursor(il);
            ILLabel skip = null;

            c.GotoNext(MoveType.After,
                x => x.MatchLdarg(0),
                x => x.MatchLdfld<RainWorldGame>(nameof(RainWorldGame.devToolsActive)),
                x => x.MatchBrfalse(out skip));

            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate((RainWorldGame self) =>
            {
                if (!OnlineManager.CheatsAllowed)
                {
                    if (Input.GetKey("q"))
                    {
                        self.RequestUnloadAllRoomsExcept(self.cameras[0].room);
                    }
                    if (Input.GetKey("h") && self.devUI != null)
                    {
                        Cursor.visible = !self.rainWorld.options.fullScreen;
                        self.devUI.ClearSprites();
                        self.devUI = null;
                    }
                    if (Input.GetKey("k") && !self.kDown)
                    {
                        self.consoleVisible = !self.consoleVisible;
                        self.console.Visibility(self.consoleVisible);
                    }
                    self.kDown = Input.GetKey("k");

                    return false;
                }
                return true;
            });
            c.Emit(OpCodes.Brfalse, skip);
        }

        // Disable Artificer ending trigger in Meadow Mode.
        private void LC_FINAL_Update(On.MoreSlugcats.MSCRoomSpecificScript.LC_FINAL.orig_Update orig, MoreSlugcats.MSCRoomSpecificScript.LC_FINAL self, bool eu)
        {
            if (OnlineManager.lobby != null && OnlineManager.lobby.gameMode is MeadowGameMode meadow) return;
            orig(self, eu);
        }

        // Disable Spearmaster ending trigger in Meadow Mode.
        private void SpearmasterEnding_Update(On.MoreSlugcats.MSCRoomSpecificScript.SpearmasterEnding.orig_Update orig, MoreSlugcats.MSCRoomSpecificScript.SpearmasterEnding self, bool eu)
        {
            if (OnlineManager.lobby != null && OnlineManager.lobby.gameMode is MeadowGameMode meadow) return;
            orig(self, eu);
        }

        // Disable OE ending trigger in Meadow Mode.
        private void OE_GourmandEnding_Update(On.MoreSlugcats.MSCRoomSpecificScript.OE_GourmandEnding.orig_Update orig, MoreSlugcats.MSCRoomSpecificScript.OE_GourmandEnding self, bool eu)
        {
            if (OnlineManager.lobby != null && OnlineManager.lobby.gameMode is MeadowGameMode meadow) return;
            orig(self, eu);
        }

        private void MoveFlyToHive(On.FliesRoomAI.orig_MoveFlyToHive orig, FliesRoomAI self, Fly fly)
        {
            if (OnlineManager.lobby == null)
            {
                orig(self, fly);
                return;
            }

            self.flies.Remove(fly);
            bool isOwner = OnlineManager.lobby.isOwner;
            if (RoomSession.map.TryGetValue(self.room.abstractRoom, out var rs) && rs.owner != null)
            {
                isOwner = rs.isOwner;
            }
            if (isOwner)
            {
                self.inHive.Add(fly); // only the owner of the room or lobby gets to manage this. Stop the massive batfly migrations!
            }
            fly.RemoveFromRoom();
        }

        private void GlobalRain_InitDeathRain(On.GlobalRain.orig_InitDeathRain orig, GlobalRain self)
        {

            if (OnlineManager.lobby == null)
            {
                orig(self);
                return;
            }
            if (self.deathRain != null) return; // Avoid recreating DeathRain if we already have one
            orig(self);
            if (OnlineManager.lobby != null && OnlineManager.lobby.owner.isMe)
            {
                foreach (var player in OnlineManager.players)
                {
                    if (player.isMe) continue;
                    player.InvokeRPC(RPCs.DeathRain, self.deathRain.deathRainMode, self.deathRain.timeInThisMode, self.deathRain.calmBeforeStormSunlight);
                }
            }
        }

        private void Overworld_ctor(ILContext context)
        {
            try
            {
                ILCursor cursor = new(context);
                cursor.GotoNext(MoveType.After,
                    x => x.MatchStfld<OverWorld>(nameof(OverWorld.regions)));
                cursor.Emit(OpCodes.Ldarg_0);
                cursor.EmitDelegate((OverWorld self) =>
                {
                    if (OnlineManager.lobby != null)
                    {
                        if (OnlineManager.lobby.overworld.isActive) OnlineManager.lobby.overworld.Deactivate();

                        OnlineManager.lobby.overworld.BindOverworld(self);
                        OnlineManager.lobby.overworld.Needed();
                        while (!OnlineManager.lobby.overworld.isAvailable)
                        {
                            OnlineManager.ForceLoadUpdate();
                        }
                        OnlineManager.lobby.overworld.Activate();
                    }
                });
            }
            catch (Exception except)
            {
                Logger.LogError(except);
            }
        }

        public void ProcessManager_CueAchievement(On.ProcessManager.orig_CueAchievement orig, ProcessManager self, RainWorld.AchievementID ID, float delay)
        {
            if (OnlineManager.lobby != null && ID != RainWorld.AchievementID.None && !rainMeadowOptions.EnableAchievementsOnline.Value)
            {
                RainMeadow.Debug("Prevented " + Enum.GetName(typeof(RainWorld.AchievementID), ID) + " from being earned in an online lobby.");
                return;
            }

            orig(self, ID, delay);
        }

        // Load Meadow room settings if they're present.
        private void RoomSettings_ctor_Room_string_Region_bool_bool_Timeline_RainWorldGame1(ILContext il)
        {
            try
            {
                var c = new ILCursor(il);

                c.GotoNext(moveType: MoveType.After,
                    i => i.MatchLdarg(0),
                    i => i.MatchCall<RoomSettings>(nameof(RoomSettings.Reset))
                );
                c.Emit(OpCodes.Ldarg_0);
                c.Emit(OpCodes.Ldarg_2);
                c.EmitDelegate((RoomSettings self, string name) =>
                {
                    if (isArenaMode(out var arena))
                    {
                        var meadowFilePath = WorldLoader.FindRoomFile(name, false, "_meadowsettings.txt", true);
                        if (File.Exists(meadowFilePath))
                        {
                            self.filePath = meadowFilePath;
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                Logger.LogError(ex);
            }
        }

        private string Options_GetSaveFileName_SavOrExp(On.Options.orig_GetSaveFileName_SavOrExp orig, Options self)
        {
            if (OnlineManager.lobby == null)
            {
                return orig(self);
            }

            if (isExpeditionMode(out _))
            {
                if (ModManager.Expedition && self.saveSlot < 0)
                {
                    return "online_exp" + Math.Abs(self.saveSlot);
                }
            }

            if (self.saveSlot != 0)
            {
                return "online_sav" + (self.saveSlot + 1);
            }
            return "online_sav";
        }
        private void SleepAndDeathScreen_FixNullKarmaLadder(ILContext il)
        {
            try
            {
                var c = new ILCursor(il);
                var skip = il.DefineLabel();
                c.GotoNext(moveType: MoveType.After,
                    i => i.MatchCall("ExtEnum`1<SlugcatStats/Name>", "op_Inequality"),
                    i => i.MatchBrfalse(out skip),
                    i => i.MatchLdloc(3),
                    i => i.MatchBrtrue(out skip),
                    i => i.MatchLdloc(2),
                    i => i.MatchBrtrue(out skip)
                );
                c.Emit(OpCodes.Ldarg_0);
                c.EmitDelegate((Menu.SleepAndDeathScreen self) => OnlineManager.lobby != null && self.karmaLadder == null);
                c.Emit(OpCodes.Brtrue, skip);
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }

        private void RainWorldGame_ctor(On.RainWorldGame.orig_ctor orig, RainWorldGame self, ProcessManager manager)
        {
            if (OnlineManager.lobby != null)
            {
                OnlineManager.lobby.gameMode.PreGameStart();
            }
            orig(self, manager);
            if (OnlineManager.lobby != null)
            {
                OnlineManager.lobby.gameMode.PostGameStart(self);
            }
        }

        private void RainWorldGame_ctor2(ILContext il)
        {
            try
            {
                var c = new ILCursor(il);
                var skip = il.DefineLabel();
                // pole mimics are the last AbstractCreature to be created, whereas pink lizards are the first
                ILLabel pmLoop = null;
                c.GotoNext(moveType: MoveType.After,
                    i => i.MatchLdarg(0),
                    i => i.MatchCallOrCallvirt<RainWorldGame>("get_setupValues"),
                    i => i.MatchLdfld<RainWorldGame.SetupValues>("poleMimics"),
                    i => i.MatchBlt(out pmLoop)
                );
                c.MoveAfterLabels();
                c.MarkLabel(skip);
                c.GotoPrev(moveType: MoveType.Before,
                    i => i.MatchLdarg(0),
                    i => i.MatchCallOrCallvirt<RainWorldGame>("get_world"),
                    i => i.MatchLdloc(0),
                    i => i.MatchCallOrCallvirt<World>("GetAbstractRoom"),
                    i => i.MatchLdarg(0),
                    i => i.MatchCallOrCallvirt<RainWorldGame>("get_world"),
                    i => i.MatchLdstr("Pink Lizard")
                );
                // eligibility criteria; if we are not eligibile to create objects, we skip over the entire AbstractCreature creation process
                c.Emit(OpCodes.Ldarg_0);
                c.EmitDelegate((RainWorldGame self) => OnlineManager.lobby == null || (WorldSession.map.TryGetValue(self.world, out var ws) && ws.isOwner));
                c.Emit(OpCodes.Brfalse, skip);
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }

        private void RainWorldGame_Update(ILContext il)
        {
            try
            {
                // if chat is open, moves pausing logic to RawUpdate for consistent input detection
                var c = new ILCursor(il);
                var skip = il.DefineLabel();
                var skip2 = il.DefineLabel();
                c.GotoNext(
                    i => i.MatchLdloc(0),
                    i => i.MatchBrfalse(out var _),
                    i => i.MatchLdarg(0),
                    i => i.MatchLdfld<RainWorldGame>("lastPauseButton"),
                    i => i.MatchBrfalse(out var _),
                    i => i.MatchCall<Kittehface.Framework20.Platform>("get_systemMenuShowingExplicit"),
                    i => i.MatchBrfalse(out skip)
                );
                c.MoveAfterLabels();
                c.EmitDelegate(() => OnlineManager.lobby != null && OnlineManager.lobby.gameMode is not MeadowGameMode && ChatTextBox.blockInput);
                c.Emit(OpCodes.Brtrue_S, skip);

                // no construct pause menu if pause menu already there!
                c.GotoNext(moveType: MoveType.After,
                    i => i.MatchStfld<RainWorldGame>("pauseMenu")
                    );
                c.GotoPrev(moveType: MoveType.After,
                    i => i.MatchBrtrue(out skip)
                    );
                c.MoveAfterLabels();
                c.Emit(OpCodes.Ldarg_0);
                c.EmitDelegate((RainWorldGame self) =>
                {
                    return OnlineManager.lobby == null || self.pauseMenu == null;
                }
                );
                c.Emit(OpCodes.Brfalse, skip);

                // special pausemenu for special needs
                c.Emit(OpCodes.Ldarg_0);
                c.EmitDelegate((RainWorldGame self) =>
                {
                    if (OnlineManager.lobby != null && OnlineManager.lobby.gameMode.CustomPauseMenu(self.manager, self) is Menu.PauseMenu pauseMenu)
                    {
                        self.pauseMenu = pauseMenu;
                        return true;
                    }
                    return false;
                }
                );
                c.Emit(OpCodes.Brtrue, skip);

                // Don't allow restarting cycle if online and not the host.
                c.GotoNext(MoveType.After,
                x => x.MatchLdarg(0),
                x => x.MatchLdfld<RainWorldGame>(nameof(RainWorldGame.devToolsActive)),
                x => x.MatchBrfalse(out skip2));

                c.Emit(OpCodes.Ldarg_0);
                c.EmitDelegate((RainWorldGame self) =>
                {
                    if (OnlineManager.lobby != null)
                    {
                        return false;
                    }
                    return true;
                });
                c.Emit(OpCodes.Brfalse, skip2);
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }



        private void RainWorldGame_Update1(On.RainWorldGame.orig_Update orig, RainWorldGame self)
        {
            if (OnlineManager.lobby?.gameMode is MeadowGameMode)
            {
                // fast travel init means save-and-restart on load, which uses player[0]
                if (self.manager.menuSetup.FastTravelInitCondition)
                {
                    self.manager.menuSetup.startGameCondition = ProcessManager.MenuSetup.StoryGameInitCondition.New;
                    self.manager.blackDelay = 0;
                }
            }

            if (isStoryMode(out var story))
            {
                // synchronize food between all local avatars
                PlayerState? first_state = story.avatars[0]?.abstractCreature?.state as PlayerState;
                Player? first_player = story.avatars[0]?.abstractCreature?.realizedCreature as Player;
                if (story.lobby.isOwner)
                {
                    foreach (OnlineCreature avatar in story.avatars)
                    {
                        if (first_state is not null)
                        {
                            if (avatar?.abstractCreature?.state is PlayerState state)
                            {
                                state.foodInStomach = first_state.foodInStomach;
                                state.quarterFoodPoints = first_state.quarterFoodPoints;
                            }
                        }


                        if (avatar?.abstractCreature?.realizedCreature is Player p && first_player is not null)
                        {
                            p.mushroomCounter = first_player.mushroomCounter;
                        }
                    }
                }
            }

            orig(self);

            if (OnlineManager.lobby?.gameMode is MeadowGameMode mgm)
            {
                MeadowProgression.progressionData.currentCharacterProgress.timePlayed += 1000 / self.framesPerSecond;
                // every 5 minutes
                if (self.manager.upcomingProcess == null && self.clock % (5 * 60 * 40) == 0)
                {
                    MeadowProgression.progressionData.currentCharacterProgress.saveLocation = mgm.avatars[0].apo.pos;
                    MeadowProgression.AutosaveProgression();
                }
            }
            if (OnlineManager.lobby != null)
            {
                string cl = OnlineManager.CheatsAllowed ? "" : "\n" + Utils.Translate("Cheats are disabled in this lobby.");
                self.devToolsLabel.text = self.devToolsLabel.text + $" | Rain Meadow {RainMeadow.MeadowVersionStr} ({MatchmakingManager.currentDomain.value}){cl}";
            }
        }

        public bool RainWorldGame_GamePaused(Func<RainWorldGame, bool> orig, RainWorldGame self)
        {
            if (OnlineManager.lobby != null)
            {
                // todo we could do very fancy things with the (story) lobby owner being able to pause etc
                return false; // it's online mom
            }
            return orig(self);
        }

        private void Futile_OnApplicationQuit(On.Futile.orig_OnApplicationQuit orig, Futile self)
        {
            try
            {
                if (OnlineManager.lobby != null)
                {
                    RainMeadow.Info("Leaving lobby on application quit");
                    MatchmakingManager.currentInstance.LeaveLobby();
                }
            }
            catch (Exception e)
            {
                RainMeadow.Error(e);
            }

            orig(self);
        }


        private static void WriteOnlineSaveSlot(Action<UserData.File, byte[], string> orig, UserData.File file, byte[] data, string platformDir)
        {
            if (file.filename is not ("online_sav" or "online_sav2" or "online_sav3"))
            {
                orig(file, data, platformDir);
                return;
            }

            var directory = file.overrideBaseDir ?? Path.Combine(Path.GetFullPath(UserData.GetPersistentDataPath()), platformDir);
            var path = Path.Combine(directory, file.filename);
            var replace = File.Exists(path);
            // A failed read can leave an empty in-memory slot even when the file is recoverable.
            if (replace && file.executeReadError != null)
                throw new IOException($"Cannot overwrite {file.filename} after a failed read: {file.executeReadError}");

            Directory.CreateDirectory(directory);
            var pending = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            bool replacing = false;
            var stream = new FileStream(pending, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            try
            {
                using (stream)
                {
                    stream.Write(data, 0, data.Length);
                    stream.Flush(true);
                }
                if (replace)
                {
                    replacing = true;
                    File.Replace(pending, path, null);
                }
                else
                    File.Move(pending, path);
            }
            catch
            {
                try
                {
                    // Windows can remove the destination before a replacement fails.
                    if (replacing && !File.Exists(path))
                        File.Move(pending, path);
                    else
                        File.Delete(pending);
                }
                catch (Exception cleanupError) when (cleanupError is IOException or UnauthorizedAccessException)
                {
                    Debug(cleanupError);
                }
                throw;
            }
        }

        private void PlayerProgression_CopySaveFile(On.PlayerProgression.orig_CopySaveFile orig, PlayerProgression self, string sourceName, string destinationDirectory)
        {
            orig(self, sourceName, destinationDirectory);
            orig(self, "online_" + sourceName, destinationDirectory);
        }

        private void BackupManager_RestoreSaveFile(On.Menu.BackupManager.orig_RestoreSaveFile orig, Menu.BackupManager self, string sourceName)
        {
            orig(self, sourceName);
            orig(self, "online_" + sourceName);
        }

        private void Room_PlaceQuantifiedCreaturesInRoom(On.Room.orig_PlaceQuantifiedCreaturesInRoom orig, Room self, CreatureTemplate.Type critType)
        {
            // don't place if not roomsession owner
            if (OnlineManager.lobby != null && RoomSession.map.TryGetValue(self.abstractRoom, out var rs) && !rs.isOwner) return;
            orig(self, critType);
        }

        private void Room_LoadedCheck(On.Room.orig_Loaded orig, Room self)
        {
            var isFirstTimeRealized = self.abstractRoom.firstTimeRealized;
            orig(self);

            if (OnlineManager.lobby != null)
            {
                if (!RoomSession.map.TryGetValue(self.abstractRoom, out var rs)) return;
                if (!WorldSession.map.TryGetValue(self.world, out var ws)) return;

                if (!ws.isOwner)
                {

                    if (self.abstractRoom.firstTimeRealized != isFirstTimeRealized)
                    {
                        ws.owner.InvokeRPC(rs.AbstractRoomFirstTimeRealized);
                    }
                }
            }
        }

        private void RoomSettings_ctor_Room_string_Region_bool_bool_Timeline_RainWorldGame(On.RoomSettings.orig_ctor_Room_string_Region_bool_bool_Timeline_RainWorldGame orig, RoomSettings self, Room room, string name, Region region, bool template, bool firstTemplate, SlugcatStats.Timeline timelinePoint, RainWorldGame game)
        {
            if (isStoryMode(out var storyGameMode))
            {
                timelinePoint = SlugcatStats.SlugcatToTimeline(storyGameMode.currentCampaign);
            }

            orig(self, room, name, region, template, firstTemplate, timelinePoint, game);
        }

        private void RoomSpecificScript_AddRoomSpecificScript(On.RoomSpecificScript.orig_AddRoomSpecificScript orig, Room room)
        {
            if (isStoryMode(out var storyGameMode))
            {
                var firstTimeRealized = room.abstractRoom.firstTimeRealized;
                if (!doneCutscene && room.abstractRoom.name == SaveState.GetStoryDenPosition(storyGameMode.currentCampaign, out _))
                {
                    room.abstractRoom.firstTimeRealized = !doneCutscene;
                    doneCutscene = true;
                }
                orig(room);
                room.abstractRoom.firstTimeRealized = firstTimeRealized;
            }
            else
            {
                orig(room);
            }
        }

        private void RoomSpecificScript_SS_E08GradientGravity_Update(ILContext il)
        {
            try
            {
                // if (room.physicalObjects[i][j] is Player)
                //becomes
                // if (room.physicalObjects[i][j] is local Player)
                var c = new ILCursor(il);
                var skip = il.DefineLabel();
                c.GotoNext(moveType: MoveType.After,
                    i => i.MatchIsinst<Player>()
                    );
                c.EmitDelegate((Player? player) => player?.IsLocal() is true ? player : null);  // null if remote player
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }

        private void AntiGravity_BrokenAntiGravity_Update(On.AntiGravity.BrokenAntiGravity.orig_Update orig, AntiGravity.BrokenAntiGravity self)
        {
            if (OnlineManager.lobby != null && self.game.world.GetResource() is WorldSession ws && !ws.isOwner)
            {
                if (ws.state != null)
                {
                    self.counter = (self.on == (ws.state as WorldSession.WorldState).rainCycleData.antiGravity) ? self.cycleMin * 40 : 0;
                }
            }
            orig(self);
        }

        private void StoryGameSession_ctor(On.StoryGameSession.orig_ctor orig, StoryGameSession self, SlugcatStats.Name saveStateNumber, RainWorldGame game)
        {
            if (OnlineManager.lobby != null)
            {
                doneCutscene = false;
                saveStateNumber = OnlineManager.lobby.gameMode.GetStorySessionPlayer(game);
            }
            orig(self, saveStateNumber, game);
        }

        private void RainWorldGame_RawUpdate(On.RainWorldGame.orig_RawUpdate orig, RainWorldGame self, float dt)
        {
            var closeChat = false;
            if (OnlineManager.lobby != null && OnlineManager.lobby.gameMode is not MeadowGameMode && !self.lastPauseButton && ChatTextBox.blockInput)
            {
                ChatTextBox.blockInput = false;
                if (RWInput.CheckPauseButton(0) || UnityEngine.Input.GetKeyDown(UnityEngine.KeyCode.Escape))
                {
                    closeChat = true;
                    self.lastPauseButton = true;
                }
                ChatTextBox.blockInput = true;
            }
            orig(self, dt);
            // riskier chat stuff is run after orig, to minimize chances of orig not being run if things go wrong
            if (closeChat)
            {
                self.cameras[0]?.hud.PlaySound(SoundID.MENY_Already_Selected_MultipleChoice_Clicked);
                ChatTextBox.InvokeShutDownChat();
                if (RMOverlayHUDMenu.GetOverlay()?.chatHud is ChatHud chatHud && !chatHud.showChatLog)
                {
                    chatHud.ShutDownChatLog();
                }
            }
            if (OnlineManager.lobby != null)
            {
                DebugOverlay.Update(self, dt);
                ProfilerOverlay.Update(self, dt);
                MeadowMusic.RawUpdate(self, dt);
            }
        }

        private void RainWorldGame_ShutDownProcess(On.RainWorldGame.orig_ShutDownProcess orig, RainWorldGame self)
        {
            orig(self);
            if (OnlineManager.lobby != null)
            {
                DebugOverlay.RemoveOverlay(self);
                ProfilerOverlay.RemoveOverlay(self);

                OnlineManager.lobby.gameMode.GameShutDown(self);

                OnlineManager.lobby.overworld.NotNeeded();
                if (OnlineManager.lobby.overworld.isActive)
                {
                    OnlineManager.lobby.overworld.Deactivate();
                }
                if (self.manager.upcomingProcess != ProcessManager.ProcessID.MainMenu) // quit directly, otherwise wait release
                {
                    var overworld = OnlineManager.lobby.overworld;
                    float waitStart = UnityEngine.Time.realtimeSinceStartup; // realtime, this all runs inside one frame
                    bool evictedStragglers = false;
                    while (overworld.isAvailable)
                    {
                        OnlineManager.ForceLoadUpdate();

                        // After a grace period, drop whoever's still
                        // blocking due to failed ack
                        if (!evictedStragglers && OnlineManager.lobby.isOwner
                            && UnityEngine.Time.realtimeSinceStartup - waitStart > OverworldReleaseTimeoutSeconds)
                        {
                            evictedStragglers = true;
                            var evicted = overworld.EvictRemoteParticipants(p => p.hasLeft || !overworld.HasAckedLatestState(p));
                            Error($"Overworld release stuck for {OverworldReleaseTimeoutSeconds}s, evicted unresponsive: {string.Join(", ", evicted)}");
                        }
                    }
                }
            }
        }

        /// <summary>How long the host waits on the overworld release at game shutdown before evicting unresponsive participants.</summary>
        private const float OverworldReleaseTimeoutSeconds = 10f;

        // Don't activate rooms on other slugs moving around, dumbass
        private void ShortcutHandler_SuckInCreature(ILContext il)
        {
            try
            {
                // if (creature is Player && shortCut.shortCutType == ShortcutData.Type.RoomExit)
                //becomes
                // if (creature is Player && creature.IsLocal() && shortCut.shortCutType == ShortcutData.Type.RoomExit)
                var c = new ILCursor(il);
                var skip = il.DefineLabel();
                c.GotoNext(moveType: MoveType.After,
                    i => i.MatchLdarg(1),
                    i => i.MatchIsinst<Player>(),
                    i => i.MatchBrfalse(out skip)
                    );
                c.MoveAfterLabels();
                c.Emit(OpCodes.Ldarg_1);
                c.EmitDelegate((Creature creature) => creature.IsLocal());
                c.Emit(OpCodes.Brfalse, skip);
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }

        // World loading items/creatures
        private void RegionState_AdaptWorldToRegionState(On.RegionState.orig_AdaptWorldToRegionState orig, RegionState self)
        {
            if (OnlineManager.lobby != null && WorldSession.map.TryGetValue(self.world, out var ws))
            {
                if (!OnlineManager.lobby.gameMode.ShouldLoadCreatures(self.world.game, ws) || !ws.isOwner)
                {
                    self.savedPopulation.Clear();
                    self.saveState.pendingFriendCreatures.Clear(); // maybe these should be let through, but we remove them on leaving the world to sleepscreen?
                }
                if (!ws.isOwner)
                {
                    self.savedObjects.Clear();
                    self.saveState.pendingObjects.Clear();
                }
            }


            orig(self);
        }

        private bool RegionState_InfectRegionRoomWithSentientRot(On.RegionState.orig_InfectRegionRoomWithSentientRot orig, RegionState self, float amount, string roomName)
        {
            if (OnlineManager.lobby != null && OnlineManager.lobby.isOwner)
            {
                if (orig(self, amount, roomName))
                {
                    foreach (var player in OnlineManager.players)
                    {
                        if (!player.isMe)
                        {
                            player.InvokeOnceRPC(StoryRPCs.InfectRegionRoomWithSentientRot, amount, roomName);
                        }
                    }
                    return true;
                }
                return false;
            }
            else
            {
                return orig(self, amount, roomName);
            }
        }

        // Prevent gameplay items
        private void Room_ctor(On.Room.orig_ctor orig, Room self, RainWorldGame game, World world, AbstractRoom abstractRoom, bool devUI)
        {
            orig(self, game, world, abstractRoom, devUI);
            if (game != null && OnlineManager.lobby != null)
            {
                OnlineManager.lobby.gameMode.FilterItems(self);
            }
        }

        // Prevent geo item spawn
        private void Room_LoadFromDataString(ILContext il)
        {
            try
            {
                // if (this.world != null && this.game != null && this.abstractRoom.firstTimeRealized && (!this.game.IsArenaSession || this.game.GetArenaGameSession.GameTypeSetup.levelItems))
                //becomes
                // if (this.world != null && this.game != null && this.abstractRoom.firstTimeRealized && (!this.game.IsOnlineSession || session.ShouldSpawnItems()) && (!this.game.IsArenaSession || this.game.GetArenaGameSession.GameTypeSetup.levelItems))
                var c = new ILCursor(il);
                var skip = il.DefineLabel();
                c.GotoNext(moveType: MoveType.After,
                    i => i.MatchLdarg(0),
                    i => i.MatchCallOrCallvirt<Room>("get_abstractRoom"),
                    i => i.MatchLdfld<AbstractRoom>("firstTimeRealized"),
                    i => i.MatchBrfalse(out skip)
                    );
                c.MoveAfterLabels();
                c.Emit(OpCodes.Ldarg_0);
                c.EmitDelegate((Room self) =>
                {
                    return OnlineManager.lobby != null && RoomSession.map.TryGetValue(self.abstractRoom, out var roomSession) && !OnlineManager.lobby.gameMode.ShouldSpawnRoomItems(self.game, roomSession);
                }
                );
                c.Emit(OpCodes.Brtrue, skip);
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }

        // Prevent random item spawn
        private void Room_Loaded(ILContext il)
        {
            try
            {
                // if (this.world != null && this.game != null && this.abstractRoom.firstTimeRealized && (!this.game.IsArenaSession || this.game.GetArenaGameSession.GameTypeSetup.levelItems))
                //becomes
                // if (this.world != null && this.game != null && this.abstractRoom.firstTimeRealized && (OnlineManager.lobby == null || gameMode.ShouldSpawnRoomItems()) && (!this.game.IsArenaSession || this.game.GetArenaGameSession.GameTypeSetup.levelItems))
                var c = new ILCursor(il);
                var skip = il.DefineLabel();

                // Skip spawning HangingPearls if RoomSession doesn't yet exist.

                // c.GotoNext(MoveType.After,
                //     i => i.MatchLdsfld<PlacedObject.Type>(nameof(PlacedObject.Type.HangingPearls)),
                //     i => i.MatchCall("ExtEnum`1<PlacedObject/Type>", "op_Equality"),
                //     i => i.MatchBrfalse(out skip));

                // c.Emit(OpCodes.Ldarg_0);
                // c.EmitDelegate((Room self) =>
                // {
                //     return OnlineManager.lobby != null && RoomSession.map.TryGetValue(self.abstractRoom, out var roomSession) && !roomSession.isOwner;
                // });


                // c.Emit(OpCodes.Brtrue, skip);

                c.GotoNext(moveType: MoveType.After,
                    i => i.MatchLdarg(0),
                    i => i.MatchLdfld<Room>("roomSettings"),
                    i => i.MatchCallOrCallvirt<RoomSettings>("get_RandomItemDensity"),
                    i => i.MatchLdcR4(0f),
                    i => i.MatchBleUn(out skip)
                    );
                c.MoveAfterLabels();
                c.Emit(OpCodes.Ldarg_0);
                c.EmitDelegate((Room self) =>
                {
                    // during room.loaded the RoomSession isn't available yet so no point in passing self?
                    return OnlineManager.lobby != null && RoomSession.map.TryGetValue(self.abstractRoom, out var roomSession) && !OnlineManager.lobby.gameMode.ShouldSpawnRoomItems(self.game, roomSession);
                });
                c.Emit(OpCodes.Brtrue, skip);
                //
                // section 2: prevent toys in WAUA_TOYS from duplicating
                c = new ILCursor(il);
                for (int i = 0; i < 4; i++)
                { // SpinToy, BallToy, SoftToy, WeirdToy
                    var skipApo = il.DefineLabel();
                    c.GotoNext(moveType: MoveType.After,
                        i => i.MatchCallOrCallvirt<RainWorldGame>("get_GetStorySession"),
                        i => i.MatchLdfld<StoryGameSession>("saveState"),
                        i => i.MatchLdfld<SaveState>("deathPersistentSaveData"),
                        i => i.MatchLdfld<DeathPersistentSaveData>("sawVoidBathSlideshow"),
                        i => i.MatchBrfalse(out skipApo)
                    );
                    //c.MoveAfterLabels();
                    c.Emit(OpCodes.Ldarg_0);
                    c.EmitDelegate((Room self) => OnlineManager.lobby == null || OnlineManager.lobby.isOwner); //roomsession not available yet
                    c.Emit(OpCodes.Brfalse, skipApo);
                }

                // preventing Princebulb duplication
                c = new ILCursor(il);

                var bulbskip = il.DefineLabel();


                c.GotoNext(MoveType.After,
                    i => i.MatchLdarg(0),
                    i => i.MatchLdarg(0),
                    i => i.MatchLdfld<Room>(nameof(Room.roomSettings)),
                    i => i.MatchLdfld<RoomSettings>(nameof(RoomSettings.placedObjects)),
                    i => i.MatchLdloc(29),
                    i => i.MatchCallvirt(typeof(List<PlacedObject>).GetMethod("get_Item")),
                    i => i.MatchCall<Room>(nameof(Room.SpawnPrinceBulb))
                    );
                c.MarkLabel(bulbskip);

                c = new ILCursor(il);

                c.GotoNext(MoveType.Before,
                    i => i.MatchCall<Room>(nameof(Room.SpawnPrinceBulb))
                );
                c.Remove();
                c.EmitDelegate((Room room, PlacedObject p) =>
                {
                    if (OnlineManager.lobby == null)
                    {
                        room.SpawnPrinceBulb(p);
                    }
                    else
                    {
                        StartCoroutine(SpawnPrinceBulb(room, () => room.SpawnPrinceBulb(p)));
                    }
                });
            }
            catch (Exception e)
            {
                Logger.LogError(e);
            }
        }

        // add princebulb once
        private void Room_SpawnPrinceBulb(ILContext il)
        {
            var c = new ILCursor(il);
            var bulbskip = c.DefineLabel();

            c.GotoNext(MoveType.After,
                i => i.MatchLdarg(0),
                i => i.MatchLdloc(11),
                i => i.MatchCall<Room>(nameof(Room.AddObject))
                );

            c.MarkLabel(bulbskip);

            c = new ILCursor(il);

            c.GotoNext(MoveType.After,
                 i => i.MatchLdloc(7),
                 i => i.MatchLdfld<DaddyCorruption>(nameof(DaddyCorruption.places)),
                 i => i.MatchLdloc(9),
                 i => i.MatchCallvirt(typeof(List<PlacedObject>).GetMethod(nameof(List<PlacedObject>.Add)))
                 );


            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate((Room room) =>
            {
                return (OnlineManager.lobby != null) && RoomSession.map.TryGetValue(room.abstractRoom, out var rs) && !rs.isOwner;
            });
            c.Emit(OpCodes.Brtrue, bulbskip);
        }
        System.Collections.IEnumerator SpawnPrinceBulb(Room room, Action spb)
        {
            while (RoomSession.map.TryGetValue(room.abstractRoom, out var _rs) && _rs.owner == null)
            {
                yield return null;
            }
            spb();
        }
        // only changing lookpos directly if owner
        private void PrinceBehavior_Update(ILContext il)
        {
            var c = new ILCursor(il);
            var skip1 = il.DefineLabel();
            var skip2 = il.DefineLabel();

            //if (this.paralyzed)
            // - this.lookPoint = new Vector2(this.GetToPos.x, this.GetToPos.y + 500f);
            c.GotoNext(MoveType.After,
                i => i.MatchStfld<PrinceBehavior>(nameof(Watcher.PrinceBehavior.lastDialogBoxMessage)),
            i => i.MatchLdarg(0),
            i => i.MatchLdfld<PrinceBehavior>(nameof(Watcher.PrinceBehavior.paralyzed)),
            i => i.MatchBrfalse(out skip1));
            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate((PrinceBehavior self) =>
            {
                return (OnlineManager.lobby != null) && RoomSession.map.TryGetValue(self.prince.room.abstractRoom, out var rs) && !rs.isOwner;
            });
            c.Emit(OpCodes.Brtrue, skip1);

            // if (this.bestPlayer != null)
            // - this.lookPoint = this.bestPlayer.firstChunk.pos;
            c.GotoNext(MoveType.After,
                i => i.MatchBrfalse(out _),
                i => i.MatchLdarg(0),
                i => i.MatchLdfld<PrinceBehavior>(nameof(Watcher.PrinceBehavior.bestPlayer)),
                i => i.MatchBrfalse(out skip2)
                );
            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate((PrinceBehavior self) =>
            {
                return (OnlineManager.lobby != null) && RoomSession.map.TryGetValue(self.prince.room.abstractRoom, out var rs) && !rs.isOwner;
            });
            c.Emit(OpCodes.Brtrue, skip2);
        }
        // only changing gettopos and gettodir directly if owner
        private void PrinceBehavior_Update1(On.Watcher.PrinceBehavior.orig_Update orig, PrinceBehavior self)
        {
            var toPos = self.GetToPos;
            var toDir = self.GetToDir;
            orig(self);
            if (OnlineManager.lobby != null && (RoomSession.map.TryGetValue(self.prince.room.abstractRoom, out var rs) && !rs.isOwner))
            {
                self.GetToPos = toPos;
                self.GetToDir = toDir;
            }
        }


        // please dont spawn flies
        private void FliesWorldAI_AddFlyToSwarmRoom(On.FliesWorldAI.orig_AddFlyToSwarmRoom orig, FliesWorldAI self, int spawnRoom)
        {
            if (OnlineManager.lobby != null && !OnlineManager.lobby.gameMode.ShouldSpawnFly(self, spawnRoom))
            {
                return;
            }
            orig(self, spawnRoom);
        }

        private void GameSession_AddPlayer(On.GameSession.orig_AddPlayer orig, GameSession self, AbstractCreature player)
        {
            orig(self, player);

            if (OnlineManager.lobby == null || OnlineManager.lobby.gameMode is not ArenaOnlineGameMode)
            {
                return;
            }


            if (WorldSession.map.TryGetValue(self.game.world, out var ws) && OnlineManager.lobby.gameMode.ShouldSyncAPOInWorld(ws, player))
            {
                ws.ApoEnteringWorld(player);
                ws.roomSessions.First().Value.ApoEnteringRoom(player, player.pos);
            }
        }
    }
}