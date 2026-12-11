#!/bin/bash
# The five resolver fixes (docs/PLAN-ENGINE-RESOLUTION.md, section 4), each measured as its own rule.
# Usage: run-fixes.sh <path-to-Godot_console.exe> <output-folder>   # PARALLEL=12
#
#   <fixes>/duel/      every duel scenario, 20,000 fights, both policies, on the same seeds (report + CSV)
#   <fixes>/campaign/  the plain and rich beds of ../phase-c/run-phase-c.sh, six seeds a tier
#   <fixes>/demo.txt, demo-match.txt   the arena's demo 3v3 and the same roster in a match, 20,000 fights
#
# <fixes> is none (the reference resolver line for line), each fix alone, and all.
# Then: python docs/engine-bed/2026-12-resolver-fixes/compare-fixes.py <output-folder>
GODOT=$1
OUT=$(mkdir -p "$2" && cd "$2" && pwd)
ROOT=$(cd "$(dirname "$0")/../../.." && pwd)
P=${PARALLEL:-12}
SETS=${SETS:-"none all bind freehits crowd yield chargecount"}
export GODOT OUT ROOT

dotnet build "$ROOT/src/Game/Domina.Game.csproj" -c Debug -p:Optimize=true --no-incremental > "$OUT/build.txt" 2>&1 \
  || { echo "build failed, see $OUT/build.txt"; exit 1; }

# <fixes> <log> <the bed's arguments...>
job() {
  fixes=$1; log=$2; shift 2
  "$GODOT" --headless --path "$ROOT/src/Game" res://Bed/engine_bed.tscn -- \
    --fighter engine --fixes "$fixes" "$@" > "$OUT/$fixes/$log.txt" 2>&1
}
export -f job

PLAIN="--mode campaign --days 180 --campaigns 1600 --accept-ratio 2.0 --offers on --market on --school on --paths on --staff on --bounty on --province on --smith-upgrades on --standing on"
RICH="$PLAIN --charms on --thrown-fit everyone --retire maimed --class-fit torite --train-classes on"
SCENARIOS=$("$GODOT" --headless --path "$ROOT/src/Game" res://Bed/engine_bed.tscn -- --fighter core --sim --help 2>&1 \
  | sed -n '/Scenarios:/,/^$/p' | awk 'NR>1 && NF {print $1}')

for f in $SETS; do mkdir -p "$OUT/$f/duel" "$OUT/$f/campaign" "$OUT/$f/log/duel" "$OUT/$f/log/campaign"; done
{
  for f in $SETS; do
    for tier in apprentice master legend; do
      for seed in 1 100001 200001 300001 400001 500001; do
        echo "$f log/campaign/plain-$tier-s$seed --report $OUT/$f/campaign/plain-$tier-s$seed.txt --sim $PLAIN --difficulty $tier --seed $seed"
        echo "$f log/campaign/rich-$tier-s$seed --report $OUT/$f/campaign/rich-$tier-s$seed.txt --sim $RICH --difficulty $tier --seed $seed"
      done
    done
  done
  for f in $SETS; do
    echo "$f demo --fights 20000"
    echo "$f demo-match --match --fights 20000"
    for s in $SCENARIOS; do
      for policy in never losing:0.7; do
        n=$s-${policy//[:.]/}
        echo "$f log/duel/$n --report $OUT/$f/duel/$n.txt --sim --scenario $s --battles 20000 --seed 1 --policy $policy --out $OUT/$f/duel/$n.csv"
      done
    done
  done
} | xargs -P "$P" -L 1 bash -c 'job "$@"' _
