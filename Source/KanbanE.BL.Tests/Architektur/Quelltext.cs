using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

internal sealed class Quelltext
{
    private const string Typgruppe = "typ";
    private const string Namensraumblock = "namensraum";
    private const string Codeblock = "block";

    private static readonly Regex UsingDirektiveAufTyp = new(
        @"^\s*(?:global\s+)?using\s+(?:static\s+|\w+\s*=\s*)(?:\w+\.)*(?<typ>\w+)\s*;", RegexOptions.Multiline);

    private static readonly Regex DeklarationOderKlammer = new(
        @"(?<namensraum>\bnamespace\s+[\w.]+\s*\{)|\b(?:record\s+(?:struct|class)|class|record|interface|enum|struct)\s+(?<typ>\w+)|(?<block>\{)|\}");

    private Quelltext(DirectoryInfo wurzel)
    {
        Wurzel = wurzel;
    }

    public DirectoryInfo Wurzel { get; }

    public static Quelltext Finde([CallerFilePath] string dieseDatei = "")
    {
        var verzeichnis = FindeWurzel(new DirectoryInfo(AppContext.BaseDirectory))
            ?? FindeWurzel(new FileInfo(dieseDatei).Directory);
        if (verzeichnis is null)
        {
            throw new InvalidOperationException("Source/kanbanE.sln wurde weder oberhalb von AppContext.BaseDirectory noch dieser Quelldatei gefunden.");
        }

        return new Quelltext(verzeichnis);
    }

    private static DirectoryInfo? FindeWurzel(DirectoryInfo? verzeichnis)
    {
        while (verzeichnis is not null && !File.Exists(Path.Combine(verzeichnis.FullName, "kanbanE.sln")))
        {
            verzeichnis = verzeichnis.Parent;
        }

        return verzeichnis;
    }

    public IReadOnlyList<string> ProjekteDerSolution()
    {
        var text = File.ReadAllText(Path.Combine(Wurzel.FullName, "kanbanE.sln"));
        return Regex.Matches(text, "^Project\\(\"[^\"]+\"\\) = \"([^\"]+)\"", RegexOptions.Multiline)
            .Select(treffer => treffer.Groups[1].Value)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();
    }

    public IReadOnlyList<string> Projektverweise(string projekt)
    {
        var text = File.ReadAllText(Projektdatei(projekt));
        return Regex.Matches(text, "<ProjectReference\\s+Include=\"([^\"]+)\"([^>]*)>")
            .Where(treffer => !treffer.Groups[2].Value.Contains("ReferenceOutputAssembly=\"false\"", StringComparison.Ordinal))
            .Select(treffer => Path.GetFileNameWithoutExtension(treffer.Groups[1].Value))
            .ToList();
    }

    public IReadOnlyList<string> Paketverweise(string projekt)
    {
        var text = File.ReadAllText(Projektdatei(projekt));
        return Regex.Matches(text, "<PackageReference\\s+Include=\"([^\"]+)\"")
            .Select(treffer => treffer.Groups[1].Value)
            .ToList();
    }

    public static Quelltext Aus(DirectoryInfo wurzel)
    {
        return new Quelltext(wurzel);
    }

    public IReadOnlyList<string> ObersteOrdner(string projekt)
    {
        return Directory.GetDirectories(Path.Combine(Wurzel.FullName, projekt))
            .Where(ordner => Path.GetFileName(ordner) is not ("bin" or "obj"))
            .Where(ordner => Directory.EnumerateFiles(ordner, "*.cs", SearchOption.AllDirectories).Any())
            .Select(pfad => Path.GetFileName(pfad))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();
    }

    public IReadOnlyDictionary<string, IReadOnlySet<string>> Topicverweise(string projekt)
    {
        var wurzel = Path.Combine(Wurzel.FullName, projekt);
        return Verweise(wurzel, ObersteOrdner(projekt));
    }

    public IEnumerable<string> DateienMitTopicverweisen(string projekt, string topic)
    {
        var projektordner = Path.Combine(Wurzel.FullName, projekt);
        var topicordner = Path.Combine(projektordner, topic);
        var ziele = Topicverweise(projekt)[topic];
        var typenJeZiel = ziele.ToDictionary(ziel => ziel, ziel => TypnamenIn(Path.Combine(projektordner, ziel)));
        foreach (var datei in Directory.EnumerateFiles(topicordner, "*.cs", SearchOption.AllDirectories))
        {
            var woerter = WoerterOhneMemberzugriff([File.ReadAllText(datei)]);
            foreach (var (ziel, typen) in typenJeZiel)
            {
                var verweise = typen.Intersect(woerter).Order(StringComparer.Ordinal).ToArray();
                if (verweise.Length > 0)
                {
                    yield return $"{Path.GetRelativePath(projektordner, datei)} → {ziel}: {string.Join(", ", verweise)}";
                }
            }
        }
    }

    // Die Komponenten eines Topics sind seine Unterordner mit Quelltext; Dateien direkt im Topic-Ordner gehören keiner Komponente.
    public IReadOnlyDictionary<string, IReadOnlySet<string>> Komponentenverweise(string projekt, string topic)
    {
        var topicOrdner = Path.Combine(Wurzel.FullName, projekt, topic);
        var komponenten = Directory.GetDirectories(topicOrdner)
            .Where(ordner => Directory.EnumerateFiles(ordner, "*.cs", SearchOption.AllDirectories).Any())
            .Select(pfad => Path.GetFileName(pfad))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();
        return Verweise(topicOrdner, komponenten);
    }

    private static IReadOnlyDictionary<string, IReadOnlySet<string>> Verweise(string wurzel, IReadOnlyList<string> ordner)
    {
        var typenJeOrdner = ordner.ToDictionary(name => name, name => TypnamenIn(Path.Combine(wurzel, name)));
        var verweise = new Dictionary<string, IReadOnlySet<string>>();
        foreach (var (name, _) in typenJeOrdner)
        {
            var quelltexte = QuelltexteIn(Path.Combine(wurzel, name)).ToList();
            var woerter = WoerterOhneMemberzugriff(quelltexte);
            verweise[name] = typenJeOrdner
                .Where(anderer => anderer.Key != name && anderer.Value.Overlaps(woerter))
                .Select(anderer => anderer.Key)
                .ToHashSet();
        }

        return verweise;
    }

    private static HashSet<string> TypnamenIn(string topicOrdner)
    {
        return QuelltexteIn(topicOrdner)
            .SelectMany(TypenAufObersterEbene)
            .ToHashSet();
    }

    // Ein geschachtelter Typ ist von außen nur über den Namen seines äußeren Typs erreichbar; gleich benannte Fälle zweier Ergebnisse sind darum kein Verweis (ADR-0054).
    internal static IReadOnlySet<string> TypenAufObersterEbene(string quelltext)
    {
        var code = Quelltextlexer.OhneKommentareUndLiterale(quelltext);
        var typen = new HashSet<string>();
        var offeneBloecke = new Stack<string>();
        foreach (Match treffer in DeklarationOderKlammer.Matches(code))
        {
            var typ = treffer.Groups[Typgruppe];
            if (!typ.Success)
            {
                FuehreOffeneBloeckeNach(offeneBloecke, treffer);
                continue;
            }

            var liegtAufObersterEbene = !offeneBloecke.Contains(Codeblock);
            if (liegtAufObersterEbene)
            {
                typen.Add(typ.Value);
            }
        }

        return typen;
    }

    // Summe der öffnenden minus schließenden Klammern außerhalb von Kommentaren und Literalen; 0 heißt: der Lexer hat die Datei bis zum Ende ausgewogen gelesen.
    internal static int Klammerstand(string quelltext)
    {
        return Quelltextlexer.OhneKommentareUndLiterale(quelltext).Sum(Quelltextlexer.Klammerwirkung);
    }

    private static void FuehreOffeneBloeckeNach(Stack<string> offeneBloecke, Match klammer)
    {
        if (klammer.Groups[Namensraumblock].Success)
        {
            offeneBloecke.Push(Namensraumblock);
            return;
        }

        if (klammer.Groups[Codeblock].Success)
        {
            offeneBloecke.Push(Codeblock);
            return;
        }

        var schliesstOffenenBlock = offeneBloecke.Count > 0;
        if (schliesstOffenenBlock)
        {
            offeneBloecke.Pop();
        }
    }

    private static HashSet<string> WoerterOhneMemberzugriff(IReadOnlyList<string> quelltexte)
    {
        var woerter = quelltexte
            .Select(text => Regex.Replace(text, "\"(?:[^\"\\\\]|\\\\.)*\"|//[^\n]*|\\benum\\s+\\w+\\s*\\{[^}]*\\}", " "))
            .SelectMany(text => Regex.Matches(text, @"(?<![\w.])[A-Za-z_]\w*").Select(treffer => treffer.Value))
            .ToHashSet();
        var typenAusUsingDirektiven = quelltexte.SelectMany(TypnamenAusUsingDirektiven);
        woerter.UnionWith(typenAusUsingDirektiven);
        return woerter;
    }

    // „using static T.A.AErgebnis;“ und „using Ergebnis = T.A.AErgebnis;“ nennen den Typ nur qualifiziert; ohne diese Lesart bliebe der Verweis unsichtbar (R00074 P2).
    private static IEnumerable<string> TypnamenAusUsingDirektiven(string quelltext)
    {
        return UsingDirektiveAufTyp.Matches(quelltext).Select(treffer => treffer.Groups[Typgruppe].Value);
    }

    private static IEnumerable<string> QuelltexteIn(string ordner)
    {
        return Directory.GetFiles(ordner, "*.cs", SearchOption.AllDirectories).Select(File.ReadAllText);
    }

    public IReadOnlyList<string> DateienMitText(string projekt, string text)
    {
        return QuelldateienMit(projekt, inhalt => inhalt.Contains(text, StringComparison.Ordinal));
    }

    public IReadOnlyList<string> QuelldateienMit(string projekt, Func<string, bool> enthaelt)
    {
        var projektordner = Path.Combine(Wurzel.FullName, projekt);
        return Directory.GetFiles(projektordner, "*.cs", SearchOption.AllDirectories)
            .Where(pfad => !pfad.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(pfad => enthaelt(File.ReadAllText(pfad)))
            .Select(pfad => Path.GetRelativePath(projektordner, pfad))
            .OrderBy(pfad => pfad, StringComparer.Ordinal)
            .ToList();
    }

    public IReadOnlyList<Fundstelle> Fundstellen(string projekt, Regex muster)
    {
        var funde = new List<Fundstelle>();
        foreach (var datei in QuelldateienMit(projekt, muster.IsMatch))
        {
            var zeilen = File.ReadAllLines(Path.Combine(Wurzel.FullName, projekt, datei));
            for (var index = 0; index < zeilen.Length; index++)
            {
                var istFund = muster.IsMatch(zeilen[index]);
                if (istFund)
                {
                    funde.Add(new Fundstelle(datei, index + 1, zeilen[index].Trim()));
                }
            }
        }

        return funde;
    }

    private string Projektdatei(string projekt)
    {
        return Path.Combine(Wurzel.FullName, projekt, projekt + ".csproj");
    }
}

internal sealed record Fundstelle(string Datei, int Zeile, string Text);
