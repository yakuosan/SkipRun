using UnityEngine;

namespace SkipRun
{
    // ハイスコアの保存。YouTube Playables 対応時は ytgame.game.saveData / loadData に差し替える
    public static class SaveData
    {
        const string BestKey = "best_time";

        public static float LoadBest() => PlayerPrefs.GetFloat(BestKey, 0f);

        public static void SaveBest(float time)
        {
            PlayerPrefs.SetFloat(BestKey, time);
            PlayerPrefs.Save();
        }
    }
}
