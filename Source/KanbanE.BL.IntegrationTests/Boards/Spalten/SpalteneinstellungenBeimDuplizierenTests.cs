using KanbanE.BL.Boardkopie;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Ansicht;
using KanbanE.BL.Boards.Spalten;
using KanbanE.BL.Boards.Spalteneinstellungen;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards.Spalten;

// R00149 F0120 B1532 (ADR-0103 Entscheidung 8): die Kopie eines Boards trägt die fünf Einstellungen jeder aktiven Spalte; die Vorlage bleibt gleich, entfernte Spalten kommen nicht mit.
[TestFixture]
public sealed class SpalteneinstellungenBeimDuplizierenTests
{
    [Test]
    public async Task Wenn_die_Vorlage_Einstellungen_hat_dann_traegt_die_Kopie_dieselben_Werte_je_Spalte_und_die_Vorlage_bleibt_gleich()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        await welt.StelleEinAsync(await welt.IdAsync("In Arbeit"), """{"wipGrenze":3,"notiz":"nur Fertiges","farbe":"green","eigentuemer":"human","datumstrenner":true}""");
        await welt.StelleEinAsync(await welt.IdAsync("Zu erledigen"), """{"farbe":"red"}""");
        var entfernte = ((Spaltenergebnis.Angelegt)await welt.LegeAnAsync("Alt")).SpalteId;
        await welt.StelleEinAsync(entfernte, """{"notiz":"nicht mitnehmen"}""");
        await welt.EntferneAsync(entfernte);
        var vorlage = await EinstellungenAsync(welt, "entwicklung");

        var ausgang = await new BoardDuplizieren(welt.Verbindung, welt.Welt.Uhr, new LeererEreignisverteiler()).AusfuehrenAsync(welt.Welt.Mi, "entwicklung", "Kopie");

        Assert.That(ausgang, Is.TypeOf<Kopierergebnis.Dupliziert>());
        var kopie = await EinstellungenAsync(welt, "kopie");
        Assert.That(kopie, Is.EqualTo(vorlage), "gleiche Werte je Spalte in gleicher Reihenfolge");
        Assert.That(kopie["In Arbeit"], Is.EqualTo(new Spalteneinstellung(3, "nur Fertiges", "green", "human", true)));
        Assert.That(kopie, Does.Not.ContainKey("Alt"), "entfernte Spalten kommen nicht mit");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Spalte WHERE Notiz = N'nicht mitnehmen' AND EntferntAm IS NULL;"), Is.Zero);
    }

    private static async Task<Dictionary<string, Spalteneinstellung>> EinstellungenAsync(Spaltenwelt welt, string slug)
    {
        var sicht = ((Boardleseergebnis.Gefunden)await new BoardAnsehen(welt.Verbindung).AusfuehrenAsync(welt.Welt.Mi, slug, new(null, false))).Sicht;
        var werte = new Dictionary<string, Spalteneinstellung>();
        foreach (var spalte in sicht.Spalten)
        {
            werte[spalte.Name] = spalte.Einstellung;
        }

        return werte;
    }
}
