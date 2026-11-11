using System;
using RWCustom;
using UnityEngine;

namespace RainMeadow
{
    public class RedNose : CosmeticSprite
    {
        public static readonly Color NoseColor = new(1f, 0.1f, 0.08f);
        readonly PhysicalObject owner;
        readonly Func<Vector2?> nosePos;
        readonly float noseScale;
        readonly float lightRad;
        LightSource? light;

        public RedNose(PhysicalObject owner, Func<Vector2?> nosePos, float noseScale, float lightRad)
        {
            this.owner = owner;
            this.nosePos = nosePos;
            this.noseScale = noseScale;
            this.lightRad = lightRad;
            pos = nosePos() ?? owner.firstChunk.pos;
            lastPos = pos;
        }

        public static RedNose ForDeer(Deer deer)
        {
            return new RedNose(deer, () =>
            {
                // its not really on the nose but its close enough
                var head = deer.bodyChunks[0];
                var neck = deer.bodyChunks[5];
                return head.pos + Custom.DirVec(neck.pos, head.pos) * head.rad * 0.9f;
            }, 0.45f, 70f);
        }

        public override void Update(bool eu)
        {
            Vector2? target = nosePos();
            if (owner.slatedForDeletetion || owner.room != room || target == null)
            {
                Destroy();
                return;
            }
            lastPos = pos;
            pos = target.Value;
            vel = Vector2.zero;
            base.Update(eu);
            pos = target.Value;

            if (light == null)
            {
                light = new LightSource(pos, false, NoseColor, this) { requireUpKeep = true };
                light.setRad = lightRad;
                light.setAlpha = 0.6f;
                room.AddObject(light);
            }
            light.setPos = pos;
            light.stayAlive = true;
        }

        public override void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
        {
            sLeaser.sprites = new FSprite[2];
            sLeaser.sprites[0] = new FSprite("Futile_White") { shader = rCam.game.rainWorld.Shaders["FlatLight"], color = NoseColor, scale = noseScale * 3.5f, alpha = 0.6f };
            sLeaser.sprites[1] = new FSprite("Circle20") { color = NoseColor, scale = noseScale };
            AddToContainer(sLeaser, rCam, rCam.ReturnFContainer("Midground"));
        }

        public override void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
        {
            Vector2 drawPos = Vector2.Lerp(lastPos, pos, timeStacker);
            foreach (var sprite in sLeaser.sprites)
            {
                sprite.x = drawPos.x - camPos.x;
                sprite.y = drawPos.y - camPos.y;
                sprite.MoveToFront();
            }
            sLeaser.sprites[0].alpha = 0.45f + 0.2f * Mathf.Sin(Time.time * 4f);
            base.DrawSprites(sLeaser, rCam, timeStacker, camPos);
        }

        public override void ApplyPalette(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, RoomPalette palette)
        {
        }
    }
}
