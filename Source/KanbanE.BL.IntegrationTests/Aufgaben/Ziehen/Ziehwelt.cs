using KanbanE.BL.Aufgaben.Reservierung;
using KanbanE.BL.Aufgaben.Ziehen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Aufgaben.Reservierung;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Ziehen;

// Testwelt aus A00166 „Erster Test“: Board „Entwicklung“ mit „Zu erledigen“ (A, B, C in dieser Folge von oben), „In Arbeit“ (leer), „Erledigt“. Die Benutzer sind die der Reservierungswelt.
internal sealed class Ziehwelt : IAsyncDisposable
{
    private Ziehwelt(Reservierungswelt welt, Guid a, Guid b, Guid c)
    {
        Welt = welt;
        A = a;
        B = b;
        C = c;
    }

    public Reservierungswelt Welt { get; }

    public Guid A { get; }

    public Guid B { get; }

    public Guid C { get; }

    public string Slug => Welt.Lese.Entwicklung.Slug;

    public static async Task<Ziehwelt> AnlegenAsync()
    {
        var welt = await Reservierungswelt.AnlegenAsync();
        try
        {
            await Datenbank.FuehreAusAsync(welt.Verbindung, $"DELETE FROM dbo.Platz WHERE BoardId = {welt.Lese.Entwicklung.Id};");
            var a = await welt.Lese.LegeAnAsync(welt.Lese.Entwicklung, "A", "Zu erledigen");
            var b = await welt.Lese.LegeAnAsync(welt.Lese.Entwicklung, "B", "Zu erledigen");
            var c = await welt.Lese.LegeAnAsync(welt.Lese.Entwicklung, "C", "Zu erledigen");
            var fall = new Ziehwelt(welt, a, b, c);
            await fall.OrdneAsync(a, b, c);
            return fall;
        }
        catch
        {
            await welt.DisposeAsync();
            throw;
        }
    }

    public AufgabeZiehen Ziehen(Zughaken? haken = null, IZugregeln? regeln = null) =>
        new(Welt.Verbindung, Welt.Uhr, Welt.Verteiler, haken ?? Zughaken.Keine, regeln ?? new KeineZugregeln(), new ReservierungRepository());

    public Task<Ziehergebnis> ZiehtAsync(AngemeldeterBenutzer benutzer, string von, string? nach, string? instanz, string? slug = null, Zughaken? haken = null) =>
        Ziehen(haken).AusfuehrenAsync(benutzer, slug ?? Slug, new Ziehanfrage(von, nach), Reservierungswelt.Kennung(instanz));

    // Legt die Karten in der angegebenen Folge von oben in „Zu erledigen“.
    public async Task OrdneAsync(params Guid[] karten)
    {
        for (var i = 0; i < karten.Length; i++)
        {
            await Datenbank.FuehreAusAsync(Welt.Verbindung, $"UPDATE dbo.Platz SET Position = {(i + 1) * 1024L} WHERE AufgabeId = '{karten[i]}' AND BoardId = {Welt.Lese.Entwicklung.Id};");
        }
    }

    public async Task<string> SpalteAsync(Guid karte) =>
        (string)(await Datenbank.LiesWertAsync(Welt.Verbindung, $"""
            SELECT s.Name
              FROM dbo.Platz p
              JOIN dbo.Spalte s ON s.Id = p.SpalteId
             WHERE p.AufgabeId = '{karte}' AND p.BoardId = {Welt.Lese.Entwicklung.Id};
            """))!;

    public async Task<string> ObersteAsync(string spalte) =>
        (string)(await Datenbank.LiesWertAsync(Welt.Verbindung, $"""
            SELECT TOP (1) a.Titel
              FROM dbo.Platz p
              JOIN dbo.Spalte s ON s.Id = p.SpalteId
              JOIN dbo.Aufgabe a ON a.Id = p.AufgabeId
             WHERE s.Name = N'{spalte}' AND p.BoardId = {Welt.Lese.Entwicklung.Id}
             ORDER BY p.Position;
            """))!;

    public Task<int> StandAsync(Guid karte) => Datenbank.ZaehleAsync(Welt.Verbindung, $"SELECT Version FROM dbo.Aufgabe WHERE Id = '{karte}';");

    public Task<int> ZustaendigeAsync(Guid karte) => Datenbank.ZaehleAsync(Welt.Verbindung, $"SELECT COUNT(*) FROM dbo.AufgabeZustaendige WHERE AufgabeId = '{karte}';");

    public Task<int> WechselAsync() => Datenbank.ZaehleAsync(Welt.Verbindung, "SELECT COUNT(*) FROM dbo.Spaltenwechsel;");

    public ValueTask DisposeAsync() => Welt.DisposeAsync();
}
