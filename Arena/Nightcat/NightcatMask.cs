using System;
using System.Runtime.CompilerServices;
using RWCustom;
using UnityEngine;

namespace RainMeadow.Arena.Nightcat
{

    // reuse scarf for our nefarious purposes
    public static class NightcatMask
    {
        public static readonly Color MaskColor = new Color(0.08f, 0.08f, 0.1f);

        public const float MaskEyeOffset = 1.5f;
        public const float MaskBandThickness = 7.5f;
        public const float MaskBandWidth = 14f;
        public const float MaskCornerRadius = 3f;
        public const float MaskTiltFollow = 1f;
        public const float MaskMaxTilt = 35f;
        private const int MaskCornerSegments = 4;


        // the box is not enough, we need to clean it up with thread
        public const float MaskTieLength = 9f;
        public const float MaskTieShortLength = 6f;
        public const float MaskTieWidth = 4.5f;
        public const float MaskTieDroop = 0.5f;
        public const float MaskTieSpread = 22f;
        public const float MaskTieBend = 8f;
        public const float MaskTieTrail = 0.12f;
        public const float MaskTieSmoothing = 0.25f;
        public const float MaskTieFlutter = 7f;
        private const int MaskTieSegments = 4;

        private const int HeadSpriteIndex = 3;
        private const int FaceSpriteIndex = 9;

        private class MaskSlot
        {
            public int index;
            public int tieIndex;
            public float faceSign = 1f;
            public Vector2 tieDir = new Vector2(-1f, -MaskTieDroop).normalized;
            public Vector2 lastTieDir = new Vector2(-1f, -MaskTieDroop).normalized;
            public float flutterPhase;
            public float lastFlutterPhase;
            public float flutterAmp;
        }

        private static readonly ConditionalWeakTable<PlayerGraphics, MaskSlot> slots = new();

        public static void Apply()
        {
            On.PlayerGraphics.InitiateSprites += PlayerGraphics_InitiateSprites;
            On.PlayerGraphics.Update += PlayerGraphics_Update;
            On.PlayerGraphics.Reset += PlayerGraphics_Reset;
            On.PlayerGraphics.AddToContainer += PlayerGraphics_AddToContainer;
            On.PlayerGraphics.DrawSprites += PlayerGraphics_DrawSprites;
        }

        private static bool WantsMask(PlayerGraphics graphics)
        {
            var p = graphics.player;
            if (p == null || p.SlugCatClass != SlugcatStats.Name.Night || OnlineManager.lobby == null || !NightcatKnife.ChangesEnabled)
            {
                return false;
            }
            return RainMeadow.isArenaMode(out _) || RainMeadow.isStoryMode(out _);
        }

        // best I could do to look like a blindfold
        private static TriangleMesh MakeBandMesh()
        {
            float w = MaskBandWidth * 0.5f;
            float h = MaskBandThickness * 0.5f;
            float r = Mathf.Clamp(MaskCornerRadius, 0f, Mathf.Min(w, h));
            int perCorner = MaskCornerSegments + 1;
            int n = 4 * perCorner;
            var tris = new TriangleMesh.Triangle[n];
            for (int i = 0; i < n; i++)
            {
                tris[i] = new TriangleMesh.Triangle(0, 1 + i, 1 + (i + 1) % n);
            }
            var mesh = new TriangleMesh("Futile_White", tris, false);
            mesh.MoveVertice(0, Vector2.zero);
            float[] signX = { 1f, -1f, -1f, 1f };
            float[] signY = { 1f, 1f, -1f, -1f };
            for (int c = 0; c < 4; c++)
            {
                var corner = new Vector2(signX[c] * (w - r), signY[c] * (h - r));
                for (int k = 0; k < perCorner; k++)
                {
                    float a = (c * 90f + 90f * k / MaskCornerSegments) * Mathf.Deg2Rad;
                    mesh.MoveVertice(1 + c * perCorner + k, corner + r * new Vector2(Mathf.Cos(a), Mathf.Sin(a)));
                }
            }
            return mesh;
        }

        private static TriangleMesh MakeTieMesh()
        {
            int segs = MaskTieSegments;
            var tris = new TriangleMesh.Triangle[2 * segs];
            for (int s = 0; s < segs; s++)
            {
                tris[2 * s] = new TriangleMesh.Triangle(2 * s, 2 * s + 1, 2 * s + 2);
                tris[2 * s + 1] = new TriangleMesh.Triangle(2 * s + 1, 2 * s + 2, 2 * s + 3);
            }
            return new TriangleMesh("Futile_White", tris, false);
        }

        private static void PlayerGraphics_Update(On.PlayerGraphics.orig_Update orig, PlayerGraphics self)
        {
            orig(self);
            if (!slots.TryGetValue(self, out var slot) || self.player?.mainBodyChunk == null)
            {
                return;
            }
            float facing = slot.faceSign == 0f ? 1f : slot.faceSign;
            Vector2 rest = new Vector2(-facing, -MaskTieDroop).normalized;
            Vector2 vel = self.player.mainBodyChunk.vel;
            Vector2 target = (rest + Vector2.ClampMagnitude(-vel * MaskTieTrail, 1.5f)).normalized;
            if (target == Vector2.zero)
            {
                target = rest;
            }
            slot.lastTieDir = slot.tieDir;
            slot.tieDir = Vector2.Lerp(slot.tieDir, target, MaskTieSmoothing).normalized;
            slot.lastFlutterPhase = slot.flutterPhase;
            slot.flutterPhase += 0.25f + vel.magnitude * 0.06f;
            slot.flutterAmp = Mathf.Lerp(slot.flutterAmp, Mathf.Clamp01(vel.magnitude / 8f), 0.1f);
        }

        private static void PlayerGraphics_Reset(On.PlayerGraphics.orig_Reset orig, PlayerGraphics self)
        {
            orig(self);
            if (!slots.TryGetValue(self, out var slot))
            {
                return;
            }
            slot.tieDir = slot.lastTieDir = new Vector2(-slot.faceSign, -MaskTieDroop).normalized;
            slot.flutterAmp = 0f;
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
            if (!WantsMask(self))
            {
                return;
            }
            int index = sLeaser.sprites.Length;
            Array.Resize(ref sLeaser.sprites, index + 3);
            var band = MakeBandMesh();
            band.color = MaskColor;
            sLeaser.sprites[index] = band;
            for (int k = 1; k <= 2; k++)
            {
                var tie = MakeTieMesh();
                tie.color = MaskColor;
                sLeaser.sprites[index + k] = tie;
            }
            slots.Add(self, new MaskSlot { index = index, tieIndex = index + 1 });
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
            if (!slots.TryGetValue(self, out var slot) || sLeaser.sprites == null)
            {
                return;
            }
            if (slot.index >= sLeaser.sprites.Length || sLeaser.sprites[slot.index] == null)
            {
                return;
            }
            var band = sLeaser.sprites[slot.index];
            band.RemoveFromContainer();
            var face = sLeaser.sprites.Length > FaceSpriteIndex ? sLeaser.sprites[FaceSpriteIndex] : null;
            if (face?.container != null)
            {
                face.container.AddChild(band);
                band.MoveInFrontOfOtherNode(face);
            }
            else
            {
                rCam.ReturnFContainer("Midground").AddChild(band);
            }
            var head = sLeaser.sprites.Length > HeadSpriteIndex ? sLeaser.sprites[HeadSpriteIndex] : null;
            for (int k = 0; k < 2; k++)
            {
                int ti = slot.tieIndex + k;
                if (ti >= sLeaser.sprites.Length || sLeaser.sprites[ti] == null)
                {
                    continue;
                }
                var tie = sLeaser.sprites[ti];
                tie.RemoveFromContainer();
                if (head?.container != null)
                {
                    head.container.AddChild(tie);
                    tie.MoveBehindOtherNode(head);
                }
                else
                {
                    rCam.ReturnFContainer("Midground").AddChild(tie);
                }
            }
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
            if (!slots.TryGetValue(self, out var slot) || sLeaser.sprites == null)
            {
                return;
            }
            if (slot.index >= sLeaser.sprites.Length || sLeaser.sprites[slot.index] == null)
            {
                return;
            }
            if (sLeaser.sprites.Length <= HeadSpriteIndex || sLeaser.sprites[HeadSpriteIndex] == null)
            {
                return;
            }
            var band = sLeaser.sprites[slot.index];
            var head = sLeaser.sprites[HeadSpriteIndex];
            band.isVisible = head.isVisible;
            band.alpha = head.alpha;
            Vector2 up = Vector2.up;
            float bandRot = head.rotation;
            Vector2 center = new Vector2(head.x, head.y);
            Color tieColor = MaskColor;
            if (sLeaser.sprites.Length > FaceSpriteIndex && sLeaser.sprites[FaceSpriteIndex] != null)
            {
                var face = sLeaser.sprites[FaceSpriteIndex];
                up = Custom.DegToVec(face.rotation);
                Vector2 headPos = new Vector2(head.x, head.y);
                Vector2 facePos = new Vector2(face.x, face.y);
                center = headPos + up * (Vector2.Dot(facePos - headPos, up) + MaskEyeOffset);
                band.SetPosition(center);
                float tilt = Mathf.Clamp(Mathf.DeltaAngle(face.rotation, head.rotation) * MaskTiltFollow, -MaskMaxTilt, MaskMaxTilt);
                bandRot = face.rotation + tilt;
                band.rotation = bandRot;
                var eye = face.color;
                eye.a = 1f;
                band.color = eye;
                tieColor = eye;
                slot.faceSign = face.scaleX < 0f ? -1f : 1f;
            }
            else
            {
                band.SetPosition(head.x, head.y);
                band.rotation = bandRot;
            }

            Vector2 bandUp = Custom.DegToVec(bandRot);
            Vector2 right = new Vector2(bandUp.y, -bandUp.x);
            Vector2 knot = center - right * slot.faceSign * (MaskBandWidth * 0.5f - 1f);
            Vector2 dir = Vector2.Lerp(slot.lastTieDir, slot.tieDir, timeStacker);
            float baseDeg = Custom.VecToDeg(dir);
            float phase = Mathf.Lerp(slot.lastFlutterPhase, slot.flutterPhase, timeStacker);
            float bendSign = -slot.faceSign;
            int segs = MaskTieSegments;
            for (int k = 0; k < 2; k++)


            // hello welcome to math hell
            {
                int ti = slot.tieIndex + k;
                if (ti >= sLeaser.sprites.Length || !(sLeaser.sprites[ti] is TriangleMesh tie))
                {
                    continue;
                }
                float length = k == 0 ? MaskTieLength : MaskTieShortLength;
                float offset = (k == 0 ? 0.5f : -0.5f) * MaskTieSpread;
                float segLen = length / segs;
                Vector2 p = knot;
                for (int s = 0; s <= segs; s++)
                {
                    float f = s / (float)segs;
                    float deg = baseDeg + offset + bendSign * MaskTieBend * s
                        + Mathf.Sin(phase + s * 0.9f + k * 1.7f) * MaskTieFlutter * slot.flutterAmp * f;
                    Vector2 d = Custom.DegToVec(deg);
                    if (s > 0)
                    {
                        p += d * segLen;
                    }
                    float half = Mathf.Lerp(MaskTieWidth * 0.5f, 0.3f, f);
                    Vector2 perp = new Vector2(-d.y, d.x);
                    tie.MoveVertice(2 * s, p + perp * half);
                    tie.MoveVertice(2 * s + 1, p - perp * half);
                }
                tie.x = 0f;
                tie.y = 0f;
                tie.rotation = 0f;
                tie.isVisible = head.isVisible;
                tie.alpha = head.alpha;
                tie.color = tieColor;
            }
        }
    }
}
