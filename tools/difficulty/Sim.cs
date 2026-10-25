using System;
using System.Collections.Generic;
using System.Linq;
using SkipRun;

// コースの難しさを数字で測る(T-23)。ゲームと同じロジック(RunRules / Course / PlayerController)を 60fps で動かす。
// 1. コースの分析:障害物ごとに「押せば越えられる時間の幅(猶予)」を測り、経過時間ごとにまとめる
// 2. 自動プレイ:押すタイミングが正規分布でずれる人を真似たボットを走らせ、どれくらい生き残れるかを測る
static class Sim
{
    const float Dt = 1f / 60f;
    const float MaxTime = 300f;

    static void Main(string[] argv)
    {
        int runs = argv.Length > 0 ? int.Parse(argv[0]) : 300;
        // run.sh 1 deaths:タイミングのずれがないボットが30秒以内に終わったコースを、障害物と猶予つきで書き出す(道具やコースの不具合探し)
        if (argv.Length > 1 && argv[1] == "deaths")
        {
            var rng0 = new Random(1);
            for (int sd = 5000; sd < 5040; sd++)
            {
                var r = PlayOne(sd, 0f, false, rng0);
                if (r.score >= 30f) continue;
                var rr = new RunRules(0f, () => sd);
                float tEnd = r.score;
                float xEnd = Timeline.Distance(tEnd);
                Console.WriteLine($"seed {sd}: score {r.score:F2} x={xEnd:F1}");
                foreach (var it in rr.Course.ItemsInRange(xEnd - 12f, xEnd + 4f).Where(i => i.Type != ItemType.Coin))
                {
                    var (a, b) = Window(rr.Course, it);
                    Console.WriteLine($"   {it.Type} x={it.X:F2} w={it.Width:F2} h={it.Height:F1} t={TimeAt(it.X):F2} win=[{a:F2},{b:F2}]");
                }
            }
            return;
        }
        Console.WriteLine($"Tuning: 速度 {Tuning.BaseSpeed}→{Tuning.MaxSpeed}(+{Tuning.Accel}/秒、最高速まで {(Tuning.MaxSpeed - Tuning.BaseSpeed) / Tuning.Accel:F0} 秒)、ジャンプ初速 {Tuning.JumpVelocity}、重力 {Tuning.Gravity}");
        AnalyzeCourse(60);
        Console.WriteLine();
        Console.WriteLine($"## 自動プレイ({runs} ラン × 条件。押すタイミングのずれ σ、巻き戻しを使うか)");
        Console.WriteLine("| σ | 巻き戻し | 中央値 | 下位25% | 20秒以上 | 60秒以上 | 120秒以上 | 1ランのミス(ブロック/穴/AD) |");
        Console.WriteLine("|---|---|---|---|---|---|---|---|");
        foreach (float sigma in new[] { 0.04f, 0.07f, 0.10f, 0.13f })
            foreach (bool rewind in new[] { false, true })
                Report(sigma, rewind, runs);
    }

    // ---------- 1. コースの分析 ----------

    static void AnalyzeCourse(int seeds)
    {
        var buckets = new SortedDictionary<int, List<(float window, float gapTime)>>();
        var kinds = new SortedDictionary<string, List<float>>();
        int impossible = 0;
        for (int s = 0; s < seeds; s++)
        {
            var course = new Course(1000 + s);
            float prevEndTime = 0f;
            float xMax = Timeline.Distance(MaxTime);
            foreach (var item in Obstacles(course, 0f, xMax))
            {
                var (a, b) = Window(course, item);
                float tArrive = TimeAt(item.X);
                if (b < a) { impossible++; continue; }
                int bucket = (int)(tArrive / 30f);
                if (!buckets.TryGetValue(bucket, out var list)) buckets[bucket] = list = new List<(float, float)>();
                list.Add((b - a, tArrive - prevEndTime));
                string kind = item.Type == ItemType.Block ? $"ブロック 高さ{item.Height:F1}" : $"穴 幅{Math.Floor(item.Width * 2f) / 2f:F1}〜";
                kind += tArrive < 60f ? "(60秒まで)" : "(60秒以降)";
                if (!kinds.TryGetValue(kind, out var kl)) kinds[kind] = kl = new List<float>();
                kl.Add(b - a);
                prevEndTime = TimeAt(item.X + item.Width);
            }
        }
        Console.WriteLine($"## コースの分析({seeds} コース、スキップなしで走った場合の到達時刻で区切る)");
        Console.WriteLine($"越えられない障害物: {impossible}");
        Console.WriteLine("| 時刻 | 速度 | 障害物/10秒 | 猶予の平均 | 猶予の下位10% | 猶予の最小 | 前の障害物からの最短 |");
        Console.WriteLine("|---|---|---|---|---|---|---|");
        foreach (var kv in buckets)
        {
            var w = kv.Value.Select(v => v.window).OrderBy(v => v).ToList();
            var g = kv.Value.Select(v => v.gapTime).OrderBy(v => v).ToList();
            float t0 = kv.Key * 30f;
            Console.WriteLine($"| {t0:F0}〜{t0 + 30:F0}秒 | {Timeline.Speed(t0 + 15):F1} | {kv.Value.Count / (float)seeds / 3f:F1} | {Ms(w.Average())} | {Ms(w[w.Count / 10])} | {Ms(w[0])} | {Ms(g[0])} |");
        }
        Console.WriteLine();
        Console.WriteLine("| 障害物の種類 | 数 | 猶予の平均 | 猶予の最小 |");
        Console.WriteLine("|---|---|---|---|");
        foreach (var kv in kinds) Console.WriteLine($"| {kv.Key} | {kv.Value.Count} | {Ms(kv.Value.Average())} | {Ms(kv.Value.Min())} |");
    }

    static string Ms(float s) => $"{s * 1000f:F0}ms";

    static IEnumerable<CourseItem> Obstacles(Course course, float xMin, float xMax) =>
        course.ItemsInRange(xMin, xMax).Where(i => i.Type == ItemType.Block || i.Type == ItemType.Hole).OrderBy(i => i.X);

    // 走った距離 x に着く時刻(スキップなし)
    static float TimeAt(float x)
    {
        float lo = 0f, hi = 2000f;
        for (int i = 0; i < 40; i++)
        {
            float mid = (lo + hi) * 0.5f;
            if (Timeline.Distance(mid) < x) lo = mid; else hi = mid;
        }
        return hi;
    }

    // 地面にいる状態から、この時刻に押せば障害物を越えられる時刻の範囲 [a, b](フレーム単位)
    static (float, float) Window(Course course, CourseItem item)
    {
        // 走り出しは、1秒前か、1つ前の障害物を越えた後の遅いほう
        float prevEnd = course.ItemsInRange(item.X - 30f, item.X).Where(o => o.Type != ItemType.Coin).Where(o => o.X + o.Width <= item.X).Select(o => o.X + o.Width + Tuning.PlayerHalfWidth).DefaultIfEmpty(0f).Max();
        float start = Math.Max(TimeAt(prevEnd), TimeAt(item.X) - 1.0f), end = TimeAt(item.X + item.Width);
        float a = float.MaxValue, b = float.MinValue;
        for (float tp = Math.Max(0f, start); tp <= end; tp += Dt)
        {
            if (!Clears(course, start, tp, item)) continue;
            a = Math.Min(a, tp);
            b = Math.Max(b, tp);
        }
        return b < a ? (1f, 0f) : (a, b + Dt); // 1フレームしか無くても幅は 1 フレーム
    }

    // start に地面を走っている状態から、ゲームと同じ順番(押す → 時間を進める → 動かす)で tp に押したときに越えられるか
    static bool Clears(Course course, float start, float tp, CourseItem item)
    {
        var p = new PlayerController();
        p.ResetAt(0f);
        float t = Math.Max(0f, start);
        bool pressed = false;
        for (int i = 0; i < 600; i++)
        {
            if (!pressed && t >= tp - 1e-4f) { p.TryJump(); pressed = true; }
            t += Dt;
            float x = Timeline.Distance(t);
            p.Step(Dt, course.HasGround(x, Tuning.PlayerHalfWidth * 0.6f));
            if (p.Y < Tuning.FallLimit || course.HitsObstacle(x, p.Y)) return false;
            if (pressed && x - Tuning.PlayerHalfWidth > item.X + item.Width && p.Y >= 0f) return true;
        }
        return false;
    }

    // ---------- 2. 自動プレイ ----------

    static void Report(float sigma, bool rewind, int runs)
    {
        var scores = new List<float>();
        int block = 0, hole = 0, ad = 0;
        var rng = new Random(42);
        int seed = 5000;
        for (int r = 0; r < runs; r++)
        {
            var result = PlayOne(seed++, sigma, rewind, rng);
            scores.Add(result.score);
            block += result.block; hole += result.hole; ad += result.ad;
        }
        scores.Sort();
        float Pct(float limit) => scores.Count(s => s >= limit) * 100f / runs;
        string cap = scores[scores.Count / 2] >= MaxTime ? "+" : "";
        Console.WriteLine($"| {sigma * 1000:F0}ms | {(rewind ? "使う" : "使わない")} | {scores[scores.Count / 2]:F0}秒{cap} | {scores[scores.Count / 4]:F0}秒 | {Pct(20):F0}% | {Pct(60):F0}% | {Pct(120):F0}% | {block / (float)runs:F1} / {hole / (float)runs:F1} / {ad / (float)runs:F1} |");
    }

    static (float score, int block, int hole, int ad) PlayOne(int seed, float sigma, bool useRewind, Random rng)
    {
        var rules = new RunRules(0f, () => seed);
        rules.Update(Dt, new TapResult { Tap = true }); // タイトルからスタート
        var plans = new Dictionary<int, float>();
        int block = 0, hole = 0, ad = 0;
        float missTimer = 0f;
        int guard = 0;

        while (rules.State != RunState.GameOver && rules.Time < MaxTime && guard++ < 200000)
        {
            var input = new TapResult();
            if (rules.State == RunState.Running && rules.FreezeTimer <= 0f)
            {
                float x = rules.PlayerX, speed = Timeline.Speed(rules.Time);
                // AD 壁:見えたら(警告が出たら)スキップする
                if (rules.Gauge > 0 && rules.Course.DistanceToNextAdWall(x) < speed * 1.0f)
                {
                    input.DoubleRight = true;
                    plans.Clear();
                }
                else
                {
                    foreach (var item in Obstacles(rules.Course, x, x + speed * 1.5f))
                    {
                        if (plans.ContainsKey(item.Id)) continue;
                        var (a, b) = Window(rules.Course, item);
                        plans[item.Id] = (a + b) * 0.5f + Gaussian(rng) * sigma;
                    }
                    foreach (var kv in plans.Where(kv => kv.Value <= rules.Time && kv.Value > -1f).ToList())
                    {
                        input.Tap = true;
                        plans[kv.Key] = -2f; // 押した
                    }
                }
            }
            else if (rules.State == RunState.Miss)
            {
                missTimer += Dt;
                if (useRewind && missTimer > 0.6f && rules.Gauge > 0)
                {
                    input.DoubleLeft = true;
                    plans.Clear();
                }
            }

            var before = rules.State;
            rules.Update(Dt, input);
            if (before == RunState.Running && rules.State == RunState.Miss)
            {
                missTimer = 0f;
                float x = rules.PlayerX;
                if (rules.Player.Y < Tuning.FallLimit) hole++;
                else if (rules.Course.ItemsInRange(x - 1f, x + 1f).Any(i => i.Type == ItemType.AdWall)) ad++;
                else block++;
            }
        }
        return (Math.Min(rules.Score, MaxTime), block, hole, ad);
    }

    static float Gaussian(Random rng)
    {
        double u1 = 1.0 - rng.NextDouble(), u2 = rng.NextDouble();
        return (float)(Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2));
    }
}
