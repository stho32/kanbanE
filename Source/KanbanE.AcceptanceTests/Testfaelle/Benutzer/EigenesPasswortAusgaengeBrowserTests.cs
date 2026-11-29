using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using static KanbanE.AcceptanceTests.Testsprache.Benutzer.EigenesPasswort;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzer;

[TestFixture, Category("Akzeptanz")]
public class EigenesPasswortAusgaengeBrowserTests
{
    private const string ErfolgText = "Passwort geändert. Andere Geräte wurden abgemeldet.";

    [Test]
    public async Task Wenn_mi_auf_der_passwortseite_ein_board_anlegt_dann_bleibt_der_fokus_am_umschalter_und_die_startseite_erscheint()
    {
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        await using var seite = await instanz.WennEinMenschDieOberflaecheOeffnetAsync("/#/");
        await seite.MeldeAnAsync("mi", Alt);
        await seite.OeffnePasswortaenderungAsync();

        await seite.Boardumschalter.OeffneAnlegenAsync("Neues Board");
        await seite.Boardumschalter.SendeAsync();

        await seite.Boardumschalter.AdresseIstAsync("neues-board");
        await seite.WarteAufPasswortzustandAsync("angemeldet");
        await seite.Boardumschalter.ZeigtAngelegtAsync("Neues Board");
    }

    [Test]
    public async Task Wenn_mi_erfolgreich_aendert_dann_steht_die_erfolgsmeldung_in_der_ansageregion_und_der_fokus_auf_der_ueberschrift()
    {
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        await using var seite = await instanz.WennEinMenschDieOberflaecheOeffnetAsync("/#/");
        await seite.MeldeAnAsync("mi", Alt);
        await seite.OeffnePasswortaenderungAsync();
        await seite.TippePasswoerterAsync(Alt, Neu, Neu);

        await seite.SendePasswortaenderungAsync();

        await seite.PruefePassworterfolgAsync();
        await seite.PruefeFokusAufAsync("#passwort-aendern-titel");
        await seite.PruefeAnsageAsync(ErfolgText);
    }

    [Test]
    public async Task Wenn_mi_waehrend_der_anfrage_die_route_verlaesst_und_das_passwort_geaendert_wird_dann_sagt_die_seite_den_erfolg_an()
    {
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        await using var seite = await instanz.WennEinMenschDieOberflaecheOeffnetAsync("/#/");
        await seite.MeldeAnAsync("mi", Alt);
        await seite.OeffnePasswortaenderungAsync();
        await seite.TippePasswoerterAsync(Alt, Neu, Neu);

        await seite.SendeUndWechsleWaehrendDerAnfrageDieRouteAsync("#/");

        await seite.PruefeAnsageAsync(ErfolgText);
        await instanz.WennSichEinClientAnmeldetAsync("mi", Neu);
        await new EigenesPasswort(instanz).NurDiesesPasswortGiltAsync(Neu, Alt);
    }

    [Test]
    public async Task Wenn_die_sitzung_beim_aendern_abgelaufen_ist_dann_zeigt_die_anmeldeseite_einen_hinweis()
    {
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        await using var seite = await instanz.WennEinMenschDieOberflaecheOeffnetAsync("/#/");
        await seite.MeldeAnAsync("mi", Alt);
        await seite.OeffnePasswortaenderungAsync();
        await seite.LasseDieAenderungMitAbgelaufenerSitzungBeantwortenAsync();
        await seite.TippePasswoerterAsync(Alt, Neu, Neu);

        await seite.SendePasswortaenderungAsync();

        await seite.PruefeAnmeldeseiteOhneKontoAsync();
        var hinweis = System.Text.RegularExpressions.Regex.Replace(await seite.WarnmeldungAsync(), @"\s+", " ");
        Assert.That(hinweis, Is.EqualTo("Deine Sitzung ist abgelaufen. Bitte melde dich erneut an."));
    }

    [Test]
    public async Task Wenn_mi_per_tab_aus_dem_kontomenue_laeuft_dann_schliesst_es()
    {
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        await using var seite = await instanz.WennEinMenschDieOberflaecheOeffnetAsync("/#/");
        await seite.MeldeAnAsync("mi", Alt);

        await seite.TabbeAusDemKontomenueHinausAsync();

        await seite.PruefeKontomenueGeschlossenAsync();
    }
}
