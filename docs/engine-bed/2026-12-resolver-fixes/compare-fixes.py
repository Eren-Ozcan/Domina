# Reads a run of run-fixes.sh: every fix against the reference resolver's behaviour (none/), seed by seed.
# Usage: python compare-fixes.py <run-folder>
#
#   1. the demo 3v3, on the road and as a match
#   2. each fix on every duel report: fights that changed, and the paired difference with its standard error
#   3. the campaign beds: paired means over six seeds, as ../phase-c/compare.py reads them
import csv, glob, math, os, re, statistics as st, sys

sys.stdout.reconfigure(encoding='utf-8', newline='\n')
run = sys.argv[1]
SETS = [s for s in ('bind', 'freehits', 'crowd', 'yield', 'chargecount', 'all') if os.path.isdir(f'{run}/{s}')]


def text(path):
    return open(path, encoding='utf-8', errors='replace').read()


def rows(path):
    with open(path, newline='') as f:
        return list(csv.DictReader(f))


def paired(before, after):
    d = [b - a for a, b in zip(before, after)]
    return st.fmean(d), st.pstdev(d) / math.sqrt(len(d))


print('## 1. The demo 3v3, 20,000 fights (seeds 1-20000)\n')
for name in ('demo', 'demo-match'):
    for s in ['none'] + SETS:
        t = text(f'{run}/{s}/{name}.txt')
        print(f'- {name}, {s}: ' + re.search(r'outcomes: (.*)', t).group(1)
              + '; ' + re.search(r'digest \w+', t).group(0))
print()

print('## 2. The duel bed, 20,000 fights a report (seed 1), paired with none/\n')
print('Changed: fights whose CSV line differs. Victory, deaths and limb losses in percentage points (deaths and '
      'limbs per warrior-fight), each with one paired standard error. Free hits/charge is the report\'s column.\n')
names = sorted(os.path.basename(p)[:-4] for p in glob.glob(f'{run}/none/duel/*.csv'))
base = {n: rows(f'{run}/none/duel/{n}.csv') for n in names}
men = {n: int(re.search(r'Player side \((\d+) warrior-fights', text(f'{run}/none/duel/{n}.txt')).group(1))
       / len(base[n]) for n in names}
for s in SETS:
    print(f'### {s}\n')
    print('| Report | Changed | Victory | Withdrawal | Rout | Deaths | Limbs | Free hits/charge |')
    print('|---|---|---|---|---|---|---|---|')
    same = 0
    zs = []
    for n in names:
        after = rows(f'{run}/{s}/duel/{n}.csv')
        changed = sum(a != b for a, b in zip(base[n], after))
        free = [re.search(r'free hits/charge ([\d.]+)', text(f'{run}/{x}/duel/{n}.txt')).group(1) for x in ('none', s)]
        if changed == 0:
            same += 1
            continue

        def share(read, size=1.0):
            a, b = [read(r) / size * 100 for r in base[n]], [read(r) / size * 100 for r in after]
            m, se = paired(a, b)
            return st.fmean(a), st.fmean(b), m, se

        cells = []
        for k, (read, size) in enumerate((
                (lambda r: r['outcome'] == 'PlayerVictory', 1), (lambda r: r['outcome'] == 'PlayerWithdrawal', 1),
                (lambda r: r['outcome'] == 'PlayerWipe', 1), (lambda r: int(r['player_deaths']), men[n]),
                (lambda r: int(r['player_limb_losses']), men[n]))):
            a, b, m, se = share(read, size)
            if k in (0, 3) and se > 0:
                zs.append((abs(m / se), n, 'victory' if k == 0 else 'deaths', m, se))
            cells.append(f'{a:.2f} > {b:.2f} ({m:+.2f} ± {se:.2f})')
        print(f'| {n} | {changed} | ' + ' | '.join(cells) + f' | {free[0]} > {free[1]} |')
    print(f'\n{same} of {len(names)} reports did not change in any fight.')
    if zs:
        over = [z for z in zs if z[0] > 3]
        print(f'Victory and deaths beyond three paired standard errors: {len(over)} of {len(zs)}'
              + (': ' + '; '.join(f'{n} {what} {m:+.2f} ± {se:.2f}' for _, n, what, m, se in sorted(over, reverse=True))
                 if over else '') + '.')
    print()

print('## 3. The campaign beds: six seeds x 1600 dojos x 180 days a tier, paired with none/\n')
print('Mean before > after: the paired difference ± its standard error (t, five degrees of freedom: |t| > 2.57 is '
      '5%). The band is two standard errors of the six-seed mean before, the noise the phase-c bed reads against.\n')
PATS = {'last night won %': r'won all five\s+([\d.]+)%', 'deaths / warrior-fight %': r'Deaths / warrior-fight\s+([\d.]+)%',
        'dojos closed %': r'Dojos closed\s+([\d.]+)%', 'bouts won': r'Bouts won\s+([\d.]+)', 'net / fight': r'Net\s+(-?[\d.]+)'}
plain = lambda p: re.sub(r'Wall clock.*', '', text(p))
for s in SETS:
    files = sorted(os.path.basename(p) for p in glob.glob(f'{run}/none/campaign/*.txt'))
    if not all(os.path.exists(f'{run}/{s}/campaign/{f}') for f in files):
        continue
    same = sum(plain(f'{run}/none/campaign/{f}') == plain(f'{run}/{s}/campaign/{f}') for f in files)
    print(f'### {s}: {same} of {len(files)} reports identical\n')
    if same == len(files):
        continue
    print('| Bed | ' + ' | '.join(PATS) + ' |\n|---|' + '---|' * len(PATS))
    for bed in ('plain', 'rich'):
        pooled = {k: [] for k in PATS}
        for tier in ('apprentice', 'master', 'legend', 'pooled'):
            cells = []
            for k, p in PATS.items():
                if tier != 'pooled':
                    a, b = ([float(re.search(p, text(f'{run}/{x}/campaign/{f}')).group(1))
                             for f in files if f.startswith(f'{bed}-{tier}-')] for x in ('none', s))
                    pooled[k] += list(zip(a, b))
                else:
                    a, b = zip(*pooled[k])
                d = [y - x for x, y in zip(a, b)]
                se = st.stdev(d) / math.sqrt(len(d))
                t = f'{st.fmean(d) / se:+.1f}' if se else '0'
                band = '' if tier == 'pooled' else f', band {2 * st.stdev(a) / math.sqrt(len(a)):.2f}'
                cells.append(f'{st.fmean(a):.2f} > {st.fmean(b):.2f}: {st.fmean(d):+.2f} ± {se:.2f} (t {t}{band})')
            print(f'| {bed} {tier} | ' + ' | '.join(cells) + ' |')
    print()
