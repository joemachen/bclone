"""Proves the ⏸️ list's sweeps (D1202) dropped and changed nothing.

Two archives, each piece under a marker naming the commit it was read from:
  * docs/open-archive.md — HANDOFF.md ⏸️ items, `<!-- HANDOFF.md at REV, ⏸️ item N, verbatim[; cut …] -->`;
  * docs/progress-archive.md — DESIGN.md §6 lines, `<!-- DESIGN.md at REV, §6 lines A–B, verbatim -->`.

It checks, byte for byte, that:
  * every piece is that item (or those §6 lines) of the file at REV, and no piece is there twice;
  * nothing was dropped or reordered: at the sweep — the commit that first wrote REV's markers, or the working tree while
    that is uncommitted, or `--at <rev>` — every ⏸️ item of HANDOFF at REV is in exactly one place: archived whole, kept
    word for word, or cut (archived whole, and a line left in HANDOFF naming `⏸️ item N as at `REV`` whose fragments,
    joined by " … ", are each in the item, in order); the kept and cut items stand in their old order; and §6 at REV,
    less the archived lines, is still in §6 in order.
⚠️ The ⏸️ list goes on changing after a sweep, so the completeness half reads HANDOFF.md and DESIGN.md as they were at the
sweep, never as they are now. The pieces are read as they stand and must never change.
`python -X utf8 -I tools/docs/prove_open_archive.py [--at <rev>]`. Exit 0 and "PROVEN" on success; any fault names itself
and exits 1.
"""
import re
import subprocess
import sys

OPEN_HEAD = "## ⏸️ OPEN, AND JOE'S TO CALL\n"
ART_HEAD = '\n## 🅿️ ART'
OPEN_MARK = re.compile(r'^<!-- HANDOFF\.md at (\w+), ⏸️ item (\d+), verbatim(; cut[^>]*)? -->\n', re.M)
S6_MARK = re.compile(r'^<!-- DESIGN\.md at (\w+), §6 lines (\d+)–(\d+), verbatim -->\n', re.M)
CUT_REF = re.compile(r'⏸️ item (\d+) as at `(\w+)`')
CUT_SPLIT = 'What is left open, word for word:)* '
SEP = ' … '

faults = []
AT = sys.argv[sys.argv.index('--at') + 1] if '--at' in sys.argv else None


def git(*args):
    return subprocess.run(['git', *args], capture_output=True, check=True).stdout.decode('utf-8')


def show(rev, path):
    if rev is None:
        return open(path, encoding='utf-8', newline='').read()
    return git('show', f'{rev}:{path}')


def open_items(text):
    a = text.index('\n' + OPEN_HEAD) + 1
    b = text.index(ART_HEAD, a) + 1
    sec = text[a:b]
    starts = [m.start() for m in re.finditer(r'^- ', sec, re.M)]
    return [sec[s:(starts[n + 1] if n + 1 < len(starts) else len(sec))] for n, s in enumerate(starts)]


def section6(text):
    lines = text.split('\n')
    a = next(i for i, x in enumerate(lines) if x.startswith('## 6. '))
    b = next(i for i, x in enumerate(lines) if x.startswith('## 7. '))
    return lines, a, b                        # §6 is lines[a:b], 0-based


def pieces(text, mark):
    found = list(mark.finditer(text))
    nxt = re.compile(r'^<!-- ', re.M)
    out = []
    for m in found:
        e = nxt.search(text, m.end())
        out.append((m, text[m.end():e.start() if e else len(text)]))
    return out


def sweep_commit(rev, needle, path):
    if AT:
        return AT
    hits = git('log', '--format=%H', '--reverse', '-S', needle, '--', path).split()
    return hits[0] if hits else None          # None: still uncommitted, read the working tree


# ---- HANDOFF ⏸️ items ----
archive = show(None, 'docs/open-archive.md')
by_rev = {}
for m, body in pieces(archive, OPEN_MARK):
    rev, n, cut = m.group(1), int(m.group(2)), bool(m.group(3))
    if (rev, n) in by_rev.get(rev, {}):
        faults.append(f'⏸️ item {n} at {rev} is archived twice')
    by_rev.setdefault(rev, {})[(rev, n)] = (body, cut)

moved = cutn = kept = new = 0
for rev, got in by_rev.items():
    base = open_items(show(rev, 'HANDOFF.md'))
    order = [n for (_, n) in got]
    if order != sorted(order):
        faults.append(f'{rev}: the archive\'s pieces are out of the list\'s order')
    for (_, n), (body, _) in got.items():
        if not 1 <= n <= len(base) or base[n - 1] != body:
            faults.append(f'⏸️ item {n} at {rev}: the archived piece is not that item, byte for byte')
    at = sweep_commit(rev, f'<!-- HANDOFF.md at {rev}, ⏸️', 'docs/open-archive.md')
    now = open_items(show(at, 'HANDOFF.md'))
    place = {}                                # base item number -> 'kept' / 'cut' / 'archived'
    seen = []                                 # base numbers, in the order the sweep holds them
    for x in now:
        ref = CUT_REF.search(x)
        if ref and ref.group(2) == rev:
            n = int(ref.group(1))
            if CUT_SPLIT not in x:
                faults.append(f'the cut line for ⏸️ item {n} has no "{CUT_SPLIT}"')
                continue
            frags = x.split(CUT_SPLIT, 1)[1].rstrip('\n').split(SEP)
            p, item = 0, base[n - 1] if 1 <= n <= len(base) else ''
            for f in frags:
                q = item.find(f, p)
                if q < 0:
                    faults.append(f'⏸️ item {n} at {rev}: a cut fragment is not in the item, in order: {f[:60]!r}')
                    break
                p = q + len(f)
            if not got.get((rev, n), ('', False))[1]:
                faults.append(f'⏸️ item {n} at {rev} is cut, but the archive has no cut piece for it')
            place.setdefault(n, []).append('cut')
            seen.append(n)
        elif x in base:
            n = base.index(x) + 1
            place.setdefault(n, []).append('kept')
            seen.append(n)
        else:
            new += 1
    for (_, n), (_, cut) in got.items():
        if not cut:
            place.setdefault(n, []).append('archived')
    for n in range(1, len(base) + 1):
        p = place.get(n, [])
        if len(p) != 1:
            faults.append(f'⏸️ item {n} at {rev} is in {len(p)} places at the sweep ({", ".join(p) or "none"})')
    if seen != sorted(seen):
        faults.append(f'{rev}: the kept and cut items stand out of their old order at the sweep')
    moved += sum(1 for v in place.values() if v == ['archived'])
    cutn += sum(1 for v in place.values() if v == ['cut'])
    kept += sum(1 for v in place.values() if v == ['kept'])

# ---- DESIGN §6 lines ----
progress = show(None, 'docs/progress-archive.md')
s6n = 0
s6_by_rev = {}
for m, body in pieces(progress, S6_MARK):
    rev, a, b = m.group(1), int(m.group(2)), int(m.group(3))
    lines, h, t = section6(show(rev, 'DESIGN.md'))
    want = '\n'.join(lines[a - 1:b]) + '\n'
    if not (h < a - 1 and b - 1 < t):
        faults.append(f'§6 lines {a}–{b} at {rev} are not inside §6')
    if body != want and body != want + '\n':
        faults.append(f'§6 lines {a}–{b} at {rev}: the archived piece is not those lines, byte for byte')
    if (a, b) in s6_by_rev.get(rev, []):
        faults.append(f'§6 lines {a}–{b} at {rev} are archived twice')
    s6_by_rev.setdefault(rev, []).append((a, b))
    s6n += 1
for rev, ranges in s6_by_rev.items():
    lines, h, t = section6(show(rev, 'DESIGN.md'))
    gone = {i for a, b in ranges for i in range(a - 1, b)}
    rest = [lines[i] for i in range(h, t) if i not in gone]
    at = sweep_commit(rev, f'<!-- DESIGN.md at {rev}, §6', 'docs/progress-archive.md')
    nl, nh, nt = section6(show(at, 'DESIGN.md'))
    it = iter(nl[nh:nt])
    if not all(any(x == y for y in it) for x in rest):
        faults.append(f'§6 at {rev}, less its archived lines, is not in §6 in order at the sweep')

print(f'⏸️ items: {moved} archived whole, {cutn} cut, {kept} kept, {new} new since; '
      f'§6: {s6n} pieces; across {len(by_rev)} sweep(s) of HANDOFF, {len(s6_by_rev)} of §6.')
if faults:
    print('\n'.join('FAULT: ' + f for f in faults))
    sys.exit(1)
print('PROVEN — nothing dropped, nothing changed, nothing out of order.')
