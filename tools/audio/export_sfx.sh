#!/bin/zsh
# 合成した効果音を WAV に書き出して、耳で確かめられるようにする(Unity は使わない)。
#   使い方: tools/audio/export_sfx.sh   → tools/audio/out/*.wav
set -e
D=$(cd $(dirname $0) && pwd); P=$(cd $D/../.. && pwd)
U=/Applications/Unity/Hub/Editor/2022.3.62f3/Unity.app/Contents
"$P/tools/test-runner/run.sh" > /dev/null || { echo "テストのビルドか実行に失敗した。tools/test-runner/run.sh を確認する"; exit 1; }
"$U/NetCoreRuntime/dotnet" "$P/tools/test-runner/out/tests.dll" --export-sfx "$D/out"
ls "$D/out"
