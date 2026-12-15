using System;
using UnityEngine;

namespace RainMeadow;

public static class RippleDeathAccessibility
{
    public static readonly Color AmoebaTintColor = new Color(0.16f, 0.03f, 0.22f);
    public const float AmoebaTintMax = 0.8f;

    static bool loggedOverlay;

    public static void Apply()
    {
        On.Watcher.RippleDeathEffect.InitiateSprites += RippleDeathEffect_InitiateSprites;
        On.Watcher.RippleDeathEffect.DrawSprites += RippleDeathEffect_DrawSprites;
    }

    static bool Enabled => RainMeadow.rainMeadowOptions != null && RainMeadow.rainMeadowOptions.ReduceScreenDistortion.Value;

    static void RippleDeathEffect_InitiateSprites(On.Watcher.RippleDeathEffect.orig_InitiateSprites orig, Watcher.RippleDeathEffect self, RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
    {
        orig(self, sLeaser, rCam);
        if (!Enabled || sLeaser.sprites == null || sLeaser.sprites.Length == 0)
        {
            return;
        }
        Array.Resize(ref sLeaser.sprites, 2);
        sLeaser.sprites[1] = new FSprite("Futile_White")
        {
            shader = rCam.game.rainWorld.Shaders["Basic"],
            color = AmoebaTintColor,
            alpha = 0f,
        };
        rCam.ReturnFContainer("Bloom").AddChild(sLeaser.sprites[1]);
        if (!loggedOverlay)
        {
            loggedOverlay = true;
            RainMeadow.Debug("Reduce distortion: amoeba tint overlay created");
        }
    }

    static void RippleDeathEffect_DrawSprites(On.Watcher.RippleDeathEffect.orig_DrawSprites orig, Watcher.RippleDeathEffect self, RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
    {
        orig(self, sLeaser, rCam, timeStacker, camPos);
        if (sLeaser.sprites == null || sLeaser.sprites.Length < 2)
        {
            return;
        }
        sLeaser.sprites[0].isVisible = false;
        Vector2 size = rCam.sSize;
        FSprite tint = sLeaser.sprites[1];
        float alpha = Mathf.Clamp01(self.TotFade(timeStacker)) * AmoebaTintMax;
        tint.x = size.x / 2f;
        tint.y = size.y / 2f;
        tint.scaleX = size.x / 16f * 1.1f;
        tint.scaleY = size.y / 16f * 1.1f;
        tint.color = AmoebaTintColor;
        tint.alpha = alpha;
        tint.isVisible = alpha > 0f;
    }
}
