using UnityEngine;
using UnityEngine.UI;

namespace SkipRun
{
    // めくれていく1枚のページの、表面・裏面・影のどれか1つを描く(02_design 6.6「描き方」)。
    // 1枚のページにつき、影 → 表面 → 裏面 の順に3つ重ねる。
    // 自作の Graphic は CanvasRenderer が自動では付かず、付いていないと何も描かれない
    [RequireComponent(typeof(CanvasRenderer))]
    public class PageCurlGraphic : MaskableGraphic
    {
        public enum Layer { Shadow, Front, Back }

        const int Columns = 32, Rows = 18;
        const float FrontDarkest = 0.75f;
        const float BackFlat = 0.9f;
        const float ShadowWidth = 2.5f; // 半径に対する倍率
        const float ShadowAlpha = 0.3f;

        Layer layer;
        Texture texture;
        bool fromRight;
        float radiusRatio = Tuning.CurlRadiusRatio;
        float progress = 1f;
        readonly float[] angles = new float[(Columns + 1) * (Rows + 1)];

        public override Texture mainTexture => texture != null ? texture : s_WhiteTexture;

        // radius:丸まりの半径(画面の長い辺に対する割合)。ミス画面の小さなめくれでは小さくする
        public void Setup(Layer pageLayer, Texture pageTexture, bool curlFromRight, float radius = Tuning.CurlRadiusRatio)
        {
            layer = pageLayer;
            radiusRatio = radius;
            texture = pageTexture;
            fromRight = curlFromRight;
            progress = 0f;
            raycastTarget = false;
            SetMaterialDirty();
            SetVerticesDirty();
        }

        public void SetProgress(float value)
        {
            if (Mathf.Approximately(value, progress)) return;
            progress = value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (progress >= 1f) return;

            var rect = GetPixelAdjustedRect();
            var n = PageCurl.Normal(fromRight);
            float radius = Mathf.Max(rect.width, rect.height) * radiusRatio;
            float fold = PageCurl.FoldOffset(rect, n, radius, PageFlip.Ease(progress));

            if (layer == Layer.Shadow) BuildShadow(vh, rect, n, fold, radius);
            else BuildPage(vh, rect, n, fold, radius);
        }

        void BuildPage(VertexHelper vh, Rect rect, Vector2 n, float fold, float radius)
        {
            for (int j = 0; j <= Rows; j++)
            {
                for (int i = 0; i <= Columns; i++)
                {
                    var uv = new Vector2((float)i / Columns, (float)j / Rows);
                    var curl = PageCurl.Apply(rect.min + Vector2.Scale(uv, rect.size), n, fold, radius);
                    angles[j * (Columns + 1) + i] = curl.Angle;
                    vh.AddVert(curl.Position, Shade(curl.Angle), uv);
                }
            }

            // 三角形ごとに、表と裏のどちらを向いているかで振り分ける
            bool front = layer == Layer.Front;
            for (int j = 0; j < Rows; j++)
            {
                for (int i = 0; i < Columns; i++)
                {
                    int a = j * (Columns + 1) + i, b = a + 1, c = a + Columns + 2, d = a + Columns + 1;
                    AddIfFacing(vh, a, b, c, front);
                    AddIfFacing(vh, a, c, d, front);
                }
            }
        }

        void AddIfFacing(VertexHelper vh, int a, int b, int c, bool front)
        {
            float average = (angles[a] + angles[b] + angles[c]) / 3f;
            if (average < Mathf.PI * 0.5f == front) vh.AddTriangle(a, b, c);
        }

        // 表面は丸まるほど暗く、裏面は丸まりの頂点を明るくして円筒らしく見せる
        Color32 Shade(float angle)
        {
            float shade = layer == Layer.Front
                ? Mathf.Lerp(1f, FrontDarkest, Mathf.Sin(Mathf.Min(angle, Mathf.PI * 0.5f)))
                : angle < Mathf.PI ? Mathf.Lerp(BackFlat, 1f, Mathf.Sin(angle)) : BackFlat;
            var c = color * shade;
            c.a = color.a;
            return c;
        }

        // 丸まりの外側(折り目 + R)から、折り目と平行なぼかした帯を下のページに落とす
        void BuildShadow(VertexHelper vh, Rect rect, Vector2 n, float fold, float radius)
        {
            var along = new Vector2(-n.y, n.x);
            float center = Vector2.Dot(rect.center, along);
            float length = (rect.width + rect.height) * 1.5f;
            float near = fold + radius, far = near + radius * ShadowWidth;

            Color32 dark = new Color(Palette.Ink.r, Palette.Ink.g, Palette.Ink.b, ShadowAlpha);
            Color32 clear = new Color(Palette.Ink.r, Palette.Ink.g, Palette.Ink.b, 0f);
            vh.AddVert(n * near + along * (center - length), dark, Vector2.zero);
            vh.AddVert(n * near + along * (center + length), dark, Vector2.zero);
            vh.AddVert(n * far + along * (center + length), clear, Vector2.zero);
            vh.AddVert(n * far + along * (center - length), clear, Vector2.zero);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(0, 2, 3);
        }
    }
}
