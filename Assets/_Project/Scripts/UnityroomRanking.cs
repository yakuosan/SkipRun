#if UNITYROOM
using System.Reflection;
using unityroom.Api;
using UnityEngine;

namespace SkipRun
{
    // unityroom のスコアランキングに送る(RANK-01〜04、02_design 6.76)。unityroom 用のビルドにだけ入る
    public static class UnityroomRanking
    {
        const string KeyResource = "unityroom_hmac";

        static bool ready;

        // 起動時に一度だけ呼ぶ。キーがなければ送らない(ビルドはキーを確かめてから作るので、ふつうは起こらない)
        public static void Setup()
        {
            var key = Resources.Load<TextAsset>(KeyResource);
            if (key == null || string.IsNullOrWhiteSpace(key.text))
            {
                Debug.LogWarning("[Ranking] HMAC 認証用キーがないので、スコアを送らない");
                return;
            }
            // Awake でキーを確かめるので、無効にした GameObject に付けて、キーを入れてから有効にする
            var go = new GameObject("UnityroomApiClient");
            go.SetActive(false);
            var client = go.AddComponent<UnityroomApiClient>();
            typeof(UnityroomApiClient)
                .GetField("HmacKey", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(client, key.text.Trim());
            go.SetActive(true);
            ready = true;
        }

        public static void Send(float score)
        {
            if (!ready || !RankingScore.ShouldSend(score)) return;
            try
            {
                UnityroomApiClient.Instance.SendScore(Tuning.RankBoardNo, RankingScore.Value(score), ScoreboardWriteMode.HighScoreDesc);
            }
            catch (System.Exception e)
            {
                // 送れなくても遊び続けられるようにする(RANK-04)
                Debug.LogWarning($"[Ranking] スコアを送れなかった: {e.Message}");
            }
        }
    }
}
#endif
