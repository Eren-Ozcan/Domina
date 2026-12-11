#!/usr/bin/env python3
"""Reads run-first-read.sh's reports. Usage: summarise.py <output-folder>

Every figure is the mean over the arm's seeds, +/- one standard error of that mean. "engine-core" is the paired
difference on the same seeds; "gain" is an arm less its control, paired seed by seed, on each resolver.
"""
import re, statistics as st, sys
from collections import defaultdict
from pathlib import Path

FIELDS = {
    "night": r"won all five ([\d.]+)%", "played": r"Played it\s+([\d.]+)%", "gate": r"gate open ([\d.]+)%",
    "closed": r"Dojos closed\s+([\d.]+)%", "deaths": r"Deaths / warrior-fight\s+([\d.]+)%", "net": r"\n  Net\s+(-?[\d.]+)",
    "bouts": r"Bouts won\s+([\d.]+)", "mastery": r"Weapon mastery\s+([\d.]+)%", "hungry": r"Hungry days\s+([\d.]+)%",
    "honour": r"ending honour ([\d.]+)", "crossed": r"Seppuku threshold\s+([\d.]+)%", "firstday": r"first crossed on day (\d+)",
    "gear": r"Kit spending\s+([\d.]+)", "fights": r"Fights \(per dojo\)\s+([\d.]+)", "victory": r"victory ([\d.]+)%",
    "raids": r"raids ([\d.]+)", "met": r"met [\d.]+ \(won ([\d.]+)%", "paid": r"paid for ([\d.]+)",
    "bout4": r"Survived the bout.*4: (\d+)%", "deathsdojo": r"Deaths \(per dojo\)\s+([\d.]+)",
}
CONTROL = {"charm-": "plain-master", "price-": "plain-master", "seppuku-": "plain-master", "decay-": "plain-master",
           "week-": "plain-master", "night-": "rich-master", "power-": "rich-master", "beds-": "plain-master",
           "no-school": "rich-master", "accept-all": "plain-master", "retire-": "plain-master", "nomap": "plain-master",
           "arm-torite": "rich-master", "arm-dokushi": "dokushi", "no-smith": "plain-master", "flee-0": "flee-8",
           "flee-20": "flee-8", "kit-medium": "kit-light", "kit-heavy": "kit-light", "weapon-tetsubo": "weapon-nodachi",
           "weapon-katana": "weapon-nodachi", "hide-week-": "hide-week-5", "hide-nomap": "hide-week-5"}

data = defaultdict(dict)  # (arm, who) -> seed -> {field: value}
for path in Path(sys.argv[1]).glob("*-s*-*.txt"):
    m = re.fullmatch(r"(.+)-s(\d+)-(core|engine)\.txt", path.name)
    if not m:
        continue
    text = path.read_text(encoding="utf-8", errors="replace").replace("\r", "")
    data[m[1], m[3]][int(m[2])] = {k: float(x[1]) for k, p in FIELDS.items() if (x := re.search(p, text))}

def mean(v):
    return (st.mean(v), st.stdev(v) / len(v) ** .5 if len(v) > 1 else float("nan"))

def cell(v, sign=False):
    if not v:
        return "-"
    m, e = mean(v)
    return f"{m:{'+' if sign else ''}.2f} ± {e:.2f}"

def values(arm, who, field):
    return [r[field] for _, r in sorted(data[arm, who].items()) if field in r]

def paired(a, b, field):
    return [a[s][field] - b[s][field] for s in sorted(a.keys() & b.keys()) if field in a[s] and field in b[s]]

arms = sorted({a for a, _ in data})
SHOW = ["night", "played", "closed", "deaths", "net", "mastery", "honour", "crossed", "firstday", "hungry", "gear", "met"]
for arm in arms:
    core, eng = data[arm, "core"], data[arm, "engine"]
    print(f"\n## {arm}  ({len(core)} core / {len(eng)} engine seeds)")
    for f in SHOW:
        print(f"  {f:9} core {cell(values(arm, 'core', f)):>16}  engine {cell(values(arm, 'engine', f)):>16}"
              f"  engine-core {cell(paired(eng, core, f), True):>16}")
    ctl = next((c for p, c in CONTROL.items() if arm.startswith(p) and arm != c), None)
    if ctl:
        for f in ["night", "closed", "deaths", "net"]:
            print(f"  gain over {ctl}: {f:7} core {cell(paired(core, data[ctl, 'core'], f), True):>16}"
                  f"  engine {cell(paired(eng, data[ctl, 'engine'], f), True):>16}")
