#!/usr/bin/env python3
"""Reads the kit reading's reports. Usage: summarise.py <folder or .tar.xz> [duel | season | trace <bed>...]

Every figure is a mean over the arm's seeds +/- one standard error of that mean; a difference is paired seed by seed.
Season arms are named <set>.<arm>, a duel report duel-<set>-<bed>-s<seed>.txt; the set of today's game is "now".
"""
import re, statistics as st, sys, tarfile
from collections import defaultdict
from pathlib import Path

SEASON = {"night": r"won all five ([\d.]+)%", "closed": r"Dojos closed\s+([\d.]+)%", "net": r"\n  Net\s+(-?[\d.]+)",
          "deaths": r"Deaths / warrior-fight\s+([\d.]+)%", "gear": r"Kit spending\s+([\d.]+)", "rack": r"the rack (\d+) gold",
          "gate": r"gate open ([\d.]+)%"}
DUEL = {"won": r"Victory\s+\d+\s+([\d.]+)%", "died": r"Player side.*?Deaths\s+\d+\s+([\d.]+)%", "limb": r"Limb losses\s+\d+\s+([\d.]+)%",
        "secs": r"Fight duration\s+: ([\d.]+)"}

def reports(where):
    if where.is_dir():
        for p in sorted(where.glob("*.txt")):
            yield p.name, p.read_text(encoding="utf-8", errors="replace")
    else:
        with tarfile.open(where) as t:
            for m in t:
                if m.name.endswith(".txt"):
                    yield Path(m.name).name, t.extractfile(m).read().decode("utf-8", "replace")

season, duel, trace = defaultdict(dict), defaultdict(dict), defaultdict(dict)
for name, text in reports(Path(sys.argv[1])):
    text = text.replace("\r", "")
    m = re.fullmatch(r"(.+)-s(\d+)\.txt", name)
    if not m or not text.rstrip().endswith("exit=0"):
        continue
    arm, seed = m[1], int(m[2])
    into, fields = (duel, DUEL) if arm.startswith("duel-") else (season, SEASON)
    into[arm][seed] = {k: float(x[1]) for k, p in fields.items() if (x := re.search(p, text, re.S))}
    for t in re.finditer(r"TRACE (\D+?)\s+([\d.]+)\s+([\d.]+)\n", text):
        trace[arm].setdefault(t[1], []).append((float(t[2]), float(t[3])))

def cell(v, sign=False, d=2):
    if not v:
        return "-"
    e = f" ± {st.stdev(v) / len(v) ** .5:.{d}f}" if len(v) > 1 else ""
    return f"{st.mean(v):{'+' if sign else ''}.{d}f}{e}"

def col(table, arm, f):
    return [r[f] for _, r in sorted(table[arm].items()) if f in r]

def paired(table, a, b, f):
    A, B = table.get(a, {}), table.get(b, {})
    return [A[s][f] - B[s][f] for s in sorted(A.keys() & B.keys()) if f in A[s] and f in B[s]]

def seasons():
    cols = ["night", "closed", "net", "deaths"]
    print("| set.arm | seeds | " + " | ".join(cols) + " | kit gold a fight | rack gold | control | night against it | closed | net | deaths |")
    print("|" + " --- |" * 13)
    for arm in sorted(season):
        s, _, bed = arm.rpartition(".")
        pre = s + "." if s else ""
        base = ("rich" if bed.startswith("rich-") else "dok" if bed.startswith("dok-") else
                "smith-none" if bed in ("gift-light", "gift-medium", "gift-heavy", "buy-medium") else
                "smith-forge" if bed == "plain" else "plain")
        ctl = None if bed in ("rich", "dok") else pre + base if pre + base in season else "now." + base
        d = [cell(paired(season, arm, ctl, f), True) if ctl and ctl != arm else "" for f in cols]
        print(f"| {arm} | {len(season[arm])} | " + " | ".join(cell(col(season, arm, f)) for f in cols)
              + f" | {cell(col(season, arm, 'gear'))} | {cell(col(season, arm, 'rack'), d=0)} | {ctl or ''} | " + " | ".join(d) + " |")

def duels(field="won"):
    arms = [a.split("-", 2) for a in duel]
    sets = sorted({a[1] for a in arms}, key=lambda s: (s != "now", s))
    beds = sorted({a[2] for a in arms})
    print(f"| {field} | " + " | ".join(sets) + " |\n|" + " --- |" * (len(sets) + 1))
    for b in beds:
        print(f"| {b} | " + " | ".join(cell(col(duel, f"duel-{s}-{b}", field)) for s in sets) + " |")

what = sys.argv[2] if len(sys.argv) > 2 else "all"
if what in ("all", "season"):
    seasons()
if what in ("all", "duel"):
    for f in sys.argv[3:] or ["won", "died", "limb"]:
        print(); duels(f)
if what == "trace":
    keys = sorted({k for a in sys.argv[3:] for k in trace["duel-" + a]})
    print("| a fight, ours / theirs | " + " | ".join(sys.argv[3:]) + " |\n|" + " --- |" * (len(sys.argv) - 2))
    for k in keys:
        print(f"| {k} | " + " | ".join("{:.2f} / {:.2f}".format(*[st.mean(x) for x in zip(*trace['duel-' + a][k])]) if k in trace['duel-' + a] else "0" for a in sys.argv[3:]) + " |")
