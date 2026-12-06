"""Red-check of the sim split's proof (D1086): each break must turn `prove-split prove` RED, the one allowed change must stay
PROVEN, and the tree must be put back byte for byte after every case.

    python -X utf8 -I tools/split/redcheck.py        (from the repository's root, with the proof tool built)

Every case changes the files on disk, runs the proof against HEAD, and writes the original bytes back (retrying a Windows
lock), then checks `git diff --quiet` on the files before the next case — the shape HANDOFF's traps ask for: a mutant is
never restored by a reverse replace or by `git checkout`."""
import os
import subprocess
import sys
import time

ROOT = os.getcwd()
TOOL = ['dotnet', os.path.join('tools', 'split', 'bin', 'Debug', 'net8.0', 'ProveSplit.dll')]
WORLD = 'src/Kith.Sim/Core/SimWorld.cs'
HEIGHTS = 'src/Kith.Sim/Core/SimWorld.Heights.cs'
FIRE = 'src/Kith.Sim/Core/SimWorld.Fire.cs'
BEHAVIOR = 'src/Kith.Sim/Systems/BehaviorSystem.cs'
SCRATCH = 'src/Kith.Sim/Core/SimWorld.ZzRedCheck.cs'
OUTSIDE = 'src/Kith.Sim/Core/ZzRedCheckOutside.cs'
KEYS = os.path.join(ROOT, 'tools', 'split', 'redcheck.keys')

SEED = ("    /// <summary>Seed this run was created with — shown in the UI so a run that\n"
        "    /// produced an interesting life can be reproduced exactly.</summary>\n"
        "    public ulong Seed { get; }\n")


def read(p):
    with open(os.path.join(ROOT, p), 'rb') as f:
        return f.read()


def write(p, data):
    for attempt in range(10):
        try:
            with open(os.path.join(ROOT, p), 'wb') as f:
                f.write(data)
            return
        except OSError:
            time.sleep(0.5 * (attempt + 1))
    raise SystemExit(f'could not write {p}')


def replace_once(p, old, new):
    text = read(p).decode('utf-8')
    n = text.count(old)
    if n != 1:
        raise SystemExit(f'anchor found {n} times in {p}: {old[:60]!r}')
    write(p, text.replace(old, new).encode('utf-8'))


def insert_before_last_brace(p, block):
    text = read(p).decode('utf-8')
    at = text.rstrip().rfind('}')
    write(p, (text[:at] + '\n' + block + text[at:]).encode('utf-8'))


def move(keys, to):
    with open(KEYS, 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(keys) + '\n')
    r = subprocess.run(TOOL + ['move', WORLD, to, KEYS], cwd=ROOT, capture_output=True, text=True, encoding='utf-8')
    if r.returncode != 0:
        raise SystemExit(f'move failed: {r.stdout}{r.stderr}')


def swap_lines(p, a, b):
    replace_once(p, a + b, b + a)


CASES = [
    # (name, expected, the text the proof must print, the mutation)
    ('a changed body', 'RED', 'code changed: SimWorld|property Today',
     lambda: replace_once(WORLD, '(ulong)Config.TicksPerDay) + 1;', '(ulong)Config.TicksPerDay) + 2;')),
    ('a changed body in BehaviorSystem', 'RED', 'code changed: BehaviorSystem|property Name',
     lambda: replace_once(BEHAVIOR, 'public string Name => "behavior";', 'public string Name => "behaviour";')),
    ('a dropped member', 'RED', 'missing after: SimWorld|property Seed',
     lambda: replace_once(WORLD, SEED, '')),
    ('a duplicated member', 'RED', 'twice after: SimWorld|property Seed',
     lambda: insert_before_last_brace(HEIGHTS, SEED)),
    ('a member moved out of the class\'s files', 'RED', 'missing after: SimWorld|method FoodEverProducedOf(Goods)',
     lambda: move(['SimWorld|method FoodEverProducedOf(Goods)'], OUTSIDE)),
    ('a changed comment', 'RED', 'comments or layout changed: SimWorld|property Tick',
     lambda: replace_once(WORLD, "The sim's only notion of time", "The sim's one notion of time")),
    ('a changed comment no member owns', 'RED', 'loose comments differ',
     lambda: replace_once(FIRE, 'never a firefighting minigame', 'never a fire-fighting minigame')),
    ('an initialiser moved to another file', 'RED', 'initialiser moved file: SimWorld|property Wells',
     lambda: move(['SimWorld|property Wells'], SCRATCH)),
    ('two initialisers swapped in their file', 'RED', 'initialiser order changed in ' + WORLD,
     lambda: swap_lines(WORLD, '    private readonly List<GridPos[]> _standingFootprints = new();\n',
                        '    private int _standingBuiltAt = -1;\n')),
    ('a pure move (allowed)', 'PROVEN', 'moved',
     lambda: move(['SimWorld|method FoodEverProducedOf(Goods)', 'SimWorld|method CloseTheFoodYear()'], SCRATCH)),
]


def prove():
    r = subprocess.run(TOOL + ['prove'], cwd=ROOT, capture_output=True, text=True, encoding='utf-8')
    return r.returncode, r.stdout + r.stderr


def main():
    watched = [WORLD, HEIGHTS, FIRE, BEHAVIOR]
    if subprocess.run(['git', 'diff', '--quiet', '--'] + watched, cwd=ROOT).returncode != 0:
        raise SystemExit('the watched files differ from HEAD: commit or set aside first')
    for extra in (SCRATCH, OUTSIDE):
        if os.path.exists(os.path.join(ROOT, extra)):
            raise SystemExit(f'{extra} exists: remove it first')
    code, out = prove()
    if code != 0:
        raise SystemExit('the proof is not PROVEN before any break:\n' + out)

    saved = {p: read(p) for p in watched}
    reds = greens = 0
    failures = []
    for name, expected, says, mutate in CASES:
        try:
            mutate()
            code, out = prove()
        finally:
            for p, data in saved.items():
                write(p, data)
            for extra in (SCRATCH, OUTSIDE):
                if os.path.exists(os.path.join(ROOT, extra)):
                    os.remove(os.path.join(ROOT, extra))
            if os.path.exists(KEYS):
                os.remove(KEYS)
        if subprocess.run(['git', 'diff', '--quiet', '--'] + watched, cwd=ROOT).returncode != 0:
            raise SystemExit(f'NOT PUT BACK after "{name}": stop and look')
        verdict = 'PROVEN' if code == 0 else 'RED' if code == 1 else f'CRASHED ({code})'
        ok = verdict == expected and says in out
        if ok and expected == 'RED':
            reds += 1
        if ok and expected == 'PROVEN':
            greens += 1
        print(f"{'ok ' if ok else 'BAD'} {name}: {verdict}" + ('' if says in out else f' — the proof did not say "{says}"'))
        if not ok:
            failures.append((name, out))

    code, _ = prove()
    print(f'{reds} of {sum(1 for c in CASES if c[1] == "RED")} breaks went red; '
          f'{greens} of {sum(1 for c in CASES if c[1] == "PROVEN")} allowed move stayed proven; '
          f'the tree put back after each, and PROVEN after the last: {"yes" if code == 0 else "NO"}')
    for name, out in failures:
        print(f'--- {name}\n{out}')
    return 0 if not failures and code == 0 else 1


if __name__ == '__main__':
    sys.exit(main())
