using System.Globalization;
using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards;
using KanbanE.BL.Spaltenwechsel;
using KanbanE.BL.IntegrationTests.Aufgaben.Liste;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Spaltenwechsel;

// Testwelt der Spaltenwechsel (I0043, Angriffsmatrix I0043): die Welt der Aufgabenliste (E „Entwicklung“ gehört mi, P „Personal“ und G dem Superadmin, AR archiviert, GL gelöscht; Benutzerarten
// SA, AD, EI, KE, FR) mit den Zugängen, die das Anlegen schreibt, plus Wechsel von Hand mit gewählten Zeitpunkten. Der Agent `entw` handelt über den Key von `ei`.
internal sealed class Wechselwelt : IAsyncDisposable
{
    public const string GeschriebenAm = "2026-12-05T00:00:00+00:00";

    private Wechselwelt(Aufgabenlistenwelt welt, int agentPersonId)
    {
        Welt = welt;
        AgentPersonId = agentPersonId;
    }

    public Aufgabenlistenwelt Welt { get; }
    public int AgentPersonId { get; }
    public string Verbindung => Welt.Verbindung;

    public static async Task<Wechselwelt> AnlegenAsync()
    {
        var welt = await Aufgabenlistenwelt.AnlegenAsync();
        try
        {
            await Datenbank.FuehreAusAsync(welt.Verbindung, "INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm) VALUES (N'entw', N'Entwickler-Agent', 2, SYSDATETIMEOFFSET());");
            var agent = Convert.ToInt32(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT Id FROM dbo.Person WHERE Kuerzel = N'entw'"), CultureInfo.InvariantCulture);
            return new Wechselwelt(welt, agent);
        }
        catch
        {
            await welt.DisposeAsync();
            throw;
        }
    }

    public int Spalte(Board board, string name) => Boardwelt.Spalte(board, name).Id;

    // Ein Wechsel von Hand: Zeitpunkt als Text mit Versatz, GeschriebenAm fest danach; die Nummer vergibt die Folge der Datenbank.
    public Task FuegeWechselEinAsync(Board board, Guid aufgabe, int? von, int nach, string zeitpunkt, AngemeldeterBenutzer benutzer, int? personId, bool nachgetragen = false) =>
        Datenbank.FuehreAusAsync(Verbindung, $"""
            INSERT INTO dbo.Spaltenwechsel (Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId, AufgabeId, BoardId, VonSpalteId, NachSpalteId)
                 VALUES ('{zeitpunkt}', '{GeschriebenAm}', {(nachgetragen ? 1 : 0)}, {benutzer.Id}, {(personId is int id ? id.ToString(CultureInfo.InvariantCulture) : "NULL")}, '{aufgabe}', {board.Id},
                         {(von is int v ? v.ToString(CultureInfo.InvariantCulture) : "NULL")}, {nach});
            """);

    // Viele Wechsel mit demselben Zeitpunkt in einer Anweisung (die Nummern vergibt die Folge).
    public Task FuegeVieleEinAsync(Board board, Guid aufgabe, int nach, string zeitpunkt, AngemeldeterBenutzer benutzer, int anzahl) =>
        Datenbank.FuehreAusAsync(Verbindung, $"""
            INSERT INTO dbo.Spaltenwechsel (Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId, AufgabeId, BoardId, VonSpalteId, NachSpalteId)
                 SELECT TOP ({anzahl}) '{zeitpunkt}', '{GeschriebenAm}', 0, {benutzer.Id}, {benutzer.EigenePersonId}, '{aufgabe}', {board.Id}, NULL, {nach}
                   FROM sys.all_objects a
                  CROSS JOIN sys.all_objects b;
            """);

    public Task<Wechselergebnis> LiesAsync(AngemeldeterBenutzer benutzer, string slug, params (string Name, string Wert)[] paare) =>
        new SpaltenwechselLesen(Verbindung).AusfuehrenAsync(benutzer, slug, Aufgabenlistenwelt.Werte(paare));

    public async Task<Wechselergebnis.Gelesen> GelesenAsync(AngemeldeterBenutzer benutzer, string slug, params (string Name, string Wert)[] paare)
    {
        var ergebnis = await LiesAsync(benutzer, slug, paare);
        Assert.That(ergebnis, Is.TypeOf<Wechselergebnis.Gelesen>(), "Ergebnis " + ergebnis);
        return (Wechselergebnis.Gelesen)ergebnis;
    }

    // Alle Seiten nacheinander; jede Nummer darf nur einmal kommen.
    public async Task<(IReadOnlyList<Spaltenwechselzeile> Zeilen, IReadOnlyList<int> Seitengroessen)> AlleAsync(AngemeldeterBenutzer benutzer, string slug, int limit,
        int hoechstensSeiten = 1000, params (string Name, string Wert)[] filter)
    {
        var alle = new List<Spaltenwechselzeile>();
        var groessen = new List<int>();
        string? nach = null;
        for (var seitennummer = 0; seitennummer < hoechstensSeiten; seitennummer++)
        {
            var paare = filter.Append(("limit", limit.ToString(CultureInfo.InvariantCulture))).ToList();
            if (nach is not null)
            {
                paare.Add(("nach", nach));
            }

            var seite = (await GelesenAsync(benutzer, slug, [.. paare])).Seite;
            alle.AddRange(seite.Wechsel);
            groessen.Add(seite.Wechsel.Count);
            Assert.That(seite.Wechsel.Count, Is.LessThanOrEqualTo(limit));
            if (seite.Weiter is null)
            {
                break;
            }

            nach = seite.Weiter.AlsText();
        }

        Assert.That(alle.Select(zeile => zeile.Nr), Is.Unique, "kein Wechsel doppelt");
        return (alle, groessen);
    }

    // Das Recht von ei auf E entziehen und zurückgeben (Rechteentzug zwischen zwei Seiten).
    public Task EntzieheEiAsync() => Datenbank.FuehreAusAsync(Verbindung, $"DELETE FROM dbo.BoardRecht WHERE BoardId = {Welt.E.Id} AND BenutzerId = {Welt.Ei.Id};");

    public Task GibEiZurueckAsync() => Datenbank.FuehreAusAsync(Verbindung,
        $"INSERT INTO dbo.BoardRecht (BoardId, BenutzerId, Stufe, StufeSeit) VALUES ({Welt.E.Id}, {Welt.Ei.Id}, {(byte)KanbanE.BL.Boards.Rechte.Boardstufe.Eingeladen}, SYSDATETIMEOFFSET());");

    public ValueTask DisposeAsync() => Welt.DisposeAsync();
}
