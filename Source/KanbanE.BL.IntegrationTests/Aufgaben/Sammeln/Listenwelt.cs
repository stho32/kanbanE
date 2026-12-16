using System.Text;
using System.Text.Json;
using KanbanE.BL.Aufgaben.Sammeln;
using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Aufgaben.Aendern;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Sammeln;

// Testwelt von I0096 (A00182) auf der Felderwelt: mi bearbeitet „Entwicklung“ (Spalten „Zu erledigen“, „In Arbeit“ …, darin „Login reparieren“), jb ist dort nur eingeladen (lesend),
// „Personal“ gehört dem Superadmin; Klassen bug und feature, die Anwendung „kd“.
internal sealed class Listenwelt : IAsyncDisposable
{
    private Listenwelt(Sammelwelt sammel)
    {
        Sammel = sammel;
    }

    public Sammelwelt Sammel { get; }

    public string Verbindung => Sammel.Verbindung;

    public AngemeldeterBenutzer Mi => Sammel.Mi;

    public AngemeldeterBenutzer Jb => Sammel.Jb;

    public AngemeldeterBenutzer Superadmin => Sammel.Superadmin;

    public Sammelverteiler Verteiler => Sammel.Verteiler;

    public string Entwicklung => Sammel.Felder.Lese.Entwicklung.Slug;

    public int Zuerledigen => Boardwelt.Spalte(Sammel.Felder.Lese.Entwicklung, "Zu erledigen").Id;

    public static async Task<Listenwelt> AnlegenAsync()
    {
        var welt = new Listenwelt(await Sammelwelt.AnlegenAsync());
        await welt.Sammel.Felder.Lese.RegistriereAsync("kd", "Kanban");
        return welt;
    }

    public AufgabenGesammeltAnlegen Anlegen(Sammelhaken? haken = null) =>
        new(Verbindung, Sammel.Welt.Uhr, Verteiler, Guid.NewGuid, haken ?? Sammelhaken.Keine);

    public Task<Listenanlageergebnis> FuehreAusAsync(AngemeldeterBenutzer benutzer, string json, Sammelhaken? haken = null) =>
        Anlegen(haken).AusfuehrenAsync(benutzer, Encoding.UTF8.GetBytes(json));

    // {"board":"…","aufgaben":[…]} mit fertigem JSON für Kopffelder (ohne Klammern) und die Zeilen.
    public string Koerper(string aufgaben, string kopf = "", string? board = null) =>
        $"{{\"board\":{JsonSerializer.Serialize(board ?? Entwicklung)}{(kopf.Length == 0 ? "" : "," + kopf)},\"aufgaben\":[{aufgaben}]}}";

    public static string Texte(params string[] titel) => string.Join(',', titel.Select(text => JsonSerializer.Serialize(text)));

    public static string Zeilen(int anzahl, string vorsilbe = "Z") => Texte(Enumerable.Range(0, anzahl).Select(stelle => $"{vorsilbe}{stelle}").ToArray());

    public static Listenanlageergebnis.Angelegt Angelegt(Listenanlageergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.TypeOf<Listenanlageergebnis.Angelegt>(), ergebnis.ToString());
        return (Listenanlageergebnis.Angelegt)ergebnis;
    }

    public Task<int> AufgabenAsync() => Datenbank.ZaehleAsync(Verbindung, "SELECT COUNT(*) FROM dbo.Aufgabe;");

    // Die Titel der Spalte „Zu erledigen“ von oben nach unten.
    public async Task<string[]> SpalteVonObenAsync(int spalteId)
    {
        var json = (await Datenbank.LiesWertAsync(Verbindung, $"""
            SELECT (SELECT a.Titel AS t FROM dbo.Platz p JOIN dbo.Aufgabe a ON a.Id = p.AufgabeId WHERE p.SpalteId = {spalteId} ORDER BY p.Position FOR JSON PATH)
            """)) as string;
        if (json is null)
        {
            return [];
        }

        return JsonSerializer.Deserialize<JsonElement>(json).EnumerateArray().Select(zeile => zeile.GetProperty("t").GetString()!).ToArray();
    }

    public async Task<long> LetzteNummerAsync() =>
        (long)(await Datenbank.LiesWertAsync(Verbindung, $"SELECT k.Letzte FROM dbo.Nummernkreis k JOIN dbo.Board b ON b.StandardNummernkreisId = k.Id WHERE b.Slug = '{Entwicklung}';"))!;

    public ValueTask DisposeAsync() => Sammel.DisposeAsync();
}
