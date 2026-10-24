#!/bin/zsh
# 文言(Texts.cs)に使われている文字だけを含むフォントを作り直す。文言を変えたら実行する
# 初回は tools/.venv を作って fonttools を入れる
set -e
TOOLS=$(cd $(dirname $0)/.. && pwd)
if [ ! -x $TOOLS/.venv/bin/python ]; then
  python3 -m venv $TOOLS/.venv
  $TOOLS/.venv/bin/pip install -q fonttools
fi
$TOOLS/.venv/bin/python $TOOLS/fonts/subset.py
