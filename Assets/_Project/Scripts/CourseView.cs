using System;
using System.Collections.Generic;
using UnityEngine;

namespace SkipRun
{
    // Course のデータを画面に描く。カメラに映るチャンクだけを生成し、外れたら破棄する
    public class CourseView : MonoBehaviour
    {
        const int OrderBack = 5;
        const int OrderGround = 20;

        Course course;
        Func<int, bool> isCollected;
        readonly Dictionary<int, GameObject> chunkObjects = new Dictionary<int, GameObject>();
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

        public void Refresh(float xMin, float xMax)
        {
            int first = Course.ChunkIndexAt(xMin);
            int last = Course.ChunkIndexAt(xMax);

            chunkRemoveBuffer.Clear();
            foreach (var index in chunkObjects.Keys)
            {
                if (index < first || index > last) chunkRemoveBuffer.Add(index);
            }
            foreach (var index in chunkRemoveBuffer) RemoveChunk(index);

            for (int i = first; i <= last; i++)
            {
                if (!chunkObjects.ContainsKey(i)) chunkObjects[i] = Build(course.GetChunk(i));
            }
        }

        public void HideCoin(int id)
        {
            if (coinObjects.TryGetValue(id, out var coin)) coin.SetActive(false);
        }

        void Clear()
        {
            foreach (var go in chunkObjects.Values) Destroy(go);
            chunkObjects.Clear();
            coinObjects.Clear();
        }

        void RemoveChunk(int index)
        {
            Destroy(chunkObjects[index]);
            chunkObjects.Remove(index);

            coinRemoveBuffer.Clear();
            foreach (var id in coinObjects.Keys)
            {
                if (id / 1000 == index) coinRemoveBuffer.Add(id);
            }
            foreach (var id in coinRemoveBuffer) coinObjects.Remove(id);
        }

        GameObject Build(Chunk chunk)
        {
            var root = new GameObject($"Chunk {chunk.Index}").transform;
            root.SetParent(transform, false);

            // 穴の部分を飛ばして地面を並べる(穴は X 順に生成されている)
            float groundStart = chunk.Start;
            foreach (var item in chunk.Items)
            {
                switch (item.Type)
                {
                    case ItemType.Hole:
                        AddGround(root, groundStart, item.X);
                        groundStart = item.X + item.Width;
                        break;
                    case ItemType.Block:
                        Shapes.Rect(root, "Block", new Vector2(item.X + item.Width * 0.5f, item.Height * 0.5f),
                            new Vector2(item.Width, item.Height), Palette.Block, OrderBack);
                        break;
                    case ItemType.Coin:
                        if (!isCollected(item.Id))
                        {
                            var coin = Shapes.Disc(root, "Coin", new Vector2(item.X + item.Width * 0.5f, item.Y),
                                item.Width * 0.9f, Palette.Coin, OrderBack + 1);
                            coinObjects[item.Id] = coin.gameObject;
                        }
                        break;
                    case ItemType.AdWall:
                        BuildAdWall(root, item);
                        break;
                }
            }
            AddGround(root, groundStart, chunk.End);
            return root.gameObject;
        }

        static void AddGround(Transform parent, float x0, float x1)
        {
            if (x1 - x0 < 0.01f) return;
            float width = x1 - x0 + 0.02f; // チャンクの継ぎ目に隙間が出ないよう少し重ねる
            float cx = (x0 + x1) * 0.5f;
            Shapes.Rect(parent, "GroundFill", new Vector2(cx, -Tuning.GroundDepth * 0.5f), new Vector2(width, Tuning.GroundDepth), Palette.GroundFill, OrderGround);
            Shapes.Rect(parent, "GroundLine", new Vector2(cx, -0.06f), new Vector2(width, 0.12f), Palette.Ink, OrderGround + 1);
        }

        static void BuildAdWall(Transform parent, CourseItem item)
        {
            float cx = item.X + item.Width * 0.5f;
            Shapes.Rect(parent, "AdWall", new Vector2(cx, item.Height * 0.5f), new Vector2(item.Width, item.Height), Palette.Ad, OrderBack);
            Shapes.Label(parent, "AD", new Vector2(cx, 1.4f), 0.7f, Palette.Ink, OrderBack + 1);
            Shapes.Arrow(parent, "Skip1", new Vector2(cx - 0.18f, 3f), new Vector2(0.4f, 0.5f), Palette.Ink, OrderBack + 1);
            Shapes.Arrow(parent, "Skip2", new Vector2(cx + 0.18f, 3f), new Vector2(0.4f, 0.5f), Palette.Ink, OrderBack + 1);
        }
    }
}
