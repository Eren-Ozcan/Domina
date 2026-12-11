#!/bin/bash
# Phase E, first read: every season arm on the core and on the engine's fight, same seeds.
# Usage: run-first-read.sh <host.exe> <output-folder>     # PARALLEL=4; a report already there is kept
#   <host.exe> is host/PhaseEHost built in a copy of the repo (see README.md, "Re-running it").
# Writes <output-folder>/<arm>-s<seed>-<core|engine>.txt; read them with summarise.py.
HOST=$1; OUT=$(mkdir -p "$2" && cd "$2" && pwd); P=${PARALLEL:-4}
export HOST OUT
PLAIN="--mode campaign --days 180 --campaigns 1600 --accept-ratio 2.0 --offers on --market on --school on --paths on --staff on --bounty on --province on --smith-upgrades on --standing on"
RICH="$PLAIN --charms on --thrown-fit everyone --retire maimed --class-fit torite --train-classes on"
SIX="1 100001 200001 300001 400001 500001"; THREE="1 100001 200001"
job() {
  f="$OUT/$1-s$2-$3.txt"; [ -s "$f" ] && exit 0; k=$4; seed=$2; who=$3; shift 4
  case $k in a:*) export SEASON_ARMOR=${k#a:} ;; w:*) export SEASON_WEAPON=${k#w:} ;; esac
  "$HOST" "$who" --time "$@" --seed "$seed" > "$f.part" 2>&1 && mv "$f.part" "$f"
}
export -f job
arm() { # <name> <seeds> <kit: - | a:<armour> | w:<weapon>> <args...>
  n=$1; seeds=$2; k=$3; shift 3
  for s in $seeds; do for w in core engine; do echo "$n $s $w $k $*"; done; done
}
{
  # 1. tiers and closure
  for t in master apprentice legend; do arm rich-$t "$SIX" - $RICH --difficulty $t; arm plain-$t "$SIX" - $PLAIN --difficulty $t; done
  # 2. charms at the locked prices (control: plain-master)
  for c in irongate swiftfoot steadyhand longbreath quietmind; do arm charm-$c "$SIX" - $PLAIN --charms on --charm-fit $c; done
  # 3. honour (control: plain-master)
  arm seppuku-20 "$THREE" - $PLAIN --seppuku-threshold 20
  arm seppuku-40 "$THREE" - $PLAIN --seppuku-threshold 40
  arm decay-0 "$THREE" - $PLAIN --honor-decay 0
  arm decay-1.5 "$THREE" - $PLAIN --honor-decay 1.5
  for r in 0 8 20; do arm flee-$r "$THREE" - $PLAIN --policy below:0.6 --retreat-honor $r; done
  for m in 6; do arm week-$m "$THREE" - $PLAIN --missed-week-honor $m; done
  for m in 0 4 5; do arm hide-week-$m "$THREE" - $PLAIN --hide on --missed-week-honor $m; done
  # 4. the season's closure
  arm night-0.85 "$THREE" - $RICH --night-power 0.85
  arm night-1.15 "$THREE" - $RICH --night-power 1.15
  arm power-0.0096 "$THREE" - $RICH --power-per-day 0.0096
  arm beds-8 "$THREE" - $PLAIN --roster-cap 8
  arm beds-10 "$THREE" - $PLAIN --roster-cap 10
  arm no-school "$THREE" - $RICH --school off --paths off --staff off
  arm accept-all "$THREE" - ${PLAIN/--accept-ratio 2.0/}
  arm retire-all "$THREE" - $PLAIN --retire all
  arm retire-maimed "$THREE" - $PLAIN --retire maimed
  arm hide-nomap "$THREE" - ${PLAIN/--province on/--province off} --hide on
  for m in 0 4; do arm hide-nomap-week-$m "$THREE" - ${PLAIN/--province on/--province off} --hide on --missed-week-honor $m; done
  # 5. the four conclusions of the fight re-read
  arm arm-torite "$THREE" - $RICH --arm-fit class
  arm dokushi "$THREE" - ${RICH/torite/dokushi}
  arm arm-dokushi "$THREE" - ${RICH/torite/dokushi} --arm-fit class
  arm arm-torite-gift "$THREE" - $RICH --arm-fit class --weapon-gold 0.01   # the price the rows of #19 and #23 were read at
  arm arm-dokushi-gift "$THREE" - ${RICH/torite/dokushi} --arm-fit class --weapon-gold 0.01
  arm no-smith "$THREE" - ${PLAIN/--smith-upgrades on/--smith-upgrades off}
  for a in light medium heavy; do arm kit-$a "$THREE" a:$a ${PLAIN/--smith-upgrades on/--smith-upgrades off}; done
  for w in nodachi tetsubo; do arm weapon-$w "$THREE" w:$w $PLAIN; done
  # 6. the charm stall's other rungs (the price switch is a factor on each charm's own price)
  arm price-irongate-40 "$THREE" - $PLAIN --charms on --charm-fit irongate --charm-price 0.33333
  arm price-steadyhand-120 "$THREE" - $PLAIN --charms on --charm-fit steadyhand --charm-price 3
  arm price-quietmind-120 "$THREE" - $PLAIN --charms on --charm-fit quietmind --charm-price 4
  # 7. the plain bed again on seeds the first six never touch: is the engine's plain-bed loss of nights real?
  FAR="900001 1000001 1100001 1200001 1300001 1400001"
  for t in apprentice master legend; do arm fresh-$t "$FAR" - $PLAIN --difficulty $t; done
} > "$OUT/jobs.txt"
[ -n "$LIST" ] && exit 0
xargs -P "$P" -L 1 bash -c 'job "$@"' _ < "$OUT/jobs.txt"
