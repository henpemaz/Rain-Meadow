using System;

namespace RainMeadow
{
    public class StoryClientSettingsData : OnlineEntity.EntityData
    {
        public bool readyForWin;
        public bool readyForTransition;
        public bool isDead;
        public bool malnourished;
        public bool starving;

        public void Sanitize()
        {
            readyForWin = false;
            readyForTransition = false;
            isDead = false;
            malnourished = false;
            starving = false;
        }

        public override EntityDataState MakeState(OnlineEntity onlineEntity, OnlineResource inResource)
        {
            return new State(this);
        }

        public class State : EntityDataState
        {
            [OnlineField(group = "game")]
            public bool readyForWin;
            [OnlineField(group = "game")]
            public bool readyForTransition;
            [OnlineField(group = "game")]
            public bool isDead;
            [OnlineField(group = "game")]
            public bool malnourished;
            [OnlineField(group = "game")]
            public bool starving;

            public State() { }
            public State(StoryClientSettingsData storyClient) : base()
            {
                readyForWin = storyClient.readyForWin;
                readyForTransition = storyClient.readyForTransition;
                isDead = storyClient.isDead;
                malnourished = storyClient.malnourished;
                starving = storyClient.starving;
            }

            public override Type GetDataType()
            {
                return typeof(StoryClientSettingsData);
            }

            public override void ReadTo(OnlineEntity.EntityData data, OnlineEntity onlineEntity)
            {
                var storyClientData = (StoryClientSettingsData)data;
                storyClientData.readyForWin = readyForWin;
                storyClientData.readyForTransition = readyForTransition;
                storyClientData.isDead = isDead;
                storyClientData.malnourished = malnourished;
                storyClientData.starving = starving;
            }
        }
    }
}
