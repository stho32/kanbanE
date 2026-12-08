using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Keys;

internal sealed partial class EigeneKeys
{
    public async Task<Anmeldeseite> MeldeMiImBrowserAnAsync(bool dunkel = false, int breite = 1120, bool mitRueckwaertsCache = false,
        string? zeitzone = null)
    {
        var seite = await instanz.StarteAnmeldeseiteAsync(new Darstellung(breite < 600, dunkel, mitRueckwaertsCache, zeitzone));
        try
        {
            await seite.Keys.StellBreiteEinAsync(breite);
            if (mitRueckwaertsCache)
            {
                await seite.Keys.BeobachteWiederherstellungAusDemCacheAsync();
            }

            await seite.OeffneAsync("/");
            await seite.MeldeAnAsync("mi", PersonenApi.EigenesPasswort);
            return seite;
        }
        catch
        {
            await seite.DisposeAsync();
            throw;
        }
    }

    public async Task GegebenMiHatKeysAsync(int anzahl)
    {
        for (var nummer = 1; nummer <= anzahl; nummer++)
        {
            var angelegt = await _api.LegeAnAsync($"Vorhanden {nummer}", mi);
            Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        }
    }

    public async Task<IReadOnlyList<string>> NamenDerKeysVonMiAsync()
    {
        var antwort = await _api.ListeAsync(mi);
        Assert.That(antwort.Status, Is.EqualTo(200));
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty("keys").EnumerateArray().Select(key => key.GetProperty("name").GetString()!).ToArray();
    }

    public async Task<IReadOnlyList<DateTimeOffset>> AnlagezeitenVonMiAsync()
    {
        var antwort = await _api.ListeAsync(mi);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty("keys").EnumerateArray().Select(key => key.GetProperty("angelegtAm").GetDateTimeOffset()).ToArray();
    }

    // Der angezeigte Schlüssel ist ein echter: die Factory weist sich damit ohne Sitzung als mi aus.
    public async Task DannWeistDerAngezeigteSchluesselMiAusAsync(string schluessel)
    {
        var antwort = await _api.FrageWerAsync($"Bearer {schluessel}");
        Assert.That(antwort.Status, Is.EqualTo(200));
        Assert.That(BenutzerAnlegen.TextfeldAus(antwort, "anmeldename"), Is.EqualTo("mi"));
        Assert.That(BenutzerAnlegen.TextfeldAus(antwort, "zugang"), Is.EqualTo("key"));
    }

    public async Task<(string Id, string Bearer)> LegeKeyFuerMiAnAsync(string name)
    {
        var key = await LegeKeyAnAsync(mi, name);
        return (key.Id, key.Bearer);
    }

    public async Task WiderrufeUeberDieApiAsync(string id) =>
        Assert.That((await _api.WiderrufeAsync(id, cookie: mi)).Status, Is.EqualTo(204));

    public async Task DannGiltDerKeyAsync(string bearer, bool giltNoch)
    {
        var antwort = await _api.FrageWerAsync(bearer);
        if (giltNoch)
        {
            PruefeMiMitKey(antwort);
            return;
        }

        ApiKeyApi.PruefeAbgewiesen(antwort, 401, "anmeldung.erforderlich");
    }

    public async Task<IReadOnlyList<string>> WiderrufeneIdsVonMiAsync() =>
        (await LiesListeAsync()).Where(eintrag => eintrag.WiderrufenAm is not null).Select(eintrag => eintrag.Id).ToArray();
}
