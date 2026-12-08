"""Proves the docs archive (D1069) dropped and changed nothing.

Reads DESIGN.md and HANDOFF.md as they stood before the move (`git show BASE:...`) and checks, byte for byte, that:
  * DESIGN.md §0–§5 are unchanged;
  * every §7 entry is in exactly one place — the live §7 or one file of docs/decisions/ — with the very same bytes, in
    the order it stood in §7, and that each place holds nothing but whole entries;
  * §7's old head rule is quoted verbatim in docs/decisions/README.md;
  * §6, under its heading, is in docs/progress-archive.md verbatim;
  * HANDOFF.md's lines are each in exactly one place — kept in HANDOFF.md or moved to docs/traps-archive.md under a marker
    naming them — and the pieces put back together are the old file, hash for hash.

§7 is checked as it stands — on disk, or `--at <rev>`: later entries are named as written since, and an entry rolled out of
the live §7 must land in its archive file in that file's order (D1070, D1073). ⚠️ HANDOFF.md's live part (the ⏸️ list, the
art section) changes after the move, so its half always reads HANDOFF.md as it stood at the archive's own commit,
`ARCHIVED_AT`; `docs/traps-archive.md` is read as it stands (on disk or `--at`), and must never change (D1075).
`python -X utf8 -I tools/docs/prove_archive.py [--at <rev>]`. Exit 0 and "PROVEN" on success; any fault names itself and
exits 1.
"""
import hashlib
import os
import re
import subprocess
import sys

BASE = '813b622d'
ARCHIVED_AT = '9d4a9310'                                        # the archive's own commit (D1069)
ENTRY = re.compile(r'^- \*\*([DA])(\d+)\b', re.M)
MARK = re.compile(r'^<!-- HANDOFF\.md at (\w+), lines (\d+)–(\d+), verbatim -->\n', re.M)
KEPT = [(10835, 10854), (11053, 11083), (11328, 11329), (11451, 12648)]   # HANDOFF lines left live (1-based, inclusive)
SYS_HEAD = '### Systems — the D entries, newest at the foot\n\n'
ART_SEP = '\n### Art — the A entries, newest at the head\n\n'

faults = []
AT = sys.argv[sys.argv.index('--at') + 1] if '--at' in sys.argv else None


def git_show(rev, path):
    return subprocess.run(['git', 'show', f'{rev}:{path}'], capture_output=True, check=True).stdout.decode('utf-8')


def new(path):
    if AT:
        return git_show(AT, path)
    return open(path, encoding='utf-8', newline='').read()


def new_list(folder):
    if AT:
        out = subprocess.run(['git', 'ls-tree', '--name-only', f'{AT}:{folder}'], capture_output=True, check=True)
        return sorted(out.stdout.decode('utf-8').split())
    return sorted(os.listdir(folder))


def sha(text):
    return hashlib.sha256(text.encode('utf-8')).hexdigest()[:16]


def check(ok, what):
    if not ok:
        faults.append(what)


def entries_of(text):
    """Split a run of entries into (key, text) — each from its first line to the next entry's."""
    starts = [m.start() for m in ENTRY.finditer(text)]
    if not starts:
        return []
    check(starts[0] == 0, 'a run of entries opens with something that is not an entry')
    out = []
    for n, s in enumerate(starts):
        e = starts[n + 1] if n + 1 < len(starts) else len(text)
        m = ENTRY.match(text, s)
        out.append((m.group(1) + m.group(2), text[s:e]))
    return out


# ------------------------------------------------------------------ DESIGN.md
old = git_show(BASE, 'DESIGN.md')
cur = new('DESIGN.md')
i6, i7 = old.index('\n## 6. Progress Tracker\n') + 1, old.index('\n## 7. Decisions Log\n') + 1
# §0–§5 were not the archive's to move, and the archive left them as they were. A design edit made since (D1089, §3 at
# Joe's word) is not the archive's either: it is said, not faulted — `git log -p DESIGN.md` tells it.
s05_same = cur.startswith(old[:i6])
check(cur.count('\n## 6. Progress Tracker\n') == 1, 'DESIGN.md §6 heading missing')

s6_body = old[i6 + len('## 6. Progress Tracker\n'):i7]
progress = new('docs/progress-archive.md')
mark6 = f'<!-- DESIGN.md at {BASE}, §6 under its heading, verbatim -->\n'
check(progress.count(mark6) == 1 and progress.endswith(mark6 + s6_body), '§6 is not verbatim in docs/progress-archive.md')

old7 = old[i7:]
head7 = '## 7. Decisions Log\n\n'
check(old7.startswith(head7), 'old §7 head unexpected')
rule_end = old7.index('\n\n', len(head7)) + 2
rule_line = old7[len(head7):rule_end - 2]
old_entries = entries_of(old7[rule_end:])
check(''.join(t for _, t in old_entries) == old7[rule_end:], 'old §7 is not whole entries after its rule')
check(new('docs/decisions/README.md').count(rule_line + '\n') == 1, '§7 head rule not quoted verbatim in the README')

places = {}                                                     # place -> [(key, text)]
cur7 = cur[cur.index('\n## 7. Decisions Log\n') + 1:]
check(cur7.count(SYS_HEAD) == 1 and cur7.count(ART_SEP) == 1, 'live §7 sub-headings not found once each')
live_d, live_a = cur7.split(SYS_HEAD)[1].split(ART_SEP)
places['DESIGN.md §7, systems'] = entries_of(live_d)
places['DESIGN.md §7, art'] = entries_of(live_a)
check(''.join(t for _, t in places['DESIGN.md §7, systems']) == live_d, 'live D list holds something not an entry')
check(''.join(t for _, t in places['DESIGN.md §7, art']) == live_a, 'live A list holds something not an entry')
for name in new_list('docs/decisions'):
    if name == 'README.md':
        continue
    text = new(f'docs/decisions/{name}')
    m = ENTRY.search(text)
    body = text[m.start():] if m else ''
    places[f'docs/decisions/{name}'] = entries_of(body)
    check(''.join(t for _, t in places[f'docs/decisions/{name}']) == body, f'{name} holds something not an entry')

# Every old entry, by key and occurrence, found once with its bytes; each place's keys in the old order.
from collections import defaultdict
old_by_key = defaultdict(list)
for k, t in old_entries:
    old_by_key[k].append(t)
order = {}
for n, (k, _) in enumerate(old_entries):
    order.setdefault(k, []).append(n)
found = defaultdict(list)
at = {}                                                         # old position -> the text found for it
seen = defaultdict(int)                                         # a key twice in §7 (D384) is matched in turn
newest = {lane: max(int(k[1:]) for k in old_by_key if k[0] == lane) for lane in 'DA'}
written_since = []                                              # entries newer than the base: the live log growing
for place, es in places.items():
    last = -1
    for k, t in es:
        if k not in old_by_key and int(k[1:]) > newest[k[0]]:
            written_since.append(k)
            continue
        found[k].append(t)
        idx = order[k][seen[k]] if seen[k] < len(order.get(k, [])) else None
        seen[k] += 1
        check(idx is not None, f'{place}: {k} more often than §7 held it')
        if idx is not None:
            check(idx > last, f'{place}: {k} out of §7\'s order')
            check(t == old_entries[idx][1], f'{place}: {k} differs from §7 by a byte')
            at[idx] = t
            last = idx
for k, texts in old_by_key.items():
    check(len(found.get(k, [])) == len(texts), f'{k}: in §7 {len(texts)}×, found {len(found.get(k, []))}×')
check(set(found) <= set(old_by_key), 'an entry appears that §7 never held')
moved_total = sum(len(es) for es in places.values()) - len(written_since)
check(sorted(at) == list(range(len(old_entries))), 'an old position was not filled exactly once')
rebuilt = ''.join(at.get(n, '') for n in range(len(old_entries)))
check(rebuilt == old7[rule_end:], 'the places put back in §7\'s order are not the old §7')

# ------------------------------------------------------------------ HANDOFF.md
oldh = git_show(BASE, 'HANDOFF.md')
H = oldh.split('\n')
N = len(H) - 1
curh = git_show(ARCHIVED_AT, 'HANDOFF.md')                       # its live part moves on; the move is proved where it was made
traps = new('docs/traps-archive.md')
pieces = {}
marks = list(MARK.finditer(traps))
for n, m in enumerate(marks):
    check(m.group(1) == BASE, f'a marker names {m.group(1)}, not {BASE}')
    a, b = int(m.group(2)), int(m.group(3))
    end = marks[n + 1].start() if n + 1 < len(marks) else len(traps)
    pieces[(a, b)] = ('moved', traps[m.end():end])
for a, b in KEPT:
    text = '\n'.join(H[a - 1:b]) + '\n'
    check(curh.count(text) == 1, f'HANDOFF lines {a}–{b} not kept verbatim once')
    pieces[(a, b)] = ('kept', text)
spans = sorted(pieces)
check(spans[0][0] == 1 and spans[-1][1] == N and all(x[1] + 1 == y[0] for x, y in zip(spans, spans[1:])),
      'the pieces do not tile HANDOFF.md\'s lines exactly')
for (a, b), (how, text) in pieces.items():
    check(text == '\n'.join(H[a - 1:b]) + '\n', f'HANDOFF lines {a}–{b} ({how}) differ from the base')
rebuilt_h = ''.join(pieces[s][1] for s in spans)
check(rebuilt_h == oldh, 'HANDOFF.md put back together is not the old file')

# ------------------------------------------------------------------ the record
counts = defaultdict(int)
for k, _ in old_entries:
    counts[k[0]] += 1
print(f'base {BASE}; new {"@ " + AT if AT else "the files on disk"}')
print(f'DESIGN §0–§5: {i6:,} bytes, unchanged.' if s05_same else
      f'DESIGN §0–§5: {i6:,} bytes at the base; changed since by a design edit, which the archive does not judge.')
print(f'DESIGN §6: {len(s6_body.splitlines()):,} lines, sha {sha(s6_body)} -> docs/progress-archive.md, same sha.')
print(f'DESIGN §7: {len(old_entries):,} entries ({counts["D"]:,} D, {counts["A"]:,} A), sha {sha(old7[rule_end:])}; '
      f'found {moved_total:,} in {len(places)} places, put back sha {sha(rebuilt)}.')
for place, es in places.items():
    print(f'  {place}: {len(es)} entries, {es[0][0]}…{es[-1][0]}' if es else f'  {place}: empty')
if written_since:
    print(f'  written since the base, not part of the proof: {", ".join(written_since)}')
print(f'HANDOFF (as at {ARCHIVED_AT}): {N:,} lines, sha {sha(oldh)}; {len(marks)} pieces moved '
      f'({sum(b - a + 1 for (a, b), (h, _) in pieces.items() if h == "moved"):,} lines), {len(KEPT)} kept '
      f'({sum(b - a + 1 for a, b in KEPT):,} lines); put back sha {sha(rebuilt_h)}.')
if faults:
    print(f'NOT PROVEN — {len(faults)} fault(s):')
    for f in faults:
        print('  ⛔', f)
    sys.exit(1)
print('PROVEN — nothing dropped, nothing changed, nothing out of order.')
