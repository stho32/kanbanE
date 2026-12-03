using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

// R00061 K1, K2, K4: die einzeiligen Felder der Verwaltung über den API-Treiber, gesendet als Superadmin.
internal sealed class Einzeilerfelder(BenutzerAnlegen anlegen) : IAsyncDisposable
{
    private const string Json = "application/json";
    public const string Personenweg = "/api/personen";
    public const string Benutzerweg = "/api/benutzer";
    public const string Keysweg = ApiKeyApi.Keys;
    public const string Anwendungsweg = "/api/anwendungen";

    public static async Task<Einzeilerfelder> GegebenDerSuperadminAsync() =>
        new(await BenutzerAnlegen.GegebenDerAngemeldeteSuperadminUndMiAsync());

    public Task<Apiantwort> WennDerSuperadminSendetAsync(string methode, string pfad, string koerper) =>
        anlegen.Instanz.SendeAsync(new Apianfrage(new HttpMethod(methode), pfad, koerper, Json, anlegen.CookieDesSuperadmins));

    public async Task<string> LesesichtAsync(string pfad)
    {
        var antwort = await anlegen.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, pfad, Cookie: anlegen.CookieDesSuperadmins));
        Assert.That(antwort.Status, Is.EqualTo(200), $"{pfad}: {antwort.Inhalt}");
        return antwort.Inhalt;
    }

    public int AnzahlFehlgeschlagenerAnfragen() =>
        anlegen.Instanz.Konsolenprotokoll().Count(zeile => zeile.Ereignis == "anfrage.fehlgeschlagen");

    public Task<int> AnzahlPersonenAsync() => anlegen.AnzahlPersonenAsync();

    public Task<int> AnzahlBenutzerAsync() => anlegen.AnzahlBenutzerAsync();

    public async Task<int> AnzahlKeysAsync()
    {
        using var liste = JsonDocument.Parse(await LesesichtAsync(Keysweg));
        return liste.RootElement.GetProperty("keys").GetArrayLength();
    }

    public static void DannAbgewiesen(Apiantwort antwort, string code, string fall)
    {
        Assert.That(antwort.Status, Is.EqualTo(400), $"{fall}: {antwort.Inhalt}");
        Assert.That(BenutzerAnlegen.FehlercodeAus(antwort), Is.EqualTo(code), fall);
    }

    public static string DannAngenommenMitName(Apiantwort antwort, int status, string feld)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
        return BenutzerAnlegen.TextfeldAus(antwort, feld);
    }

    // U+FFFE kommt als JSON-Escape oder als rohe Bytes EF BF BE; in den Quelltext schreiben wir ihn nie hinein (Testadapter ersetzt ihn).
    public const char Nichtzeichen = (char)0xFFFE;

    public static (string Gesendet, string Erwartet)[] Nichtzeichenfaelle(bool alsEscape)
    {
        var marke = alsEscape ? "\\ufffe" : Nichtzeichen.ToString();
        return
        [
            ("a" + marke, "a" + Nichtzeichen),
            (marke + "Alpha", Nichtzeichen + "Alpha"),
            ("Cafe\\u0301" + marke, "Caf\u00E9" + Nichtzeichen)
        ];
    }

    public ValueTask DisposeAsync() => anlegen.DisposeAsync();
}
