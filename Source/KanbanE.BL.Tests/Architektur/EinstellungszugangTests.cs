using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

// B1250 (ADR-0082 Entscheidung 5): Spalten und Klassen benutzen denselben Zugang; die Sperre der Boardzeile steht nur dort. Textprüfung über die Quelltexte —
// die Wettlaufproben in den Integrationstests sind ihr Gegenstück zur Laufzeit.
[TestFixture]
public sealed partial class EinstellungszugangTests
{
    private static readonly string Baustein = Path.Combine("Boards", "Einstellungen", "Boardeinstellungszugang.cs");
    private readonly Quelltext _quelle = Quelltext.Finde();

    [Test]
    public void Nur_der_Boardeinstellungszugang_sperrt_die_Boardzeile_unter_den_Spalten_und_den_Klassen()
    {
        var dateien = _quelle.QuelldateienMit("KanbanE.BL", _ => true).ToList();
        Assert.That(dateien, Does.Contain(Baustein), "Positivkontrolle: der Baustein wird gefunden");
        Assert.That(Lies(Baustein), Does.Match(UpdlockAufBoard()), "Positivkontrolle: der Baustein sperrt die Boardzeile");

        var themen = dateien.Where(IstSpalteOderKlasse).ToList();
        Assert.That(themen, Does.Contain(Path.Combine("Boards", "Spalten", "SpaltenRepository.cs")), "Positivkontrolle: die Spalten werden gelesen");
        foreach (var datei in themen)
        {
            Assert.That(Lies(datei), Does.Not.Match(UpdlockAufBoard()), $"{datei} baut keinen zweiten Zugang mit UPDLOCK auf dbo.Board");
        }
    }

    [Test]
    public void Der_Spaltenzugang_und_die_Klassen_gehen_beide_durch_den_Boardeinstellungszugang()
    {
        Assert.That(Lies(Path.Combine("Boards", "Spalten", "Spaltenzugang.cs")), Does.Contain("Boardeinstellungszugang"));
        var klassenzugang = Path.Combine("Klassenvorgabe", "Boardklassen", "Boardklassenzugang.cs");
        Assert.That(_quelle.QuelldateienMit("KanbanE.BL", _ => true), Does.Contain(klassenzugang), "Positivkontrolle: der Klassenzugang liegt unter Boardklassen");
        Assert.That(Lies(klassenzugang), Does.Contain("Boardeinstellungszugang"));
    }

    private static bool IstSpalteOderKlasse(string pfad)
    {
        var trenner = Path.DirectorySeparatorChar;
        return pfad.StartsWith("Boards" + trenner + "Spalten" + trenner, StringComparison.Ordinal)
            || pfad.StartsWith("Klassenvorgabe" + trenner + "Boardklassen" + trenner, StringComparison.Ordinal);
    }

    private string Lies(string relativ) => File.ReadAllText(Path.Combine(_quelle.Wurzel.FullName, "KanbanE.BL", relativ));

    [GeneratedRegex(@"dbo\.Board\s+(?:\w+\s+)?WITH\s*\([^)]*UPDLOCK", RegexOptions.IgnoreCase)]
    private static partial Regex UpdlockAufBoard();
}
