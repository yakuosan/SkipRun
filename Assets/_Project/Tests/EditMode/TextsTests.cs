using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace SkipRun.Tests
{
    // 要件 UI-09 / 01_requirements「5. 文言表」とコードの一致
    public class TextsTests
    {
        // Unity エディタではカレントディレクトリがプロジェクトのルートになる
        const string SpecPath = "docs/spec/01_requirements.md";

        static Dictionary<string, (string en, string ja)> ReadSpecTable()
        {
            Assert.That(File.Exists(SpecPath), Is.True, $"{Path.GetFullPath(SpecPath)} が見つからない");
            string spec = File.ReadAllText(SpecPath);
            int start = spec.IndexOf("## 5. 文言表");
            int end = spec.IndexOf("## 6.", start);
            string section = spec.Substring(start, end - start);

            var table = new Dictionary<string, (string, string)>();
            foreach (Match m in Regex.Matches(section, @"^\| (TXT-\d+) \| [^|]* \| ([^|]*) \| ([^|]*) \|\r?$", RegexOptions.Multiline))
            {
                table[m.Groups[1].Value] = (Convert(m.Groups[2].Value), Convert(m.Groups[3].Value));
            }
            return table;
        }

        // 文言表の書き方をコードの書き方に直す
        static string Convert(string cell)
        {
            cell = cell.Trim();
            if (cell == "―") return "";
            cell = cell.Replace("<br>", "\n");
            return Regex.Replace(cell, @"\{m:ss\}|\{n\}", "{0}");
        }

        [Test]
        public void UI_09_コードの文言は文言表と一致する()
        {
            var spec = ReadSpecTable();
            Assert.That(spec.Count, Is.GreaterThan(0), "文言表を読めなかった");
            CollectionAssert.AreEqual(spec.Keys.OrderBy(k => k).ToList(), Texts.Ids.OrderBy(k => k).ToList(), "文言の ID の過不足");

            foreach (var pair in spec)
            {
                Assert.That(Texts.Get(pair.Key, Language.English), Is.EqualTo(pair.Value.en), $"{pair.Key} EN");
                Assert.That(Texts.Get(pair.Key, Language.Japanese), Is.EqualTo(pair.Value.ja), $"{pair.Key} JA");
            }
        }

        [Test]
        public void UI_09_日本語の文言はすべて埋まっている()
        {
            foreach (string id in Texts.Ids)
            {
                Assert.That(Texts.Get(id, Language.Japanese).Length, Is.GreaterThan(0), id);
            }
        }

        [TestCase("ja", Language.Japanese)]
        [TestCase("ja-JP", Language.Japanese)]
        [TestCase("JA", Language.Japanese)]
        [TestCase("en", Language.English)]
        [TestCase("en-US", Language.English)]
        [TestCase("fr", Language.English)]
        [TestCase("", Language.English)]
        [TestCase(null, Language.English)]
        public void UI_09_言語タグがjaで始まれば日本語それ以外は英語(string tag, Language expected)
        {
            Assert.That(Texts.FromLanguageTag(tag), Is.EqualTo(expected));
        }

        [Test]
        public void UI_09_時間などの差し込みができる()
        {
            Assert.That(string.Format(Texts.Get("TXT-10", Language.English), "1:23"), Is.EqualTo("BEST 1:23"));
            Assert.That(string.Format(Texts.Get("TXT-31", Language.Japanese), "0:45"), Is.EqualTo("タイム 0:45"));
        }
    }
}
