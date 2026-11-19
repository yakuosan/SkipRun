using UnityEngine;

namespace SkipRun
{
    // ベストと案内の進み具合の保存(YT-05)。Playables では Platform のセーブ(saveData / loadData)、外では PlayerPrefs
    public static class SaveData
    {
        const string BestKey = "best_time";
        const string TutorialKey = "tutorial";

        static Platform Cloud => Platform.Instance != null && Platform.Instance.InPlayables ? Platform.Instance : null;

        public static float LoadBest() => Cloud != null ? Cloud.Slot.State.Best : PlayerPrefs.GetFloat(BestKey, 0f);

        public static void SaveBest(float time)
        {
            if (Cloud != null)
            {
                // 遅れて読み込んだクラウドのベストのほうが大きければ、そちらを残す(YT-09)
                Cloud.Slot.State.Best = Mathf.Max(Cloud.Slot.State.Best, time);
                Cloud.WriteSave();
                return;
            }
            PlayerPrefs.SetFloat(BestKey, time);
            PlayerPrefs.Save();
        }

        // 初めて遊ぶ人への案内で、どの操作を覚えたか(ONB-01)
        public static Tutorial LoadTutorial() =>
            Tutorial.FromBits(Cloud != null ? Cloud.Slot.State.Tutorial : PlayerPrefs.GetInt(TutorialKey, 0));

        public static void SaveTutorial(Tutorial tutorial)
        {
            if (Cloud != null)
            {
                Cloud.Slot.State.Tutorial |= tutorial.ToBits();
                Cloud.WriteSave();
                return;
            }
            PlayerPrefs.SetInt(TutorialKey, tutorial.ToBits());
            PlayerPrefs.Save();
        }
    }
}
