namespace RainMeadow
{
    public class RealizedHazerState : RealizedCreatureState
    {
        [OnlineField]
        byte bites = 3;
        public RealizedHazerState() { }

        public RealizedHazerState(OnlinePhysicalObject onlineEntity) : base((OnlineCreature)onlineEntity)
        {
            var hazer = (Hazer)onlineEntity.apo.realizedObject;

            this.bites = (byte)hazer.bites;

        }

        public override void ReadTo(OnlineEntity onlineEntity)
        {
            base.ReadTo(onlineEntity);

            var hazer = (Hazer)((OnlinePhysicalObject)onlineEntity).apo.realizedObject;
            hazer.bites = bites;
        }
    }
}
