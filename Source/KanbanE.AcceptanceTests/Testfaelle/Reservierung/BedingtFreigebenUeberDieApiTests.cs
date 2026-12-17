using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Agenten;

namespace KanbanE.AcceptanceTests.Testfaelle.Reservierung;

// R00165 (I0074, F0152; B1774, B1775, B1776), Angriffsmatrix I0074 D1, D2, D5, D6, D8, D10, D11, D12, E1, E3, E4, E6, F1: Freigeben mit dem gesehenen Beginn über das echte
// Programm. Wie in den Tests zu I0037 ist mi der Mensch (Sitzung oder Key „factory“), der Superadmin der zweite Benutzer; der Ablauf entsteht über den Beginn in der Test-Datenbank.
[TestFixture]
[Category("Akzeptanz")]
public sealed class BedingtFreigebenUeberDieApiTests
{
    private const string Sperre = "{\"fehler\":\"beginn.ungueltig\"}";

    [Test]
    public async Task D1_D2_Wenn_der_gesehene_Beginn_noch_gilt_dann_ist_es_204_und_sonst_409_geaendert_und_die_neue_Reservierung_bleibt()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var aufgabe = fall.Keys.Entwicklung.Aufgabe;
        var mi = await fall.SitzungVonMiAsync();
        await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7");
        var gesehen = await fall.GesehenerBeginnAsync(aufgabe);

        var gleicher = await fall.GibFreiMitBeginnAsync(aufgabe, null, mi, null, gesehen);

        Assert.That(gleicher.Status, Is.EqualTo(204), gleicher.Inhalt);
        Assert.That(await fall.ZeilenAsync(aufgabe), Is.Zero);
        Assert.That(await fall.HistorieAsync(aufgabe, "aufgabe.freigegeben"), Is.EqualTo(1));

        await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7");
        var altesGesehen = await fall.GesehenerBeginnAsync(aufgabe);
        await fall.SetzeBeginnVorStundenAsync(aufgabe, 25);
        var uebernahme = await fall.ReserviereAsync(aufgabe, fall.Keys.Admin, "pk", "lauf-8");
        Assert.That(uebernahme.Status, Is.EqualTo(200), uebernahme.Inhalt);
        var stand = await fall.LiesStandAsync(aufgabe);

        var veraltet = await fall.GibFreiMitBeginnAsync(aufgabe, null, mi, null, altesGesehen);

        AlsAgent.PruefeAbgewiesen(veraltet, 409, "reservierung.geaendert", "die Reservierung wurde inzwischen übernommen");
        Assert.That(await fall.LiesStandAsync(aufgabe), Is.EqualTo(stand), "Zeile, Historie und Aufgabe unverändert");
        var neueLage = (await fall.LiesAufgabeAsync(aufgabe, fall.Factory)).GetProperty("reservierung");
        Assert.That(neueLage.GetProperty("instanz").GetString(), Is.EqualTo("lauf-8"));
    }

    [Test]
    public async Task D8_Wenn_der_Beginn_mit_0_bis_7_Nachkommastellen_gespeichert_ist_dann_laeuft_er_aus_der_Leseantwort_rund_und_ein_Tick_mehr_oder_weniger_ist_409()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var aufgabe = fall.Keys.Entwicklung.Aufgabe;
        var mi = await fall.SitzungVonMiAsync();

        foreach (var ticks in new long[] { 0, 5_000_000, 5_232_400, 5_232_450, 5_232_455, 1 })
        {
            foreach (var versatz in new[] { TimeSpan.Zero, TimeSpan.FromHours(2), TimeSpan.FromHours(-5.5) })
            {
                await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7");
                var beginn = AlsAgent.BeginnMitTicks(TimeSpan.FromHours(1), ticks, versatz);
                await fall.SetzeBeginnAsync(aufgabe, beginn);
                var ausDerAntwort = await fall.GesehenerBeginnAsync(aufgabe);
                var beschreibung = $"{ausDerAntwort} (Ticks {ticks}, Versatz {versatz})";

                var davor = await fall.GibFreiMitBeginnAsync(aufgabe, null, mi, null, beginn.AddTicks(-1).ToString("O"));
                var danach = await fall.GibFreiMitBeginnAsync(aufgabe, null, mi, null, beginn.AddTicks(1).ToString("O"));
                var gleich = await fall.GibFreiMitBeginnAsync(aufgabe, null, mi, null, ausDerAntwort);

                Assert.That((davor.Status, danach.Status), Is.EqualTo((409, 409)), $"±1 Tick: {beschreibung}");
                Assert.That(gleich.Status, Is.EqualTo(204), $"unverändert zurück: {beschreibung}");
                Assert.That(await fall.ZeilenAsync(aufgabe), Is.Zero);
                await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7");
                await fall.SetzeBeginnAsync(aufgabe, beginn);
                foreach (var schreibweise in new[] { beginn.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'"), beginn.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.fffffffzzz"),
                             beginn.ToString("yyyy-MM-dd'T'HH:mm:ss.fffffffzzz") })
                {
                    var anders = await fall.GibFreiMitBeginnAsync(aufgabe, null, mi, null, schreibweise);
                    Assert.That(anders.Status, Is.EqualTo(204), $"derselbe Zeitpunkt als {schreibweise}");
                    await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7");
                    await fall.SetzeBeginnAsync(aufgabe, beginn);
                }

                await fall.GibFreiAsync(aufgabe, fall.Factory, "entw", "lauf-7");
            }
        }
    }

    private static IReadOnlyList<string> UngueltigeAbfrageteile =>
    [
        "beginn=",
        "beginn",
        "beginn=kaputt",
        "beginn=gestern",
        "beginn=2026-12-15",
        "beginn=2026",
        "beginn=2026-12-15T08:00:00",
        "beginn=2026-12-15T08:00:00.52324551Z",
        "beginn=2026-12-15T08:00:00.Z",
        "beginn=2026-12-15T08:00:00z",
        "beginn=2026-12-15%2008:00:00Z",
        "beginn=%202026-12-15T08:00:00Z",
        "beginn=2026-12-15T08:00:00Z%20",
        "beginn=2026-12-15T08:00:00Z%00",
        "beginn=2026-12-15T08:00:00%00Z",
        "beginn=2026-12-15T08:00:00,5Z",
        "beginn=2026-12-15T08:00:00%2B0000",
        "beginn=2026-12-15T08:00:00%2B00",
        "beginn=2026-12-15T08:00:00-00:00",
        "beginn=2026-12-15T08:00:00%2B14:01",
        "beginn=0001-01-01T00:00:00%2B14:00",
        "beginn=2026-12-15T24:00:00Z",
        "beginn=2026-12-15T23:59:60Z",
        "beginn=15.12.2026%2008:00:00%20%2B00:00",
        "beginn=12/15/2026%2008:00:00%20%2B00:00",
        "beginn=Dec%2015%202026%2008:00:00%20%2B00:00",
        "beginn=%D9%A2%D9%A0%D9%A2%D9%A6-12-15T08:00:00Z",
        "beginn=2026-12-15T08:00:00Z,2026-12-15T08:00:01Z",
        "beginn=2026-12-15T08:00:00Z;2026-12-15T08:00:01Z",
        "beginn=2026-12-15T08:00:00+00:00",
        "beginn=2026-12-15T08:00:00Z&beginn=2026-12-15T08:00:00Z",
        "beginn=2026-12-15T08:00:00Z&BEGINN=2026-12-15T08:00:00Z",
        "beginn=2026-12-15T08:00:00Z&%62eginn=2026-12-15T08:00:00Z"
    ];

    [Test]
    public async Task D5_Wenn_die_Form_von_beginn_nicht_streng_stimmt_dann_ist_es_400_vor_der_Datenbank_gleich_fuer_sichtbare_unsichtbare_und_unbekannte_Aufgaben()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var aufgabe = fall.Keys.Entwicklung.Aufgabe;
        await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7");
        var stand = await fall.LiesStandAsync(aufgabe);
        var unbekannt = Guid.NewGuid().ToString();

        foreach (var abfrageteil in UngueltigeAbfrageteile)
        {
            var sichtbar = await fall.GibFreiMitAbfrageteilAsync(aufgabe.ToString(), abfrageteil, fall.Factory);
            var unsichtbar = await fall.GibFreiMitAbfrageteilAsync(fall.Keys.FremdesBoard.Aufgabe.ToString(), abfrageteil, fall.Factory);
            var nichtDa = await fall.GibFreiMitAbfrageteilAsync(unbekannt, abfrageteil, fall.Factory);

            Assert.That(sichtbar, Is.EqualTo((400, Sperre)), $"ungültig wird nie wie fehlend gelesen: {abfrageteil}");
            Assert.That(unsichtbar, Is.EqualTo(sichtbar), $"gleich für eine Aufgabe auf einem unsichtbaren Board: {abfrageteil}");
            Assert.That(nichtDa, Is.EqualTo(sichtbar), $"gleich für eine unbekannte Aufgabe: {abfrageteil}");
        }

        Assert.That(await fall.LiesStandAsync(aufgabe), Is.EqualTo(stand), "die Reservierung bleibt");
    }

    [Test]
    public async Task D5_Wenn_der_Zeitpunkt_am_Rand_des_Wertebereichs_liegt_dann_ist_es_409_geaendert_und_nie_500()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var aufgabe = fall.Keys.Entwicklung.Aufgabe;
        await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7");

        foreach (var beginn in new[] { "0001-01-01T00:00:00Z", "9999-12-31T23:59:59.9999999Z" })
        {
            var antwort = await fall.GibFreiMitAbfrageteilAsync(aufgabe.ToString(), "beginn=" + beginn, fall.Factory);

            Assert.That(antwort, Is.EqualTo((409, "{\"fehler\":\"reservierung.geaendert\"}")), beginn);
        }

        Assert.That(await fall.ZeilenAsync(aufgabe), Is.EqualTo(1));
    }

    [Test]
    public async Task D6_E3_Wenn_ein_Fremder_oder_der_Superadmin_mit_dem_richtigen_oder_alten_Beginn_freigibt_dann_gilt_vergeben_vor_geaendert_und_der_Durchgriff_umgeht_den_Vergleich_nicht()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var aufgabe = fall.Keys.Entwicklung.Aufgabe;
        await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7");
        var richtig = await fall.GesehenerBeginnAsync(aufgabe);
        var stand = await fall.LiesStandAsync(aufgabe);

        var fremderAgentRichtig = await fall.GibFreiMitBeginnAsync(aufgabe, fall.Keys.Admin, null, "pk", richtig, "lauf-9");
        var fremderAgentGleicheKennung = await fall.GibFreiMitBeginnAsync(aufgabe, fall.Keys.Admin, null, "pk", richtig, "lauf-7");
        var fremderAgentFalsch = await fall.GibFreiMitBeginnAsync(aufgabe, fall.Keys.Admin, null, "pk", "2026-01-01T00:00:00Z", "lauf-9");
        AlsAgent.PruefeAbgewiesen(fremderAgentRichtig, 409, "reservierung.vergeben", "richtiger Beginn ersetzt nie das Recht");
        AlsAgent.PruefeAbgewiesen(fremderAgentGleicheKennung, 409, "reservierung.vergeben", "Kennung ist kein Ausweis");
        AlsAgent.PruefeAbgewiesen(fremderAgentFalsch, 409, "reservierung.vergeben", "falscher Beginn eines Fremden");
        Assert.That(await fall.LiesStandAsync(aufgabe), Is.EqualTo(stand));

        var superadminAlt = await fall.GibFreiMitBeginnAsync(aufgabe, fall.Keys.Admin, null, null, "2026-01-01T00:00:00Z");
        AlsAgent.PruefeAbgewiesen(superadminAlt, 409, "reservierung.geaendert", "der Superadmin umgeht den Vergleich nicht");
        var superadminRichtig = await fall.GibFreiMitBeginnAsync(aufgabe, fall.Keys.Admin, null, null, richtig);
        Assert.That(superadminRichtig.Status, Is.EqualTo(204), superadminRichtig.Inhalt);
    }

    [Test]
    public async Task D7_D12_Wenn_die_Karte_frei_ist_dann_ist_es_204_mit_jedem_gueltigen_Beginn_und_Agenten_ohne_Beginn_freigeben_wie_bisher()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var aufgabe = fall.Keys.Entwicklung.Aufgabe;
        var mi = await fall.SitzungVonMiAsync();

        var frei = await fall.GibFreiMitBeginnAsync(aufgabe, null, mi, null, "2020-01-01T00:00:00Z");
        Assert.That(frei.Status, Is.EqualTo(204), "nie reserviert: der Mensch wollte „frei“, es ist frei");
        await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7");
        await fall.SetzeBeginnVorStundenAsync(aufgabe, 24);
        var abgelaufen = await fall.GibFreiMitBeginnAsync(aufgabe, null, mi, null, "2020-01-01T00:00:00Z");
        Assert.That(abgelaufen.Status, Is.EqualTo(204), "abgelaufen gilt als frei, nie 409");
        await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7");

        var eigene = await fall.GibFreiAsync(aufgabe, fall.Factory, "entw", "lauf-7");
        var ohneKennung = await fall.GibFreiAsync(aufgabe, fall.Factory, "entw");

        Assert.That(eigene.Status, Is.EqualTo(204), "der Agent ändert seinen Aufruf nicht");
        Assert.That(ohneKennung.Status, Is.EqualTo(204), "frei: ohne Schloss ist Freigeben 204");
    }

    [Test]
    public async Task E1_Wenn_ein_nur_eingeladener_Benutzer_oder_niemand_freigibt_dann_ist_es_403_bzw_401_und_ungueltige_Form_gewinnt_vor_dem_Recht()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var aufgabe = fall.Keys.Entwicklung.Aufgabe;
        await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7");
        var richtig = await fall.GesehenerBeginnAsync(aufgabe);
        var stand = await fall.LiesStandAsync(aufgabe);

        var ohneAusweis = await fall.GibFreiMitBeginnAsync(aufgabe, null, null, null, richtig);
        var totesKey = await fall.GibFreiMitBeginnAsync(aufgabe, "Bearer kbe_" + new string('x', 43), null, null, richtig);

        AlsAgent.PruefeAbgewiesen(ohneAusweis, 401, "anmeldung.erforderlich", "ohne Ausweis");
        AlsAgent.PruefeAbgewiesen(totesKey, 401, "anmeldung.erforderlich", "toter Key");
        Assert.That(await fall.LiesStandAsync(aufgabe), Is.EqualTo(stand));
    }

    [Test]
    public async Task D10_Wenn_beginn_ungueltig_ist_und_ein_frueherer_Fehler_vorliegt_dann_gewinnt_der_fruehere_in_der_festen_Reihenfolge()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var aufgabe = fall.Keys.Entwicklung.Aufgabe;
        await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7");

        var ungueltigeKennung = await fall.GibFreiMitAbfrageteilAsync("kein-guid", "beginn=kaputt", fall.Factory);
        var ungueltigerInstanzkopf = await fall.GibFreiMitAbfrageteilAsync(aufgabe.ToString(), "beginn=kaputt", fall.Factory, "X-KanbanE-Instanz: lauf 7");
        var koerper = await fall.GibFreiMitAbfrageteilAsync(aufgabe.ToString(), "beginn=kaputt", fall.Factory, "Content-Length: 5");
        var zuGross = await fall.Keys.RufeAsync("DELETE", $"{fall.ReservierungsPfad(aufgabe)}?beginn=kaputt", fall.Factory, inhalt: new string('x', 17 * 1024));
        var ohneFehler = await fall.GibFreiMitAbfrageteilAsync(aufgabe.ToString(), "beginn=kaputt", fall.Factory);

        Assert.That(ungueltigeKennung, Is.EqualTo((400, "{\"fehler\":\"aufgabe.ungueltig\"}")));
        Assert.That(ungueltigerInstanzkopf, Is.EqualTo((400, "{\"fehler\":\"instanz.ungueltig\"}")));
        Assert.That(zuGross.Status, Is.EqualTo(413), "ein zu großer Körper gewinnt vor beginn");
        Assert.That(zuGross.Kopfzeilen.Any(zeile => zeile.StartsWith("connection: close", StringComparison.OrdinalIgnoreCase)), Is.True);
        Assert.That(ohneFehler, Is.EqualTo((400, Sperre)));
        Assert.That(koerper.Status, Is.Not.EqualTo(500));
    }

    [Test]
    public async Task D11_Wenn_beginn_am_Reservieren_oder_Lesen_steht_dann_wird_er_wie_heute_ignoriert()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var aufgabe = fall.Keys.Entwicklung.Aufgabe;

        var reserviert = await fall.Keys.RufeAsync("POST", $"{fall.ReservierungsPfad(aufgabe)}?beginn=kaputt", fall.Factory, zusatzkoepfe: AlsAgent.Koepfe("entw", "lauf-7"));
        var gelesen = await fall.Keys.RufeAsync("GET", $"/api/aufgaben/{aufgabe}?beginn=kaputt", fall.Factory);

        Assert.That(reserviert.Status, Is.EqualTo(200), reserviert.Inhalt);
        Assert.That(gelesen.Status, Is.EqualTo(200), gelesen.Inhalt);
    }

    [Test]
    public async Task F1_Wenn_beginn_oder_Kennung_eine_Marke_tragen_dann_steht_sie_in_keinem_Protokoll_und_das_Geaenderte_ist_als_ergebnis_gezaehlt()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var aufgabe = fall.Keys.Entwicklung.Aufgabe;
        var mi = await fall.SitzungVonMiAsync();
        await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7");

        await fall.GibFreiMitAbfrageteilAsync(aufgabe.ToString(), "beginn=zqx7beginn", fall.Factory);
        var geaendert = await fall.GibFreiMitBeginnAsync(aufgabe, null, mi, null, "2026-01-01T00:00:00Z", "zqx7marke");

        Assert.That(geaendert.Status, Is.EqualTo(409));
        Assert.That(fall.Keys.Instanz.Konsolenausgabe(), Has.None.Contains("zqx7").IgnoreCase);
        Assert.That(fall.Keys.Instanz.Dateiprotokoll().Select(zeile => zeile.Roh), Has.None.Contains("zqx7").IgnoreCase);
        var zeilen = fall.Keys.Instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "aufgabe.freigegeben").ToList();
        Assert.That(zeilen.Select(zeile => zeile.Roh), Has.Some.Contains("\"ergebnis\":\"geaendert\""));
        Assert.That(JsonDocument.Parse(geaendert.Inhalt).RootElement.GetProperty("fehler").GetString(), Is.EqualTo("reservierung.geaendert"));
    }
}
