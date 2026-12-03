using MoreSlugcats;
using System.Runtime.CompilerServices;

namespace RainMeadow
{
    public class RealizedEnergyCellState : RealizedPhysicalObjectState
    {
        private static readonly ConditionalWeakTable<EnergyCell, object> initializedCells = new();
        private static readonly object initialized = new();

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
            // After the first snapshot, pickup input drives activation and chained cells on this copy.
            if (initializedCells.TryGetValue(cell, out _)) return;
            initializedCells.Add(cell, initialized);
            cell.usingTime = usingTime;
            cell.recharging = recharging;
        }
    }
}
