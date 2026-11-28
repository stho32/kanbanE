using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzer;

[TestFixture]
[Explicit("erwartet rot: I0015 Fehlversuche bremsen, bis die Bubbles B0146–B0152 gebaut sind")]
[Category("Akzeptanz")]
[Category("Browser")]
public class FehlversucheBremsenImBrowserTests
{
    private const string Mi = AnmeldenUndAbmelden.Mi;
    private const string PasswortVonMi = AnmeldenUndAbmelden.PasswortVonMi;

    [Test]
    public async Task Wenn_mi_gesperrt_ist_und_ein_mensch_das_richtige_passwort_eingibt_dann_zeigt_die_seite_die_wartezeit_aus_der_antwort()
    {
        await using var bremsen = await FehlversucheBremsen.GegebenMiMitPasswortAsync();
        await bremsen.GegebenFehlversucheAsync(Mi, 5);
        await using var seite = await bremsen.WennEinMenschDieAnmeldeseiteOeffnetAsync();

        await seite.MeldeAnAsync(Mi, PasswortVonMi);

        var meldung = Regex.Replace(await seite.WarnmeldungAsync(), "\\s+", " ");
        var treffer = Regex.Match(meldung, "^Anmeldung fehlgeschlagen\\. Nächster Versuch in (\\d+) s\\.$");
        var formular = await seite.FormularAsync();
        Assert.That(treffer.Success, Is.True, meldung);
        Assert.That(int.Parse(treffer.Groups[1].Value), Is.InRange(1, 30));
        Assert.That(await seite.ZustandAsync(), Is.EqualTo("anmelden-wartezeit"));
        Assert.That(formular.Anmeldename, Is.EqualTo(Mi));
        Assert.That(formular.Passwort, Is.Empty);
        Assert.That(formular.IstSichtbar, Is.True);
        Assert.That(await seite.FokussiertesElementAsync(), Is.EqualTo("Passwort"));
        Assert.That(await seite.BeschreibtDasPasswortfeldAsync(await seite.WarnmeldungAsync()), Is.True);
        Assert.That(await seite.AnmeldenameInDerKopfzeileAsync(), Is.Empty);
        Assert.That(await seite.SitzungscookieAsync(), Is.Null);
        Assert.That(await seite.WerBinIchStatusAsync(), Is.EqualTo(401));

        await seite.NeuLadenAsync();
        await seite.MeldeAnAsync("xy", PasswortVonMi);

        Assert.That(await seite.ZustandAsync(), Is.EqualTo("anmelden-fehlgeschlagen"), "Positivkontrolle: ein anderer Name ist nicht gesperrt und zeigt die einfache Meldung");
        Assert.That(await seite.WarnmeldungAsync(), Is.EqualTo("Anmeldung fehlgeschlagen."));
    }

    [Test]
    public async Task Wenn_die_antwort_ueberlastet_ist_dann_zeigt_die_seite_nicht_geklappt_ohne_wartezeit()
    {
        await using var bremsen = await FehlversucheBremsen.GegebenMiMitPasswortAsync();
        await using var seite = await bremsen.WennEinMenschDieAnmeldeseiteOeffnetAsync();
        await seite.LasseAnmeldenMitAntwortAsync(503, "{\"fehler\":\"anmeldung.ueberlastet\"}", "1");

        await seite.MeldeAnAsync(Mi, PasswortVonMi);

        Assert.That(await seite.ZustandAsync(), Is.EqualTo("anmelden-nicht-geklappt"));
        Assert.That(Regex.Replace(await seite.WarnmeldungAsync(), "\\s+", " "), Is.EqualTo("Die Anmeldung hat nicht geklappt. Bitte erneut versuchen."));
        Assert.That((await seite.FormularAsync()).Anmeldename, Is.EqualTo(Mi));
        Assert.That(await seite.AnmeldenameInDerKopfzeileAsync(), Is.Empty);

        await seite.HebeAbfangenAufAsync();
        await seite.MeldeAnAsync(Mi, PasswortVonMi);

        Assert.That(await seite.ZustandAsync(), Is.EqualTo("angemeldet"), "Positivkontrolle: ohne die abgefangene Antwort meldet dieselbe Seite an");
    }
}
