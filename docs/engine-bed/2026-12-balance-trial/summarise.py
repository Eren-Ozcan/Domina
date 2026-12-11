#!/usr/bin/env python3
"""Reads run-trial.sh's reports. Usage: summarise.py <folder of .txt, or the raw.tar.xz>

A figure is the mean over the seeds with one standard error of that mean. A difference is paired seed by seed.
"""
import re, statistics as st, sys, tarfile
from collections import defaultdict
from pathlib import Path

F = {
    "night": r"won all five ([\d.]+)%", "closed": r"Dojos closed\s+([\d.]+)%", "net": r"\n  Net\s+(-?[\d.]+)",
    "deaths": r"Deaths / warrior-fight\s+([\d.]+)%", "crossed": r"Seppuku threshold\s+([\d.]+)%",
    "stranded": r"Closed stranded\s+([\d.]+)%", "strandedday": r"Closed stranded .*on day (\d+)", "offfield": r"Off the open field\s+([\d.]+)%",
    "fieldwin": r"board's fights  won ([\d.]+)%", "openwin": r"on the open field ([\d.]+)%", "played": r"Played it\s+([\d.]+)%",
    "hungry": r"Hungry days\s+([\d.]+)%", "idle": r"Idle days\s+([\d.]+)%", "medicine": r"Infirmary days / fight ([\d.]+)",
    "posts": r"(\d+) post-days", "honour": r"ending honour ([\d.]+)", "fights": r"Fights \(per dojo\)\s+([\d.]+)",
    "victory": r"victory ([\d.]+)%",
}
MAIN = ["night", "closed", "net", "deaths", "crossed"]
data = defaultdict(dict)

def read(name, text):
    m = re.fullmatch(r"(.+)-s(\d+)-([^-]+)\.txt", name)
    if m:
        text = text.replace("\r", "")
        data[m[1], m[3]][int(m[2])] = {k: float(x[1]) for k, p in F.items() if (x := re.search(p, text))}

src = Path(sys.argv[1])
if src.is_dir():
    for p in src.glob("*.txt"):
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

def col(arm, s, f):
    return [r[f] for _, r in sorted(data[arm, s].items()) if f in r]

def diff(a, b, f):
    return [a[s][f] - b[s][f] for s in sorted(a.keys() & b.keys()) if f in a[s] and f in b[s]]

def row(cells):
    print("| " + " | ".join(cells) + " |")

def head(cells):
    row(cells); row(["---"] * len(cells))

for bed in ("plain", "rich"):
    print(f"\n## A. {bed}: levels, then the difference from off on the same seeds\n")
    head(["set", "seeds"] + MAIN)
    row(["off", str(len(data[bed, "off"]))] + [cell(col(bed, "off", f)) for f in MAIN])
    row(["all", str(len(data[bed, "all"]))] + [cell(col(bed, "all", f)) for f in MAIN])
    for s in ("all", "2", "3", "4", "17", "27", "28"):
        row([f"{s} - off", str(len(data[bed, s]))] + [cell(diff(data[bed, s], data[bed, "off"], f), True) for f in MAIN])
    three = [k for k in data[bed, "2"]]
    row(["the six singles added", "3"] + [f"{sum(st.mean(diff(data[bed, s], data[bed, 'off'], f)) for s in ('2','3','4','17','27','28') if data[bed, s]):+.2f}" for f in MAIN])
    row(["all - off, those seeds", "3"] + [cell(diff({k: data[bed, 'all'][k] for k in three}, data[bed, 'off'], f), True) for f in MAIN])
    for b in ("0.05", "0.20", "0.40"):
        row([f"2 at {b} - off", str(len(data[f'{bed}-b{b}', '2']))] + [cell(diff(data[f"{bed}-b{b}", "2"], data[bed, "off"], f), True) for f in MAIN])

print("\n## Beside them\n")
MORE = ["stranded", "strandedday", "offfield", "fieldwin", "openwin", "played", "hungry", "idle", "posts", "honour", "fights", "victory"]
head(["bed / set"] + MORE)
for bed in ("plain", "rich"):
    for s in ("off", "all", "2", "3", "4", "17", "27", "28"):
        row([f"{bed} {s}"] + [cell(col(bed, s, f)) for f in MORE])

print("\n## B. Phase E's groups: level off, level all, and the gain over the control before and after\n")
B = [("rich-apprentice", "rich"), ("rich-legend", "rich"), ("charm-irongate", "plain"), ("charm-swiftfoot", "plain"), ("charm-steadyhand", "plain"),
     ("charm-longbreath", "plain"), ("charm-quietmind", "plain"), ("seppuku-20", "plain"), ("seppuku-40", "plain"), ("decay-0", "plain"), ("decay-1.5", "plain"),
     ("retire-all", "plain"), ("retire-maimed", "plain"), ("plain", "no-smith"), ("kit-medium", "kit-light"), ("kit-heavy", "kit-light"),
     ("night-0.85", "rich"), ("night-1.15", "rich")]
for f in MAIN:
    print(f"\n### {f}\n")
    head(["arm", "over", "off", "all", "gain, off", "gain, all", "the gain moved by"])
    for arm, ctl in B:
        g0, g1 = diff(data[arm, "off"], data[ctl, "off"], f), diff(data[arm, "all"], data[ctl, "all"], f)
        moved = [b - a for a, b in zip(g0, g1)] if len(g0) == len(g1) else []
        row([arm, ctl, cell(col(arm, "off", f)), cell(col(arm, "all", f)), cell(g0, True), cell(g1, True), cell(moved, True)])

print("\n## C. With the artificial crowd judging\n")
head(["bed", "set"] + MAIN)
for bed in ("plain-crowd", "rich-crowd"):
    for s in ("off", "all"):
        row([bed, s] + [cell(col(bed, s, f)) for f in MAIN])
    row([bed, "all - off"] + [cell(diff(data[bed, "all"], data[bed, "off"], f), True) for f in MAIN])
    row([bed, "crowd - none, all on"] + [cell(diff(data[bed, "all"], data[bed.split('-')[0], "all"], f), True) for f in MAIN])
