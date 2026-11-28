using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Boards;

internal sealed class BoardAnlegen(AnmeldenUndAbmelden anmeldung) : IAsyncDisposable
{
    public static async Task<BoardAnlegen> GegebenMiOhneBoardAsync() => new(await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync());

    public Task<Anmeldeseite> GegebenMiImBrowserAsync(Darstellung? darstellung = null) =>
        GegebenImBrowserAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi, darstellung);

    public Task<Anmeldeseite> GegebenDerSuperadminImBrowserAsync() =>
        GegebenImBrowserAsync("superadmin", SuperadminFestlegen.Beispielpasswort, null);

    private async Task<Anmeldeseite> GegebenImBrowserAsync(string anmeldename, string passwort, Darstellung? darstellung)
    {
        var seite = await anmeldung.WennEinMenschDieOberflaecheOeffnetAsync("/", darstellung);
        try
        {
            await seite.MeldeAnAsync(anmeldename, passwort);
            return seite;
        }
        catch
        {
            await seite.DisposeAsync();
            throw;
        }
    }

    public async Task WennMiImUmschalterAnlegtAsync(Boardumschalter umschalter, string titel)
    {
        await umschalter.OeffneAnlegenAsync(titel);
        await umschalter.SendeAsync();
    }

    public async Task<Apiantwort> WennMiPerApiAnlegtAsync(string titel, string? herkunft = null)
    {
        var cookie = await anmeldung.GegebenMiIstAngemeldetAsync();
        return await new BoardApi(anmeldung.Instanz).LegeAnAsync(titel, cookie, herkunft);
    }

    public async Task<Apiantwort> WennDerSuperadminPerApiAnlegtAsync(string titel) =>
        await new BoardApi(anmeldung.Instanz).LegeAnAsync(titel, anmeldung.CookieDesSuperadmins);

    public async Task DannKannMiEinBoardAnlegenAsync(bool imBrowser, string titel, string slug)
    {
        if (imBrowser)
        {
            await using var seite = await GegebenMiImBrowserAsync();
            var boards = seite.Boardumschalter;
            await boards.ZeigtAktuellAsync("Kein Board");
            await WennMiImUmschalterAnlegtAsync(boards, titel);
            await boards.ZeigtAktuellAsync(titel);
            await boards.AdresseIstAsync(slug);
            await boards.ZeigtAngelegtAsync(titel);
            return;
        }

        var antwort = await WennMiPerApiAnlegtAsync(titel);
        DannIstDasBoardAngelegt(antwort, titel, slug);
    }

    public async Task WennClientsGleichzeitigAnlegenAsync(string titel, int anzahl)
    {
        var cookie = await anmeldung.GegebenMiIstAngemeldetAsync();
        var api = new BoardApi(anmeldung.Instanz);
        await api.PruefeGleichzeitigeAnlageAsync(titel, cookie, anzahl);
    }

    public async Task DannStehtImProtokollAsync(string ereignis, string stufe, string grund) =>
        Assert.That(await anmeldung.ProtokollEnthaeltBinnenSekundenAsync(zeile => zeile.Ereignis == ereignis && zeile.Stufe == stufe && zeile.Text("grund") == grund, 10), Is.True, string.Join(" | ", anmeldung.Konsolenausgabe()));

    public async Task<IReadOnlyList<(int Status, string Grund)>> AbweisungenImProtokollAsync(int erwartet)
    {
        await anmeldung.ProtokollEnthaeltBinnenSekundenAsync(_ => Abweisungen().Count >= erwartet, 10);
        return Abweisungen();
    }

    private List<(int Status, string Grund)> Abweisungen() =>
        anmeldung.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "anfrage.abgewiesen").Select(zeile => (zeile.Zahl("status") ?? 0, zeile.Text("grund") ?? "")).ToList();

    public void DannStehtDerTitelNichtImProtokoll(string titel)
    {
        var ausgabe = anmeldung.Konsolenausgabe();
        Assert.That(anmeldung.Konsolenprotokoll().Select(zeile => zeile.Ereignis), Does.Contain("board.angelegt"));
        Assert.That(ausgabe, Has.None.Contains(titel));
    }

    public Task<Apiantwort> WennEinAnonymerClientAnlegtAsync() => new BoardApi(anmeldung.Instanz).LegeAnAsync("Entwicklung", null);

    public async Task<Apiantwort> WennMiEinenRumpfSendetAsync(string inhalt, string inhaltstyp, bool gestueckelt = false)
    {
        var cookie = await anmeldung.GegebenMiIstAngemeldetAsync();
        return await new BoardApi(anmeldung.Instanz).SendeAsync(inhalt, cookie, inhaltstyp, gestueckelt: gestueckelt);
    }

    public static void DannIstDasBoardAngelegt(Apiantwort antwort, string titel, string slug)
    {
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        Assert.That(antwort.Kopfzeilen, Does.Contain($"location: /api/boards/{slug}"));
        using var json = JsonDocument.Parse(antwort.Inhalt);
        var board = json.RootElement;
        var spalten = board.GetProperty("spalten").EnumerateArray().ToArray();
        var kreis = board.GetProperty("nummernkreis");
        Assert.Multiple(() =>
        {
            Assert.That(board.GetProperty("slug").GetString(), Is.EqualTo(slug));
            Assert.That(board.GetProperty("titel").GetString(), Is.EqualTo(titel));
            Assert.That(spalten.Select(spalte => spalte.GetProperty("name").GetString()),
                Is.EqualTo(new[] { "Zu erledigen", "In Arbeit", "Erledigt" }));
            Assert.That(spalten.Select(spalte => spalte.GetProperty("abschluss").GetBoolean()),
                Is.EqualTo(new[] { false, false, true }));
            var spaltenIds = spalten.Select(spalte => spalte.GetProperty("id").GetInt32()).ToArray();
            Assert.That(spaltenIds, Is.Unique);
            Assert.That(kreis.GetProperty("art").GetString(), Is.EqualTo("eigen"));
            Assert.That(kreis.GetProperty("kennung").GetString(), Is.EqualTo(slug));
            Assert.That(kreis.GetProperty("naechste").GetInt64(), Is.EqualTo(1));
            Assert.That(board.GetProperty("recht").GetString(), Is.EqualTo("administrator"));
        });
    }

    public static void DannWurdeAbgewiesen(Apiantwort antwort, int status, string fehler, string? slug = null)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
        using var json = JsonDocument.Parse(antwort.Inhalt);
        Assert.That(json.RootElement.GetProperty("fehler").GetString(), Is.EqualTo(fehler));
        if (slug is not null)
        {
            Assert.That(json.RootElement.GetProperty("slug").GetString(), Is.EqualTo(slug));
        }
    }

    public Task DannSindBoardsGespeichertAsync(int anzahl) => DannSindBoardsGespeichertAsync(anzahl, anzahl);

    public async Task DannSindBoardsGespeichertAsync(int anzahl, int rechtezeilen)
    {
        var zeilen = await Datenbankleser.BoardbestandAsync(anmeldung.TestdatenbankVerbindung);
        Assert.That(zeilen, Is.EqualTo(new[] { anzahl, anzahl, 3 * anzahl, rechtezeilen, anzahl }));
    }

    public ValueTask DisposeAsync() => anmeldung.DisposeAsync();
}
