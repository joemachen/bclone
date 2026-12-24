# The Decisions Log's archive (D1069)

`DESIGN.md §7` held every decision this project made — 1478 entries (1063 D, 415 A), 2.9 MB — until D1069 (2026-12-05) moved all but the newest ten a lane here, verbatim, at the coordinator's brief from Joe's *"Docs archive first"*. One file a hundred numbers a lane; inside a file, the order the entries stood in §7 (which was newest first for D1–D281 and for A131 onward, oldest first elsewhere).

**Find an entry:** `grep -rn "D737 ·" DESIGN.md docs/decisions` — the number, a space and the dot finds the entry; the number alone finds every place that cites it.

**The proof:** `python -X utf8 -I tools/docs/prove_archive.py` — every entry, in order, byte for byte, against `813b622d`.

| File | Entries | Numbers |
|---|---|---|
| `D0001-D0099.md` | 97 | 1–99 |
| `D0100-D0199.md` | 98 | 100–199 |
| `D0200-D0299.md` | 100 | 200–299 |
| `D0300-D0399.md` | 101 | 300–399 |
| `D0400-D0499.md` | 100 | 400–499 |
| `D0500-D0599.md` | 99 | 500–599 |
| `D0600-D0699.md` | 100 | 600–699 |
| `D0700-D0799.md` | 99 | 700–799 |
| `D0800-D0899.md` | 100 | 800–899 |
| `D0900-D0999.md` | 100 | 900–999 |
| `D1000-D1099.md` | 59 | 1000–1058 |
| `D1100-D1199.md` | rolled from §7 since D1110 | 1100– |
| `D1200-D1299.md` | rolled from §7 D1210–D1309 | 1200–1299 |
| `D1300-D1399.md` | rolled from §7 since D1310 | 1300– |
| `A0001-A0099.md` | 99 | 1–99 |
| `A0100-A0199.md` | 100 | 100–199 |
| `A0200-A0299.md` | 100 | 200–299 |
| `A0300-A0399.md` | 100 | 300–399 |
| `A0400-A0499.md` | 6 | 400–405 |
| `A0500-A0599.md` | rolled from §7 A510–A609 | 500–599 |
| `A0600-A0699.md` | rolled from §7 since A610 | 600– |

The log's rule as it stood at the head of §7 until D1069, verbatim:

> **Newest first.** Append-only in the sense that entries are never deleted or rewritten — when a later decision overturns an earlier one, the earlier one is annotated in place and struck through, so the reasoning that was replaced stays readable. Record significant architectural choices here with a one-line rationale so future sessions inherit the thinking.
