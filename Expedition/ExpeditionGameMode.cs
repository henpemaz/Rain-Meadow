using Expedition;
using System.Collections.Generic;
using UnityEngine;

namespace RainMeadow
{
    public class ExpeditionGameMode : StoryGameMode
    {
        public List<string> activeUnlocks;
        public List<string> challengeListStrings;
        public List<ChallengeState> currentChallengeList;

        public int slugcatCampaingSelected;
        public bool needSlugUpdate = false;
        public bool hasSaveState;

        public List<OnlineCreature> challengeKills;

        public int challengeIndex; // hack - see ExpeditionHooks GetChallengeIndex
        public bool[] isChallengeCompleted;
        public bool needUpdateChallenge;

        public List<OnlineCreature> pinChallenge_PinList;
        public int earnedPassages;
        public bool needUpdateeChallengePreview;
        public string activeMission;
        public Dictionary<SlugcatStats.Name, List<Challenge>> allChallengeList;
        public bool firstsetup;

        // SOMEBODY SEND HELP WHAT ARE WE DOING!
        public ExpeditionSessionRecords sessionRecords = new();
        private float nextSessionSync;
        private bool sentAteAnything;
        private bool sentVegetarian = true;
        private bool sentCarnivorous = true;
        private bool sentPeaceful = true;
        private readonly HashSet<string> sentPearls = new();

        public ExpeditionGameMode(Lobby lobby) : base(lobby) { }

        public override void LobbyTick(uint tick)
        {
            base.LobbyTick(tick);
            if (lobby.isOwner) return;

            float now = Time.realtimeSinceStartup;
            if (now < nextSessionSync) return;
            nextSessionSync = now + 1f;
            SyncSessionRecords();
        }

        // we need to get the clients to see our stuff
        private void SyncSessionRecords()
        {
            if (!(RWCustom.Custom.rainWorld.processManager.currentMainLoop is RainWorldGame game) || game.manager.upcomingProcess != null) return;
            if (game.session is not StoryGameSession session || session.playerSessionRecords == null) return;
            if (lobby.owner is not OnlinePlayer owner) return;

            bool ateAnything = false;
            bool vegetarian = true;
            bool carnivorous = true;
            bool peaceful = true;
            var records = session.playerSessionRecords;
            for (int i = 0; i < records.Length; i++)
            {
                var record = records[i];
                if (record == null) continue;
                ateAnything |= record.ateAnything;
                vegetarian &= record.vegetarian;
                carnivorous &= record.carnivorous;
                peaceful &= record.peaceful;

                for (int j = 0; j < record.pearlsFound.Count; j++)
                {
                    string pearl = record.pearlsFound[j].value;
                    if (sentPearls.Add(pearl)) owner.InvokeRPC(ExpeditionRPC.SessionPearl, pearl);
                }
            }

            if (ateAnything != sentAteAnything || vegetarian != sentVegetarian || carnivorous != sentCarnivorous || peaceful != sentPeaceful)
            {
                sentAteAnything = ateAnything;
                sentVegetarian = vegetarian;
                sentCarnivorous = carnivorous;
                sentPeaceful = peaceful;
                owner.InvokeRPC(ExpeditionRPC.SessionDiet, ateAnything, vegetarian, carnivorous, peaceful);
            }
        }

        public void SendSessionKill(PlayerSessionRecord.KillRecord kill, OnlineEntity.EntityId victimId)
        {
            if (lobby.owner is not OnlinePlayer owner) return;
            owner.InvokeRPC(ExpeditionRPC.SessionKill, victimId, kill.symbolData.critType.value, kill.symbolData.intData, kill.lizard);
        }

        public override void PlayerLeftLobby(OnlinePlayer player)
        {
            base.PlayerLeftLobby(player);
            sessionRecords.Remove(player);
        }

        public override void GameShutDown(RainWorldGame game)
        {
            base.GameShutDown(game);
            sessionRecords.Clear();
            sentAteAnything = false;
            sentVegetarian = true;
            sentCarnivorous = true;
            sentPeaceful = true;
            sentPearls.Clear();
        }

        public override ProcessManager.ProcessID MenuProcessId()
        {
            return RainMeadow.Ext_ProcessID.ExpeditionMenu;
        }

        public override void NewResourceOwner(OnlineResource resource, OnlinePlayer? oldOwner, OnlinePlayer? newOwner)
        {
            if (resource is Lobby)
            {
                if (OnlineManager.instance.manager.currentMainLoop is RainWorldGame)
                {
                    OnlineManager.instance.manager.RequestMainProcessSwitch(RainMeadow.Ext_ProcessID.ExpeditionMenu);
                }
            }

            if (lobby.isOwner)
            {
                needMenuSaveUpdate = true;
                needSlugUpdate = true;
                if (allChallengeList != null)
                {
                    ExpeditionData.allChallengeLists = allChallengeList;
                    allChallengeList = null;
                }
            }
        }

        public override void ResourceAvailable(OnlineResource onlineResource)
        {
            RainMeadow.Debug(onlineResource);
            if (onlineResource is Lobby lobby)
            {
                lobby.AddData(new ExpeditionLobbyData());
            }
        }
    }
}
