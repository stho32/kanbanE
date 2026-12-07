using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

[TestFixture]
public sealed partial class LeseformregelnTests
{
    private static readonly (string Projekt, string Datei, string Grund)[] Ausnahmen =
    [
        ("KanbanE.BL", Path.Combine("Boards", "Ansicht", "Kartencursor.cs"), "dekodierter Cursor, kein Zahlparameter"),
        ("KanbanE.BL", Path.Combine("Benutzer", "Passwort.cs"), "Rundenzahl eines gespeicherten Hashes"),
        ("KanbanE.BL", Path.Combine("Konfiguration", "KonfigurationLeser.cs"), "Port aus der Konfiguration"),
        ("KanbanE.Web", Path.Combine("Strom", "EreignisstromEndpunkt.cs"), "board der langlebigen Stromverbindung"),
        ("KanbanE.Web", Path.Combine("Aufgaben", "Kommentarabfrageleser.cs"), "eigene Kommentarseitenform bis I0219"),
        ("KanbanE.Web", Path.Combine("Aufgaben", "Teilaufgabenanfrageleser.cs"), "version am schreibenden DELETE-Weg")
    ];

    [Test]
    public void R12_Abfrageparameter_verwenden_keine_eigene_Leseform()
    {
        var quelle = Quelltext.Finde();
        var funde = new List<string>();
        foreach (var projekt in new[] { "KanbanE.BL", "KanbanE.Web" })
        {
            var ausgenommen = Ausnahmen.Where(ausnahme => ausnahme.Projekt == projekt).Select(ausnahme => ausnahme.Datei).ToHashSet();
            foreach (var fund in quelle.Fundstellen(projekt, Leseformmuster()))
            {
                var liegtImTopic = fund.Datei.StartsWith("Abfragen" + Path.DirectorySeparatorChar, StringComparison.Ordinal);
                var gesondertBegruendet = ausgenommen.Contains(fund.Datei);
                if (!liegtImTopic && !gesondertBegruendet && IstEigeneLeseform(fund.Text))
                {
                    funde.Add($"{projekt}/{fund.Datei}:{fund.Zeile}: {fund.Text}");
                }
            }
        }

        Assert.That(funde, Is.Empty, "Mehrfachwerte über Abfragewert.Aus erfassen, Zahlen über Ziffernspanne lesen.");
    }

    [Test]
    public void R12_die_Lesewege_kuerzen_und_pruefen_Suchtext_nicht_selbst()
    {
        var quelle = Quelltext.Finde();
        string[] lesethemen = ["Personen", "Benutzerverwaltung", Path.Combine("Boards", "Ansicht")];
        var funde = quelle.Fundstellen("KanbanE.BL", Suchtextpruefung())
            .Where(fund => lesethemen.Any(thema => fund.Datei.StartsWith(thema + Path.DirectorySeparatorChar, StringComparison.Ordinal)))
            .Select(fund => $"{fund.Datei}:{fund.Zeile}: {fund.Text}");

        Assert.That(funde, Is.Empty, "Suchtext.Lies ist die einzige Zeichen- und Randprüfung der Lesewege.");
    }

    [Test]
    public void R12_der_Browser_hat_eine_Adressregel_fuer_Seite_und_Suchtext()
    {
        var quelle = Quelltext.Finde();
        var wurzel = Path.Combine(quelle.Wurzel.FullName, "KanbanE.Web", "wwwroot");
        var adressregel = Adressregelmuster();
        var funde = new List<string>();
        foreach (var datei in Directory.EnumerateFiles(wurzel, "*.js"))
        {
            var name = Path.GetFileName(datei);
            // Schreibprüfungen für Herkunft und Teilaufgaben sind keine Adressleser.
            if (name is "maske-bausteine.js" or "aufgabe-herkunft.js" or "aufgabe-teilaufgaben.js")
            {
                continue;
            }

            var zeilen = File.ReadAllLines(datei);
            for (var index = 0; index < zeilen.Length; index++)
            {
                if (adressregel.IsMatch(zeilen[index]))
                {
                    funde.Add($"{name}:{index + 1}: {zeilen[index].Trim()}");
                }
            }
        }

        Assert.That(funde, Is.Empty, "Adresswerte nur über maske-bausteine.js prüfen.");
    }

    [TestCase("var ok = int.TryParse(limit.Text, NumberStyles.None, CultureInfo.InvariantCulture, out _);", true)]
    [TestCase("public record Lesewert(string? Text, bool KommtMehrfach);", true)]
    [TestCase("var seite = kontext.Request.Query[\"seite\"].ToString();", true)]
    [TestCase("var text = werte.ToString(); // StringValues", true)]
    [TestCase("var a = Abfragewert.Aus(abfrage[\"q\"]); var b = abfrage[\"seite\"];", true)]
    [TestCase("var seite = Abfragewert.Aus(kontext.Request.Query[\"seite\"]);", false)]
    [TestCase("if (wert.KommtMehrfach)", false)]
    public void R12_erkennt_eigene_Leseform_aber_keine_Delegation(string zeile, bool istVerstoss)
    {
        Assert.That(IstEigeneLeseform(zeile), Is.EqualTo(istVerstoss));
    }

    [TestCase("var text = q.Text.Trim();", true)]
    [TestCase("var ok = q.Text.All(c => !char.IsControl(c));", true)]
    [TestCase("var suche = Suchtext.Lies(q, 64);", false)]
    public void R12_erkennt_eigene_Rand_und_Zeichenpruefung(string zeile, bool istVerstoss)
    {
        Assert.That(Suchtextpruefung().IsMatch(zeile), Is.EqualTo(istVerstoss));
    }

    private static bool IstEigeneLeseform(string zeile)
    {
        var ohneDelegation = Einzelwertlesen().Replace(zeile, "");
        return Leseformmuster().IsMatch(ohneDelegation);
    }

    [GeneratedRegex(@"Abfragewert\s*\.\s*Aus\s*\(\s*(?:\w+\s*\.\s*Request\s*\.\s*Query|abfrage)\s*\[[^\]]+\]\s*\)")]
    private static partial Regex Einzelwertlesen();

    [GeneratedRegex("""
        \bTryParse\s*\([^\r\n]*\bNumberStyles\s*\.\s*(?:None|Integer)\b
        | \b(?:record|class|struct)\b[^\r\n]*\bKommtMehrfach\b
        | \bbool\s+KommtMehrfach\s*\{
        | \b(?:Request\s*\.\s*Query|abfrage)\s*\[
        | \b(?:werte|StringValues)\s*\.\s*ToString\s*\(\s*\)
        """, RegexOptions.IgnorePatternWhitespace | RegexOptions.CultureInvariant)]
    private static partial Regex Leseformmuster();

    [GeneratedRegex(@"(?:\b(?:char|Char|Rune)\s*\.\s*IsControl\b|\.\s*Trim(?:Start|End)?\s*\()")]
    private static partial Regex Suchtextpruefung();

    [GeneratedRegex(@"(?:/\^\[1-9\]|\\p\{Cc\})")]
    private static partial Regex Adressregelmuster();
}
