using UnityEngine;

namespace SkipRun
{
    // ポーズ:角度は度。手足は 0 = 真下、プラス = 前(右)。x = 付け根の角度、y = ひじ・ひざの曲げ(付け根からの相対)
    public struct FlipPose
    {
        public float Lean; // 体の傾き。プラス = 前傾
        public Vector2 LegNear;
        public Vector2 LegFar;
        public Vector2 ArmNear;
        public Vector2 ArmFar;

        public static FlipPose Lerp(FlipPose a, FlipPose b, float t) => new FlipPose
        {
            Lean = Mathf.LerpAngle(a.Lean, b.Lean, t),
            LegNear = LerpAngles(a.LegNear, b.LegNear, t),
            LegFar = LerpAngles(a.LegFar, b.LegFar, t),
            ArmNear = LerpAngles(a.ArmNear, b.ArmNear, t),
            ArmFar = LerpAngles(a.ArmFar, b.ArmFar, t),
        };

        static Vector2 LerpAngles(Vector2 a, Vector2 b, float t) =>
            new Vector2(Mathf.LerpAngle(a.x, b.x, t), Mathf.LerpAngle(a.y, b.y, t));
    }

    public struct FlipJoints
    {
        public Vector2 Hip, Neck, Shoulder, Head;
        public Vector2 KneeNear, FootNear, KneeFar, FootFar;
        public Vector2 ElbowNear, HandNear, ElbowFar, HandFar;
    }

    // フリップの寸法と、ポーズから関節の位置を求める計算(02_design 6.5)。
    // 寸法は tools/art/flip_sheet.py の案A と同じ
    public static class FlipRig
    {
        public const float HeadRadius = 0.21f;
        public const float Torso = 0.48f;
        public const float Neck = 0.04f;
        public const float Thigh = 0.42f;
        public const float Shin = 0.40f;
        public const float UpperArm = 0.30f;
        public const float Forearm = 0.28f;
        public const float LineWidth = 0.062f;

        public static Vector2 Down(float degrees)
        {
            float r = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(r), -Mathf.Cos(r));
        }

        public static Vector2 Up(float degrees)
        {
            float r = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(r), Mathf.Cos(r));
        }

        // 低いほうの足先が y = 0 に来るように全体を上下させる
        public static FlipJoints Solve(FlipPose pose)
        {
            var j = new FlipJoints();
            j.KneeNear = Thigh * Down(pose.LegNear.x);
            j.FootNear = j.KneeNear + Shin * Down(pose.LegNear.x + pose.LegNear.y);
            j.KneeFar = Thigh * Down(pose.LegFar.x);
            j.FootFar = j.KneeFar + Shin * Down(pose.LegFar.x + pose.LegFar.y);

            var lift = new Vector2(0f, -Mathf.Min(j.FootNear.y, j.FootFar.y));
            j.Hip = lift;
            j.KneeNear += lift;
            j.FootNear += lift;
            j.KneeFar += lift;
            j.FootFar += lift;

            var up = Up(pose.Lean);
            j.Neck = j.Hip + up * Torso;
            j.Shoulder = j.Hip + up * (Torso - 0.06f);
            j.Head = j.Neck + up * (Neck + HeadRadius);

            j.ElbowNear = j.Shoulder + UpperArm * Down(pose.ArmNear.x + pose.Lean);
            j.HandNear = j.ElbowNear + Forearm * Down(pose.ArmNear.x + pose.ArmNear.y + pose.Lean);
            j.ElbowFar = j.Shoulder + UpperArm * Down(pose.ArmFar.x + pose.Lean);
            j.HandFar = j.ElbowFar + Forearm * Down(pose.ArmFar.x + pose.ArmFar.y + pose.Lean);
            return j;
        }
    }
}
