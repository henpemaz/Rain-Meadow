using System;
using UnityEngine;

namespace RainMeadow.Arena.Nightcat
{
    public class NightcatKnifeData : OnlineEntity.EntityData
    {
        public OnlineEntity.EntityId? creator;
        public int durationSec = NightcatKnife.DurationDefaultSec;
        public int radiusPct = NightcatKnife.RadiusDefaultPct;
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

            [OnlineField(group: "nightcatKnife")]
            public int radiusPct;

            [OnlineFieldColorRgb(group: "nightcatKnife")]
            public Color color;

            public State() { }

            public State(NightcatKnifeData data) : base()
            {
                creator = data.creator;
                durationSec = data.durationSec;
                radiusPct = data.radiusPct;
                color = data.color;
            }

            public override void ReadTo(OnlineEntity.EntityData entityData, OnlineEntity onlineEntity)
            {
                var data = (NightcatKnifeData)entityData;
                data.creator = creator;
                data.durationSec = durationSec;
                data.radiusPct = radiusPct;
                // lerp between player color and green
                data.color = color;
            }

            public override Type GetDataType() => typeof(NightcatKnifeData);
        }
    }
}
