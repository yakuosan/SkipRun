using UnityEngine;

namespace SkipRun
{
    public struct CameraFrame
    {
        public float CenterX;
        public float CenterY;
        public float HalfWidth;
        public float HalfHeight;

        public float Left => CenterX - HalfWidth;
        public float Right => CenterX + HalfWidth;
        public float Bottom => CenterY - HalfHeight;
        public float Top => CenterY + HalfHeight;
    }

    // 画面比率と速度から、カメラの位置と大きさを決める(NFR-03, VISUAL-06)。
    // どの比率でも前方・後方・上下に必要な範囲が見えるよう、足りない方向に合わせてカメラを引く
    public static class CameraFraming
    {
        const float FallbackAspect = 9f / 16f;

        public static CameraFrame Compute(float playerX, float aspect, float speed)
        {
            // ウィンドウが潰れた瞬間などに比率が壊れていても計算できるようにする
            if (float.IsNaN(aspect) || float.IsInfinity(aspect) || aspect <= 0f) aspect = FallbackAspect;

            float needWidth = Tuning.ViewBehind + speed * Tuning.ViewAheadSeconds;
            float needHeight = Mathf.Max(Tuning.ViewBelow / Tuning.GroundScreenY, Tuning.ViewAbove / (1f - Tuning.GroundScreenY));
            float halfHeight = Mathf.Max(needHeight, needWidth / aspect) * 0.5f;
            float halfWidth = halfHeight * aspect;

            return new CameraFrame
            {
                CenterX = playerX - Tuning.ViewBehind + halfWidth,
                CenterY = halfHeight * (1f - 2f * Tuning.GroundScreenY),
                HalfWidth = halfWidth,
                HalfHeight = halfHeight,
            };
        }
    }
}
