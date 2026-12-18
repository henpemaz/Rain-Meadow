using RWCustom;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using UnityEngine;

namespace RainMeadow
{
    public class OnlineCreature : OnlinePhysicalObject
    {
        [OmitFields("apoType")]
        public class OnlineCreatureDefinition : OnlinePhysicalObjectDefinition
        {
            [OnlineField]
            private CreatureTemplate.Type creatureType;
            [OnlineField]
            public bool isAvatar;
            public OnlineCreatureDefinition() { }

            public OnlineCreatureDefinition(OnlineCreature onlineCreature, OnlineResource inResource) : base(onlineCreature, inResource)
            {
                this.creatureType = onlineCreature.creature.creatureTemplate.type;
                isAvatar = onlineCreature.isAvatar;
            }

            protected void CreatureSaveExtras(string extras)
            {
                extraData = extras.Replace("<cA>", "\u0001").Replace("<cB>", "\u0002").Replace("<cC>", "\u0003");
            }

            protected string CreatureBuildExtras()
            {
                return extraData.Replace("\u0001", "<cA>").Replace("\u0002", "<cB>").Replace("\u0003", "<cC>");
            }

            protected override int ExtrasIndex => 3;

            protected override void StoreSerializedObject(OnlinePhysicalObject onlinePhysicalObject)
            {
                var onlineCreature = (OnlineCreature)onlinePhysicalObject;

                var serializedObject = onlineCreature.abstractCreature.world.singleRoomWorld
                    ? SaveState.AbstractCreatureToStringSingleRoomWorld(onlineCreature.abstractCreature)
                    : SaveState.AbstractCreatureToStringStoryWorld(onlineCreature.abstractCreature);
                RainMeadow.Debug("Data is " + serializedObject);
                int index = 0;
                int count = ExtrasIndex;
                for (int i = 0; i < count; i++) index = serializedObject.IndexOf("<cA>", index + 4); // the first X fields are already saved
                if (index == -1) // no extra data
                {
                    RainMeadow.Debug("no extra");
                    extraData = "";
                }
                else
                {
                    RainMeadow.Debug("extra is  " + serializedObject.Substring(index + 4));
                    CreatureSaveExtras(serializedObject.Substring(index + 4));
                }

                this.creatureType = onlineCreature.creature.creatureTemplate.type; // we sneak this in here since this is called from apodef ctor before our own ctor
                RainMeadow.Debug("resulting object would be: " + MakeSerializedObject(new AbstractPhysicalObjectState() { pos = onlinePhysicalObject.apo.pos }));
            }

            public override string MakeSerializedObject(AbstractPhysicalObjectState initialState)
            {
                if (string.IsNullOrEmpty(extraData))
                {
                    return MakeSerializedObjectNoExtras(initialState);
                }
                else
                {
                    return string.Format(CultureInfo.InvariantCulture, "{0}{1}", MakeSerializedObjectNoExtras(initialState), CreatureBuildExtras());  // MakeSerializedObjectNoExtras already appends a `<cA>`
                }
            }

            protected override string MakeSerializedObjectNoExtras(AbstractPhysicalObjectState initialState)
            {
                return string.Format(CultureInfo.InvariantCulture, "{0}<cA>{1}<cA>{2}.{3}<cA>",  // trailing `<cA>` expected by game code
                    creatureType.ToString(),
                    new EntityID(apoSpawn == ushort.MaxValue ? -1 : apoSpawn, apoId).ToString(),
                    initialState.pos.ResolveRoomName(), // this uses story index, doesn't work in arena but we use pos directly anyways
                    initialState.pos.abstractNode
                    );
            }

            public override OnlineEntity MakeEntity(OnlineResource inResource, OnlineEntity.EntityState initialState)
            {
                return new OnlineCreature(this, inResource, (AbstractCreatureState)initialState);
            }
        }

        public static readonly ConditionalWeakTable<AbstractCreature, OnlinePlayer> avatarOwners = new();
        public bool enteringShortCut;
        public bool isAvatar { get; private set; }
        public AbstractCreature creature => apo as AbstractCreature;
        public Creature realizedCreature => apo.realizedObject as Creature;
        public AbstractCreature abstractCreature => apo as AbstractCreature;

        public OnlineCreature(AbstractCreature ac, EntityId id, OnlinePlayer owner, bool isTransferable) : base(ac, id, owner, isTransferable)
        {
            if (RainMeadow.sSpawningAvatar) isAvatar = true;
            if (isAvatar) { avatarOwners.Remove(abstractCreature); avatarOwners.Add(abstractCreature, owner); }
        }

        public OnlineCreature(OnlineCreatureDefinition onlineCreatureDefinition, OnlineResource inResource, AbstractCreatureState initialState) : base(onlineCreatureDefinition, inResource, initialState)
        {
            isAvatar = onlineCreatureDefinition.isAvatar;
            if (isAvatar) { avatarOwners.Remove(abstractCreature); avatarOwners.Add(abstractCreature, owner); }
        }

        public override EntityDefinition MakeDefinition(OnlineResource onlineResource)
        {
            return new OnlineCreatureDefinition(this, onlineResource);
        }

        public static AbstractCreature AbstractCreatureFromString(World world, string creatureString, WorldCoordinate pos)
        {
            // copy-paste-addapt from vanilla
            // vanilla has annoyiances with 1. non-unique roomnames such as gates
            // 2. arena room names being completelly unsupported
            // completely ignore pos in the string, it's the initialstates anyways
            // and parsing room names doesn't work in arena, stick with indexes
            string[] array = Regex.Split(creatureString, "<cA>");
            CreatureTemplate.Type type = new CreatureTemplate.Type(array[0], false);
            if (type.Index == -1)
            {
                RainMeadow.Debug("Unknown creature: " + array[0] + " creature not spawning");
                return null;
            }
            string[] array2 = array[2].Split('.');
            EntityID id = EntityID.FromString(array[1]);
            AbstractCreature abstractCreature = new AbstractCreature(world, StaticWorld.GetCreatureTemplate(type), null, pos, id);

            foreach (var item in abstractCreature.stuckObjects.ToArray()) // Some (dropbug) creatures spawn with random items attached
            {
                item.Deactivate();
            }

            abstractCreature.state.LoadFromString(Regex.Split(array[3], "<cB>"));
            abstractCreature.setCustomFlags();
            return abstractCreature;
        }

        protected override AbstractPhysicalObject ApoFromDef(OnlinePhysicalObjectDefinition newObjectEvent, OnlineResource inResource, AbstractPhysicalObjectState initialState)
        {
            World world = inResource is RoomSession rs ? rs.World : inResource is WorldSession ws ? ws.world : throw new InvalidProgrammerException("not room nor world");
            EntityID id = world.game.GetNewID();

            string serializedObject = newObjectEvent.MakeSerializedObject(initialState);
            RainMeadow.Debug("serializedObject: " + serializedObject);
            var apo = AbstractCreatureFromString(world, serializedObject, initialState.pos);
            id.altSeed = apo.ID.RandomSeed;
            apo.ID = id;
            apo.pos = initialState.pos;
            return apo;
        }

        public override void Deregister()
        {
            base.Deregister();
            if (apo.realizedObject is Creature critter && critter.grasps != null)
            {
                foreach (var item in critter.grasps)
                {
                    if (item != null)
                    {
                        GraspRef.map.Remove(item);
                    }
                }
            }
        }

        protected override EntityState MakeState(uint tick, OnlineResource inResource)
        {
            return new AbstractCreatureState(this, inResource, tick);
        }

        [RPCMethod(security = RPCSecurity.Owner)]
        public void ConsumedByWormGrass(int roomIndex)
        {
            if (!isMine && isAvatar && apo.realizedObject is Player { slatedForDeletetion: false } player
                && player.room?.abstractRoom.index == roomIndex)
            {
                player.Destroy();
            }
        }

        public void RPCCreatureViolence(OnlinePhysicalObject onlineVillain, int? hitchunkIndex, PhysicalObject.Appendage.Pos hitappendage, Vector2? directionandmomentum, Creature.DamageType type, float damage, float stunbonus)
        {
            byte chunkIndex = (byte)(hitchunkIndex ?? 255);
            RunRPC(this.CreatureViolence, onlineVillain, chunkIndex, hitappendage == null ? null : new AppendageRef(hitappendage), directionandmomentum, type, damage, stunbonus);
        }

        [RPCMethod]
        public void CreatureViolence(OnlinePhysicalObject? onlineVillain, byte victimChunkIndex, AppendageRef? victimAppendageRef, Vector2? directionAndMomentum, Creature.DamageType damageType, float damage, float stunBonus)
        {
            if (!isMine || isPending) throw new InvalidOperationException("not owner"); // causes sender to retry
            var creature = (this.apo.realizedObject as Creature);
            if (creature == null)
            {
                RainMeadow.Error("realized creature not found for: " + this);
                return;
            }
            var victimAppendage = victimAppendageRef?.GetAppendagePos(creature);

            RainMeadow.Debug($"{this} hit for {damage}");
            if (creature.State is HealthState hs1) RainMeadow.Debug($"health was {hs1.health}");
            BodyChunk? hitChunk = victimChunkIndex < 255 ? creature.bodyChunks[victimChunkIndex] : null;
            creature.Violence(onlineVillain?.apo.realizedObject.firstChunk, directionAndMomentum, hitChunk, victimAppendage, damageType, damage, stunBonus);
            if (creature.State is HealthState hs2) RainMeadow.Debug($"health became {hs2.health}");

            if (RainMeadow.isArenaMode(out var arenaOnline)
                && ModManager.MSC
                && creature is Player victim
                && onlineVillain?.apo.realizedObject is Player gourmand
                && gourmand.SlugCatClass == MoreSlugcats.MoreSlugcatsEnums.SlugcatStatsName.Gourmand
                && damageType == Creature.DamageType.Blunt)
            {
                bool heavyStun = false;
                if (!arenaOnline.gourmLethalRoll && stunBonus == RainMeadow.GourmandRollStunNerf) // means it comes from a roll
                {
                    // Extra knockback
                    heavyStun = true;
                    victim.mainBodyChunk.vel.y += UnityEngine.Random.Range(15f, 22.5f);
                    victim.mainBodyChunk.vel.x *= UnityEngine.Random.Range(1.2f, 1.4f);
                }
                else if (!arenaOnline.gourmLethalImpact && stunBonus != 120f) // exactly 120f means it's from an unnerfed roll, else it comes from impact
                {
                    // Extra knockback
                    heavyStun = true;
                    victim.mainBodyChunk.vel *= UnityEngine.Random.Range(1.2f, 1.4f);
                }

                if (heavyStun)
                {
                    // forces heavy stun
                    PhysicalObject[] victimItems = victim.grasps?.Where(x => x?.grabbed is not null).Select(x => x.grabbed).ToArray() ?? [];
                    victim.LoseAllGrasps();
                    for (int i = 0; i < victimItems.Length; i++)
                    {
                        victimItems[i].firstChunk.vel.x += victim.mainBodyChunk.vel.x / UnityEngine.Random.Range(2f, 3f);
                        victimItems[i].firstChunk.vel.y += victim.mainBodyChunk.vel.y / UnityEngine.Random.Range(2f, 3f);
                    }
                }
            }
        }


        [RPCMethod]
        public void HopOnBack(RPCEvent rpc, OnlineCreature uppyWanter)
        {
            if (rpc.from != uppyWanter.owner) throw new InvalidOperationException("your not the owner of this slugcat");
            if (!isMine || isPending) throw new InvalidOperationException("not owner"); // causes sender to retry
            if (this.abstractCreature.realizedCreature is Player realizedPlayer)
            {
                if (realizedPlayer.slugOnBack is null) return;
                if (uppyWanter.abstractCreature.realizedCreature is Player realizedUppyWanter)
                {
                    if (realizedPlayer == realizedUppyWanter) return;
                    if (!realizedPlayer.Consious) return;
                    if (realizedPlayer.abstractCreature.GetAllConnectedObjects().Contains(realizedUppyWanter.abstractCreature)) return;
                    if (!realizedPlayer.slugOnBack.HasASlug)
                    {
                        realizedPlayer.slugOnBack.SlugToBack(realizedUppyWanter);
                    }
                }
            }
        }


        [RPCMethod]
        public void HopOffBack(RPCEvent rpc, OnlineCreature uppyNotWanter)
        {
            if (rpc.from != uppyNotWanter.owner) throw new InvalidOperationException("your not the owner of this slugcat");
            if (!isMine || isPending) throw new InvalidOperationException("not owner"); // causes sender to retry
            if (this.abstractCreature.realizedCreature is Player realizedPlayer)
            {
                if (realizedPlayer.slugOnBack is null) return;
                if (uppyNotWanter.abstractCreature.realizedCreature is Player realizedUppyWanter)
                {
                    if (realizedPlayer.slugOnBack.slugcat == realizedUppyWanter)
                    {
                        realizedPlayer.slugOnBack.DropSlug();
                    }
                }
            }
        }


        [RPCMethod(runDeferred = true)] // deferred because NPCTransportationDestination needed
        public void SuckedIntoShortCut(IntVector2 entrancePos, bool carriedByOther, bool sucked_in_by_remote)
        {
            RainMeadow.Debug(this);
            enteringShortCut = !sucked_in_by_remote;
            var creature = (apo.realizedObject as Creature);
            if (creature != null && creature.room != null)
            {
                try
                {
                    if (sucked_in_by_remote)
                    {
                        creature.SuckedIntoShortCut(entrancePos, carriedByOther);
                        return;
                    }

                    var room = creature.room;
                    creature.SuckedIntoShortCut(entrancePos, carriedByOther);
                    if (creature.graphicsModule != null)
                    {
                        Vector2 vector = room.MiddleOfTile(entrancePos) + Custom.IntVector2ToVector2(room.ShorcutEntranceHoleDirection(entrancePos)) * -5f;
                        creature.graphicsModule.SuckedIntoShortCut(vector);
                    }

                    // required since noramally objects are removed "imediatelly after"
                    // switching camera into a room with an object with obj.room = null crashes
                    List<AbstractPhysicalObject> allConnectedObjects = this.abstractCreature.GetAllConnectedObjects();
                    for (int i = 0; i < allConnectedObjects.Count; i++)
                    {
                        AbstractPhysicalObject obj = allConnectedObjects[i];
                        if (obj.realizedObject != null)
                        {
                            if (obj.realizedObject is Creature)
                            {
                                (obj.realizedObject as Creature).inShortcut = true;
                            }
                            room.RemoveObject(obj.realizedObject);
                            room.CleanOutObjectNotInThisRoom(obj.realizedObject); // very important
                        }
                    }
                }
                catch (Exception)
                {
                    enteringShortCut = false;
                    throw;
                }
            }
            enteringShortCut = false;
        }

        [RPCMethod(runDeferred = true)]
        public void SpitOutOfShortCut(IntVector2 pos, RoomSession newRoom, bool spitOutAllSticks)
        {
            RainMeadow.Debug(this);
            if (this.roomSession?.absroom?.realizedRoom is null) {
                RainMeadow.Error($"{this} is trying to enter abstracted room.");
                apo.Abstractize(apo.pos);
                return;
            }

            if (!this.abstractCreature.AllowedToExistInRoom(this.roomSession.absroom.realizedRoom)) {
                RainMeadow.Error($"{this} is to early to spit out of shortcut.");
                return;
            }
            
            if (this.realizedCreature is null) {
                this.creature.Realize();
            }

            var realcreature = this.realizedCreature!;
            if (abstractCreature.Room != newRoom.absroom) {
                RainMeadow.Error($"{this} tried to spit out of a shortcut in a room it wasn't in.");
                if (realcreature.room != null) {
                    realcreature.room.RemoveObject(realcreature);
                }
                AllMoving(true);
                apo.Move(new WorldCoordinate(newRoom.absroom.index, pos.x, pos.y, -1));
                AllMoving(false);
            }

            realcreature.RemoveFromShortcuts();
            realcreature.SpitOutOfShortCut(pos, roomSession.absroom.realizedRoom, spitOutAllSticks);
        }

        [RPCMethod]
        public void TookFlight(AbstractRoomNode.Type type, WorldCoordinate start, WorldCoordinate dest)
        {
            RainMeadow.Debug(this);
            if (realizedCreature is not null && realizedCreature.room is Room room)
            {
                try
                {
                    enteringShortCut = true;
                    var handler = room.game.shortcuts;
                    handler.CreatureTakeFlight(realizedCreature, type, start, dest);

                    // copied from SuckedIntoShortCut, do we need this?
                    foreach (var apo in creature.GetAllConnectedObjects())
                    {
                        if (apo.realizedObject is not null)
                        {
                            room.RemoveObject(apo.realizedObject);
                            room.CleanOutObjectNotInThisRoom(apo.realizedObject); // very important
                        }
                    }
                }
                catch
                {
                    enteringShortCut = false;
                    throw;
                }
            }
            enteringShortCut = false;
        }
        public override string ToString()
        {
            return $"{abstractCreature.creatureTemplate.type} {base.ToString()}";
        }
    }
}
