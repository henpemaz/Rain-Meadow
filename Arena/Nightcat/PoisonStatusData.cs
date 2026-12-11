using System;

namespace RainMeadow.Arena.Nightcat
{
    public class PoisonStatusData : OnlineEntity.EntityData
    {
        public bool poisoned;

        public PoisonStatusData() { }

        public override EntityDataState MakeState(OnlineEntity entity, OnlineResource inResource)
        {
            return new State(this);
        }

        public class State : EntityDataState
        {
            [OnlineField(group: "poisonStatus")]
            public bool poisoned;

            public State() { }

            public State(PoisonStatusData data) : base()
            {
                poisoned = data.poisoned;
            }

            public override void ReadTo(OnlineEntity.EntityData entityData, OnlineEntity onlineEntity)
            {
                ((PoisonStatusData)entityData).poisoned = poisoned;
            }

            public override Type GetDataType() => typeof(PoisonStatusData);
        }
    }
}
