using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace SkipRun.Tests
{
    // 要件 COURSE-01〜12 / 設計 4章「コース生成」、5章「当たり判定」
    public class CourseTests
    {
        // 生成はランダムなので、複数のシードと十分なチャンク数で確かめる
        static readonly int[] Seeds = { 1, 42, 12345, -987654, int.MaxValue, int.MinValue };
        const int ChunkCount = 200;

        static IEnumerable<Chunk> Chunks(Course course, int count = ChunkCount)
        {
            for (int i = 0; i < count; i++) yield return course.GetChunk(i);
        }

        static IEnumerable<CourseItem> Items(Course course, ItemType type) =>
            Chunks(course).SelectMany(c => c.Items).Where(item => item.Type == type);

        static bool IsObstacle(CourseItem item) =>
            item.Type == ItemType.Block || item.Type == ItemType.Hole || item.Type == ItemType.AdWall;

        static bool IsAdChunk(Chunk chunk) => chunk.Items.Any(item => item.Type == ItemType.AdWall);

        // ---------- COURSE-01 決定論 ----------

        [Test]
        public void COURSE_01_同じシードからは同じコースができる([ValueSource(nameof(Seeds))] int seed)
        {
            var a = new Course(seed);
            var b = new Course(seed);
            // b は逆順に生成して、生成の順番に左右されないことも確かめる
            for (int i = ChunkCount - 1; i >= 0; i--) b.GetChunk(i);

            for (int i = 0; i < ChunkCount; i++)
            {
                CollectionAssert.AreEqual(a.GetChunk(i).Items, b.GetChunk(i).Items, $"chunk {i}");
            }
        }

        [Test]
        public void COURSE_01_違うシードからは違うコースができる()
        {
            var a = Chunks(new Course(1)).SelectMany(c => c.Items).ToList();
            var b = Chunks(new Course(2)).SelectMany(c => c.Items).ToList();
            CollectionAssert.AreNotEqual(a, b);
        }

        // ---------- COURSE-03 安全チャンク ----------

        [Test]
        public void COURSE_03_最初のチャンクには何も置かない([ValueSource(nameof(Seeds))] int seed)
        {
            var course = new Course(seed);
            for (int i = 0; i < Tuning.SafeChunks; i++)
            {
                Assert.That(course.GetChunk(i).Items, Is.Empty, $"chunk {i}");
            }
        }

        // ---------- COURSE-04 / 05 公平さ ----------

        [Test]
        public void COURSE_04_障害物どうしの間隔は速度の0_9秒分以上ある([ValueSource(nameof(Seeds))] int seed)
        {
            var obstacles = Chunks(new Course(seed)).SelectMany(c => c.Items).Where(IsObstacle).OrderBy(o => o.X).ToList();
            for (int i = 1; i < obstacles.Count; i++)
            {
                var prev = obstacles[i - 1];
                float prevEnd = prev.X + prev.Width;
                float gap = obstacles[i].X - prevEnd;
                float required = Timeline.SpeedAtDistance(prevEnd) * 0.9f;
                Assert.That(gap, Is.GreaterThanOrEqualTo(required - 1e-3f),
                    $"{prev.Type}@{prev.X:F1} → {obstacles[i].Type}@{obstacles[i].X:F1}");
            }
        }

        [Test]
        public void COURSE_05_ブロックはすべてジャンプで越えられる([ValueSource(nameof(Seeds))] int seed)
        {
            foreach (var block in Items(new Course(seed), ItemType.Block))
            {
                // y ≥ 高さ でいられる間に進む距離が、ブロックの幅 + 体の幅以上あること
                float v = Timeline.SpeedAtDistance(block.X);
                float discriminant = Tuning.JumpVelocity * Tuning.JumpVelocity - 2f * Tuning.Gravity * block.Height;
                Assert.That(discriminant, Is.GreaterThan(0f), $"高すぎて届かない: {block.Height}");
                float clearSpan = v * 2f * (float)System.Math.Sqrt(discriminant) / Tuning.Gravity;
                Assert.That(clearSpan, Is.GreaterThanOrEqualTo(block.Width + 2f * Tuning.PlayerHalfWidth),
                    $"block@{block.X:F1} h={block.Height}");
            }
        }

        [Test]
        public void COURSE_05_穴はすべてジャンプで越えられる([ValueSource(nameof(Seeds))] int seed)
        {
            float airTime = 2f * Tuning.JumpVelocity / Tuning.Gravity;
            foreach (var hole in Items(new Course(seed), ItemType.Hole))
            {
                float airSpan = Timeline.SpeedAtDistance(hole.X) * airTime;
                Assert.That(airSpan, Is.GreaterThanOrEqualTo(hole.Width), $"hole@{hole.X:F1} w={hole.Width:F2}");
            }
        }

        // ---------- COURSE-06 大きさ ----------

        [Test]
        public void COURSE_06_ブロックの高さと幅と穴の幅が決まった範囲にある([ValueSource(nameof(Seeds))] int seed)
        {
            var course = new Course(seed);
            foreach (var block in Items(course, ItemType.Block))
            {
                Assert.That(block.Height, Is.EqualTo(0.8f).Or.EqualTo(1.3f));
                Assert.That(block.Width, Is.InRange(0.8f, Tuning.BlockWidthMax + 1e-4f), $"block@{block.X:F1}");
            }
            foreach (var hole in Items(course, ItemType.Hole))
            {
                float max = System.Math.Max(1.5f, Timeline.SpeedAtDistance(hole.X) * Tuning.HoleAirMax);
                Assert.That(hole.Width, Is.InRange(1.5f, max + 1e-3f), $"hole@{hole.X:F1}");
            }
        }

        [Test]
        public void COURSE_06_難しさはEasyTimeまで0でRampTimeかけて1になる()
        {
            Assert.That(Course.Difficulty(0f), Is.EqualTo(0f));
            Assert.That(Course.Difficulty(Timeline.Distance(Tuning.EasyTime)), Is.EqualTo(0f).Within(1e-3f));
            Assert.That(Course.Difficulty(Timeline.Distance(Tuning.EasyTime + Tuning.RampTime * 0.5f)), Is.EqualTo(0.5f).Within(1e-3f));
            Assert.That(Course.Difficulty(Timeline.Distance(Tuning.EasyTime + Tuning.RampTime)), Is.EqualTo(1f).Within(1e-3f));
            Assert.That(Course.Difficulty(Timeline.Distance(600f)), Is.EqualTo(1f));
        }

        [Test]
        public void COURSE_06_序盤は低くて細いブロックと狭い穴だけ([ValueSource(nameof(Seeds))] int seed)
        {
            var course = new Course(seed);
            float easyEnd = Timeline.Distance(Tuning.EasyTime);
            foreach (var item in Chunks(course).SelectMany(c => c.Items).Where(i => i.X + i.Width <= easyEnd))
            {
                if (item.Type == ItemType.Block)
                {
                    Assert.That(item.Height, Is.EqualTo(0.8f), $"block@{item.X:F1}");
                    Assert.That(item.Width, Is.EqualTo(0.8f).Within(1e-4f), $"block@{item.X:F1}");
                }
                if (item.Type == ItemType.Hole)
                {
                    float max = System.Math.Max(1.5f, Timeline.SpeedAtDistance(item.X) * Tuning.HoleAirMin);
                    Assert.That(item.Width, Is.LessThanOrEqualTo(max + 1e-3f), $"hole@{item.X:F1}");
                }
            }
        }

        [Test]
        public void COURSE_06_奥ほど障害物が厳しくなる([ValueSource(nameof(Seeds))] int seed)
        {
            // 序盤(EasyTime まで)と、いちばん難しくなった後で、ブロックの幅と高いブロックの割合を比べる
            var course = new Course(seed);
            float easyEnd = Timeline.Distance(Tuning.EasyTime), hardStart = Timeline.Distance(Tuning.EasyTime + Tuning.RampTime);
            var blocks = Chunks(course, 400).SelectMany(c => c.Items).Where(i => i.Type == ItemType.Block).ToList();
            var early = blocks.Where(b => b.X < easyEnd).ToList();
            var late = blocks.Where(b => b.X > hardStart).ToList();
            Assert.That(late.Count, Is.GreaterThan(20), "いちばん難しい区間まで生成できていない");
            Assert.That(late.Average(b => b.Width), Is.GreaterThan(early.Average(b => b.Width) + 1f));
            Assert.That(late.Count(b => b.Height > 1f) / (float)late.Count, Is.GreaterThan(0.4f));
        }

        // ---------- COURSE-07〜09 AD 壁 ----------

        [Test]
        public void COURSE_07_AD壁はグループごとに1つ先頭4チャンクのどれかにある([ValueSource(nameof(Seeds))] int seed)
        {
            var course = new Course(seed);
            var adChunks = Chunks(course).Where(IsAdChunk).Select(c => c.Index).ToList();

            Assert.That(adChunks.All(i => i >= Tuning.AdFirstChunk), Is.True, "AdFirstChunk より前に AD 壁がある");
            int groups = (ChunkCount - Tuning.AdFirstChunk) / Tuning.AdGroupSize;
            for (int g = 0; g < groups; g++)
            {
                int first = Tuning.AdFirstChunk + g * Tuning.AdGroupSize;
                var inGroup = adChunks.Where(i => i >= first && i < first + Tuning.AdGroupSize).ToList();
                Assert.That(inGroup.Count, Is.EqualTo(1), $"group {g}");
                Assert.That(inGroup[0] - first, Is.InRange(0, 3), $"group {g}");
            }
        }

        [Test]
        public void COURSE_08_AD壁のチャンクには中央の壁しかない([ValueSource(nameof(Seeds))] int seed)
        {
            foreach (var chunk in Chunks(new Course(seed)).Where(IsAdChunk))
            {
                Assert.That(chunk.Items.Count, Is.EqualTo(1), $"chunk {chunk.Index}");
                var wall = chunk.Items[0];
                Assert.That(wall.X, Is.EqualTo(chunk.Start + Tuning.ChunkLength * 0.5f).Within(1e-3f));
            }
        }

        [Test]
        public void COURSE_09_AD壁はジャンプで越えられない([ValueSource(nameof(Seeds))] int seed)
        {
            float peak = Tuning.JumpVelocity * Tuning.JumpVelocity / (2f * Tuning.Gravity);
            foreach (var wall in Items(new Course(seed), ItemType.AdWall))
            {
                Assert.That(wall.Height, Is.GreaterThan(peak + Tuning.PlayerHeight));
            }
        }

        // ---------- COURSE-10 コイン ----------

        [Test]
        public void COURSE_10_コインは穴とブロックに重ならない([ValueSource(nameof(Seeds))] int seed)
        {
            var course = new Course(seed);
            var solids = Chunks(course).SelectMany(c => c.Items).Where(i => i.Type == ItemType.Block || i.Type == ItemType.Hole).ToList();
            foreach (var coin in Items(course, ItemType.Coin))
            {
                float cx = coin.X + coin.Width * 0.5f;
                foreach (var solid in solids)
                {
                    bool overX = cx >= solid.X && cx <= solid.X + solid.Width;
                    if (!overX) continue;
                    if (solid.Type == ItemType.Hole) Assert.Fail($"coin@{cx:F1} が穴の上にある");
                    Assert.That(coin.Y, Is.GreaterThan(solid.Height), $"coin@{cx:F1} がブロックに埋まっている");
                }
            }
        }

        [Test]
        public void COURSE_10_ブロックの上以外のコインは走りながら取れる高さにある([ValueSource(nameof(Seeds))] int seed)
        {
            var course = new Course(seed);
            var blocks = Items(course, ItemType.Block).ToList();
            foreach (var coin in Items(course, ItemType.Coin))
            {
                float cx = coin.X + coin.Width * 0.5f;
                if (blocks.Any(b => cx >= b.X && cx <= b.X + b.Width)) continue;
                Assert.That(coin.Y, Is.EqualTo(0.8f).Within(1e-3f));
            }
        }

        [Test]
        public void COURSE_10_アイテムのIDは重複しない([ValueSource(nameof(Seeds))] int seed)
        {
            var ids = Chunks(new Course(seed)).SelectMany(c => c.Items).Select(i => i.Id).ToList();
            Assert.That(ids.Distinct().Count(), Is.EqualTo(ids.Count));
        }

        // ---------- COURSE-11 ボーナス区間(T-17 で実装予定) ----------

        [Test]
        public void COURSE_11_AD壁の直前はコインだけのボーナス区間([ValueSource(nameof(Seeds))] int seed)
        {
            var course = new Course(seed);
            foreach (var adChunk in Chunks(course).Where(IsAdChunk))
            {
                var bonus = course.GetChunk(adChunk.Index - 1);
                Assert.That(bonus.Items.All(i => i.Type == ItemType.Coin), Is.True, $"chunk {bonus.Index} に障害物がある");
                Assert.That(bonus.Items.Count, Is.EqualTo(Tuning.CoinsPerGauge), $"chunk {bonus.Index}");
                foreach (var coin in bonus.Items)
                {
                    // 地面を走っているときの当たり判定 [0, PlayerHeight] に入る高さ
                    Assert.That(coin.Y, Is.InRange(0f, Tuning.PlayerHeight));
                }
            }
        }

        [Test]
        public void VISUAL_17_ボーナス区間はAD壁の直前のチャンク([ValueSource(nameof(Seeds))] int seed)
        {
            var course = new Course(seed);
            for (int i = 0; i < ChunkCount; i++)
            {
                bool nextIsAd = IsAdChunk(course.GetChunk(i + 1));
                Assert.That(course.IsBonusChunk(i), Is.EqualTo(nextIsAd && i >= Tuning.SafeChunks), $"chunk {i}");
            }
        }

        // ---------- 当たり判定(設計 5章)----------

        static Course CourseWithFirstItem(ItemType type, out CourseItem item)
        {
            foreach (int seed in Seeds)
            {
                var course = new Course(seed);
                foreach (var candidate in Items(course, type))
                {
                    item = candidate;
                    return course;
                }
            }
            Assert.Fail($"{type} が生成されなかった");
            item = default;
            return null;
        }

        [Test]
        public void MISS_01_ブロックに重なると当たる()
        {
            var course = CourseWithFirstItem(ItemType.Block, out var block);
            float x = block.X + block.Width * 0.5f;
            Assert.That(course.HitsObstacle(x, 0f), Is.True);
            Assert.That(course.HitsObstacle(x, block.Height + 0.01f), Is.False, "ブロックより上なら当たらない");
            Assert.That(course.HitsObstacle(block.X - Tuning.PlayerHalfWidth - 0.01f, 0f), Is.False, "手前なら当たらない");
        }

        [Test]
        public void MISS_01_AD壁に重なると当たる()
        {
            var course = CourseWithFirstItem(ItemType.AdWall, out var wall);
            Assert.That(course.HitsObstacle(wall.X + wall.Width * 0.5f, 2.5f), Is.True);
        }

        [Test]
        public void MOVE_06_穴の中央には地面がなく片足が乗っていれば地面がある()
        {
            var course = CourseWithFirstItem(ItemType.Hole, out var hole);
            const float foot = Tuning.PlayerHalfWidth * 0.6f;
            Assert.That(course.HasGround(hole.X + hole.Width * 0.5f, foot), Is.False);
            Assert.That(course.HasGround(hole.X - foot * 0.5f, foot), Is.True, "後ろ足が穴の手前に乗っている");
            Assert.That(course.HasGround(hole.X - foot - 0.1f, foot), Is.True);
        }

        [Test]
        public void ONB_02_次の障害物までの距離がわかる()
        {
            var course = CourseWithFirstItem(ItemType.Block, out var block);
            var first = Chunks(course).SelectMany(c => c.Items).Where(i => i.Type == ItemType.Block || i.Type == ItemType.Hole).OrderBy(i => i.X).First();
            Assert.That(course.DistanceToNextObstacle(first.X - 3f), Is.EqualTo(3f).Within(1e-3f));
            Assert.That(course.DistanceToNextObstacle(first.X + 0.1f), Is.LessThanOrEqualTo(0.001f), "障害物の上にいるときは 0");
        }

        [Test]
        public void UI_04_AD壁までの距離がわかる()
        {
            var course = CourseWithFirstItem(ItemType.AdWall, out var wall);
            Assert.That(course.DistanceToNextAdWall(wall.X - 10f), Is.EqualTo(10f).Within(1e-3f));
        }
    }
}
