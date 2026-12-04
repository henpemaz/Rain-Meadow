using Watcher;

namespace RainMeadow
{
    public class RealizedFrogState : RealizedCreatureState
    {
        [OnlineField] private byte feeds;
        [OnlineField] private short feedCooldown;
        [OnlineField] private int targetFood;
        [OnlineField] private bool kickUntilDetached;

        public RealizedFrogState() { }

        public RealizedFrogState(OnlineCreature entity) : base(entity)
        {
            var frog = (Frog)entity.realizedCreature;
            feeds = (byte)frog.FrogState.feedSize;
            feedCooldown = (short)frog.feedCD;
            targetFood = frog.currentTargetFood;
            kickUntilDetached = frog.KickUntilDetached;
        }

        public override void ReadTo(OnlineEntity entity)
        {
            base.ReadTo(entity);
            if (entity is not OnlineCreature { realizedCreature: Frog frog }) return;
            frog.FrogState.feedSize = feeds;
            frog.feedCD = feedCooldown;
            frog.currentTargetFood = targetFood;
            frog.KickUntilDetached = kickUntilDetached;
        }
    }
}
