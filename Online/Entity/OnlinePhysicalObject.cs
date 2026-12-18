using MoreSlugcats;
using RWCustom;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;
using Watcher;

namespace RainMeadow
{
    public class OnlinePhysicalObject : OnlineEntity
    {
        public class OnlinePhysicalObjectDefinition : EntityDefinition
        {
            [OnlineField]
            protected int apoId;
            [OnlineField]
            protected ushort apoSpawn;
            [OnlineField]
            protected AbstractPhysicalObject.AbstractObjectType apoType;
            [OnlineField]
            protected string extraData;

            public OnlinePhysicalObjectDefinition() { }

            public OnlinePhysicalObjectDefinition(OnlinePhysicalObject onlinePhysicalObject, OnlineResource inResource) : base(onlinePhysicalObject, inResource)
            {
                apoId = onlinePhysicalObject.apo.ID.RandomSeed;
                apoSpawn = (ushort)(onlinePhysicalObject.apo.ID.spawner);
                apoType = onlinePhysicalObject.apo.type;
                //apoPos = onlinePhysicalObject.apo.pos; // omitted since it comes in initialstate

                StoreSerializedObject(onlinePhysicalObject);
            }

            protected void SaveExtras(string extras)
            {
                extraData = extras.Replace("<oA>", "\u0001").Replace("<oB>", "\u0002");
            }

            protected string BuildExtras()
            {
                return extraData.Replace("\u0001", "<oA>").Replace("\u0002", "<oB>");
            }

            protected virtual int ExtrasIndex => 3;

            protected virtual void StoreSerializedObject(OnlinePhysicalObject onlinePhysicalObject)
            {
                var serializedObject = onlinePhysicalObject.apo.ToString();
                RainMeadow.Debug("Data is " + serializedObject);
                int index = 0;
                int count = ExtrasIndex;
                for (int i = 0; i < count; i++) index = serializedObject.IndexOf("<oA>", index + 4); // the first X fields are already saved
                if (index == -1) // no extra data
                {
                    RainMeadow.Debug("no extra");
                    extraData = "";
                }
                else
                {
                    RainMeadow.Debug("extra is  " + serializedObject.Substring(index + 4));
                    SaveExtras(serializedObject.Substring(index + 4));
                }

                RainMeadow.Debug("resulting object would be: " + MakeSerializedObject(new AbstractPhysicalObjectState() { pos = onlinePhysicalObject.apo.pos }));
            }

            protected virtual string MakeSerializedObjectNoExtras(AbstractPhysicalObjectState initialState)
            {
                return string.Format(CultureInfo.InvariantCulture, "{0}<oA>{1}<oA>{2}",
                    new EntityID(apoSpawn == ushort.MaxValue ? -1 : apoSpawn, apoId).ToString(),
                    apoType.ToString(),
                    initialState.pos.SaveToString());
            }

            public virtual string MakeSerializedObject(AbstractPhysicalObjectState initialState)
            {
                if (string.IsNullOrEmpty(extraData))
                {
                    return MakeSerializedObjectNoExtras(initialState);
                }
                else
                {
                    return string.Format(CultureInfo.InvariantCulture, "{0}<oA>{1}", MakeSerializedObjectNoExtras(initialState), BuildExtras());
                }
            }

            public override OnlineEntity MakeEntity(OnlineResource inResource, OnlineEntity.EntityState initialState)
            {
                return new OnlinePhysicalObject(this, inResource, (AbstractPhysicalObjectState)initialState);
            }
        }

        public readonly AbstractPhysicalObject apo;
        public bool realized;
        public bool lenientPos;
        public bool beingMoved;
        public static ConditionalWeakTable<AbstractPhysicalObject, OnlinePhysicalObject> map = new();

        public RoomSession roomSession => this.currentlyJoinedResource as RoomSession; // shorthand

        public static OnlinePhysicalObject RegisterPhysicalObject(AbstractPhysicalObject apo)
        {
            OnlinePhysicalObject newOe = NewFromApo(apo);
            RainMeadow.Debug("Registered new entity - " + newOe.ToString());
            return newOe;
        }

        public static OnlinePhysicalObject NewFromApo(AbstractPhysicalObject apo)
        {
            bool transferable = !RainMeadow.sSpawningAvatar && !RainMeadow.sSpawningNonTransferable;

            EntityId entityId = new OnlineEntity.EntityId(OnlineManager.mePlayer.inLobbyId, EntityId.IdType.apo, apo.ID.number);
            if (OnlineManager.recentEntities.ContainsKey(entityId))
            {
                RainMeadow.Error($"entity with repeated ID: {entityId}");
                var origid = apo.ID;
                var newid = apo.world.game.GetNewID();
                newid.spawner = origid.spawner;
                newid.altSeed = origid.RandomSeed;
                apo.ID = newid;
                entityId = new OnlineEntity.EntityId(OnlineManager.mePlayer.inLobbyId, EntityId.IdType.apo, apo.ID.number);
                RainMeadow.Error($"set as: {entityId}");
            }

            switch (apo)
            {
                case AbstractMeadowCollectible:
                    return new OnlineMeadowCollectible(apo, entityId, OnlineManager.mePlayer, transferable);
                case AbstractCreature ac:
                    return new OnlineCreature(ac, entityId, OnlineManager.mePlayer, transferable);
                case AbstractConsumable acm:
                    if (IsTypeConsumable(apo.type)) return OnlineConsumableFromAcm(acm, entityId, OnlineManager.mePlayer, transferable);
                    else
                    {
                        RainMeadow.Error("object has AbstractConsumable but type is not consumable: " + apo.type);
                        goto default; // screw you, trader-spawned scavengerbomb
                    }
                case AbstractSpear asp:
                    return new OnlineSpear(asp, entityId, OnlineManager.mePlayer, transferable);
                default:
                    return new OnlinePhysicalObject(apo, entityId, OnlineManager.mePlayer, transferable);
                case null:
                    throw new ArgumentNullException(nameof(apo));
            }
        }

        private static bool IsTypeConsumable(AbstractPhysicalObject.AbstractObjectType type)
        {
            if (AbstractConsumable.IsTypeConsumable(type)) return true;

            if (type == AbstractPhysicalObject.AbstractObjectType.SeedCob) return true; // un fucking believable

            return false;
        }

        private static OnlineConsumable OnlineConsumableFromAcm(AbstractConsumable acm, EntityId entityId, OnlinePlayer owner, bool isTransferable)
        {
            switch (acm)
            {
                case BubbleGrass.AbstractBubbleGrass abg:
                    return new OnlineBubbleGrass(abg, entityId, owner, isTransferable);
                case SeedCob.AbstractSeedCob asc:
                    return new OnlineSeedCob(asc, entityId, owner, isTransferable);
                case SporePlant.AbstractSporePlant asp:
                    return new OnlineSporePlant(asp, entityId, owner, isTransferable);
                case PebblesPearl.AbstractPebblesPearl app:
                    return new OnlinePebblesPearl(app, entityId, owner, isTransferable);
                case Pomegranate.AbstractPomegranate ap:
                    return new OnlinePomegranate(ap, entityId, owner, isTransferable);
                default:
                    return new OnlineConsumable(acm, entityId, owner, isTransferable);
                case null:
                    throw new ArgumentNullException(nameof(acm));
            }
        }

        protected virtual AbstractPhysicalObject ApoFromDef(OnlinePhysicalObjectDefinition newObjectEvent, OnlineResource inResource, AbstractPhysicalObjectState initialState)
        {
            World world = inResource is RoomSession rs ? rs.World : inResource is WorldSession ws ? ws.world : throw new InvalidProgrammerException("not room nor world");

            string serializedObject = newObjectEvent.MakeSerializedObject(initialState);
            RainMeadow.Debug("serializedObject: " + serializedObject);
            var apo = SaveState.AbstractPhysicalObjectFromString(world, serializedObject);
            apo.pos = initialState.pos; // game's really bad at parsing this huh specially arena or gates
            EntityID id = world.game.GetNewID();
            id.altSeed = apo.ID.RandomSeed;
            apo.ID = id;
            return apo;
        }

        public OnlinePhysicalObject(AbstractPhysicalObject apo, EntityId id, OnlinePlayer owner, bool isTransferable) : base(id, owner, isTransferable)
        {
            this.apo = apo;
            realized = apo.realizedObject != null;
            map.Add(apo, this);
        }

        static public bool creatingRemoteObject { get; private set; } = false;
        public OnlinePhysicalObject(OnlinePhysicalObjectDefinition entityDefinition, OnlineResource inResource, AbstractPhysicalObjectState initialState) : base(entityDefinition, inResource, initialState)
        {
            bool oldCreatingRemoteObject = creatingRemoteObject;
            creatingRemoteObject = true;
            try
            {
                this.apo = ApoFromDef(entityDefinition, inResource, initialState);
            }
            catch (Exception except)
            {
                creatingRemoteObject = oldCreatingRemoteObject;
                throw;
            }
            creatingRemoteObject = oldCreatingRemoteObject;


            realized = initialState.realized;
            map.Add(apo, this);
        }

        public override EntityDefinition MakeDefinition(OnlineResource onlineResource)
        {
            return new OnlinePhysicalObjectDefinition(this, onlineResource);
        }

        public override void NewOwner(OnlinePlayer newOwner)
        {
            base.NewOwner(newOwner);
            if (newOwner.isMe)
            {

                if (realized && apo.realizedObject is null && apo.destroyOnAbstraction)
                {
                    realized = false;
                    apo.Destroy();
                }
                else
                {
                    realized = apo.realizedObject != null; // owner is responsible for upkeeping this
                }
            }
        }

        public override void ReadState(EntityState entityState, OnlineResource inResource)
        {
            AllMoving(true);
            base.ReadState(entityState, inResource);
            AllMoving(false);
        }

        protected override EntityState MakeState(uint tick, OnlineResource inResource)
        {
            return new AbstractPhysicalObjectState(this, inResource, tick);
        }

        public void AllMoving(bool set)
        {
            var all = apo.GetAllConnectedObjects();
            for (int i = 0; i < all.Count; i++)
            {
                var otherapo = all[i];
                if (otherapo != null && map.TryGetValue(otherapo, out var otheropo))
                {
                    otheropo.beingMoved = set;
                }
            }
        }

        protected override void JoinImpl(OnlineResource inResource, EntityState initialState)
        {
            // on joinimpl we've just read initialstate as well so some stuff is already set
            var poState = initialState as AbstractPhysicalObjectState;
            var topos = poState.pos;

            RainMeadow.Debug($"{this} joining {inResource} at {poState.pos}");
            try
            {
                beingMoved = true;
                if (inResource is WorldSession ws)
                {
                    RainMeadow.Debug($"world join");
                    apo.world = ws.world;
                    apo.pos = poState.pos;
                    ws.world.GetAbstractRoom(topos)?.AddEntity(apo);
                    if (poState.inDen) ws.world.GetAbstractRoom(topos)?.MoveEntityToDen(apo);
                    apo.InDen = poState.inDen;
                }
                else if (inResource is RoomSession newRoom)
                {
                    RainMeadow.Debug($"room join");
                    RainMeadow.Debug($"topos Tile defined? {topos.TileDefined}");
                    RainMeadow.Debug($"topos Node defined? {topos.NodeDefined}");

                    if (!newRoom.absroom.entities.Contains(apo) )newRoom.absroom.AddEntity(apo);

                    if (!poState.inDen && apo.pos.room != -1) // inden entities are basically abstracted so not added to the room
                                                              // room == -1 signals swallowed item which shouldn't be in room
                    {
                        if (newRoom.absroom.realizedRoom is not Room room || (apo is AbstractCreature ac && !ac.AllowedToExistInRoom(room)))
                        {
                            RainMeadow.Debug($"early creature");
                            apo.MoveOnly(topos);
                            if (apo.realizedObject is PhysicalObject po)
                            {
                                // this line might be problematic because room.cleanout calls apo.Destroy
                                // need a better way to guarantee a realized thing isn't added in 2 different rooms
                                po.slatedForDeletetion = true; // if it ends up in a room somehow (dragged by other?), duplicates = bad
                                po.RemoveFromRoom();
                            }
                            if (apo.realizedObject is Creature c)
                            {
                                c.RemoveFromShortcuts();
                            }
                            apo.Abstractize(topos);
                        }
                        else // creature allowed or notcreature
                        {
                            if (topos.TileDefined)
                            {
                                apo.MoveOnly(topos);
                                bool addToRoom = newRoom.absroom.realizedRoom.shortCutsReady && (apo.realizedObject is null || !room.updateList.Contains(apo.realizedObject));
                                if (apo.realizedObject is Creature crit)
                                {
                                    if (crit.inShortcut && crit.RemoveFromShortcuts())
                                    {
                                        // carried creatures have no vessel of their own, so nothing else takes them out of the shortcut
                                        foreach (var carried in apo.GetAllConnectedObjects())
                                        {
                                            if (carried.realizedObject is Creature carriedCrit) carriedCrit.inShortcut = false;
                                        }
                                    }
                                    addToRoom = addToRoom && crit.abstractCreature.AllowedToExistInRoom(room);
                                }

                                if (addToRoom)
                                {
                                    RainMeadow.Debug($"spawning in room");
                                    apo.RealizeInRoom(); // placesinroom
                                }
                                else
                                {
                                    RainMeadow.Debug($"early entity"); // room loading will place it
                                }

                            }
                            else
                            {
                                RainMeadow.Debug("node defined");
                                apo.MoveOnly(topos);

                                bool inshortcuts = false;
                                if (apo.realizedObject is Creature c)
                                {
                                    inshortcuts = c.inShortcut;
                                }

                                if (!inshortcuts && apo is AbstractCreature ac2) // Creature.ChangeRoom didn't run, so we do it manually
                                {
                                    RainMeadow.Debug("creature moved");
                                    ac2.realizedCreature?.RemoveFromShortcuts(); // just to make sure
                                    if (ac2.realizedCreature == null || !ac2.realizedCreature.inShortcut)
                                    {
                                        RainMeadow.Debug($"spawning in shortcuts");
                                        ac2.Realize();
                                        if (ac2.world.GetAbstractRoom(topos).realizedRoom?.shortcuts?.Length > 0)
                                        {
                                            ac2.world.game.shortcuts.CreatureEnterFromAbstractRoom(ac2.realizedCreature, ac2.world.GetAbstractRoom(topos), topos.abstractNode);
                                        }
                                        else
                                        {

                                            // noop, shortcut length / realized room is null
                                        }

                                    }
                                    else
                                    {
                                        RainMeadow.Debug($"supposedly already spawning in shortcuts");
                                        RainMeadow.Debug("found in shortcuts? " + (ac2.realizedCreature != null && apo.world.game.shortcuts.betweenRoomsWaitingLobby.Any(v => v.creature.abstractCreature.GetAllConnectedObjects().Any(o => o.realizedObject == ac2.realizedCreature))));
                                    }
                                }
                                else
                                {
                                    RainMeadow.Debug($"regular item, spawning off-room");
                                    apo.Realize();
                                    // and lets leave it at that, some creature will connect to it and drag it in-room
                                }
                            }
                        }
                    } // inDen
                    // else not needed

                    if (apo.pos.room == -1)
                    {
                        // shouldn't happen, swallowed item leaves room
                        // might happen for a few frames during leave transac though?
                        RainMeadow.Error($"{this} in {newRoom} has room -1 assigned!");
                    }
                }
                beingMoved = false;
            }
            catch (Exception e)
            {
                RainMeadow.Error(e);
                beingMoved = false;
                //throw;
            }
        }

        public void RemoveEntityFromRoom(bool onlineaware = true)
        {
            RainMeadow.Debug("Removing entity from room: " + this);
            if (apo.realizedObject is PhysicalObject po)
            {
                if (po.room is Room room)
                {
                    room.RemoveObject(po);
                    room.CleanOutObjectNotInThisRoom(po);
                }
                if (po is Creature c && c.inShortcut && apo.Room is not null)
                {
                    RainMeadow.Debug("removing from shortcuts");
                    c.RemoveFromShortcuts(apo.Room);
                }
            }

            if (onlineaware)
            {
                bool wasmoved = beingMoved;
                beingMoved = true;
                apo.Room?.RemoveEntity(apo);
                beingMoved = wasmoved;
            }
            else
            {
                apo.Room?.entities?.Remove(apo);
                apo.Room?.entitiesInDens?.Remove(apo);
                if (apo is AbstractCreature) apo.Room?.creatures?.Remove((AbstractCreature)apo);
            }
        }

        public void RemoveEntityFromGame(bool onlineaware = true)
        {
            RainMeadow.Debug("Removing entity from game: " + this);
            if (apo.stuckObjects != null)
            {
                foreach (var stick in apo.stuckObjects.FindAll(x => x is not null))
                {
                    if (stick.A.realizedObject is Weapon weapon)
                    {
                        weapon.ChangeMode(Weapon.Mode.Free);
                    }
                }
            }

            if (apo.realizedObject is PhysicalObject po)
            {
                // Release removes the grasp from grabbedBy list, so we can't directly enumerate the list
                foreach (Creature.Grasp grabbedBy in po.grabbedBy.ToList())
                {
                    grabbedBy.Release();
                }

                if (po is Creature creature)
                {
                    if (creature.grasps != null)
                    {
                        foreach (Creature.Grasp grabbing in creature.grasps.Where(x => x is not null).ToList())
                        {
                            grabbing.Release();
                        }
                    }
                }

                if (po is Player player)
                {
                    if (player.slugOnBack != null)
                    {
                        player.slugOnBack.DropSlug();
                    }

                    if (player.onBack != null)
                    {
                        player.onBack.slugOnBack.DropSlug();
                    }

                    if (player.spearOnBack != null)
                    {
                        if (player.spearOnBack.HasASpear)
                        {
                            player.spearOnBack.DropSpear();
                        }
                    }
                }
            }
            apo.LoseAllStuckObjects();
            RemoveEntityFromRoom(onlineaware);
        }

        protected override void LeaveImpl(OnlineResource inResource)
        {
            RainMeadow.Debug($"{this} leaving {inResource}");
            try
            {
                AllMoving(true);
                if (primaryResource == null) // gone
                {
                    RemoveEntityFromGame(true);
                }
                if (inResource is RoomSession rs)
                {
                    if (!apo.slatedForDeletion) RemoveEntityFromRoom(true);
                }
                AllMoving(false);
            }
            catch (Exception e)
            {
                RainMeadow.Error(e);
                apo.realizedObject?.RemoveFromRoom();
                (apo.realizedObject as Creature)?.RemoveFromShortcuts();
                apo.world.GetAbstractRoom(apo.pos)?.RemoveEntity(apo);
                AllMoving(false);
                //throw;
            }
        }

        public override void Deregister()
        {
            base.Deregister();
            RainMeadow.Debug("Removing entity from OnlinePhysicalObject.map: " + this);
            map.Remove(apo);
            foreach (var item in apo.stuckObjects)
            {
                AbstractObjStickRepr.map.Remove(item);
            }
        }

        public override void ResolveRequest(GenericResult requestResult)
        {
            base.ResolveRequest(requestResult);
            if (requestResult is GenericResult.Ok)
            {
                if (apo.InDen && !apo.pos.NodeDefined)  // was stomach object
                {
                    apo.InDen = false;
                    apo.Room.AddEntity(apo);
                    if (apo.Room.realizedRoom is not null)
                        apo.RealizeInRoom();
                }
            }
            if (requestResult is GenericResult.Error && apo.realizedObject is not null)
            {
                for (int i = apo.realizedObject.grabbedBy.Count - 1; i >= 0; i--)
                {
                    Creature.Grasp grasp = apo.realizedObject.grabbedBy[i];

                    if (grasp.grabber.IsLocal())
                        grasp.grabber.ReleaseGrasp(grasp.graspUsed);
                }
            }
        }

        public override string ToString()
        {
            return $"{apo?.type} {base.ToString()}";
        }



        public class OnlineCollisionResult : Serializer.ICustomSerializable
        {
            public OnlineEntity.EntityId obj;
            public BodyChunkRef? chunk;
            public AppendageRef? onAppendagePos;

            public bool hitSomething;

            public Vector2 collisionPoint;

            public OnlineCollisionResult() {}
            public OnlineCollisionResult(OnlineEntity.EntityId obj, BodyChunkRef? chunk, AppendageRef onAppendagePos, bool hitSomething, Vector2 collisionPoint)
            {
                this.obj = obj;
                this.chunk = chunk;
                this.hitSomething = hitSomething;
                this.onAppendagePos = onAppendagePos;
                this.collisionPoint = collisionPoint;
            }

            void Serializer.ICustomSerializable.CustomSerialize(Serializer serializer) {
                serializer.Serialize(ref obj);
                serializer.SerializeNullable(ref chunk);
                serializer.SerializeNullable(ref onAppendagePos);
                serializer.Serialize(ref hitSomething);
                serializer.Serialize(ref collisionPoint);
            }
            public void BuildCollisionResult(out SharedPhysics.CollisionResult? result) {
                result = null;
                OnlinePhysicalObject? collision_obj = this.obj.FindEntity() as OnlinePhysicalObject;
                if (collision_obj == null) {
                    RainMeadow.Error("Invalid collision result");
                    return;
                }

                if (collision_obj.apo.realizedObject == null) {
                    RainMeadow.Error("Object not realized");
                    return;
                }

                result = new SharedPhysics.CollisionResult(collision_obj.apo.realizedObject,
                    chunk?.ToBodyChunk(),
                    onAppendagePos?.GetAppendagePos(collision_obj.apo.realizedObject), hitSomething, collisionPoint);
            }
        }

        public bool ArtiParryRPCExcept => this.apo.realizedObject is ScavengerBomb; // to be hooked by other mods
        [RPCMethod]
        public void WeaponHitSomething(RealizedWeaponState statewhenhit, OnlineCollisionResult hit)
        {
            if (this.IsLocked("parry")) return;
            if (this.apo?.realizedObject is Weapon weapon)
            {
                statewhenhit.ReadTo(this);
                hit.BuildCollisionResult(out SharedPhysics.CollisionResult? result);
                if (result.HasValue)
                {
                    if (ModManager.MSC
                        && result.Value.obj is Player player
                        && player.SlugCatClass == MoreSlugcatsEnums.SlugcatStatsName.Artificer
                        && RainMeadow.IsArtiInLenientParryFrames(player)
                        && !ArtiParryRPCExcept)
                    {
                        // Anti Arti parry bypass (with state lag weapon could bypass the parry range)
                        RainMeadow.Debug($"ARTI PARRY (almost bypassed by RPC) !! {player.abstractCreature.GetOnlineCreature()}, {this}, {owner}, Frame {Mathf.RoundToInt(RainMeadow.ARTI_PARRY_MAX_COOLDOWN - player.pyroParryCooldown + 1)}");
                        weapon.ChangeMode(Weapon.Mode.Free);
                        weapon.firstChunk.vel = Custom.DegToVec(Custom.AimFromOneVectorToAnother(player.mainBodyChunk.pos, weapon.firstChunk.pos)) * 20f;
                        weapon.SetRandomSpin();

                        RainMeadow.PlayArtiParryCustomSound(weapon);
                        
                        RealizedWeaponState? realizedWeaponState = RainMeadow.GetAppropriateWeaponState(this);
                        if (realizedWeaponState is null)
                        {
                            RainMeadow.Error($"Failed to create the appropriate weapon state for obj {this}");
                            return;
                        }
                        Lock("parry", owner.InvokeRPC(RPCs.Weapon_CreatureDeflect, this, realizedWeaponState, true, false));
                        
                        foreach (OnlinePlayer otherplayer in roomSession?.participants ?? [])
                        {
                            if (otherplayer is not null && otherplayer != owner && !otherplayer.isMe)
                            {
                                otherplayer.InvokeRPC(RPCs.Weapon_CreatureDeflect, this, realizedWeaponState, true, false);
                            }
                        }
                        return;
                    }

                    weapon.HitSomething(result.Value, true);
                }
            }
        }

        [RPCMethod]
        public void HitByExplosion(float hitfac)
        {
            apo.realizedObject?.HitByExplosion(hitfac, null, 0);
        }

        [RPCMethod]
        public void Trigger()
        {
            if (apo.realizedObject is null) return;
            switch (apo.realizedObject)
            {
                case FirecrackerPlant bomb:
                    bomb.Ignite(); return;
                case Snail o:
                    o.Click(); return;
                case VultureGrub o:
                    o.InitiateSignal(); return;
                default:
                    RainMeadow.Error($"unknown trigger {this}"); return;
            }
        }

        [RPCMethod]
        public void Tossed(RPCEvent rpc, OnlineCreature? thrower)
        {
            if (apo.realizedObject is null) return;
            var tossedBy = thrower?.abstractCreature.realizedCreature ?? null;
            switch(apo.realizedObject)
            {
                case JellyFish o:
                    o.Tossed(tossedBy); return;
                case FireEgg o:
                    o.Tossed(tossedBy); return;
            }
        }

        [RPCMethod]
        public void Explode(RPCEvent rpc, Vector2 pos)
        {
            if (apo.realizedObject is null) return;
            if (rpc.from != owner && rpc.from != roomSession?.owner) return;
            apo.realizedObject.bodyChunks[0].pos = pos;
            switch (apo.realizedObject)
            {
                case ScavengerBomb bomb:
                    bomb.Explode(null); return;
                case MoreSlugcats.SingularityBomb bomb:
                    bomb.Explode(); return;
                case ExplosiveSpear spear:
                    spear.Explode(); return;
                case FlareBomb bomb:
                    bomb.StartBurn(); return;
                case FirecrackerPlant bomb:
                    bomb.Explode(); return;
                case PuffBall bomb:
                    bomb.Explode(); return;
                case MoreSlugcats.FireEgg bomb:
                    bomb.Explode(); return;
                case MoreSlugcats.EnergyCell bomb:
                    bomb.Explode(); return;
                case Player arti:
                    arti.PyroDeath(); return;
                default:
                    RainMeadow.Error($"unknown explode {this}"); return;
            }
        }
        [RPCMethod]
        public void GrubResultSync(byte result)
        {
            if (apo.realizedObject is null || apo.realizedObject is not VultureGrub grub) return;
            if (result == 1)
            {
                grub.callingMode = 1;
                if (grub.graphicsModule != null) (grub.graphicsModule as VultureGrubGraphics).blinking = 220;
                grub.vultureCalled = true;
            }
        }
        [RPCMethod]
        public void HazerSpraySync(bool spraying, float inkLeft)
        {
            if (apo.realizedObject is null || apo.realizedObject is not Hazer hazer) return;
            hazer.spraying = spraying;
            if (spraying) hazer.hasSprayed = true;
            hazer.inkLeft = Mathf.Clamp01(inkLeft);
        }

        [RPCMethod (security = RPCSecurity.Owner)]
        public void RecieveHelp()
        {
            if (apo.realizedObject is null || apo.realizedObject is not ICallForHelp realized) return;
            realized.RecieveHelp();
        }

        [RPCMethod (security = RPCSecurity.InResource)]
        public void Demask(Vector2 violenceDir)
        {
            if (apo.realizedObject is null || apo.realizedObject is not Vulture vulture || vulture.IsMiros) return;
            vulture.DropMask(violenceDir);
        }
    }
}
