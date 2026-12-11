using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Agenten;
using KanbanE.AcceptanceTests.Testsprache.Keys;

namespace KanbanE.AcceptanceTests.Testfaelle.Agenten;

// R00111 K15 (I0032, F0066, B1127), PO 7: nach gültigem Key wird der Zeitpunkt auch bei einer Abweisung vermerkt, die Person nur bei einem zugelassenen Aufruf.
// Der Vermerk steht, bevor die Abweisung ankommt. Die Zähler der Schreibungen prüft NutzungsvermerkTests (Integration); hier der beobachtbare Stand.
[TestFixture]
[Category("Akzeptanz")]
public sealed class AlsAgentNutzungTests
{
    [Test]
    public async Task K15a_Wenn_der_erste_Aufruf_der_Minute_vom_Kopf_abgewiesen_wird_dann_steht_der_Zeitpunkt_bei_Ankunft_der_Abweisung_und_die_Person_bleibt()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        await fall.WarteAufFruehenMinutenbeginnAsync();
        await fall.SetzeNutzungVorFuenfMinutenAsync("factory", "alt");

        var abgewiesen = await fall.WerAsync("jb");

        AlsAgent.PruefeAbgewiesen(abgewiesen, 403, "wer.keine-vertretung", "erster Aufruf der Minute mit fremdem Menschen");
        Assert.That(await fall.LiesNutzungAsync("factory"), Is.EqualTo(((int?)0, "alt")), "Zeitpunkt diese Minute, Person unverändert (Vermerk vor der Abweisung)");

        var zugelassen = await fall.WerAsync("entw");

        Assert.That(zugelassen.Status, Is.EqualTo(200));
        Assert.That(await fall.LiesNutzungAsync("factory"), Is.EqualTo(((int?)0, "alt")), "(b) dieselbe Minute: die Person ändert kein zweiter Aufruf");
    }

    [Test]
    public async Task K15c_Wenn_der_erste_Aufruf_der_Minute_zugelassen_ist_dann_stehen_Zeitpunkt_und_Person()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        await fall.WarteAufFruehenMinutenbeginnAsync();
        await fall.SetzeNutzungVorFuenfMinutenAsync("factory", "alt");

        var zugelassen = await fall.WerAsync("entw");

        Assert.That(zugelassen.Status, Is.EqualTo(200));
        Assert.That(await fall.LiesNutzungAsync("factory"), Is.EqualTo(((int?)0, "entw")));
    }

    [Test]
    public async Task K15d_Wenn_Freigabe_oder_Passwortpflicht_den_ersten_Aufruf_abweisen_dann_steht_der_Zeitpunkt_und_die_Person_bleibt()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        await fall.WarteAufFruehenMinutenbeginnAsync();
        await fall.SetzeNutzungVorFuenfMinutenAsync("factory", "alt");

        var sitzungsweg = await fall.Keys.RufeAsync("POST", "/api/wer/keys", fall.Factory, inhalt: "{\"name\":\"x\"}", zusatzkoepfe: AlsAgent.Mit("entw"));

        AlsAgent.PruefeAbgewiesen(sitzungsweg, 403, "anmeldung.sitzung-erforderlich", "Freigabe weist ab");
        Assert.That(await fall.LiesNutzungAsync("factory"), Is.EqualTo(((int?)0, "alt")));

        await fall.SetzeNutzungVorFuenfMinutenAsync("pflicht", null);
        var pflicht = await fall.Keys.RufeAsync("GET", "/api/boards", fall.Keys.Pflicht, zusatzkoepfe: AlsAgent.Mit("entw"));

        AlsAgent.PruefeAbgewiesen(pflicht, 403, "passwort.wechsel-erforderlich", "Passwortpflicht weist ab");
        Assert.That(await fall.LiesNutzungAsync("pflicht"), Is.EqualTo(((int?)0, "-")), "Zeitpunkt vermerkt, die Person bleibt leer");
    }

    [Test]
    public async Task K15_Wenn_zehn_Personen_in_derselben_Minute_rufen_dann_zeigt_die_Key_Liste_die_Person_des_ersten_und_die_naechste_Minute_wechselt()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        await fall.WarteAufFruehenMinutenbeginnAsync();
        await fall.SetzeNutzungZurueckAufUnbenutztAsync("factory");

        foreach (var kopf in new[] { "entw", "alt", "mi", "pk", "zz", "jb", "entw", "alt", "xyz", "entw" })
        {
            await fall.WerAsync(kopf);
        }

        Assert.That(await fall.LiesNutzungAsync("factory"), Is.EqualTo(((int?)0, "entw")));
        Assert.That(await fall.LiesKeyListeAsync(), Is.EqualTo(("entw", "agent")), "Die Key-Liste von mi nennt entw als Handelte zuletzt als");

        await fall.SetzeNutzungVorFuenfMinutenAsync("factory", "entw");
        await fall.WerAsync("alt");

        Assert.That(await fall.LiesNutzungAsync("factory"), Is.EqualTo(((int?)0, "alt")), "die nächste Minute schreibt wieder");
    }

    // Matrix I5: ohne gültigen Key wird nichts vermerkt und nichts über den Kopf verraten.
    [Test]
    public async Task K15_Wenn_der_Key_unbekannt_oder_widerrufen_ist_dann_vermerkt_nichts_und_der_Kopf_wird_nicht_gelesen()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        await fall.WarteAufFruehenMinutenbeginnAsync();
        await fall.SetzeNutzungVorFuenfMinutenAsync("factory", "alt");

        var erfunden = await fall.Keys.RufeAsync("GET", "/api/wer", "Bearer kbe_" + new string('B', 43), zusatzkoepfe: AlsAgent.Mit("jb"));

        Assert.That(erfunden.Status, Is.EqualTo(401));
        Assert.That(await fall.LiesNutzungAsync("factory"), Is.EqualTo(((int?)5, "alt")), "unverändert");
    }
}
