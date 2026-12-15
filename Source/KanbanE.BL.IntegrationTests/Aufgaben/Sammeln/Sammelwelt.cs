using System.Text;
using System.Text.Json;
using KanbanE.BL.Aufgaben.Sammeln;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Aufgaben.Aendern;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Sammeln;

// Testwelt von I0036 (A00153) auf der Felderwelt: mi bearbeitet „Entwicklung“, jb ist dort eingeladen, „Personal“ gehört dem Superadmin; „Login reparieren“ liegt auf beiden.
// Viele Aufgaben legt ein einziger Befehl an, damit 5000 Zeilen die Welt nicht langsam machen.
internal sealed class Sammelwelt : IAsyncDisposable
{
    private Sammelwelt(Felderwelt felder)
    {
        Felder = felder;
        Verteiler = new Sammelverteiler();
    }

    public Felderwelt Felder { get; }

    public Sammelverteiler Verteiler { get; }

    public string Verbindung => Felder.Verbindung;

    public AngemeldeterBenutzer Mi => Felder.Mi;

    public AngemeldeterBenutzer Jb => Felder.Jb;

    public AngemeldeterBenutzer Superadmin => Felder.Superadmin;

    public Boardwelt Welt => Felder.Lese.Welt;

    public static async Task<Sammelwelt> AnlegenAsync() => new(await Felderwelt.AnlegenAsync());

    public AufgabenGesammeltAendern Aendern(Sammelhaken? haken = null) =>
        new(Verbindung, Welt.Uhr, Verteiler, haken ?? Sammelhaken.Keine);

    public Task<Sammelaenderungsergebnis> FuehreAusAsync(AngemeldeterBenutzer benutzer, string json, Sammelhaken? haken = null) =>
        Aendern(haken).AusfuehrenAsync(benutzer, Encoding.UTF8.GetBytes(json));

    // Je Aufgabe ein Objekt: {"aufgabe":"…", + Felder}; Felder sind fertiges JSON ohne Klammern.
    public static string Koerper(params (Guid Aufgabe, string Felder)[] eintraege) =>
        "{\"aenderungen\":[" + string.Join(',', eintraege.Select(eintrag => EintragText(eintrag.Aufgabe, eintrag.Felder))) + "]}";

    public static string EintragText(Guid aufgabe, string felder) =>
        felder.Length == 0 ? $"{{\"aufgabe\":\"{aufgabe}\"}}" : $"{{\"aufgabe\":\"{aufgabe}\",{felder}}}";

    public static string Titel(string titel) => $"\"titel\":{JsonSerializer.Serialize(titel)}";

    // Legt `anzahl` Aufgaben auf „Entwicklung“ (Spalte „In Arbeit“) mit einem Befehl an; die Kennungen kommen in der Reihenfolge ihres Titels „Auf<i>“.
    public Task<Guid[]> LegeVieleAnAsync(int anzahl, string vorsilbe = "Auf") =>
        LegeMitKennungenAnAsync(Enumerable.Range(0, anzahl).Select(_ => Guid.NewGuid()).ToArray(), vorsilbe);

    // Wie LegeVieleAnAsync mit vorgegebenen Kennungen (etwa mit gesteuerter Reihenfolge) auf „Entwicklung“, Spalte „In Arbeit“.
    public async Task<Guid[]> LegeMitKennungenAnAsync(Guid[] kennungen, string vorsilbe = "Auf")
    {
        var board = Felder.Lese.Entwicklung;
        var spalte = Boardwelt.Spalte(board, "In Arbeit").Id;
        var json = JsonSerializer.Serialize(kennungen.Select((kennung, stelle) => new { i = stelle, id = kennung }));
        await Datenbank.FuehreAusAsync(Verbindung, $"""
            INSERT INTO dbo.Aufgabe (Id, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT j.Id, CONCAT(N'{vorsilbe}', j.I), SYSDATETIMEOFFSET(), {Mi.Id}, SYSDATETIMEOFFSET(), {Mi.Id}
                   FROM OPENJSON(N'{json}') WITH (I INT '$.i', Id UNIQUEIDENTIFIER '$.id') j;

            INSERT INTO dbo.Platz (BoardId, SpalteId, Position, AufgabeId)
                 SELECT {board.Id}, {spalte}, 10000000 + j.I, j.Id
                   FROM OPENJSON(N'{json}') WITH (I INT '$.i', Id UNIQUEIDENTIFIER '$.id') j;
            """);
        return kennungen;
    }

    // Eine Kennung, deren Reihenfolge am Server (uniqueidentifier: zuerst Byte 10–15) dem Zähler folgt und deren Reihenfolge im Programm (Guid.CompareTo: zuerst die ersten vier Byte)
    // genau umgekehrt ist — so gilt „sortiert“ nur, wo der Server sortiert.
    public static Guid Kennung(long zaehler)
    {
        var bytes = new byte[16];
        BitConverter.GetBytes(uint.MaxValue - (uint)zaehler).CopyTo(bytes, 0);
        for (var stelle = 0; stelle < 6; stelle++)
        {
            bytes[15 - stelle] = (byte)(zaehler >> (8 * stelle));
        }

        return new Guid(bytes);
    }

    public async Task<string> TitelAsync(Guid aufgabe) =>
        (string)(await Datenbank.LiesWertAsync(Verbindung, $"SELECT Titel FROM dbo.Aufgabe WHERE Id = '{aufgabe}';"))!;

    public async Task<int> VersionAsync(Guid aufgabe) =>
        (int)(await Datenbank.LiesWertAsync(Verbindung, $"SELECT Version FROM dbo.Aufgabe WHERE Id = '{aufgabe}';"))!;

    public Task<int> VerlaufszeilenAsync() =>
        Datenbank.ZaehleAsync(Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeEreignis WHERE Art LIKE 'aufgabe.%' AND Art IN ('aufgabe.titel', 'aufgabe.klasse', 'aufgabe.labels', 'aufgabe.faellig', 'aufgabe.beschreibung');");

    public static Sammelaenderungsergebnis.Geaendert Geaendert(Sammelaenderungsergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.TypeOf<Sammelaenderungsergebnis.Geaendert>());
        return (Sammelaenderungsergebnis.Geaendert)ergebnis;
    }

    public ValueTask DisposeAsync() => Felder.DisposeAsync();
}

// Sammelt die Meldungen und merkt sich, ob der Stand beim Eintreffen schon lesbar war (nach dem Commit): `Lesbar` wird vom Test mit einer Probe belegt.
internal sealed class Sammelverteiler : IEreignisverteiler
{
    private readonly List<GeschriebenesEreignis> _meldungen = [];

    public Func<Task<bool>>? Probe { get; set; }

    public List<bool> ProbeErgebnisse { get; } = [];

    public IReadOnlyList<GeschriebenesEreignis> Meldungen
    {
        get
        {
            lock (_meldungen)
            {
                return [.. _meldungen];
            }
        }
    }

    public async Task MeldenAsync(GeschriebenesEreignis ereignis)
    {
        if (Probe is { } probe)
        {
            ProbeErgebnisse.Add(await probe());
        }

        lock (_meldungen)
        {
            _meldungen.Add(ereignis);
        }
    }
}
