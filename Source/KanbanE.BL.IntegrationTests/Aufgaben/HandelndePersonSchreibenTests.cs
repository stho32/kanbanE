using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Teilaufgaben;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Handelnde;
using KanbanE.BL.IntegrationTests.Aufgaben.Kommentare;
using KanbanE.BL.IntegrationTests.Aufgaben.Teilaufgaben;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Personen;

namespace KanbanE.BL.IntegrationTests.Aufgaben;

// R00111 K7 (I0032, F0064, B1114, B1115): die Schreibstellen nehmen die handelnde Person aus dem Wert, der Benutzer bleibt der Eigentümer.
[TestFixture]
public sealed class HandelndePersonSchreibenTests
{
    [Test]
    public async Task Wenn_ein_Agent_ueber_den_Key_von_mi_kommentiert_dann_steht_die_Person_entw_und_der_Benutzer_mi()
    {
        await using var welt = await Kommentarwelt.AnlegenAsync();
        var entw = await LegeAgentAnAsync(welt.Verbindung, welt.Mi);

        Kommentarwelt.Angehaengt(await welt.KommentiertAsync(entw, welt.Login, "Build grün"));
        Kommentarwelt.Angehaengt(await welt.KommentiertAsync(welt.Mi, welt.Login, "Freigabe"));

        Assert.That(await welt.GespeicherteAsync(welt.Login), Is.EqualTo(new[]
        {
            $"Build grün|{welt.Mi.Id}|{entw.HandelndePersonId}|2026-12-02T10:00:00+00:00",
            $"Freigabe|{welt.Mi.Id}|{welt.Mi.EigenePersonId}|2026-12-02T10:00:00+00:00"
        }));
    }

    [Test]
    public async Task Wenn_ein_Agent_Teilaufgaben_anlegt_und_aendert_dann_tragen_beide_Spalten_die_Person_entw_und_der_Benutzer_bleibt_mi()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var entw = await LegeAgentAnAsync(welt.Verbindung, welt.Mi);
        var a = Teilaufgabenwelt.Eintrag(await welt.LegeAnAsync(entw, welt.Login, "A"));

        var angelegt = await LiesAuditAsync(welt.Verbindung, a.Id);
        await welt.AendereAsync(welt.Mi, welt.Login, a.Id, new Teilaufgabenaenderung("A2", null, new Teilaufgabennach(null), null));
        var vonMi = await LiesAuditAsync(welt.Verbindung, a.Id);
        await welt.AendereAsync(entw, welt.Login, a.Id, new Teilaufgabenaenderung("A3", null, new Teilaufgabennach(null), null));
        var vonEntw = await LiesAuditAsync(welt.Verbindung, a.Id);

        var mi = $"{welt.Mi.Id}|{welt.Mi.EigenePersonId}";
        var agent = $"{welt.Mi.Id}|{entw.HandelndePersonId}";
        Assert.That(angelegt, Is.EqualTo($"{agent}|{agent}"), "angelegt von entw über den Key von mi");
        Assert.That(vonMi, Is.EqualTo($"{agent}|{mi}"), "geändert von mi ohne Kopf");
        Assert.That(vonEntw, Is.EqualTo($"{agent}|{agent}"), "geändert von entw");
    }

    private static async Task<AngemeldeterBenutzer> LegeAgentAnAsync(string verbindung, AngemeldeterBenutzer eigentuemer)
    {
        await Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 VALUES (N'entw', N'Entwickler', 2, SYSDATETIMEOFFSET());
            """);
        var id = await Datenbank.ZaehleAsync(verbindung, "SELECT Id FROM dbo.Person WHERE Kuerzel = N'entw';");
        return eigentuemer with { Handelnde = new Handelnder(id, "entw", "Entwickler", Personenart.Agent) };
    }

    private static async Task<string> LiesAuditAsync(string verbindung, Guid teilaufgabe)
    {
        var zeile = await Datenbank.LiesWertAsync(verbindung, $"""
            SELECT CONCAT(AngelegtVonBenutzerId, '|', AngelegtVonPersonId, '|', GeaendertVonBenutzerId, '|', GeaendertVonPersonId)
              FROM dbo.AufgabeTeilaufgabe
             WHERE Id = '{teilaufgabe}';
            """);
        return (string)zeile!;
    }
}
