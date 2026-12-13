"""The docs' habit checks (D1202): what kept HANDOFF's ⏸️ list and DESIGN §6 swelling, caught as it is written.

Not a size gate — each rule is about one item, line or entry:
  1. FAIL — a ⏸️ item that says it was pushed and has nothing left open, once its history is set aside (the
     *(Read "…" until Dnnn.)* notes and ~~struck~~ text): it opens ✅, or it holds no ⏸️ or 🔨 at all. An item with
     something still open opens ⏸️ (or 🔨), not ✅. A finished one moves, word for word, to
     docs/open-archive.md (a partly done item is cut to what is still open, with a pointer back), and prove the move
     with tools/docs/prove_open_archive.py.
  2. FAIL — a DESIGN §6 line over 300 characters. §6 is one line an item (D1069): most run 60–140, the longest one-line
     item when this was written was 279, and the eleven that had grown into stories were 343 to 1,357. The story belongs
     in the item's §7 entry.
  3. WARN — a live §7 entry over 4,000 characters. The last 200 D entries ran median 1,679, 90th percentile 3,745; the
     A entries' 90th percentile 2,394. A warning only: some entries are long for a reason, and the live §7 is not
     rewritten (an entry is annotated, never reworded).
`python -X utf8 -I tools/docs/check_habits.py [HANDOFF.md] [DESIGN.md]`. Exit 1 on any FAIL, 0 otherwise.
"""
import re
import sys

S6_MAX = 300
ENTRY_WARN = 4000
OPEN_HEAD = "## ⏸️ OPEN, AND JOE'S TO CALL\n"
ART_HEAD = '\n## 🅿️ ART'
HISTORY = re.compile(r'\*\(Read [^)]*?until [AD]\d+[^)]*\)\*|~~.*?~~', re.S)
PUSHED = re.compile(r'(?<!not )(?<!un)\bpushed\b', re.I)
OPEN = ('⏸️', '🔨')

handoff_path = sys.argv[1] if len(sys.argv) > 1 else 'HANDOFF.md'
design_path = sys.argv[2] if len(sys.argv) > 2 else 'DESIGN.md'
handoff = open(handoff_path, encoding='utf-8', newline='').read()
design = open(design_path, encoding='utf-8', newline='').read()
fails, warns = [], []

a = handoff.index('\n' + OPEN_HEAD) + 1
b = handoff.index(ART_HEAD, a) + 1
sec = handoff[a:b]
starts = [m.start() for m in re.finditer(r'^- ', sec, re.M)]
for n, s in enumerate(starts):
    item = sec[s:(starts[n + 1] if n + 1 < len(starts) else len(sec))]
    live = HISTORY.sub('', item)
    if PUSHED.search(live) and (live.startswith('- ✅') or not any(mark in live for mark in OPEN)):
        line = handoff.count('\n', 0, a + s) + 1
        fails.append(f'{handoff_path}:{line}: ⏸️ item {n + 1} says pushed and has nothing left open '
                     f'(opens ✅, or no ⏸️ or 🔨): archive it — {item[:90]!r}')

lines = design.split('\n')
h = next(i for i, x in enumerate(lines) if x.startswith('## 6. '))
t = next(i for i, x in enumerate(lines) if x.startswith('## 7. '))
for i in range(h, t):
    if len(lines[i]) > S6_MAX:
        fails.append(f'{design_path}:{i + 1}: §6 line of {len(lines[i])} characters (over {S6_MAX}) — '
                     f'one line an item; the story goes in its §7 entry: {lines[i][:70]!r}')

s7 = '\n'.join(lines[t:])
for m in re.finditer(r'^- \*\*([DA]\d+) · .*$', s7, re.M):
    if len(m.group(0)) > ENTRY_WARN:
        line = t + s7.count('\n', 0, m.start()) + 1
        warns.append(f'{design_path}:{line}: {m.group(1)} is {len(m.group(0)):,} characters (over {ENTRY_WARN:,})')

for w in warns:
    print('WARN: ' + w)
for f in fails:
    print('FAIL: ' + f)
print(f'habits: {len(starts)} ⏸️ items, {t - h} §6 lines, {len(re.findall(r"^- \*\*[DA]\d+ · ", s7, re.M))} live §7 '
      f'entries — {len(fails)} failing, {len(warns)} warning.')
sys.exit(1 if fails else 0)
