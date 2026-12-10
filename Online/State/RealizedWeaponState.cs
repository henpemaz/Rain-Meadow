using RWCustom;
using UnityEngine;

namespace RainMeadow
{

    public class RealizedWeaponState : RealizedPhysicalObjectState
    {
        [OnlineField]
        protected Weapon.Mode mode;
        [OnlineFieldUnitVector(group = "rotation", precisionLevel = PrecisionLevel.SingleByte)]
        private Vector2 rotation;
        [OnlineFieldHalf(group = "rotation")]
        private float rotationSpeed;  // is this really necessary?
        [OnlineField(nullable = true)]
        private OnlineCreature? thrownBy;
        [OnlineField]
        private byte throwDir;  // 00> 01v 10< 11^

        public RealizedWeaponState() { }
        public RealizedWeaponState(OnlinePhysicalObject onlineEntity) : base(onlineEntity)
        {
            var weapon = (Weapon)onlineEntity.apo.realizedObject;
            mode = weapon.mode;
            thrownBy = weapon.thrownBy?.abstractCreature?.GetOnlineCreature();
            throwDir = (byte)((weapon.throwDir.x < 0 ? 0b10 : 0b00) | (weapon.throwDir.y < 0 ? 0b01 : 0b00));
            if (mode == Weapon.Mode.Thrown)
            {
                rotation = weapon.rotation;
                rotationSpeed = weapon.rotationSpeed;
            }
        }

        public override void ReadTo(OnlineEntity onlineEntity)
        {
            if (onlineEntity.isTransfering)
            {
                RainMeadow.Debug($"Transferring {onlineEntity}, not updating state!");
                base.ReadTo(onlineEntity);
                return;
            }

            var onlineWeapon = (OnlinePhysicalObject)onlineEntity;
            var weapon = onlineWeapon.apo?.realizedObject as Weapon;
            if (weapon == null)
            {
                RainMeadow.Error($"Online weapon {onlineEntity} is not realized locally ");
                return;
            }

            var newMode = mode;

            if (!onlineEntity.IsLocked("parry"))
            {
                if (weapon.room != null && weapon.mode != newMode)
                {
                    RainMeadow.Debug($"{onlineEntity} new mode : {newMode}");
                    weapon.ChangeMode(newMode);
                    weapon.throwModeFrames = -1; // not synched, behaves as "infinite"
                }
            }

            base.ReadTo(onlineEntity);

            weapon.thrownBy = thrownBy?.realizedCreature;
            if (weapon.grabbedBy != null && weapon.grabbedBy.Count > 0) { RainMeadow.Trace($"Skipping state because grabbed"); return; }
            if (!onlineWeapon.lenientPos) 
            {
                if (mode == Weapon.Mode.Thrown)
                {
                    weapon.rotation = rotation;
                    weapon.rotationSpeed = rotationSpeed;
                }
                weapon.throwDir = new IntVector2((throwDir & 0b01)!=0 ? 0 : (throwDir & 0b10)!=0 ? -1 : 1, (throwDir & 0b01)==0 ? 0 : (throwDir & 0b10)!=0 ? -1 : 1);
            }
        }

        public override bool ShouldPosBeLenient(PhysicalObject po)
        {
            bool parrylocked = po.abstractPhysicalObject.GetOnlineObject()?.IsLocked("parry") ?? false;
            RainMeadow.Trace($"{po} parry locked lenient pos {parrylocked}"); 
            if (parrylocked) 
            {   
                return true;
            }
            return base.ShouldPosBeLenient(po);
        }
    }
}
