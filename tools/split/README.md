# tools/split — the proof that the sim split moved code and changed none (D1086)

`SimWorld` and `BehaviorSystem` were split into per-system partial files by moving whole members, never retyping them.
Nobody can read a 16,000-line move diff, so this tool reads the code instead.

```bash
dotnet build tools/split/ProveSplit.csproj
P="dotnet tools/split/bin/Debug/net8.0/ProveSplit.dll"

$P prove --before <rev>            # the files at <rev> against the files on disk
$P prove --before <rev> --after <rev2>
$P map src/Kith.Sim/Core/SimWorld.cs   # a file's members: lines, key, [init]
python -X utf8 -I tools/split/redcheck.py   # the proof's own red-check
```

Run from the repository's root. It is not in `Kith.sln`: a tool, built and run by hand.

## What `prove` checks

It parses every `src/Kith.Sim/Core/SimWorld*.cs` and `src/Kith.Sim/Systems/BehaviorSystem*.cs` with Roslyn, on both sides.
A **unit** is one member of either class (keyed by kind, name and parameter types: `method TakeAMealFrom(Stockpile,int)`),
or one whole type declared beside them (`FireMark`), or a comment no member owns (before a class's header or its closing
brace). It goes red unless:

1. **the same members** — every key once on each side, no key missing, none new, none twice;
2. **the same code** — each member's tokens, comments and whitespace aside, identical;
3. **the same comments** — each member's whole text, comments and layout included, identical (line endings made LF and
   blank lines trimmed at its two ends: a member's leading blank line is the only thing a move can change);
4. **the same loose comments** — as many of each, wherever they now sit;
5. **the initialisers where they were** — every field or property with an initialiser stays in its file, in its order
   there. C# runs initialisers in text order within a file and promises nothing across partial files, so this is the one
   place a move could change behaviour.

It prints a fingerprint over every unit's key, code and text, but not its file: a pure move leaves it unchanged.

## `move` and `drop-usings`

`move <from.cs> <to.cs> <keys>` cuts the members named in `<keys>` (one `Container|key` a line, as `map` prints them)
out of `<from.cs>` whole — comments and blank lines with them — and puts them, in the order they stood, at the foot of
`<to.cs>`'s class, making the file with `<from.cs>`'s usings if it is not there. `drop-usings <build.log>` then deletes
the using lines the build flags `IDE0005`. Nothing is retyped.
