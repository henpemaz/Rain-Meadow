namespace RainMeadow
{
    public class RealizedVultureGrubState : RealizedCreatureState
    {
        [OnlineField]
        byte bites = 3;
        [OnlineField]
        sbyte callingMode;
        [OnlineField]
        byte signalCounter;
        [OnlineField]
        bool vultureCalled;
        public RealizedVultureGrubState() { }

        public RealizedVultureGrubState(OnlineCreature onlineEntity) : base(onlineEntity)
        {
            var grub = (VultureGrub)onlineEntity.apo.realizedObject;

            this.bites = (byte)grub.bites;
            this.callingMode = (sbyte)grub.callingMode;
            this.signalCounter = (byte)grub.singalCounter;
            this.vultureCalled = grub.vultureCalled;
        }

        public override void ReadTo(OnlineEntity onlineEntity)
        {
            base.ReadTo(onlineEntity);

            var grub = (VultureGrub)((OnlinePhysicalObject)onlineEntity).apo.realizedObject;
            grub.bites = bites;
            grub.callingMode = callingMode;
            grub.singalCounter = signalCounter;
            grub.vultureCalled = vultureCalled;
        }
    }
}
