using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testsprache.Boards;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using KanbanE.BL.Boards.Rechte;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Testsprache.Oberflaeche;

// Testsprache „Rückweg von Konto- und Verwaltungsseiten“ (R00046): eingerichtete Instanz, mi mit `bearbeiten` auf
// „Entwicklung“ und „Personal“, jb ohne Recht; „zuletzt angesehen“ heißt im Browser geöffnet und gemerkt.
internal sealed class Rueckweg(AnmeldenUndAbmelden anmeldung) : IAsyncDisposable
{
    public const string Mi = AnmeldenUndAbmelden.Mi;
    public const string Jb = "jb";
    public const string Sa = KanbanE.BL.Benutzer.Superadmin.Anmeldename;
    public const string Entwicklung = "entwicklung";
    public const string Personal = "personal";
    public const string Keys = "Eigene API-Keys";
    public const string Personen = "Personen";
    public const string Passwort = "Passwort ändern";
    public const string PasswortVonJb = "jb-passwort-4711";

    public static string[] Kontoseiten => [Passwort, Personen, Keys];

    public static async Task<Rueckweg> GegebenEingerichteteInstanzAsync()
    {
        var anmeldung = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        try
        {
            await anmeldung.LegeBenutzerAnAsync(Jb, PasswortVonJb);
            var fall = new Rueckweg(anmeldung);
            await fall.GegebenBoardMitBearbeitenFuerMiAsync("Entwicklung", Entwicklung);
            await fall.GegebenBoardMitBearbeitenFuerMiAsync("Personal", Personal);
            return fall;
        }
        catch
        {
            await anmeldung.DisposeAsync();
            throw;
        }
    }

    private async Task GegebenBoardMitBearbeitenFuerMiAsync(string titel, string slug)
    {
        var angelegt = await new BoardApi(anmeldung.Instanz).LegeAnAsync(titel, anmeldung.CookieDesSuperadmins);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        await Aufgabenbestand.GewaehreAsync(anmeldung.TestdatenbankVerbindung, slug, Mi, (byte)Boardstufe.Bearbeiten);
    }

    public Task<Anmeldeseite> MeldeImBrowserAnAsync(string anmeldename, int breite = 1280)
    {
        var passwort = AnmeldenUndAbmelden.PasswortVonMi;
        if (anmeldename == Jb)
        {
            passwort = PasswortVonJb;
        }

        if (anmeldename == Sa)
        {
            passwort = SuperadminFestlegen.Beispielpasswort;
        }

        return MeldeImBrowserAnAsync(anmeldename, passwort, breite);
    }

    private async Task<Anmeldeseite> MeldeImBrowserAnAsync(string anmeldename, string passwort, int breite)
    {
        var istTelefon = breite < 600;
        var seite = await anmeldung.Instanz.StarteAnmeldeseiteAsync(new Darstellung(istTelefon, false));
        try
        {
            await seite.Rueckweg.StellBreiteEinAsync(breite);
            await seite.OeffneAsync("/");
            await seite.MeldeAnAsync(anmeldename, passwort);
            return seite;
        }
        catch
        {
            await seite.DisposeAsync();
            throw;
        }
    }

    public async Task GegebenHatZuletztAngesehenAsync(Anmeldeseite seite, string anmeldename, string slug, string titel)
    {
        await seite.Rueckweg.WechsleZurAdresseAsync("#/board/" + slug);
        await BoardAnsehen.PruefeImBrowserAsync(seite, slug, titel);
        await WarteAufNutzungAsync(anmeldename, slug);
    }

    private async Task WarteAufNutzungAsync(string anmeldename, string slug)
    {
        var verbindung = anmeldung.TestdatenbankVerbindung;
        var ende = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < ende && await Datenbankleser.AnzahlNutzungenAsync(verbindung, anmeldename, slug) == 0)
        {
            await Task.Delay(50);
        }

        Assert.That(await Datenbankleser.AnzahlNutzungenAsync(verbindung, anmeldename, slug), Is.EqualTo(1), $"{anmeldename} hat {slug} angesehen");
    }

    public Task GegebenMiVerliertDasRechtAufAsync(string slug) => Aufgabenbestand.EntzieheAsync(anmeldung.TestdatenbankVerbindung, slug, Mi);

    public Task GegebenJbMussSeinPasswortAendernAsync() => Passwortpflichtsetzer.SetzeAsync(anmeldung.TestdatenbankVerbindung, Jb);

    public static async Task DannZeigtDasBoardMitFokusAsync(Anmeldeseite seite, string slug, string titel)
    {
        await BoardAnsehen.PruefeImBrowserAsync(seite, slug, titel);
        await seite.Rueckweg.BoardflaecheIstFokussiertAsync();
        Assert.That(await seite.Rueckweg.FokusAufDerBoardflaecheAsync(), Is.EqualTo("ok"), "Fokus sichtbar auf dem Board");
    }

    public static async Task DannTraegtDieSeiteKeinenRueckwegAsync(Anmeldeseite seite, string welche)
    {
        await Assertions.Expect(seite.Rueckweg.ZumBoard).ToHaveCountAsync(0, new() { Timeout = 2000 });
        Assert.That(await seite.Rueckweg.ZumBoard.CountAsync(), Is.Zero, welche + " trägt keinen Rückweg");
    }

    public static async Task DannZeigtDieEinrichtungKeinenRueckwegAsync()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        Assert.That(await einrichtung.WennDieInstanzNachDerEinrichtungGefragtWirdAsync(), Is.Not.Empty);
        await using var seite = await einrichtung.Instanz.StarteAnmeldeseiteAsync();
        await seite.OeffneAsync("/");
        await Assertions.Expect(seite.Rueckweg.Seitentitel).ToHaveTextAsync("Erster Start");
        await DannTraegtDieSeiteKeinenRueckwegAsync(seite, "die Einrichtung");
    }

    public ValueTask DisposeAsync() => anmeldung.DisposeAsync();
}
