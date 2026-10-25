namespace SkipRun
{
    public enum Hint { None, Jump, Skip, Rewind }

    // 初めて遊ぶ人への案内(ONB-01〜06、02_design 6.9)。
    // 3つの操作を一度でも成功したかを覚えておき、まだの操作だけ、その場面で案内を出す
    public class Tutorial
    {
        public bool JumpLearned;
        public bool SkipLearned;
        public bool RewindLearned;

        // 巻き戻しを覚えるまでは、ミス画面で長く待つ(ONB-04)
        public float MissWaitTime => RewindLearned ? Tuning.MissWaitTime : Tuning.RewindHintWaitTime;

        public Hint Evaluate(RunState state, float distanceToObstacle, float speed, bool adAhead, int gauge)
        {
            if (state == RunState.Miss) return !RewindLearned && gauge > 0 ? Hint.Rewind : Hint.None;
            if (state != RunState.Running) return Hint.None;
            // スキップの案内を優先する(AD 壁はスキップでしか越えられないため)
            if (!SkipLearned && adAhead && gauge > 0) return Hint.Skip;
            if (!JumpLearned && distanceToObstacle < speed * Tuning.JumpHintSeconds) return Hint.Jump;
            return Hint.None;
        }

        // 保存用:3つの記録を 1 つの数にまとめる
        public int ToBits() => (JumpLearned ? 1 : 0) | (SkipLearned ? 2 : 0) | (RewindLearned ? 4 : 0);

        public static Tutorial FromBits(int bits) => new Tutorial
        {
            JumpLearned = (bits & 1) != 0,
            SkipLearned = (bits & 2) != 0,
            RewindLearned = (bits & 4) != 0,
        };
    }
}
