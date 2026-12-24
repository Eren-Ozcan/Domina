#!/bin/bash
# Phase E, the kit, second round. Usage: run-kit-2.sh <host.exe> <output-folder>   # PARALLEL=4; LIST=1 only writes jobs.txt; ALL=1 adds what was not run
#   <host.exe> is src/KitHost built in a copy of the repo with this folder's kit.patch. The beds, the arms and the job
#   runner are the first round's: ../2026-12-phase-e-kit/run-kit.sh. Its control and its J6 reports are not run again here.
#   A finished report is kept, so the script can be stopped and started again.
HOST_=$1; OUT_=$(mkdir -p "$2" && cd "$2" && pwd); FIRST=$(cd "$(dirname "$0")/../2026-12-phase-e-kit" && pwd)/run-kit.sh
eval "$(sed -n '/^PLAIN=/,/^export -f job/p' "$FIRST"; sed -n '/^season() /,/^{$/p' "$FIRST" | sed '$d')"
export HOST=$HOST_ OUT=$OUT_ DOTNET_PROCESSOR_COUNT=${CORES:-2}
J6="--catch-stamina 8 --disarm-chance 0.08"; PL=KIT_PLATE=12,7,5
S=Nodachi:22,Tetsubo:20,Yari:16,Katana:12,Jitte:12,Sai:12,Tanto:12,Poisoned_tanto:12
W2="Duelist:light:1.2,Senior_Student:medium:0,Kurogane:medium:0"
W4="Duelist:light:1.2,Senior_Student:light:0,Kurogane:medium:0"
W5="Duelist:light:1.2,Senior_Student:light:0,Senior_Student:medium:3.0,Kurogane:medium:0"
W6="Duelist:light:1.2,Duelist:medium:1.8,Senior_Student:light:0,Kurogane:heavy:0"
SW="KIT_SWING=$S"; BW="$PL;$SW;KIT_WEAR=$W6"; A="$J6 --power-per-day 0.0084"
tiers() { local n=$1 w=$2 t; shift 2; for t in apprentice legend; do season $n.rich.$t "$w" "$SIX" $RICH $* --difficulty $t; done; }
D="blade club katana jitte blade-armored club-armored spear-armored katana-armored jitte-armored"
{
# 1. the curve, and the last night's powers
for v in 0.0084 0.0076 0.0080 0.0088; do arms A$v $PL "$THREE" "plain rich" $J6 --power-per-day $v; done
arms N0.95 $PL "$THREE" "plain rich" $J6 --final-powers 2.22,2.47,2.72,2.96,3.46
arms N0.98 $PL "$THREE" "plain rich" $J6 --final-powers 2.29,2.55,2.80,3.06,3.57
# 1b. set D: both dials
D_="$J6 --power-per-day 0.0088 --final-powers 2.22,2.47,2.72,2.96,3.46"
arms D $PL "$SIX" plain $D_
arms D $PL "$THREE" rich $D_
for t in apprentice legend; do season D.rich.$t $PL "$THREE" $RICH $D_ --difficulty $t; done
# 2. two-handers
B="plain buy-nodachi buy-katana buy-tetsubo"
sw() { arms $1 "$PL;KIT_SWING=$2" 1 "$3" $J6; [ -z "$4" ] || some $1 "$PL;KIT_SWING=$2" 1 "$4" $J6; }
for t in "T18 Nodachi:18,Tetsubo:17,Yari:15" "T21 Nodachi:21,Tetsubo:18,Yari:16" "T25 Nodachi:25,Tetsubo:21,Yari:17"; do set -- $t
  sw $1 $2 "$B" "$D poison poison-armored"; dressed $1 "$PL;KIT_SWING=$2" 1 $J6; done
sw T25 Nodachi:25,Tetsubo:21,Yari:17 buy-yari
arms J6 $PL "$THREE" buy-katana $J6; arms J6 $PL 1 buy-yari $J6
sw H1 Nodachi:20,Tetsubo:18 "$B buy-yari" "$D"
sw H2 Nodachi:22,Tetsubo:20 "$B buy-yari" "$D"
sw H3 Nodachi:25,Tetsubo:22 "$B buy-yari" "$D"
sw L2 Nodachi:22,Tetsubo:20,Katana:12,Jitte:12,Sai:12 "$B buy-yari" "$D"
sw L3 Nodachi:22,Tetsubo:20,Yari:16,Katana:12,Jitte:12,Sai:12 "$B buy-yari"
sw L4 Nodachi:20,Tetsubo:18,Yari:16,Katana:11,Jitte:11,Sai:11 "$B buy-yari" "$D"
arms P2 "$PL;KIT_TWOHAND_PRICE=2" 1 "plain buy-nodachi buy-tetsubo" $J6
for t in "D30 KIT_STEEL=Nodachi:30,Tetsubo:27" "I19 KIT_PACE=Nodachi:1.9,Tetsubo:1.8"; do set -- $t
  arms $1 "$PL;$2" 1 "plain buy-nodachi buy-tetsubo" $J6; some $1 "$PL;$2" 1 "blade club blade-armored club-armored" $J6; done
# 3. the chosen swing prices
arms S "$PL;$SW" "$THREE" "plain buy-nodachi buy-tetsubo buy-katana" $J6
SEEDS=1 beds S "$PL;$SW" $J6
some S "$PL;$SW" "100001 200001" "jitte-heavy katana-heavy" $J6
some J6 $PL "100001 200001" "jitte-heavy katana-heavy" $J6
# 4. armour on enemies (B0.0092 is the chosen row)
arms W1 "$PL;KIT_WEAR=$W2" "1 100001" plain $J6
arms W4 "$PL;KIT_WEAR=$W4" "1 100001" plain $J6
arms X6 "$PL;KIT_WEAR=$W6" "$THREE" plain $J6
arms SW4 "$PL;$SW;KIT_WEAR=$W4" "$THREE" plain $J6
arms SW5 "$PL;$SW;KIT_WEAR=$W5" "$THREE" plain $J6
arms SW2 "$PL;$SW;KIT_WEAR=$W2" "$THREE" plain $J6
for v in 0.0084 0.0088; do arms B$v "$BW" "$THREE" "rich plain" $J6 --power-per-day $v; done
# 5. the two sets and today, six seeds, all three tiers
arms A0.0084 $PL "$SIX" "rich plain" $A; tiers A0.0084 $PL $A
arms B0.0092 "$BW" "$SIX" "rich plain" $J6; tiers B0.0092 "$BW" $J6
for t in apprentice legend; do season now.rich.$t - "$THREE" $RICH --difficulty $t; done
if [ -n "$ALL" ]; then # what the README lists as not run
arms S "$PL;$SW" "$THREE" "smith-forge rich rich-armed" $J6
arms Splate "$SW" "$THREE" "plain smith-forge" $J6
arms Sdrop "$PL;$SW" "$THREE" plain --catch-stamina 8
arms Sbind "$PL;$SW" "$THREE" "rich rich-armed" --disarm-chance 0.08
for x in "Splate $SW $J6" "Sdrop $PL;$SW --catch-stamina 8" "Sbind $PL;$SW --disarm-chance 0.08"; do set -- $x; n=$1 w=$2; shift 2
  dressed $n "$w" 1 $*; some $n "$w" 1 "blade-armored club-armored jitte jitte-armored jitte-heavy" $*; done
arms B0.0092 "$BW" "$THREE" "smith-forge buy-nodachi buy-tetsubo buy-katana rich-armed dok dok-armed" $J6
fi
} | sed 's/ *$//' | awk '!seen[$1]++' > "$OUT/jobs.txt"
[ -n "$LIST" ] && exit 0
xargs -P "${PARALLEL:-4}" -L 1 bash -c 'job "$@"' _ < "$OUT/jobs.txt"
