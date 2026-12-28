using RWCustom;
using System.Collections.Generic;
using UnityEngine;

namespace RainMeadow
{
    public class RealizedSporePlantState : RealizedWeaponState
    {
        [OnlineFieldBoundedFloat(0, 1)]
        float angry;
        [OnlineField]
        int releaseBeesCounter;
        [OnlineField]
        int releaseBeesDelay;
        [OnlineField]
        List<IntVector2> possibleDestinations;
        [OnlineField]
        bool hasStalk;
        [OnlineFieldVector(normPrecision: NormPrecision.UnitVector)]
        Vector2 stalkDirVec;
        [OnlineFieldVector(normPrecision: NormPrecision.UnitVector)]
        Vector2 baseDirVec;
        [OnlineField]
        Vector2 stalkStuckPos;
        [OnlineFieldBoundedFloat(0, 1)]
        float coil;
        //[OnlineField]
        //bool deployOnCollision;
        public RealizedSporePlantState() { }

        public RealizedSporePlantState(OnlinePhysicalObject onlineEntity) : base(onlineEntity)
        {
            var sporePlant = (SporePlant)onlineEntity.apo.realizedObject;

            this.angry = sporePlant.angry;
            this.releaseBeesCounter = sporePlant.releaseBeesCounter;
            this.releaseBeesDelay = sporePlant.releaseBeesDelay;
            if (sporePlant.possibleDestinations != null)
            {
                this.possibleDestinations = sporePlant.possibleDestinations;
            }
            else
            {
                this.possibleDestinations = new List<IntVector2>();
            }
            if (sporePlant.stalk != null)
            {
                this.hasStalk = true;
                this.stalkDirVec = sporePlant.stalk.stalkDirVec;
                this.baseDirVec = sporePlant.stalk.baseDirVec;
                this.stalkStuckPos = sporePlant.stalk.stuckPos;
                this.coil = sporePlant.stalk.coil;
            }
            else
            {
                this.hasStalk = false;
            }
            //this.deployOnCollision = sporePlant.deployOnCollision;
        }

        public override void ReadTo(OnlineEntity onlineEntity)
        {
            base.ReadTo(onlineEntity);

            var sporePlant = (SporePlant)((OnlinePhysicalObject)onlineEntity).apo.realizedObject;
            sporePlant.angry = this.angry;
            sporePlant.releaseBeesCounter = this.releaseBeesCounter;
            sporePlant.releaseBeesDelay = this.releaseBeesDelay;
            sporePlant.possibleDestinations = this.possibleDestinations;
            //sporePlant.deployOnCollision = this.deployOnCollision;
            if (hasStalk && sporePlant.stalk != null)
            {
                sporePlant.stalk.baseDirVec = this.baseDirVec;
                sporePlant.stalk.stalkDirVec = this.stalkDirVec;
                sporePlant.stalk.stuckPos = this.stalkStuckPos;
                sporePlant.stalk.fruitPos = sporePlant.firstChunk.pos;
                sporePlant.stalk.coil = this.coil;
            }
        }
    }
}
