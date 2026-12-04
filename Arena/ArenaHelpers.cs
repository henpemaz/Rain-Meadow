using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RainMeadow.Arena.ArenaOnlineGameModes.TeamBattle;
using UnityEngine;

namespace RainMeadow
{
    public static class ArenaHelpers
    {
        public static List<SlugcatStats.Name> allSlugcats = [];
        public static List<SlugcatStats.Name> baseGameSlugcats = [];
        public static List<SlugcatStats.Name> vanillaSlugcats = [];
        public static List<SlugcatStats.Name> mscSlugcats = [];
        public static List<SlugcatStats.Name> otherSlugcats = [];
        public static List<SlugcatStats.Name> selectableSlugcats = [];

        public static readonly List<string> nonArenaSlugs =
        [
            "MeadowOnline",
            "MeadowRandom",
            RainMeadow.Ext_SlugcatStatsName.OnlineOverseerSpectator.value
        ];

        public static void RecreateSlugcatCache()
        {
            // reinitialize
            vanillaSlugcats.Clear();
            baseGameSlugcats.Clear();
            mscSlugcats.Clear();
            otherSlugcats.Clear();
            allSlugcats.Clear();
            selectableSlugcats.Clear();
            //
            vanillaSlugcats.Add(SlugcatStats.Name.White);
            vanillaSlugcats.Add(SlugcatStats.Name.Yellow);
            vanillaSlugcats.Add(SlugcatStats.Name.Red);
            vanillaSlugcats.Add(SlugcatStats.Name.Night);
            // basegame
            baseGameSlugcats.AddRange(vanillaSlugcats);
            selectableSlugcats.AddRange(vanillaSlugcats);
            if (ModManager.MSC)
            {
                mscSlugcats.Add(MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName.Gourmand);
                mscSlugcats.Add(MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName.Artificer);
                mscSlugcats.Add(MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName.Rivulet);
                mscSlugcats.Add(MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName.Spear);
                mscSlugcats.Add(MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName.Saint);

                mscSlugcats.Add(MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName.Sofanthiel);
                mscSlugcats.Add(MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName.Slugpup);
                baseGameSlugcats.AddRange(mscSlugcats);
                selectableSlugcats.AddRange(mscSlugcats);
            }
            if (ModManager.Watcher)
            {
                baseGameSlugcats.Remove(SlugcatStats.Name.Night);
                baseGameSlugcats.Add(Watcher.WatcherEnums.SlugcatStatsName.Watcher);
                selectableSlugcats.Remove(SlugcatStats.Name.Night);
                selectableSlugcats.Add(Watcher.WatcherEnums.SlugcatStatsName.Watcher);
            }

            allSlugcats.AddRange(baseGameSlugcats);
            selectableSlugcats.Add(RainMeadow.Ext_SlugcatStatsName.OnlineRandomSlugcat);
            selectableSlugcats.Add(RainMeadow.Ext_SlugcatStatsName.OnlineOverseerSpectator);

            // all slugcats
            for (int i = 0; i < SlugcatStats.Name.values.Count; i++)
            {
                var slugcatName = SlugcatStats.Name.values.entries[i];
                if (slugcatName.Contains(":"))
                {
                    continue;
                }
                if (ArenaHelpers.nonArenaSlugs.Contains(slugcatName))
                {
                    continue;
                }
                if (
                    ExtEnumBase.TryParse(
                        typeof(SlugcatStats.Name),
                        slugcatName,
                        false,
                        out var enumBase
                    )
                )
                {
                    RainMeadow.Debug("Filtered list:" + slugcatName);
                    SlugcatStats.Name slugcatStatSlug = (SlugcatStats.Name)enumBase;
                    if (ModManager.Watcher && slugcatStatSlug == SlugcatStats.Name.Night)
                    {
                        RainMeadow.Debug("Filtered out Night slugcat");
                        continue; // Skip the Night slugcat if Watcher mod is active
                    }

                    if (allSlugcats.Contains(slugcatStatSlug))
                    {
                        continue;
                    }

                    otherSlugcats.Add(slugcatStatSlug);
                    if (SlugcatStats.HiddenOrUnplayableSlugcat(slugcatStatSlug))
                    {
                        if (baseGameSlugcats.Contains(slugcatStatSlug))
                        {
                            continue;
                        }
                        else
                        {
                            otherSlugcats.Remove(slugcatStatSlug);
                        }
                    }
                }
            }

            allSlugcats.AddRange(otherSlugcats);
            selectableSlugcats.AddRange(otherSlugcats);
        }

        // I need a way to order ArenaSitting by the host without serializing a ton of data, so I just serialize the ushort of the inLobbyId
        public static OnlinePlayer? FindOnlinePlayerByLobbyId(ushort lobbyId)
        {
            foreach (var player in OnlineManager.players)
            {
                if (player.inLobbyId == lobbyId)
                {
                    return player;
                }
            }

            return null;
        }

        public static OnlinePlayer FindOnlinePlayerByStringUsername(string username)
        {
            foreach (var player in OnlineManager.players)
            {
                if (player.id.name == username)
                {
                    return player;
                }
            }

            return OnlineManager.mePlayer;
        }

        public static AbstractCreature? FindPlayerACByArenaPlayer(
            ArenaOnlineGameMode arenaOnline,
            ArenaGameSession arenaSession,
            ArenaSitting.ArenaPlayer arenaPlayer)
        {
            OnlinePlayer? onlinePlayer = FindOnlinePlayerByFakePlayerNumber(arenaOnline, arenaPlayer.playerNumber);

            if (onlinePlayer is null)
                return null;

            return arenaSession.Players
                .Find(playerAC => playerAC.GetOnlineCreature()?.owner == onlinePlayer);
        }

        public static ArenaSitting.ArenaPlayer? FindArenaPlayerByOnlinePlayer(
            ArenaOnlineGameMode arenaOnline,
            ArenaSitting arenaSitting,
            OnlinePlayer onlinePlayer)
        {
            int playerNumber = FindOnlinePlayerNumber(arenaOnline, onlinePlayer);
            // When the round transitions the online list keeps all player numbers but the local list of arena players is cleared. These leaves some niche cases where the player number is out of bounds of the local list.
            return arenaSitting.players.Find(arenaPlayer => arenaPlayer.playerNumber == playerNumber);
        }

        public static OnlinePlayer? FindOnlinePlayerByFakePlayerNumber(
            ArenaOnlineGameMode arena,
            int playerNumber)
        {
            try
            {
                for (int i = 0; i < arena.arenaSittingOnlineOrder.Count; i++)
                {
                    if (playerNumber == i)
                    {
                        return ArenaHelpers.FindOnlinePlayerByLobbyId(
                            arena.arenaSittingOnlineOrder[i]
                        );
                    }
                }
            }
            catch
            {
                RainMeadow.Error("Error finding player");
            }
            return null;
        }

        public static int FindOnlinePlayerNumber(ArenaOnlineGameMode arena, OnlinePlayer player)
        {
            return arena.arenaSittingOnlineOrder.IndexOf(player.inLobbyId);
        }

        public static int[] GetAllAlivePlayers(int excludedPlayerNumber)
        {
            RainMeadow.DebugMe();
            if (RWCustom.Custom.rainWorld.processManager.currentMainLoop is not RainWorldGame { session: ArenaGameSession session }) return null;
            if (!RainMeadow.isArenaMode(out var arena)) return null;


            OnlinePlayer? deadPlayer = ArenaHelpers.FindOnlinePlayerByFakePlayerNumber(arena, excludedPlayerNumber);
            int[] allAlivePlayers = [];

            for (int i = 0; i < session.arenaSitting.players.Count; i++)
            {
                if (session.arenaSitting.players[i] == null || session.arenaSitting.players[i].playerClass == RainMeadow.Ext_SlugcatStatsName.OnlineOverseerSpectator) continue;
                if (session.arenaSitting.players[i].playerNumber == excludedPlayerNumber) continue;

                OnlinePlayer? alivePlayer = ArenaHelpers.FindOnlinePlayerByFakePlayerNumber(arena, session.arenaSitting.players[i].playerNumber);
                if (alivePlayer == null) continue;

                // 1. Try to find the creature associated with this player
                var playerAbstractCreature = session.Players.Find(abs => abs.GetOnlineCreature()?.owner == alivePlayer);

                // 2. If the creature is null, they fell into the abyss (or disconnected/despawned)
                // 3. Otherwise, check if the creature state or realized body is dead
                bool isMissingOrDead = playerAbstractCreature == null ||
                                       playerAbstractCreature.state.dead ||
                                       (playerAbstractCreature.realizedCreature != null && playerAbstractCreature.realizedCreature.dead);

                if (isMissingOrDead)
                {
                    continue;
                }

                // EXCLUSION 3: Not on the same team
                if (TeamBattleMode.IsTeamBattleMode(out _) && deadPlayer != null)
                {
                    if (ArenaHelpers.CheckSameTeam(alivePlayer, deadPlayer)) continue;
                }
                RainMeadow.Debug($"Found GetAllAlivePlayers playerNumber {session.arenaSitting.players[i].playerNumber}");
                allAlivePlayers = [.. allAlivePlayers, session.arenaSitting.players[i].playerNumber];
            }
            RainMeadow.Debug("Finished GetAllAlivePlayers");
            return allAlivePlayers;
        }

        public static void SetupOnlineArenaStting(ArenaOnlineGameMode arena, ProcessManager manager)
        {
            manager.arenaSitting.players = [];
            for (int i = 0; i < arena.arenaSittingOnlineOrder.Count; i++)
            {
                var currentPlayer = FindOnlinePlayerByLobbyId(arena.arenaSittingOnlineOrder[i]);
                ArenaSitting.ArenaPlayer newPlayer = new(i)
                {
                    playerNumber = i,
                    playerClass = GetArenaClientSettings(currentPlayer)!.playingAs, // Set the playerClass to the OnlinePlayer. This is for the PlayerResult profile pics
                    hasEnteredGameArea = true,
                };
                manager.arenaSitting.players.Add(newPlayer);
            }
        }

        public static void SetHandler(SimplerButton[] classButtons, int localIndex)
        {
            var button = classButtons[localIndex]; // Get the button you want to pass
        }

        public static T GetOptionFromArena<T>(string ID, T defaultIfNonExistent)
        {
            if (RainMeadow.isArenaMode(out ArenaOnlineGameMode arena))
            {
                if (
                    typeof(T) == typeof(bool)
                    && arena.onlineArenaSettingsInterfaceeBool.ContainsKey(ID)
                )
                {
                    return (T)(object)arena.onlineArenaSettingsInterfaceeBool[ID];
                }
                if (
                    typeof(T) == typeof(int)
                    && arena.onlineArenaSettingsInterfaceMultiChoice.ContainsKey(ID)
                )
                {
                    return (T)(object)arena.onlineArenaSettingsInterfaceMultiChoice[ID];
                }
            }
            return defaultIfNonExistent;
        }

        public static void SaveOptionToArena(string ID, object obj)
        {
            if (!RainMeadow.isArenaMode(out ArenaOnlineGameMode arena))
                return;
            if (!OnlineManager.lobby.isOwner)
                return;
            if (obj is bool c)
            {
                arena.onlineArenaSettingsInterfaceeBool[ID] = c;
            }
            if (obj is int i)
            {
                arena.onlineArenaSettingsInterfaceMultiChoice[ID] = i;
            }
        }

        public static ArenaClientSettings? GetArenaClientSettings(OnlinePlayer? player) =>
            GetDataSettings<ArenaClientSettings>(player);

        public static bool MeadowCosmeticsEnabled() =>
            RainMeadow.isArenaMode(out ArenaOnlineGameMode arena) && arena.enableMeadowCosmetics;

        public static bool ShowSlugSlotsFlair(OnlinePlayer? player) =>
            MeadowCosmeticsEnabled()
            && (GetArenaClientSettings(player)?.gotSlugcat == true
                || SpecialEvents.EventActiveInLobby<SpecialEvents.AprilFools>());

        public static T? GetDataSettings<T>(OnlinePlayer? player) where T : OnlineEntity.EntityData
        {
            if (OnlineManager.lobby == null)
            {
                RainMeadow.Error("Lobby is null!");
                return null;
            }
            if (player == null)
                return null;
            return OnlineManager.lobby.clientSettings.TryGetValue(
                player,
                out ClientSettings settings
            )
                ? settings.GetData<T>()
                : null;
        }

        public static void ParseArenaSetupSaveString(string text, Action<string[]> action)
        {
            if (text == null)
                return;
            string[] array = Regex.Split(text, "<msuA>");
            for (int i = 0; i < array.Length; i++)
                action.Invoke(Regex.Split(array[i], "<msuB>"));
        }

        public static bool CheckSameTeam(OnlinePlayer? A, OnlinePlayer? B)
        {
            if (A is not null && B is not null)
            {
                if (
                    OnlineManager
                        .lobby.clientSettings.TryGetValue(A, out var cA) && cA.TryGetData<ArenaTeamClientSettings>(out var tb1)
                )
                {
                    if (
                        OnlineManager
                            .lobby.clientSettings.TryGetValue(B, out var cB) && cB.TryGetData<ArenaTeamClientSettings>(out var tb2)
                    )
                    {
                        return tb1.team == tb2.team;
                    }
                }
            }
            return false;
        }

        public static bool CheckSameTeam(
            ArenaOnlineGameMode arena,
            OnlinePlayer? A,
            OnlinePlayer? B,
            Creature creature,
            Creature friend)
        {
            if (A is not null && B is not null)
            {
                if (
                    OnlineManager.lobby.clientSettings.TryGetValue(A, out var cA)
                        && cA.TryGetData<ArenaTeamClientSettings>(out var tb1)
                )
                {
                    if (
                        OnlineManager.lobby.clientSettings.TryGetValue(B, out var cB)
                            && cB.TryGetData<ArenaTeamClientSettings>(out var tb2)
                    )
                    {
                        return tb1.team == tb2.team
                            && !arena.friendlyFire
                            && creature.State.alive
                            && friend.State.alive;
                    }
                }
            }
            return false;
        }

        public static int GetReadiedPlayerCount(List<OnlinePlayer> players)
        {
            return players.Count(player => GetArenaClientSettings(player)?.ready ?? false);
        }

        // Adding that function to hook for other mods
        public static Color GetAmoebaColor(OnlinePlayer owner, bool inOtherRipple = false)
        {
            Color rawColor = RainWorld.RippleColor;
            if (RainMeadow.isArenaMode(out _))
            {
                Color? teamColor = null;
                if (
                    TeamBattleMode.IsTeamBattleMode(out TeamBattleMode teamBattle)
                    && OnlineManager.lobby.clientSettings.TryGetValue(owner, out var ownerSettings)
                    && ownerSettings.TryGetData<ArenaTeamClientSettings>(out var tcs)
                    && tcs.team >= 0 && tcs.team < teamBattle.teamColors.Count
                )
                {
                    teamColor = teamBattle.teamColors[tcs.team];
                }

                rawColor = teamColor ?? GetArenaClientSettings(owner)?.slugcatColor ?? RainWorld.RippleColor;
            }
            HSLColor hSLColor = SpecialEvents.EventsActiveInLobby
                ? new HSLColor(Time.time * 0.1f % 1f, 1f, 0.5f)
                : rawColor.ToHSL();
            hSLColor.lightness = inOtherRipple ? RainWorld.RippleGold.ToHSL().lightness / 2 : RainWorld.RippleColor.ToHSL().lightness;
            return hSLColor.rgb;
        }
    }
}
