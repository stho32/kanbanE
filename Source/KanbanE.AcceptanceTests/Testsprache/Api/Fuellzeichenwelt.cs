using System.Collections.Immutable;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

// Testwelt der Angriffsmatrix F0020 (R00081): der Superadmin (SA), mi (N1, Recht „bearbeiten“ auf „entwicklung“), jb (ohne Recht),
// die Aufgabe entwicklung#1 „Login reparieren“. Beispielzeichen stehen nur als Escape. Gesendet wird der rohe Körper gegen die echte Instanz.
internal sealed class Fuellzeichenwelt(AufgabeAnlegen welt) : IAsyncDisposable
{
    public const string Json = "application/json";
    public const string Klassenweg = "/api/klassen";
    public const string Signaleweg = "/api/signale";
    public const string Anwendungenweg = "/api/anwendungen";
    public const string Personenweg = "/api/personen";
    public const string Benutzerweg = "/api/benutzer";
    public const string Keysweg = "/api/wer/keys";
    public const string Boardsweg = "/api/boards";
    public const string Aufgabenweg = "/api/aufgaben";

    public static ImmutableArray<string> Fuellzeichen { get; } = ["\u115F", "\u1160", "\u3164", "\uFFA0", "\u2800"];

    public static async Task<Fuellzeichenwelt> GegebenAsync(string? logStufe = null)
    {
        var fall = new Fuellzeichenwelt(await AufgabeAnlegen.GegebenMiAufEntwicklungAsync(logStufe));
        try
        {
            var angelegt = await fall.SendeAsync(await fall.MiAsync(), "POST", Aufgabenweg, Koerper(("titel", "Login reparieren"), ("board", AufgabeAnlegen.Board)));
            Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
            return fall;
        }
        catch
        {
            await fall.DisposeAsync();
            throw;
        }
    }

    public string Superadmin => welt.Superadmin;

    public Task<string> MiAsync() => welt.MiAsync();

    public Task<string> JbAsync() => welt.JbAsync();

    public AufgabeAnlegen Welt => welt;

    public Testinstanz Instanz => welt.Instanz;

    public string Verbindung => welt.Testdatenbank;

    public Task<Apiantwort> SendeAsync(string? cookie, string methode, string pfad, string? koerper = null, string? autorisierung = null) =>
        welt.Instanz.SendeAsync(new Apianfrage(new HttpMethod(methode), pfad, koerper, koerper is null ? null : Json, cookie, Autorisierung: autorisierung));

    public static string Koerper(params (string Feld, object? Wert)[] felder) =>
        JsonSerializer.Serialize(felder.ToDictionary(feld => feld.Feld, feld => feld.Wert));

    public async Task<JsonElement> LeseAsync(string? cookie, string pfad)
    {
        var antwort = await SendeAsync(cookie, "GET", pfad);
        Assert.That(antwort.Status, Is.EqualTo(200), $"{pfad}: {antwort.Inhalt}");
        return JsonDocument.Parse(antwort.Inhalt).RootElement.Clone();
    }

    // Alle Textwerte eines Felds in der Lesesicht eines Wegs, in beliebiger Tiefe — der Rücklesebeleg „gespeichert wie erwartet“.
    public async Task<string[]> WerteAsync(string? cookie, string pfad, string feld)
    {
        var wurzel = await LeseAsync(cookie, pfad);
        var werte = new List<string>();
        SammleWerte(wurzel, feld, werte);
        return werte.ToArray();
    }

    // Ein Textfeld auf oberster Ebene der Einzelsicht (die Aufgabe trägt unter „board“ einen eigenen Titel).
    public async Task<string[]> WurzelwertAsync(string? cookie, string pfad, string feld) =>
        [(await LeseAsync(cookie, pfad)).GetProperty(feld).GetString()!];

    private static void SammleWerte(JsonElement element, string feld, List<string> werte)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var eigenschaft in element.EnumerateObject())
                {
                    if (eigenschaft.Name == feld && eigenschaft.Value.ValueKind == JsonValueKind.String)
                    {
                        werte.Add(eigenschaft.Value.GetString()!);
                    }

                    SammleWerte(eigenschaft.Value, feld, werte);
                }

                break;
            case JsonValueKind.Array:
                foreach (var eintrag in element.EnumerateArray())
                {
                    SammleWerte(eintrag, feld, werte);
                }

                break;
        }
    }

    // Die Lesesicht eines Wegs als eine Zeichenkette, um „nichts hat sich verändert“ Byte für Byte zu belegen.
    public async Task<string> SichtAsync(string? cookie, string pfad)
    {
        var antwort = await SendeAsync(cookie, "GET", pfad);
        Assert.That(antwort.Status, Is.EqualTo(200), $"{pfad}: {antwort.Inhalt}");
        return antwort.Inhalt;
    }

    public async Task<string[]> AllesSichtbareAsync()
    {
        var mi = await MiAsync();
        string[] sa = [Klassenweg, Signaleweg, Anwendungenweg, Personenweg, Keysweg];
        var sichten = new List<string>();
        foreach (var pfad in sa)
        {
            sichten.Add(await SichtAsync(Superadmin, pfad));
        }

        sichten.Add(await SichtAsync(mi, "/api/boards/entwicklung"));
        sichten.Add(await SichtAsync(Superadmin, Benutzerweg));
        sichten.Add(await SichtAsync(mi, Keysweg));
        return sichten.ToArray();
    }

    public async Task<long> ZaehleAsync(string sql, params (string Name, object Wert)[] parameter) =>
        Convert.ToInt64(await SkalarAsync(sql, parameter) ?? 0L);

    public async Task<object?> SkalarAsync(string sql, params (string Name, object Wert)[] parameter)
    {
        await using var verbindung = new SqlConnection(Verbindung);
        await verbindung.OpenAsync();
        await using var befehl = new SqlCommand(sql, verbindung);
        foreach (var (name, wert) in parameter)
        {
            befehl.Parameters.AddWithValue(name, wert);
        }

        return await befehl.ExecuteScalarAsync();
    }

    public async Task SetzeAsync(string sql, params (string Name, object Wert)[] parameter)
    {
        await using var verbindung = new SqlConnection(Verbindung);
        await verbindung.OpenAsync();
        await using var befehl = new SqlCommand(sql, verbindung);
        foreach (var (name, wert) in parameter)
        {
            befehl.Parameters.AddWithValue(name, wert);
        }

        var zeilen = await befehl.ExecuteNonQueryAsync();
        Assert.That(zeilen, Is.GreaterThan(0), "der Altwert wurde in der Test-Datenbank gesetzt");
    }

    public async Task<Guid> AufgabeEinsAsync()
    {
        var id = await SkalarAsync("SELECT Id FROM dbo.Aufgabe WHERE Titel = N'Login reparieren';");
        return (Guid)id!;
    }

    public static string Code(Apiantwort antwort) => BenutzerAnlegen.FehlercodeAus(antwort);

    public static string Text(Apiantwort antwort, string feld) => BenutzerAnlegen.TextfeldAus(antwort, feld);

    public static void DannAbgewiesen(Apiantwort antwort, int status, string code, string fall)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), $"{fall}: {antwort.Inhalt}");
        Assert.That(Code(antwort), Is.EqualTo(code), fall);
    }

    public ValueTask DisposeAsync() => welt.DisposeAsync();
}
