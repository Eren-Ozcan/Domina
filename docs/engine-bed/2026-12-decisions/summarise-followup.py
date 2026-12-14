#!/usr/bin/env python3
"""Reads run-followup.sh's reports. Usage: summarise-followup.py <folder>

Level, and in brackets the difference paired seed by seed, with one standard error over the three seeds.
"""
import re,sys,statistics as st
from pathlib import Path
F={"night":r"won all five ([\d.]+)%","closed":r"Dojos closed\s+([\d.]+)%","net":r"\n  Net\s+(-?[\d.]+)","deaths":r"Deaths / warrior-fight\s+([\d.]+)%","vic":r"\n  Victory\s+\d+\s+([\d.]+)%","died":r"Dead\s+\d+\s+([\d.]+)%"}
D={}
for p in Path(sys.argv[1]).glob("*-s*.txt"):
    m=re.fullmatch(r"(.+)-s(\d+)\.txt",p.name); t=p.read_text(encoding="utf-8",errors="replace").replace("\r","")
    D.setdefault(m[1],{})[int(m[2])]={k:float(x[1]) for k,r in F.items() if (x:=re.search(r,t))}
def row(a,b):
    out=[]
    for k in next(iter(D[a].values())):
        v=[D[a][s][k] for s in sorted(D[a])]; w=[D[a][s][k]-D[b][s][k] for s in sorted(D[a])]
        out.append(f"{k} {st.mean(v):.2f} ({st.mean(w):+.2f} ± {st.stdev(w)/3**.5:.2f})")
    print(f"{a} vs {b} n={len(D[a])}:","; ".join(out))
for a,b in [("r5","before"),("r19","before"),("r29","before"),("now","before"),("quiet-before","before"),("quiet-r29","before"),("quiet-r29","quiet-before"),("quiet-r5","quiet-before"),("quiet-now","quiet-before"),("quiet-now","now"),("rich-r5","rich-before"),("rich-r29","rich-before"),("rich-now","rich-before"),("fields-r19","fields-before"),("fields-now","fields-before")]: row(a,b)
for n in sorted(D):
    if n.startswith("duel") and n[-2:] in(",5","19"): row(n,n.rsplit(",",1)[0])
print()
for a in("before","now","rich-before","fields-before","quiet-now"): row(a,a)
