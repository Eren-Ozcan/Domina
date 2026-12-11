#!/bin/bash
# The five field features (docs/GDD.md, section 4), each against the open field on the same seeds.
# Usage: run-fields.sh <path-to-Godot_console.exe> <output-folder>   # PARALLEL=8
#
#   <scenario>@<field>.txt/.csv         every duel scenario below, 20,000 fights, seed 1, policy never
#   <scenario>@<field>-<number>.txt     the sweeps; the letter names the number (see runs.txt)
#   demo/<field>.txt/.log               the arena's demo 3v3, seeds 1-20000, one line a fight
#
# Then: python docs/engine-bed/2026-12-field-features/compare-fields.py <output-folder>
GODOT=$1
OUT=$(mkdir -p "$2/demo" && cd "$2" && pwd)
HERE=$(cd "$(dirname "$0")" && pwd)
ROOT=$(cd "$HERE/../../.." && pwd)
P=${PARALLEL:-8}
command -v cygpath > /dev/null && OUT=$(cygpath -m "$OUT") && ROOT=$(cygpath -m "$ROOT")
export GODOT OUT ROOT

dotnet build "$ROOT/src/Game/Domina.Game.csproj" -c Debug -p:Optimize=true --no-incremental > "$OUT/build.txt" 2>&1 \
  || { echo "build failed, see $OUT/build.txt"; exit 1; }

bed() { "$GODOT" --headless --path "$ROOT/src/Game" res://Bed/engine_bed.tscn -- --fighter engine "$@"; }

# <name> <scenario> <the sim's arguments...>
job() {
  name=$1; scenario=$2; shift 2
  bed --report "$OUT/$name.txt" --sim --scenario "$scenario" --battles 20000 --seed 1 --policy never \
    --out "$OUT/$name.csv" "$@" > "$OUT/$name.log" 2>&1 || echo "failed: $name, see $OUT/$name.log"
}
export -f bed job

grep -v '^#' "$HERE/runs.txt" | tr -d '\r' | xargs -P "$P" -L 1 bash -c 'job "$@"' _

for field in open fog mud bridge night tate; do
  bed --fights 20000 --field $field --digest "$OUT/demo/$field.txt" > "$OUT/demo/$field.log" 2>&1
done
