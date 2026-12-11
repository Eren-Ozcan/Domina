"""The GDD's section 5 and 7 measurements re-read inside the engine bed, on the engine's fight and on the core.

Usage: python reread.py <path-to-Godot_console.exe> <output-folder> [parallel=12] [only=<part of a "table: row">]

Each row is a measured number written in docs/GDD.md: the sim's command, the policy, the number as the document
writes it, and the rules of the day it was read on, spelled as the sim's switches. Every command runs on
`--fighter core` and `--fighter engine`, with today's rules and with the day's, and the two are compared line for
line, down to the CSV line of every single fight. The day's rules are read once more on the core over the push-out
ground they stood on (`--ground kinematic`), which the engine's runner does not read.

Needs an optimised Debug build of src/Game (README.md). Finished runs are kept: a second call only does the rest.
Writes tables.md, steps.md, identity.txt, readings.csv and the raw reports into the output folder.
"""
import csv, hashlib, math, os, re, subprocess, sys, threading, zlib
from concurrent.futures import ThreadPoolExecutor

GODOT = os.path.abspath(sys.argv[1])
OUT = os.path.abspath(sys.argv[2])
OPTS = dict(a.split('=', 1) for a in sys.argv[3:])
ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..'))
N = 20000
LOSING, NEVER = '--policy losing:0.7', '--policy never'

# ---- The rules of the day, as switches that take today's build back to them ----
# Everything that joined or moved after 2026-09-10's build step 2 and can be switched: the stamina pool, the
# charge ceiling, panic, the enemy profiles, real collision, the dose's sickness, the back-step, the range class.
S10 = ('--attack-stamina 6 --stamina-regen 4 --charge-chance-max 1.0 --panic-chance 0 --enemy-profiles off '
       '--ground kinematic --sick-accuracy 0 --backstep 0 --class-range-share 1')
NEAREST = '--target-wounded 0 --target-exposed 0 --target-crowd 0 --target-sticky 100000'
BLOCK = f'{S10} --stun-disarm 0'                                  # block and target scoring in, 2026-09-03 (late)
BLOCK0 = f'{BLOCK} {NEAREST}'                                     # block in, target scoring not yet
DROP = f'{BLOCK0} --block-chance 0'                               # the weapon-drop round, 2026-09-03
S03 = f'{DROP} --disarm-chance 0 --disarm-catch 0'                # stun, catch and poison rounds, 2026-09-02/03
WEIGHT = f'{S03} --stun-chance 0'                                 # the armour-weight lock, before stunning
AUG = f'{WEIGHT} --armor-attack-penalty 0 --charge-chance 0'      # the ladder, 2026-08-28: no charge, no weight
S12 = ('--charge-chance-max 1.0 --enemy-profiles off --ground kinematic --sick-accuracy 0 --backstep 0')
OLD_HOOK = '--implement-damage 14 --implement-cycle 1.0'          # the jitte 14/1.00 and the sai 14/1.05

ROWS = []


def row(section, table, label, scenario, extra, policy, era, was, battles=N, note=''):
    ROWS.append(dict(section=section, table=table, label=label, was=was, note=note, battles=battles,
                     now=f'--scenario {scenario} --battles {battles} --seed 1 {policy} {extra}'.strip(),
                     era=None if era is None else
                     f'--scenario {scenario} --battles {battles} --seed 1 {policy} {era} {extra}'.strip()))


def duel(section, table, label, scenario, extra, era, was, policy=LOSING, **k):
    # A repeated switch: the sim keeps the last one, so `extra` (the row's own arm) goes after the era.
    row(section, table, label, scenario, extra, policy, era, was, **k)


# ==== §5 ====
t = 'Block'
duel('5', t, 'rule off', '3v3', '--block-chance 0', BLOCK0, dict(V='71.21', D='50.44', L='5.19'), NEVER)
duel('5', t, 'rule on', '3v3', '', BLOCK0, dict(V='72.39', D='49.19', L='4.96', B='0.20'), NEVER)
duel('5', t, 'MaxBlockChance 0.25', '3v3', '--block-chance 0.25', BLOCK0, dict(V='71.61'), NEVER)
duel('5', t, 'MaxBlockChance 1.0', '3v3', '--block-chance 1.0', BLOCK0, dict(V='74.08'), NEVER)
duel('5', t, 'katana-heavy (the brake\'s control)', 'katana-heavy', '', BLOCK, dict(V='34.96'))
t = 'The ladder'
duel('5', t, 'the moment the key opens (at:0)', '3v3', '--armor light', AUG, dict(R1='0.0', R2='92.8', R3='7.2', R4='0', R5='0', R6='0'), '--policy at:0')
duel('5', t, '2nd s (at:2)', '3v3', '--armor light', AUG, dict(R1='0.0', R2='91.8', R3='8.2', R4='0', R5='0', R6='0'), '--policy at:2')
duel('5', t, 'health 50% (below:0.5)', '3v3', '--armor light', AUG,
     dict(R1='0.0', R2='10.6', R3='2.3', R4='71.1', R5='12.9', R6='3.1'), '--policy below:0.5')
duel('5', t, 'when outnumbered (losing:0.7)', '3v3', '--armor light', AUG, dict(R1='0.0', R2='0', R3='0', R4='11.1', R5='2.7', R6='86.2'))
t = 'Stamina: the pool\'s sweep'
for cost, sec in ((6, '16.9'), (10, '17.8'), (14, '20.1')):
    duel('5', t, f'attack cost {cost}, regeneration 1', '3v3', f'--attack-stamina {cost} --stamina-regen 1',
         S12, dict(SEC=sec), NEVER, battles=4000, note='policy not recorded, read under never')

# ==== §7 ====
t = 'A stun drops the weapon'
for s, vals in (('club', {0: '92.90', 0.15: '93.38', 0.30: '94.08'}), ('blade', {0: '92.25', 0.15: '92.33'}),
                ('3v3', {0: '66.80', 0.15: '66.28', 0.30: '65.50'}), ('patrol', {0: '96.69', 0.15: '96.69'}),
                ('veteran', {0: '78.42', 0.15: '75.80', 0.30: '73.47'})):
    for c, v in vals.items():
        was = dict(V=v)
        if s == '3v3' and c == 0.15:
            was |= dict(DR='5.06', PK='13')
        duel('7', t, f'{s}, chance {c:g}', s, f'--stun-disarm {c:g}', S10, was)
t = 'Stunning: the base chance'
for c, a, b in ((0, '91.57', '88.68'), (0.35, '92.06', '92.08')):
    duel('7', t, f'cutting (blade), {c:g}', 'blade', f'--stun-chance {c:g}', S03, dict(V=a))
    duel('7', t, f'blunt (club), {c:g}', 'club', f'--stun-chance {c:g}', S03, dict(V=b))
for c, a, b in ((0.60, '92.30', '93.83'), (1.00, '92.70', '95.67')):
    duel('7', t, f'cutting (blade), {c:g}', 'blade', f'--stun-chance {c:g}', S03, dict(V=a), note='digits from PROGRESS.md')
    duel('7', t, f'blunt (club), {c:g}', 'club', f'--stun-chance {c:g}', S03, dict(V=b), note='digits from PROGRESS.md')
duel('7', t, '3v3, rule off', '3v3', '--stun-chance 0', S03, dict(V='69.31'))
duel('7', t, '3v3, rule on', '3v3', '', S03, dict(V='65.20'))
t = 'Blade catching'
H = f'{S03} {OLD_HOOK}'
duel('7', t, 'katana', 'katana', '', H, dict(V='73.09', L='0.90', C='0.00'))
duel('7', t, 'jitte', 'jitte', '', H, dict(V='72.63', L='0.52', C='2.75'))
duel('7', t, 'sai', 'sai', '', H, dict(V='72.73', L='0.45', C='3.71'))
for c, v in ((0.15, '61.16'), (0.20, '68.53'), (0.30, '77.22')):
    duel('7', t, f'jitte, base chance {c:g}', 'jitte', f'--catch-chance {c:g}', H, dict(V=v))
duel('7', t, 'jitte-heavy', 'jitte-heavy', '', H, dict(V='29.37', L='11.77'))
duel('7', t, 'katana-heavy', 'katana-heavy', '', H, dict(V='34.78', L='11.42'))
duel('7', t, 'jitte-heavy, leverage 0.5', 'jitte-heavy', '--catch-two-handed 0.5', H, dict(V='21.04'))
duel('7', t, 'jitte, lock 0 s', 'jitte', '--catch-bind 0', H, dict(V='72.44'))
duel('7', t, 'jitte, lock 1.2 s', 'jitte', '--catch-bind 1.2', H, dict(V='73.72'))
duel('7', t, '3v3-jitte, catch chance 1.0', '3v3-jitte', '--catch-chance 1.0', H, dict(C='0.57'))
duel('7', t, 'jitte, stamina cost 0', 'jitte', '--catch-stamina 0', H, dict(V='76.85', C='2.72'))
duel('7', t, 'jitte, stamina cost 8', 'jitte', '--catch-stamina 8', H, dict(V='76.85'))
duel('7', t, 'jitte, stamina cost 30', 'jitte', '--catch-stamina 30', H, dict(V='41.07'))
t = 'Blade catching, with weapons dropped'
HD = f'{DROP} {OLD_HOOK}'
duel('7', t, 'katana', 'katana', '', HD, dict(V='75.02'))
duel('7', t, 'jitte', 'jitte', '', HD, dict(V='78.00'))
duel('7', t, 'sai', 'sai', '', HD, dict(V='78.88', L='0.48'))
duel('7', t, 'jitte-armored', 'jitte-armored', '', HD, dict(V='34.14'))
duel('7', t, 'katana-armored', 'katana-armored', '', HD, dict(V='60.81'))
duel('7', t, 'jitte-heavy', 'jitte-heavy', '', HD, dict(V='35.22'))
duel('7', t, 'katana-heavy', 'katana-heavy', '', HD, dict(V='37.84'))
duel('7', t, 'jitte, drop on a catch 0', 'jitte', '--disarm-catch 0', HD, dict(V='74.87'))
duel('7', t, 'sai, drop on a catch 0', 'sai', '--disarm-catch 0', HD, dict(V='75.22'))
duel('7', t, 'jitte-heavy, drop on a catch 0.10', 'jitte-heavy', '--disarm-catch 0.10', HD, dict(V='38.27'))
t = 'Poison'
duel('7', t, 'katana-armored', 'katana-armored', '', S03, dict(V='68.62'))
duel('7', t, 'tanto', 'tanto', '', S03, dict(V='31.14'))
duel('7', t, 'tanto-armored', 'tanto-armored', '', S03, dict(V='1.23'))
duel('7', t, 'poison', 'poison', '', S03, dict(V='72.19', PS='60'))
duel('7', t, 'poison-armored', 'poison-armored', '', S03, dict(V='77.19'))
duel('7', t, 'the first setup (blade 13, tick 1.2)', 'poison', '--blade-damage 13 --poison-damage 1.2', S03, dict(V='74.00'))
duel('7', t, 'the first setup, armoured', 'poison-armored', '--blade-damage 13 --poison-damage 1.2', S03, dict(V='55.99'))
for sw, vals in (('dose', {1: '16.71', 2: '50.92', 5: '82.25'}), ('seconds', {3: '52.90', 9: '73.11'}),
                 ('tick', {0.5: '94.93', 2: '30.40'})):
    for x, v in vals.items():
        duel('7', t, f'poison, {dict(dose="dose cap", seconds="lifetime", tick="tick")[sw]} {x:g}', 'poison',
             f'--poison-{sw} {x:g}', S03, dict(V=v))
duel('7', t, 'poison, weapons dropped', 'poison', '', DROP, dict(V='74.26'))
duel('7', t, 'poison-armored, weapons dropped', 'poison-armored', '', DROP, dict(V='69.39', DR='20.18'))
duel('7', t, '3v3 (control)', '3v3', '', S03, dict(E='8.10', D='45.45'))
duel('7', t, '3v3-poison', '3v3-poison', '', S03, dict(V='60.35', E='6.86', D='50.44', PD='1.3'))
t = 'Dropping a weapon'
for s, name, off, on, dr, pk in (('blade-armored', 'nodachi', '94.25', '87.53', '11.76', '7.3'),
                                 ('club-armored', 'tetsubo', '90.55', '89.20', '2.73', '4.8'),
                                 ('spear-armored', 'yari', '79.69', '75.48', '9.86', '8.4')):
    duel('7', t, f'{name}, rule off', s, '--disarm-chance 0 --disarm-catch 0', DROP, dict(V=off))
    duel('7', t, f'{name}, rule on', s, '', DROP, dict(V=on, DR=dr, PK=pk))
for c, a, b in ((0.02, '91.50', '89.77'), (0.08, '84.09', '88.78'), (0.20, '72.93', '86.83')):
    duel('7', t, f'nodachi, base chance {c:g}', 'blade-armored', f'--disarm-chance {c:g}', DROP, dict(V=a))
    duel('7', t, f'tetsubo, base chance {c:g}', 'club-armored', f'--disarm-chance {c:g}', DROP, dict(V=b))
for d, v in ((150, '87.43'), (250, '87.45'), (400, '87.48')):
    duel('7', t, f'nodachi, thrown {d} units', 'blade-armored', f'--drop-distance {d}', DROP, dict(V=v))
duel('7', t, '3v3-armored, rule off', '3v3-armored', '--disarm-chance 0 --disarm-catch 0', DROP, dict(V='67.32'))
duel('7', t, '3v3-armored, rule on', '3v3-armored', '', DROP, dict(V='65.35', DR='9.32', PK='40.4'))
t = 'The weight of armour'
duel('7', t, 'ō-yoroi, no weight', '3v3', '--armor heavy --armor-attack-penalty 0', WEIGHT, dict(V='92', D='21', L='0.61'))
duel('7', t, 'ō-yoroi, slowdown 0.60', '3v3', '--armor heavy --armor-attack-penalty 0.60', WEIGHT, dict(V='76.3', D='37.0'))
duel('7', t, 'ō-yoroi, slowdown 0.90', '3v3', '--armor heavy --armor-attack-penalty 0.90', WEIGHT, dict(V='64.3'))
t = 'How often it should happen (the balance target)'
for kit, name, d, l, v in (('none', 'unarmoured', '45.5', '7.45', '69.1'), ('light', 'light keikogi', '42.5', '6.04', '71.3'),
                           ('medium', 'dō-maru', '40.3', '3.38', '71.8'), ('heavy', 'ō-yoroi', '41.6', '0.82', '71.5')):
    duel('7', t, name, '3v3', f'--armor {kit}', WEIGHT, dict(D=d, L=l, V=v))
duel('7', t, 'mixed roster (the scenario\'s own kit)', '3v3', '', WEIGHT, dict(L='5'), note='"roughly 5%"')
duel('7', t, 'light keikogi, won fights', '3v3', '--armor light', AUG, dict(WM='16.5'))
duel('7', t, 'light, never pulls out', '3v3', '--armor light', AUG, dict(L='8.8', D='48'), NEVER)
t = 'Armour wear'
duel('7', t, '3v3-armored, worn kit (pools ×0.1)', '3v3-armored', '--armor-durability 0.1', DROP, dict(V='63.83'))
for kit, name, w in (('light', 'light keikogi', '5.4'), ('medium', 'dō-maru', '20.2'), ('heavy', 'ō-yoroi', '38.7')):
    duel('7', t, f'{name}, wear', '3v3', f'--armor {kit}', DROP, dict(WE=w) | (dict(AP='0.0') if kit == 'heavy' else {}))
for c, p, v, l in ((0.25, '0.12', '69.92', '0.94'), (0.1, '0.89', '67.55', '1.93')):
    duel('7', t, f'ō-yoroi, pools ×{c:g}', '3v3', f'--armor heavy --armor-durability {c:g}', DROP, dict(AP=p, V=v, L=l))

# ==== The season figures of §5 (dojo layer) ====
CAMP = ('--mode campaign --days 180 --campaigns {n} --accept-ratio 2.0 --offers on --market on --school on --paths on '
        '--staff on --bounty on --province on --smith-upgrades on --standing on --seed 1')
OLD_P, OLD_NIGHT = '--power-per-day 0.0072', '--final-powers 1.8,2.0,2.2,2.4,2.8'


def season(label, n, extra, was, note=''):
    ROWS.append(dict(section='5', table='Stamina: the season', label=label, was=was, note=note, battles=n,
                     now=f'{CAMP.format(n=n)} {extra}'.strip(), era=None))


season('before: stamina 6/4, 0.0072, night 1.8-2.8', 1600, f'--attack-stamina 6 --stamina-regen 4 {OLD_P} {OLD_NIGHT}',
       dict(CL='27.7', NW='9.4', NET='24.4'))
season('14/1, nothing re-locked', 1600, f'{OLD_P} {OLD_NIGHT}', dict(CL='13.2', NW='43.7'), 'dojo count not recorded for this arm')
for p, d in ((0.0072, '2.6'), (0.010, '4.2'), (0.011, '4.9'), (0.012, '5.3'), (0.013, '6.0'), (0.016, '7.0')):
    season(f'PowerPerDay {p:g}', 600, f'--power-per-day {p:g} {OLD_NIGHT}', dict(DW=d))
for m, powers, w in ((1.15, '2.07,2.3,2.53,2.76,3.22', '14.2'), (1.30, '2.34,2.6,2.86,3.12,3.64', '9.7'), (1.45, '2.61,2.9,3.19,3.48,4.06', '6.0')):
    season(f'the night ×{m:g}, on 0.011', 1600, f'--power-per-day 0.011 --final-powers {powers}', dict(NW=w), 'dojo count not recorded')
season('the re-locked Master profile (0.011)', 800, '--power-per-day 0.011', dict(CL='30.4', NW='10.1', NET='30.1'))
season('today\'s lock (0.0092) against the 4.7% anchor', 1600, '', dict(DW='4.7'))

NAMES = dict(V='victory %', D='deaths %', L='limb loss %', E='escapes %', B='blocks met / warrior', C='catches / fight',
             DR='weapon dropped %', PK='picked up %', PS='poison share of damage %', PD='poison share of deaths %',
             WE='wear / warrior-fight', AP='pieces destroyed / warrior', SEC='fight length s', WM='won with a maimed man %',
             CL='dojos closed %', NW='last night won %', NET='net gold / fight', DW='deaths / warrior-fight %',
             R1='rung 1 %', R2='rung 2 %', R3='rung 3 %', R4='rung 4 %', R5='rung 5 %', R6='rung 6 %')


# ---- Running ----
def slide(args):
    """The same command on the ground the engine's fight stands on: its runner does not read --ground."""
    return args.replace(' --ground kinematic', '')


def key(args):
    return f'{zlib.crc32(args.encode()):08x}'


def report_path(fighter, args):
    return os.path.join(OUT, fighter, key(args) + '.txt')


lock = threading.Lock()


def run(job):
    fighter, args = job
    rep = report_path(fighter, args)
    side = rep[:-4] + '.side'
    if os.path.exists(side):
        return
    csv_path = rep[:-4] + '.csv'
    sim = args.split() + ([] if '--mode campaign' in args else ['--out', csv_path])
    p = subprocess.run([GODOT, '--headless', '--path', os.path.join(ROOT, 'src', 'Game'), 'res://Bed/engine_bed.tscn', '--',
                        '--fighter', fighter, '--report', rep, '--sim', *sim], capture_output=True, text=True,
                       encoding='utf-8', errors='replace')
    line = next((l for l in p.stdout.splitlines() if l.startswith('RESULT')), None)
    if line is None or 'exit=0' not in line or f'fighter={fighter}' not in line:
        raise SystemExit(f'failed: {fighter} {args}\n{p.stdout}\n{p.stderr}')
    extra = csv_stats(csv_path) if os.path.exists(csv_path) else {}
    if os.path.exists(csv_path):
        os.remove(csv_path)
    with open(side, 'w', encoding='utf-8') as f:
        f.write(repr(extra))


def csv_stats(path):
    """What the summary does not print: the ladder's rungs, the won fights with a maimed man, spreads, a digest."""
    with open(path, 'rb') as f:
        digest = hashlib.sha256(f.read()).hexdigest()
    rungs, out, won, maimed, sec, wear = [0] * 6, 0, 0, 0, [], []
    with open(path, newline='', encoding='utf-8') as f:
        for r in csv.DictReader(f):
            dead, limbs = int(r['player_deaths']), int(r['player_limb_losses'])
            sec.append(float(r['seconds']))
            wear.append(float(r['armor_wear']))
            if r['outcome'] == 'PlayerVictory':
                won += 1
                maimed += limbs > 0
                continue
            out += 1
            if int(r['player_escapes']) == 0:
                rungs[5] += 1
            elif dead:
                rungs[4 if limbs else 3] += 1
            elif limbs:
                rungs[2] += 1
            else:
                rungs[1 if float(r['player_damage_taken']) > 0 else 0] += 1

    def sd(x):
        m = sum(x) / len(x)
        return math.sqrt(sum((v - m) ** 2 for v in x) / len(x))
    return dict(digest=digest, rungs=rungs, out=out, won=won, maimed=maimed, sd_sec=sd(sec), sd_wear=sd(wear),
                fights=len(sec))


def normal(path):
    with open(path, encoding='utf-8') as f:
        return [l.rstrip('\n') for l in f if not l.startswith(('Wall clock', 'CSV written'))]


def read(fighter, args):
    """metric -> (value, standard error); shares are counted per fight, which errs wide for a team of three."""
    t = '\n'.join(normal(report_path(fighter, args)))
    with open(report_path(fighter, args)[:-4] + '.side', encoding='utf-8') as f:
        x = eval(f.read())

    def g(p):
        return float(m.group(1)) if (m := re.search(p, t)) else float('nan')

    def share(v, n):
        return v, 100 * math.sqrt(max(v / 100 * (1 - v / 100), 0) / n) if n else 0
    if '--mode campaign' in args:
        n = g(r'Expedition run\s*:\s*(\d+)')
        fights = g(r'Fights \(per dojo\)\s+([\d.]+)')
        return dict(CL=share(g(r'Dojos closed\s+([\d.]+)%'), n), NW=share(g(r'won all five ([\d.]+)%'), n),
                    NET=(g(r'  Net\s+(-?[\d.]+)'), 0.7 * math.sqrt(1600 / n))  # the slide baseline's spread over six seeds
                    , DW=share(g(r'Deaths / warrior-fight ([\d.]+)%'), n * fights))
    n = int(g(r'Fights\s*:\s*(\d+)'))
    men = int(g(r'Player side \((\d+)'))
    per = men / n
    dead = g(r'  Deaths\s+(\d+)')
    drops = g(r'own ([\d.]+)%') / 100 * men
    c = g(r'made ([\d.]+)') * per
    m = dict(V=share(g(r'Victory\s+\d+\s+([\d.]+)%'), n), D=share(g(r'Deaths\s+\d+\s+([\d.]+)%'), n),
             L=share(g(r'Limb losses\s+\d+\s+([\d.]+)%'), n), E=share(g(r'Escapes\s+\d+\s+([\d.]+)%'), n),
             B=(b := g(r'Blocks \(per warrior\)\s+([\d.]+)'), math.sqrt(b / n)), C=(c, math.sqrt(c / n) + 0.003 * per),
             DR=share(g(r'own ([\d.]+)%'), n), PK=share(g(r'picked up ([\d.]+)%'), drops),
             PS=(g(r'dealt \d+ \(([\d.]+)%'), 0.2), PD=share(g(r'Poison deaths\s+\d+ \(([\d.]+)%'), dead),
             WE=(g(r'Armour wear\s+([\d.]+)'), x['sd_wear'] / per / math.sqrt(n)),
             AP=(a := g(r'pieces \(per warrior\) ([\d.]+)'), math.sqrt(a / n)),
             SEC=(g(r'Fight duration\s*:\s*([\d.]+)'), x['sd_sec'] / math.sqrt(n)),
             WM=share(100 * x['maimed'] / x['won'] if x['won'] else 0, x['won']))
    for i in range(6):
        m[f'R{i + 1}'] = share(100 * x['rungs'][i] / x['out'] if x['out'] else 0, x['out'])
    return m


def places(was):
    """Half a unit of the last digit the document wrote."""
    return 0.5 * 10 ** -len(was.partition('.')[2])


def verdict(was, now):
    """The recorded number against a reading of the same size: inside three standard errors of the difference."""
    v, se = now
    # The document does not give the recorded reading's own error; today's stands in for both.
    return 'inside' if abs(v - float(was)) <= 3 * math.sqrt(2) * se + places(was) else 'moved'


# ---- Which rule moved it: the rules put back one after another, in the order they were written ----
STEPS = [('the day: stun, catch, poison', S03.split(' --')), ('+ weapon drops', ['disarm-chance 0', 'disarm-catch 0']),
         ('+ block', ['block-chance 0']),
         ('+ target scoring', ['target-wounded 0', 'target-exposed 0', 'target-crowd 0', 'target-sticky 100000']),
         ('+ stun drops', ['stun-disarm 0']), ('+ panic, range class', ['panic-chance 0', 'class-range-share 1']),
         ('+ the hooks\' steel', ['implement-damage 14', 'implement-cycle 1.0']),
         ('+ stamina 14/1', ['attack-stamina 6', 'stamina-regen 4']), ('+ enemy profiles', ['enemy-profiles off']),
         ('+ sickness, back-step', ['sick-accuracy 0', 'backstep 0']), ('+ charge ceiling 0.50', ['charge-chance-max 1.0']),
         ('+ real collision = now', ['ground kinematic'])]
STEP_ROWS = ['3v3', '3v3 --armor none', '3v3 --armor light', '3v3 --armor medium', '3v3 --armor heavy', '3v3-armored', '3v3-poison',
             'patrol', 'veteran', 'blade', 'club', 'katana', 'jitte', 'sai', 'katana-heavy', 'jitte-heavy', 'katana-armored',
             'jitte-armored', 'tanto', 'tanto-armored', 'poison', 'poison-armored', 'blade-armored', 'club-armored',
             'spear-armored']


def step_commands(scenario):
    off = [x for _, xs in STEPS[1:] for x in xs]
    out = []
    for i, (_, xs) in enumerate(STEPS):
        if i:
            off = [x for x in off if x not in xs]
        out.append(f'--scenario {scenario} --battles {N} --seed 1 {LOSING} ' + ' '.join('--' + x for x in off))
    return [c.strip() for c in out]


def main():
    if 'only' in OPTS:
        ROWS[:] = [r for r in ROWS if OPTS['only'] in f"{r['table']}: {r['label']}"]
    # Both fighters stand on the slide; the day's old push-out ground is read on the core alone.
    commands = list(dict.fromkeys(a for r in ROWS for a in (r['now'], r['era'] and slide(r['era'])) if a))
    days = list(dict.fromkeys(r['era'] for r in ROWS if r['era']))
    steps = {} if 'only' in OPTS else {s: step_commands(s) for s in STEP_ROWS}
    ground = [f'--scenario {s} --battles {N} --seed 1 {NEVER} --ground kinematic' for s in ('katana', 'ambush', '3v3')]
    commands.sort(key=lambda a: '--mode campaign' not in a)
    for f in ('core', 'engine'):
        os.makedirs(os.path.join(OUT, f), exist_ok=True)
    with ThreadPoolExecutor(int(OPTS.get('parallel', 12))) as pool:
        jobs = [(f, a) for a in commands + ground for f in ('core', 'engine')]
        jobs += [('core', a) for a in days + [c for cs in steps.values() for c in cs]]
        list(pool.map(run, list(dict.fromkeys(jobs))))

    # Identity: every line of the report but the wall clock, and every fight's own line of the CSV.
    bad, fights, stalls = [], 0, 0
    with open(os.path.join(OUT, 'identity.txt'), 'w', encoding='utf-8', newline='\n') as f:
        for a in commands:
            c, e = normal(report_path('core', a)), normal(report_path('engine', a))
            xs = [eval(open(report_path(k, a)[:-4] + '.side', encoding='utf-8').read()) for k in ('core', 'engine')]
            same = c == e and xs[0].get('digest') == xs[1].get('digest')
            fights += xs[1].get('fights', 0)
            stalls += sum(int(m.group(1)) for l in e if (m := re.search(r'Stalled \(anomaly\)\s+(\d+)', l)))
            if not same:
                bad.append(a)
            f.write(f"{'same' if same else 'DIFFERENT'}  {key(a)}  fights {xs[1].get('digest', 'campaign')[:16]}  {a}\n")
        head = (f'{len(commands) - len(bad)} of {len(commands)} commands identical, engine against core: every report line '
                f'but the wall clock, and every one of {fights} duel fights line for line; stalls {stalls}')
        f.write('\n' + head + '\n\n--ground kinematic, which only the core reads (not counted above):\n')
        for a in ground:
            same = normal(report_path('core', a)) == normal(report_path('engine', a))
            f.write(f"{'same' if same else 'DIFFERENT'}  {key(a)}  {a}  victory core {read('core', a)['V'][0]:.2f} "
                    f"engine {read('engine', a)['V'][0]:.2f}\n")
    print(head)
    for a in bad:
        print('MISMATCH', a)

    lines, table, tally, flat = [], None, {}, []
    for r in ROWS:
        if r['table'] != table:
            table = r['table']
            lines += ['', f"### §{r['section']} — {table}", '',
                      '| Row | Number | GDD | Core now | Engine now | Now against the GDD | The day\'s rules, core | Reports |',
                      '|---|---|---|---|---|---|---|---|']
        core, engine = read('core', r['now']), read('engine', r['now'])
        old = read('core', r['era']) if r['era'] else None
        for m, was in r['was'].items():
            v = verdict(was, engine[m])
            # The day's reading is the same seeds: it either gives the recorded digits back or it does not.
            d = '—' if not old else 'exact' if abs(old[m][0] - float(was)) < places(was) + 1e-6 else verdict(was, old[m])
            tally[(v, d)] = tally.get((v, d), 0) + 1
            shown = f'{old[m][0]:.2f} ({d})' if old else '—'
            lines.append(f"| {r['label']} | {NAMES[m]} | {was} | {core[m][0]:.2f} | {engine[m][0]:.2f} | "
                         f"{'**moved**' if v == 'moved' else v} | {shown} | {key(r['now'])}"
                         f"{' / ' + key(slide(r['era'])) if old else ''}{'; ' + r['note'] if r['note'] else ''} |")
            flat.append([r['section'], table, r['label'], NAMES[m], was, f'{core[m][0]:.4g}', f'{engine[m][0]:.4g}', v,
                         f'{old[m][0]:.4g}' if old else '', d, r['now'], r['era'] or ''])
    with open(os.path.join(OUT, 'tables.md'), 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(lines).lstrip() + '\n')
    with open(os.path.join(OUT, 'readings.csv'), 'w', encoding='utf-8', newline='') as f:
        w = csv.writer(f, lineterminator='\n')
        w.writerow('section table row number gdd core_now engine_now now_against_gdd core_day day_against_gdd now_args day_args'.split())
        w.writerows(flat)
    if steps:
        out = []
        for m in 'VDL':
            out += ['', f'### {NAMES[m]}', '', '| Scenario | ' + ' | '.join(n for n, _ in STEPS) + ' |', '|---' * (len(STEPS) + 1) + '|']
            for s, cs in steps.items():
                out.append(f'| {s} | ' + ' | '.join(f"{read('core', c)[m][0]:.2f}" for c in cs) + ' |')
        with open(os.path.join(OUT, 'steps.md'), 'w', encoding='utf-8', newline='\n') as f:
            f.write('\n'.join(out).lstrip() + '\n')
    print(len(flat), 'numbers;', tally)


main()
