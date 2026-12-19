using System;
using System.Collections.Generic;
using System.Reflection;

namespace RainMeadow
{
    // welp, this is going to be terrifying
    public class StorySessionRecords
    {
        public struct Kill
        {
            public string creatureType;
            public int intData;
            public bool lizard;
        }

        public class Entry
        {
            public bool ateAnything;
            public bool vegetarian = true;
            public bool carnivorous = true;
            public bool peaceful = true;
            public HashSet<string> pearls = new();
            public Dictionary<OnlineEntity.EntityId, Kill> kills = new();
            public int[]? feast;
        }

        // copy the playersession record so we can merge and pray nothing breaks
        private static readonly MethodInfo memberwiseClone = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic)!;

        private readonly Dictionary<OnlinePlayer, Entry> entries = new();
        public readonly HashSet<OnlineEntity.EntityId> hostKills = new();

        public Entry Get(OnlinePlayer player)
        {
            if (!entries.TryGetValue(player, out var entry))
            {
                entry = new Entry();
                entries[player] = entry;
            }
            return entry;
        }

        public void Remove(OnlinePlayer player)
        {
            entries.Remove(player);
        }

        public void Clear()
        {
            entries.Clear();
            hostKills.Clear();
        }

        public static int[]? GetFeast(RainWorldGame game)
        {
            if (!ModManager.MSC || game.session is not StoryGameSession session) return null;
            if (game.StoryCharacter != MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName.Gourmand) return null;
            var tracker = session.saveState?.deathPersistentSaveData?.winState?.GetTracker(MoreSlugcats.MoreSlugcatsEnums.EndgameID.Gourmand, true);
            return (tracker as WinState.GourFeastTracker)?.currentCycleProgress;
        }

        public static void FillFeast(int[] target, int[] source)
        {
            for (int i = 0; i < target.Length && i < source.Length; i++)
            {
                if (target[i] <= 0 && source[i] > 0) target[i] = source[i];
            }
        }

        public static bool FeastHasNew(int[] feast, int[]? known)
        {
            if (known is null) return true;
            for (int i = 0; i < feast.Length; i++)
            {
                if (feast[i] > 0 && (i >= known.Length || known[i] <= 0)) return true;
            }
            return false;
        }

        public void FillFeastFromEntries(int[] target)
        {
            foreach (var entry in entries.Values)
            {
                if (entry.feast is not null) FillFeast(target, entry.feast);
            }
        }


        // if i screwed this up, we're cooked
        public PlayerSessionRecord[]? BuildMerged(PlayerSessionRecord[] original)
        {
            if (entries.Count == 0) return null;

            int index = -1;
            for (int i = 0; i < original.Length; i++)
            {
                if (original[i] != null)
                {
                    index = i;
                    break;
                }
            }
            if (index < 0) return null;

            var source = original[index];
            var copy = (PlayerSessionRecord)memberwiseClone.Invoke(source, null);
            copy.kills = new List<PlayerSessionRecord.KillRecord>(source.kills);
            copy.pearlsFound = new List<DataPearl.AbstractDataPearl.DataPearlType>(source.pearlsFound);

            var seen = new HashSet<OnlineEntity.EntityId>();
            foreach (var entry in entries.Values)
            {
                copy.ateAnything |= entry.ateAnything;
                copy.vegetarian &= entry.vegetarian;
                copy.carnivorous &= entry.carnivorous;
                copy.peaceful &= entry.peaceful;

                foreach (var pearl in entry.pearls)
                {
                    if (!ExtEnumBase.TryParse(typeof(DataPearl.AbstractDataPearl.DataPearlType), pearl, false, out var parsed)) continue;
                    var pearlType = (DataPearl.AbstractDataPearl.DataPearlType)parsed;
                    if (!copy.pearlsFound.Contains(pearlType)) copy.pearlsFound.Add(pearlType);
                }

                foreach (var pair in entry.kills)
                {
                    if (hostKills.Contains(pair.Key)) continue;
                    if (!seen.Add(pair.Key)) continue;
                    if (!ExtEnumBase.TryParse(typeof(CreatureTemplate.Type), pair.Value.creatureType, false, out var parsedType)) continue;

                    EntityID hostId = new EntityID(-1, pair.Key.id);
                    if (pair.Key.FindEntity(true) is OnlineCreature oc && oc.abstractCreature is AbstractCreature ac)
                    {
                        hostId = ac.ID;
                        if (HostHasKill(original, hostId)) continue;
                    }

                    var symbol = new IconSymbol.IconSymbolData((CreatureTemplate.Type)parsedType, AbstractPhysicalObject.AbstractObjectType.Creature, pair.Value.intData);
                    copy.kills.Add(new PlayerSessionRecord.KillRecord(symbol, hostId, pair.Value.lizard));
                }
            }

            var merged = (PlayerSessionRecord[])original.Clone();
            merged[index] = copy;
            return merged;
        }

        // story/expedition both need passage syncing, expedition requires it tbh, save state is horrible i hate this
        public static void ApplyHostWinState(WinState local, string hostString)
        {
            var host = new WinState();
            host.FromString(hostString);

            var seen = new HashSet<string>();
            foreach (var hostTracker in new List<WinState.EndgameTracker>(host.endgameTrackers))
            {
                if (hostTracker is null) continue;
                seen.Add(hostTracker.ID.value);
                var localTracker = local.GetTracker(hostTracker.ID, true);
                if (localTracker is null) continue;
                CopyTracker(hostTracker, localTracker);
            }

            foreach (var localTracker in new List<WinState.EndgameTracker>(local.endgameTrackers))
            {
                if (localTracker is null || seen.Contains(localTracker.ID.value)) continue;
                var fresh = WinState.CreateAndAddTracker(localTracker.ID, null);
                if (fresh is null) continue;
                CopyTracker(fresh, localTracker);
            }
        }

        // 
        private static void CopyTracker(WinState.EndgameTracker source, WinState.EndgameTracker target)
        {
            switch (source)
            {
                case WinState.IntegerTracker sourceInt when target is WinState.IntegerTracker targetInt:
                    targetInt.progress = sourceInt.progress;
                    break;
                case WinState.FloatTracker sourceFloat when target is WinState.FloatTracker targetFloat:
                    targetFloat.progress = sourceFloat.progress;
                    break;
                case WinState.BoolArrayTracker sourceBools when target is WinState.BoolArrayTracker targetBools:
                    if (sourceBools.progress is null || targetBools.progress is null) return;
                    Array.Copy(sourceBools.progress, targetBools.progress, Math.Min(sourceBools.progress.Length, targetBools.progress.Length));
                    break;
                case WinState.ListTracker sourceList when target is WinState.ListTracker targetList:
                    targetList.myList = new List<int>(sourceList.myList ?? new List<int>());
                    break;
                case WinState.GourFeastTracker sourceFeast when target is WinState.GourFeastTracker targetFeast:
                    if (sourceFeast.progress is null || targetFeast.progress is null) return;
                    Array.Copy(sourceFeast.progress, targetFeast.progress, Math.Min(sourceFeast.progress.Length, targetFeast.progress.Length));
                    if (sourceFeast.currentCycleProgress is null || targetFeast.currentCycleProgress is null) break;
                    Array.Copy(sourceFeast.currentCycleProgress, targetFeast.currentCycleProgress, Math.Min(sourceFeast.currentCycleProgress.Length, targetFeast.currentCycleProgress.Length));
                    break;
                default:
                    return;
            }
            target.consumed = source.consumed;
        }

        private static bool HostHasKill(PlayerSessionRecord[] records, EntityID id)
        {
            for (int i = 0; i < records.Length; i++)
            {
                var record = records[i];
                if (record == null) continue;
                for (int k = 0; k < record.kills.Count; k++)
                {
                    if (record.kills[k].ID == id) return true;
                }
            }
            return false;
        }
    }
}
