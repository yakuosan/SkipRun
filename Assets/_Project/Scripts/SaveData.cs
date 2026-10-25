using UnityEngine;

namespace SkipRun
{
    // ハイスコアの保存。YouTube Playables 対応時は ytgame.game.saveData / loadData に差し替える
    public static class SaveData
    {
        const string BestKey = "best_time";
        const string TutorialKey = "tutorial";

        public static float LoadBest() => PlayerPrefs.GetFloat(BestKey, 0f);

        public static void SaveBest(float time)
        {
            PlayerPrefs.SetFloat(BestKey, time);
            PlayerPrefs.Save();
        }

        // 初めて遊ぶ人への案内で、どの操作を覚えたか(ONB-01)
        public static Tutorial LoadTutorial() => Tutorial.FromBits(PlayerPrefs.GetInt(TutorialKey, 0));

        public static void SaveTutorial(Tutorial tutorial)
        {
            PlayerPrefs.SetInt(TutorialKey, tutorial.ToBits());
            PlayerPrefs.Save();
        }
    }
}
