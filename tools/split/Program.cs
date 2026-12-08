using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace ProveSplit;

/// <summary>One member of a split class, or one whole type beside it, or a comment that belongs to no member.</summary>
/// <param name="Container">The class it is a member of — <c>SimWorld</c>, <c>BehaviorSystem</c> — or <c>(file)</c> for a type
/// declared beside them, or <c>(loose)</c> for a comment no member owns.</param>
/// <param name="Key">What it is and its name: <c>method Foo(int,GridPos)</c>, <c>field _bar</c>. Unique in its container.</param>
/// <param name="File">The file it is in, from the repository's root.</param>
/// <param name="Order">Its place in that file, counting units.</param>
/// <param name="FirstLine">Its first line, its leading comments and blank lines included.</param>
/// <param name="LastLine">Its last line.</param>
/// <param name="Initialised">A field or property with an initialiser (<see cref="Program"/>'s <c>IsInitialised</c>).</param>
/// <param name="Code">Its tokens without comments or whitespace, one space between.</param>
/// <param name="Full">Its whole text, comments and layout included, line endings made LF and blank lines trimmed at both ends.</param>
internal sealed record Unit(
    string Container, string Key, string File, int Order, int FirstLine, int LastLine,
    bool Initialised, string Code, string Full);

internal static class Program
{
    /// <summary>The classes being split. Their members are the units; any other type in their files is one unit whole.</summary>
    private static readonly HashSet<string> SplitClasses = new() { "SimWorld", "BehaviorSystem" };

    /// <summary>The files the proof reads: every partial of the two classes, by name.</summary>
    private static readonly (string Folder, string Prefix)[] Globs =
    {
        ("src/Kith.Sim/Core", "SimWorld"),
        ("src/Kith.Sim/Systems", "BehaviorSystem"),
    };

    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        try
        {
            return args.Length == 0 ? Usage() : args[0] switch
            {
                "map" when args.Length == 2 => Map(args[1]),
                "prove" => Prove(args.Skip(1).ToArray()),
                "move" when args.Length == 4 => Move(args[1], args[2], args[3]),
                "drop-usings" when args.Length == 2 => DropUsings(args[1]),
                _ => Usage(),
            };
        }
        catch (Exception e)
        {
            Console.Error.WriteLine($"FAILED: {e.Message}");
            return 2;
        }
    }

    private static int Usage()
    {
        Console.Error.WriteLine("""
            prove-split map <file.cs>                 list a file's units: lines, key, [init]
            prove-split prove [--before <rev>] [--after <rev>]
                                                      the proof; --after defaults to the files on disk
            prove-split move <from.cs> <to.cs> <keys> move the members named in <keys> (one "Container|Key" a line)
            prove-split drop-usings <build.log>       delete the using lines a build flagged IDE0005
            Run from the repository's root.
            """);
        return 2;
    }

    // ---------------------------------------------------------------- reading

    private static Dictionary<string, string> FilesOnDisk()
    {
        var files = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach ((string folder, string prefix) in Globs)
        {
            foreach (string path in Directory.GetFiles(folder, prefix + "*.cs").OrderBy(p => p, StringComparer.Ordinal))
                files[path.Replace('\\', '/')] = File.ReadAllText(path, Encoding.UTF8);
        }
        return files;
    }

    private static Dictionary<string, string> FilesAt(string rev)
    {
        var files = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach ((string folder, string prefix) in Globs)
        {
            foreach (string path in Git("ls-tree", "--name-only", rev, folder + "/").Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                string name = path[(path.LastIndexOf('/') + 1)..];
                if (name.StartsWith(prefix, StringComparison.Ordinal) && name.EndsWith(".cs", StringComparison.Ordinal))
                    files[path] = Git("show", $"{rev}:{path}");
            }
        }
        return files;
    }

    private static string Git(params string[] args)
    {
        var info = new ProcessStartInfo("git")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            UseShellExecute = false,
        };
        foreach (string a in args) info.ArgumentList.Add(a);
        using Process p = Process.Start(info)!;
        string output = p.StandardOutput.ReadToEnd();
        string error = p.StandardError.ReadToEnd();
        p.WaitForExit();
        if (p.ExitCode != 0) throw new InvalidOperationException($"git {string.Join(' ', args)}: {error.Trim()}");
        return output;
    }

    private static CompilationUnitSyntax Parse(string file, string text)
    {
        SyntaxTree tree = CSharpSyntaxTree.ParseText(text, new CSharpParseOptions(LanguageVersion.CSharp12), file);
        Diagnostic? error = tree.GetDiagnostics().FirstOrDefault(d => d.Severity == DiagnosticSeverity.Error);
        if (error is not null) throw new InvalidOperationException($"{file} does not parse: {error}");
        return (CompilationUnitSyntax)tree.GetRoot();
    }

    private static IEnumerable<MemberDeclarationSyntax> TopLevel(CompilationUnitSyntax root)
    {
        foreach (MemberDeclarationSyntax m in root.Members)
        {
            if (m is BaseNamespaceDeclarationSyntax ns)
                foreach (MemberDeclarationSyntax inner in ns.Members) yield return inner;
            else
                yield return m;
        }
    }

    private static bool IsSplit(MemberDeclarationSyntax m, out TypeDeclarationSyntax type)
    {
        type = (m as TypeDeclarationSyntax)!;
        return type is not null
            && SplitClasses.Contains(type.Identifier.Text)
            && type.Modifiers.Any(SyntaxKind.PartialKeyword);
    }

    private static List<Unit> UnitsOf(string file, string text)
    {
        CompilationUnitSyntax root = Parse(file, text);
        var units = new List<Unit>();
        int order = 0;
        AddLoose(units, file, "file head", root.GetLeadingTrivia(), ref order);
        foreach (MemberDeclarationSyntax top in TopLevel(root))
        {
            if (IsSplit(top, out TypeDeclarationSyntax type))
            {
                AddLoose(units, file, $"head of a {type.Identifier.Text}", type.GetLeadingTrivia(), ref order);
                foreach (MemberDeclarationSyntax member in type.Members)
                    units.Add(UnitOf(type.Identifier.Text, member, file, order++));
                AddLoose(units, file, $"foot of a {type.Identifier.Text}", type.CloseBraceToken.LeadingTrivia, ref order);
            }
            else
            {
                units.Add(UnitOf("(file)", top, file, order++));
            }
        }
        AddLoose(units, file, "file foot", root.EndOfFileToken.LeadingTrivia, ref order);
        return units;
    }

    /// <summary>A comment no member owns (before a class's header, before its closing brace): kept as a unit so it cannot
    /// vanish unseen. Whitespace alone is not a unit.</summary>
    private static void AddLoose(List<Unit> units, string file, string where, SyntaxTriviaList trivia, ref int order)
    {
        string full = Normalise(trivia.ToFullString());
        if (full.Length == 0) return;
        units.Add(new Unit("(loose)", where, file, order++, 0, 0, false, Hash(full), full));
    }

    private static Unit UnitOf(string container, MemberDeclarationSyntax member, string file, int order)
    {
        FileLinePositionSpan span = member.SyntaxTree.GetLineSpan(member.FullSpan);
        string code = string.Join(" ", member.DescendantTokens().Select(t => t.Text));
        return new Unit(container, KeyOf(member), file, order,
            span.StartLinePosition.Line + 1, span.EndLinePosition.Line + 1,
            IsInitialised(member), code, Normalise(member.ToFullString()));
    }

    /// <summary>An instance or static field or property whose initialiser runs at construction — the one thing whose order
    /// across partial files C# does not promise. A <c>const</c> is the compiler's, not the constructor's.</summary>
    private static bool IsInitialised(MemberDeclarationSyntax m) => m switch
    {
        FieldDeclarationSyntax f => !f.Modifiers.Any(SyntaxKind.ConstKeyword)
                                     && f.Declaration.Variables.Any(v => v.Initializer is not null),
        EventFieldDeclarationSyntax e => e.Declaration.Variables.Any(v => v.Initializer is not null),
        PropertyDeclarationSyntax p => p.Initializer is not null,
        _ => false,
    };

    private static string KeyOf(MemberDeclarationSyntax m) => m switch
    {
        MethodDeclarationSyntax x =>
            $"method {Explicit(x.ExplicitInterfaceSpecifier)}{x.Identifier.Text}{Arity(x.TypeParameterList)}({Params(x.ParameterList)})",
        ConstructorDeclarationSyntax x =>
            $"ctor {(x.Modifiers.Any(SyntaxKind.StaticKeyword) ? "static " : "")}({Params(x.ParameterList)})",
        DestructorDeclarationSyntax => "dtor",
        PropertyDeclarationSyntax x => $"property {Explicit(x.ExplicitInterfaceSpecifier)}{x.Identifier.Text}",
        IndexerDeclarationSyntax x => $"indexer {Explicit(x.ExplicitInterfaceSpecifier)}this[{Params(x.ParameterList)}]",
        EventDeclarationSyntax x => $"event {Explicit(x.ExplicitInterfaceSpecifier)}{x.Identifier.Text}",
        EventFieldDeclarationSyntax x => $"event {Names(x.Declaration)}",
        FieldDeclarationSyntax x => $"field {Names(x.Declaration)}",
        OperatorDeclarationSyntax x => $"operator {x.OperatorToken.Text}({Params(x.ParameterList)})",
        ConversionOperatorDeclarationSyntax x =>
            $"conversion {x.ImplicitOrExplicitKeyword.Text} {Squash(x.Type)}({Params(x.ParameterList)})",
        BaseTypeDeclarationSyntax x =>
            $"type {x.Kind()} {x.Identifier.Text}{Arity((x as TypeDeclarationSyntax)?.TypeParameterList)}",
        DelegateDeclarationSyntax x => $"delegate {x.Identifier.Text}{Arity(x.TypeParameterList)}",
        // Anything else is keyed by its own text, so two of the same are a duplicate and a changed one is a missing one.
        _ => $"other {m.Kind()} {Hash(m.ToString())[..16]}",
    };

    private static string Explicit(ExplicitInterfaceSpecifierSyntax? e) => e is null ? "" : Squash(e.Name) + ".";
    private static string Arity(TypeParameterListSyntax? t) => t is null ? "" : $"`{t.Parameters.Count}";
    private static string Names(VariableDeclarationSyntax d) => string.Join(",", d.Variables.Select(v => v.Identifier.Text));
    private static string Params(BaseParameterListSyntax p) => string.Join(",", p.Parameters.Select(x =>
        string.Join(" ", x.Modifiers.Select(t => t.Text).Append(x.Type is null ? "" : Squash(x.Type))).Trim()));
    private static string Squash(SyntaxNode n) => Regex.Replace(n.ToString(), @"\s+", "");

    /// <summary>LF line endings, trailing spaces kept, blank lines dropped at both ends.</summary>
    private static string Normalise(string text)
    {
        string[] lines = text.Replace("\r\n", "\n").Split('\n');
        int first = 0, last = lines.Length - 1;
        while (first <= last && lines[first].Trim().Length == 0) first++;
        while (last >= first && lines[last].Trim().Length == 0) last--;
        return first > last ? "" : string.Join("\n", lines[first..(last + 1)]);
    }

    private static string Hash(string s) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s))).ToLowerInvariant();

    // ---------------------------------------------------------------- map

    private static int Map(string path)
    {
        foreach (Unit u in UnitsOf(path.Replace('\\', '/'), File.ReadAllText(path, Encoding.UTF8)))
        {
            if (u.Container == "(loose)")
                Console.WriteLine($"      -       -  {u.Container} {u.Key}");
            else
                Console.WriteLine($"{u.FirstLine,6} {u.LastLine,6} {u.LastLine - u.FirstLine + 1,5}  {u.Container}|{u.Key}{(u.Initialised ? "  [init]" : "")}");
        }
        return 0;
    }

    // ---------------------------------------------------------------- prove

    private static int Prove(string[] args)
    {
        string before = "HEAD", after = "(disk)";
        for (int i = 0; i + 1 < args.Length; i += 2)
        {
            if (args[i] == "--before") before = args[i + 1];
            else if (args[i] == "--after") after = args[i + 1];
            else return Usage();
        }

        Dictionary<string, string> beforeFiles = FilesAt(before);
        Dictionary<string, string> afterFiles = after == "(disk)" ? FilesOnDisk() : FilesAt(after);
        List<Unit> b = beforeFiles.SelectMany(f => UnitsOf(f.Key, f.Value)).ToList();
        List<Unit> a = afterFiles.SelectMany(f => UnitsOf(f.Key, f.Value)).ToList();
        var red = new List<string>();

        Console.WriteLine($"before: {before} — {beforeFiles.Count} files, {Lines(beforeFiles)} lines, {Describe(b)}");
        Console.WriteLine($"after:  {after} — {afterFiles.Count} files, {Lines(afterFiles)} lines, {Describe(a)}");

        // 1. Members and whole types: every key once on each side, the same keys, each the same code and the same text.
        Dictionary<string, Unit> bk = Keyed(b, "before", red);
        Dictionary<string, Unit> ak = Keyed(a, "after", red);
        foreach (string k in bk.Keys.Except(ak.Keys).Order(StringComparer.Ordinal))
            red.Add($"missing after: {k} (was {bk[k].File}:{bk[k].FirstLine})");
        foreach (string k in ak.Keys.Except(bk.Keys).Order(StringComparer.Ordinal))
            red.Add($"new after: {k} ({ak[k].File}:{ak[k].FirstLine})");
        int moved = 0, stayed = 0;
        var flows = new SortedDictionary<string, (int Units, int Lines)>(StringComparer.Ordinal);
        foreach (string k in bk.Keys.Intersect(ak.Keys).Order(StringComparer.Ordinal))
        {
            Unit x = bk[k], y = ak[k];
            if (x.Code != y.Code) red.Add($"code changed: {k} ({x.File}:{x.FirstLine} → {y.File}:{y.FirstLine})");
            else if (x.Full != y.Full) red.Add($"comments or layout changed: {k} ({x.File}:{x.FirstLine} → {y.File}:{y.FirstLine})");
            if (x.File == y.File) { stayed++; continue; }
            moved++;
            string flow = $"{Short(x.File)} → {Short(y.File)}";
            flows.TryGetValue(flow, out (int Units, int Lines) f);
            flows[flow] = (f.Units + 1, f.Lines + y.LastLine - y.FirstLine + 1);
        }

        // 2. Comments no member owns: the same ones, as many of each, wherever they now sit.
        List<string> bl = b.Where(u => u.Container == "(loose)").Select(u => u.Full).Order(StringComparer.Ordinal).ToList();
        List<string> al = a.Where(u => u.Container == "(loose)").Select(u => u.Full).Order(StringComparer.Ordinal).ToList();
        if (!bl.SequenceEqual(al))
            red.Add($"loose comments differ: {bl.Count} before, {al.Count} after, {bl.Except(al).Count()} gone, {al.Except(bl).Count()} new");

        // 3. Initialisers: none changes file, and in each file they run in the order they ran.
        List<Unit> inits = b.Where(u => u.Initialised).ToList();
        foreach (Unit x in inits)
        {
            string k = $"{x.Container}|{x.Key}";
            if (ak.TryGetValue(k, out Unit? y) && y.File != x.File)
                red.Add($"initialiser moved file: {k} ({x.File} → {y.File})");
        }
        foreach (IGrouping<string, Unit> file in inits.GroupBy(u => u.File))
        {
            string[] was = file.OrderBy(u => u.Order).Select(u => $"{u.Container}|{u.Key}").ToArray();
            string[] now = a.Where(u => u.Initialised && u.File == file.Key).OrderBy(u => u.Order)
                .Select(u => $"{u.Container}|{u.Key}").ToArray();
            if (!was.SequenceEqual(now)) red.Add($"initialiser order changed in {file.Key}");
        }

        Console.WriteLine($"members and types: {bk.Count} before, {ak.Count} after; {stayed} stayed in their file, {moved} moved");
        foreach ((string flow, (int units, int lines)) in flows)
            Console.WriteLine($"  {flow}: {units} members, {lines} lines");
        Console.WriteLine($"loose comments: {bl.Count} before, {al.Count} after");
        Console.WriteLine($"initialisers: {inits.Count}, each in its own file, in its own order: {(red.Any(r => r.StartsWith("initialiser", StringComparison.Ordinal)) ? "NO" : "yes")}");
        Console.WriteLine($"fingerprint before: {Fingerprint(b)}");
        Console.WriteLine($"fingerprint after:  {Fingerprint(a)}");

        if (red.Count == 0)
        {
            Console.WriteLine("PROVEN — the same members, each the same code and the same comments; only their file changed.");
            return 0;
        }
        foreach (string r in red.Take(60)) Console.WriteLine($"  ✗ {r}");
        if (red.Count > 60) Console.WriteLine($"  … and {red.Count - 60} more");
        Console.WriteLine($"RED — {red.Count} difference(s).");
        return 1;
    }

    private static Dictionary<string, Unit> Keyed(List<Unit> units, string side, List<string> red)
    {
        var keyed = new Dictionary<string, Unit>(StringComparer.Ordinal);
        foreach (Unit u in units.Where(u => u.Container != "(loose)"))
        {
            string k = $"{u.Container}|{u.Key}";
            if (!keyed.TryAdd(k, u)) red.Add($"twice {side}: {k} ({keyed[k].File}:{keyed[k].FirstLine} and {u.File}:{u.FirstLine})");
        }
        return keyed;
    }

    /// <summary>One hash over every unit's key, code and text — not its file or its place — so a pure move leaves it as it was.</summary>
    private static string Fingerprint(List<Unit> units) => Hash(string.Join("\n", units
        .Select(u => $"{u.Container}|{u.Key}|{Hash(u.Code)}|{Hash(u.Full)}")
        .Order(StringComparer.Ordinal)))[..16];

    private static string Describe(List<Unit> units) =>
        $"{units.Count(u => u.Container == "SimWorld")} SimWorld members, " +
        $"{units.Count(u => u.Container == "BehaviorSystem")} BehaviorSystem members, " +
        $"{units.Count(u => u.Container == "(file)")} types beside them";

    private static int Lines(Dictionary<string, string> files) => files.Values.Sum(t => t.Count(c => c == '\n'));
    private static string Short(string path) => path[(path.LastIndexOf('/') + 1)..];

    // ---------------------------------------------------------------- move

    /// <summary>Cuts the named members out of <paramref name="from"/>, whole — comments, blank lines and all — and puts them,
    /// in the order they stood, at the foot of <paramref name="to"/>'s class (made, with <paramref name="from"/>'s usings, if
    /// it is not there). Nothing is retyped: every character moved is a character that was there.</summary>
    private static int Move(string from, string to, string keysFile)
    {
        string text = File.ReadAllText(from, Encoding.UTF8);
        bool bom = File.ReadAllBytes(from).AsSpan().StartsWith(new byte[] { 0xEF, 0xBB, 0xBF });
        string nl = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        CompilationUnitSyntax root = Parse(from, text);
        HashSet<string> wanted = File.ReadAllLines(keysFile).Select(l => l.Trim())
            .Where(l => l.Length > 0 && !l.StartsWith('#')).ToHashSet(StringComparer.Ordinal);

        var picked = new List<MemberDeclarationSyntax>();
        TypeDeclarationSyntax? owner = null;
        foreach (MemberDeclarationSyntax top in TopLevel(root))
        {
            if (!IsSplit(top, out TypeDeclarationSyntax type)) continue;
            foreach (MemberDeclarationSyntax m in type.Members)
            {
                if (!wanted.Remove($"{type.Identifier.Text}|{KeyOf(m)}")) continue;
                if (owner is not null && owner != type) throw new InvalidOperationException("the keys name members of two classes");
                owner = type;
                picked.Add(m);
            }
        }
        if (wanted.Count > 0) throw new InvalidOperationException($"not found in {from}: {string.Join("; ", wanted)}");
        if (owner is null) throw new InvalidOperationException("no keys");

        string chunk = string.Concat(picked.Select(m => m.ToFullString()));
        string kept = text;
        foreach (MemberDeclarationSyntax m in picked.OrderByDescending(m => m.FullSpan.Start))
            kept = kept.Remove(m.FullSpan.Start, m.FullSpan.Length);

        string written;
        if (File.Exists(to))
        {
            string target = File.ReadAllText(to, Encoding.UTF8);
            TypeDeclarationSyntax into = TopLevel(Parse(to, target)).OfType<TypeDeclarationSyntax>()
                .Last(t => t.Identifier.Text == owner.Identifier.Text);
            written = target.Insert(into.CloseBraceToken.FullSpan.Start, chunk);
        }
        else
        {
            var head = new StringBuilder();
            foreach (UsingDirectiveSyntax u in root.Usings) head.Append(u.ToString()).Append(nl);
            string ns = root.Members.OfType<FileScopedNamespaceDeclarationSyntax>().Single().Name.ToString();
            head.Append(nl).Append($"namespace {ns};").Append(nl).Append(nl);
            head.Append($"{owner.Modifiers.ToString().Trim()} {owner.Keyword.Text} {owner.Identifier.Text}").Append(nl);
            head.Append('{').Append(nl);
            string body = chunk;
            while (body.StartsWith(nl, StringComparison.Ordinal)) body = body[nl.Length..];
            written = head + body + "}" + nl;
        }

        var encoding = new UTF8Encoding(bom);
        File.WriteAllText(to, written, encoding);
        File.WriteAllText(from, kept, encoding);
        Console.WriteLine($"moved {picked.Count} members from {from} to {to}");
        return 0;
    }

    // ---------------------------------------------------------------- usings

    /// <summary>Deletes each using line a build reported as IDE0005 (an unnecessary using) — the new files start with all of
    /// their source's usings, and the build says which they do not need.</summary>
    private static int DropUsings(string buildLog)
    {
        var hits = File.ReadAllLines(buildLog)
            .Select(l => Regex.Match(l, @"^\s*(?<file>[^(]+\.cs)\((?<line>\d+),\d+\): error IDE0005"))
            .Where(m => m.Success)
            .Select(m => (File: Path.GetFullPath(m.Groups["file"].Value.Trim()), Line: int.Parse(m.Groups["line"].Value)))
            .Distinct()
            .GroupBy(h => h.File);
        foreach (var file in hits)
        {
            string text = File.ReadAllText(file.Key, Encoding.UTF8);
            bool bom = File.ReadAllBytes(file.Key).AsSpan().StartsWith(new byte[] { 0xEF, 0xBB, 0xBF });
            string nl = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
            var lines = text.Split(nl).ToList();
            foreach (int line in file.Select(h => h.Line).OrderDescending())
            {
                if (!lines[line - 1].StartsWith("using ", StringComparison.Ordinal))
                    throw new InvalidOperationException($"{file.Key}:{line} is not a using: {lines[line - 1]}");
                lines.RemoveAt(line - 1);
            }
            File.WriteAllText(file.Key, string.Join(nl, lines), new UTF8Encoding(bom));
            Console.WriteLine($"{file.Key}: {file.Count()} using(s) dropped");
        }
        return 0;
    }
}
