using System.Collections.Generic;

namespace SkipRun
{
    public enum Language { English, Japanese }

    // 画面の文言(UI-09)。正は 01_requirements の「5. 文言表」で、内容が一致することをテストで確かめている。
    // 文言表の {m:ss} / {n} は、ここでは {0} になる
    public static class Texts
    {
        public static Language Current = Language.English;

        static readonly Dictionary<string, (string en, string ja)> Table = new Dictionary<string, (string en, string ja)>
        {
            { "TXT-01", ("FLIP RUN", "FLIP RUN") },
            { "TXT-02", ("", "フリップラン") },
            { "TXT-03", ("Tap: Jump\nDouble-tap right: Skip 10s\nHit something? Double-tap left: Rewind 10s\n10 coins = 1 gauge", "タップ:ジャンプ\n右側をダブルタップ:10秒スキップ\nミスしたら左側をダブルタップ:10秒巻き戻し\nコイン10枚でゲージ1つ") },
            { "TXT-04", ("Tap to start", "タップしてスタート") },
            { "TXT-10", ("BEST {0}", "ベスト {0}") },
            { "TXT-11", ("SKIP", "スキップ") },
            { "TXT-12", ("COIN {0}/10", "コイン {0}/10") },
            { "TXT-13", ("COIN MAX", "コイン MAX") },
            { "TXT-14", ("AD ahead! Double-tap right to skip", "AD 接近!右側をダブルタップでスキップ") },
            { "TXT-15", ("+10s", "+10秒") },
            { "TXT-16", ("−10s", "−10秒") },
            { "TXT-20", ("Rewind?", "巻き戻す?") },
            { "TXT-21", ("Double-tap left to go back 10s", "左側をダブルタップで10秒戻る") },
            { "TXT-22", ("No gauge...", "ゲージがない…") },
            { "TXT-30", ("THE END", "おしまい") },
            { "TXT-31", ("TIME {0}", "タイム {0}") },
            { "TXT-32", ("BEST {0}", "ベスト {0}") },
            { "TXT-33", ("NEW BEST!", "ベスト更新!") },
            { "TXT-34", ("Tap to replay", "タップしてもう一度見る") },
            { "TXT-40", ("Tap to jump!", "タップでジャンプ!") },
            { "TXT-41", ("Double-tap right to skip!", "右側をダブルタップでスキップ!") },
            { "TXT-43", ("Gauge +1! Use it to skip", "ゲージ +1!スキップに使える") },
        };

        public static IEnumerable<string> Ids => Table.Keys;

        public static string Get(string id) => Get(id, Current);

        public static string Get(string id, Language language)
        {
            var entry = Table[id];
            return language == Language.Japanese ? entry.ja : entry.en;
        }

        public static string Format(string id, object arg) => string.Format(Get(id), arg);

        // YouTube の getLanguage が返す言語タグ(例:ja、ja-JP、en-US)から表示言語を決める
        public static Language FromLanguageTag(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return Language.English;
            return tag.Trim().ToLowerInvariant().StartsWith("ja") ? Language.Japanese : Language.English;
        }
    }
}
