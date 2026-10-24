using UnityEngine;

namespace SkipRun
{
    public enum Side { Left, Right }

    public struct TapResult
    {
        public bool Tap;
        public bool DoubleLeft;
        public bool DoubleRight;
    }

    // タップの時刻と左右から、ダブルタップを判定する(Unity に依存しないのでテストできる)
    public class TapDetector
    {
        float lastTapTime = -1f;
        Side lastSide;

        public TapResult Register(float time, Side side)
        {
            var result = new TapResult { Tap = true };
            if (lastTapTime >= 0f && time - lastTapTime <= Tuning.DoubleTapTime && side == lastSide)
            {
                if (side == Side.Left) result.DoubleLeft = true;
                else result.DoubleRight = true;
                lastTapTime = -1f; // 3連打を2回のダブルタップと数えない
            }
            else
            {
                lastTapTime = time;
                lastSide = side;
            }
            return result;
        }
    }

    // マウス・タッチ・キーボードを読む。マウスクリックとスマホのタッチの両方で動く
    // キー操作:Space / ↑ = タップ、→ = 右ダブルタップ、← = 左ダブルタップ
    public class TapInput
    {
        readonly TapDetector detector = new TapDetector();

        public TapResult Poll()
        {
            var result = new TapResult();

            if (Input.GetMouseButtonDown(0))
            {
                var side = Input.mousePosition.x < Screen.width * 0.5f ? Side.Left : Side.Right;
                result = detector.Register(Time.unscaledTime, side);
            }

            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.UpArrow)) result.Tap = true;
            if (Input.GetKeyDown(KeyCode.RightArrow)) result.DoubleRight = true;
            if (Input.GetKeyDown(KeyCode.LeftArrow)) result.DoubleLeft = true;

            return result;
        }
    }
}
