using System.Text.Json;
using KanbanE.BL.Aufgaben.Aufgabenherkunft;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Aufgabenherkunft;

// Testwelt aus R00047: mi bearbeitet „Entwicklung“, jb ist dort eingeladen; „Rechnung prüfen“ liegt auf „Entwicklung“ und „Personal“;
// im Register stehen kd, gw und kd2 (nirgends Herkunft).
internal sealed class Herkunftswelt : IAsyncDisposable
{
    public static readonly DateTimeOffset Jetzt = new(2026, 12, 2, 9, 30, 0, TimeSpan.Zero);

    private Herkunftswelt(Aufgabenlesewelt lese, Guid rechnung, int kd, int gw)
    {
        Lese = lese;
        Rechnung = rechnung;
        Kd = kd;
        Gw = gw;
        Verteiler = new AufzeichnenderVerteiler(lese.Welt.Verbindung);
    }

    public Aufgabenlesewelt Lese { get; }

    public Guid Rechnung { get; }

    public int Kd { get; }

    public int Gw { get; }

    public AufzeichnenderVerteiler Verteiler { get; }

    public string Verbindung => Lese.Welt.Verbindung;

    public AngemeldeterBenutzer Mi => Lese.Welt.Mi;

    public AngemeldeterBenutzer Jb => Lese.Welt.Jb;

    public AngemeldeterBenutzer Superadmin => Lese.Welt.Superadmin;

    public static async Task<Herkunftswelt> AnlegenAsync()
    {
        var lese = await Aufgabenlesewelt.AnlegenAsync();
        try
        {
            await lese.Welt.EntziehAsync(lese.Entwicklung, lese.Welt.Mi);
            await lese.Welt.GewaehreAsync(lese.Entwicklung, lese.Welt.Mi, 2);
            await lese.Welt.GewaehreAsync(lese.Entwicklung, lese.Welt.Jb, 1);
            var rechnung = await lese.LegeAnAsync(lese.Entwicklung, "Rechnung prüfen", "Zu erledigen");
            await lese.LegeAuchAufAsync(lese.Personal, "In Arbeit", rechnung);
            var kd = await lese.RegistriereAsync("kd", "kanbanD");
            var gw = await lese.RegistriereAsync("gw", "gitreviewA");
            await lese.RegistriereAsync("kd2", "kanbanD zwei");
            lese.Welt.Uhr.Jetzt = Jetzt;
            return new Herkunftswelt(lese, rechnung, kd, gw);
        }
        catch
        {
            await lese.DisposeAsync();
            throw;
        }
    }

    public Task<Aufgabenherkunftsergebnis> SetztAsync(AngemeldeterBenutzer benutzer, Guid aufgabe, string element,
        Aufgabenherkunftshaken? haken = null) =>
        Interactor(haken).AusfuehrenAsync(benutzer, new Aufgabenkennung(aufgabe), element, Aufgabenherkunftsrichtung.Setzen);

    public Task<Aufgabenherkunftsergebnis> EntferntAsync(AngemeldeterBenutzer benutzer, Guid aufgabe, string element,
        Aufgabenherkunftshaken? haken = null) =>
        Interactor(haken).AusfuehrenAsync(benutzer, new Aufgabenkennung(aufgabe), element, Aufgabenherkunftsrichtung.Entfernen);

    private AufgabenherkunftAendern Interactor(Aufgabenherkunftshaken? haken) =>
        new(Verbindung, Lese.Welt.Uhr, Verteiler, haken ?? Aufgabenherkunftshaken.Keine);

    public string[] Meldungen() =>
        Verteiler.Meldungen.Select(meldung =>
            $"{meldung.Ereignis.BoardId}|{meldung.Ereignis.Art}|{meldung.Ereignis.AufgabeId}|{(meldung.WarSichtbar ? "sichtbar" : "unbestätigt")}").ToArray();

    public async Task<string[]> HistorieAsync(Guid aufgabe)
    {
        var zeilen = await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT STRING_AGG(CONCAT(Art, '|', ISNULL(NeuerWert, '<null>'), '|', ISNULL(AlterWert, '<null>'), '|', BenutzerId, '|', PersonId, '|',
                                     ISNULL(CAST(BoardId AS VARCHAR(12)), '<null>')), '~')
                   WITHIN GROUP (ORDER BY Nr)
              FROM dbo.AufgabeEreignis
             WHERE AufgabeId = '{aufgabe}'
               AND Art = 'aufgabe.herkunft';
            """);
        if (zeilen is not string text)
        {
            return [];
        }

        return text.Split('~');
    }

    public async Task<string[]> GespeicherteHerkunftAsync(Guid aufgabe)
    {
        var zeilen = await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT STRING_AGG(CONCAT(AnwendungId, ':', Verweis), '~') WITHIN GROUP (ORDER BY AnwendungId, Verweis)
              FROM dbo.AufgabeHerkunft
             WHERE AufgabeId = '{aufgabe}';
            """);
        if (zeilen is not string text)
        {
            return [];
        }

        return text.Split('~');
    }

    public async Task<string> StandAsync(Guid aufgabe) =>
        (string)(await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT CONCAT(Version, '|', FORMAT(GeaendertAm, 'yyyy-MM-ddTHH:mm:ss.fffffffzzz'), '|', GeaendertVonBenutzerId)
              FROM dbo.Aufgabe
             WHERE Id = '{aufgabe}';
            """))!;

    public async Task GibHerkunftAsync(Guid aufgabe, int anzahl)
    {
        await Lese.GibHerkunftAsync(aufgabe, Kd, Enumerable.Range(1, anzahl).Select(nummer => $"h{nummer:00}").ToArray());
    }

    // Wartet auf ein beobachtbares Merkmal statt auf Zeit: der zweite Schreiber wartet auf eine Sperre oder ist schon fertig
    // (dann fehlt die Sperre, und der Test zeigt es am Ergebnis).
    public async Task WarteBisBlockiertOderFertigAsync(Task zweiter)
    {
        var bis = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < bis && !zweiter.IsCompleted)
        {
            var wartende = await Datenbank.ZaehleAsync(Verbindung, """
                SELECT COUNT(*)
                  FROM sys.dm_exec_requests
                 WHERE blocking_session_id <> 0
                   AND database_id = DB_ID();
                """);
            if (wartende > 0)
            {
                return;
            }

            await Task.Delay(20);
        }
    }

    public static Aufgabenbild Geaendert(Aufgabenherkunftsergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.TypeOf<Aufgabenherkunftsergebnis.HerkunftGeaendert>());
        return ((Aufgabenherkunftsergebnis.HerkunftGeaendert)ergebnis).Aufgabe;
    }

    public static Aufgabenbild Unveraendert(Aufgabenherkunftsergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.TypeOf<Aufgabenherkunftsergebnis.HerkunftUnveraendert>());
        return ((Aufgabenherkunftsergebnis.HerkunftUnveraendert)ergebnis).Aufgabe;
    }

    public static string Wert(int anwendungId, string verweis) => JsonSerializer.Serialize(new { anwendungId, verweis });

    public ValueTask DisposeAsync() => Lese.DisposeAsync();
}
