using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Boards;

internal sealed class BoardAnlegen(AnmeldenUndAbmelden anmeldung) : IAsyncDisposable
{
    public static async Task<BoardAnlegen> GegebenMiOhneBoardAsync() => new(await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync());

    public async Task<Anmeldeseite> GegebenMiImBrowserAsync(Darstellung? darstellung = null)
    {
        var seite = await anmeldung.WennEinMenschDieOberflaecheOeffnetAsync("/", darstellung);
        try
        {
            await seite.MeldeAnAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi);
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
            Assert.That(spalten.Select(spalte => spalte.GetProperty("id").GetInt32()).Distinct().Count(), Is.EqualTo(3));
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

    public async Task DannSindBoardsGespeichertAsync(int anzahl)
    {
        var zeilen = await Datenbankleser.BoardenstandAsync(anmeldung.TestdatenbankVerbindung);
        Assert.That(zeilen, Is.EqualTo(new[] { anzahl, anzahl, 3 * anzahl, anzahl, anzahl }));
    }

    public ValueTask DisposeAsync() => anmeldung.DisposeAsync();
}
