using System;
using System.Collections.Generic;
using System.Reflection;

namespace RainMeadow
{
    // welp, this is going to be terrifying
    public class ExpeditionSessionRecords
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
            // if i screwed this up we're toast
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
