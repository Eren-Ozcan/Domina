import subprocess,re,sys
from concurrent.futures import ThreadPoolExecutor
P="--mode campaign --days 180 --accept-ratio 2.0 --offers on --market on --school on --paths on --staff on --bounty on --province on --smith-upgrades on --standing on"
A="02af6b5";B="089e494";C="e2b0743"
J=[]
for s in (1,100001,200001,300001,400001,500001):
    J.append((A,f"control-s{s}",f"{P} --campaigns 1600 --seed {s}"))
    J.append((A,f"irongate-s{s}",f"{P} --campaigns 1600 --seed {s} --charms on --charm-fit irongate"))
for c in ("", " --charms on"):
    for x in ("--seppuku-threshold 20","","--seppuku-threshold 40","--honor-decay 0","--honor-decay 1.5"):
        J.append((B,("charms " if c else "plain ")+(x or "locked"),f"{P} --campaigns 400 --seed 1 {x}{c}"))
for m in (0,4,5,6,8):
    for h in ("off","on"):
        J.append((B,f"hide-{h}-week-{m}",f"{P} --campaigns 200 --seed 1 --missed-week-honor {m} --hide {h}"))
def run(j):
    c,n,a=j
    r=subprocess.run([__import__("os").path.abspath(f"histbin/{c}/Domina.Sim.exe")]+a.split(),capture_output=True,text=True,encoding="utf-8",errors="replace",creationflags=0x4000)
    t=r.stdout+r.stderr
    open(f"histout/{c}-{n.replace(' ','_')}.txt","w",encoding="utf-8").write(a+"\n"+t)
    g=lambda p:(re.search(p,t) or [0,"-"])[1]
    return f"{c} {n:32} night {g(r'won all five ([\d.]+)')} closed {g(r'Dojos closed\s+([\d.]+)')} crossed {g(r'Seppuku threshold\s+([\d.]+)')} day {g(r'first crossed on day (\d+)')} honour {g(r'ending honour ([\d.]+)')} {'' if r.returncode==0 else t[-150:]}"
with ThreadPoolExecutor(4) as e:
    for l in e.map(run,J): print(l,flush=True)
