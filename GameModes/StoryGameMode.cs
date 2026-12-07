using Menu;
using MoreSlugcats;
using RainMeadow.Arena.ArenaOnlineGameModes.TeamBattle;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RainMeadow
{
    public class StoryGameMode : OnlineGameMode
    {
        // these are synced by StoryLobbyData
        public bool isInGame = false;
        public bool changedRegions = false;
        public bool readyForWin = false;
        public enum ReadyForTransition : byte
        {
            Closed,
            MeetRequirement,
            Opening,
            Crossed,
        }
        public ReadyForTransition readyForTransition = ReadyForTransition.Closed;
        public bool friendlyFire = false;
        public bool individualFood = false;
        public int myFood = -1;
        public bool myMalnourished;
        public bool myLastMalnourished;
        public SlugcatStats? myCycleStats;
        public SlugcatStats.Name MyFoodSlugcat => avatarSettings[0].playingAs;
        public string? defaultDenPos;
        public string? region = null;
        public SlugcatStats.Name currentCampaign;
        public SlugcatStats.Name preferredSlug;
        public bool requireCampaignSlugcat;
        public string? saveStateString;
        public bool lastWarpIsEcho = false;

        // TODO: split these out for other gamemodes to reuse (see Story/StoryMenuHelpers for methods)
        public Dictionary<string, bool> storyBoolRemixSettings;
        public Dictionary<string, float> storyFloatRemixSettings;
        public Dictionary<string, int> storyIntRemixSettings;

        public SlugcatCustomization[] avatarSettings;
        public int avatarCount { get; set; } = 1;

        public StoryClientSettingsData storyClientData;
        public Watcher.WarpPoint.WarpPointData? myLastWarp = null; //yeah watcher gonna watch
        public string? myLastDenPos = null;
        // Set when ForceSaveNewDenLocation relocates us (echo / warp save). Without this
        // it lands after and puts the stale den straight back over the one the echo just set. STOP DOING THAT
        public bool denForcedThisCycle = false;
        // Just used to manage watcher crap when invoking RainWorldGame_ForceSaveNewDenLocation
        public bool applyingRemoteDenLocation = false;
        public bool hasSheltered = false;
        public float rippleLevel;
        public float minimumRippleLevel;
        public float maximumRippleLevel;
        public List<int> spinningTopEncounters = new();
        public uint campaignGeneration = 0;
        public string? appliedSaveStateString = null;

        public Dictionary<int, Vector2> hostRippleRaiser = new();

        public List<OnlineEntity.EntityId> pups;

        public StoryLobbyData.MenuSaveStateState? menuSaveState;
        public SlugcatSelectMenu.SaveGameData? menuSaveGameData;
        public bool needMenuSaveUpdate = false;
        public bool shouldMineForSaveData;


        public bool itemSteal = RainMeadow.rainMeadowOptions.StoryItemSteal.Value;

        public void Sanitize()
        {
            hasSheltered = false;
            isInGame = false;
            changedRegions = false;
            readyForWin = false;
            readyForTransition = ReadyForTransition.Closed;
            defaultDenPos = null;
            myLastWarp = null;
            myLastDenPos = null;
            denForcedThisCycle = false;
            lastWarpIsEcho = false;
            region = null;
            saveStateString = null;
            pups = new();
            storyClientData?.Sanitize();
            rippleLevel = 0.0f;
            minimumRippleLevel = 0.0f;
            maximumRippleLevel = 0.0f;
            spinningTopEncounters = new();
            appliedSaveStateString = null;
            myFood = -1;
            myMalnourished = false;
            myLastMalnourished = false;
            myCycleStats = null;
            hostRippleRaiser = new();
            this.ResetOverWorld();

        }

        public bool canJoinGame => isInGame && !changedRegions && readyForTransition == ReadyForTransition.Closed && !readyForWin;

        public bool LocalWinMalnourished(RainWorldGame game, bool fallback)
        {
            bool foundPlayer = false;
            foreach (var ac in game.Players)
            {
                if (ac?.realizedCreature is Player p && !p.dead && p.room != null)
                {
                    foundPlayer = true;
                    if (p.FoodInRoom(p.room, false) < p.slugcatStats.foodToHibernate) return true;
                }
            }
            return !foundPlayer && fallback;
        }

        public bool IsLocalStarving(Room room)
        {
            if (!individualFood || room.game.session is not StoryGameSession session) return false;
            bool malnourished = session.saveState.malnourished;
            foreach (var ac in room.game.Players)
            {
                if (ac?.realizedCreature is Player p && !p.dead && !p.playerState.permaDead && ac.Room == room.abstractRoom)
                {
                    if (p.FoodInRoom(room, false) < (malnourished ? p.slugcatStats.maxFood : 1)) return true;
                }
            }
            return false;
        }

        public bool AnyClientStarving()
        {
            if (!individualFood) return false;
            return lobby.clientSettings.Values.Where(cs => cs.inGame).Select(cs => cs.GetData<StoryClientSettingsData>()).Any(scs => scs.starving && !scs.isDead);
        }

        public bool saveToDisk = false;

        public StoryGameMode(Lobby lobby) : base(lobby)
        {
            avatarSettings = new SlugcatCustomization[4];
            for (int i = 0; i < avatarSettings.Length; i++)
            {
                avatarSettings[i] = new SlugcatCustomization() { nickname = OnlineManager.mePlayer.id.name };
            }
        }

        public override ProcessManager.ProcessID MenuProcessId()
        {
            return RainMeadow.Ext_ProcessID.StoryMenu;
        }

        public HashSet<PlacedObject.Type> disallowedPlacedObjects = new()
        {
            //PlacedObject.Type.SporePlant,  // crashes the game, ask Turtle (UPDATE: probably doesn't anymore)
            // PlacedObject.Type.HangingPearls,  // duplicates and needs to be synced, ask choc
            //DLCSharedEnums.PlacedObjectType.Stowaway, // No longer causes visual glitches but still needs some work, excluding for now
            Watcher.WatcherEnums.PlacedObjectType.CosmeticRipple, //visual glitches and does not really hurt to exclude
        };

        public override bool AllowedInMode(PlacedObject item)
        {
            if (disallowedPlacedObjects.Contains(item.type)) return false;
            if (item.type == PlacedObject.Type.StuckDaddy /*|| item.type == DLCSharedEnums.PlacedObjectType.Stowaway*/)
            {
                return OnlineManager.lobby.isOwner;
            }
            return true;  // base.AllowedInMode(item) || playerGrabbableItems.Contains(item.type) || creatureRelatedItems.Contains(item.type);
        }

        public override bool ShouldLoadCreatures(RainWorldGame game, WorldSession worldSession)
        {
            if (OnlineManager.mePlayer.isActuallySpectating)
            {
                return false;
            }

            return worldSession.owner == null || worldSession.isOwner;
        }

        public override bool ShouldSpawnRoomItems(RainWorldGame game, RoomSession roomSession)
        {

            if (OnlineManager.mePlayer.isActuallySpectating)
            {
                return false;
            }

            return roomSession.owner == null || roomSession.isOwner;
            // todo if two join at once, this first check is faulty
        }

        public HashSet<AbstractPhysicalObject.AbstractObjectType> unsyncedAbstractObjectTypes = new()
        {
            AbstractPhysicalObject.AbstractObjectType.VoidSpawn,
            AbstractPhysicalObject.AbstractObjectType.BlinkingFlower,
            AbstractPhysicalObject.AbstractObjectType.AttachedBee,
            MoreSlugcatsEnums.AbstractObjectType.Bullet, // Too many spawned objects
            Watcher.WatcherEnums.AbstractObjectType.RippleSpawn, //Causes issues, plus its per player thing
        };

        public override bool ShouldSyncAPOInWorld(WorldSession ws, AbstractPhysicalObject apo)
        {
            if (unsyncedAbstractObjectTypes.Contains(apo.type)) return false;
            return true;
        }

        public override bool ShouldSyncAPOInRoom(RoomSession rs, AbstractPhysicalObject apo)
        {
            if (unsyncedAbstractObjectTypes.Contains(apo.type)) return false;
            if (apo.type == AbstractPhysicalObject.AbstractObjectType.SSOracleSwarmer) return false;
            return true;
        }

        public override bool ShouldRegisterAPO(OnlineResource resource, AbstractPhysicalObject apo)
        {
            if (unsyncedAbstractObjectTypes.Contains(apo.type)) return false;
            if (apo.type == Watcher.WatcherEnums.AbstractObjectType.Prince) return false;
            return true;
        }

        public override SlugcatStats.Name GetStorySessionPlayer(RainWorldGame self)
        {
            return currentCampaign;
        }

        public override SlugcatStats.Name LoadWorldAs(RainWorldGame game)
        {
            return currentCampaign;
        }
        public override SlugcatStats.Timeline LoadWorldIn(RainWorldGame? game)
        {
            //fasttravelscreen -> null rainworldGame
            return game?.GetStorySession.saveState.currentTimelinePosition ?? SlugcatStats.SlugcatToTimeline(currentCampaign);
        }

        public override bool ShouldSpawnFly(FliesWorldAI self, int spawnRoom)
        {
            if (OnlineManager.mePlayer.isActuallySpectating)
            {
                return false;
            }
            return true;
        }

        public override bool PlayerCanOwnResource(OnlinePlayer from, OnlineResource onlineResource)
        {
            if (onlineResource is OverworldSession || onlineResource is WorldSession)
            {
                return lobby.owner == from;
            }
            return true;
        }

        public override void AddClientData()
        {
            storyClientData = clientSettings.AddData(new StoryClientSettingsData());
        }

        private string? gateRoom;
        public override void LobbyTick(uint tick)
        {
            base.LobbyTick(tick);

            // could switch this based on rules? any vs all
            storyClientData.isDead = avatars.All(a => a.abstractCreature.state is PlayerState state && (state.dead || state.permaDead));
            if (RWCustom.Custom.rainWorld.processManager.currentMainLoop is RainWorldGame { session: StoryGameSession storySession })
            {
                storyClientData.malnourished = storySession.saveState.malnourished;
            }

            if (lobby.isOwner && lobby.clientSettings.Values.Where(cs => cs.inGame) is var inGameClients && inGameClients.Any())
            {
                var inGameClientsData = inGameClients.Select(cs => cs.GetData<StoryClientSettingsData>());
                var inGameAvatarOPOs = inGameClients.SelectMany(cs => cs.avatars.Select(id => id.FindEntity(true))).OfType<OnlinePhysicalObject>();

                if (!readyForWin && inGameClientsData.Any(scs => scs.readyForWin) && inGameClientsData.All(scs => scs.readyForWin || scs.isDead))
                {
                    RainMeadow.Debug("ready for win!");
                    readyForWin = true;
                }

                if (readyForTransition == ReadyForTransition.MeetRequirement)
                {
                    gateRoom = null;
                    if (inGameClientsData.All(scs => scs.readyForTransition))
                    {
                        // make sure they're at the same region gate
                        var rooms = inGameAvatarOPOs.Select(opo => opo.apo.pos.room);
                        if (rooms.Distinct().Count() == 1)
                        {
                            RainWorld.roomIndexToName.TryGetValue(rooms.First(), out gateRoom);
                            RainMeadow.Debug($"ready for gate {gateRoom}!");
                            readyForTransition = ReadyForTransition.Opening;
                        }
                    }
                }
                else if (readyForTransition == ReadyForTransition.Crossed)
                {
                    // wait for all players to pass through OR leave the gate room
                    if (inGameClientsData.All(scs => !scs.readyForTransition)
                        || (gateRoom is not null && !inGameAvatarOPOs.Select(opo => opo.apo.Room?.name).Contains(gateRoom))  // HACK: AllPlayersThroughToOtherSide may not get called if warp, which softlocks gates
                        )
                    {
                        RainMeadow.Debug($"all through gate {gateRoom}!");
                        readyForTransition = ReadyForTransition.Closed;
                    }
                }
            }
        }

        public override void NewResourceOwner(OnlineResource resource, OnlinePlayer? oldOwner, OnlinePlayer? newOwner)
        {
            if (resource is Lobby)
            {
                if (OnlineManager.instance.manager.currentMainLoop is RainWorldGame)
                {
                    OnlineManager.instance.manager.RequestMainProcessSwitch(RainMeadow.Ext_ProcessID.StoryMenu);
                }
                if (!lobby.isOwner) shouldMineForSaveData = true;
            }

            if (lobby.isOwner)
            {
                needMenuSaveUpdate = true; // reload menu with local save
            }
        }

        public override void ResourceAvailable(OnlineResource onlineResource)
        {
            base.ResourceAvailable(onlineResource);
            if (onlineResource is Lobby lobby)
            {
                lobby.AddData(new StoryLobbyData());
            }
        }

        public override void ResourceActive(OnlineResource onlineResource)
        {
            base.ResourceActive(onlineResource);
        }

        public override AbstractCreature SpawnAvatar(RainWorldGame self, WorldCoordinate location)
        {
            RainMeadow.Debug(self.StoryPlayerCount);
            AbstractCreature MainAvatar = null!;
            AbstractCreature abstractCreature;

            for (int i = 0; i < self.StoryPlayerCount; i++)
            {
                abstractCreature = new AbstractCreature(self.world, StaticWorld.GetCreatureTemplate("Slugcat"), null, location, new EntityID(-1, i));
                abstractCreature.state = new PlayerState(abstractCreature, i, avatarSettings[i].playingAs, false) { isPup = avatarSettings[i].fakePup };
                self.world.GetAbstractRoom(abstractCreature.pos.room).AddEntity(abstractCreature);
                self.session.AddPlayer(abstractCreature);

                if (i == 0)
                {
                    MainAvatar = abstractCreature;
                }
            }


            if (MainAvatar is null) throw new InvalidProgrammerException("MainAvatar is null somehow");
            return MainAvatar;
            return null;
        }

        public override void ConfigureAvatar(OnlineCreature onlineCreature)
        {
            int avatarsettings_index = 0;
            if (onlineCreature.abstractCreature.state is PlayerState playerState)
            {
                avatarsettings_index = playerState.playerNumber;
            }
            else RainMeadow.Error("No Player State for playerNumber?");

            onlineCreature.AddData(avatarSettings[avatarsettings_index]);
            avatarSettings[avatarsettings_index].overlaySkin = AvatarData.ConfigureOverlay(onlineCreature);
        }

        public override void Customize(Creature creature, OnlineCreature oc)
        {
            if (oc.TryGetData<SlugcatCustomization>(out var data))
            {
                RainMeadow.Debug(oc);
                RainMeadow.creatureCustomizations.GetValue(creature, (c) => data);
            }
        }

        public override void PreGameStart()
        {
            base.PreGameStart();
            changedRegions = false;
            hasSheltered = false;
            readyForWin = false;
            readyForTransition = ReadyForTransition.Closed;
            storyClientData.Sanitize();
        }

        public override void PostGameStart(RainWorldGame game)
        {
            base.PostGameStart(game);
        }

        public override void GameShutDown(RainWorldGame game)
        {
            base.GameShutDown(game);
        }
    }

}
