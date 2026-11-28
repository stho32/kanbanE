using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

internal sealed class Quelltext
{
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

    public IReadOnlyList<string> ObersteOrdner(string projekt)
    {
        return Directory.GetDirectories(Path.Combine(Wurzel.FullName, projekt))
            .Select(pfad => Path.GetFileName(pfad))
            .Where(name => name is not ("bin" or "obj"))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();
    }

    public IReadOnlyList<string> DateienMitText(string projekt, string text)
    {
        var projektordner = Path.Combine(Wurzel.FullName, projekt);
        return Directory.GetFiles(projektordner, "*.cs", SearchOption.AllDirectories)
            .Where(pfad => !pfad.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(pfad => File.ReadAllText(pfad).Contains(text, StringComparison.Ordinal))
            .Select(pfad => Path.GetRelativePath(projektordner, pfad))
            .OrderBy(pfad => pfad, StringComparer.Ordinal)
            .ToList();
    }

    private string Projektdatei(string projekt)
    {
        return Path.Combine(Wurzel.FullName, projekt, projekt + ".csproj");
    }
}
