using KanbanE.BL.Aufgaben;
using KanbanE.BL.Boardkopie;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;
using static KanbanE.BL.IntegrationTests.Aufgaben.Schluessel.SchluesselWelt;

namespace KanbanE.BL.IntegrationTests.Boardkopie;

// R00146 (I0039, ADR-0100): der Schlüssel ist das Versprechen eines Aufrufers gegen das Ursprungsboard; eine Boardkopie trägt keine Schlüsselzeile.
[TestFixture]
public sealed class BoardkopieSchluesselTests
{
    [Test]
    public async Task Wenn_ein_Board_mit_Schluesselkarte_dupliziert_wird_dann_traegt_die_Kopie_keine_Schluesselzeile_und_derselbe_key_legt_dort_neu_an()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var vorlage = await welt.MiLegtAnAsync("Entwicklung");
        var anlegen = Anlegen(welt);
        var original = Angelegt(await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Login reparieren", "lauf-4711")));
        var duplizieren = new BoardDuplizieren(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());

        var ausgang = await duplizieren.AusfuehrenAsync(welt.Mi, vorlage.Slug, "Entwicklung Kopie");

        Assert.That(ausgang, Is.TypeOf<Kopierergebnis.Dupliziert>());
        var kopie = ((Kopierergebnis.Dupliziert)ausgang).Board;
        var schluesselZeilen = await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.AufgabeSchluessel WHERE BoardId = {kopie.Id};");
        Assert.That(schluesselZeilen, Is.Zero, "die Kopie trägt keine Schlüsselzeile");
        var aufVorlage = await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Wiederholung", "lauf-4711"));
        Assert.That(Getroffen(aufVorlage).Aufgabe.Id, Is.EqualTo(original.Id), "auf dem Ursprungsboard bleibt der Schlüssel ein Treffer");

        var aufKopie = await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Login reparieren", "lauf-4711", board: kopie.Slug));

        var neu = Angelegt(aufKopie);
        Assert.That(neu.Id, Is.Not.EqualTo(original.Id), "auf dem kopierten Board entsteht eine neue Karte (201), kein Treffer");
        Assert.That(neu.Schluessel, Is.EqualTo("lauf-4711"));
    }
}
