# 使用素材のライセンス(REL-03)

ゲームに入れる素材(フォント・効果音・BGM・画像など)は、入れる前にここへ記録します。公開前に、すべての素材が配布を許されていることを確認します(TS-2.2、TS-2.4)。

| 素材 | 用途 | 作者 | ライセンス | 入手元 | 改変 | 同梱するライセンス文 | 記録日 |
|---|---|---|---|---|---|---|---|
| BGM「Happy Go Whistle!」(トラック2・ループ版) | ゲームの BGM(`Assets/_Project/Resources/Audio/bgm.mp3`) | のる | OpenTracks(旧 DOVA-SYNDROME)の音源利用ライセンスに準拠(作者の条件:サイトのライセンスどおり、クレジット表記は任意) | https://opentracks.com/bgm/detail/22045 | なし(Unity の取り込みで形式は変換される) | なし(クレジット表記は任意のため入れない) | 2026-10-25 |
| Klee One SemiBold | 画面の文字(英日) | The Klee Project Authors(フォントワークス) | SIL Open Font License 1.1(予約フォント名の指定なし) | https://github.com/google/fonts/tree/main/ofl/kleeone | 使う文字だけにサブセット化(`tools/fonts/build_font.sh`) | `Assets/_Project/Resources/Fonts/OFL.txt`(ビルドに含まれる) | 2026-10-25 |

## ライブラリ

| ライブラリ | 用途 | 作者 | ライセンス | 入手元 | バージョン | 記録日 |
|---|---|---|---|---|---|---|
| unityroom-client-library | unityroom のスコアランキングに送る(unityroom 用のビルドだけ、RANK-01〜04) | naichilab | MIT | https://github.com/naichilab/unityroom-client-library | v0.9.6(タグで固定) | 2026-11-19 |

## メモ
- OpenTracks の音源:商用可、ゲームへの組み込み可、プレイ動画・実況も可。禁止事項は、音源そのものの配布、利用者が音源ファイルを簡単に取り出せる形での配布(Unity はビルド時に独自のデータファイルにまとめるので該当しない)、Content ID などへの登録、音楽が主役の用途
- OpenTracks の規約には「YouTube 上で動くゲーム(Playables)」での利用の記載がない。Playables で公開する前に、OpenTracks の問い合わせフォームで確認する(リスク R7)
- OFL では、フォントを単体で販売することはできない。ゲームに組み込んで配布するのは問題ない
- 元のフォントファイルは `tools/fonts/source/` に置いてあり、ビルドには入らない
