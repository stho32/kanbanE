using KanbanE.BL.Aufgaben.Commits;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Aufgaben.Aufgabenherkunft;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Commits;

// Dieselbe Testwelt wie die Herkunft (R00138 baut auf R00047 auf): mi bearbeitet „Entwicklung“, jb ist dort eingeladen, „Rechnung prüfen“ liegt auf
// „Entwicklung“ und „Personal“; im Register stehen kd, gw und kd2.
internal sealed class Commitswelt : IAsyncDisposable
{
    private Commitswelt(Herkunftswelt welt)
    {
        Welt = welt;
    }

    public Herkunftswelt Welt { get; }

    public Guid Rechnung => Welt.Rechnung;

    public string Verbindung => Welt.Verbindung;

    public AngemeldeterBenutzer Mi => Welt.Mi;

    public AngemeldeterBenutzer Jb => Welt.Jb;

    public AngemeldeterBenutzer Superadmin => Welt.Superadmin;

    public static async Task<Commitswelt> AnlegenAsync() => new(await Herkunftswelt.AnlegenAsync());

    public Task<Commitsergebnis> HinterlegtRohAsync(AngemeldeterBenutzer benutzer, Guid aufgabe, string json, Commitshaken? haken = null) =>
        Interactor(haken).AusfuehrenAsync(benutzer, new Aufgabenkennung(aufgabe), System.Text.Encoding.UTF8.GetBytes(json));

    public Task<Commitsergebnis> HinterlegtAsync(AngemeldeterBenutzer benutzer, Guid aufgabe, params string[] verweise) =>
        HinterlegtRohAsync(benutzer, aufgabe, Koerper(verweise));

    public static string Koerper(params string[] verweise) =>
        System.Text.Json.JsonSerializer.Serialize(new { commits = verweise });

    private CommitsHinterlegen Interactor(Commitshaken? haken) =>
        new(Verbindung, Welt.Lese.Welt.Uhr, Welt.Verteiler, haken ?? Commitshaken.Keine);

    public async Task<string[]> GespeicherteAsync(Guid aufgabe)
    {
        var zeilen = await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT STRING_AGG(CONCAT(Nr, ':', AnwendungId, ':', Hash), '~') WITHIN GROUP (ORDER BY Nr)
              FROM dbo.AufgabeCommit
             WHERE AufgabeId = '{aufgabe}';
            """);
        if (zeilen is not string text)
        {
            return [];
        }

        return text.Split('~');
    }

    public async Task<string[]> HistorieAsync(Guid aufgabe)
    {
        var zeilen = await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT STRING_AGG(CONCAT(Art, '|', ISNULL(NeuerWert, '<null>'), '|', ISNULL(AlterWert, '<null>'), '|', BenutzerId, '|', PersonId, '|',
                                     ISNULL(CAST(BoardId AS VARCHAR(12)), '<null>')), '~')
                   WITHIN GROUP (ORDER BY Nr)
              FROM dbo.AufgabeEreignis
             WHERE AufgabeId = '{aufgabe}'
               AND Art = 'aufgabe.commits';
            """);
        if (zeilen is not string text)
        {
            return [];
        }

        return text.Split('~');
    }

    public Task<string> StandAsync(Guid aufgabe) => Welt.StandAsync(aufgabe);

    public string[] Meldungen() => Welt.Meldungen();

    public static Aufgabenbild Hinterlegt(Commitsergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.TypeOf<Commitsergebnis.Hinterlegt>());
        return ((Commitsergebnis.Hinterlegt)ergebnis).Aufgabe;
    }

    public static Aufgabenbild Unveraendert(Commitsergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.TypeOf<Commitsergebnis.Unveraendert>());
        return ((Commitsergebnis.Unveraendert)ergebnis).Aufgabe;
    }

    public static string[] Commits(Aufgabenbild bild)
    {
        var verweise = new List<string>();
        foreach (var eintrag in bild.Commits)
        {
            verweise.Add($"{eintrag.Kuerzel}:{eintrag.Hash}");
        }

        return verweise.ToArray();
    }

    public static string[] Ansichten(Aufgabenbild bild)
    {
        var namen = new List<string>();
        foreach (var name in bild.Ansichten)
        {
            namen.Add(name);
        }

        return namen.ToArray();
    }

    public ValueTask DisposeAsync() => Welt.DisposeAsync();
}
