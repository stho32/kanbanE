using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

// Die Sperrfolge der Spalten (ADR-0078 Entscheidung 5, revidiert; Matrix I0075 D5): Board → Spalte → Platz, die Boardzeile schreibt kein Spaltenschreiber.
// Textprüfungen über die Quelltexte; die Wettlaufprobe in den Integrationstests ist ihr Gegenstück zur Laufzeit.
[TestFixture]
public sealed partial class SpaltenSperrenTests
{
    private static readonly string Platzierung = Path.Combine("Boards", "Platzierung");
    private readonly Quelltext _quelle = Quelltext.Finde();

    // Jeder Weg, der eine Karte in eine Spalte legt, liest die Zielspalte vorher mit HOLDLOCK (Lesesperre bis zum Ende der Transaktion);
    // Positivkontrolle: die heutigen Schreiber — ein neuer Schreiber muss hier bewusst eingetragen werden.
    [Test]
    public void Jeder_Schreiber_eines_Platzes_liest_die_Zielspalte_vorher_mit_HOLDLOCK()
    {
        var repository = Lies(Path.Combine(Platzierung, "PlatzRepository.cs"));
        foreach (var lesung in new[] { "LiesZielspalte", "LiesGewaehlteSpalte", "LiesErsteSpalte" })
        {
            var anweisung = Anweisung(repository, lesung);
            Assert.That(SpaltenzeileMitHinweis(anweisung), Does.Contain("HOLDLOCK"), $"{lesung} liest dbo.Spalte mit HOLDLOCK");
        }

        var anleger = _quelle.QuelldateienMit("KanbanE.BL", text => text.Contains(".LegeAnAsync(", StringComparison.Ordinal) && text.Contains("Anlageort", StringComparison.Ordinal));
        Assert.That(anleger, Is.EqualTo(new[] { Path.Combine("Aufgaben", "AufgabeAnlegen.cs"), Path.Combine("Aufgaben", "Ausgliedern", "TeilaufgabeAusgliedern.cs") }),
            "Positivkontrolle: Anlegen und Ausgliedern (auch „als neue Aufgabe“) legen Karten an");
        foreach (var datei in anleger)
        {
            Assert.That(Lies(datei), Does.Contain("LiesAnlageortAsync("), $"{datei} liest den Anlageort, bevor es anlegt");
        }

        var bewegen = Lies(Path.Combine("Boards", "Bewegen", "KarteBewegen.cs"));
        Assert.That(bewegen.IndexOf("LiesZielspalteAsync(", StringComparison.Ordinal), Is.GreaterThan(0).And.LessThan(bewegen.IndexOf("AnAsync(", StringComparison.Ordinal)),
            "das Bewegen liest die Zielspalte vor dem Verlegen");
    }

    // Das Entfernen sperrt die Spaltenzeile exklusiv, bevor es zählt: X verträgt die Lesesperre der Schreiber nicht — UPDLOCK täte es.
    [Test]
    public void Das_Entfernen_sperrt_die_Spaltenzeile_mit_XLOCK_vor_der_Zaehlung()
    {
        var repository = Lies(Path.Combine("Boards", "Spalten", "SpaltenRepository.cs"));
        var hinweise = SpaltenzeileMitHinweis(Anweisung(repository, "SperreSpalteZumEntfernen"));
        Assert.That(hinweise, Does.Contain("XLOCK").And.Contain("HOLDLOCK").And.Contain("ROWLOCK"));
        Assert.That(hinweise, Does.Not.Contain("UPDLOCK"), "U verträgt die Lesesperre der Schreiber von Karten");

        var entfernen = Lies(Path.Combine("Boards", "Spalten", "SpalteEntfernen.cs"));
        var sperre = entfernen.IndexOf("SperreZumEntfernenAsync(", StringComparison.Ordinal);
        var zaehlung = entfernen.IndexOf("PruefeVerweiseAsync(tx", StringComparison.Ordinal);
        var markierung = entfernen.IndexOf("MarkiereEntferntAsync(", StringComparison.Ordinal);
        Assert.That(sperre, Is.GreaterThan(0).And.LessThan(zaehlung));
        Assert.That(zaehlung, Is.LessThan(markierung));

        var verweise = Lies(Path.Combine("Boards", "Spalten", "Spaltenverweise.cs"));
        Assert.That(verweise, Does.Contain("dbo.Platz WITH (READCOMMITTEDLOCK)"), "die Zählung sieht einen offenen Platz auch unter READ_COMMITTED_SNAPSHOT");
    }

    [Test]
    public void Kein_Spaltenschreiber_schreibt_die_Boardzeile_und_die_Boardzeile_wird_zuerst_gesperrt()
    {
        var dateien = _quelle.QuelldateienMit("KanbanE.BL", _ => true).Where(pfad => pfad.StartsWith(Path.Combine("Boards", "Spalten") + Path.DirectorySeparatorChar, StringComparison.Ordinal)).ToList();
        Assert.That(dateien, Does.Contain(Path.Combine("Boards", "Spalten", "SpaltenRepository.cs")), "Positivkontrolle");
        foreach (var datei in dateien)
        {
            Assert.That(Lies(datei), Does.Not.Match(@"(?i)\b(?:UPDATE|INSERT\s+INTO|DELETE\s+FROM)\s+dbo\.Board\b"), $"{datei} schreibt dbo.Board nicht");
        }

        // Seit ADR-0082 liegt die Sperre der Boardzeile im gemeinsamen Boardeinstellungszugang; der Spaltenzugang geht nur noch durch ihn.
        var zugang = Lies(Path.Combine("Boards", "Spalten", "Spaltenzugang.cs"));
        Assert.That(zugang, Does.Contain("_zugang.UnterSperreAsync("), "der Spaltenzugang geht durch den gemeinsamen Zugang");
        var baustein = Lies(Path.Combine("Boards", "Einstellungen", "Boardeinstellungszugang.cs"));
        Assert.That(baustein.IndexOf("SperreBoardAsync(tx", StringComparison.Ordinal), Is.GreaterThan(0).And.LessThan(baustein.IndexOf("await aktion(tx)", StringComparison.Ordinal)));
        Assert.That(SperreBoardzeile().Match(baustein).Success, Is.True, "die Boardzeile wird mit UPDLOCK, ROWLOCK gesperrt");
    }

    // dbo.Spalte wird nur von diesen beiden Stellen geschrieben: das Anlegen des Boards (Standardspalten, Kopie) und die Spalten-Schreiber (ADR-0078 Entscheidung 10).
    [Test]
    public void Die_Tabelle_Spalte_hat_genau_zwei_schreibende_Repositories_BoardRepository_und_SpaltenRepository()
    {
        var schreiber = _quelle.QuelldateienMit("KanbanE.BL", text => SchreibtSpalte().IsMatch(text));

        Assert.That(schreiber, Is.EqualTo(new[] { Path.Combine("Boards", "BoardRepository.cs"), Path.Combine("Boards", "Spalten", "SpaltenRepository.cs") }));
    }

    [Test]
    public void Die_Ereignisarten_der_Spalten_werden_nur_im_EreignisRepository_benannt_und_nur_von_den_Spalten_Schreibern_angehaengt()
    {
        var benenner = _quelle.QuelldateienMit("KanbanE.BL", text => AlsSpaltenart().IsMatch(text));
        var anhaenger = _quelle.QuelldateienMit("KanbanE.BL", text => text.Contains("SpalteAnhaengenAsync(", StringComparison.Ordinal));

        Assert.That(benenner, Is.EqualTo(new[] { Path.Combine("Ereignisse", "EreignisRepository.cs") }));
        Assert.That(anhaenger, Is.EqualTo(new[]
        {
            Path.Combine("Boards", "Spalten", "SpalteAnlegen.cs"), Path.Combine("Boards", "Spalten", "SpalteEntfernen.cs"),
            Path.Combine("Boards", "Spalten", "SpalteOrdnen.cs"), Path.Combine("Boards", "Spalten", "SpalteUmbenennen.cs"),
            Path.Combine("Ereignisse", "EreignisRepository.cs")
        }));
    }

    private string Lies(string relativ) => File.ReadAllText(Path.Combine(_quelle.Wurzel.FullName, "KanbanE.BL", relativ));

    // Der Text der benannten Konstante (const string oder static readonly string) bis zum Ende ihrer Anweisung.
    private static string Anweisung(string quelltext, string name)
    {
        var beginn = Regex.Match(quelltext, $@"string\s+{name}\s*=");
        Assert.That(beginn.Success, Is.True, $"{name} steht im Quelltext");
        var ende = quelltext.IndexOf("\"\"\";", beginn.Index, StringComparison.Ordinal);
        return quelltext[beginn.Index..ende];
    }

    private static string SpaltenzeileMitHinweis(string anweisung)
    {
        var treffer = Regex.Match(anweisung, @"dbo\.Spalte\s+(?:\w+\s+)?WITH\s*\(([^)]*)\)", RegexOptions.IgnoreCase);
        Assert.That(treffer.Success, Is.True, "die Anweisung liest dbo.Spalte mit Sperrhinweis");
        return treffer.Groups[1].Value;
    }

    [GeneratedRegex("\"spalte\\.(?:angelegt|umbenannt|geordnet|entfernt)\"")]
    private static partial Regex AlsSpaltenart();

    [GeneratedRegex(@"dbo\.Board b WITH \(UPDLOCK, ROWLOCK\)")]
    private static partial Regex SperreBoardzeile();

    [GeneratedRegex(@"\b(?:INSERT\s+(?:INTO\s+)?|UPDATE\s+|DELETE\s+(?:FROM\s+)?|MERGE\s+(?:INTO\s+)?)dbo\.Spalte\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SchreibtSpalte();
}
