using Expedition;

namespace RainMeadow
{
    public static class ExpeditionRPC
    {
        [RPCMethod]
        public static void challengeCreaturePinned(int index, OnlineCreature crit)
        {
            if (!(RWCustom.Custom.rainWorld.processManager.currentMainLoop is RainWorldGame)) return;
            if (!(ExpeditionData.challengeList[index] is PinChallenge)) throw new InvalidProgrammerException("not pin challenge");

            var cl = (PinChallenge)ExpeditionData.challengeList[index];
            if (RainMeadow.isExpeditionMode(out var ex))
            {                
                if (!ex.pinChallenge_PinList.Contains(crit))
                {
                    ex.pinChallenge_PinList.Add(crit);
                    cl.current++;
                    cl.UpdateDescription();
                }
            }
        }

        [RPCMethod]
        public static void challengeCreatureKilled(RPCEvent rpc, int index, OnlineCreature crit)
        {
            if (!(RWCustom.Custom.rainWorld.processManager.currentMainLoop is RainWorldGame)) return;
            var challenge = ExpeditionData.challengeList[index];
            if (challenge.completed || challenge.game == null || crit == null) return;

            CreatureTemplate.Type type = crit.abstractCreature.creatureTemplate.type;
            switch (challenge)
            {                
                case HuntChallenge huntChallenge:
                    huntChallenge.current++;
                    RainMeadow.Info("HuntChallenge - Player " + (rpc.from).ToString() + " killed " + crit);
                    huntChallenge.UpdateDescription();
                    if (huntChallenge.current >= huntChallenge.amount)
                    {
                        huntChallenge.CompleteChallenge();
                    }
                    break;

                case GlobalScoreChallenge globalScoreChallenge:
                    if (type != null && ChallengeTools.creatureSpawns[ExpeditionData.slugcatPlayer.value].Find((ChallengeTools.ExpeditionCreature f) => f.creature == type) is ChallengeTools.ExpeditionCreature globalExpeditionCrit)
                    {
                        int points = globalExpeditionCrit.points;
                        globalScoreChallenge.score += points;
                        RainMeadow.Info($"GlobalScoreChallenge - Player {rpc.from} killed {type.value} | + {points.ToString()}");
                    }
                    globalScoreChallenge.UpdateDescription();
                    if (globalScoreChallenge.score >= globalScoreChallenge.target)
                    {
                        globalScoreChallenge.score = globalScoreChallenge.target;
                        globalScoreChallenge.CompleteChallenge();
                    }
                    break;

                case CycleScoreChallenge cycleScoreChallenge:
                    if (type != null && ChallengeTools.creatureSpawns[ExpeditionData.slugcatPlayer.value].Find((ChallengeTools.ExpeditionCreature f) => f.creature == type) is ChallengeTools.ExpeditionCreature cycleExpeditionCrit)
                    {
                        int points = cycleExpeditionCrit.points;
                        cycleScoreChallenge.score += points;
                        RainMeadow.Info($"CycleScoreChallenge - Player {rpc.from } killed {type.value} | + {points.ToString()}");
                    }
                    cycleScoreChallenge.UpdateDescription();
                    if (cycleScoreChallenge.score >= cycleScoreChallenge.target)
                    {
                        cycleScoreChallenge.score = cycleScoreChallenge.target;
                        cycleScoreChallenge.CompleteChallenge();
                    }
                
                break;
            }            
        }

        [RPCMethod]
        public static void completeChallenge(int index)
        {
            if (!(RWCustom.Custom.rainWorld.processManager.currentMainLoop is RainWorldGame)) return;
            ExpeditionData.challengeList[index].CompleteChallenge();
            RainMeadow.Info($"{ExpeditionData.challengeList[index]} index: {index} complete");
        }

        [RPCMethod]
        public static void CycleEnded(bool malnourished, bool fromWarpPoint, string? denPos, string? warpPointTarget, bool[] completed)
        {
            if (!(RWCustom.Custom.rainWorld.processManager.currentMainLoop is RainWorldGame game && game.manager.upcomingProcess is null)) return;

            if (RainMeadow.isExpeditionMode(out var em) && completed is not null && ExpeditionData.challengeList is not null)
            {
                for (int i = 0; i < completed.Length && i < ExpeditionData.challengeList.Count; i++)
                {
                    if (!completed[i]) continue;
                    if (em.isChallengeCompleted is not null && i < em.isChallengeCompleted.Length) em.isChallengeCompleted[i] = true;
                    ExpeditionData.challengeList[i].completed = true;
                }
            }
            StoryRPCs.GoToWinScreen(malnourished, fromWarpPoint, denPos, warpPointTarget);
        }

        [RPCMethod]
        public static void SessionDiet(RPCEvent rpc, bool ateAnything, bool vegetarian, bool carnivorous, bool peaceful)
        {
            if (!RainMeadow.isExpeditionMode(out var em) || !OnlineManager.lobby.isOwner || rpc.from.hasLeft) return;
            var entry = em.sessionRecords.Get(rpc.from);
            entry.ateAnything |= ateAnything;
            entry.vegetarian &= vegetarian;
            entry.carnivorous &= carnivorous;
            entry.peaceful &= peaceful;
        }

        [RPCMethod]
        public static void SessionPearl(RPCEvent rpc, string pearlType)
        {
            if (!RainMeadow.isExpeditionMode(out var em) || !OnlineManager.lobby.isOwner || rpc.from.hasLeft) return;
            if (string.IsNullOrEmpty(pearlType)) return;
            em.sessionRecords.Get(rpc.from).pearls.Add(pearlType);
        }

        [RPCMethod]
        public static void SessionKill(RPCEvent rpc, OnlineEntity.EntityId id, string creatureType, int intData, bool lizard)
        {
            if (!RainMeadow.isExpeditionMode(out var em) || !OnlineManager.lobby.isOwner || rpc.from.hasLeft) return;
            if (id is null || string.IsNullOrEmpty(creatureType)) return;
            em.sessionRecords.Get(rpc.from).kills[id] = new ExpeditionSessionRecords.Kill { creatureType = creatureType, intData = intData, lizard = lizard };
        }

        [RPCMethod]
        public static void SlowTimePerk()
        {
            if (!(RWCustom.Custom.rainWorld.processManager.currentMainLoop is RainWorldGame)) return;

            for (int i = 0; i < ExpeditionGame.unlockTrackers.Count; i++)
            {
                if (ExpeditionGame.unlockTrackers[i] is ExpeditionGame.SlowTimeTracker stt)
                {
                    ((Player)stt.game.Players[0].realizedCreature).mushroomCounter = 100;
                    stt.cooldown = 10;
                }
            }
        }

        [RPCMethod]
        public static void GoToFastTravelScreen()
        {
            if (!(RWCustom.Custom.rainWorld.processManager.currentMainLoop is Menu.SleepAndDeathScreen sleepAndDeathScreen && RWCustom.Custom.rainWorld.processManager.upcomingProcess is null)) return;            
            RWCustom.Custom.rainWorld.processManager.RequestMainProcessSwitch(ProcessManager.ProcessID.FastTravelScreen);
            sleepAndDeathScreen.PlaySound(SoundID.MENU_Passage_Button);
        }
    }
}