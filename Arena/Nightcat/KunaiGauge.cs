using UnityEngine;

namespace RainMeadow.Arena.Nightcat
{

    // ok shrub I get it the circle sucks how's this for your insatiable appetite
    // also its arena only because karma symbol in story
    public class KunaiGauge
    {
        private const float Height = 50f;
        private const float EmptyAlpha = 0.45f;
        private const int FillBodyVertices = 8;
        private static readonly float[] RowFracs = { -0.5f, NightcatKnife.ShoulderFrac, NightcatKnife.WidestFrac, 0.5f };
        private static readonly Color EmptyBlade = new Color(0.25f, 0.25f, 0.25f);
        private static readonly Color DotColor = new Color(0.12f, 0.12f, 0.12f);

        private readonly TriangleMesh empty;
        private readonly TriangleMesh fill;

        public KunaiGauge(FContainer container)
        {
            empty = NightcatKnife.MakeKnifeMesh();
            fill = MakeFillMesh();
            empty.scale = fill.scale = Height / NightcatKnife.KnifeLength;
            NightcatKnife.ColorKnifeMesh(empty, EmptyBlade, DotColor, 0f);
            NightcatKnife.ColorKnifeMesh(fill, EmptyBlade, DotColor, 0f, FillBodyVertices);
            container.AddChild(empty);
            container.AddChild(fill);
        }

        private static TriangleMesh MakeFillMesh()
        {
            var tris = new TriangleMesh.Triangle[FillBodyVertices - 2 + NightcatKnife.DotSegments];
            for (int i = 0; i < FillBodyVertices - 2; i++)
            {
                tris[i] = new(i, i + 1, i + 2);
            }
            for (int i = 0; i < NightcatKnife.DotSegments; i++)
            {
                tris[FillBodyVertices - 2 + i] = new(
                    FillBodyVertices,
                    FillBodyVertices + 1 + i,
                    FillBodyVertices + 1 + (i + 1) % NightcatKnife.DotSegments
                );
            }
            var mesh = new TriangleMesh("Futile_White", tris, true);
            float length = NightcatKnife.KnifeLength;
            var center = new Vector2(0f, NightcatKnife.DotCenterFrac * length);
            float radius = NightcatKnife.DotRadiusFrac * length;
            mesh.MoveVertice(FillBodyVertices, center);
            for (int i = 0; i < NightcatKnife.DotSegments; i++)
            {
                float theta = 2f * Mathf.PI * i / NightcatKnife.DotSegments;
                mesh.MoveVertice(FillBodyVertices + 1 + i, center + radius * new Vector2(Mathf.Cos(theta), Mathf.Sin(theta)));
            }
            return mesh;
        }

        private void CutFillAt(float fraction)
        {
            float length = NightcatKnife.KnifeLength;
            float cut = Mathf.Clamp01(fraction) - 0.5f;
            for (int row = 0; row < RowFracs.Length; row++)
            {
                float y = Mathf.Min(RowFracs[row], cut);
                float halfWidth = NightcatKnife.BodyHalfWidthFrac(y);
                fill.MoveVertice(row * 2, new Vector2(-halfWidth, y) * length);
                fill.MoveVertice(row * 2 + 1, new Vector2(halfWidth, y) * length);
            }
        }

        public void Draw(Vector2 pos, float fraction, Color color, float alpha)
        {
            empty.SetPosition(pos);
            fill.SetPosition(pos);
            CutFillAt(fraction);
            NightcatKnife.ColorKnifeMesh(empty, EmptyBlade, DotColor, alpha * EmptyAlpha);
            NightcatKnife.ColorKnifeMesh(fill, color, DotColor, alpha, FillBodyVertices);
        }

        public void RemoveFromContainer()
        {
            empty.RemoveFromContainer();
            fill.RemoveFromContainer();
        }
    }
}
