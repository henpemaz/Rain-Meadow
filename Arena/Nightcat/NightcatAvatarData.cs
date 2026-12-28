using System;

namespace RainMeadow.Arena.Nightcat
{
    public class NightcatAvatarData : OnlineEntity.EntityData
    {
        public bool knifeReady;

        public NightcatAvatarData() { }

        public override EntityDataState MakeState(OnlineEntity entity, OnlineResource inResource)
        {
            return new State(this);
        }

        public class State : EntityDataState
        {
            [OnlineField(group: "nightcatAvatar")]
            public bool knifeReady;

            public State() { }

            public State(NightcatAvatarData data) : base()
            {
                knifeReady = data.knifeReady;
            }

            public override void ReadTo(OnlineEntity.EntityData entityData, OnlineEntity onlineEntity)
            {
                ((NightcatAvatarData)entityData).knifeReady = knifeReady;
            }

            public override Type GetDataType() => typeof(NightcatAvatarData);
        }
    }
}
