using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SkipRun
{
    // UI の上に描く鉛筆の線(02_design 6.58)。座標は UI の単位(基準解像度の px)。
    // 揺れは PencilLine を 100 px = 1 unit に換算して使い、コマが変わったときだけ作り直す(UI-12)
    [RequireComponent(typeof(CanvasRenderer))]
    public class UIPencilLine : MaskableGraphic
    {
        const float PixelsPerUnit = 100f;
        const float WobblePixels = 2.4f;
        const float DashOn = 12f, DashOff = 9f;

        readonly List<Vector2> controls = new List<Vector2>();
        readonly List<Vector2> unitControls = new List<Vector2>();
        readonly List<Vector3> points = new List<Vector3>();
        float lineWidth = 5f;
        int lineId;
        bool dashed;
        float drawRatio = 1f;
        int frame;

        public void SetPath(IEnumerable<Vector2> path, float width, int id, bool dashedLine = false)
        {
            controls.Clear();
            controls.AddRange(path);
            lineWidth = width;
            lineId = id;
            dashed = dashedLine;
            raycastTarget = false;
            SetVerticesDirty();
        }

        // 線の始まりから、全体のこの割合までだけ描く(残り時間の線など)
        public void SetDrawRatio(float ratio)
        {
            ratio = Mathf.Clamp01(ratio);
            if (Mathf.Approximately(ratio, drawRatio)) return;
            drawRatio = ratio;
            SetVerticesDirty();
        }

        void Update()
        {
            int f = PencilLine.BoilFrame(Time.unscaledTime);
            if (f == frame) return;
            frame = f;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (controls.Count < 2 || drawRatio <= 0f) return;

            unitControls.Clear();
            foreach (var c in controls) unitControls.Add(c / PixelsPerUnit);
            PencilLine.Build(unitControls, WobblePixels / PixelsPerUnit, lineId, frame, points);

            float total = 0f;
            for (int i = 1; i < points.Count; i++) total += Vector3.Distance(points[i - 1], points[i]);
            float limit = total * drawRatio * PixelsPerUnit;

            Color32 c32 = color;
            float walked = 0f;
            for (int i = 1; i < points.Count && walked < limit; i++)
            {
                Vector2 a = points[i - 1] * PixelsPerUnit, b = points[i] * PixelsPerUnit;
                float length = Vector2.Distance(a, b);
                if (length < 1e-4f) continue;
                if (walked + length > limit) b = a + (b - a) * ((limit - walked) / length);
                bool visible = !dashed || (walked % (DashOn + DashOff)) < DashOn;
                walked += length;
                if (visible) AddSegment(vh, a, b, c32);
            }
        }

        // 区間ごとの四角。両端を線の太さの半分だけ伸ばし、つなぎ目の隙間を埋める
        void AddSegment(VertexHelper vh, Vector2 a, Vector2 b, Color32 c)
        {
            var dir = (b - a).normalized;
            var side = new Vector2(-dir.y, dir.x) * (lineWidth * 0.5f);
            a -= dir * (lineWidth * 0.5f);
            b += dir * (lineWidth * 0.5f);
            int i = vh.currentVertCount;
            vh.AddVert(a - side, c, Vector2.zero);
            vh.AddVert(a + side, c, Vector2.zero);
            vh.AddVert(b + side, c, Vector2.zero);
            vh.AddVert(b - side, c, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }
    }

    // 塗りつぶした凸多角形(紙のカード、ゲージの紙、付せん、しおりなど)
    [RequireComponent(typeof(CanvasRenderer))]
    public class UIPolygon : MaskableGraphic
    {
        readonly List<Vector2> corners = new List<Vector2>();

        public void SetCorners(IEnumerable<Vector2> points)
        {
            corners.Clear();
            corners.AddRange(points);
            raycastTarget = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (corners.Count < 3) return;
            Color32 c = color;
            foreach (var p in corners) vh.AddVert(p, c, Vector2.zero);
            for (int i = 1; i < corners.Count - 1; i++) vh.AddTriangle(0, i, i + 1);
        }
    }

    // パラパラ漫画の束の小口:左から進み具合の分だけ、ページの端の細い縦線を並べる(UI-03)
    [RequireComponent(typeof(CanvasRenderer))]
    public class FlipbookEdgeGraphic : MaskableGraphic
    {
        const float EdgeWidth = 1.8f;
        float progress = -1f;

        public void SetProgress(float value)
        {
            if (Mathf.Approximately(value, progress)) return;
            progress = value;
            raycastTarget = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = GetPixelAdjustedRect();
            int count = HudMath.EdgeCount(rect.width, progress);
            for (int i = 0; i < count; i++)
            {
                float x = rect.xMin + (i + 0.5f) * HudMath.EdgeSpacing;
                float top = rect.yMin + HudMath.EdgeLength(i, rect.height);
                var c = color;
                c.a *= 0.6f + 0.4f * (PencilLine.Noise(i, 1, 0, 9) * 0.5f + 0.5f);
                Color32 c32 = c;
                int v = vh.currentVertCount;
                vh.AddVert(new Vector3(x - EdgeWidth * 0.5f, rect.yMin), c32, Vector2.zero);
                vh.AddVert(new Vector3(x - EdgeWidth * 0.5f, top), c32, Vector2.zero);
                vh.AddVert(new Vector3(x + EdgeWidth * 0.5f, top), c32, Vector2.zero);
                vh.AddVert(new Vector3(x + EdgeWidth * 0.5f, rect.yMin), c32, Vector2.zero);
                vh.AddTriangle(v, v + 1, v + 2);
                vh.AddTriangle(v, v + 2, v + 3);
            }
        }
    }
}
