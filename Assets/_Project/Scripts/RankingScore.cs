using UnityEngine;

namespace SkipRun
{
    // unityroom のスコアランキングに送る値(RANK-01、02_design 6.76)
    public static class RankingScore
    {
        // スコアが 0 のとき(すぐゲームオーバーになったときなど)は送らない
        public static bool ShouldSend(float score) => score > 0f;

        // 秒。ランキングの表示が長くならないよう、1/100 秒で切り捨てる
        public static float Value(float score) => Mathf.Floor(score * 100f) / 100f;
    }
}
