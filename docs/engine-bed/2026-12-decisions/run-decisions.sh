#!/bin/bash
# The user's decisions of 2026-12-23, each measured alone on the engine's fight and all together.
# Usage: run-decisions.sh <path-to-Godot_console.exe> <output-folder>   # PARALLEL=6 ROOT=<repo or copy>
#
# campaign: <arm>-s<seed>.txt, 1,600 dojos x 180 days, seeds 1 / 100001 / 200001
# duel:     duel-<scenario>-<policy>-<set>-s<seed>.txt, 20,000 fights
# bridge:   bridge-<scenario>-<set or order>-s<seed>.txt, 20,000 fights
#
# The Quiet mind arms need a build whose charm reads its bonus from the environment (QUIET=<points>); the game's
# own has no such switch: see README.md. APPDATA is moved aside so no run can touch a player's saves.
GODOT=$1; OUT=$(mkdir -p "$2" && cd "$2" && pwd); P=${PARALLEL:-6}
ROOT=${ROOT:-$(cd "$(dirname "$0")/../../.." && pwd)}
mkdir -p "$OUT/appdata"
export GODOT OUT ROOT
job() {
  q=$1; log=$2; shift 2
  grep -qs "exit=0" "$OUT/$log.txt" && return   # a finished run is not fought again
  APPDATA=$(cygpath -w "$OUT/appdata") LOCALAPPDATA=$(cygpath -w "$OUT/appdata") QUIET=$q \
    "$GODOT" --headless --path "$(cygpath -w "$ROOT/src/Game")" res://Bed/engine_bed.tscn -- \
    --fighter engine --sim "$@" > "$OUT/$log.txt" 2>&1
}
export -f job
PLAIN="--mode campaign --days 180 --campaigns 1600 --accept-ratio 2.0 --offers on --market on --school on --paths on --staff on --bounty on --province on --smith-upgrades on --standing on"
RICH="--charms on --thrown-fit everyone --retire maimed --class-fit torite --train-classes on"
ALL=1,2,3,4,12a,12b,18,24,27,28
ALL17=1,2,3,4,12a,12b,17,18,24,27,28
{
for s in 1 100001 200001; do
  c() { echo "${3:-6} $1-s$s $PLAIN --trial $2 --seed $s ${4:-}"; }
  c base 3,27,28; c r2 2,3,27,28; c r4 3,4,27,28; c r1 1,3,27,28; c r12a 3,12a,27,28; c r12b 3,12b,27,28; c r18 3,18,27,28
  c r12 3,12a,12b,27,28; c all $ALL
  c fields 3,17,27,28; c fields-r18 3,17,18,27,28
  c crowd 3,27,28 6 "--ai-crowd on"; c crowd-r24 3,24,27,28 6 "--ai-crowd on"; c crowd-all $ALL 6 "--ai-crowd on"
  c rich 3,27,28 6 "$RICH"; c rich-r1 1,3,27,28 6 "$RICH"; c rich-r12a 3,12a,27,28 6 "$RICH"; c rich-r12b 3,12b,27,28 6 "$RICH"; c rich-all $ALL 6 "$RICH"
  c crowdkey 3,27,28 6 "--ai-crowd on --policy below:0.5"; c crowdkey-r24 3,24,27,28 6 "--ai-crowd on --policy below:0.5"
  for o in roster strongest weakest healthiest armoured shortestreach; do c order-$o $ALL17 6 "--bridge-order $o"; done
  for q in 6 9 12 18 24; do c charm-quiet$q $ALL $q "--charms on --charm-fit quietmind"; done
  for k in steadyhand irongate longbreath swiftfoot; do c charm-$k $ALL 6 "--charms on --charm-fit $k"; done
  for sc in duel 3v3 patrol ambush katana jitte sai jitte-heavy jitte-armored 3v3-jitte torite-katana 3v3-armored blade-armored; do
    for p in never losing:0.7; do for t in 3 1,3 3,12a 3,12b 1,2,3,4,12a,12b; do
      echo "6 duel-$sc-${p%%:*}-$t-s$s --scenario $sc --battles 20000 --seed $s --policy $p --trial $t"
    done; done
  done
  for sc in 3v3 patrol ambush 3v3-jitte 3v3-armored; do
    b="--scenario $sc --battles 20000 --seed $s --policy never --field bridge"
    echo "6 bridge-$sc-no18-s$s $b --trial 1,2,3,4,12a,12b"
    for o in roster strongest weakest healthiest armoured shortestreach; do
      echo "6 bridge-$sc-$o-s$s $b --trial 1,2,3,4,12a,12b,18 --bridge-order $o"
    done
  done
done
} | sed 's/ *$//' | xargs -P "$P" -L 1 bash -c 'job "$@"' _
