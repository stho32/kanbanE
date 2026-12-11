using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testsprache.Keys;

internal sealed partial class EigeneKeys
{
    public async Task DannZeigtDieListeDieGespeichertePersonUndDieMinuteAsync()
    {
        var factory = await LegeKeyAnAsync(mi, "factory");
        var sensor = await LegeKeyAnAsync(mi, "sensor");
        var minute = new DateTimeOffset(2026, 12, 8, 10, 34, 0, TimeSpan.FromHours(1));
        await using var verbindung = new SqlConnection(datenbank.Verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            UPDATE dbo.ApiKey
               SET ZuletztBenutztAm = @Minute,
                   ZuletztAlsPersonId = (SELECT Id FROM dbo.Person WHERE Kuerzel = N'jb')
             WHERE KeyId = @KeyId;
            """;
        befehl.Parameters.AddWithValue("@Minute", minute);
        befehl.Parameters.AddWithValue("@KeyId", Guid.Parse(factory.Id));
        Assert.That(await befehl.ExecuteNonQueryAsync(), Is.EqualTo(1));

        var factoryEintrag = await LiesKeyAsync(mi, factory.Id);
        PruefeNutzung(factoryEintrag, "jb", minute, minute);
        var zeitangabe = factoryEintrag.GetProperty("zuletztBenutztAm");
        Assert.That(zeitangabe.GetDateTimeOffset().Offset, Is.EqualTo(minute.Offset));
        Assert.That(zeitangabe.GetString(), Does.EndWith("+01:00"));
        PruefeNieBenutzt(await LiesKeyAsync(mi, sensor.Id));
        await PruefeNutzungInDerApiBeschreibungAsync();
    }

    public async Task DannSiehtNurMiDieLetzteNutzungAsync()
    {
        var factory = await LegeKeyAnAsync(mi, "factory");
        var sensor = await LegeKeyAnAsync(mi, "sensor");
        var agent = await LegeKeyAnAsync(jb, "agent");
        PruefeNieBenutzt(await LiesKeyAsync(mi, factory.Id));
        var fruehestens = LaufendeMinute();
        PruefeMiMitKey(await _api.FrageWerAsync(factory.Bearer));
        var spaetestens = LaufendeMinute();

        PruefeNutzung(await LiesKeyAsync(mi, factory.Id), "mi", fruehestens, spaetestens);
        PruefeNieBenutzt(await LiesKeyAsync(mi, sensor.Id));
        await PruefeNutzungInDerApiBeschreibungAsync();
        var andereKeys = await LiesKeysAsync(jb);
        Assert.That(andereKeys.Select(eintrag => eintrag.GetProperty("id").GetString()), Is.EqualTo(new[] { agent.Id }));
        PruefeNieBenutzt(andereKeys.Single());
        Assert.That(await LiesKeysAsync(superadmin), Is.Empty);
    }

    public async Task DannZaehlenSitzungsUndPasswortpflichtAlsNutzungAsync()
    {
        var sensor = await LegeKeyAnAsync(mi, "sensor");
        var agent = await LegeKeyAnAsync(jb, "agent");
        ApiKeyApi.PruefeAbgewiesen(await _api.FrageWerAsync("Bearer falsch"), 401, "anmeldung.erforderlich");
        var nieVergeben = "Bearer kbe_" + new string('A', 43);
        ApiKeyApi.PruefeAbgewiesen(await _api.FrageWerAsync(nieVergeben), 401, "anmeldung.erforderlich");
        PruefeNieBenutzt(await LiesKeyAsync(mi, sensor.Id));
        PruefeNieBenutzt(await LiesKeyAsync(jb, agent.Id));

        var vorher = LaufendeMinute();
        var abgewiesen = await _api.RufeKeyPfadAsync("GET", ApiKeyApi.Keys, null, sensor.Bearer);
        var nachher = LaufendeMinute();
        ApiKeyApi.PruefeAbgewiesen(abgewiesen, 403, "anmeldung.sitzung-erforderlich");
        using var fehler = JsonDocument.Parse(abgewiesen.Inhalt);
        Assert.That(fehler.RootElement.EnumerateObject().Select(feld => feld.Name), Is.EqualTo(new[] { "fehler" }));
        PruefeNutzung(await LiesKeyAsync(mi, sensor.Id), null, vorher, nachher);

        await Passwortpflichtsetzer.SetzeBeiBestehenderSitzungAsync(datenbank.Verbindungszeichenfolge, "jb");
        var vorPasswortpflicht = LaufendeMinute();
        var passwortpflicht = await _api.RufeKeyPfadAsync("GET", PersonenApi.Listenweg, null, agent.Bearer);
        var nachPasswortpflicht = LaufendeMinute();
        ApiKeyApi.PruefeAbgewiesen(passwortpflicht, 403, "passwort.wechsel-erforderlich");
        var wechsel = PasswortaenderungApi.Aenderung(jb, PersonenApi.EigenesPasswort, "Geaendert-fuer-die-Key-Nutzung", null, null);
        Assert.That((await instanz.SendeAsync(wechsel)).Status, Is.EqualTo(204));
        PruefeNutzung(await LiesKeyAsync(jb, agent.Id), null, vorPasswortpflicht, nachPasswortpflicht);
    }

    public async Task DannBleibtDieNutzungNachDemWiderrufErhaltenAsync()
    {
        var factory = await LegeKeyAnAsync(mi, "factory");
        var vorher = LaufendeMinute();
        PruefeMiMitKey(await _api.FrageWerAsync(factory.Bearer));
        var nachher = LaufendeMinute();
        var davor = await LiesKeyAsync(mi, factory.Id);
        PruefeNutzung(davor, "mi", vorher, nachher);

        await WiderrufeUeberDieApiAsync(factory.Id);
        await DannGiltDerKeyAsync(factory.Bearer, false);

        var danach = await LiesKeyAsync(mi, factory.Id);
        Assert.That(danach.GetProperty("widerrufenAm").TryGetDateTimeOffset(out _), Is.True);
        Assert.That(danach.GetProperty("zuletztBenutztAm").GetDateTimeOffset(),
            Is.EqualTo(davor.GetProperty("zuletztBenutztAm").GetDateTimeOffset()));
        PruefeNutzung(danach, "mi", vorher, nachher);
    }

    public async Task DannZeigtDieListeDasNeueKuerzelAsync()
    {
        var factory = await LegeKeyAnAsync(mi, "factory");
        var vorher = LaufendeMinute();
        PruefeMiMitKey(await _api.FrageWerAsync(factory.Bearer));
        var nachher = LaufendeMinute();
        var alterStand = await LiesKeyAsync(mi, factory.Id);
        PruefeNutzung(alterStand, "mi", vorher, nachher);

        var wechsel = KuerzelApi.Wechsel("mi", KuerzelApi.Bestaetigt("mia"), superadmin);
        Assert.That((await instanz.SendeAsync(wechsel)).Status, Is.EqualTo(200));

        var neuerStand = await LiesKeyAsync(mi, factory.Id);
        Assert.That(neuerStand.GetProperty("zuletztBenutztAm").GetDateTimeOffset(),
            Is.EqualTo(alterStand.GetProperty("zuletztBenutztAm").GetDateTimeOffset()));
        PruefeNutzung(neuerStand, "mia", vorher, nachher);
    }

    private static void PruefeNieBenutzt(JsonElement key)
    {
        Assert.That(key.TryGetProperty("zuletztBenutztAm", out var zeit), Is.True, "Die Liste nennt die Nutzung auch bei Altkeys.");
        Assert.That(zeit.ValueKind, Is.EqualTo(JsonValueKind.Null));
        Assert.That(key.GetProperty("zuletztAls").ValueKind, Is.EqualTo(JsonValueKind.Null));
    }

    private static (string Name, string Wert)[] KeyfelderOhneNutzung(JsonElement key)
    {
        var stammdaten = key.EnumerateObject().Where(feld => feld.Name is not ("zuletztBenutztAm" or "zuletztAls"));
        return stammdaten.Select(feld => (feld.Name, feld.Value.GetRawText())).ToArray();
    }

    private async Task PruefeNutzungInDerApiBeschreibungAsync()
    {
        var dokument = await new BeschreibungApi(instanz).DokumentAsync();
        var schema = dokument.GetProperty("paths").GetProperty(ApiKeyApi.Keys).GetProperty("get")
            .GetProperty("responses").GetProperty("200").GetProperty("content").GetProperty("application/json").GetProperty("schema");
        var formen = dokument.GetProperty("components").GetProperty("schemas");
        var liste = GeloestesSchema(formen, schema);
        var eintrag = liste.GetProperty("properties").GetProperty("keys").GetProperty("items");
        var felder = GeloestesSchema(formen, eintrag).GetProperty("properties");
        Assert.That(felder.TryGetProperty("zuletztBenutztAm", out _), Is.True);
        Assert.That(felder.TryGetProperty("zuletztAls", out _), Is.True);
    }

    private static JsonElement GeloestesSchema(JsonElement formen, JsonElement schema)
    {
        var istVerweis = schema.TryGetProperty("$ref", out var verweis);
        if (istVerweis)
        {
            return formen.GetProperty(verweis.GetString()!.Split('/')[^1]);
        }

        return schema;
    }

    // kuerzel null: nur abgewiesene Aufrufe nach gültigem Key — der Zeitpunkt steht, die Person bleibt leer (R00111 K15, PO 7).
    private static void PruefeNutzung(JsonElement key, string? kuerzel, DateTimeOffset vorher, DateTimeOffset nachher)
    {
        Assert.That(key.TryGetProperty("zuletztBenutztAm", out var zeit), Is.True);
        Assert.That(zeit.ValueKind, Is.EqualTo(JsonValueKind.String));
        Assert.That(zeit.TryGetDateTimeOffset(out var minute), Is.True);
        Assert.That(minute.Ticks % TimeSpan.TicksPerMinute, Is.Zero);
        Assert.That(minute, Is.InRange(vorher, nachher));
        var person = key.GetProperty("zuletztAls");
        if (kuerzel is null)
        {
            Assert.That(person.ValueKind, Is.EqualTo(JsonValueKind.Null), "eine Abweisung ändert die Person nie");
            return;
        }

        Assert.That(person.GetProperty("kuerzel").GetString(), Is.EqualTo(kuerzel));
        Assert.That(person.GetProperty("art").GetString(), Is.EqualTo("human"));
    }

    private async Task<JsonElement> LiesKeyAsync(string cookie, string id)
    {
        var keys = await LiesKeysAsync(cookie);
        return keys.Single(eintrag => eintrag.GetProperty("id").GetString() == id);
    }

    private async Task<JsonElement[]> LiesKeysAsync(string cookie)
    {
        var antwort = await _api.ListeAsync(cookie);
        Assert.That(antwort.Status, Is.EqualTo(200));
        using var json = JsonDocument.Parse(antwort.Inhalt);
        return json.RootElement.GetProperty("keys").EnumerateArray().Select(eintrag => eintrag.Clone()).ToArray();
    }

    private static DateTimeOffset LaufendeMinute()
    {
        var jetzt = DateTimeOffset.UtcNow;
        return jetzt.AddTicks(-(jetzt.Ticks % TimeSpan.TicksPerMinute));
    }
}
