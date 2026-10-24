using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace SkipRun.Tests
{
    // 要件 UI-09, UI-10 / 設計「日本語表示とフォント」
    // WebGL では OS のフォントに頼れないので、表示する文字がすべて同梱フォントにあることを確かめる
    public class FontTests
    {
        const string FontPath = "Assets/_Project/Resources/Fonts/FlipRunFont.ttf";
        const string FixHint = "文言を変えたら tools/fonts/build_font.sh を実行してフォントを作り直す";

        [Test]
        public void UI_10_フォントは画面に出すすべての文字を含む()
        {
            var cmap = ReadCharacterMap(FontPath);

            var needed = new HashSet<char>("0123456789:/");
            foreach (string id in Texts.Ids)
            {
                foreach (char c in Texts.Get(id, Language.English)) needed.Add(c);
                foreach (char c in Texts.Get(id, Language.Japanese)) needed.Add(c);
            }
            needed.Remove('\n');

            var missing = needed.Where(c => !cmap.Contains(c)).OrderBy(c => c).ToList();
            Assert.That(missing, Is.Empty, $"フォントにない文字: {new string(missing.ToArray())}。{FixHint}");
        }

        [Test]
        public void UI_10_フォントは512KiB未満()
        {
            Assert.That(File.Exists(FontPath), Is.True, $"{FontPath} がない。{FixHint}");
            Assert.That(new FileInfo(FontPath).Length, Is.LessThan(512 * 1024));
        }

        // TrueType の cmap テーブル(format 4 / 12)から、フォントが持つ文字コードを読む
        static HashSet<int> ReadCharacterMap(string path)
        {
            Assert.That(File.Exists(path), Is.True, $"{path} がない。{FixHint}");
            byte[] b = File.ReadAllBytes(path);
            int U16(int o) => (b[o] << 8) | b[o + 1];
            int U32(int o) => (b[o] << 24) | (b[o + 1] << 16) | (b[o + 2] << 8) | b[o + 3];

            int cmap = -1;
            for (int i = 0; i < U16(4); i++)
            {
                int record = 12 + 16 * i;
                if (b[record] == 'c' && b[record + 1] == 'm' && b[record + 2] == 'a' && b[record + 3] == 'p') cmap = U32(record + 8);
            }
            Assert.That(cmap, Is.GreaterThanOrEqualTo(0), "cmap テーブルがない");

            var codes = new HashSet<int>();
            for (int i = 0; i < U16(cmap + 2); i++)
            {
                int sub = cmap + U32(cmap + 4 + 8 * i + 4);
                int format = U16(sub);
                if (format == 12)
                {
                    int groups = U32(sub + 12);
                    for (int g = 0; g < groups; g++)
                    {
                        int start = U32(sub + 16 + 12 * g), end = U32(sub + 20 + 12 * g);
                        for (int c = start; c <= end; c++) codes.Add(c);
                    }
                }
                else if (format == 4)
                {
                    int segX2 = U16(sub + 6);
                    int ends = sub + 14, starts = ends + segX2 + 2, deltas = starts + segX2, ranges = deltas + segX2;
                    for (int s = 0; s < segX2 / 2; s++)
                    {
                        int start = U16(starts + 2 * s), end = U16(ends + 2 * s);
                        int delta = U16(deltas + 2 * s), rangeOffset = U16(ranges + 2 * s);
                        for (int c = start; c <= end && c != 0xFFFF; c++)
                        {
                            int glyph;
                            if (rangeOffset == 0) glyph = (c + delta) & 0xFFFF;
                            else
                            {
                                glyph = U16(ranges + 2 * s + rangeOffset + 2 * (c - start));
                                if (glyph != 0) glyph = (glyph + delta) & 0xFFFF;
                            }
                            if (glyph != 0) codes.Add(c);
                        }
                    }
                }
            }
            return codes;
        }
    }
}
