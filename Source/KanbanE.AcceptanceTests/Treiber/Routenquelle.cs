using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace KanbanE.AcceptanceTests.Treiber;

// Die Pflichtliste der Wanderung (I0255, Nacharbeit): jede Route, die ein Modul der Oberfläche beansprucht, steht im Quelltext — als `routenmuster` einer Boardseite, als
// Konstante `route`/`alteRoute` oder als Zeichenkette in `istRoute()`. Eine neue Seite steht damit ohne Zutun der Probe auf der Liste, und der Abtasttest wandert auch dorthin.
internal static partial class Routenquelle
{
    public const string Platzhalter = "{slug}";

    public static IReadOnlyList<string> AlleRouten()
    {
        var wurzel = Oberflaechenwurzel();
        var routen = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var pfad in Directory.EnumerateFiles(wurzel, "*.js", SearchOption.AllDirectories))
        {
            routen.UnionWith(RoutenAus(File.ReadAllText(pfad)));
        }

        return routen.ToList();
    }

    private static string Oberflaechenwurzel([CallerFilePath] string quelldatei = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(quelldatei)!, "../../KanbanE.Web/wwwroot"));

    public static IReadOnlyList<string> RoutenAus(string quelltext)
    {
        var routen = new List<string>();
        routen.AddRange(Boardmuster().Matches(quelltext).Select(treffer => $"#/board/{Platzhalter}/{treffer.Groups[1].Value}"));
        routen.AddRange(Konstanten().Matches(quelltext).Select(treffer => treffer.Groups[1].Value));
        var istRoute = IstRoute().Match(quelltext);
        if (istRoute.Success)
        {
            routen.AddRange(Literale().Matches(istRoute.Groups[1].Value).Select(treffer => treffer.Groups[1].Value));
        }

        return routen;
    }

    [GeneratedRegex(@"routenmuster\s*=\s*/\^#\\/board\\/\(\[\^/\]\+\)\\/([a-z-]+)\$/")]
    private static partial Regex Boardmuster();

    [GeneratedRegex(@"const\s+\w*[rR]oute\w*\s*=\s*""(#/[a-z0-9/-]+)""")]
    private static partial Regex Konstanten();

    [GeneratedRegex(@"function istRoute\(\)\s*\{(.*?)\n  \}", RegexOptions.Singleline)]
    private static partial Regex IstRoute();

    [GeneratedRegex(@"""(#/[a-z0-9/-]+)""")]
    private static partial Regex Literale();
}
