using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Eingeladener;

internal sealed record Aufruf(string Pfad, string? Koerper);

// Das frische Board eines Falls: mi ist Administratorin, jb nur eingeladen, eine Aufgabe liegt in der ersten Spalte. Was ein Weg als Ziel
// braucht (Spalte, Teilaufgabe, Termin, Klasse, Recht, Bindung), legt mi über die Wege der Anwendung an.
internal sealed class Wegziel(Eingeladenenwelt welt, string slug, Guid aufgabe)
{
    public string Slug => slug;

    public Guid Aufgabe => aufgabe;

    public string Aufgabenpfad => $"/api/aufgaben/{aufgabe}";

    public async Task<int> SpalteAsync(int nummer) =>
        await Datenbankleser.LiesIntAsync(welt.Verbindung, $"""
            SELECT Id FROM dbo.Spalte WHERE BoardId = (SELECT Id FROM dbo.Board WHERE Slug = N'{slug}') ORDER BY Id OFFSET {nummer - 1} ROWS FETCH NEXT 1 ROWS ONLY;
            """);

    public async Task LegeAuchAufAsync(string anderesBoard)
    {
        var spalte = await Datenbankleser.TextAsync(welt.Verbindung, $"SELECT TOP 1 s.Name FROM dbo.Spalte s JOIN dbo.Board b ON b.Id = s.BoardId WHERE b.Slug = N'{anderesBoard}' ORDER BY s.Id;");
        await Zweitplatz.PlatziereAuchAsync(welt.Verbindung, aufgabe, anderesBoard, spalte);
    }

    public async Task<JsonElement> ReicheAsync(string methode, string pfad, string? koerper)
    {
        var antwort = await welt.RufeAlsMiAsync(methode, pfad, koerper);
        Assert.That(antwort.Status, Is.InRange(200, 299), $"Vorbereitung {methode} {pfad}: {antwort.Inhalt}");
        var hatInhalt = antwort.Inhalt.Length > 0;
        if (!hatInhalt)
        {
            return default;
        }

        return JsonDocument.Parse(antwort.Inhalt).RootElement.Clone();
    }

    public async Task<(Guid Id, int Version)> LegeTeilaufgabeAnAsync(string text)
    {
        var id = Guid.NewGuid();
        var angelegt = await ReicheAsync("POST", Aufgabenpfad + "/teilaufgaben", Eingeladenenwelt.Koerper(new { id, text }));
        return (id, angelegt.GetProperty("version").GetInt32());
    }

    // Eine zweite Aufgabe auf demselben Board: das sichtbare Gegenstück für „braucht“ und „verwandt“ (I0109), damit der Eingeladene am Recht scheitert und nicht an der Sicht.
    public async Task<Guid> LegeAndereAufgabeAnAsync()
    {
        var angelegt = await ReicheAsync("POST", "/api/aufgaben", Eingeladenenwelt.Koerper(new { titel = "Gegenstück", board = slug }));
        return angelegt.GetProperty("id").GetGuid();
    }
}
