using UnityEngine;

namespace SkipRun
{
    public enum FlipPoseKind { Idle, Run, Jump, Skip, Miss, Rewind }

    // フリップの5つのポーズ(角度は tools/art/flip_sheet.py の案A と同じ)と走りのサイクル
    public static class FlipPoses
    {
        public static readonly FlipPose Idle = Pose(0f, 10f, -6f, -10f, 6f, 28f, 25f, -26f, -15f);
        public static readonly FlipPose Jump = Pose(6f, 75f, -95f, 15f, -60f, 112f, 20f, -100f, -25f);
        public static readonly FlipPose Skip = Pose(62f, -72f, -12f, -98f, -18f, 32f, 8f, 18f, 12f);
        public static readonly FlipPose Miss = Pose(-32f, 86f, -6f, 78f, -14f, -8f, 20f, -22f, 15f);

        public static FlipPose Get(FlipPoseKind kind, float runPhase)
        {
            switch (kind)
            {
                case FlipPoseKind.Run: return RunCycle(runPhase);
                case FlipPoseKind.Jump: return Jump;
                case FlipPoseKind.Skip: return Skip;
                case FlipPoseKind.Miss: return Miss;
                case FlipPoseKind.Rewind: return RewindCycle(runPhase);
                default: return Idle;
            }
        }

        // 走り:手前と奥の足を半周期ずらして振り、腕は同じ側の足と逆に振る
        public static FlipPose RunCycle(float phase)
        {
            float s = Mathf.Sin(phase);
            return new FlipPose
            {
                Lean = 14f,
                LegNear = RunLeg(s),
                LegFar = RunLeg(-s),
                ArmNear = new Vector2(5f - 50f * s, 70f),
                ArmFar = new Vector2(5f + 50f * s, 70f),
            };
        }

        // 巻き戻し(FX-09):体を後ろに反らし、腕は前に引っぱられる。足は走りのサイクルを逆に回す(phase を減らして使う)
        public static FlipPose RewindCycle(float phase)
        {
            float s = Mathf.Sin(phase);
            return new FlipPose
            {
                Lean = -16f,
                LegNear = RunLeg(s),
                LegFar = RunLeg(-s),
                ArmNear = new Vector2(80f + 15f * s, 20f),
                ArmFar = new Vector2(65f - 15f * s, 20f),
            };
        }

        // 後ろに振ったときにひざを曲げる
        static Vector2 RunLeg(float s) => new Vector2(15f + 45f * s, -20f - 60f * Mathf.Max(0f, -s));

        static FlipPose Pose(float lean, float legNear, float kneeNear, float legFar, float kneeFar,
            float armNear, float elbowNear, float armFar, float elbowFar) => new FlipPose
        {
            Lean = lean,
            LegNear = new Vector2(legNear, kneeNear),
            LegFar = new Vector2(legFar, kneeFar),
            ArmNear = new Vector2(armNear, elbowNear),
            ArmFar = new Vector2(armFar, elbowFar),
        };
    }

    public enum ScarfShape { Trail, Up, Straight, Hang }

    // マフラーの4つの形の混ぜ具合
    public struct ScarfWeights
    {
        public float Trail, Up, Straight, Hang;

        public static ScarfWeights Only(ScarfShape shape) => new ScarfWeights
        {
            Trail = shape == ScarfShape.Trail ? 1f : 0f,
            Up = shape == ScarfShape.Up ? 1f : 0f,
            Straight = shape == ScarfShape.Straight ? 1f : 0f,
            Hang = shape == ScarfShape.Hang ? 1f : 0f,
        };

        public static ScarfWeights For(FlipPoseKind kind)
        {
            switch (kind)
            {
                case FlipPoseKind.Run: return Only(ScarfShape.Trail);
                case FlipPoseKind.Jump: return Only(ScarfShape.Up);
                case FlipPoseKind.Skip: return Only(ScarfShape.Straight);
                case FlipPoseKind.Rewind: return Only(ScarfShape.Up);
                default: return Only(ScarfShape.Hang);
            }
        }

        public static ScarfWeights Lerp(ScarfWeights a, ScarfWeights b, float t) => new ScarfWeights
        {
            Trail = Mathf.Lerp(a.Trail, b.Trail, t),
            Up = Mathf.Lerp(a.Up, b.Up, t),
            Straight = Mathf.Lerp(a.Straight, b.Straight, t),
            Hang = Mathf.Lerp(a.Hang, b.Hang, t),
        };
    }

    // マフラーの形(VISUAL-10)。首から後ろへ points.Length 個の点を並べる
    public static class FlipScarf
    {
        public static void Solve(Vector2 neck, ScarfWeights w, float time, Vector2[] points)
        {
            float total = w.Trail + w.Up + w.Straight + w.Hang;
            if (total <= 0f)
            {
                w = ScarfWeights.Only(ScarfShape.Hang);
                total = 1f;
            }

            float wave = time * 10f;
            int n = points.Length - 1;
            points[0] = neck;
            for (int k = 1; k <= n; k++)
            {
                float t = (float)k / n;
                var trail = new Vector2(-0.17f * k, -0.03f * k + 0.07f * Mathf.Sin(k * 1.4f - wave));
                var up = new Vector2(-0.09f * k, 0.05f - 0.02f * k + 0.05f * Mathf.Sin(k * 1.6f - wave));
                var straight = new Vector2(-0.2f * k, 0.04f * Mathf.Sin(k * 2.2f - wave * 1.5f));
                var hang = new Vector2(-0.06f - 0.02f * k + 0.01f * Mathf.Sin(time * 2f + k), -0.11f * k * (0.9f + 0.1f * t));
                points[k] = neck + (trail * w.Trail + up * w.Up + straight * w.Straight + hang * w.Hang) / total;
            }
        }
    }
}
