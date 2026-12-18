using KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testsprache.Boards;

// R00165 (I0074, F0153): „Entwicklung“ mit mi (administrator), tk (bearbeiten) und jb (eingeladen); Reservierungen entstehen in der Test-Datenbank (die Wege dafür prüft der API-Test),
// ein Weckruf aus einer Änderung der Karte über die API.
internal sealed class Reservierungen(Rechtevergabe rechte) : IAsyncDisposable
{
    private readonly Spaltenlage _lage = new(rechte);

    public static async Task<Reservierungen> GegebenAsync()
    {
        var rechte = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        try
        {
            await rechte.GegebenHatAsync("tk", "bearbeiten");
            await rechte.GegebenHatAsync("jb", "eingeladen");
            return new Reservierungen(rechte);
        }
        catch
        {
            await rechte.DisposeAsync();
            throw;
        }
    }

    public Task<Guid> GegebenKarteAsync(string titel) => _lage.GegebenKarteAsync(Spaltenlage.Offen, titel);

    public Task<Anmeldeseite> WennOeffnetAsync(string person, int breite = 1280, bool dunkel = false) => _lage.WennEntwicklungOeffnetAsync(person, breite, dunkel);

    public async Task<DateTimeOffset> GegebenReserviertAsync(Guid karte, string instanz, TimeSpan vorJetzt)
    {
        var beginn = DateTimeOffset.UtcNow - vorJetzt;
        await FuehreAusAsync("""
            INSERT INTO dbo.AufgabeReservierung (AufgabeId, BenutzerId, PersonId, Instanz, Beginn)
                 SELECT @Aufgabe, b.Id, b.PersonId, @Instanz, @Beginn
                   FROM dbo.Benutzer b
                  WHERE b.Anmeldename = N'tom';
            """, ("@Aufgabe", karte), ("@Instanz", instanz), ("@Beginn", beginn));
        return beginn;
    }

    public Task UebernimmtAsync(Guid karte, string instanz, TimeSpan vorJetzt) => FuehreAusAsync(
        "UPDATE dbo.AufgabeReservierung SET Instanz = @Instanz, Beginn = @Beginn WHERE AufgabeId = @Aufgabe;",
        ("@Aufgabe", karte), ("@Instanz", instanz), ("@Beginn", DateTimeOffset.UtcNow - vorJetzt));

    public Task BenenneTomAsync(string name, string kuerzel) => FuehreAusAsync(
        "UPDATE dbo.Person SET Name = @Name, Kuerzel = @Kuerzel WHERE Id = (SELECT PersonId FROM dbo.Benutzer WHERE Anmeldename = N'tom');", ("@Name", name), ("@Kuerzel", kuerzel));

    public Task BenenneKarteAsync(Guid karte, string titel) => FuehreAusAsync("UPDATE dbo.Aufgabe SET Titel = @Titel WHERE Id = @Aufgabe;", ("@Titel", titel), ("@Aufgabe", karte));

    public async Task<int> ZeilenAsync() => await Datenbankleser.LiesIntAsync(rechte.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeReservierung");

    // Ändert die Karte über die API: das ist der Weckruf `aufgabe.geaendert`, den die offene Sicht ohne Neuladen verarbeitet.
    public async Task WeckeAsync(Guid karte, string titel)
    {
        var antwort = await new AufgabeApi(rechte.Instanz).RufeKennungMitMethodeAsync(HttpMethod.Patch, rechte.Cookie("mi"), karte.ToString("D"), System.Text.Json.JsonSerializer.Serialize(new { titel }));
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
    }

    public ValueTask DisposeAsync() => rechte.DisposeAsync();

    private async Task FuehreAusAsync(string sql, params (string Name, object Wert)[] parameter)
    {
        await using var verbindung = new SqlConnection(rechte.Verbindung);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        foreach (var (name, wert) in parameter)
        {
            befehl.Parameters.AddWithValue(name, wert);
        }

        await befehl.ExecuteNonQueryAsync();
    }
}
