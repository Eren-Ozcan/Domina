#!/bin/bash
# Phase E, the re-read: charms, honour, tiers and closure on the engine's fight with the rules the game is played under.
# Usage: run-reread.sh <host.exe> <output-folder>     # PARALLEL=6 CORES=2; LIST=1 only writes jobs.txt
#   <host.exe> is ../2026-12-phase-e-first-read/host built in a copy of the repo. A finished report is kept.
# Writes <output-folder>/<arm>-s<seed>.txt, 1,600 dojos x 180 days each; read them with summarise.py.
export HOST=$1 OUT=$(mkdir -p "$2" && cd "$2" && pwd) DOTNET_PROCESSOR_COUNT=${CORES:-2}
PLAIN="--mode campaign --days 180 --campaigns 1600 --accept-ratio 2.0 --offers on --market on --school on --paths on --staff on --bounty on --province on --smith-upgrades on --standing on --trial 1,2,3,4,5,12a,12b,17,18,19,24,27,28,29"
RICH="$PLAIN --charms on --thrown-fit everyone --retire maimed --class-fit torite --train-classes on"
NOMAP=${PLAIN/--province on/--province off}
SIX="1 100001 200001 300001 400001 500001"
job() {
  f="$OUT/$1"; shift
  tail -n 1 "$f.txt" 2>/dev/null | tr -d '\r' | grep -q '^exit=0$' && exit 0
  "$HOST" engine "$@" > "$f.part" 2>&1; echo "exit=$?" >> "$f.part"; mv "$f.part" "$f.txt"
}
export -f job
arm() { local n=$1 s; shift; for s in $SIX; do echo "$n-s$s $* --seed $s"; done; }
{
  arm plain-master $PLAIN; arm rich-master $RICH
  # charms at the locked prices, then the rungs beside them (--charm-price is a factor on each charm's own price)
  for c in irongate swiftfoot steadyhand longbreath quietmind; do arm charm-$c $PLAIN --charms on --charm-fit $c; done
  arm price-irongate-40 $PLAIN --charms on --charm-fit irongate --charm-price 0.33333
  arm price-swiftfoot-120 $PLAIN --charms on --charm-fit swiftfoot --charm-price 1.5
  for c in steadyhand longbreath; do arm price-$c-120 $PLAIN --charms on --charm-fit $c --charm-price 3; done
  arm price-quietmind-120 $PLAIN --charms on --charm-fit quietmind --charm-price 4
  arm price-irongate-160 $PLAIN --charms on --charm-fit irongate --charm-price 1.33333
  arm price-irongate-200 $PLAIN --charms on --charm-fit irongate --charm-price 1.66667
  # honour
  for v in 20 40; do arm seppuku-$v $PLAIN --seppuku-threshold $v; done
  for v in 0 1.5; do arm decay-$v $PLAIN --honor-decay $v; done
  for v in 0 8 20; do arm flee-$v $PLAIN --policy below:0.6 --retreat-honor $v; done
  for v in 4 6 8; do arm week-$v $PLAIN --missed-week-honor $v; done
  for v in 0 4 5; do arm hide-week-$v $PLAIN --hide on --missed-week-honor $v; arm hide-nomap-week-$v $NOMAP --hide on --missed-week-honor $v; done
  # tiers
  for t in apprentice legend; do arm rich-$t $RICH --difficulty $t; arm plain-$t $PLAIN --difficulty $t; done
  # closure
  for v in 0.85 1.15; do arm night-$v $RICH --night-power $v; done
  arm no-school $RICH --school off --paths off --staff off
  arm accept-all ${PLAIN/--accept-ratio 2.0/}
  for v in all maimed; do arm retire-$v $PLAIN --retire $v; done
  arm no-smith ${PLAIN/--smith-upgrades on/--smith-upgrades off}
  # what moved the hiding and the fleeing dojo: the same arms without the rule that closes a stranded dojo (No. 27)
  arm no27-plain-master ${PLAIN/27,28,29/28,29}; arm no27-flee-8 ${PLAIN/27,28,29/28,29} --policy below:0.6 --retreat-honor 8
  arm no27-hide-week-5 ${PLAIN/27,28,29/28,29} --hide on; arm no27-hide-nomap-week-5 ${NOMAP/27,28,29/28,29} --hide on
} > "$OUT/jobs.txt"
[ -n "$LIST" ] && exit 0
xargs -P "${PARALLEL:-6}" -L 1 bash -c 'job "$@"' _ < "$OUT/jobs.txt"
