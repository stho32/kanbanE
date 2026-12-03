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

    private KopfzeileSchmal(AnmeldenUndAbmelden anmeldung, Kopfrolle rolle)
    {
        _anmeldung = anmeldung;
        _rolle = rolle;
    }

    public string Anmeldename => _rolle switch
    {
        Kopfrolle.Superadmin => "superadmin",
        Kopfrolle.LangerAnmeldename => LangerAnmeldename,
        _ => AnmeldenUndAbmelden.Mi
    };

    // Das Board „Entwicklung“ gibt es per API; der Test legt es nicht über die Oberfläche an und wartet danach nur auf die geladene Sicht.
    public static async Task<KopfzeileSchmal> GegebenEntwicklungMitSichtbarerKopfzeileAsync(Kopfrolle rolle)
    {
        var name = rolle == Kopfrolle.LangerAnmeldename ? LangerAnmeldename : AnmeldenUndAbmelden.Mi;
        var fall = new KopfzeileSchmal(await AnmeldenUndAbmelden.GegebenBenutzerMitPasswortAsync(name, AnmeldenUndAbmelden.Mi), rolle);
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

    public async Task<Anmeldeseite> WennDieKopfzeileBeiBreiteGeladenIstAsync(int breite, bool touch)
    {
        var seite = await _anmeldung.WennEinMenschDieOberflaecheOeffnetAsync("/", new Darstellung(touch, false));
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
