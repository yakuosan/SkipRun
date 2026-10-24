# 使用素材のライセンス(REL-03)

ゲームに入れる素材(フォント・効果音・BGM・画像など)は、入れる前にここへ記録します。公開前に、すべての素材が配布を許されていることを確認します(TS-2.2、TS-2.4)。

| 素材 | 用途 | 作者 | ライセンス | 入手元 | 改変 | 同梱するライセンス文 | 記録日 |
|---|---|---|---|---|---|---|---|
| Klee One SemiBold | 画面の文字(英日) | The Klee Project Authors(フォントワークス) | SIL Open Font License 1.1(予約フォント名の指定なし) | https://github.com/google/fonts/tree/main/ofl/kleeone | 使う文字だけにサブセット化(`tools/fonts/build_font.sh`) | `Assets/_Project/Resources/Fonts/OFL.txt`(ビルドに含まれる) | 2026-10-25 |

## メモ
- OFL では、フォントを単体で販売することはできない。ゲームに組み込んで配布するのは問題ない
- 元のフォントファイルは `tools/fonts/source/` に置いてあり、ビルドには入らない
