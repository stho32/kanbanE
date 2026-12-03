using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Boards;

public enum Kopfrolle
{
    Mi,
    Superadmin,
    LangerAnmeldename
}

internal sealed class KopfzeileSchmal : IAsyncDisposable
{
    // 64 Zeichen: die längste zulässige Anmeldename.
    public const string LangerAnmeldename = "a234567890123456789012345678901234567890123456789012345678901234";

    private readonly AnmeldenUndAbmelden _anmeldung;
    private readonly Kopfrolle _rolle;

    private KopfzeileSchmal(AnmeldenUndAbmelden anmeldung, Kopfrolle rolle, string anmeldename)
    {
        _anmeldung = anmeldung;
        _rolle = rolle;
        Anmeldename = anmeldename;
    }

    public string Anmeldename { get; }

    // Das Board „Entwicklung“ gibt es per API; der Test legt es nicht über die Oberfläche an und wartet danach nur auf die geladene Sicht.
    public static Task<KopfzeileSchmal> GegebenEntwicklungMitSichtbarerKopfzeileAsync(Kopfrolle rolle) =>
        GegebenEntwicklungMitSichtbarerKopfzeileAsync(rolle, rolle == Kopfrolle.LangerAnmeldename ? LangerAnmeldename : AnmeldenUndAbmelden.Mi);

    // Ein beliebiger Anmeldename eines gewöhnlichen Benutzers (nicht Superadmin), etwa 64 Zeichen aus lauter schmalen oder breiten Buchstaben.
    public static async Task<KopfzeileSchmal> GegebenEntwicklungMitSichtbarerKopfzeileAsync(Kopfrolle rolle, string name)
    {
        var fall = new KopfzeileSchmal(await AnmeldenUndAbmelden.GegebenBenutzerMitPasswortAsync(name, AnmeldenUndAbmelden.Mi), rolle,
            rolle == Kopfrolle.Superadmin ? "superadmin" : name);
        try
        {
            var cookie = rolle == Kopfrolle.Superadmin
                ? fall._anmeldung.CookieDesSuperadmins
                : SuperadminFestlegen.SitzungscookieAus(await fall._anmeldung.WennSichEinClientAnmeldetAsync(name, AnmeldenUndAbmelden.PasswortVonMi))
                    ?? throw new InvalidOperationException("Die Anmeldung lieferte keinen Sitzungscookie.");
            var angelegt = await new BoardApi(fall._anmeldung.Instanz).LegeAnAsync("Entwicklung", cookie);
            BoardAnlegen.DannIstDasBoardAngelegt(angelegt, "Entwicklung", "entwicklung");
            return fall;
        }
        catch
        {
            await fall.DisposeAsync();
            throw;
        }
    }

    public Task<Anmeldeseite> WennDieKopfzeileBeiBreiteGeladenIstAsync(int breite, bool touch) =>
        WennDieKopfzeileBeiBreiteGeladenIstAsync(breite, touch, dunkel: false);

    public async Task<Anmeldeseite> WennDieKopfzeileBeiBreiteGeladenIstAsync(int breite, bool touch, bool dunkel)
    {
        var seite = await _anmeldung.WennEinMenschDieOberflaecheOeffnetAsync("/", new Darstellung(touch, dunkel));
        try
        {
            await seite.Boardumschalter.SetzeBreiteAsync(breite);
            var passwort = _rolle == Kopfrolle.Superadmin ? SuperadminFestlegen.Beispielpasswort : AnmeldenUndAbmelden.PasswortVonMi;
            await seite.MeldeAnAsync(Anmeldename, passwort);
            await seite.OeffneAsync("/#/board/entwicklung");
            await seite.Boardsicht.IstMitFertigerKopfzeileGeladenAsync();
            return seite;
        }
        catch
        {
            await seite.DisposeAsync();
            throw;
        }
    }

    public ValueTask DisposeAsync() => _anmeldung.DisposeAsync();
}
