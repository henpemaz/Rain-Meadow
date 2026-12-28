using System;
using System.Runtime.CompilerServices;
using RWCustom;
using UnityEngine;

namespace RainMeadow.Arena.Nightcat
{
    public static class NightcatKnifeTail
    {
        private const int TailSpriteIndex = 2;
        public const float TailInsetFrac = 0.5f;
        public const int EmergeTicks = 14;
        public const float EmergeStartInsetFrac = 1f;
        public const float EmergeFadeFrac = 0.4f;

        private class TailSlot
        {
            public int index;
            public float emerge;
            public float lastEmerge;
        }

        private static readonly ConditionalWeakTable<PlayerGraphics, TailSlot> slots = new();

        public static void Apply()
        {
            On.PlayerGraphics.InitiateSprites += PlayerGraphics_InitiateSprites;
            On.PlayerGraphics.AddToContainer += PlayerGraphics_AddToContainer;
            On.PlayerGraphics.DrawSprites += PlayerGraphics_DrawSprites;
            On.PlayerGraphics.Update += PlayerGraphics_Update;
        }

        // my favoriet part
        private static void PlayerGraphics_Update(On.PlayerGraphics.orig_Update orig, PlayerGraphics self)
        {
            orig(self);
            if (!slots.TryGetValue(self, out var slot))
            {
                return;
            }
            slot.lastEmerge = slot.emerge;
            if (self.player != null && ShouldShow(self.player))
            {
                slot.emerge = Mathf.Min(1f, slot.emerge + 1f / EmergeTicks);
            }
            else
            {
                slot.emerge = 0f;
                slot.lastEmerge = 0f;
            }
        }

        private static bool WantsTailSprite(PlayerGraphics graphics)
        {
            var p = graphics.player;
            if (p == null || p.SlugCatClass != SlugcatStats.Name.Night || OnlineManager.lobby == null || !NightcatKnife.ChangesEnabled)
            {
                return false;
            }
            return RainMeadow.isArenaMode(out _) || RainMeadow.isStoryMode(out _);
        }

        private static bool ShouldShow(Player p)
        {
            if (p.dead || p.room == null)
            {
                return false;
            }
            if (NightcatKnife.TryGetState(p, out var state))
            {
                return state.TailVisible;
            }
            var online = p.abstractCreature.GetOnlineCreature();
            return online != null && online.TryGetData<NightcatAvatarData>(out var data) && data.knifeReady;
        }

        private static void PlayerGraphics_InitiateSprites(
            On.PlayerGraphics.orig_InitiateSprites orig,
            PlayerGraphics self,
            RoomCamera.SpriteLeaser sLeaser,
            RoomCamera rCam
        )
        {
            orig(self, sLeaser, rCam);
            slots.Remove(self);
            if (!WantsTailSprite(self))
            {
                return;
            }
            Array.Resize(ref sLeaser.sprites, sLeaser.sprites.Length + 1);
            int index = sLeaser.sprites.Length - 1;
            var mesh = NightcatKnife.MakeKnifeMesh();
            mesh.scale = NightcatKnife.KnifeScale;
            mesh.isVisible = false;
            sLeaser.sprites[index] = mesh;
            slots.Add(self, new TailSlot { index = index });
            self.AddToContainer(sLeaser, rCam, null);
        }

        private static void PlayerGraphics_AddToContainer(
            On.PlayerGraphics.orig_AddToContainer orig,
            PlayerGraphics self,
            RoomCamera.SpriteLeaser sLeaser,
            RoomCamera rCam,
            FContainer newContatiner
        )
        {
            orig(self, sLeaser, rCam, newContatiner);
            if (!slots.TryGetValue(self, out var slot) || sLeaser.sprites == null || slot.index >= sLeaser.sprites.Length)
            {
                return;
            }
            var sprite = sLeaser.sprites[slot.index];
            if (sprite == null)
            {
                return;
            }
            var tail = sLeaser.sprites.Length > TailSpriteIndex ? sLeaser.sprites[TailSpriteIndex] : null;
            var container = tail?.container ?? newContatiner ?? rCam.ReturnFContainer("Midground");
            sprite.RemoveFromContainer();
            container.AddChild(sprite);
            if (tail != null && tail.container == container)
            {
                sprite.MoveInFrontOfOtherNode(tail);
            }
        }

        public static Vector2 TailPoint(PlayerGraphics graphics, float timeStacker, out float rotation, float inset = TailInsetFrac)
        {
            var tail = graphics.tail;
            if (tail == null || tail.Length < 2)
            {
                rotation = 0f;
                return graphics.player.firstChunk.pos;
            }
            var last = tail[tail.Length - 1];
            var before = tail[tail.Length - 2];
            Vector2 tip = Vector2.Lerp(last.lastPos, last.pos, timeStacker);
            Vector2 prev = Vector2.Lerp(before.lastPos, before.pos, timeStacker);
            Vector2 dir = (tip - prev).normalized;
            if (dir == Vector2.zero)
            {
                dir = Vector2.down;
            }
            rotation = Custom.AimFromOneVectorToAnother(Vector2.zero, dir);
            return tip + dir * (NightcatKnife.KnifeLength * NightcatKnife.KnifeScale * (0.5f - inset));
        }

        private static void PlayerGraphics_DrawSprites(
            On.PlayerGraphics.orig_DrawSprites orig,
            PlayerGraphics self,
            RoomCamera.SpriteLeaser sLeaser,
            RoomCamera rCam,
            float timeStacker,
            Vector2 camPos
        )
        {
            orig(self, sLeaser, rCam, timeStacker, camPos);
            if (!slots.TryGetValue(self, out var slot) || sLeaser.sprites == null || slot.index >= sLeaser.sprites.Length)
            {
                return;
            }
            var sprite = sLeaser.sprites[slot.index];
            if (sprite == null)
            {
                return;
            }
            bool show = ShouldShow(self.player) && sLeaser.sprites[1].isVisible;
            sprite.isVisible = show;
            if (!show)
            {
                return;
            }
            float e = Mathf.Lerp(slot.lastEmerge, slot.emerge, timeStacker);
            float eased = 1f - (1f - e) * (1f - e);
            float inset = Mathf.Lerp(EmergeStartInsetFrac, TailInsetFrac, eased);
            Vector2 pos = TailPoint(self, timeStacker, out float rotation, inset);
            sprite.x = pos.x - camPos.x;
            sprite.y = pos.y - camPos.y;
            sprite.rotation = rotation;
            sprite.scale = NightcatKnife.KnifeScale;
            float a = Mathf.InverseLerp(0f, EmergeFadeFrac, e);
            if (sprite is TriangleMesh tm)
            {
                NightcatKnife.ColorKnifeMesh(
                    tm,
                    NightcatKnife.BladeTint,
                    NightcatKnife.KnifeColor(self.player, self.player.abstractCreature.GetOnlineCreature()),
                    a
                );
            }
            else
            {
                sprite.color = NightcatKnife.BladeTint;
                sprite.alpha = a;
            }
        }
    }
}
