using UnityEngine;

namespace SkipRun
{
    // 自動プレイ(DEV-03、02_design 6.75)。性能を人の操作なしに測るためのもので、遊ぶ人には使わない
    public static class AutoPilot
    {
        static readonly float AirTime = 2f * Tuning.JumpVelocity / Tuning.Gravity;

        public static TapResult Decide(RunRules rules)
        {
            switch (rules.State)
            {
                case RunState.Title:
                    return new TapResult { Tap = true };
                case RunState.GameOver:
                    return new TapResult { Tap = rules.StateTimer <= 0f };
                case RunState.Miss:
                    return new TapResult { DoubleLeft = rules.Gauge > 0 && rules.StateTimer < rules.MissWaitTime - 0.5f };
            }

            if (rules.FreezeTimer > 0f) return default;
            float x = rules.PlayerX, speed = Timeline.Speed(rules.Time);
            if (rules.Gauge > 0 && rules.Course.DistanceToNextAdWall(x) < speed * 0.8f) return new TapResult { Tap = true, DoubleRight = true };
            if (!rules.Player.Grounded) return default;

            // 次の障害物の中央に、滞空時間の半分で着く位置で跳ぶ
            foreach (var item in rules.Course.ItemsInRange(x, x + speed * AirTime))
            {
                if (item.Type != ItemType.Block && item.Type != ItemType.Hole) continue;
                float toCenter = item.X + item.Width * 0.5f - x;
                if (toCenter > 0f && toCenter <= speed * AirTime * 0.5f) return new TapResult { Tap = true };
                break;
            }
            return default;
        }
    }
}
