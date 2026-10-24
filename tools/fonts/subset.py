"""Texts.cs の文字だけを含むサブセットフォントを作る(02_design「日本語表示とフォント」)。

使い方は build_font.sh を参照。直接実行する場合:
    tools/.venv/bin/python tools/fonts/subset.py
"""
import json
import re
import shutil
from pathlib import Path

from fontTools import subset

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "tools/fonts/source/KleeOne-SemiBold.ttf"
LICENSE = ROOT / "tools/fonts/source/OFL.txt"
TEXTS = ROOT / "Assets/_Project/Scripts/Texts.cs"
OUT_DIR = ROOT / "Assets/_Project/Resources/Fonts"
OUT = OUT_DIR / "FlipRunFont.ttf"


def characters() -> str:
    code = TEXTS.read_text(encoding="utf-8")
    chars = set()
    # Texts.cs のすべての文字列リテラル(C# のエスケープは JSON と同じ書き方だけを使っている)
    for literal in re.findall(r'"((?:[^"\\]|\\.)*)"', code):
        chars.update(json.loads(f'"{literal}"'))
    # 英語の文言の追加や数字に備えて、ASCII の表示可能文字はすべて入れる
    chars.update(chr(c) for c in range(0x20, 0x7F))
    chars.discard("\n")
    return "".join(sorted(chars))


def main() -> None:
    text = characters()
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    options = subset.Options()
    # Unity の標準の文字描画は OpenType の機能(縦書き・異体字など)を使わないので、
    # 機能も代替グリフも入れない(入れると代替グリフが 2,000 個近く増える)
    options.layout_features = []
    options.drop_tables += ["GSUB", "GPOS", "BASE", "vhea", "vmtx", "VORG", "DSIG"]
    options.hinting = False
    options.name_IDs = ["*"]  # 著作権表示とライセンスの名前を残す
    options.notdef_outline = True
    font = subset.load_font(str(SOURCE), options)
    subsetter = subset.Subsetter(options)
    subsetter.populate(text=text)
    subsetter.subset(font)
    subset.save_font(font, str(OUT), options)
    shutil.copyfile(LICENSE, OUT_DIR / "OFL.txt")
    print(f"{OUT.relative_to(ROOT)}: {len(text)} 文字, {OUT.stat().st_size / 1024:.1f} KiB")


if __name__ == "__main__":
    main()
