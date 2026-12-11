using System;

namespace RainMeadow.Arena.Nightcat
{
    public class PoisonStatusData : OnlineEntity.EntityData
    {
        public bool poisoned;
        public bool exhausted;

        public PoisonStatusData() { }

        public override EntityDataState MakeState(OnlineEntity entity, OnlineResource inResource)
        {
            return new State(this);
        }

        public class State : EntityDataState
        {
            [OnlineField(group: "poisonStatus")]
            public bool poisoned;

            [OnlineField(group: "poisonStatus")]
            public bool exhausted;

            public State() { }

            public State(PoisonStatusData data) : base()
            {
                poisoned = data.poisoned;
                exhausted = data.exhausted;
            }

            public override void ReadTo(OnlineEntity.EntityData entityData, OnlineEntity onlineEntity)
            {
                var data = (PoisonStatusData)entityData;
                data.poisoned = poisoned;
                data.exhausted = exhausted;
            }

            public override Type GetDataType() => typeof(PoisonStatusData);
        }
    }
}
