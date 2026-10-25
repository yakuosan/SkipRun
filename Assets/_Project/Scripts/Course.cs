using System.Collections.Generic;
using UnityEngine;

namespace SkipRun
{
    public enum ItemType { Block, Hole, Coin, AdWall }

    public struct CourseItem
    {
        public ItemType Type;
        public int Id;
        public float X;      // 左端
        public float Width;
        public float Height; // Block / AdWall の高さ
        public float Y;      // Coin の中心の高さ
    }

    public class Chunk
    {
        public int Index;
        public float Start;
        public float End => Start + Tuning.ChunkLength;
        public readonly List<CourseItem> Items = new List<CourseItem>();
    }

    // シード値から決まるコース。同じシード・同じチャンク番号なら必ず同じ形になる
    public class Course
    {
        readonly int seed;
        readonly Dictionary<int, Chunk> chunks = new Dictionary<int, Chunk>();

        public int Seed => seed;

        public Course(int seed)
        {
            this.seed = seed;
        }

        public static int ChunkIndexAt(float x) => Mathf.FloorToInt(x / Tuning.ChunkLength);

        public Chunk GetChunk(int index)
        {
            if (chunks.TryGetValue(index, out var chunk)) return chunk;
            // 障害物の間隔は前のチャンクの最後の障害物から数えるので、まだ作っていない前のチャンクから順に作る
            int first = index;
            while (first > 0 && !chunks.ContainsKey(first - 1)) first--;
            for (int i = first; i <= index; i++) chunks[i] = Generate(i);
            return chunks[index];
        }

        public IEnumerable<CourseItem> ItemsInRange(float xMin, float xMax)
        {
            for (int i = ChunkIndexAt(xMin); i <= ChunkIndexAt(xMax); i++)
            {
                foreach (var item in GetChunk(i).Items)
                {
                    if (item.X < xMax && item.X + item.Width > xMin) yield return item;
                }
            }
        }

        // 足の左右どちらかが地面に乗っていれば立てる
        public bool HasGround(float x, float halfWidth) => IsGroundAt(x - halfWidth) || IsGroundAt(x + halfWidth);

        bool IsGroundAt(float x)
        {
            foreach (var item in GetChunk(ChunkIndexAt(x)).Items)
            {
                if (item.Type == ItemType.Hole && x >= item.X && x <= item.X + item.Width) return false;
            }
            return true;
        }

        public bool HitsObstacle(float x, float y)
        {
            foreach (var item in ItemsInRange(x - Tuning.PlayerHalfWidth, x + Tuning.PlayerHalfWidth))
            {
                if ((item.Type == ItemType.Block || item.Type == ItemType.AdWall) && y < item.Height) return true;
            }
            return false;
        }

        public float DistanceToNextAdWall(float x)
        {
            int first = ChunkIndexAt(x);
            for (int i = first; i <= first + 3; i++)
            {
                foreach (var item in GetChunk(i).Items)
                {
                    if (item.Type == ItemType.AdWall && item.X + item.Width > x) return item.X - x;
                }
            }
            return float.PositiveInfinity;
        }

        // 次のブロックか穴までの距離(ONB-02)。障害物の上にいるときは 0
        public float DistanceToNextObstacle(float x)
        {
            int first = ChunkIndexAt(x);
            for (int i = first; i <= first + 3; i++)
            {
                foreach (var item in GetChunk(i).Items)
                {
                    if ((item.Type == ItemType.Block || item.Type == ItemType.Hole) && item.X + item.Width > x)
                        return Mathf.Max(0f, item.X - x);
                }
            }
            return float.PositiveInfinity;
        }

        Chunk Generate(int index)
        {
            var chunk = new Chunk { Index = index, Start = index * Tuning.ChunkLength };
            if (index < Tuning.SafeChunks) return chunk;

            var rng = new System.Random(unchecked(seed * 486187739 + index * 16777619));
            int nextId = index * 1000;

            if (IsAdChunk(index))
            {
                // AD 壁のチャンクは壁だけ。助走を取れるように他は置かない
                chunk.Items.Add(new CourseItem
                {
                    Type = ItemType.AdWall,
                    Id = nextId,
                    X = chunk.Start + Tuning.ChunkLength * 0.5f,
                    Width = 1.2f,
                    Height = 30f,
                });
                return chunk;
            }

            if (IsAdChunk(index + 1))
            {
                // ボーナス区間:走っているだけでゲージ1つ分のコインが取れる(COURSE-11)
                AddCoinLine(chunk, ref nextId, chunk.Start + Tuning.ChunkLength * 0.5f, Tuning.CoinsPerGauge, 0.8f);
                return chunk;
            }

            // カーソルは前のチャンクの最後の障害物の終わりから始める(チャンクの境目で間隔が空きすぎないように)
            float x = PreviousObstacleEnd(index);
            while (true)
            {
                // 難しさは「その場所に着く時刻」で決める(序盤はやさしく、RampTime かけて上げる)
                float difficulty = Difficulty(x);
                // 間隔と穴の幅は「速度 × 秒数」で決めるので、速くなっても着地→再ジャンプが間に合う
                float speed = Timeline.SpeedAtDistance(x);
                float gap = speed * Range(rng, Mathf.Lerp(Tuning.GapEasyMin, Tuning.GapHardMin, difficulty), Mathf.Lerp(Tuning.GapEasyMax, Tuning.GapHardMax, difficulty));
                // 序盤は猶予の大きい穴を多めにする
                bool isHole = rng.NextDouble() < Mathf.Lerp(Tuning.HoleRateEasy, Tuning.HoleRateHard, difficulty);
                // 障害物ごとの厳しさ。難しくなるほど、やさしい障害物も減る
                float hardness = Range(rng, 0.5f * difficulty, difficulty);
                float width = isHole
                    ? Mathf.Max(1.5f, speed * Mathf.Lerp(Tuning.HoleAirMin, Tuning.HoleAirMax, hardness))
                    : Mathf.Lerp(0.8f, Tuning.BlockWidthMax, hardness);
                // 障害物はチャンクの中に収める(当たり判定は位置のチャンクだけを見るため)
                float obstacleX = Mathf.Max(x + gap, chunk.Start);
                if (obstacleX + width > chunk.End) break;

                if (rng.NextDouble() < 0.55)
                {
                    // コインも、このチャンクの中に収まるときだけ置く
                    int count = rng.Next(3, 6);
                    float center = (Mathf.Max(x, chunk.Start) + obstacleX) * 0.5f;
                    if (center - CoinLineHalfLength(count) >= chunk.Start) AddCoinLine(chunk, ref nextId, center, count, 0.8f);
                }
                x = obstacleX;

                if (isHole)
                {
                    chunk.Items.Add(new CourseItem { Type = ItemType.Hole, Id = nextId++, X = x, Width = width });
                }
                else
                {
                    float height = rng.NextDouble() < Tuning.HighBlockRate * difficulty ? 1.3f : 0.8f;
                    chunk.Items.Add(new CourseItem { Type = ItemType.Block, Id = nextId++, X = x, Width = width, Height = height });
                    if (rng.NextDouble() < 0.3)
                    {
                        AddCoinLine(chunk, ref nextId, x + width * 0.5f, 1, height + 1f);
                    }
                }
                x += width;
            }
            return chunk;
        }

        // 0(やさしい)〜1(いちばん難しい)。EasyTime までは 0
        public static float Difficulty(float x) =>
            Mathf.Clamp01((Timeline.TimeAtDistance(x) - Tuning.EasyTime) / Tuning.RampTime);

        // AD 壁の直前のボーナス区間か(COURSE-11)
        public bool IsBonusChunk(int index) => index >= Tuning.SafeChunks && IsAdChunk(index + 1);

        // AD 壁はグループ(AdGroupSize チャンク)ごとに1つ。グループ内の位置はランダム
        bool IsAdChunk(int index)
        {
            if (index < Tuning.AdFirstChunk) return false;
            int relative = index - Tuning.AdFirstChunk;
            int group = relative / Tuning.AdGroupSize;
            var rng = new System.Random(unchecked(seed * 31 + group * 7919));
            return relative % Tuning.AdGroupSize == rng.Next(0, 4);
        }

        // それより前のチャンクで最後の障害物(ブロック・穴・AD 壁)の終わり。障害物のないチャンクはさかのぼる。
        // 見つからなければこのチャンクの先頭
        float PreviousObstacleEnd(int index)
        {
            for (int i = index - 1; i >= Mathf.Max(0, index - 4); i--)
            {
                if (!chunks.TryGetValue(i, out var prev)) break;
                float end = float.NegativeInfinity;
                foreach (var item in prev.Items)
                {
                    if (item.Type != ItemType.Coin) end = Mathf.Max(end, item.X + item.Width);
                }
                if (!float.IsNegativeInfinity(end)) return end;
            }
            return index * Tuning.ChunkLength;
        }

        const float CoinSpacing = 0.7f;
        const float CoinSize = 0.5f;
        static float CoinLineHalfLength(int count) => (count - 1) * 0.5f * CoinSpacing + CoinSize * 0.5f;

        static void AddCoinLine(Chunk chunk, ref int nextId, float centerX, int count, float y)
        {
            const float spacing = CoinSpacing;
            const float size = CoinSize;
            for (int i = 0; i < count; i++)
            {
                float cx = centerX + (i - (count - 1) * 0.5f) * spacing;
                chunk.Items.Add(new CourseItem { Type = ItemType.Coin, Id = nextId++, X = cx - size * 0.5f, Width = size, Y = y });
            }
        }

        static float Range(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);
    }
}
