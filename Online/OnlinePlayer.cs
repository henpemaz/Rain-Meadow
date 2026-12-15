using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace RainMeadow
{
    public partial class OnlinePlayer : IEquatable<OnlinePlayer>
    {
        public MeadowPlayerId id; // big id for matchmaking
        public ushort inLobbyId; // small id in lobby serialization

        public Queue<OnlineEvent> OutgoingEvents = new(8);
        public List<OnlineEvent> recentlyAckedEvents = new(4);
        public Queue<OnlineStateMessage> OutgoingStates = new(16);

        public ushort nextOutgoingEvent = 1; // outgoing, event id
        public ushort lastEventFromRemote; // incoming, the last event I've received from them, I'll write it back on headers as an ack
        public ushort lastAckFromRemote; // incoming, the last event they've ack'd to me, used imediately on receive
        public uint tick; // incoming, the latest tick I've received from them, I'll write it back on headers as an ack
        public Queue<uint> recentTicks = new(16); // incoming ticks
        public ushort recentTicksToAckBitpack; // outgoing, bitpack of recent ticks relative to tick, used for ack
        public uint latestTickAck; // incoming, the last tick they've ack'd to me
        public HashSet<uint> recentlyAckdTicks = new(); // incoming, recent ticks they've acked (from bitpack)
        public uint oldestTickToConsider; // incoming, from acked ticks the oldest to use for deltas


        public bool isActuallySpectating;
        public bool needsAck;
        public bool isMe;
        public bool hasLeft;

        // For Debug Overlay
        public int ping; // rtt
        public bool eventsWritten;
        public bool statesWritten;
        public bool eventsRead;
        public bool statesRead;
        public int bytesSnapIndex; // used to loop through the array and overwrite old data
        public readonly int[] bytesIn = new int[40];
        public readonly int[] bytesOut = new int[40];
        
        // Track ressources and entities owned by other players
        private List<OnlineEntity> trackedOnlineEntities = [];
        private List<OnlineResource> trackedOnlineRessources = [];
        public int trackedStates => trackedOnlineEntities.Count + trackedOnlineRessources.Count;
        
        public OnlinePlayer(MeadowPlayerId id)
        {
            this.id = id;
        }

        public OnlineEvent QueueEvent(OnlineEvent e)
        {
            e.eventId = this.nextOutgoingEvent;
            e.to = this;
            e.from = OnlineManager.mePlayer;
            RainMeadow.Debug($"{e} for {this}");
            nextOutgoingEvent++;
            OutgoingEvents.Enqueue(e);
            return e;
        }

        [Conditional("TRACING")]
        public void TraceOutgoingState(OnlineStateMessage stateMessage)
        {
            if (RainMeadow.tracing)
            {
                switch (stateMessage.state)
                {
                    case EntityFeedState entityFeedState:
                        RainMeadow.Trace($"{entityFeedState}:{entityFeedState.entityState.ID} for {this}");
                        break;
                    case OnlineResource.ResourceState resourceState:
                        RainMeadow.Trace($"{resourceState}:{resourceState.resource.Id()} for {this}");
                        break;
                    default:
                        RainMeadow.Trace($"{stateMessage.state} for {this}");
                        break;
                }
            }
        }
        public OnlineStateMessage QueueStateMessage(OnlineStateMessage stateMessage)
        {
            TraceOutgoingState(stateMessage);
            OutgoingStates.Enqueue(stateMessage);
            return stateMessage;
        }

        public OnlineEvent GetRecentEvent(ushort id)
        {
            return recentlyAckedEvents.FirstOrDefault(e => e.eventId == id);
        }

        public void NewTick(uint newTick)
        {
            tick = newTick;
            recentTicks.Enqueue(tick);
            var windowstart = tick - 15;
            while (EventMath.IsNewer(windowstart, recentTicks.Peek())) recentTicks.Dequeue();
            recentTicksToAckBitpack = recentTicks.Select(t => (int)(uint)(tick - t)).Aggregate((ushort)0, (s, e) => (ushort)(s | (ushort)(1 << e)));
            needsAck = true;
            RainMeadow.Trace(this + " - " + tick);
            RainMeadow.Trace(Convert.ToString(recentTicksToAckBitpack, 2).PadLeft(16, '0'));
        }

        public void EventAckFromRemote(ushort lastAck)
        {
            this.recentlyAckedEvents.Clear();
            this.lastAckFromRemote = lastAck;
            while (OutgoingEvents.Count > 0 && EventMath.IsNewerOrEqual(lastAck, OutgoingEvents.Peek().eventId))
            {
                var e = OutgoingEvents.Dequeue();
                RainMeadow.Debug($"{this} ackd {e}");
                recentlyAckedEvents.Add(e);
            }
        }

        public void TickAckFromRemote(uint tickAck, ushort recentTickAcks)
        {
            var timeSinceLastTick = (int)Math.Floor(Math.Max(1, (UnityEngine.Time.realtimeSinceStartup - OnlineManager.lastReceive) * 1000));
            ping = (int)(OnlineManager.mePlayer.tick - tickAck) * OnlineManager.instance.milisecondsPerFrame + timeSinceLastTick;

            if (EventMath.IsNewerOrEqual(tickAck, latestTickAck) && (recentTickAcks & 1) == 1)
            {
                //RainMeadow.Debug(tickAck);
                //RainMeadow.Debug(Convert.ToString(recentTickAcks, 2));
                this.latestTickAck = tickAck;
                this.oldestTickToConsider = tickAck - 64;
                recentlyAckdTicks.RemoveWhere(t => EventMath.IsNewer(oldestTickToConsider, t)); // keep a bigger window from previous acks
                for (int i = 0; i < 16; i++)
                {
                    if ((recentTickAcks & (1 << i)) != 0)
                    {
                        recentlyAckdTicks.Add(tickAck - (uint)i);
                    }
                }
                while (!recentlyAckdTicks.Contains(oldestTickToConsider)) oldestTickToConsider++;
            }
        }

        public bool HasUnacknoledgedEvents()
        {
            return OutgoingEvents.Count > 0;
        }

        public void AbortUnacknoledgedEvents()
        {
            var toBeAborted = new Queue<OnlineEvent>(OutgoingEvents); // newly added events are not aborted on purpose
            while (toBeAborted.Count > 0)
            {
                // this is a bit complex because we only want the events that were originally there
                // but at the same time handling can add/remove events
                var e = toBeAborted.Dequeue();
                if (OutgoingEvents.Contains(e))
                {
                    RainMeadow.Debug($"Aborting: {e}");
                    e.Abort();

                    //OutgoingEvents.Remove(e);
                    OutgoingEvents = new Queue<OnlineEvent>(OutgoingEvents.Where(ne => ne != e));
                }
            }
        }

        public RPCEvent InvokeRPC(Delegate del, params object[] args)
        {
            return (RPCEvent)this.QueueEvent(RPCManager.BuildRPC(del, args));
        }

        public RPCEvent InvokeOnceRPC(Delegate del, params object[] args)
        {
            foreach (var e in OutgoingEvents)
                if (e is RPCEvent rpc && rpc.IsIdentical(del, args))
                    return rpc;

            return (RPCEvent)this.QueueEvent(RPCManager.BuildRPC(del, args));
        }

        public void Update()
        {
            // Update snapshot cycle for debug overlay and reset for snapshot frame
            var nextSnapshotIndex = (bytesSnapIndex + 1) % 40;
            bytesIn[nextSnapshotIndex] = 0;
            bytesOut[nextSnapshotIndex] = 0;
            bytesSnapIndex = nextSnapshotIndex;

            // clear out aborted events
            if (OutgoingEvents.Any(e => e.aborted)) OutgoingEvents = new Queue<OnlineEvent>(OutgoingEvents.Where(e => !e.aborted));
        }
        public TickReference MakeTickReference()
        {
            return new TickReference(this);
        }

        public override string ToString()
        {
            return $"{inLobbyId}:{id}";
        }

        // IEqu
        public override bool Equals(object obj) => this.Equals(obj as OnlinePlayer);
        public bool Equals(OnlinePlayer? other)
        {
            return other != null && id == other.id;
        }
        public override int GetHashCode() => id.GetHashCode();
        public string GetUniqueID()
        {
            return id is SteamMatchmakingManager.SteamPlayerId steamPlayerID ? steamPlayerID.steamID.m_SteamID.ToString() : inLobbyId.ToString();
        }
        public static bool operator ==(OnlinePlayer? lhs, OnlinePlayer? rhs)
        {
            return lhs is null ? rhs is null : lhs.Equals(rhs);
        }
        public static bool operator !=(OnlinePlayer? lhs, OnlinePlayer? rhs) => !(lhs == rhs);

        internal void AddToTrackedFeed(OnlineEntity entity)
        {
            if (entity.owner == this && !this.isMe && !trackedOnlineEntities.Exists(x => x.id == entity.id))
            {
                trackedOnlineEntities.Add(entity);
                RainMeadow.Trace($"Added entity {entity} to track for player {this} (total : {trackedOnlineEntities.Count})");
            }
        }
        internal void AddToTrackedFeed(OnlineResource resource)
        {
            if (resource.owner == this && !this.isMe && !trackedOnlineRessources.Exists(x => x.Id() == resource.Id()))
            {
                trackedOnlineRessources.Add(resource);
                RainMeadow.Trace($"Added resource {resource} to track for player {this} (total : {trackedOnlineRessources.Count})");
            }
        }
        internal void RemoveToTrackedFeed(OnlineEntity entity)
        {
            trackedOnlineEntities.RemoveAll(x => x.id == entity.id);
        }
        internal void RemoveToTrackedFeed(OnlineResource resource)
        {
            trackedOnlineRessources.RemoveAll(x => x.Id() == resource.Id());
        }
        internal void TrackStateAsFed(OnlineState state)
        {
            if (state is OnlineResource.ResourceState resourceState
                && resourceState.resource is OnlineResource onlineResource)
            {
                onlineResource.wasFeed = true;
                RainMeadow.Trace($"Resource {onlineResource} from {this} was fed !");
            }
            else if (state is EntityFeedState entityFeedState
                && entityFeedState.entityState.entityId.FindEntity() is OnlineEntity onlineEntity)
            {
                onlineEntity.wasFeed = true;
                RainMeadow.Trace($"Entity {onlineEntity} from {this} was fed !");
            }
            else
            {
                RainMeadow.Error($"Unexpected incoming state to track: {state}");
            }
        }
        public void UpdateTrackedStates()
        {
            // Failsafe to remove erroring entities from tracking
            List<int> erroredEntity = [];
            List<int> erroredRessource = [];

            // Entities
            trackedOnlineEntities.RemoveAll(x => x.owner != this || x.currentlyJoinedResource is null); // I don't own this, remove it from the track
            RainMeadow.Trace($"Verifying that all {trackedOnlineEntities.Count} entities are fed.");
            for (int i = 0; i < trackedOnlineEntities.Count; i++)
            {
                if (!trackedOnlineEntities[i].wasFeed)
                {
                    try
                    {
                        RainMeadow.Trace($"{trackedOnlineEntities[i]} is starving ! Feeding it its last recieved state.");
                        trackedOnlineEntities[i].ReadState(
                            trackedOnlineEntities[i].GetState(tick, trackedOnlineEntities[i].currentlyJoinedResource),
                            trackedOnlineEntities[i].currentlyJoinedResource
                        );
                    }
                    catch (Exception ex)
                    {
                        RainMeadow.Error($"Could not read previous state to {trackedOnlineEntities[i]} : {ex}");
                        if (erroredEntity.Count < 255) erroredEntity.Add(i);
                    }
                }
                trackedOnlineEntities[i].wasFeed = false;
            }

            // Ressources
            trackedOnlineRessources.RemoveAll(x => x.owner != this); // I don't own this, remove it from the track
            RainMeadow.Trace($"Verifying that all {trackedOnlineRessources.Count} ressources are fed.");
            for (int i = 0; i < trackedOnlineRessources.Count; i++)
            {
                if (!trackedOnlineRessources[i].wasFeed)
                {
                    try
                    {
                        RainMeadow.Trace($"{trackedOnlineRessources[i]} is starving ! Feeding it its last recieved state.");
                        if (trackedOnlineRessources[i].state is OnlineResource.ResourceState lastState)
                        {
                            trackedOnlineRessources[i].ReadState(lastState);
                        }
                    }
                    catch (Exception ex)
                    {
                        RainMeadow.Error($"Could not read previous state to {trackedOnlineRessources[i]} : {ex}");
                        if (erroredRessource.Count < 255) erroredRessource.Add(i);
                    }
                }
                trackedOnlineRessources[i].wasFeed = false;
            }

            // Ask the client to send the delta again
            if (erroredEntity.Any() || erroredRessource.Any())
            {
                List<OnlineEntity.EntityId> entityIds = [];
                List<string> resourcesIds = [];
                for (int i = 0; i < erroredEntity.Count; i++)
                {
                    entityIds.Add(trackedOnlineEntities[erroredEntity[i]].id);
                    trackedOnlineEntities.RemoveAt(erroredEntity[i]);
                }
                for (int i = 0; i < erroredRessource.Count; i++)
                {
                    resourcesIds.Add(trackedOnlineRessources[erroredRessource[i]].Id());
                    trackedOnlineRessources.RemoveAt(erroredRessource[i]);
                }
                this.InvokeRPC(RPCs.SendDeltasAgain, entityIds, resourcesIds);
            }
        }

        public class EntityRep(OnlineEntity onlineEntity)
        {
            public OnlineEntity entity = onlineEntity;
            public bool wasFeed = false;
            public OnlinePlayer EntityOwner => entity.owner;
            public OnlineResource EntityJoinedRessource => entity.currentlyJoinedResource;
            public OnlinePlayer EntityJoinedRessourceOwner => EntityJoinedRessource.owner;
            public OnlineEntity.EntityId ID => entity.id;
        }
        public class ResourceRep(OnlineResource resource)
        {
            public OnlineResource resource = resource;
            public bool wasFeed = false;
            public OnlinePlayer RessourceOwner => resource.owner;
            public string ID => resource.Id();
        }
    }
}
