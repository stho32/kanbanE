using System.Globalization;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testsprache.Keys;

// R00107 (I0238): Hilfen für den Ereignisstrom mit Key — der rohe Leser des Treibers, Zeiten als Mechanismus (Herzschläge vor dem Ende), nie als Pause.
internal sealed partial class KeyAufrufe
{
    public const string StromPfad = "/api/ereignisse?board=entwicklung";
    private const int Stromfrist = 90;
    private const string Herzschlag = "herzschlag";
    private const string Passwortvonkb = "kb-passwort-0815";
    private static readonly string ErfundenerKey = "Bearer kbe_" + new string('A', 43);

    public static IReadOnlyDictionary<string, string> Takt(int sekunden) =>
        new Dictionary<string, string> { ["KANBANE_HERZSCHLAG"] = sekunden.ToString(CultureInfo.InvariantCulture) };

    private Task<Stromoeffnung> OeffneStromAsync(string? bearer, string? cookie, string pfad = StromPfad) =>
        Instanz.OeffneStromAsync(pfad, cookie, bearer, Stromfrist);

    private static async Task<Stromteil> LiesEreignisAsync(Stromoeffnung strom)
    {
        while (true)
        {
            var teil = await strom.LiesNaechstenAsync();
            Assert.That(teil, Is.Not.Null, "der Strom endete, bevor das Ereignis kam");
            if (teil!.Art != Herzschlag)
            {
                return teil;
            }
        }
    }

    private static async Task LiesHerzschlagAsync(Stromoeffnung strom)
    {
        var teil = await strom.LiesNaechstenAsync();
        Assert.That(teil?.Art, Is.EqualTo(Herzschlag), "ein laufender Strom liefert als Nächstes einen Herzschlag");
    }

    private static async Task<List<Stromteil>> LiesBisZumEndeAsync(Stromoeffnung strom)
    {
        var teile = new List<Stromteil>();
        while (await strom.LiesNaechstenAsync() is { } teil)
        {
            teile.Add(teil);
        }

        return teile;
    }

    private static void PruefeWeckruf(string daten, string art)
    {
        using var dokument = JsonDocument.Parse(daten);
        var wurzel = dokument.RootElement;
        foreach (var feld in new[] { "id", "art", "board", "zeit" })
        {
            Assert.That(wurzel.TryGetProperty(feld, out _), Is.True, $"Feld {feld} in {daten}");
        }

        Assert.That(wurzel.GetProperty("art").GetString(), Is.EqualTo(art));
        Assert.That(wurzel.GetProperty("board").GetString(), Is.EqualTo(AufgabeAnlegen.Board));
    }

    private static IEnumerable<string> OhneDatum(IEnumerable<string> kopfzeilen) =>
        kopfzeilen.Where(zeile => !zeile.StartsWith("date:", StringComparison.Ordinal) && !zeile.StartsWith("x-", StringComparison.Ordinal));

    private async Task WiderrufeAsync(string name)
    {
        var antwort = await _keys.WiderrufeAsync((await KeyIdAsync(name)).ToString(), cookie: await MiAsync());
        Assert.That(antwort.Status, Is.EqualTo(204), antwort.Inhalt);
    }

    private async Task<string> LegeKeyUndWiderrufeAsync(string name)
    {
        var bearer = "Bearer " + BenutzerAnlegen.TextfeldAus(await LegeKeyAnAsync(name, await MiAsync()), "schluessel");
        await WiderrufeAsync(name);
        return bearer;
    }

    private async Task<string> LegeKeyDesGeloeschtenAsync()
    {
        var bearer = await LegeBenutzerOhneRechtMitKeyAnAsync("gl");
        var geloescht = await Instanz.SendeAsync(BenutzerverwaltungApi.Loeschen("gl", Superadmin));
        Assert.That(geloescht.Status, Is.EqualTo(200), geloescht.Inhalt);
        return bearer;
    }

    private async Task<string> LegeBenutzerOhneRechtMitKeyAnAsync(string anmeldename)
    {
        await Benutzeranlage.LegeAnAsync(_welt.Testdatenbank, anmeldename, Passwortvonkb);
        var cookie = await AngemeldetAlsAsync(anmeldename);
        return "Bearer " + BenutzerAnlegen.TextfeldAus(await LegeKeyAnAsync(anmeldename + "-key", cookie), "schluessel");
    }

    private Task<string> AngemeldetAlsAsync(string anmeldename) => EingerichteteInstanz.MeldeAnAsync(Instanz, anmeldename, Passwortvonkb);

    private async Task<Guid> KeyIdAsync(string name) =>
        (Guid)(await LiesSkalarAsync("SELECT KeyId FROM dbo.ApiKey WHERE Name = @Name;", name))!;

    private async Task<DateTimeOffset?> LiesNutzungAsync(string name)
    {
        var wert = await LiesSkalarAsync("SELECT ZuletztBenutztAm FROM dbo.ApiKey WHERE Name = @Name;", name);
        if (wert is null or DBNull)
        {
            return null;
        }

        return (DateTimeOffset)wert;
    }

    private async Task SetzeNutzungAsync(string name, DateTimeOffset zeit)
    {
        await using var verbindung = new SqlConnection(_welt.Testdatenbank);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "UPDATE dbo.ApiKey SET ZuletztBenutztAm = @Zeit WHERE Name = @Name;";
        befehl.Parameters.AddWithValue("@Zeit", zeit);
        befehl.Parameters.AddWithValue("@Name", name);
        Assert.That(await befehl.ExecuteNonQueryAsync(), Is.EqualTo(1));
    }

    private async Task<object?> LiesSkalarAsync(string sql, string name)
    {
        await using var verbindung = new SqlConnection(_welt.Testdatenbank);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        befehl.Parameters.AddWithValue("@Name", name);
        return await befehl.ExecuteScalarAsync();
    }
}
