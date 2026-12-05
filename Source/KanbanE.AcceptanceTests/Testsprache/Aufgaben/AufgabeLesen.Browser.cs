using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

// Bausteine „Aufgabenfenster öffnen“ (B0484): dieselbe Testwelt, Zugang über den Browser-Treiber.
internal sealed partial class AufgabeLesen
{
    public const string Brett = "/#/board/entwicklung";

    public string Ursprung => _welt.Anmeldung.EigeneHerkunft;

    public static string Fensteradresse(Guid aufgabe) => $"{Brett}/aufgabe/{aufgabe}";

    public Task<Anmeldeseite> GegebenMiImBrowserAsync(string pfad = Brett, string zustand = "board", Darstellung? darstellung = null) =>
        ImBrowserAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi, pfad, zustand, darstellung);

    // Die Antwort auf das erste Lesen der Aufgabe kommt erst nach der Verzögerung: wer den Kopf vorher als Gegeben nimmt, ohne ihn zu sehen, liest einen späteren Stand.
    public Task<Anmeldeseite> WennMiDasFensterMitSpaeterLeseantwortOeffnetAsync(Guid aufgabe, int millisekunden) =>
        ImBrowserAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi, Fensteradresse(aufgabe), "board",
            vorDerAnmeldung: seite => seite.Aufgabenfenster.VerzoegereDasLesenAsync(aufgabe.ToString(), millisekunden));

    public Task<Anmeldeseite> GegebenJbImBrowserAsync(string pfad = Brett, string zustand = "board") =>
        ImBrowserAsync(AufgabeAnlegen.Jb, AufgabeAnlegen.PasswortVonJb, pfad, zustand);

    public Task<Anmeldeseite> GegebenMiPerTouchImBrowserAsync(string pfad) =>
        ImBrowserAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi, pfad, "board", new Darstellung(IstTouch: true, IstDunkel: false));

    public async Task<Anmeldeseite> ImBrowserAsync(string anmeldename, string passwort, string pfad, string zustand, Darstellung? darstellung = null,
        Func<Anmeldeseite, Task>? vorDerAnmeldung = null)
    {
        var seite = await _welt.Anmeldung.WennEinMenschDieOberflaecheOeffnetAsync(pfad, darstellung);
        try
        {
            if (vorDerAnmeldung is not null)
            {
                await vorDerAnmeldung(seite);
            }

            await seite.MeldeAnAsync(anmeldename, passwort);
            await seite.Boardsicht.IstImZustandAsync(zustand);
            return seite;
        }
        catch
        {
            await seite.DisposeAsync();
            throw;
        }
    }

    public Task MeldeMiImBrowserWiederAnAsync(Anmeldeseite seite) => seite.MeldeAnAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi);

    public Task MeldeSuperadminImSelbenBrowserAnAsync(Anmeldeseite seite) =>
        seite.MeldeAnAsync(BenutzerAnlegen.Superadmin, SuperadminFestlegen.Beispielpasswort);

    public Task GegebenMiStehtUnterPasswortpflichtAsync() =>
        Passwortpflichtsetzer.SetzeBeiBestehenderSitzungAsync(_welt.Testdatenbank, AnmeldenUndAbmelden.Mi);

    public Task BeendeDieSitzungAsync(Anmeldeseite seite) => _welt.BeendeDieSitzungDesBrowsersAsync(seite);

    public async Task<Guid> GegebenEineAufgabeAsync(string titel, string board = AufgabeAnlegen.Board, params string[] zustaendige)
    {
        var cookie = await MiAsync();
        if (board == "personal")
        {
            cookie = Superadmin;
        }

        return await LegeAnAsync(cookie, titel, board, "In Arbeit", zustaendige);
    }

    public async Task<string> GegebenMiHatDasBoardAsync(string titel) => await _welt.GegebenMiHatBoardAngelegtAsync(titel);

    public Task GegebenMiHeisstAsync(string name) => Personenverzeichnisbestand.BenenneAsync(_welt.Testdatenbank, AnmeldenUndAbmelden.Mi, name);

    public Task GegebenDasBoardHeisstAsync(string slug, string titel) => Spaltenbenennung.BenenneBoardAsync(_welt.Testdatenbank, slug, titel);

    public Task GegebenDieSpalteHeisstAsync(string slug, string bisher, string neu) =>
        Spaltenbenennung.BenenneAsync(_welt.Testdatenbank, slug, bisher, neu);
}
