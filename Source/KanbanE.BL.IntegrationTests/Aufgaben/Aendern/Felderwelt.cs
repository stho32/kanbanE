using System.Text.Json;
using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Klassenvorgabe;
using Serilog.Core;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Aendern;

// Testwelt von R00045 gegen SQL Server: mi bearbeitet „Entwicklung“, jb ist dort eingeladen, „Personal“ gehört dem Superadmin;
// „Login reparieren“ liegt auf „Entwicklung“ und „Personal“, die Vorgabe führt bug und feature.
internal sealed class Felderwelt : IAsyncDisposable
{
    public static readonly DateTimeOffset Jetzt = new(2026, 12, 2, 9, 30, 0, TimeSpan.Zero);

    private Felderwelt(Aufgabenlesewelt lese, Guid login)
    {
        Lese = lese;
        Login = login;
        Verteiler = new AufzeichnenderVerteiler(lese.Welt.Verbindung);
    }

    public Aufgabenlesewelt Lese { get; }

    public Guid Login { get; }

    public AufzeichnenderVerteiler Verteiler { get; }

    public List<int[]> Klassenfragen { get; } = [];

    public string Verbindung => Lese.Welt.Verbindung;

    public AngemeldeterBenutzer Mi => Lese.Welt.Mi;

    public AngemeldeterBenutzer Jb => Lese.Welt.Jb;

    public AngemeldeterBenutzer Superadmin => Lese.Welt.Superadmin;

    public static async Task<Felderwelt> AnlegenAsync()
    {
        var lese = await Aufgabenlesewelt.AnlegenAsync();
        try
        {
            await lese.Welt.EntziehAsync(lese.Entwicklung, lese.Welt.Mi);
            await lese.Welt.GewaehreAsync(lese.Entwicklung, lese.Welt.Mi, 2);
            await lese.Welt.GewaehreAsync(lese.Entwicklung, lese.Welt.Jb, 1);
            var login = await lese.LegeAnAsync(lese.Entwicklung, "Login reparieren", "In Arbeit");
            await lese.LegeAuchAufAsync(lese.Personal, "Zu erledigen", login);
            var pflege = new KlassenvorgabePflegen(new KlassenRepository(lese.Welt.Verbindung), lese.Welt.Uhr, Logger.None);
            await pflege.AnlegenAsync(lese.Welt.Superadmin, "bug", "Fehler", "red");
            await pflege.AnlegenAsync(lese.Welt.Superadmin, "feature", "Funktion", "#b04a8c");
            lese.Welt.Uhr.Jetzt = Jetzt;
            return new Felderwelt(lese, login);
        }
        catch
        {
            await lese.DisposeAsync();
            throw;
        }
    }

    public Task<Aenderungsergebnis> AendertAsync(AngemeldeterBenutzer benutzer, Guid aufgabe, Aenderungsanfrage anfrage,
        Func<CancellationToken, Task>? nachDemSperren = null)
    {
        var haken = new Aenderungshaken(nachDemSperren, boards => Klassenfragen.Add([.. boards]));
        return new AufgabeAendern(Verbindung, Lese.Welt.Uhr, Verteiler, haken).AusfuehrenAsync(benutzer, new Aufgabenkennung(aufgabe), anfrage);
    }

    public static Aenderungsanfrage Felder(string? titel = null, Feldwert? klasse = null, string[]? labels = null, Feldwert? faellig = null,
        int? version = null, string? beschreibung = null) =>
        new(beschreibung, version, titel, klasse, labels, faellig);

    public Task EntferneKlasseAsync(string schluessel) =>
        new KlassenvorgabePflegen(new KlassenRepository(Verbindung), Lese.Welt.Uhr, Logger.None).EntfernenAsync(Superadmin, schluessel);

    public async Task<int> KlasseIdAsync(string schluessel) =>
        (int)(await Datenbank.LiesWertAsync(Verbindung, $"SELECT Id FROM dbo.Klasse WHERE Schluessel = '{schluessel}';"))!;

    public string[] Meldungen() =>
        Verteiler.Meldungen.Select(meldung =>
            $"{meldung.Ereignis.BoardId}|{meldung.Ereignis.Art}|{meldung.Ereignis.AufgabeId}|{(meldung.WarSichtbar ? "sichtbar" : "unbestätigt")}").ToArray();

    // Art|alter Wert|neuer Wert|BenutzerId|PersonId|BoardId je Zeile der Felder, in der Reihenfolge des Schreibens.
    public async Task<string[]> HistorieAsync(Guid aufgabe)
    {
        var zeilen = await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT STRING_AGG(CAST(CONCAT(Art, '|', ISNULL(AlterWert, '<null>'), '|', ISNULL(NeuerWert, '<null>'), '|', BenutzerId, '|',
                                          PersonId, '|', ISNULL(CAST(BoardId AS VARCHAR(12)), '<null>')) AS NVARCHAR(MAX)), '~')
                   WITHIN GROUP (ORDER BY Nr)
              FROM dbo.AufgabeEreignis
             WHERE AufgabeId = '{aufgabe}'
               AND Art IN ('aufgabe.titel', 'aufgabe.klasse', 'aufgabe.labels', 'aufgabe.faellig', 'aufgabe.beschreibung');
            """);
        if (zeilen is not string text)
        {
            return [];
        }

        return text.Split('~');
    }

    // Alle Spalten der Aufgabe, ihre Labels, ihre Beschreibung und ihre Plätze — aus dem Schema, nicht aus einer Liste im Test.
    public async Task<Dictionary<string, string>> AbtastungAsync(Guid aufgabe)
    {
        var json = (string)(await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT (SELECT * FROM dbo.Aufgabe WHERE Id = '{aufgabe}' FOR JSON PATH, INCLUDE_NULL_VALUES, WITHOUT_ARRAY_WRAPPER) AS Aufgabe,
                   (SELECT * FROM dbo.AufgabeLabel WHERE AufgabeId = '{aufgabe}' ORDER BY Position FOR JSON PATH) AS Labels,
                   (SELECT * FROM dbo.AufgabeBeschreibung WHERE AufgabeId = '{aufgabe}' FOR JSON PATH) AS Beschreibung,
                   (SELECT * FROM dbo.Platz WHERE AufgabeId = '{aufgabe}' ORDER BY BoardId FOR JSON PATH) AS Plaetze
               FOR JSON PATH, INCLUDE_NULL_VALUES, WITHOUT_ARRAY_WRAPPER;
            """))!;
        using var dokument = JsonDocument.Parse(json);
        var spalten = new Dictionary<string, string>();
        foreach (var teil in dokument.RootElement.EnumerateObject())
        {
            if (teil.Name == "Aufgabe")
            {
                using var aufgabeDokument = JsonDocument.Parse(teil.Value.GetString()!);
                foreach (var spalte in aufgabeDokument.RootElement.EnumerateObject())
                {
                    spalten["Aufgabe." + spalte.Name] = spalte.Value.GetRawText();
                }

                continue;
            }

            spalten[teil.Name] = teil.Value.GetRawText();
        }

        return spalten;
    }

    // Wartet auf ein beobachtbares Merkmal statt auf Zeit: eine Sitzung dieser Datenbank wartet auf eine Sperre.
    public async Task WarteBisEinSchreiberWartetAsync()
    {
        var bis = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < bis)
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

        Assert.Fail("Der zweite Schreiber wartete nie auf die Sperre des ersten.");
    }

    public static Aufgabenbild Geaendert(Aenderungsergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.TypeOf<Aenderungsergebnis.AufgabeGeaendert>());
        return ((Aenderungsergebnis.AufgabeGeaendert)ergebnis).Aufgabe;
    }

    public static Aufgabenbild Unveraendert(Aenderungsergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.TypeOf<Aenderungsergebnis.AufgabeUnveraendert>());
        return ((Aenderungsergebnis.AufgabeUnveraendert)ergebnis).Aufgabe;
    }

    public static string[] Labels(Aufgabenbild bild)
    {
        var texte = new List<string>();
        foreach (var label in bild.Felder.Labels)
        {
            texte.Add(label);
        }

        return texte.ToArray();
    }

    public ValueTask DisposeAsync() => Lese.DisposeAsync();
}
