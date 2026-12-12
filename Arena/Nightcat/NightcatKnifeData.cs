using System;
using UnityEngine;

namespace RainMeadow.Arena.Nightcat
{
    public class NightcatKnifeData : OnlineEntity.EntityData
    {
        public OnlineEntity.EntityId? creator;
        public int durationSec = NightcatKnife.DurationDefaultSec;
        public Color color = Color.white;

        public NightcatKnifeData() { }

        public override EntityDataState MakeState(OnlineEntity entity, OnlineResource inResource)
        {
            return new State(this);
        }

        public class State : EntityDataState
        {
            [OnlineField(group: "nightcatKnife", nullable: true)]
            public OnlineEntity.EntityId? creator;

            [OnlineField(group: "nightcatKnife")]
            public int durationSec;

            [OnlineFieldColorRgb(group: "nightcatKnife")]
            public Color color;

            public State() { }

            public State(NightcatKnifeData data) : base()
            {
                creator = data.creator;
                durationSec = data.durationSec;
                color = data.color;
            }

            public override void ReadTo(OnlineEntity.EntityData entityData, OnlineEntity onlineEntity)
            {
                var data = (NightcatKnifeData)entityData;
                data.creator = creator;
                data.durationSec = durationSec;
                // lerp between player color and green
                data.color = color;
            }

            public override Type GetDataType() => typeof(NightcatKnifeData);
        }
    }
}
