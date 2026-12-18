using System;
using UnityEngine;

namespace RainMeadow;

public static class RippleDeathAccessibility
{
    public static void Apply()
    {
        On.Watcher.RippleDeathEffect.InitiateSprites += RippleDeathEffect_InitiateSprites;
    }

    static bool Enabled => RainMeadow.rainMeadowOptions != null && RainMeadow.rainMeadowOptions.ReduceScreenDistortion.Value;

    static void RippleDeathEffect_InitiateSprites(On.Watcher.RippleDeathEffect.orig_InitiateSprites orig, Watcher.RippleDeathEffect self, RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
    {
        orig(self, sLeaser, rCam);
        if (!Enabled || sLeaser.sprites == null || sLeaser.sprites.Length == 0)
        {
            return;
        }
        sLeaser.sprites[0].shader = rCam.game.rainWorld.Shaders["RippleDeathNoDistort"];
    }
}
