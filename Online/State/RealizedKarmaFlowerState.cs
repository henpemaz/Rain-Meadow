namespace RainMeadow
{
    public class RealizedKarmaFlowerState : RealizedPhysicalObjectState
    {
        [OnlineField]
        private byte bites;

        public RealizedKarmaFlowerState() { }

        public RealizedKarmaFlowerState(OnlinePhysicalObject onlineEntity) : base(onlineEntity)
        {
            var flower = (KarmaFlower)onlineEntity.apo.realizedObject;
            bites = (byte)flower.bites;
        }

        public override void ReadTo(OnlineEntity onlineEntity)
        {
            base.ReadTo(onlineEntity);
            var flower = (KarmaFlower)((OnlinePhysicalObject)onlineEntity).apo.realizedObject;
            flower.bites = bites;
        }
    }
}
