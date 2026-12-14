#!/bin/bash
# No. 5, 19 and 29 after the user's answers of 2026-12-23, each alone and all three together.
# Usage: run-followup.sh <path-to-Godot_console.exe> <output-folder>   # PARALLEL=6 ROOT=<repo or copy>
# Reports: <arm>-s<seed>.txt. APPDATA is moved aside so no run can touch a player's saves.
export G=$1; export OUT=$(mkdir -p "$2" && cd "$2" && pwd)
export ROOT=${ROOT:-$(cd "$(dirname "$0")/../../.." && pwd)}
mkdir -p "$OUT/appdata"; export APPDATA=$(cygpath -w "$OUT/appdata") LOCALAPPDATA=$(cygpath -w "$OUT/appdata")
job(){ log=$1; shift; grep -qs "exit=0" "$OUT/$log.txt" && return
 "$G" --headless --path "$(cygpath -w $ROOT/src/Game)" res://Bed/engine_bed.tscn -- --fighter engine --sim "$@" > "$OUT/$log.txt" 2>&1; }
export -f job
PLAIN="--mode campaign --days 180 --campaigns 1600 --accept-ratio 2.0 --offers on --market on --school on --paths on --staff on --bounty on --province on --smith-upgrades on --standing on"
RICH="--charms on --thrown-fit everyone --retire maimed --class-fit torite --train-classes on"
B=1,2,3,4,12a,12b,18,24,27,28; Q="--charms on --charm-fit quietmind"
{ for s in 1 100001 200001; do
 c(){ echo "$1-s$s $PLAIN --trial $2 --seed $s ${3:-}"; }
 c before $B; c r5 $B,5; c r19 $B,19; c r29 $B,29; c now $B,5,19,29
 c quiet-before $B "$Q"; c quiet-r29 $B,29 "$Q"; c quiet-r5 $B,5 "$Q"; c quiet-now $B,5,19,29 "$Q"
 c rich-before $B "$RICH"; c rich-r5 $B,5 "$RICH"; c rich-r29 $B,29 "$RICH"; c rich-now $B,5,19,29 "$RICH"
 c fields-before $B,17; c fields-r19 $B,17,19; c fields-now $B,17,5,19,29
 for sc in 3v3 patrol ambush 3v3-jitte 3v3-armored; do for t in 1,2,3,4,12a,12b,18 1,2,3,4,12a,12b,18,5 1,2,3,4,12a,12b,18,19; do
  for f in bridge open; do [[ $f = open && $t = *19 ]] || echo "duel-$sc-$f-$t-s$s --scenario $sc --battles 20000 --seed $s --policy never --field $f --trial $t"; done; done; done
done; } | sed 's/ *$//' | xargs -P "${PARALLEL:-6}" -L 1 bash -c 'job "$@"' _
