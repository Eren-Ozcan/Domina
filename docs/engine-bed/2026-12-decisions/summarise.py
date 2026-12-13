#!/usr/bin/env python3
"""Reads run-decisions.sh's reports. Usage: summarise.py <folder of .txt, or the raw.tar.xz>

A figure is the mean over the three seeds with one standard error of that mean; a difference is paired seed by seed.
"""
import io, re, statistics as st, sys, tarfile
from collections import defaultdict
from pathlib import Path

sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8")
F = {
    "night": r"won all five ([\d.]+)%", "closed": r"Dojos closed\s+([\d.]+)%", "net": r"\n  Net\s+(-?[\d.]+)",
    "deaths": r"Deaths / warrior-fight\s+([\d.]+)%", "crossed": r"Seppuku threshold\s+([\d.]+)%",
    "off": r"Off the open field\s+([\d.]+)%", "fieldwin": r"board's fights  won ([\d.]+)%",
    "victory": r"\n  Victory\s+\d+\s+([\d.]+)%", "died": r"Dead\s+\d+\s+([\d.]+)%",
}
MAIN = ["night", "closed", "net", "deaths"]
data = defaultdict(dict)

def read(name, text):
    m = re.fullmatch(r"(.+)-s(\d+)\.txt", name)
    if m and "exit=0" in text:
        text = text.replace("\r", "")
        data[m[1]][int(m[2])] = {k: float(x[1]) for k, p in F.items() if (x := re.search(p, text))}

src = Path(sys.argv[1])
if src.is_dir():
    for p in src.glob("*-s*.txt"):
        read(p.name, p.read_text(encoding="utf-8", errors="replace"))
else:
    with tarfile.open(src) as t:
        for e in t.getmembers():
            if e.isfile():
                read(Path(e.name).name, t.extractfile(e).read().decode("utf-8", "replace"))

def cell(v, sign=False):
    if not v:
        return "-"
    e = st.stdev(v) / len(v) ** .5 if len(v) > 1 else float("nan")
    return f"{st.mean(v):{'+' if sign else ''}.2f} ± {e:.2f}"

def col(arm, f):
    return [r[f] for _, r in sorted(data[arm].items()) if f in r]

def diff(a, b, f):
    a, b = data[a], data[b]
    return [a[s][f] - b[s][f] for s in sorted(a.keys() & b.keys()) if f in a[s] and f in b[s]]

def table(title, base, arms, fields=MAIN):
    print(f"\n## {title}\n")
    print("| arm | seeds | " + " | ".join(fields) + " |"); print("|" + " --- |" * (len(fields) + 2))
    print(f"| **{base}**, level | {len(data[base])} | " + " | ".join(cell(col(base, f)) for f in fields) + " |")
    for a in arms:
        print(f"| {a}, less {base} | {len(data[a])} | " + " | ".join(cell(diff(a, base, f), True) for f in fields) + " |")

table("Each rule on the term the game played", "base", ["r2", "r4", "r1", "r12a", "r12b", "r12", "r18", "all"])
table("Levels, all together", "all", [])
table("Panic on the bridge, with the board's fields on", "fields", ["fields-r18"], MAIN + ["off", "fieldwin"])
table("The crowd and the man who fled", "crowd", ["crowd-r24", "crowd-all"], MAIN + ["crossed"])
table("The same with a player who pulls the party out when a man falls to half his health", "crowdkey", ["crowdkey-r24"], MAIN + ["crossed"])
table("The rich bed: charms, throwing slots, the catching class", "rich", ["rich-r1", "rich-r12a", "rich-r12b", "rich-all"])
ORD = ["strongest", "weakest", "healthiest", "armoured", "shortestreach"]
table("Order on the bridge, a season with the fields on", "order-roster", ["order-" + o for o in ORD], MAIN + ["off", "fieldwin"])
table("Quiet mind, against no charms", "all", [f"charm-quiet{q}" for q in (6, 9, 12, 18, 24)] + ["charm-steadyhand", "charm-irongate", "charm-longbreath", "charm-swiftfoot"])
table("Quiet mind, against its shipped +6", "charm-quiet6", [f"charm-quiet{q}" for q in (9, 12, 18, 24)])

SC = "duel 3v3 patrol ambush katana jitte sai jitte-heavy jitte-armored 3v3-jitte torite-katana 3v3-armored blade-armored".split()
for p in ("never", "losing"):
    print(f"\n## Duel beds, victory % ({p}); the difference each rule makes\n")
    sets = ["1,3", "3,12a", "3,12b", "1,2,3,4,12a,12b"]
    print("| scenario | rule 3 only | " + " | ".join(sets) + " |"); print("|" + " --- |" * (len(sets) + 2))
    for s in SC:
        b = f"duel-{s}-{p}-3"
        print(f"| {s} | {cell(col(b, 'victory'))} | " + " | ".join(cell(diff(f"duel-{s}-{p}-{t}", b, "victory"), True) for t in sets) + " |")

print("\n## The bridge, victory %: without No. 18, then with it, then the orders less the roster's\n")
print("| scenario | without 18 | with 18 | " + " | ".join(ORD) + " |"); print("|" + " --- |" * (len(ORD) + 3))
for s in ("3v3", "patrol", "ambush", "3v3-jitte", "3v3-armored"):
    b = f"bridge-{s}-roster"
    print(f"| {s} | {cell(col(f'bridge-{s}-no18', 'victory'))} | {cell(col(b, 'victory'))} | " + " | ".join(cell(diff(f"bridge-{s}-{o}", b, "victory"), True) for o in ORD) + " |")
