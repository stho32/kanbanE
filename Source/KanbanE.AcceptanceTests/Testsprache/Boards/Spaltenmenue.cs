using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Boards;

internal sealed class Spaltenmenue(Rechtevergabe rechte) : IAsyncDisposable
{
    private const string Board = Rechtevergabe.Board;

    public static async Task<Spaltenmenue> GegebenEntwicklungAsync()
    {
        var rechte = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        try
        {
            await rechte.GegebenHatAsync("tk", "bearbeiten");
            await rechte.GegebenHatAsync("jb", "eingeladen");
            return new Spaltenmenue(rechte);
        }
        catch
        {
            await rechte.DisposeAsync();
            throw;
        }
    }

    public async Task<Anmeldeseite> WennOeffnetAsync(string person, int breite = 1280, bool dunkel = false, string slug = Board,
        string titel = "Entwicklung", bool ohneWeckrufe = false)
    {
        var seite = await MeldeImBrowserAnAsync(person, breite, dunkel);
        try
        {
            if (ohneWeckrufe)
            {
                await seite.Spaltenmenue.UnterdrueckeLiveWeckrufeAsync();
                await seite.NeuLadenAsync();
            }
            await seite.Boardsicht.WechsleZurAdresseAsync("#/board/" + slug);
            await seite.Boardsicht.ZeigtTitelAsync(titel);
            return seite;
        }
        catch
        {
            await seite.DisposeAsync();
            throw;
        }
    }

    public async Task GegebenKarteInArbeitAsync(string titel)
    {
        var spalte = await Datenbankleser.SpalteAsync(rechte.Verbindung, Board, "In Arbeit");
        var antwort = await new AufgabeApi(rechte.Instanz).LegeAnAsync(rechte.Cookie("mi"), titel, Board, spalte: spalte);
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
    }

    public Task WennMiraTomNurNochEinlaedtAsync() => rechte.GegebenHatAsync("tk", "eingeladen");

    public Task GegebenQaTeamAsync() => rechte.LegeBoardAnAsync("mi", "QA-Team");

    public async Task WennEinZweiterAdministratorMiraAufBearbeitenSetztAsync()
    {
        await rechte.GegebenHatAsync("ab", "administrator");
        var antwort = await rechte.WennGibtAsync("sa", "mi", "bearbeiten");
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
    }

    public async Task WennEinZweiterAdministratorEineSpalteEntferntAsync(string spaltenname)
    {
        var id = await Datenbankleser.SpalteAsync(rechte.Verbindung, Board, spaltenname);
        var antwort = await new SpaltenApi(rechte.Instanz).EntferneAsync(Board, id.ToString(System.Globalization.CultureInfo.InvariantCulture), rechte.Cookie("sa"));
        Assert.That(antwort.Status, Is.EqualTo(204), antwort.Inhalt);
    }

    public async Task WennEinZweiterAdministratorOrdnetAsync(string spaltenname, int index)
    {
        var id = await Datenbankleser.SpalteAsync(rechte.Verbindung, Board, spaltenname);
        var antwort = await new SpaltenApi(rechte.Instanz).OrdneAsync(Board, id.ToString(System.Globalization.CultureInfo.InvariantCulture), rechte.Cookie("sa"),
            System.Text.Json.JsonSerializer.Serialize(new { index }));
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
    }

    public Task GegebenSpalteHeisstAsync(string bisher, string neu) => Spaltenbenennung.BenenneAsync(rechte.Verbindung, Board, bisher, neu);

    public async Task<string[]> GegebenSechsSpaltenAsync()
    {
        string[] weitere = ["Prüfung", "Freigabe", "Archiv"];
        await SpaltenmenueBestand.ErgaenzeSpaltenAsync(rechte.Verbindung, Board, weitere);
        return ["Zu erledigen", "In Arbeit", "Erledigt", .. weitere];
    }

    public ValueTask DisposeAsync() => rechte.DisposeAsync();

    private async Task<Anmeldeseite> MeldeImBrowserAnAsync(string person, int breite, bool dunkel)
    {
        if (person != "sa")
        {
            return await rechte.MeldeImBrowserAnAsync(person, dunkel, breite);
        }

        var seite = await rechte.Instanz.StarteAnmeldeseiteAsync(new Darstellung(false, dunkel));
        try
        {
            await seite.OeffneAsync("/");
            await seite.MeldeAnAsync(KanbanE.BL.Benutzer.Superadmin.Anmeldename, SuperadminFestlegen.Beispielpasswort);
            return seite;
        }
        catch
        {
            await seite.DisposeAsync();
            throw;
        }
    }
}
