using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using Menu;
using Expedition;

namespace RainMeadow
{
    public partial class RainMeadow
    {
        public void ExpeditionHooks()
        {
            On.Expedition.ExpeditionCoreFile.ExpeditionSaveFileName += ExpeditionCoreFile_ExpeditionSaveFileName;
            On.Menu.SlugcatSelectMenu.MineForSaveData += SlugcatSelectMenu_MineForSaveData;
            On.PlayerProgression.IsThereASavedGame += PlayerProgression_IsThereASavedGame;

            On.Menu.ChallengeSelectPage.StartGame += ChallengeSelectPage_StartGame;
            On.Menu.CharacterSelectPage.LoadGame += CharacterSelectPage_LoadGame;
            IL.Menu.CharacterSelectPage.AbandonButton_OnPressDone += CharacterSelectPage_AbandonButton_OnPressDone;

            On.Expedition.Challenge.CompleteChallenge += Challenge_CompleteChallenge;

            On.Expedition.CycleScoreChallenge.CreatureKilled += CycleScoreChallenge_CreatureKilled;
            On.Expedition.GlobalScoreChallenge.CreatureKilled += GlobalScoreChallenge_CreatureKilled;
            On.Expedition.HuntChallenge.CreatureKilled += HuntChallenge_CreatureKilled;
            IL.Expedition.PinChallenge.Update += PinChallenge_Update;
            IL.RainWorldGame.Update += RainWorldGame_Update_GetChallengeIndex;
            IL.PlayerSessionRecord.AddKill += PlayerSessionRecord_AddKill_GetChallengeIndex;

            IL.ProcessManager.PreSwitchMainProcess += ProcessManager_PreSwitchMainProcess;

            On.Expedition.ExpeditionGame.SlowTimeTracker.Update += SlowTimeTracker_Update;
            On.Expedition.ExpeditionProgression.UnlockSprite += ExpeditionProgression_UnlockSprite;

            new Hook(typeof(ExpeditionGame).GetProperty(nameof(ExpeditionGame.activeUnlocks)).GetGetMethod(), ExpeditionGame_activeUnlocks);
            new Hook(typeof(ExpeditionData).GetProperty(nameof(ExpeditionData.earnedPassages)).GetGetMethod(), ExpeditionData_earnedPassages);
            new Hook(typeof(ExpeditionData).GetProperty(nameof(ExpeditionData.activeMission)).GetGetMethod(), ExpeditionData_activeMission);

            On.Expedition.ExpeditionCoreFile.ToString += On_ExpeditionCoreFile_ToString;
            IL.Expedition.ExpeditionCoreFile.ToString += IL_ExpeditionCoreFile_ToString;
            On.Expedition.ExpeditionCoreFile.FromString += ExpeditionCoreFile_FromString;
            On.Expedition.ExpeditionCoreFile.LoadFailedFallback += ExpeditionCoreFile_LoadFailedFallback;
            On.Expedition.ExpeditionProgression.GetUnlockedSongs += ExpeditionProgression_GetUnlockedSongs;

            On.Expedition.ExpeditionProgression.CheckUnlocked += ExpeditionProgression_CheckUnlocked;
            On.Expedition.CycleScoreChallenge.ToString += CycleScoreChallenge_ToString;

            On.Menu.CharacterSelectPage.SetUpSelectables += CharacterSelectPage_SetUpSelectables;
            On.Menu.CharacterSelectPage.Update += CharacterSelectPage_Update;
            On.Menu.CharacterSelectPage.UpdateSelectedSlugcat += CharacterSelectPage_UpdateSelectedSlugcat;
            On.Menu.ExpeditionMenu.CommunicateWithUpcomingProcess += ExpeditionMenu_CommunicateWithUpcomingProcess;
            On.Menu.ExpeditionGameOver.Singal += ExpeditionGameOver_Singal;
            IL.Menu.ExpeditionGameOver.ctor += ExpeditionGameOver_ctor;
            IL.Menu.ExpeditionMenu.ValidateQuestRewards += ExpeditionMenu_ValidateQuestRewards;
            IL.RainWorldGame.GoToDeathScreen += ExpeditionGameOver;
            On.Menu.SleepAndDeathScreen.Singal += ExpeditionFastTravel;
            On.Menu.SleepAndDeathScreen.Update += ExpPassageGreyedOut;
            On.SaveState.SessionEnded += ClearPinList;
            On.HUD.ExpeditionHUD.ctor += ExpeditionHUD_ctor;

            IL.PlayerProgression.WipeSaveState += PlayerProgression_WipeSaveState;
                        
            On.Expedition.ExpeditionGame.PursuedTracker.ctor += PursuedTracker_ctor;

            IL.Expedition.ExpeditionGame.PursuedTracker.Update += PursuedTracker_Update;
            IL.Expedition.ExpeditionGame.PursuedTracker.SetUpPlayer += PursuedTracker_SetUpPlayer; 
        }

        private void PursuedTracker_SetUpPlayer(ILContext il)
        {
            var c = new ILCursor(il);
            var skip = c.DefineLabel();

            //  if (this.game != null)            

            c.GotoNext(MoveType.After,
                x => x.MatchLdarg(0),
                x => x.MatchLdfld<ExpeditionGame.BurdenTracker>(nameof(ExpeditionGame.BurdenTracker.game)),
                x => x.MatchBrfalse(out _)
                );

            c.EmitDelegate(() => {

                // custom logic to select target player for rain meadow

                if (!isExpeditionMode(out var em)) return false;
                if (OnlineManager.lobby.isOwner && (em.targetPlayer is null || ((AbstractCreature)em.targetPlayer.apo).state.dead))
                {
                    em.targetPlayer = null;
                    List<OnlinePlayer> candidates = new List<OnlinePlayer>();
                    foreach (var cs in OnlineManager.lobby.clientSettings)
                    {
                        if (!cs.Value.inGame) continue;
                        cs.Value.TryGetData<StoryClientSettingsData>(out var csd);
                        if (!csd.isDead) candidates.Add(cs.Key);

                    }

                    if (candidates.Count > 0)
                    {
                        UnityEngine.Random.State state = UnityEngine.Random.state;
                        var c = candidates[UnityEngine.Random.Range(0, candidates.Count)];
                        UnityEngine.Random.state = state;
                        foreach (var p in OnlineManager.lobby.playerAvatars)
                        {
                            if (p.Key == c)
                            {
                                em.targetPlayer = ((OnlineCreature)p.Value.FindEntity());
                                break;
                            }
                        }
                    }
                }
                return true;
            });

            // skips for (int i = 0; i < this.game.Players.Count; i++) { ... }

            c.Emit(OpCodes.Brtrue, skip);

            // if (this.game.manager.musicPlayer != null)
           
            c.GotoNext(MoveType.Before,
                x => x.MatchLdarg(0),
                x => x.MatchLdfld<ExpeditionGame.BurdenTracker>(nameof(ExpeditionGame.BurdenTracker.game)),
                x => x.MatchLdfld<MainLoopProcess>(nameof(MainLoopProcess.manager)),
                x => x.MatchLdfld<ProcessManager>(nameof(ProcessManager.musicPlayer)),
                x => x.MatchBrfalse(out _)
                );
            c.MarkLabel(skip);
        }

        private void PursuedTracker_ctor(On.Expedition.ExpeditionGame.PursuedTracker.orig_ctor orig, ExpeditionGame.PursuedTracker self, RainWorldGame g)
        {
            orig(self, g);
            if (isExpeditionMode(out var em))
            {
                em.targetPlayer = null;
                em.pursuer = null;
            }
        }

        private void PursuedTracker_Update(ILContext il)
        {
            try
            {
                var c = new ILCursor(il);
                var label = c.DefineLabel();

                c.Emit(OpCodes.Ldarg_0);

                c.EmitDelegate((ExpeditionGame.PursuedTracker self) =>
                {
                    if (self.game.world == null) return;

                    if (isExpeditionMode(out var em))
                    {
                        if (OnlineManager.lobby.isOwner && em.pursuer is null && self.pursuer is not null)
                        {
                            em.pursuer = self.pursuer.GetOnlineCreature();
                        }
                        else if (!OnlineManager.lobby.isOwner)
                        {
                            self.pursuer = em.pursuer?.abstractCreature;
                        }
                    }
                });

                // gate fix here

                // if (this.pursuer.state.dead || this.region != this.pursuer.world.region.name || (this.pursuer.Room.shelter && this.pursuer.Room.realizedRoom != null && this.pursuer.Room.realizedRoom.shelterDoor.IsClosing)) will be
                // if (self.pursuer.state.dead || (isExpeditionMode(out var em) && em.readyForTransition == StoryGameMode.ReadyForTransition.Opening) || (self.pursuer.Room.shelter && self.pursuer.Room.realizedRoom != null && self.pursuer.Room.realizedRoom.shelterDoor.IsClosing))

                c.GotoNext(MoveType.After,
                    x => x.MatchLdarg(0),
                    x => x.MatchLdfld<ExpeditionGame.PursuedTracker>(nameof(ExpeditionGame.PursuedTracker.pursuer)),
                    x => x.MatchLdfld<AbstractCreature>(nameof(AbstractCreature.state)),
                    x => x.MatchCallvirt(out _),
                    x => x.MatchBrtrue(out label)
                    );

                c.EmitDelegate(() =>
                {
                    return (isExpeditionMode(out var em) && em.readyForTransition == StoryGameMode.ReadyForTransition.Opening);
                });

                c.Emit(OpCodes.Brtrue, label);

                // clean gamemode vars
                // this.pursuer = null;

                c.GotoNext(MoveType.After,
                    x => x.MatchLdarg(0),
                    x => x.MatchLdnull(),
                    x => x.MatchStfld<ExpeditionGame.PursuedTracker>(nameof(ExpeditionGame.PursuedTracker.pursuer))
                    );

                c.EmitDelegate(() =>
                {
                    if (isExpeditionMode(out var emm))
                    {
                        emm.targetPlayer = null;
                        emm.pursuer = null;
                    }
                });

                // if (this.pursuer.abstractAI != null && this.targetPlayer != null) will be
                // if (self.pursuer.abstractAI != null && (self.targetPlayer != null || (isExpeditionMode(out _) && em.targetPlayer != null)))

                c.GotoNext(MoveType.After,
                    x => x.MatchLdarg(0),
                    x => x.MatchLdfld<ExpeditionGame.PursuedTracker>(nameof(ExpeditionGame.PursuedTracker.pursuer)),
                    x => x.MatchLdfld<AbstractCreature>(nameof(AbstractCreature.abstractAI)),
                    x => x.MatchBrfalse(out _),

                    x => x.MatchLdarg(0),
                    x => x.MatchLdfld<ExpeditionGame.PursuedTracker>(nameof(ExpeditionGame.PursuedTracker.targetPlayer))
                    );

                c.Emit(OpCodes.Ldarg_0);

                c.EmitDelegate((Player p, ExpeditionGame.PursuedTracker self) =>
                {

                    if (isExpeditionMode(out var em) && em.targetPlayer != null)
                    {
                        if (self.destination.room != self.pursuer.pos.room)
                        {
                            self.destination = em.targetPlayer.abstractCreature.pos;
                            self.pursuer.abstractAI.SetDestination(self.destination);
                        }

                        return false;
                    }
                    return p is not null;
                });

                // if (this.pursuer.realizedCreature == null && this.pursuer.timeSpentHere > 2500)
                // need to see what to do with this, should count realized for all players, and time spent too

                // if (this.pursuer.abstractAI.RealAI != null && this.targetPlayer != null) will be
                //if (self.pursuer.abstractAI.RealAI != null && (self.targetPlayer != null || (isExpeditionMode(out _) && em.targetPlayer != null)))
                
                c.GotoNext(MoveType.After,
                    x => x.MatchLdarg(0),
                    x => x.MatchLdfld<ExpeditionGame.PursuedTracker>(nameof(ExpeditionGame.PursuedTracker.pursuer)),
                    x => x.MatchLdfld<AbstractCreature>(nameof(AbstractCreature.abstractAI)),
                    x => x.MatchLdfld<AbstractCreatureAI>(nameof(AbstractCreatureAI.RealAI)),
                    x => x.MatchBrfalse(out _),

                    x => x.MatchLdarg(0),
                    x => x.MatchLdfld<ExpeditionGame.PursuedTracker>(nameof(ExpeditionGame.PursuedTracker.targetPlayer))
                    );

                c.Emit(OpCodes.Ldarg_0);

                c.EmitDelegate((Player p, ExpeditionGame.PursuedTracker self) =>
                {
                    if (isExpeditionMode(out var em) && em.targetPlayer != null)
                    {
                        self.pursuer.abstractAI.RealAI.tracker.SeeCreature(em.targetPlayer.abstractCreature);
                        return true;
                    }
                    return p is not null;
                });

                // before self.pursuer.abstractAI.RealAI.tracker.SeeCreature(self.targetPlayer.abstractCreature), to skip if online

                var skip = c.DefineLabel();
                c.GotoNext(MoveType.After, x => x.MatchBrfalse(out _));

                // should skip

                c.EmitDelegate(() =>
                {
                    return isExpeditionMode(out _);
                });

                c.Emit(OpCodes.Brtrue, skip);

                c.GotoNext(MoveType.After,
                   x => x.MatchCallvirt<Tracker>("SeeCreature")
                   );

                c.MarkLabel(skip);

                // else if (!this.regionCooldowns.Contains(this.region) && this.game.world.rainCycle.CycleProgression > 0.1f)

                skip = c.DefineLabel();

                c.GotoNext(MoveType.After,
                    x => x.MatchLdarg(0),
                    x => x.MatchLdfld<ExpeditionGame.BurdenTracker>(nameof(ExpeditionGame.BurdenTracker.game)),
                    x => x.MatchCallvirt<RainWorldGame>("get_world"),
                    x => x.MatchLdfld<World>(nameof(World.rainCycle)),
                    x => x.MatchCallvirt<RainCycle>("get_CycleProgression"),
                    x => x.MatchLdcR4(.1f),
                    x => x.MatchBleUn(out skip)
                    );

                c.Emit(OpCodes.Ldarg_0);
                c.EmitDelegate((ExpeditionGame.PursuedTracker self) => {
                    if (isExpeditionMode(out var em))
                    {
                        if (OnlineManager.lobby.isOwner)
                        {
                            self.SetUpPlayer();
                            self.SpawnPosition();
                            self.SetUpHunter();
                        }
                        return true;
                    }
                    return false;
                });

                c.Emit(OpCodes.Brtrue, skip);
            }
            catch (Exception e)
            {
                Error($"Error while IL hooking : {e}");
            }
            RainMeadow.Debug(il);
        }

        private void PlayerProgression_WipeSaveState(ILContext il)
        {
            try
            {
                var c = new ILCursor(il);
                var skip = c.DefineLabel();

                c.EmitDelegate(() => {
                    return isExpeditionMode(out _) && !OnlineManager.lobby.isOwner;
                });
                c.Emit(OpCodes.Brfalse, skip);
                c.Emit(OpCodes.Ret);
                c.MarkLabel(skip);
            }
            catch (Exception e)
            {
                Error($"Error while IL hooking : {e}");
            }
        }

        public static void EnsureChallengeDescription(Challenge challenge)
        {
            if (challenge.description is not null) return;

            challenge.description = "";
            try
            {
                challenge.UpdateDescription();
            }
            catch (Exception e)
            {
                Error($"Error updating challenge description : {e}");
            }
            challenge.description ??= "";
        }

        private void ExpeditionHUD_ctor(On.HUD.ExpeditionHUD.orig_ctor orig, HUD.ExpeditionHUD self, HUD.HUD hud, FContainer fContainer)
        {
            for (int i = 0; i < ExpeditionData.challengeList.Count; i++)
            {
                EnsureChallengeDescription(ExpeditionData.challengeList[i]);
            }

            orig(self, hud, fContainer);            
        }

        private void ClearPinList(On.SaveState.orig_SessionEnded orig, SaveState self, RainWorldGame game, bool survived, bool newMalnourished)
        {
            orig(self, game, survived, newMalnourished);
            if (isExpeditionMode(out var em))
            {
                em.pinChallenge_PinList?.Clear();
            }
        }

        private void ExpPassageGreyedOut(On.Menu.SleepAndDeathScreen.orig_Update orig, SleepAndDeathScreen self)
        {
            orig(self);
            if (isExpeditionMode(out _) && !OnlineManager.lobby.isOwner && self.expPassage != null) self.expPassage.buttonBehav.greyedOut = true;
        }

        private void ExpeditionFastTravel(On.Menu.SleepAndDeathScreen.orig_Singal orig, SleepAndDeathScreen self, MenuObject sender, string message)
        {
            if (isExpeditionMode(out _) && OnlineManager.lobby.isOwner && message == "EXPPASSAGE")
            {
                foreach (var player in OnlineManager.players)
                {
                    if (!player.isMe) player.InvokeOnceRPC(ExpeditionRPC.GoToFastTravelScreen);
                }
            }
            orig(self, sender, message);
        }

        private void ExpeditionGameOver(ILContext il)
        {
            try
            {
                var c = new ILCursor(il);

                // this.manager.RequestMainProcessSwitch(global::Expedition.ExpeditionEnums.ProcessID.ExpeditionGameOver);

                c.GotoNext(MoveType.After,
                    x => x.MatchLdsfld<ExpeditionEnums.ProcessID>(nameof(ExpeditionEnums.ProcessID.ExpeditionGameOver))
                    );
                c.EmitDelegate((ProcessManager.ProcessID ID) =>
                {
                    if (isExpeditionMode(out _))
                    {
                        return Ext_ProcessID.ExpeditionGameOver;
                    }
                    return ID;
                });
            }
            catch (Exception e)
            {
                Error($"Error while IL hooking : {e}");
            }

        }

        private void ExpeditionMenu_ValidateQuestRewards(ILContext il)
        {
            try
            {
                var c = new ILCursor(il);

                // this.manager.RequestMainProcessSwitch(global::Expedition.ExpeditionEnums.ProcessID.ExpeditionMenu);

                c.GotoNext(MoveType.After,
                    x => x.MatchLdsfld<ExpeditionEnums.ProcessID>(nameof(ExpeditionEnums.ProcessID.ExpeditionMenu))
                    );
                c.EmitDelegate((ProcessManager.ProcessID ID) =>
                {
                    if (isExpeditionMode(out _))
                    {
                        return Ext_ProcessID.ExpeditionMenu;
                    }
                    return ID;
                });
            }
            catch (Exception e)
            {
                Error($"Error while IL hooking : {e}");
            }
        }

        private void ExpeditionGameOver_ctor(ILContext il)
        {
            try
            {
                // Menu.HoldButton holdButton = new Menu.HoldButton(this, this.pages[0], base.Translate("RETRY<LINE>EXPEDITION").Replace("<LINE>", "\n"), "RETRY", new global::UnityEngine.Vector2(this.leftAnchor + 270f, 170f), 50f);

                var c = new ILCursor(il);

                var skip = c.DefineLabel();

                c.GotoNext(MoveType.Before,
                    x => x.MatchLdarg(0),
                    x => x.MatchLdarg(0),
                    x => x.MatchLdfld(out _),
                    x => x.MatchLdcI4(0),
                    x => x.MatchCallvirt(out _),
                    x => x.MatchLdarg(0),
                    x => x.MatchLdstr("RETRY<LINE>EXPEDITION")
                    );

                c.EmitDelegate(() =>
                {
                    return isExpeditionMode(out _);
                });

                c.Emit(OpCodes.Brfalse, skip);
                c.Emit(OpCodes.Ret);
                c.MarkLabel(skip);
            }
            catch (Exception e)
            {
                Error($"Error while IL hooking : {e}");
            }
        }

        private void ExpeditionGameOver_Singal(On.Menu.ExpeditionGameOver.orig_Singal orig, ExpeditionGameOver self, MenuObject sender, string message)
        {
            if (isExpeditionMode(out var expeditionGameMode))
            {
                if (message == "RETRY")
                {
                    if (ModManager.CoopAvailable)
                    {
                        for (int i = 1; i < expeditionGameMode.avatarCount; i++)
                        {
                            self.manager.rainWorld.ActivatePlayer(i);
                        }
                        for (int j = expeditionGameMode.avatarCount; j < 4; j++)
                        {
                            self.manager.rainWorld.DeactivatePlayer(j);
                        }
                    }
                }
                expeditionGameMode.myLastDenPos = null;
            }
            orig(self, sender, message);
        }

        private void ExpeditionMenu_CommunicateWithUpcomingProcess(On.Menu.ExpeditionMenu.orig_CommunicateWithUpcomingProcess orig, ExpeditionMenu self, MainLoopProcess nextProcess)
        {
            orig(self, nextProcess);

            if (isExpeditionMode(out _) && ModManager.JollyCoop)
            {
                if (nextProcess is Menu.InputOptionsMenu inputOptions)
                {
                    inputOptions.fromJollyMenu = true;
                    inputOptions.previousMenu = Ext_ProcessID.ExpeditionMenu;
                    return;
                }
            }
        }

        private void CharacterSelectPage_UpdateSelectedSlugcat(On.Menu.CharacterSelectPage.orig_UpdateSelectedSlugcat orig, CharacterSelectPage self, int num)
        {
            if (isExpeditionMode(out _) && ModManager.JollyCoop)
            {
                self.menu.manager.rainWorld.options.jollyPlayerOptionsArray[0].PlayerClass = Expedition.ExpeditionGame.playableCharacters[num];
            }
            orig(self, num);
        }

        private void CharacterSelectPage_Update(On.Menu.CharacterSelectPage.orig_Update orig, CharacterSelectPage self)
        {
            orig(self);

            if (isExpeditionMode(out _) && ModManager.JollyCoop)
            {
                self.jollyToggleConfigMenu.GetButtonBehavior.greyedOut = false;
                self.jollyPlayerCountLabel.text = self.menu.Translate("Expedition-Players").Replace("<num_p>", Menu.Remix.ValueConverter.ConvertToString<int>(RWCustom.Custom.rainWorld.options.JollyPlayerCount));
            }
        }

        private void CharacterSelectPage_SetUpSelectables(On.Menu.CharacterSelectPage.orig_SetUpSelectables orig, CharacterSelectPage self)
        {
            orig(self);

            if (isExpeditionMode(out _) && ModManager.JollyCoop)
            {
                self.jollyToggleConfigMenu.nextSelectable[1] = (self.menu as ExpeditionMenu).muteButton;
                self.jollyToggleConfigMenu.nextSelectable[0] = (self.menu as ExpeditionMenu).muteButton;
                self.jollyToggleConfigMenu.nextSelectable[2] = self.slugcatButtons[0];
                if (ModManager.MSC)
                {
                    self.jollyToggleConfigMenu.nextSelectable[3] = self.slugcatButtons[3];
                }
                else
                {
                    self.jollyToggleConfigMenu.nextSelectable[3] = self.confirmExpedition;
                }
            }
        }

        private string CycleScoreChallenge_ToString(On.Expedition.CycleScoreChallenge.orig_ToString orig, CycleScoreChallenge self)
        {
            if (isExpeditionMode(out _))
            {
                return string.Concat(new string[]
                {
                    "CycleScoreChallenge",
                    "~",
                    Menu.Remix.ValueConverter.ConvertToString<int>(self.target),
                    "><",
                    self.completed ? "1" : "0",
                    "><",
                    self.hidden ? "1" : "0",
                    "><",
                    self.revealed ? "1" : "0",
                    "><",
                    Menu.Remix.ValueConverter.ConvertToString<int>(self.score)

                });
            }

            return orig(self);
        }

        private bool ExpeditionProgression_CheckUnlocked(On.Expedition.ExpeditionProgression.orig_CheckUnlocked orig, ProcessManager manager, SlugcatStats.Name slugcat)
        {

            if (isExpeditionMode(out _)) return true;
            return orig(manager, slugcat);
        }

        private static void BackupLocalChallengeLists(ExpeditionGameMode em)
        {
            if (em.allChallengeList is not null || OnlineManager.lobby.isOwner) return;

            em.allChallengeList = new(ExpeditionData.allChallengeLists);
            em.firstsetup = true;
        }

        private void ExpeditionCoreFile_LoadFailedFallback(On.Expedition.ExpeditionCoreFile.orig_LoadFailedFallback orig, ExpeditionCoreFile self)
        {
            orig(self);

            if (isExpeditionMode(out var em))
                BackupLocalChallengeLists(em);
        }

        private void ExpeditionCoreFile_FromString(On.Expedition.ExpeditionCoreFile.orig_FromString orig, ExpeditionCoreFile self, string saveString)
        {
            orig(self, saveString);

            if (isExpeditionMode(out var em))
            {
                BackupLocalChallengeLists(em);

                // Unlock meadow musics

                var unlockedSongs = Expedition.ExpeditionProgression.GetUnlockedSongs();
                var cascenKey = unlockedSongs.FirstOrDefault(x => x.Value == "Cascen").Key; // r3n: cascen is so fire
                if (!Expedition.ExpeditionData.unlockables.Contains(cascenKey))
                {
                    int index = int.Parse(cascenKey.Split('-')[1]) - 2;
                    var meadowMusics = getMeadowMusics();
                    for (int i = 0; i < 34; i++)
                    {
                        Expedition.ExpeditionData.unlockables.Add("mus-" + (i + index));
                        Expedition.ExpeditionData.newSongs.Add("mus-" + (i + index));
                    }
                }
            }
        }
        List<string> getMeadowMusics()
        {
            List<string> meadowMusics = new List<string>(){
                    "403rings",
                    "71104",
                    "Cascen",
                    "DustAshWrong",
                    "Establish",
                    "Eyes_ Vain",
                    "Eyto",
                    "Folkada",
                    "Grasp",
                    "Gray Orange",
                    "Icy Parchment",
                    "indufor",
                    "Live more.",
                    "me",
                    "MTC",
                    "Nevertop Side",
                    "New and new",
                    "Ones",
                    "Pedal Petal",
                    "Porls",
                    "Purple Puff",
                    "Significance",
                    "Slightly Ill",
                    "Smoothed Ash",
                    "Soup",
                    "Swan ode",
                    "The Crewmate",
                    "tredjeplanen",
                    "Triptrap X",
                    "Trists",
                    "Void Genesis",
                    "Walked",
                    "Well Phoe",
                    "Woodback",
                };
            return meadowMusics;
        }
        private Dictionary<string, string> ExpeditionProgression_GetUnlockedSongs(On.Expedition.ExpeditionProgression.orig_GetUnlockedSongs orig)
        {
            var unlockedSongs = orig();
            var meadowMusics = getMeadowMusics();
            if (OnlineManager.lobby is not null)
            {
                int ulen = unlockedSongs.Count;
                for (int i = 0; i < meadowMusics.Count; i++)
                {
                    unlockedSongs["mus-" + Menu.Remix.ValueConverter.ConvertToString<int>(i + 1 + ulen)] = meadowMusics[i];
                }
            }
            return unlockedSongs;
        }

        private void IL_ExpeditionCoreFile_ToString(ILContext il)
        {
            try
            {
                var c = new ILCursor(il);
                var skip = c.DefineLabel();

                // if (!this.runEnded && global::Expedition.ExpeditionGame.activeUnlocks != null && global::Expedition.ExpeditionGame.activeUnlocks.Count > 0)

                c.GotoNext(MoveType.Before,
                   // x => x.MatchLdarg(0),
                   x => x.MatchLdfld<ExpeditionCoreFile>("runEnded"),
                   x => x.MatchBrtrue(out skip),

                   x => x.MatchCall(typeof(ExpeditionGame).GetProperty(nameof(Expedition.ExpeditionGame.activeUnlocks)).GetGetMethod()),
                   x => x.MatchBrfalse(out _)
                   );

                c.Emit(OpCodes.Ldloc_0);

                c.EmitDelegate((ExpeditionCoreFile self, List<string> list) =>
                {
                    if (isExpeditionMode(out var em) && !OnlineManager.lobby.isOwner)
                    {
                        if (!self.runEnded && ExpeditionGame.allUnlocks != null && ExpeditionGame.allUnlocks.ContainsKey(ExpeditionData.slugcatPlayer) && ExpeditionGame.allUnlocks[ExpeditionData.slugcatPlayer].Count > 0)
                        {
                            list.Add(ExpeditionData.slugcatPlayer.value + "#" + self.ActiveUnlocksString(ExpeditionGame.allUnlocks[ExpeditionData.slugcatPlayer]));
                        }
                        return true;
                    }
                    return false;
                });

                c.Emit(OpCodes.Brtrue, skip);
                c.Emit(OpCodes.Ldarg_0);

            }
            catch (Exception e)
            {
                Error($"Error while IL hooking : {e}");
            }
        }

        private string On_ExpeditionCoreFile_ToString(On.Expedition.ExpeditionCoreFile.orig_ToString orig, ExpeditionCoreFile self)
        {
            if (isExpeditionMode(out var em) && !OnlineManager.lobby.isOwner)
            {
                var tmp = ExpeditionData.allChallengeLists;

                if (em.saveToDisk)
                {
                    ExpeditionGame.allUnlocks[ExpeditionData.slugcatPlayer] = em.activeUnlocks;
                    ExpeditionData.allActiveMissions[ExpeditionData.slugcatPlayer.value] = em.activeMission;
                    ExpeditionData.allEarnedPassages[ExpeditionData.slugcatPlayer.value] = em.earnedPassages;
                }
                else
                {
                    ExpeditionData.allChallengeLists = new(em.allChallengeList ?? ExpeditionData.allChallengeLists);
                }

                string s = orig(self);
                RainMeadow.Debug(s);

                ExpeditionData.allChallengeLists = tmp;

                return s;
            }

            return orig(self);
        }

        private List<string> ExpeditionGame_activeUnlocks(Func<List<string>> orig)
        {
            if (!isExpeditionMode(out var expedition) || OnlineManager.lobby.isOwner) return orig();
            return expedition.activeUnlocks;
        }

        private int ExpeditionData_earnedPassages(Func<int> orig)
        {
            if (!isExpeditionMode(out var expedition) || OnlineManager.lobby.isOwner) return orig();
            return expedition.earnedPassages;
        }

        private string ExpeditionData_activeMission(Func<string> orig)
        {
            if (!isExpeditionMode(out var expedition) || OnlineManager.lobby.isOwner) return orig();
            return expedition.activeMission;
        }

        private string ExpeditionProgression_UnlockSprite(On.Expedition.ExpeditionProgression.orig_UnlockSprite orig, string key, bool alwaysShow)
        {
            if (isExpeditionMode(out _))
            {
                if (!OnlineManager.lobby.isOwner || ExpeditionGame.activeUnlocks.Contains(key)) alwaysShow = true;

                if (ModManager.MSC && (ExpeditionData.unlockables.Contains(key) || alwaysShow) && key == "unl-gun")
                {
                    return "Symbol_JokeRifle";
                }
            }

            return orig(key, alwaysShow);
        }

        private void SlowTimeTracker_Update(On.Expedition.ExpeditionGame.SlowTimeTracker.orig_Update orig, ExpeditionGame.SlowTimeTracker self)
        {
            if (OnlineManager.lobby is null || OnlineManager.lobby.isOwner)
            {
                orig(self);
                return;
            }

            if (self.cooldown > 0) return;

            for (int i = 0; i < self.game.Players.Count; i++)
            {
                if (self.game.Players[i].realizedCreature != null)
                {
                    Player player = (Player)self.game.Players[i].realizedCreature;

                    if (((player.input[0].mp && player.input[1].pckp) || (player.input[0].pckp && player.input[1].mp)) && self.cooldown <= 0f)
                    {
                        OnlineManager.lobby.owner.InvokeRPC(ExpeditionRPC.SlowTimePerk);
                        break;
                    }
                }
            }
        }

        private void ProcessManager_PreSwitchMainProcess(ILContext il)
        {
            try
            {
                var c = new ILCursor(il);

                // if (global::ModManager.Expedition && ID == global::ProcessManager.ProcessID.MainMenu && this.rainWorld.options.saveSlot < 0)

                c.GotoNext(MoveType.After,
                    x => x.MatchLdarg(1),
                    x => x.MatchLdsfld<ProcessManager.ProcessID>(nameof(ProcessManager.ProcessID.MainMenu)),
                    x => x.MatchCall("ExtEnum`1<ProcessManager/ProcessID>", "op_Equality")
                    );

                c.Emit(OpCodes.Ldarg_1);
                c.EmitDelegate((bool isMainMenu, ProcessManager.ProcessID process) =>
                {
                    return isMainMenu || process == Ext_ProcessID.LobbySelectMenu;

                });
            }
            catch (Exception e)
            {
                Error($"Error while IL hooking : {e}");
            }
        }

        private void PinChallenge_Update(ILContext il)
        {
            try
            {
                var c = new ILCursor(il);
                var skip = c.DefineLabel();

                // if (this.spearList[k].stuckInObject != null && this.spearList[k].stuckInObject is global::Creature && this.spearList[k].stuckInWall != null && !this.pinList.Contains(this.spearList[k].stuckInObject as global::Creature))

                c.GotoNext(MoveType.After,
                    x => x.MatchLdarg(0),
                    x => x.MatchLdfld<Expedition.PinChallenge>(nameof(Expedition.PinChallenge.pinList)),
                    x => x.MatchLdarg(0),
                    x => x.MatchLdfld<Expedition.PinChallenge>(nameof(Expedition.PinChallenge.spearList)),
                    x => x.MatchLdloc(2),
                    x => x.MatchCallvirt(typeof(List<Spear>).GetMethod("get_Item")),
                    x => x.MatchLdfld<Spear>(nameof(Spear.stuckInObject)),
                    x => x.MatchIsinst<Creature>(),
                    x => x.MatchCallvirt(typeof(List<Creature>).GetMethod("Contains")),
                    x => x.MatchBrtrue(out skip)
                    );
                c.Emit(OpCodes.Ldarg_0);
                c.Emit(OpCodes.Ldloc_2);
                c.EmitDelegate((PinChallenge self, int index) =>
                {
                    if (isExpeditionMode(out var ex))
                    {
                        GetExpeditionChallengeID(self, out var id);

                        var stuckInSpear = (Creature)self.spearList[index].stuckInObject;

                        if (stuckInSpear.abstractCreature.GetOnlineCreature() is OnlineCreature onlineCrit)
                        {
                            RainMeadow.Debug($"creature: {onlineCrit}, killer: {onlineCrit.abstractCreature.realizedCreature.killTag}, owner: {onlineCrit.owner}");

                            if (OnlineManager.lobby.isOwner)
                            {
                                ex.pinChallenge_PinList.Add(onlineCrit);
                                return false;
                            }
                            OnlineManager.lobby.owner.InvokeRPC(ExpeditionRPC.challengeCreaturePinned, id, onlineCrit);
                            self.pinList.Add(stuckInSpear);
                        }
                        return true;
                    }
                    return false;
                });
                c.Emit(OpCodes.Brtrue, skip);
            }
            catch (Exception e)
            {
                Error($"Error while IL hooking : {e}");
            }
        }

        //r3n: hack - hook on RainWorldGame.Update and get the current index of the for loop that check and calls ExpeditionData.challengeList[i].Update
        private void RainWorldGame_Update_GetChallengeIndex(ILContext il)
        {
            try
            {
                var c = new ILCursor(il);

                // for (int num13 = 0; num13 < global::Expedition.ExpeditionData.challengeList.Count; num13++)
                //      ^^^^^^^^^^^^^

                c.GotoNext(MoveType.After,
                    x => x.MatchLdcI4(0),
                    x => x.MatchStloc(24),
                    x => x.MatchBr(out _)
                );

                c.MoveAfterLabels();

                c.Emit(OpCodes.Ldloc, 24);
                c.EmitDelegate((int index) =>
                {
                    if (OnlineManager.lobby is not null && isExpeditionMode(out var em))
                    {
                        em.challengeIndex = index;
                    }
                });

                // for (int num13 = 0; num13 < global::Expedition.ExpeditionData.challengeList.Count; num13++)
                //                     ^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^

                c.GotoNext(MoveType.After,
                    x => x.MatchLdloc(24),
                    x => x.MatchCall("Expedition.ExpeditionData", "get_challengeList"),
                    x => x.MatchCallvirt(typeof(List<Challenge>).GetProperty("Count").GetGetMethod()),
                    x => x.MatchBlt(out _)
                );
                c.EmitDelegate(() =>
                {
                    if (OnlineManager.lobby is not null && isExpeditionMode(out var em))
                    {
                        em.challengeIndex = -1;
                    }
                });
            }
            catch (Exception e)
            {
                Error($"Error while IL hooking : {e}");
            }
        }

        private void PlayerSessionRecord_AddKill_GetChallengeIndex(ILContext il)
        {
            try
            {
                var c = new ILCursor(il);

                // for (int j = 0; j < global::Expedition.ExpeditionData.challengeList.Count; j++)
                //      ^^^^^^^^^

                c.GotoNext(MoveType.After,
                    x => x.MatchLdcI4(0),
                    x => x.MatchStloc(1),
                    x => x.MatchBr(out _)
                );

                c.MoveAfterLabels();

                c.Emit(OpCodes.Ldloc, 1);
                c.EmitDelegate((int index) =>
                {
                    if (OnlineManager.lobby is not null && isExpeditionMode(out var em))
                    {
                        em.challengeIndex = index;
                    }
                });

                // for (int j = 0; j < global::Expedition.ExpeditionData.challengeList.Count; j++)
                //                 ^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^

                c.GotoNext(MoveType.After,
                    x => x.MatchLdloc(1),
                    x => x.MatchCall("Expedition.ExpeditionData", "get_challengeList"),
                    x => x.MatchCallvirt(typeof(List<Challenge>).GetProperty("Count").GetGetMethod()),
                    x => x.MatchBlt(out _)
                );
                c.EmitDelegate(() =>
                {
                    if (OnlineManager.lobby is not null && isExpeditionMode(out var em))
                    {
                        em.challengeIndex = -1;
                    }
                });
            }
            catch (Exception e)
            {
                Error($"Error while IL hooking : {e}");
            }
        }

        private void Challenge_CompleteChallenge(On.Expedition.Challenge.orig_CompleteChallenge orig, Expedition.Challenge self)
        {
            if (isExpeditionMode(out var em))
            {
                if (OnlineManager.lobby is not null && !OnlineManager.lobby.isOwner && self is AchievementChallenge
                    && !(em.isChallengeCompleted != null && em.challengeIndex >= 0 && em.challengeIndex < em.isChallengeCompleted.Length && em.isChallengeCompleted[em.challengeIndex])) return;
                if (!self.completed)
                {
                    RainMeadow.Debug($"Complete challenge");
                    var getcid = GetExpeditionChallengeID(self, out var id);
                    RainMeadow.Info($" - getChallengeID: {id}");
                    if (!OnlineManager.lobby.isOwner && getcid && !em.isChallengeCompleted[id])
                    {
                        OnlineManager.lobby.owner.InvokeRPC(ExpeditionRPC.completeChallenge, id);
                    }
                    else orig(self);
                }
                return;
            }
            orig(self);
        }

        public static bool GetExpeditionChallengeID(Challenge self, out int id)
        {
            id = -1;
            if (isExpeditionMode(out var em))
            {
                id = em.challengeIndex;
                if (id == -1)
                {
                    RainMeadow.Debug("challengeIndex is -1, searching challenge by description");
                    bool found = false;
                    // find id by description
                    for (int i = 0; i < ExpeditionData.challengeList.Count; i++)
                    {
                        if (self.description == ExpeditionData.challengeList[i].description)
                        {
                            if (found) throw new InvalidProgramException("not working, descriptions are equal "); // r3n: can ocour if try to complete challenge just calling the CompleteChallenge method and more than one challenge are hidden
                            id = i;
                            found = true;
                        }
                    }
                    if (id == -1)
                    {
                        throw new InvalidProgramException("cannot find by descriptions");
                    }
                }
            }
            return (id != -1);
        }

        private void HuntChallenge_CreatureKilled(On.Expedition.HuntChallenge.orig_CreatureKilled orig, Expedition.HuntChallenge self, Creature crit, int playerNumber)
        {
            if (OnlineManager.lobby is not null)
            {
                if (self.completed || self.game == null || crit == null) return;
                if (crit.abstractCreature.GetOnlineCreature() is not OnlineCreature onlineCrit) return;
                if (!onlineCrit.isMine) return;

                RainMeadow.Info($"creature: {onlineCrit}, killer: {crit.abstractCreature.realizedCreature.killTag}, owner: {onlineCrit.owner}");

                if (OnlineManager.lobby.isOwner)
                {
                    RainMeadow.Info("HuntChallenge - Player " + (OnlineManager.lobby.owner).ToString() + " killed " + onlineCrit);
                    orig(self, crit, playerNumber);
                    return;
                }

                GetExpeditionChallengeID(self, out var id);

                CreatureTemplate.Type type = crit.abstractCreature.creatureTemplate.type;
                if (self.target == type || (self.target == CreatureTemplate.Type.DaddyLongLegs && type == CreatureTemplate.Type.BrotherLongLegs && (crit as DaddyLongLegs).colorClass))
                    OnlineManager.lobby.owner.InvokeRPC(ExpeditionRPC.challengeCreatureKilled, id, onlineCrit, playerNumber);
            }
            else
            {
                orig(self, crit, playerNumber);
            }
        }

        private void GlobalScoreChallenge_CreatureKilled(On.Expedition.GlobalScoreChallenge.orig_CreatureKilled orig, Expedition.GlobalScoreChallenge self, Creature crit, int playerNumber)
        {
            if (OnlineManager.lobby is not null)
            {
                if (self.completed || self.game == null || crit == null) return;
                if (crit.abstractCreature.GetOnlineCreature() is not OnlineCreature onlineCrit) return;
                if (!onlineCrit.isMine) return;

                RainMeadow.Info($"creature: {onlineCrit}, killer: {crit.abstractCreature.realizedCreature.killTag}, owner: {onlineCrit.owner}");

                if (OnlineManager.lobby.isOwner)
                {
                    RainMeadow.Info("GlobalScroeChallenge - Player " + (OnlineManager.lobby.owner).ToString() + " killed " + onlineCrit);
                    orig(self, crit, playerNumber);
                    return;
                }

                GetExpeditionChallengeID(self, out var id);
                CreatureTemplate.Type type = crit.abstractCreature.creatureTemplate.type;

                if (type != null && ChallengeTools.creatureSpawns[ExpeditionData.slugcatPlayer.value].Find((ChallengeTools.ExpeditionCreature f) => f.creature == type) is ChallengeTools.ExpeditionCreature globalExpeditionCrit)
                    OnlineManager.lobby.owner.InvokeRPC(ExpeditionRPC.challengeCreatureKilled, id, onlineCrit, playerNumber);
            }
            else
            {
                orig(self, crit, playerNumber);
            }
        }

        private void CycleScoreChallenge_CreatureKilled(On.Expedition.CycleScoreChallenge.orig_CreatureKilled orig, Expedition.CycleScoreChallenge self, Creature crit, int playerNumber)
        {
            if (OnlineManager.lobby is not null)
            {
                if (self.completed || self.game == null || crit == null) return;
                if (crit.abstractCreature.GetOnlineCreature() is not OnlineCreature onlineCrit) return;
                if (!onlineCrit.isMine) return;

                RainMeadow.Info($"creature: {onlineCrit}, killer: {crit.abstractCreature.realizedCreature.killTag}, owner: {onlineCrit.owner}");

                if (OnlineManager.lobby.isOwner)
                {
                    RainMeadow.Info("CycleScoreChallenge - Player " + (OnlineManager.lobby.owner).ToString() + " killed " + onlineCrit);
                    orig(self, crit, playerNumber);
                    return;
                }

                GetExpeditionChallengeID(self, out var id);
                CreatureTemplate.Type type = crit.abstractCreature.creatureTemplate.type;

                if (type != null && ChallengeTools.creatureSpawns[ExpeditionData.slugcatPlayer.value].Find((ChallengeTools.ExpeditionCreature f) => f.creature == type) is ChallengeTools.ExpeditionCreature globalExpeditionCrit)
                    OnlineManager.lobby.owner.InvokeRPC(ExpeditionRPC.challengeCreatureKilled, id, onlineCrit, playerNumber);
            }
            else
            {
                orig(self, crit, playerNumber);
            }
        }

        private void CharacterSelectPage_AbandonButton_OnPressDone(ILContext il)
        {
            try
            {
                var c = new ILCursor(il);

                // this.menu.manager.RequestMainProcessSwitch(global::Expedition.ExpeditionEnums.ProcessID.ExpeditionMenu);

                c.GotoNext(MoveType.Before,
                    x => x.MatchLdsfld<ExpeditionEnums.ProcessID>(nameof(ExpeditionEnums.ProcessID.ExpeditionMenu)),
                    x => x.MatchCallvirt<ProcessManager>(nameof(ProcessManager.RequestMainProcessSwitch))
                    );

                c.Remove(); // Ldsfld Expedition.ExpeditionEnums.ProcessID.ExpeditionMenu
                c.Remove(); // Callvirt ProcessManager.RequestMainProcessSwitch

                c.EmitDelegate((ProcessManager manager) =>
                {
                    ProcessManager.ProcessID id;
                    if (OnlineManager.lobby is null) id = Expedition.ExpeditionEnums.ProcessID.ExpeditionMenu;
                    else id = Ext_ProcessID.ExpeditionMenu;
                    manager.RequestMainProcessSwitch(id);
                });
            }
            catch (Exception e)
            {
                Error($"Error while IL hooking : {e}");
            }
        }

        private void CharacterSelectPage_LoadGame(On.Menu.CharacterSelectPage.orig_LoadGame orig, CharacterSelectPage self)
        {
            if (self.menu is ExpeditionOnlineMenu om) om.PreStart();
            orig(self);
        }

        private void ChallengeSelectPage_StartGame(On.Menu.ChallengeSelectPage.orig_StartGame orig, ChallengeSelectPage self)
        {
            if (self.menu is ExpeditionOnlineMenu om) om.PreStart();
            orig(self);
        }

        private bool PlayerProgression_IsThereASavedGame(On.PlayerProgression.orig_IsThereASavedGame orig, PlayerProgression self, SlugcatStats.Name saveStateNumber)
        {
            if (OnlineManager.lobby is not null && isExpeditionMode(out var em))
            {
                if (!OnlineManager.lobby.isOwner)
                {
                    return em.hasSaveState;
                }
                else
                {
                    return orig(self, saveStateNumber);
                    em.hasSaveState = orig(self, saveStateNumber);
                    return em.hasSaveState;
                }
            }
            return orig(self, saveStateNumber);
        }

        private Menu.SlugcatSelectMenu.SaveGameData SlugcatSelectMenu_MineForSaveData(On.Menu.SlugcatSelectMenu.orig_MineForSaveData orig, ProcessManager manager, SlugcatStats.Name slugcat)
        {
            if (!isExpeditionMode(out var em)) return orig(manager, slugcat);

            if (OnlineManager.lobby != null && !OnlineManager.lobby.isOwner)
                return em.menuSaveGameData;

            return orig(manager, slugcat);
        }

        private string ExpeditionCoreFile_ExpeditionSaveFileName(On.Expedition.ExpeditionCoreFile.orig_ExpeditionSaveFileName orig, Expedition.ExpeditionCoreFile self)
        {
            if (OnlineManager.lobby == null)
            {
                return orig(self);
            }
            if (self.rainWorld.options.saveSlot >= 0)
            {
                return "online_expCore" + (self.rainWorld.options.saveSlot + 1);
            }

            return "online_expCore" + Math.Abs(self.rainWorld.options.saveSlot);
        }

        public static bool isExpeditionMode(out ExpeditionGameMode gameMode)
        {
            gameMode = null!;
            if (OnlineManager.lobby != null && OnlineManager.lobby.gameMode is ExpeditionGameMode sgm)
            {
                gameMode = sgm;
                return true;
            }
            return false;
        }
    }
}
