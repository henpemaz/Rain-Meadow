using System;
using System.Linq;
using Watcher;

namespace RainMeadow
{
    public class AbstractPhysicalObjectState : OnlineEntity.EntityState
    {
        [OnlineField(group = "realized")]
        public WorldCoordinate pos;
        [OnlineField]
        public bool inDen;
        [OnlineField(nullable = true)]
        public Generics.DynamicOrderedStates<AbstractObjStickRepr> sticks;
        [OnlineField]
        public bool realized;
        [OnlineField(group = "realized", nullable = true, polymorphic = true)]
        public RealizedPhysicalObjectState realizedObjectState;
        [OnlineField(group = "abstract")]
        public bool destroyOnAbstraction;

        public AbstractPhysicalObjectState() : base() { }
        public AbstractPhysicalObjectState(OnlinePhysicalObject onlineEntity, OnlineResource inResource, uint ts) : base(onlineEntity, inResource, ts)
        {
            var realizedState = inResource is RoomSession;
            if (realizedState && onlineEntity.isMine && onlineEntity.apo.realizedObject != null && !onlineEntity.realized) { RainMeadow.Error($"have realized object, but entity not marked as realized??: {onlineEntity} in resource {inResource}"); }
            if (realizedState && onlineEntity.isMine && !onlineEntity.realized)
            {
                RainMeadow.Trace($"asked for realized state, not realized: {onlineEntity} in resource {inResource}");
                realizedState = false;
            }
            if (realizedState && onlineEntity.apo.realizedObject == null)
            {
                RainMeadow.Error($"asked for realized state, not realized: {onlineEntity} in resource {inResource}");
                realizedState = false;
            }
            RainMeadow.Trace($"{onlineEntity} sending realized state? {realizedState} entity realized ? {onlineEntity.realized}");

            this.pos = onlineEntity.apo.pos;
            this.inDen = onlineEntity.apo.InDen;
            this.sticks = new(onlineEntity.apo.stuckObjects.Where(s => s.A == onlineEntity.apo).Select(s => AbstractObjStickRepr.map.GetValue(s, AbstractObjStickRepr.FromStick)).Where(s => s != null).ToList());
            this.realized = onlineEntity.realized; // now now, oe.realized means its realized in the owners world
                                                   // not necessarily whether we're getting a real state or not
            this.destroyOnAbstraction = onlineEntity.apo.destroyOnAbstraction;
            if (realizedState) this.realizedObjectState = GetRealizedState(onlineEntity);
        }

        protected virtual RealizedPhysicalObjectState GetRealizedState(OnlinePhysicalObject onlineObject)
        {
            if (onlineObject.apo.realizedObject == null) throw new InvalidOperationException("not realized");
            if (onlineObject.apo.realizedObject is VoidSpawn) return new RealizedRippleSpawnState(onlineObject);
            if (onlineObject.apo.realizedObject is Oracle oracle)
            {
                if (oracle.oracleBehavior is SLOracleBehavior)
                {
                    return new RealizedSLOracleState(onlineObject);
                }
                return new RealizedOracleState(onlineObject);
            }
            if (onlineObject.apo.realizedObject is PrinceBulb) return new RealizedPrinceBulbState(onlineObject);
            if (onlineObject.apo.realizedObject is JokeRifle) return new JokeRifleState(onlineObject);
            if (onlineObject.apo.realizedObject is MoreSlugcats.EnergyCell) return new RealizedEnergyCellState(onlineObject);
            if (onlineObject.apo.realizedObject is SLOracleSwarmer) return new RealizedSLOracleSwarmerState(onlineObject);
            if (onlineObject.apo.realizedObject is OracleSwarmer) return new RealizedOracleSwarmerState(onlineObject);
            if (onlineObject.apo.realizedObject is Watcher.BoxWorm.Larva) return new RealizedFireSpriteLarva(onlineObject);
            if (onlineObject.apo.realizedObject is Spear) return new RealizedSpearState(onlineObject);
            if (onlineObject.apo.realizedObject is ScavengerBomb) return new RealizedScavengerBombState(onlineObject);
            if (onlineObject.apo.realizedObject is MoreSlugcats.SingularityBomb) return new RealizedSingularityBombState(onlineObject);
            if (onlineObject.apo.realizedObject is SporePlant) return new RealizedSporePlantState(onlineObject);
            if (onlineObject.apo.realizedObject is SlimeMold) return new RealizedSlimeMoldState(onlineObject);
            if (onlineObject.apo.realizedObject is VultureGrub) return new RealizedVultureGrubState(onlineObject);
            if (onlineObject.apo.realizedObject is Hazer) return new RealizedHazerState(onlineObject);
            if (onlineObject.apo.realizedObject is DangleFruit) return new RealizedDangleFruitState(onlineObject);
            if (onlineObject.apo.realizedObject is Weapon) return new RealizedWeaponState(onlineObject); // Order matters here. If your item inherits from another class, that parent class should be lower

            return new RealizedPhysicalObjectState(onlineObject);
        }

        public override void ReadTo(OnlineEntity onlineEntity)
        {
            base.ReadTo(onlineEntity);

            var onlineObject = onlineEntity as OnlinePhysicalObject;
            var apo = onlineObject.apo;
            RainMeadow.Trace($"{onlineEntity} received realized state? {realizedObjectState != null} entity realized?{onlineObject.realized}");

            var wasPos = apo.pos;
            try
            {
                if (inDen != apo.InDen)
                {
                    if (inDen)
                    {
                        RainMeadow.Debug("moving to den: " + onlineObject);
                        if (!apo.pos.NodeDefined && apo.world.game.session is StoryGameSession storyGameSession)
                        {
                            storyGameSession.RemovePersistentTracker(apo);
                        }
                        apo.IsEnteringDen(pos);
                    }
                    else
                    {
                        RainMeadow.Debug("moving out of den: " + onlineObject);
                        if (!apo.pos.NodeDefined && apo.world.game.session is StoryGameSession storyGameSession
                            && ModManager.MMF && MoreSlugcats.MMF.cfgKeyItemTracking.Value && AbstractPhysicalObject.UsesAPersistantTracker(apo))
                        {
                            storyGameSession.AddNewPersistentTracker(apo, apo.world);
                            /* remix key item tracking TODO: get player that puked this up
                            if (apo.Room.NOTRACKERS)
                            {
                                apo.tracker.lastSeenRegion = lastGoodTrackerSpawnRegion;
                                apo.tracker.lastSeenRoom = lastGoodTrackerSpawnRoom;
                                apo.tracker.ChangeDesiredSpawnLocation(lastGoodTrackerSpawnCoord);
                            }
                            */
                        }
                        apo.IsExitingDen();
                    }
                }
                bool wasbeingmoved = onlineObject.beingMoved;
                onlineObject.beingMoved = true;
                if (wasPos.room != apo.pos.room)
                {
                    if (apo.realizedObject != null && apo.realizedObject.room != null)
                    {
                        apo.realizedObject.room.RemoveObject(apo.realizedObject);
                    }
                }
                // check THE DESTINATION. The room we're told to move to isn't in this
                // world when the sender has moved to another region and we haven' followed them
                // This significantly helps Watcher warping which used to cause Null keys on MoveOnly
                if (apo.world.IsRoomInRegion(pos.room)) apo.MoveOnly(pos);
                onlineObject.beingMoved = false;
                onlineObject.apo.pos = pos; // pos isn't updated if compareDisregardingTile, but please, do
            }
            catch (Exception e)
            {
                RainMeadow.Error($"{onlineEntity} failed to move from {wasPos} to {pos}, hard-setting position: " + e);
                if (apo.world.IsRoomInRegion(apo.pos.room)) apo.world.GetAbstractRoom(apo.pos).RemoveEntity(apo);
                apo.pos = pos;
                if (apo.world.IsRoomInRegion(pos.room)) apo.world.GetAbstractRoom(pos).AddEntity(apo);
                //throw;
            }


            // sticks
            bool[] found = new bool[apo.stuckObjects.Count];
            RainMeadow.Trace($"incoming sticks for {onlineEntity}: " + sticks.list.Count);
            for (int i = 0; i < sticks.list.Count; i++)
            {
                var stick = sticks.list[i];
                var a = onlineObject;
                var b = stick.b;
                if (a == null || b == null) continue;
                var foundat = apo.stuckObjects.FindIndex(s => stick.StickEquals(s, a, b));
                if (foundat == -1)
                {
                    RainMeadow.Trace("incoming stick not found: " + stick);
                    stick.MakeStick(onlineObject.apo);
                }
                else
                {
                    RainMeadow.Trace("incoming stick found: " + stick + " at index " + foundat);
                    found[foundat] = true;
                }
            }
            for (int i = found.Length - 1; i >= 0; i--)
            {
                if (!found[i] && apo.stuckObjects[i].A == apo)
                {
                    RainMeadow.Trace("releasing stick because not found at index " + i);
                    AbstractObjStickRepr.map.GetValue(apo.stuckObjects[i], AbstractObjStickRepr.FromStick)?.Release(apo.stuckObjects[i]);
                }
            }

            apo.destroyOnAbstraction = destroyOnAbstraction;
            onlineObject.realized = this.realized;
            if (onlineObject.apo.realizedObject != null)
            {
                RainMeadow.Trace($"{onlineEntity} realized target exists");
                if (realizedObjectState != null)
                {
                    StateProfiler.Instance?.Push(realizedObjectState.GetType());
                    realizedObjectState.ReadTo(onlineEntity);
                    StateProfiler.Instance?.Pop(realizedObjectState.GetType());
                }
            }
        }
    }
}
