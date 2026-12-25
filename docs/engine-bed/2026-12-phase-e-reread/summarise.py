#!/usr/bin/env python3
"""Reads run-reread.sh's reports. Usage: summarise.py <output-folder>

Every figure is the mean over the arm's seeds, +/- one standard error. "less <control>" is paired seed by seed.
"""
import re, statistics as st, sys
from collections import defaultdict
from pathlib import Path

FIELDS = {
    "night": r"won all five ([\d.]+)%", "closed": r"Dojos closed\s+([\d.]+)%", "deaths": r"Deaths / warrior-fight\s+([\d.]+)%",
    "net": r"\n  Net\s+(-?[\d.]+)", "mastery": r"Weapon mastery\s+([\d.]+)%", "honour": r"ending honour (-?[\d.]+)",
    "crossed": r"Seppuku threshold\s+([\d.]+)%", "firstday": r"first crossed on day (\d+)",
    "paid": r"paid for ([\d.]+)", "charmgold": r"charms (\d+) gold",
}
CONTROL = [("rich-master", None), ("plain-master", None), ("rich-", "rich-master"), ("night-", "rich-master"),
           ("no-school", "rich-master"), ("flee-8", None), ("flee-", "flee-8"), ("hide-nomap-week-5", None),
           ("hide-nomap-", "hide-nomap-week-5"), ("hide-week-5", None), ("hide-", "hide-week-5"), ("", "plain-master")]
data = defaultdict(dict)
for path in Path(sys.argv[1]).glob("*-s*.txt"):
    m = re.fullmatch(r"(.+)-s(\d+)\.txt", path.name)
    text = path.read_text(encoding="utf-8", errors="replace").replace("\r", "")
    if not m or not text.rstrip().endswith("exit=0"):
        print("skipped", path.name)
        continue
    data[m[1]][int(m[2])] = {k: float(x[1]) for k, p in FIELDS.items() if (x := re.search(p, text))}

def cell(v, sign=False):
    if not v:
        return "-"
    e = st.stdev(v) / len(v) ** .5 if len(v) > 1 else float("nan")
    return f"{st.mean(v):{'+' if sign else ''}.2f} ± {e:.2f}"

for arm in sorted(data):
    ctl = next(c for p, c in CONTROL if arm.startswith(p))
    print(f"\n## {arm} ({len(data[arm])} seeds)" + (f", less {ctl}" if ctl else ""))
    for f in FIELDS:
        a = [r[f] for r in data[arm].values() if f in r]
        d = [r[f] - data[ctl][s][f] for s, r in data[arm].items() if f in r and f in data[ctl].get(s, {})] if ctl else []
        print(f"  {f:10}{cell(a):>18}{cell(d, True):>18}")
