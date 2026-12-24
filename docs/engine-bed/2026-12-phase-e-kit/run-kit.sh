#!/bin/bash
# Phase E, the kit: plate, blunt weapons, the hooks and the poisoned knife, read and swept together.
# Usage: run-kit.sh <host.exe> <output-folder>     # PARALLEL=6 CORES=2; HOST_NORMAL=1 takes off the low priority
#   <host.exe> is src/KitHost built in a copy of the repo with kit.patch applied (see README.md, "How it was run").
#   A finished report is kept, so the script can be stopped and started again. LIST=1 only writes jobs.txt.
#
# season: <set>.<arm>-s<seed>.txt, 1,600 dojos x 180 days.  duel: duel-<set>-<bed>-s<seed>.txt, 20,000 fights.
# The set is the numbers of the game ("now" is today's), the arm is what the dojo does (see "arms" below).
export HOST=$1 OUT=$(mkdir -p "$2" && cd "$2" && pwd) DOTNET_PROCESSOR_COUNT=${CORES:-2}
PLAIN="--mode campaign --days 180 --campaigns 1600 --accept-ratio 2.0 --offers on --market on --school on --paths on --staff on --bounty on --province on --smith-upgrades on --standing on --trial 1,2,3,4,5,12a,12b,18,19,24,27,28,29"
RICH="$PLAIN --charms on --thrown-fit everyone --retire maimed --class-fit torite --train-classes on"
DOK=${RICH/torite/dokushi}
FIGHT=1,2,3,4,5,12a,12b,18,19     # the game's rules that a single fight reads
THREE="1 100001 200001"; SIX="$THREE 300001 400001 500001"

job() { # <name> <switches, joined by ;, or -> <sim args...>
  name=$1; sw=$2; shift 2
  tail -n 1 "$OUT/$name.txt" 2>/dev/null | tr -d '\r' | grep -q '^exit=0$' && exit 0
  tr=; [ "$1" = --trace ] && { tr=--trace; shift; }
  [ "$sw" = - ] || export ${sw//;/ }
  "$HOST" $tr "$@" > "$OUT/$name.part" 2>&1; mv "$OUT/$name.part" "$OUT/$name.txt"
}
export -f job
season() { local a=$1 w=$2 seeds=$3 s; shift 3; for s in $seeds; do echo "$a-s$s $w $* --seed $s"; done; }
duel() { local a=$1 w=$2 seeds=$3 c=$4 s; shift 4
  for s in $seeds; do echo "duel-$a-$c-s$s $w --trace --scenario ${c%%+*} --battles 20000 --policy losing:0.7 --trial ${TRIAL:-$FIGHT} --seed $s $*"; done; }

# gift-*: handed to everybody for nothing. buy-*: bought for everybody at the counter's price.
# smith-*: what the policy asks its smith for (plain asks for plate and for a reforged blade).
# *-armed: the class buys its implement at the rack's price. *-given: the same for 1% of it.
arms() { local a=$1 w=$2 seeds=$3 list=$4 x k bed j; shift 4
  for x in $list; do
    k=; bed=$PLAIN
    case $x in
      plain) ;;
      smith-*) k=KIT_SMITH=${x#smith-} ;;
      gift-light|gift-medium|gift-heavy) k="KIT_SMITH=none;KIT_GIFT_ARMOR=${x#gift-}" ;;
      buy-medium) k="KIT_SMITH=none;KIT_BUY_ARMOR=medium" ;;
      gift-*) k=KIT_GIFT_WEAPON=${x#gift-} ;;
      buy-*) k=KIT_BUY_WEAPON=${x#buy-} ;;
      rich) bed=$RICH ;; rich-armed) bed="$RICH --arm-fit class" ;; rich-given) bed="$RICH --arm-fit class --weapon-gold 0.01" ;;
      dok) bed=$DOK ;; dok-armed) bed="$DOK --arm-fit class" ;; dok-given) bed="$DOK --arm-fit class --weapon-gold 0.01" ;;
    esac
    j=$w; [ "$w" = - ] && j=$k || { [ -n "$k" ] && j="$w;$k"; }
    season $a.$x "${j:--}" "$seeds" $bed $*
  done; }
some() { local a=$1 w=$2 seeds=$3 list=$4 c; shift 4; for c in $list; do duel $a $w "$seeds" $c $*; done; }
dressed() { local a=$1 w=$2 seeds=$3 k; shift 3; for k in light medium heavy; do duel $a $w "$seeds" 3v3+$k --armor $k $*; done; }
kits() { local a=$1 w=$2 seeds=$3; shift 3; dressed $a $w "$seeds" $*; duel $a $w "$seeds" veteran $*; }
beds() { local a=$1 w=$2 k n=${SEEDS:-$THREE}; shift 2; dressed $a $w "$n" $*; some $a $w "$n" "veteran $ALLBEDS" $*
  for k in light medium heavy; do duel $a $w "$n" 3v3-poison+$k --armor $k $*; done; }
PLATE="blade club blade-armored club-armored katana-armored torite-katana-armored jitte-armored poison-armored"
HOOKS="jitte sai jitte-heavy"
ALLBEDS="$PLATE $HOOKS katana katana-heavy torite-katana torite-katana-heavy poison poison-unclassed tanto tanto-armored spear-armored 3v3 patrol 3v3-armored"
CAUSE="blade-armored club-armored katana-armored jitte-armored torite-katana-armored jitte jitte-heavy poison poison-armored blade club"
cause() { local a=$1 w=$2; shift 2; dressed $a $w "$THREE" $*; some $a $w "$THREE" "$CAUSE" $*; }
joint() { local n=$1 w=$2 l=$3; shift 3; arms $n $w "$THREE" "$l" $*; kits $n $w 1 $*; some $n $w 1 "$PLATE $HOOKS" $*; }

{
# 1. today's game
arms now - "$THREE" "plain smith-none smith-plate smith-forge gift-light gift-medium gift-heavy buy-medium gift-katana buy-katana gift-nodachi buy-nodachi gift-tetsubo buy-tetsubo rich rich-armed rich-given dok dok-armed dok-given"
beds now -
echo "season-trace - --trace ${PLAIN/--campaigns 1600/--campaigns 200} --seed 1"
# 2. causes: one mechanism taken out at a time
cause breath - --stamina-regen 100
cause noslow - --armor-attack-penalty 0
cause nosoak KIT_PLATE_SOAK=0
cause nodrop - --disarm-chance 0
cause nostun - --stun-chance 0
TRIAL=2,3,4,5,12a,12b,18,19; cause no1 -; cause no1breath - --stamina-regen 100; TRIAL=
# 3. one lever at a time
P="plain smith-forge gift-medium gift-heavy"
for v in 1.00 1.25 1.50; do arms slow$v - "$THREE" "$P" --armor-attack-penalty $v; kits slow$v - 1 --armor-attack-penalty $v; done
for v in 0.25 0.5 1.0 1.5; do arms load$v KIT_LOAD_STAMINA=$v "$THREE" "$P"; kits load$v KIT_LOAD_STAMINA=$v 1; done
for v in 1.5 2.0; do arms price$v KIT_PLATE_PRICE=$v "$THREE" plain; done
for v in 0.85 0.70; do arms iron$v KIT_PLATE_SOAK=$v "$THREE" "plain gift-heavy"; done
for v in 0.85 0.70 0.55; do kits iron$v KIT_PLATE_SOAK=$v 1; some iron$v KIT_PLATE_SOAK=$v 1 "$PLATE"; done
for v in 0.8 0.6; do arms soak$v KIT_BLUNT_SOAK=$v "$THREE" "plain buy-tetsubo"; done
for v in 0.8 0.6 0.4; do kits soak$v KIT_BLUNT_SOAK=$v 1; some soak$v KIT_BLUNT_SOAK=$v 1 "$PLATE"; done
some hooks0.6 "KIT_BLUNT_SOAK=0.6;KIT_BLUNT_HOOKS=1" 1 jitte-armored
arms steel32 KIT_TETSUBO=32 "$THREE" "plain buy-tetsubo"; kits steel32 KIT_TETSUBO=32 1; some steel32 KIT_TETSUBO=32 1 "club club-armored"
arms drop0.08 - "$THREE" "plain buy-tetsubo buy-nodachi" --disarm-chance 0.08
for v in 0.08 0.10; do some drop$v - 1 "$PLATE 3v3-armored" --disarm-chance $v; done
for v in 12 8; do arms catch$v - "$THREE" "rich rich-armed" --catch-stamina $v
  some catch$v - 1 "$HOOKS jitte-armored torite-katana torite-katana-armored torite-katana-heavy" --catch-stamina $v; done
for v in 0.25 0; do arms hookprice$v KIT_CATCH_PREMIUM=$v "$THREE" rich-armed; done
arms dose2.0 - "$THREE" dok-armed --poison-damage 2.0
for v in 2.0 1.5; do some dose$v - 1 "poison poison-unclassed poison-armored 3v3-poison" --poison-damage $v; done
arms sick0 - "$THREE" dok-armed --sick-accuracy 0; some sick0 - 1 "poison poison-unclassed poison-armored" --sick-accuracy 0
arms doseprice2.5 KIT_POISON_PREMIUM=2.5 "$THREE" dok-armed
arms foe-medium KIT_ENEMY_ARMOR=medium "$THREE" "plain smith-forge gift-heavy buy-nodachi buy-tetsubo rich rich-armed dok dok-armed"
arms foe-medium2.2 "KIT_ENEMY_ARMOR=medium;KIT_ENEMY_POWER=2.2" "$THREE" plain
# 4. joint sets
W="plain gift-heavy rich rich-armed"
joint J1 KIT_PLATE=12,7,5 "$W" --catch-stamina 8
joint J2 "KIT_PLATE=12,7,5;KIT_BLUNT_SOAK=0.8" "$W" --catch-stamina 8
joint J3 KIT_BLUNT_SOAK=0.6 "$W" --catch-stamina 8
joint J4 KIT_PLATE=11,6,5 "$W" --catch-stamina 8
joint J5 "KIT_LOAD_STAMINA=0.25;KIT_BLUNT_SOAK=0.8" "plain gift-heavy" --catch-stamina 8
joint J6 KIT_PLATE=12,7,5 "plain gift-heavy" --catch-stamina 8 --disarm-chance 0.08
# 5. the control and the two finalists: the bought arms on six seeds, the rest on three; the finalists' duels on seed 1
BOUGHT="plain rich rich-armed dok dok-armed smith-forge"; REST="gift-heavy buy-nodachi buy-tetsubo smith-none gift-medium"
arms now - "$SIX" "$BOUGHT"
arms J6 KIT_PLATE=12,7,5 "$SIX" "$BOUGHT" --catch-stamina 8 --disarm-chance 0.08
arms J2 "KIT_PLATE=12,7,5;KIT_BLUNT_SOAK=0.8" "$SIX" "$BOUGHT" --catch-stamina 8
arms J6 KIT_PLATE=12,7,5 "$THREE" "$REST" --catch-stamina 8 --disarm-chance 0.08
TRIAL=2,3,4,5,12a,12b,18,19; some J6-no1 KIT_PLATE=12,7,5 "$THREE" jitte-armored --catch-stamina 8 --disarm-chance 0.08; TRIAL=
some J6 KIT_PLATE=12,7,5 "$THREE" jitte-armored --catch-stamina 8 --disarm-chance 0.08
SEEDS=1 beds J6 KIT_PLATE=12,7,5 --catch-stamina 8 --disarm-chance 0.08
} | sed 's/ *$//' | awk '!seen[$1]++' > "$OUT/jobs.txt"
[ -n "$LIST" ] && exit 0
xargs -P "${PARALLEL:-6}" -L 1 bash -c 'job "$@"' _ < "$OUT/jobs.txt"
