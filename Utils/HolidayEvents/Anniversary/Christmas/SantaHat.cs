using RWCustom;
using UnityEngine;

namespace RainMeadow
{
    public class SantaHat : CosmeticSprite
    {
        public static readonly Color HatRed = new(0.78f, 0.08f, 0.1f);
        public static readonly Color HatWhite = new(0.96f, 0.96f, 0.96f);

        public readonly Player player;

        public SantaHat(Player player)
        {
            this.player = player;
        }

        public override void Update(bool eu)
        {
            if (player.slatedForDeletetion || player.room != room || player.graphicsModule is not PlayerGraphics)
            {
                Destroy();
                return;
            }
            base.Update(eu);
        }

        public override void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
        {
            sLeaser.sprites = new FSprite[3];
            sLeaser.sprites[0] = new FSprite("pixel") { color = HatWhite, scaleX = 13f, scaleY = 4f };
            sLeaser.sprites[1] = new TriangleMesh("Futile_White", new[] { new TriangleMesh.Triangle(0, 1, 2) }, false) { color = HatRed };
            sLeaser.sprites[2] = new FSprite("Circle20") { color = HatWhite, scale = 0.22f };
            AddToContainer(sLeaser, rCam, rCam.ReturnFContainer("Midground"));
        }

        public override void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
        {
            if (player.graphicsModule is not PlayerGraphics graphics)
            {
                base.DrawSprites(sLeaser, rCam, timeStacker, camPos);
                return;
            }

            Vector2 head = Vector2.Lerp(graphics.head.lastPos, graphics.head.pos, timeStacker);
            Vector2 hips = Vector2.Lerp(player.bodyChunks[1].lastPos, player.bodyChunks[1].pos, timeStacker);
            Vector2 up = Custom.DirVec(hips, head);
            Vector2 side = Custom.PerpendicularVector(up);
            float flop = player.flipDirection == 0 ? 1f : -player.flipDirection;

            Vector2 brim = head + up * 5f;
            Vector2 baseLeft = brim + up * 1f - side * 6f;
            Vector2 baseRight = brim + up * 1f + side * 6f;
            Vector2 tip = brim + up * 11f + side * 5f * flop;

            sLeaser.sprites[0].SetPosition(brim - camPos);
            sLeaser.sprites[0].rotation = Custom.VecToDeg(up);

            var cone = (TriangleMesh)sLeaser.sprites[1];
            cone.MoveVertice(0, baseLeft - camPos);
            cone.MoveVertice(1, baseRight - camPos);
            cone.MoveVertice(2, tip - camPos);

            sLeaser.sprites[2].SetPosition(tip - camPos);

            foreach (var sprite in sLeaser.sprites) sprite.MoveToFront();

            base.DrawSprites(sLeaser, rCam, timeStacker, camPos);
        }

        public override void ApplyPalette(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, RoomPalette palette)
        {
        }
    }
}
