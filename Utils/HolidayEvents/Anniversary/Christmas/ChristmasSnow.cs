using UnityEngine;

namespace RainMeadow
{

    // it's so jank but we're here for it
    public class ChristmasSnow : UpdatableAndDeletable
    {
        const int MaxFlakes = 160;
        public int flakes;
        bool seeded;

        public ChristmasSnow(Room room)
        {
            this.room = room;
        }

        public override void Update(bool eu)
        {
            base.Update(eu);
            if (room?.game == null || room.roomRain == null) return;
            var cam = room.game.cameras[0];
            if (cam.room != room || !SantaChallenge.ChristmasStarted)
            {
                seeded = false;
                return;
            }

            if (!seeded)
            {
                seeded = true;
                for (int i = 0; i < MaxFlakes / 2; i++)
                {
                    TrySpawn(new Vector2(cam.pos.x + Random.value * cam.sSize.x, cam.pos.y + Random.value * cam.sSize.y));
                }
            }

            if (flakes < MaxFlakes)
            {
                for (int i = 0; i < 2; i++)
                {
                    TrySpawn(new Vector2(cam.pos.x + Random.value * cam.sSize.x, cam.pos.y + cam.sSize.y + 10f));
                }
            }
        }

        void TrySpawn(Vector2 pos)
        {
            if (Exposed(pos)) room.AddObject(new Flake(this, pos));
        }

        public bool Exposed(Vector2 pos)
        {
            var reach = room?.roomRain?.rainReach;
            if (reach == null) return false;
            var tile = room!.GetTilePosition(pos);
            if (tile.x < 0 || tile.x >= reach.Length) return false;
            return tile.y > reach[tile.x];
        }

        public class Flake : CosmeticSprite
        {
            readonly ChristmasSnow owner;
            float phase;
            readonly float speed;
            readonly float size;
            readonly float sway;
            bool counted = true;

            public Flake(ChristmasSnow owner, Vector2 pos)
            {
                this.owner = owner;
                this.pos = pos;
                lastPos = pos;
                speed = Mathf.Lerp(0.8f, 2.2f, Random.value);
                size = Mathf.Lerp(1.5f, 3.5f, Random.value);
                sway = Mathf.Lerp(0.2f, 0.8f, Random.value);
                phase = Random.value * Mathf.PI * 2f;
                owner.flakes++;
            }

            public override void Update(bool eu)
            {
                phase += 0.05f;
                vel = new Vector2(Mathf.Sin(phase) * sway, -speed);
                base.Update(eu);
                var cam = room.game.cameras[0];
                if (owner.slatedForDeletetion || cam.room != room || pos.y < cam.pos.y - 20f || !owner.Exposed(pos))
                {
                    Destroy();
                }
            }

            public override void Destroy()
            {
                if (counted)
                {
                    counted = false;
                    owner.flakes--;
                }
                base.Destroy();
            }

            public override void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
            {
                sLeaser.sprites = new FSprite[1];
                sLeaser.sprites[0] = new FSprite("Circle20") { scale = size / 20f, color = Color.white, alpha = 0.85f };
                AddToContainer(sLeaser, rCam, rCam.ReturnFContainer("Foreground"));
            }

            public override void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
            {
                Vector2 drawPos = Vector2.Lerp(lastPos, pos, timeStacker);
                sLeaser.sprites[0].x = drawPos.x - camPos.x;
                sLeaser.sprites[0].y = drawPos.y - camPos.y;
                base.DrawSprites(sLeaser, rCam, timeStacker, camPos);
            }

            public override void ApplyPalette(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, RoomPalette palette)
            {
            }
        }
    }
}
