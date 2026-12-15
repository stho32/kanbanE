using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.IntegrationTests.Boards.Rechte;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards.Einstellungen;

// B1507 (I0046, ADR-0101 Festlegung 6): der Key als eigene Person geht durch dieselbe Vorprüfung wie die Sitzung — Sicht 404 vor Recht 403, Recht unter der Sperre neu gelesen.
[TestFixture]
public sealed class BoardeinstellungszugangKeyTests
{
    private static AngemeldeterBenutzer AlsKey(AngemeldeterBenutzer benutzer) => benutzer with { Zugang = Zugangsart.Key, KeyId = Guid.NewGuid() };

    [Test]
    public async Task Wenn_der_Key_als_eigene_Person_prueft_dann_gilt_Sicht_vor_Recht_wie_bei_der_Sitzung()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        await welt.GibAsync(board, welt.Tk, Boardstufe.Bearbeiten);
        var zugang = new Boardeinstellungszugang(welt.Verbindung, Einstellungszugangsart.SitzungOderKeyAlsEigenePerson);

        var ergebnis = new List<(string Wer, Einstellungszugriff Mitsitzung, Einstellungszugriff MitKey)>();
        foreach (var (name, benutzer, slug) in new[]
                 {
                     ("mi", welt.Mi, "entwicklung"), ("tk", welt.Tk, "entwicklung"), ("fr", welt.Fr, "entwicklung"), ("sa", welt.Sa, "entwicklung"),
                     ("mi unbekannt", welt.Mi, "gibt-es-nicht")
                 })
        {
            ergebnis.Add((name, await zugang.PruefeAsync(benutzer, slug, default), await zugang.PruefeAsync(AlsKey(benutzer), slug, default)));
        }

        Assert.Multiple(() =>
        {
            Assert.That(ergebnis[0].MitKey, Is.EqualTo(new Einstellungszugriff.Erlaubt(board.Id)), "mi ist Administratorin");
            Assert.That(ergebnis[1].MitKey, Is.EqualTo(new Einstellungszugriff.KeinRecht(board.Id)), "tk bearbeitet nur");
            Assert.That(ergebnis[2].MitKey, Is.TypeOf<Einstellungszugriff.BoardUnbekannt>(), "fr sieht das Board nicht: 404 vor 403");
            Assert.That(ergebnis[3].MitKey, Is.EqualTo(new Einstellungszugriff.Erlaubt(board.Id)), "Superadmin als eigene Person (E3)");
            Assert.That(ergebnis[4].MitKey, Is.TypeOf<Einstellungszugriff.BoardUnbekannt>());
            foreach (var zeile in ergebnis)
            {
                Assert.That(zeile.MitKey, Is.EqualTo(zeile.Mitsitzung), $"{zeile.Wer}: Key als eigene Person wie die Sitzung");
            }
        });
    }

    [Test]
    public async Task Wenn_die_Gruppe_nur_die_Sitzung_kennt_dann_kommt_der_Key_nie_bis_zur_Sicht()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        var zugang = new Boardeinstellungszugang(welt.Verbindung);

        Assert.That(await zugang.PruefeAsync(AlsKey(welt.Mi), "entwicklung", default), Is.TypeOf<Einstellungszugriff.SitzungErforderlich>());
        Assert.That(await zugang.PruefeAsync(welt.Mi, "entwicklung", default), Is.TypeOf<Einstellungszugriff.Erlaubt>(), "Kontrolle: die Sitzung kommt durch");
    }

    [Test]
    public async Task Wenn_dem_Key_nach_der_Vorpruefung_das_Recht_entzogen_wird_dann_liest_die_Sperre_neu_und_die_Handlung_laeuft_nicht()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        await welt.GibAsync(board, welt.Tk, Boardstufe.Administrator);
        var zugang = new Boardeinstellungszugang(welt.Verbindung, Einstellungszugangsart.SitzungOderKeyAlsEigenePerson);
        var tk = AlsKey(welt.Tk);
        Assert.That(await zugang.PruefeAsync(tk, "entwicklung", default), Is.EqualTo(new Einstellungszugriff.Erlaubt(board.Id)), "Vorprüfung besteht");
        var aktionen = 0;

        var ergebnis = await zugang.UnterSperreAsync(tk, board.Id, _ => { aktionen++; return Task.FromResult("gelaufen"); },
            abweisung => abweisung.GetType().Name,
            _ => Datenbank.FuehreAusAsync(welt.Verbindung, $"DELETE FROM dbo.BoardRecht WHERE BoardId = {board.Id} AND BenutzerId = {welt.Tk.Id};"), default);

        Assert.That(ergebnis, Is.EqualTo(nameof(Einstellungsabweisung.BoardUnbekannt)), "ohne Recht sieht tk das Board nicht mehr: unter der Sperre neu gelesen");
        Assert.That(aktionen, Is.Zero, "nach dem Entzug schreibt nichts");
    }

    [Test]
    public async Task Wenn_der_Key_als_eigene_Person_unter_die_Sperre_will_dann_laeuft_die_Handlung_einmal()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        var zugang = new Boardeinstellungszugang(welt.Verbindung, Einstellungszugangsart.SitzungOderKeyAlsEigenePerson);
        var aktionen = 0;

        var ergebnis = await zugang.UnterSperreAsync(AlsKey(welt.Mi), board.Id, _ => { aktionen++; return Task.FromResult("gelaufen"); },
            abweisung => abweisung.GetType().Name, null, default);

        Assert.That((ergebnis, aktionen), Is.EqualTo(("gelaufen", 1)));
    }
}
