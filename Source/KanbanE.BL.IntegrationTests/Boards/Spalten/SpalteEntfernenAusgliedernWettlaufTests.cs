using KanbanE.BL.Aufgaben.Ausgliedern;
using KanbanE.BL.Boards.Spalten;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Aufgaben.Ausgliedern;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards.Spalten;

// Matrix I0075 D3: Entfernen gegen „Teilaufgabe als neue Aufgabe ausgliedern“ in dieselbe Spalte, beide Haken-Reihenfolgen, je 50 Läufe. Der Haken im Schreiber ist der
// Trigger auf dbo.Aufgabe (die neue Aufgabe wird nach dem Lesen der Spalte und vor dem Platz geschrieben). Das Entfernen macht der Superadmin, die Karte `mi` (Administratorin von „Entwicklung“, wo T1 liegt).
[TestFixture]
public sealed class SpalteEntfernenAusgliedernWettlaufTests
{
    private const int Laeufe = 50;

    [Test]
    public async Task Wenn_das_Ausgliedern_zuerst_die_Spalte_gelesen_hat_dann_wartet_das_Entfernen_zaehlt_den_Platz_und_wird_409_je_50_Laeufe()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        await Wettlaufprobe.InstalliereAsync(welt.Verbindung);
        for (var lauf = 0; lauf < Laeufe; lauf++)
        {
            var spalte = await LegeSpalteAnAsync(welt, lauf);

            var ergebnis = await Wettlaufprobe.SchreiberZuerstAsync(welt.Verbindung, spalte, Guid.NewGuid(), (s, kennung, _) => GliedereAusAsync(welt, s, kennung),
                (s, haken) => EntferneAsync(welt, s, haken));

            Assert.That(ergebnis.Entfernen, Is.EqualTo(new Spaltenergebnis.NichtLeer(welt.Entwicklung.Id, 1)), $"Lauf {lauf}");
            Assert.That(ergebnis.KarteAngenommen, Is.True, $"Lauf {lauf}");
            Assert.That(await Wettlaufprobe.PlaetzeAufEntferntenSpaltenAsync(welt.Verbindung), Is.Zero, $"Lauf {lauf}");
            await Datenbank.FuehreAusAsync(welt.Verbindung, $"DELETE FROM dbo.Platz WHERE SpalteId = {spalte};");
            Assert.That(await EntferneAsync(welt, spalte, null), Is.TypeOf<Spaltenergebnis.Entfernt>(), "aufgeräumt, damit die Obergrenze nicht trifft");
        }
    }

    [Test]
    public async Task Wenn_das_Entfernen_zuerst_gezaehlt_hat_dann_wartet_das_Ausgliedern_und_wird_abgewiesen_je_50_Laeufe()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        await Wettlaufprobe.InstalliereAsync(welt.Verbindung);
        for (var lauf = 0; lauf < Laeufe; lauf++)
        {
            var spalte = await LegeSpalteAnAsync(welt, lauf);

            var ergebnis = await Wettlaufprobe.EntfernenZuerstAsync(welt.Verbindung, spalte, Guid.NewGuid(), (s, kennung, _) => GliedereAusAsync(welt, s, kennung),
                (s, haken) => EntferneAsync(welt, s, haken));

            Assert.That(ergebnis.Entfernen, Is.EqualTo(new Spaltenergebnis.Entfernt(welt.Entwicklung.Id, spalte)), $"Lauf {lauf}");
            Assert.That(ergebnis.KarteAngenommen, Is.False, $"Lauf {lauf}");
            Assert.That(await Wettlaufprobe.PlaetzeAufEntferntenSpaltenAsync(welt.Verbindung), Is.Zero, $"Lauf {lauf}");
        }
    }

    private static async Task<int> LegeSpalteAnAsync(Ausgliederungswelt welt, int lauf)
    {
        var zugang = new Spaltenzugang(welt.Verbindung);
        var erlaubt = (Spaltenzugriff.Erlaubt)await zugang.PruefeAsync(welt.Sa, "entwicklung", default);
        var anlegen = new SpalteAnlegen(zugang, welt.Welt.Lese.Welt.Uhr, new LeererEreignisverteiler());
        return ((Spaltenergebnis.Angelegt)await anlegen.AusfuehrenAsync(welt.Sa, erlaubt, $"Blockiert {lauf}", null, default)).SpalteId;
    }

    private static async Task<bool> GliedereAusAsync(Ausgliederungswelt welt, int spalte, Guid kennung)
    {
        var teilaufgabe = await welt.Welt.LegeAnUndLiesAsync(welt.Mi, welt.T1, $"Teil {kennung}");
        var ergebnis = await welt.AusgliedernAsync(welt.Mi, welt.T1, teilaufgabe, "entwicklung", 1, spalte, welt.Ausgliedern(kennung: () => kennung));
        if (ergebnis is Ausgliederungsergebnis.Ausgegliedert)
        {
            return true;
        }

        Assert.That(ergebnis, Is.TypeOf<Ausgliederungsergebnis.UnzulaessigeSpalte>(), "eine Ausgliederung in eine entfernte Spalte ist abgewiesen, sonst nichts");
        return false;
    }

    private static async Task<Spaltenergebnis> EntferneAsync(Ausgliederungswelt welt, int spalte, Func<CancellationToken, Task>? nachZaehlung)
    {
        var zugang = new Spaltenzugang(welt.Verbindung);
        var erlaubt = (Spaltenzugriff.Erlaubt)await zugang.PruefeAsync(welt.Sa, "entwicklung", default);
        var entfernen = new SpalteEntfernen(zugang, welt.Welt.Lese.Welt.Uhr, new LeererEreignisverteiler(), Spaltenverweise.Bestand, null, nachZaehlung);
        return await entfernen.AusfuehrenAsync(welt.Sa, erlaubt, spalte, default);
    }
}
