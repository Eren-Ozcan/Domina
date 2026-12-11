#!/bin/bash
# The balance trial's batches, all on the engine's fight, 1600 dojos x 180 days a run.
# Usage: run-trial.sh <host.exe> <output-folder>     # PARALLEL=8; a report already there is kept; LIST=1 only writes the jobs
#   <host.exe> is ../2026-12-phase-e-first-read/host built in a copy of the repo with its season-kit.patch (README.md, "Re-running it").
# Writes <output-folder>/<arm>-s<seed>-<set>.txt, where <set> is the --trial asked for (off, 2, 3 ... all); read them with summarise.py.
HOST=$1; OUT=$(mkdir -p "$2" && cd "$2" && pwd); P=${PARALLEL:-8}
export HOST OUT
PLAIN="--mode campaign --days 180 --campaigns 1600 --accept-ratio 2.0 --offers on --market on --school on --paths on --staff on --bounty on --province on --smith-upgrades on --standing on"
RICH="$PLAIN --charms on --thrown-fit everyone --retire maimed --class-fit torite --train-classes on"
SIX="1 100001 200001 300001 400001 500001"; THREE="1 100001 200001"
job() { # <arm> <seed> <set> <kit> <args...>
  f="$OUT/$1-s$2-$3.txt"; [ -s "$f" ] && exit 0; seed=$2; set=$3; k=$4; shift 4
  case $k in a:*) export SEASON_ARMOR=${k#a:} ;; esac
  t=""; [ "$set" != off ] && t="--trial $set"
  "$HOST" engine --time "$@" $t --seed "$seed" > "$f.part" 2>&1 && mv "$f.part" "$f"
}
export -f job
arm() { # <name> <seeds> <sets> <kit: - | a:<armour>> <args...>
  n=$1; seeds=$2; sets=$3; k=$4; shift 4
  for s in $seeds; do for w in $sets; do echo "$n $s $w $k $*"; done; done
}
{
  # A. nothing, everything, and each rule alone
  arm plain "$SIX" "off all" - $PLAIN; arm rich "$SIX" "off all" - $RICH
  arm plain "$THREE" "2 3 4 17 27 28" - $PLAIN; arm rich "$THREE" "2 3 4 17 27 28" - $RICH
  # A. rule 2's number, swept (0.10 is the default, above)
  for b in 0.05 0.20 0.40; do arm plain-b$b "$THREE" "2" - $PLAIN --shoulder-block $b; arm rich-b$b "$THREE" "2" - $RICH --shoulder-block $b; done
  # B. Phase E's groups, off and on (controls: plain, rich)
  for t in apprentice legend; do arm rich-$t "$SIX" "off all" - $RICH --difficulty $t; done
  for c in irongate swiftfoot steadyhand longbreath quietmind; do arm charm-$c "$SIX" "off all" - $PLAIN --charms on --charm-fit $c; done
  arm seppuku-20 "$SIX" "off all" - $PLAIN --seppuku-threshold 20
  arm seppuku-40 "$SIX" "off all" - $PLAIN --seppuku-threshold 40
  arm decay-0 "$SIX" "off all" - $PLAIN --honor-decay 0
  arm decay-1.5 "$SIX" "off all" - $PLAIN --honor-decay 1.5
  arm retire-all "$SIX" "off all" - $PLAIN --retire all
  arm retire-maimed "$SIX" "off all" - $PLAIN --retire maimed
  NOSMITH="${PLAIN/--smith-upgrades on/--smith-upgrades off}"
  arm no-smith "$SIX" "off all" - $NOSMITH
  for a in light medium heavy; do arm kit-$a "$SIX" "off all" a:$a $NOSMITH; done
  arm night-0.85 "$SIX" "off all" - $RICH --night-power 0.85
  arm night-1.15 "$SIX" "off all" - $RICH --night-power 1.15
  # C. what the player gets: the artificial crowd judging
  arm plain-crowd "$THREE" "off all" - $PLAIN --ai-crowd on; arm rich-crowd "$THREE" "off all" - $RICH --ai-crowd on
} > "$OUT/jobs.txt"
[ -n "$LIST" ] && exit 0
xargs -P "$P" -L 1 bash -c 'job "$@"' _ < "$OUT/jobs.txt"
