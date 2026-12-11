# Reads a run of run-fields.sh: every field against the open one, seed by seed.
# Usage: python compare-fields.py <run-folder>
#
# "win a > b (d +-e)": victory % on the open field and on this one, and the paired difference with one standard error.
# The other columns are means a fight, open > field: the player's deaths and escapes, seconds, charges launched, the
# player's attacks and hits, enemy deaths; "stalls" is a count on the field.
import csv, functools, glob, math, os, sys

sys.stdout.reconfigure(encoding='utf-8', newline='\n')
run = sys.argv[1] + '/'
COLUMNS = {'deaths': 'player_deaths', 'esc': 'player_escapes', 'sec': 'seconds', 'chg': 'charges_started',
           'atk': 'player_attacks', 'hits': 'player_hits', 'edeaths': 'enemy_deaths'}


@functools.lru_cache(None)
def load(name):
    with open(run + name + '.csv', newline='') as f:
        rows = list(csv.DictReader(f))
    fight = {k: [float(r[c]) for r in rows] for k, c in COLUMNS.items()}
    fight['win'] = [100.0 * (r['outcome'] == 'PlayerVictory') for r in rows]
    fight['stalls'] = sum(r['outcome'] == 'Stalled' for r in rows)
    return fight


def mean(values):
    return sum(values) / len(values)


def paired(before, after):
    d = [b - a for a, b in zip(before, after)]
    m = mean(d)
    return m, math.sqrt(sum((x - m) ** 2 for x in d)) / len(d)


def demo(field):
    with open(f'{run}demo/{field}.txt') as f:
        return [100.0 * (line.split()[1] == '0') for line in f if line.strip()]


print('## The arena\'s demo 3v3, seeds 1-20000\n')
if os.path.exists(run + 'demo/open.txt'):
    for field in ('fog', 'mud', 'bridge', 'night', 'tate'):
        a, b = demo('open'), demo(field)
        print(f'{"demo@" + field:28s} win {mean(a):6.2f} > {mean(b):6.2f} (%+6.2f ±%4.2f)' % paired(a, b))

print('\n## The duel bed, 20,000 fights, seed 1, policy never\n')
for name in sorted(os.path.basename(p)[:-4] for p in glob.glob(run + '*@*.csv')):
    base = name.split('@')[0] + '@open'
    if name == base or not os.path.exists(run + base + '.csv'):
        continue
    a, b = load(base), load(name)
    print(f'{name:28s} win {mean(a["win"]):6.2f} > {mean(b["win"]):6.2f} (%+6.2f ±%4.2f) ' % paired(a['win'], b['win'])
          + ' '.join(f'{k} {mean(a[k]):.2f}>{mean(b[k]):.2f}' for k in COLUMNS) + f' stalls {b["stalls"]}')
