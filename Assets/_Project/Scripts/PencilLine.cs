using System.Collections.Generic;
using UnityEngine;

namespace SkipRun
{
    // 折れ線を鉛筆らしく揺らして、なめらかな点列にする(VISUAL-09)。
    // 揺れ方は「線の番号・点の番号・コマ番号」だけで決まるので、同じコマの間は揺れ方が変わらない
    public static class PencilLine
    {
        const float Spacing = 0.1f;
        const int SmoothSteps = 4;

        static readonly List<Vector2> Work = new List<Vector2>();

        public static int BoilFrame(float time) => Mathf.FloorToInt(time * Tuning.BoilFps);

        public static void Build(IReadOnlyList<Vector2> controls, float amp, int lineId, int frame, List<Vector3> output)
        {
            output.Clear();
            Work.Clear();
            if (controls.Count == 0) return;

            // 0.1 unit ごとに区切る
            for (int i = 0; i < controls.Count - 1; i++)
            {
                var a = controls[i];
                var b = controls[i + 1];
                int pieces = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / Spacing));
                for (int s = 0; s < pieces; s++) Work.Add(Vector2.Lerp(a, b, (float)s / pieces));
            }
            Work.Add(controls[controls.Count - 1]);

            // 揺らす(両端は半分)
            int last = Work.Count - 1;
            for (int i = 0; i <= last; i++)
            {
                float k = i == 0 || i == last ? 0.5f : 1f;
                Work[i] += new Vector2(Noise(lineId, i, frame, 0), Noise(lineId, i, frame, 1)) * (amp * k);
            }

            // 中点を通る二次ベジェでなめらかにする
            output.Add(Work[0]);
            if (Work.Count < 3)
            {
                output.Add(Work[last]);
                return;
            }
            for (int i = 1; i < last; i++)
            {
                var start = i == 1 ? Work[0] : (Work[i - 1] + Work[i]) * 0.5f;
                var end = i == last - 1 ? Work[last] : (Work[i] + Work[i + 1]) * 0.5f;
                for (int s = 1; s <= SmoothSteps; s++)
                {
                    float t = (float)s / SmoothSteps;
                    float u = 1f - t;
                    output.Add(u * u * start + 2f * u * t * Work[i] + t * t * end);
                }
            }
        }

        // -1〜1 の決まった値を返すハッシュ
        public static float Noise(int line, int point, int frame, int axis)
        {
            unchecked
            {
                uint h = (uint)line * 0x9E3779B1u ^ (uint)point * 0x85EBCA77u ^ (uint)frame * 0xC2B2AE3Du ^ (uint)axis * 0x27D4EB2Fu;
                h ^= h >> 15;
                h *= 0x2C1B3C6Du;
                h ^= h >> 12;
                h *= 0x297A2D39u;
                h ^= h >> 15;
                return h / (float)uint.MaxValue * 2f - 1f;
            }
        }
    }
}
