using MoreSlugcats;

namespace RainMeadow
{
    public class RealizedEnergyCellState : RealizedPhysicalObjectState
    {
        [OnlineFieldHalf]
        private float usingTime;
        [OnlineFieldHalf]
        private float recharging;

        public RealizedEnergyCellState() { }

        public RealizedEnergyCellState(OnlinePhysicalObject onlineEntity) : base(onlineEntity)
        {
            var cell = (EnergyCell)onlineEntity.apo.realizedObject;
            usingTime = cell.usingTime;
            recharging = cell.recharging;
        }

        public override void ReadTo(OnlineEntity onlineEntity)
        {
            base.ReadTo(onlineEntity);
            var cell = (EnergyCell)((OnlinePhysicalObject)onlineEntity).apo.realizedObject;
            if (cell.room != null && cell.usingTime > 0f && usingTime == 0f) cell.KeepOff();
            cell.usingTime = usingTime;
            cell.recharging = recharging;
        }
    }
}
