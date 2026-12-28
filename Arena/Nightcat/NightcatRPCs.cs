using RWCustom;
using UnityEngine;

namespace RainMeadow.Arena.Nightcat
{
    // suck on THIS
    public static class NightcatRPCs
    {
        [RPCMethod]
        public static void KnifeBurst(
            OnlineCreature? creator,
            OnlineCreature? knifeOwner,
            int roomIndex,
            Vector2 pos,
            int durationSec,
            int radiusPct,
            Color color,
            int rippleLayer
        )
        {
            if (Custom.rainWorld.processManager.currentMainLoop is not RainWorldGame game)
            {
                return;
            }
            var room = game.world?.GetAbstractRoom(roomIndex)?.realizedRoom;
            if (room == null)
            {
                return;
            }
            NightcatKnife.SpawnPoisonBurst(room, pos, durationSec, radiusPct, color, creator?.creature, rippleLayer, knifeOwner?.creature);
        }
    }
}
