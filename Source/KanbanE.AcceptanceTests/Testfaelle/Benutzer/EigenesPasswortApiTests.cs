using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Testsprache.Benutzer.EigenesPasswort;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzer;

[TestFixture, Category("Akzeptanz")]
public class EigenesPasswortApiTests
{
    [Test]
    public async Task Wenn_mi_aendert_dann_gilt_nur_das_neue_und_nur_seine_andere_sitzung_endet()
    {
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var passwort = new EigenesPasswort(instanz);
        var w1 = await passwort.MiIstAngemeldetAsync();
        var w2 = await passwort.MiIstAngemeldetAsync();
        var w3 = await passwort.JbIstAngemeldetAsync();
        await passwort.SitzungGehoertAsync(w2, "mi");

        var antwort = await passwort.AendereAsync(w1);

        Assert.That(antwort.Status, Is.EqualTo(204));
        Assert.That(antwort.Inhalt, Is.Empty);
        Assert.That(antwort.GesetzteCookies, Is.Empty);
        await passwort.SitzungGehoertAsync(w1, "mi");
        await passwort.SitzungIstBeendetAsync(w2);
        await passwort.SitzungGehoertAsync(w3, "jb");
        await passwort.NurDiesesPasswortGiltAsync(Neu, Alt);
    }

    [TestCase(false), TestCase(true)]
    public async Task Wenn_das_bisherige_falsch_ist_dann_bleiben_passwort_und_sitzungen(bool zuLang)
    {
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var passwort = new EigenesPasswort(instanz);
        var w1 = await passwort.MiIstAngemeldetAsync();
        var w2 = await passwort.MiIstAngemeldetAsync();
        var bisheriges = Vertippt;
        if (zuLang)
        {
            bisheriges = new string('a', 129);
        }

        IstFehler(await passwort.AendereAsync(w1, bisheriges), 400, "passwort.bisheriges-falsch");

        await passwort.SitzungGehoertAsync(w1, "mi");
        await passwort.SitzungGehoertAsync(w2, "mi");
        await passwort.NurDiesesPasswortGiltAsync(Alt, Neu);
    }

    [TestCase(11, "passwort.zu-kurz"), TestCase(129, "passwort.zu-lang")]
    public async Task Wenn_das_neue_die_regel_verletzt_dann_bleibt_das_alte_gueltig(int laenge, string fehler)
    {
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var passwort = new EigenesPasswort(instanz);
        var w1 = await passwort.MiIstAngemeldetAsync();
        var neues = new string('a', laenge);

        IstFehler(await passwort.AendereAsync(w1, neues: neues), 400, fehler);

        await passwort.NurDiesesPasswortGiltAsync(Alt, neues);
    }

    [TestCase("zwoelf-zei12"), TestCase(Alt)]
    public async Task Wenn_das_neue_zulaessig_ist_dann_endet_die_andere_sitzung(string neues)
    {
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var passwort = new EigenesPasswort(instanz);
        var w1 = await passwort.MiIstAngemeldetAsync();
        var w2 = await passwort.MiIstAngemeldetAsync();

        Assert.That((await passwort.AendereAsync(w1, neues: neues)).Status, Is.EqualTo(204));

        await passwort.SitzungIstBeendetAsync(w2);
        await passwort.NurDiesesPasswortGiltAsync(neues, Vertippt);
    }

    [TestCase("falscher Typ", 415, "anfrage.kein-json")]
    [TestCase("fehlendes Feld", 400, "anfrage.ungueltig")]
    [TestCase("Zahl statt Text", 400, "anfrage.ungueltig")]
    [TestCase("zu groß", 413, "anfrage.zu-gross")]
    [TestCase("gestückelt zu groß", 413, "anfrage.zu-gross")]
    public async Task Wenn_der_koerper_ungueltig_ist_dann_bleibt_das_alte_passwort(string variante, int status, string fehler)
    {
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var passwort = new EigenesPasswort(instanz);
        var w1 = await passwort.MiIstAngemeldetAsync();
        const string korrekt = "{\"bisheriges\":\"" + Alt + "\",\"neues\":\"" + Neu + "\"}";
        var inhalt = variante switch
        {
            "fehlendes Feld" => "{\"neues\":\"" + Neu + "\"}",
            "Zahl statt Text" => "{\"bisheriges\":42,\"neues\":\"" + Neu + "\"}",
            "zu groß" or "gestückelt zu groß" => korrekt.PadRight(16 * 1024 + 1),
            "falscher Typ" => korrekt,
            _ => throw new ArgumentOutOfRangeException(nameof(variante))
        };
        var typ = "application/json";
        if (variante == "falscher Typ")
        {
            typ = "text/plain";
        }

        IstFehler(await passwort.SendeKoerperAsync(w1, inhalt, typ, variante == "gestückelt zu groß"), status, fehler);

        await passwort.NurDiesesPasswortGiltAsync(Alt, Neu);
    }

    [Test]
    public async Task Wenn_sitzung_fehlend_oder_herkunft_fremd_ist_dann_aendert_nur_die_eigene_herkunft()
    {
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var passwort = new EigenesPasswort(instanz);
        var w1 = await passwort.MiIstAngemeldetAsync();

        IstFehler(await passwort.AendereAsync(null), 401, "anmeldung.erforderlich");
        IstFehler(await passwort.AendereAsync(w1, herkunft: AnmeldenUndAbmelden.FremdeHerkunft), 403, "herkunft.unzulaessig");
        IstFehler(await passwort.AendereAsync(w1, abrufStelle: "cross-site"), 403, "herkunft.unzulaessig");
        await passwort.NurDiesesPasswortGiltAsync(Alt, Neu);
        Assert.That((await passwort.AendereAsync(w1, herkunft: instanz.EigeneHerkunft)).Status, Is.EqualTo(204));
        await passwort.NurDiesesPasswortGiltAsync(Neu, Alt);
    }

    [Test]
    public async Task Wenn_mi_scheitert_und_dann_aendert_dann_protokolliert_die_instanz_nur_den_ausgang()
    {
        const string falsch = "Kanbane-Marke-5517";
        const string neu = "Kanbane-Marke-6628-neu";
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var passwort = new EigenesPasswort(instanz);
        var w1 = await passwort.MiIstAngemeldetAsync();
        var w2 = await passwort.MiIstAngemeldetAsync();

        IstFehler(await passwort.AendereAsync(w1, falsch, neu), 400, "passwort.bisheriges-falsch");
        Assert.That((await passwort.AendereAsync(w1, Alt, neu)).Status, Is.EqualTo(204));
        await passwort.SitzungIstBeendetAsync(w2);

        var geaendert = await instanz.ProtokollEnthaeltBinnenSekundenAsync(zeile => zeile.Ereignis == "passwort.geaendert" && zeile.Text("benutzer") == "mi" && zeile.Zahl("beendetesitzungen") == 1, 10);
        Assert.That(geaendert, Is.True, string.Join(" | ", instanz.Konsolenausgabe()));
        var ausgabe = instanz.Konsolenausgabe();
        var protokoll = instanz.Konsolenprotokoll();
        Assert.That(protokoll.Count(zeile => zeile.Ereignis == "passwort.geaendert"), Is.EqualTo(1));
        Assert.That(protokoll.Count(zeile => zeile.Ereignis == "passwort.aenderung-abgewiesen" && zeile.Text("grund") == "passwort.bisheriges-falsch"), Is.EqualTo(1));
        foreach (var geheimnis in new[] { falsch, neu, Alt })
        {
            Assert.That(instanz.AlleGesendetenInhalte, Has.Some.Contains(geheimnis));
            Assert.That(ausgabe, Has.None.Contains(geheimnis));
            Assert.That(instanz.AlleAntworten.Select(antwort => antwort.Inhalt + string.Join(";", antwort.Kopfzeilen)), Has.None.Contains(geheimnis));
        }
    }

    [TestCase(1), TestCase(2), TestCase(3), TestCase(4), TestCase(5), TestCase(6)]
    public async Task Wenn_mi_aendert_waehrend_sechs_clients_sich_mit_dem_alten_passwort_anmelden_dann_lebt_danach_keine_sitzung_mit_dem_alten(int lauf)
    {
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var passwort = new EigenesPasswort(instanz);
        var w1 = await passwort.MiIstAngemeldetAsync();
        var schleifen = passwort.StarteAnmeldeschleifenMitAltemPasswort(6);
        await Task.Delay(1000);

        var antwort = await passwort.AendereAsync(w1);
        await Task.Delay(500);
        await schleifen.HalteAnAsync();

        Assert.That(antwort.Status, Is.EqualTo(204), $"Lauf {lauf}");
        Assert.That(schleifen.Sitzungen, Is.Not.Empty, "Positivkontrolle: vor dem Wechsel gab es Anmeldungen mit dem alten Passwort");
        var nochGueltig = new List<string>();
        foreach (var sitzung in schleifen.Sitzungen)
        {
            if ((await instanz.WerBinIchAsync(sitzung)).Status == 200)
            {
                nochGueltig.Add(sitzung);
            }
        }

        Assert.That(nochGueltig, Is.Empty, "mit dem alten Passwort erhaltene Sitzungen, die den Wechsel überleben");
        await passwort.SitzungGehoertAsync(w1, "mi");
        await passwort.NurDiesesPasswortGiltImBestandAsync(Neu, Alt);
    }

    [Test]
    public async Task Wenn_mi_scheitert_und_dann_aendert_dann_stehen_beide_zeilen_in_konsole_und_datei_und_die_passwoerter_in_keiner_der_senken()
    {
        const string falsch = "Kanbane-Marke-5517";
        const string neu = "Kanbane-Marke-6628-neu";
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var passwort = new EigenesPasswort(instanz);
        var w1 = await passwort.MiIstAngemeldetAsync();
        var w2 = await passwort.MiIstAngemeldetAsync();

        IstFehler(await passwort.AendereAsync(w1, falsch, neu), 400, "passwort.bisheriges-falsch");
        Assert.That((await passwort.AendereAsync(w1, Alt, neu)).Status, Is.EqualTo(204));
        await passwort.SitzungIstBeendetAsync(w2);
        await instanz.BeendeGeordnetAsync();

        foreach (var senke in new[] { ("Konsole", instanz.Konsolenprotokoll()), ("Datei", instanz.Dateiprotokoll()) })
        {
            var zeilen = senke.Item2;
            var abgewiesen = zeilen.Where(zeile => zeile.Ereignis == "passwort.aenderung-abgewiesen" && zeile.Text("grund") == "passwort.bisheriges-falsch").ToList();
            var geaendert = zeilen.Where(zeile => zeile.Ereignis == "passwort.geaendert" && zeile.Text("benutzer") == "mi" && zeile.Zahl("beendetesitzungen") == 1).ToList();
            Assert.That(abgewiesen, Has.Count.EqualTo(1), $"{senke.Item1}: Abweisungszeile");
            Assert.That(geaendert, Has.Count.EqualTo(1), $"{senke.Item1}: Erfolgszeile");
        }

        var roheDatei = instanz.RoheDateizeilen();
        Assert.That(roheDatei, Is.Not.Empty, "Positivkontrolle: die Protokolldatei hat Zeilen");
        var senken = new Dictionary<string, IReadOnlyList<string>>
        {
            ["Konsole"] = instanz.Konsolenausgabe(),
            ["rohe Protokolldatei"] = roheDatei,
            ["Antworten"] = instanz.AlleAntworten.Select(antwort => antwort.Inhalt + string.Join(";", antwort.Kopfzeilen)).ToList()
        };
        foreach (var geheimnis in new[] { falsch, neu, Alt })
        {
            Assert.That(instanz.AlleGesendetenInhalte, Has.Some.Contains(geheimnis), $"Positivkontrolle: {geheimnis} wurde gesendet");
            Assert.Multiple(() =>
            {
                foreach (var (name, inhalt) in senken)
                {
                    Assert.That(inhalt, Has.None.Contains(geheimnis), $"{geheimnis} in {name}");
                }
            });
        }
    }

    [TestCase(Vertippt, Alt, "passwort.bisheriges-falsch", "Warning")]
    [TestCase(Alt, "kurz", "passwort.zu-kurz", "Information")]
    public async Task Wenn_die_aenderung_fachlich_abgewiesen_wird_dann_nennt_die_zeile_nur_die_benutzer_id_und_die_stufe_trennt_verdacht_von_vertippen(string bisheriges, string neues, string grund, string stufe)
    {
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var passwort = new EigenesPasswort(instanz);
        var w1 = await passwort.MiIstAngemeldetAsync();

        IstFehler(await passwort.AendereAsync(w1, bisheriges, neues), 400, grund);

        var gesehen = await instanz.ProtokollEnthaeltBinnenSekundenAsync(zeile => zeile.Ereignis == "passwort.aenderung-abgewiesen", 10);
        Assert.That(gesehen, Is.True, string.Join(" | ", instanz.Konsolenausgabe()));
        var zeile = instanz.Konsolenprotokoll().Single(z => z.Ereignis == "passwort.aenderung-abgewiesen");
        Assert.That((zeile.Text("grund"), zeile.Stufe), Is.EqualTo((grund, stufe)));
        Assert.That(zeile.Hat("benutzer"), Is.False, "der Anmeldename steht nicht in der Abweisung");
        Assert.That(zeile.Zahl("benutzerid"), Is.GreaterThan(0), "die Benutzer-ID ist der Bezug");
    }

    [TestCase("ohne Cookie", 401, "anmeldung.erforderlich")]
    [TestCase("ungültiger Cookie", 401, "anmeldung.erforderlich")]
    [TestCase("fremde Herkunft", 403, "herkunft.unzulaessig")]
    [TestCase("fremde Abrufstelle", 403, "herkunft.unzulaessig")]
    [TestCase("falscher Typ", 415, "anfrage.kein-json")]
    [TestCase("zu groß", 413, "anfrage.zu-gross")]
    [TestCase("fehlendes Feld", 400, "anfrage.ungueltig")]
    [TestCase("zu kurz", 400, "passwort.zu-kurz")]
    [TestCase("zu lang", 400, "passwort.zu-lang")]
    [TestCase("bisheriges falsch", 400, "passwort.bisheriges-falsch")]
    public async Task Wenn_die_aenderung_abgewiesen_wird_dann_steht_genau_eine_zeile_anfrage_abgewiesen_mit_dem_grund_ohne_die_marken(string variante, int status, string grund)
    {
        const string bisheriges = "Kanbane-Marke-1101-alt";
        const string neues = "Kanbane-Marke-2202-neu";
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var passwort = new EigenesPasswort(instanz);
        var w1 = await passwort.MiIstAngemeldetAsync();

        var antwort = await SendeVarianteAsync(passwort, instanz, w1, variante, bisheriges, neues);
        var gezaehlt = await instanz.ProtokollEnthaeltBinnenSekundenAsync(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Text("pfad") == PasswortaenderungApi.Pfad, 10);

        IstFehler(antwort, status, grund);
        Assert.That(gezaehlt, Is.True, string.Join(" | ", instanz.Konsolenausgabe()));
        var zeilen = instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Text("pfad") == PasswortaenderungApi.Pfad).ToList();
        Assert.That(zeilen, Has.Count.EqualTo(1));
        Assert.That((zeilen[0].Zahl("status"), zeilen[0].Text("grund")), Is.EqualTo(((int?)status, grund)));
        Assert.That(instanz.AlleGesendetenInhalte, Has.Some.Contains("Marke-"), "Positivkontrolle: die Marke wurde gesendet");
        Assert.That(instanz.Konsolenausgabe().Where(zeile => zeile.Contains("Marke-", StringComparison.Ordinal)), Is.Empty);
        await passwort.NurDiesesPasswortGiltAsync(Alt, Neu);
    }

    private static async Task<Apiantwort> SendeVarianteAsync(EigenesPasswort passwort, AnmeldenUndAbmelden instanz, string w1, string variante, string bisheriges, string neues)
    {
        var korrekt = "{\"bisheriges\":\"" + Alt + "\",\"neues\":\"" + bisheriges + neues + "\"}";
        return variante switch
        {
            "ohne Cookie" => await passwort.AendereAsync(null, bisheriges, neues),
            "ungültiger Cookie" => await passwort.AendereAsync("__Host-kanbanE-sitzung=erfunden" + bisheriges, bisheriges, neues),
            "fremde Herkunft" => await passwort.AendereAsync(w1, bisheriges, neues, herkunft: AnmeldenUndAbmelden.FremdeHerkunft),
            "fremde Abrufstelle" => await passwort.AendereAsync(w1, bisheriges, neues, abrufStelle: "cross-site"),
            "falscher Typ" => await passwort.SendeKoerperAsync(w1, korrekt, "text/plain", false),
            "zu groß" => await passwort.SendeKoerperAsync(w1, korrekt.PadRight(16 * 1024 + 1), "application/json", false),
            "fehlendes Feld" => await passwort.SendeKoerperAsync(w1, "{\"neues\":\"" + neues + "\"}", "application/json", false),
            "zu kurz" => await passwort.AendereAsync(w1, Alt, "Marke-12345"),
            "zu lang" => await passwort.AendereAsync(w1, Alt, "Kanbane-Marke-" + new string('a', 120)),
            "bisheriges falsch" => await passwort.AendereAsync(w1, bisheriges, neues),
            _ => throw new ArgumentOutOfRangeException(nameof(variante))
        };
    }
}
