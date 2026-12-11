using System.Text;
using KanbanE.AcceptanceTests.Testsprache.Api;

namespace KanbanE.AcceptanceTests.Testfaelle.Api;

[TestFixture]
[Category("Akzeptanz")]
[Category("I0034")]
public class FehlerformTests
{
    [Test]
    public async Task Wenn_die_spalte_im_pfad_keine_kanonische_zahl_ist_dann_antwortet_400_spalte_ungueltig_fuer_key_und_sitzung()
    {
        await using var lauf = await Fehlerform.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannIstJederFalscheSpaltenwertEinFormfehlerFuerKeyUndSitzungAsync();
    }

    [Test]
    public async Task Wenn_die_spalte_eine_zahl_mit_umweg_oder_am_rand_ist_dann_bleibt_es_bei_den_bisherigen_antworten()
    {
        await using var lauf = await Fehlerform.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannSindZahlenMitUmwegUndGrenzfaelleKeineFormfehlerAsync();
    }

    [Test]
    public async Task Wenn_board_sichtbar_unsichtbar_oder_fehlend_ist_dann_antwortet_der_formfehler_byte_gleich()
    {
        await using var lauf = await Fehlerform.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannHaengtDerFormfehlerNurAmWertNichtAmBoardNichtAmRechtAsync();
    }

    [Test]
    public async Task Wenn_abfragewerte_falsch_sind_dann_kommt_die_pfadform_zuerst_und_die_abfrageform_vor_der_sichtbarkeit()
    {
        await using var lauf = await Fehlerform.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannGehtDiePfadformVorDenAbfragewertenUndBleibtDieFormDerAbfrageVorDerSichtbarkeitAsync();
    }

    [Test]
    public async Task Wenn_eine_andere_methode_gerufen_wird_dann_antwortet_405_mit_allow_get_auch_bei_falscher_spalte()
    {
        await using var lauf = await Fehlerform.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannBleibtDieMethodeVorDerFormDerSpalteAsync();
    }

    [Test]
    public async Task Wenn_die_beschreibung_gelesen_wird_dann_nennt_sie_den_formfehler_unter_400_der_kartenseite()
    {
        await using var lauf = await Fehlerform.GegebenDieEingerichteteInstanzAsync();

        await lauf.DannNenntDieBeschreibungDenFormfehlerUnter400Async();
    }

    [Test]
    public async Task Wenn_ein_formfehler_abgewiesen_wird_dann_steht_je_antwort_genau_eine_zeile_mit_dem_grund()
    {
        await using var lauf = await Fehlerform.GegebenDieEingerichteteInstanzAsync();
        var sitzung = await lauf.MiAsync();
        await lauf.RufeRohAsync("GET", Fehlerform.Pfad("entwicklung", "abc"), autorisierung: lauf.Bearer);
        await lauf.RufeRohAsync("GET", Fehlerform.Pfad("entwicklung", "abc"), sitzung);

        await lauf.WennDerServerGeordnetBeendetWirdAsync();

        Assert.That(lauf.AbweisungenMitGrund("spalte.ungueltig"), Has.Count.EqualTo(2), "je Anfrage genau eine Zeile");
    }

    [Test]
    public async Task Wenn_die_instanz_nicht_eingerichtet_ist_dann_antwortet_jeder_weg_mit_409_in_der_fehlerform()
    {
        await using var lauf = await FehlerformOhneEinrichtung.GegebenEineInstanzOhneEinrichtungAsync();
        var ergebnisse = await lauf.ProvoziereDieSperreAsync();

        var befunde = await lauf.WerteAusAsync(ergebnisse);

        Assert.That(ergebnisse.Select(ergebnis => ergebnis.Erste.Status), Has.All.EqualTo(409));
        Assert.That(befunde, Is.Empty, string.Join('\n', befunde));
    }

    [Test]
    public async Task Wenn_zehn_stroeme_offen_sind_dann_antwortet_der_elfte_mit_503_in_der_fehlerform()
    {
        await using var lauf = await Fehlerform.GegebenDieEingerichteteInstanzAsync();
        var elfter = await lauf.ProvoziereDenElftenStromAsync(await lauf.MiAsync());

        var befunde = await lauf.WerteAusAsync([elfter]);

        Assert.That(elfter.Erste.Status, Is.EqualTo(503));
        Assert.That(befunde, Is.Empty, string.Join('\n', befunde));
    }

    [Test]
    public async Task Wenn_jeder_weg_mit_jeder_provokation_gerufen_wird_dann_hat_jede_abweisung_die_fehlerform_und_kein_pflichtstatus_fehlt()
    {
        await using var lauf = await Fehlerform.GegebenDieEingerichteteInstanzAsync();
        await using var ohneEinrichtung = await FehlerformOhneEinrichtung.GegebenEineInstanzOhneEinrichtungAsync();
        var proben = await lauf.BildeDiePruefmengeAsync();
        var sitzung = lauf.Superadmin;
        var zeilenzahlenVorher = await lauf.LiesZeilenzahlenAsync();
        var ergebnisse = (await lauf.RufeAlleProbenAsync(proben, sitzung)).ToList();
        var zeilenzahlenNachher = await lauf.LiesZeilenzahlenAsync();
        ergebnisse.Add(await lauf.ProvoziereDenElftenStromAsync(sitzung));
        var einrichtung = await ohneEinrichtung.ProvoziereDieSperreAsync();

        var befunde = await lauf.WerteAusAsync(ergebnisse);
        var befundeDerSperre = await ohneEinrichtung.WerteAusAsync(einrichtung);

        Assert.That(proben, Has.Count.GreaterThan(1000), "Positivkontrolle: viele Wege mal viele Provokationen");
        Assert.That(ergebnisse.Count(ergebnis => ergebnis.Erste.Status >= 400), Is.GreaterThan(proben.Count / 2), "Positivkontrolle: die Proben lösen Abweisungen aus");
        Assert.That(Fehlerform.Unterschiede(zeilenzahlenVorher, zeilenzahlenNachher), Is.Empty, "keine Probe hinterlässt etwas in der Datenbank; Proben ohne Abweisung: " + Fehlerform.Erfolge(ergebnisse));
        Assert.That(befunde.Concat(befundeDerSperre), Is.Empty, Fehlerform.Meldung(befunde.Concat(befundeDerSperre).ToList()));
        var gesehen = ergebnisse.Concat(einrichtung).SelectMany(ergebnis => new[] { ergebnis.Erste.Status, ergebnis.Zweite.Status }).ToList();
        TestContext.Out.WriteLine($"{proben.Count} Proben an {proben.Select(probe => probe.Weg).Distinct().Count()} Wegen, {gesehen.Count} Anfragen; Status: "
            + string.Join(", ", gesehen.GroupBy(status => status).OrderBy(gruppe => gruppe.Key).Select(gruppe => $"{gruppe.Key}×{gruppe.Count()}")));
        Assert.That(Pflichtstatus.Fehlende(gesehen), Is.Empty, "jeder Pflichtstatus kommt im Lauf vor");
    }

    [Test]
    public async Task Wenn_kestrel_vor_der_anwendung_abweist_dann_sind_status_und_koerper_festgehalten_und_die_anwendung_antwortet_danach_normal()
    {
        await using var lauf = await Fehlerform.GegebenDieEingerichteteInstanzAsync();

        var antworten = await lauf.SendeDieKestrelProbenAsync();
        var folgeanfrage = await lauf.RufeDieInstanzAuskunftAsync();
        var protokoll = await lauf.ProtokollNachDemEndeAsync();

        foreach (var antwort in antworten)
        {
            TestContext.Out.WriteLine($"Kestrel: {antwort.Probe} → Status {antwort.Status?.ToString() ?? "keine Antwort"}, Körper {antwort.Koerperlaenge} Byte, Antwort insgesamt {antwort.Antwortlaenge} Byte");
        }

        Assert.That(antworten, Has.Count.EqualTo(5));
        Assert.That(antworten.Select(antwort => antwort.Status), Has.All.Not.Null, "jede Probe wird beantwortet");
        Assert.That(antworten.Select(antwort => antwort.Status!.Value), Has.All.InRange(400, 505), "jede Probe wird mit einem Status ab 400 abgewiesen");
        Assert.That(antworten.Select(antwort => antwort.Koerper), Has.None.Contain("Exception"), "kein Ausnahmetext");
        foreach (var antwort in antworten)
        {
            Assert.That(antwort.Koerper, Does.Not.Contain(antwort.Marke), $"{antwort.Probe}: die Marke der Eingabe steht nicht in der Antwort");
            Assert.That(protokoll.Where(zeile => zeile.Roh.Contains(antwort.Marke, StringComparison.Ordinal)), Is.Empty, $"{antwort.Probe}: die Anwendung protokolliert nichts davon");
        }

        Assert.That(protokoll.Where(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Zahl("status") is 414 or 431 or 505), Is.Empty);
        Assert.That(folgeanfrage, Is.EqualTo(200), "eine folgende normale Anfrage wird beantwortet");
    }

    [Test]
    public async Task Wenn_die_herkunft_fremd_ist_dann_antwortet_403_in_der_fehlerform_und_nicht_cachefaehig_und_nichts_wird_angelegt()
    {
        await using var lauf = await Fehlerform.GegebenDieEingerichteteInstanzAsync();
        var vorher = await lauf.LiesZeilenzahlenAsync();
        var fremd = await lauf.ProvoziereDieFremdeHerkunftAsync(lauf.Superadmin);

        var befunde = await lauf.WerteAusAsync([fremd]);

        Assert.That(fremd.Erste.Status, Is.EqualTo(403));
        Assert.That(Encoding.UTF8.GetString(fremd.Erste.Koerper), Is.EqualTo("{\"fehler\":\"herkunft.unzulaessig\"}"));
        Assert.That(befunde, Is.Empty, string.Join('\n', befunde));
        Assert.That(Fehlerform.Unterschiede(vorher, await lauf.LiesZeilenzahlenAsync()), Is.Empty);
    }
}
