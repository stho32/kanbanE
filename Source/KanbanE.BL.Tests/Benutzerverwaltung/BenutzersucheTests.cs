using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzer.Verzeichnis;
using KanbanE.BL.Benutzerverwaltung;

namespace KanbanE.BL.Tests.Benutzerverwaltung;

[TestFixture]
public sealed class BenutzersucheTests
{
    private static readonly DateTimeOffset Angelegt = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);

    [TestCase(19, 19, false)]
    [TestCase(20, 20, false)]
    [TestCase(21, 20, true)]
    [TestCase(25, 20, true)]
    public async Task Wenn_passende_benutzer_gelesen_werden_dann_hoechstens_20_treffer_und_mehr_ab_dem_21(int passende, int treffer, bool mehr)
    {
        var verzeichnis = new ZaehlendesBenutzerverzeichnis(Passende(passende));
        var suche = new Benutzersuche(verzeichnis);

        var ergebnis = await suche.SucheAsync(BenutzerAuflistenTests.Wert(" Suchtest "), CancellationToken.None);

        var gefunden = (Suchergebnis.MitTreffern)ergebnis;
        Assert.That(verzeichnis.LetzteSuchfrage, Is.EqualTo(("Suchtest", 21)));
        Assert.That(gefunden.Treffer.Trefferanzahl, Is.EqualTo(treffer));
        Assert.That(gefunden.Mehr, Is.EqualTo(mehr));
        Assert.That(gefunden.Treffer[0], Is.EqualTo(new Suchzeile("s1", "Suchtest 01")));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase(" ")]
    [TestCase("a\u0000")]
    public async Task Wenn_der_suchtext_fehlt_leer_oder_ungueltig_ist_dann_ungueltig_ohne_lesezugriff(string? q)
    {
        var verzeichnis = new ZaehlendesBenutzerverzeichnis(Passende(3));
        var suche = new Benutzersuche(verzeichnis);

        var ergebnis = await suche.SucheAsync(BenutzerAuflistenTests.Wert(q), CancellationToken.None);
        var doppelt = await suche.SucheAsync(Abfragewert.Aus(["j", "k"]), CancellationToken.None);

        Assert.That(ergebnis, Is.EqualTo(new Suchergebnis.SuchtextUngueltig()));
        Assert.That(doppelt, Is.EqualTo(new Suchergebnis.SuchtextUngueltig()));
        Assert.That(verzeichnis.Lesezugriffe, Is.EqualTo(0));
    }

    private static Verzeichniszeile[] Passende(int anzahl) =>
        Enumerable.Range(1, anzahl).Select(nummer => new Verzeichniszeile($"s{nummer}", $"Suchtest {nummer:00}", $"s.login{nummer}", false, Angelegt, nummer, null, false)).ToArray();
}
