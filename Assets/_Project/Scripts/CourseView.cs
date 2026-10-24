using System;
using System.Collections.Generic;
using UnityEngine;

namespace SkipRun
{
    // Course のデータを、鉛筆と蛍光ペンの絵で描く(02_design 6.55)。
    // カメラに映るチャンクだけを生成し、外れたら破棄する
    public class CourseView : MonoBehaviour
    {
        // 描画順(主人公は 9〜14。地面は主人公より手前なので、穴に落ちると隠れる)
        const int OrderHoleFill = -5;
        const int OrderHighlighter = 5, OrderFill = 6, OrderOutline = 7;
        const int OrderGroundFill = 20, OrderHatch = 21, OrderGroundLine = 22;

        const float GroundLineWidth = 0.09f;
        const float HatchWidth = 0.03f;
        const float OutlineWidth = 0.05f;
        const float AdOutlineHeight = 14f;
        const float CoinRadius = 0.22f;

        class ChunkView
        {
            public GameObject Root;
            public readonly List<PencilSketch> Sketches = new List<PencilSketch>();
            public readonly List<Mesh> Meshes = new List<Mesh>(); // チャンクと一緒に破棄する
        }

        Course course;
        Func<int, bool> isCollected;
        int boilFrame;
        readonly Dictionary<int, ChunkView> chunkViews = new Dictionary<int, ChunkView>();
        readonly Dictionary<int, GameObject> coinObjects = new Dictionary<int, GameObject>();
        // チャンク用とコイン用で分ける(RemoveChunk はチャンクの列挙中に呼ばれる)
        readonly List<int> chunkRemoveBuffer = new List<int>();
        readonly List<int> coinRemoveBuffer = new List<int>();

        public void Init(Course course, Func<int, bool> isCollected)
        {
            Clear();
            this.course = course;
            this.isCollected = isCollected;
        }

        public void Refresh(float xMin, float xMax, float time)
        {
            int first = Course.ChunkIndexAt(xMin);
            int last = Course.ChunkIndexAt(xMax);

            chunkRemoveBuffer.Clear();
            foreach (var index in chunkViews.Keys)
            {
                if (index < first || index > last) chunkRemoveBuffer.Add(index);
            }
            foreach (var index in chunkRemoveBuffer) RemoveChunk(index);

            boilFrame = PencilLine.BoilFrame(time);
            for (int i = first; i <= last; i++)
            {
                if (!chunkViews.ContainsKey(i)) chunkViews[i] = Build(course.GetChunk(i));
            }

            // 線の揺れ(VISUAL-18)。PencilSketch はコマが変わったときだけ描き直す
            foreach (var view in chunkViews.Values)
            {
                foreach (var sketch in view.Sketches) sketch.Refresh(boilFrame);
            }
        }

        public void HideCoin(int id)
        {
            if (coinObjects.TryGetValue(id, out var coin)) coin.SetActive(false);
        }

        void Clear()
        {
            foreach (var view in chunkViews.Values) DestroyView(view);
            chunkViews.Clear();
            coinObjects.Clear();
        }

        void RemoveChunk(int index)
        {
            DestroyView(chunkViews[index]);
            chunkViews.Remove(index);

            coinRemoveBuffer.Clear();
            foreach (var id in coinObjects.Keys)
            {
                if (id / 1000 == index) coinRemoveBuffer.Add(id);
            }
            foreach (var id in coinRemoveBuffer) coinObjects.Remove(id);
        }

        static void DestroyView(ChunkView view)
        {
            foreach (var mesh in view.Meshes) Destroy(mesh);
            Destroy(view.Root);
        }

        ChunkView Build(Chunk chunk)
        {
            var view = new ChunkView { Root = new GameObject($"Chunk {chunk.Index}") };
            view.Root.transform.SetParent(transform, false);
            var sketch = NewSketch(view, view.Root.transform);
            int id = chunk.Index * 997;

            // 穴の部分を飛ばして地面を並べる(穴は X 順に生成されている)
            float groundStart = chunk.Start;
            foreach (var item in chunk.Items)
            {
                switch (item.Type)
                {
                    case ItemType.Hole:
                        AddGround(view, sketch, groundStart, item.X, ref id);
                        AddHole(view.Root.transform, sketch, item, ref id);
                        groundStart = item.X + item.Width;
                        break;
                    case ItemType.Block:
                        AddBlock(sketch, item, ref id);
                        break;
                    case ItemType.Coin:
                        if (!isCollected(item.Id)) coinObjects[item.Id] = AddCoin(view, item);
                        break;
                    case ItemType.AdWall:
                        AddAdWall(view.Root.transform, sketch, item, ref id);
                        break;
                }
            }
            AddGround(view, sketch, groundStart, chunk.End, ref id);

            if (course.IsBonusChunk(chunk.Index)) AddBonusHighlight(sketch, chunk, ref id);
            return view;
        }

        // ---------- 地面(VISUAL-12)----------

        static void AddGround(ChunkView view, PencilSketch sketch, float x0, float x1, ref int id)
        {
            if (x1 - x0 < 0.01f) return;
            float width = x1 - x0 + 0.02f; // チャンクの継ぎ目に隙間が出ないよう少し重ねる
            Shapes.Rect(view.Root.transform, "GroundFill", new Vector2((x0 + x1) * 0.5f, -Tuning.GroundDepth * 0.5f),
                new Vector2(width, Tuning.GroundDepth), Palette.GroundFill, OrderGroundFill);
            sketch.AddStroke(new List<Vector2> { new Vector2(x0, 0f), new Vector2(x1, 0f) },
                GroundLineWidth, Palette.Ink, OrderGroundLine, id++);
            AddHatching(view, CourseSketch.HatchStrokes(x0, x1, id++));
        }

        // 短い斜線をまとめて1つのメッシュにする(1本の線でつなぐとノコギリの歯に見えるため)
        static void AddHatching(ChunkView view, List<(Vector2 top, Vector2 bottom)> strokes)
        {
            if (strokes.Count == 0) return;
            var vertices = new List<Vector3>(strokes.Count * 4);
            var colors = new List<Color32>(strokes.Count * 4);
            var triangles = new List<int>(strokes.Count * 6);
            Color32 color = WithAlpha(Palette.Ink, 0.35f);
            foreach (var (top, bottom) in strokes)
            {
                var side = Vector2.Perpendicular((top - bottom).normalized) * (HatchWidth * 0.5f);
                int i = vertices.Count;
                vertices.Add(bottom - side);
                vertices.Add(bottom + side);
                vertices.Add(top + side);
                vertices.Add(top - side);
                for (int k = 0; k < 4; k++) colors.Add(color);
                triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            var mesh = new Mesh { name = "Hatching" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            view.Meshes.Add(mesh);

            var go = new GameObject("Hatching");
            go.transform.SetParent(view.Root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = PencilSketch.Material;
            renderer.sortingOrder = OrderHatch;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        // ---------- 穴(VISUAL-14)----------

        static void AddHole(Transform parent, PencilSketch sketch, CourseItem hole, ref int id)
        {
            // 下のページがのぞいている:少し暗い紙
            var dark = Palette.Paper * 0.88f;
            dark.a = 1f;
            Shapes.Rect(parent, "HoleFill", new Vector2(hole.X + hole.Width * 0.5f, -Tuning.GroundDepth * 0.5f),
                new Vector2(hole.Width, Tuning.GroundDepth), dark, OrderHoleFill);
            sketch.AddStroke(CourseSketch.TornEdge(hole.X, 0f, -Tuning.GroundDepth, id), OutlineWidth, Palette.Ink, OrderGroundLine, id++);
            sketch.AddStroke(CourseSketch.TornEdge(hole.X + hole.Width, 0f, -Tuning.GroundDepth, id), OutlineWidth, Palette.Ink, OrderGroundLine, id++);
        }

        // ---------- ブロック(VISUAL-13)----------

        static void AddBlock(PencilSketch sketch, CourseItem block, ref int id)
        {
            var rect = new Rect(block.X, 0f, block.Width, block.Height);
            sketch.AddStroke(CourseSketch.RectOutline(rect), 0.12f, WithAlpha(Palette.Block, 0.9f), OrderHighlighter, id++, grain: false);
            sketch.AddStroke(CourseSketch.Scribble(rect, block.Id), 0.04f, WithAlpha(Palette.Ink, 0.85f), OrderFill, id++, grain: false);
            sketch.AddStroke(CourseSketch.RectOutline(rect), OutlineWidth, Palette.Ink, OrderOutline, id++);
        }

        // ---------- コイン(VISUAL-16)。取ったら消せるように1枚ずつ子オブジェクトにする ----------

        GameObject AddCoin(ChunkView view, CourseItem coin)
        {
            var go = new GameObject("Coin");
            go.transform.SetParent(view.Root.transform, false);
            var center = new Vector2(coin.X + coin.Width * 0.5f, coin.Y);
            var sketch = NewSketch(view, go.transform);
            int id = coin.Id * 13;

            Shapes.Disc(go.transform, "Fill", center, CoinRadius * 2f, Palette.Coin, OrderFill);
            sketch.AddStroke(CourseSketch.CircleOutline(center, CoinRadius, coin.Id), 0.035f, Palette.Ink, OrderOutline, id++);
            // きらめき:右上に短い線を3本
            foreach (float angle in new[] { 20f, 50f, 80f })
            {
                var dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                sketch.AddStroke(new List<Vector2> { center + dir * 0.3f, center + dir * 0.42f }, 0.025f, Palette.Ink, OrderOutline, id++, grain: false);
            }
            return go;
        }

        // ---------- AD 壁(VISUAL-15)----------

        static void AddAdWall(Transform parent, PencilSketch sketch, CourseItem wall, ref int id)
        {
            float cx = wall.X + wall.Width * 0.5f;
            Shapes.Rect(parent, "Note", new Vector2(cx, wall.Height * 0.5f), new Vector2(wall.Width, wall.Height), Palette.Ad, OrderHighlighter);
            // 右の端の濃い帯で、紙が少し浮いて見えるようにする
            var shade = Palette.Ad * 0.85f;
            shade.a = 1f;
            const float band = 0.15f;
            Shapes.Rect(parent, "NoteShade", new Vector2(wall.X + wall.Width - band * 0.5f, wall.Height * 0.5f),
                new Vector2(band, wall.Height), shade, OrderFill);

            sketch.AddStroke(CourseSketch.RectOutline(new Rect(wall.X, 0f, wall.Width, AdOutlineHeight)), OutlineWidth, Palette.Ink, OrderOutline, id++);
            Shapes.Label(parent, "AD", new Vector2(cx, 1.4f), 0.7f, Palette.Ink, OrderOutline);
            // 鉛筆の ▶▶
            for (int i = 0; i < 2; i++)
            {
                float x = cx - 0.3f + i * 0.32f;
                sketch.AddStroke(new List<Vector2>
                {
                    new Vector2(x, 2.75f), new Vector2(x + 0.26f, 3f), new Vector2(x, 3.25f), new Vector2(x, 2.75f),
                }, 0.04f, Palette.Ink, OrderOutline, id++);
            }
        }

        // ---------- ボーナス区間(VISUAL-17)----------

        static void AddBonusHighlight(PencilSketch sketch, Chunk chunk, ref int id)
        {
            float x0 = float.MaxValue, x1 = float.MinValue;
            foreach (var item in chunk.Items)
            {
                x0 = Mathf.Min(x0, item.X);
                x1 = Mathf.Max(x1, item.X + item.Width);
            }
            if (x0 > x1) return;
            sketch.AddStroke(new List<Vector2> { new Vector2(x0 - 0.5f, 0.05f), new Vector2(x1 + 0.5f, 0.05f) },
                0.3f, WithAlpha(Palette.Coin, 0.7f), OrderHatch, id++, grain: false);
        }

        static PencilSketch NewSketch(ChunkView view, Transform parent)
        {
            var sketch = new GameObject("Sketch").AddComponent<PencilSketch>();
            sketch.transform.SetParent(parent, false);
            view.Sketches.Add(sketch);
            return sketch;
        }

        static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
