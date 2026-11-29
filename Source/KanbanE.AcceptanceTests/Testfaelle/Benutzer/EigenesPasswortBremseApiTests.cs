using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Testsprache.Benutzer.EigenesPasswort;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzer;

[TestFixture, Category("Akzeptanz")]
public class EigenesPasswortBremseApiTests
{
    [Test]
    public async Task Wenn_mi_fuenfmal_das_bisherige_falsch_nennt_dann_429_passwort_warten_ohne_aenderung_und_die_anmeldung_ist_ebenfalls_gesperrt()
    {
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var passwort = new EigenesPasswort(instanz);
        var w1 = await passwort.MiIstAngemeldetAsync();
        var jb = await passwort.JbIstAngemeldetAsync();
        var hashVorher = await passwort.PasswortHashVonAsync("mi");
        await passwort.GegebenFehlversucheBeimAendernAsync(w1, 5);

        var gesperrt = await passwort.AendereAsync(w1);
        var anmeldung = await instanz.WennSichEinClientAnmeldetAsync("mi", Alt);
        var jbAendert = await passwort.AendereAsync(jb, PasswortVonJb, "jb-neues-passwort-2026");

        IstGesperrt(gesperrt, "passwort.warten");
        Assert.That(await passwort.PasswortHashVonAsync("mi"), Is.EqualTo(hashVorher), "kein neuer Hash geschrieben");
        Assert.That(anmeldung.Status, Is.EqualTo(429), "derselbe Zähler sperrt auch die Anmeldung von mi");
        Assert.That(anmeldung.Inhalt, Does.Contain("\"anmeldung.warten\""));
        Assert.That(jbAendert.Status, Is.EqualTo(204), "Positivkontrolle: dieselbe richtige Änderung gelingt für einen Benutzer ohne Fehlversuche");
    }

    [Test]
    public async Task Wenn_mi_fuenfmal_die_anmeldung_verfehlt_dann_ist_auch_seine_passwortaenderung_gesperrt_ohne_aenderung()
    {
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var passwort = new EigenesPasswort(instanz);
        var w1 = await passwort.MiIstAngemeldetAsync();
        var hashVorher = await passwort.PasswortHashVonAsync("mi");
        await passwort.GegebenFehlversucheBeimAnmeldenAsync(5);

        var gesperrt = await passwort.AendereAsync(w1);

        IstGesperrt(gesperrt, "passwort.warten");
        Assert.That(await passwort.PasswortHashVonAsync("mi"), Is.EqualTo(hashVorher));
    }

    [Test]
    public async Task Wenn_die_aenderung_gesperrt_abweist_dann_steht_genau_eine_zeile_anfrage_abgewiesen_und_eine_sperrzeile_ohne_die_passwoerter()
    {
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var passwort = new EigenesPasswort(instanz);
        var w1 = await passwort.MiIstAngemeldetAsync();
        await passwort.GegebenFehlversucheBeimAendernAsync(w1, 5);

        var gesperrt = await passwort.AendereAsync(w1);
        var gesehen = await instanz.ProtokollEnthaeltBinnenSekundenAsync(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Zahl("status") == 429, 10);

        IstGesperrt(gesperrt, "passwort.warten");
        Assert.That(gesehen, Is.True, string.Join(" | ", instanz.Konsolenausgabe()));
        var abgewiesen = instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Zahl("status") == 429).ToList();
        Assert.That(abgewiesen, Has.Count.EqualTo(1));
        Assert.That((abgewiesen[0].Text("grund"), abgewiesen[0].Text("pfad")), Is.EqualTo(("passwort.warten", PasswortaenderungApi.Pfad)));
        var sperrzeilen = instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "passwort.gesperrt").ToList();
        Assert.That(sperrzeilen, Has.Count.EqualTo(1), "die Sperre begann mit dem 5. Fehlversuch");
        Assert.That((sperrzeilen[0].Zahl("fehlversuche"), sperrzeilen[0].Zahl("wartezeitsekunden")), Is.EqualTo(((int?)5, (int?)30)));
        foreach (var geheimnis in new[] { Alt, Vertippt, Neu })
        {
            Assert.That(instanz.AlleGesendetenInhalte, Has.Some.Contains(geheimnis), $"Positivkontrolle: {geheimnis} wurde gesendet");
            Assert.That(instanz.Konsolenausgabe(), Has.None.Contain(geheimnis));
        }
    }

    [Test]
    public async Task Wenn_die_aenderung_zum_fuenften_mal_scheitert_und_dann_gesperrt_abweist_dann_steht_der_anmeldename_in_keiner_zeile_der_beiden_anfragen_in_konsole_und_datei()
    {
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        var passwort = new EigenesPasswort(instanz);
        var sitzung = await passwort.BenutzerIstAngemeldetAsync(Marke, $"{Marke}-passwort-4711", "marke");
        await passwort.GegebenFehlversucheBeimAendernAsync(sitzung, 4);

        var fuenfter = await passwort.AendereAsync(sitzung, Vertippt);
        var gesperrt = await passwort.AendereAsync(sitzung, Vertippt);
        await instanz.BeendeGeordnetAsync();

        EigenesPasswort.IstFehler(fuenfter, 400, "passwort.bisheriges-falsch");
        IstGesperrt(gesperrt, "passwort.warten");
        foreach (var (senke, zeilen) in new[] { ("Konsole", instanz.Konsolenprotokoll()), ("Datei", instanz.Dateiprotokoll()) })
        {
            var sperrzeile = zeilen.Single(zeile => zeile.Ereignis == "passwort.gesperrt");
            var abweisungDes429 = zeilen.Single(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Zahl("status") == 429);
            Assert.That((sperrzeile.Zahl("fehlversuche"), sperrzeile.Zahl("wartezeitsekunden")), Is.EqualTo(((int?)5, (int?)30)), $"{senke}: Sperrzeile");
            var beide = zeilen.Where(zeile => zeile.Anfrage == sperrzeile.Anfrage || zeile.Anfrage == abweisungDes429.Anfrage).ToList();
            Assert.That(beide.Where(zeile => zeile.Ereignis == "passwort.aenderung-abgewiesen").Select(zeile => zeile.Text("grund")),
                Is.EquivalentTo(new[] { "passwort.bisheriges-falsch", "passwort.warten" }), $"{senke}: Positivkontrolle, die Zeilen der beiden Anfragen sind da");
            Assert.That(beide.Count(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Anfrage == abweisungDes429.Anfrage), Is.EqualTo(1), $"{senke}: eine Zeile je Abweisung");
            Assert.That(beide.Select(zeile => zeile.Roh), Has.None.Contain(Marke), $"{senke}: der Anmeldename steht in keiner Zeile der beiden Anfragen");
            Assert.That(beide.Where(zeile => zeile.Ereignis == "passwort.aenderung-abgewiesen").Select(zeile => zeile.Zahl("benutzerid") ?? 0), Has.All.GreaterThan(0), $"{senke}: nur die Benutzer-ID als Bezug");
        }
    }

    [Test]
    public async Task Wenn_viele_aenderungen_gleichzeitig_auf_einen_pruefplatz_warten_dann_steht_der_anmeldename_in_keiner_zeile_der_503_in_konsole_und_datei()
    {
        var einPlatz = new Dictionary<string, string> { ["DOTNET_PROCESSOR_COUNT"] = "2" };
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync(umgebung: einPlatz);
        var passwort = new EigenesPasswort(instanz);

        var antworten = await FlutVonAenderungenAsync(passwort, Marke);
        await instanz.BeendeGeordnetAsync();

        var ueberlastet = antworten.Where(versuch => versuch.Antwort.Status == 503).ToArray();
        Assert.That(ueberlastet, Is.Not.Empty, "Positivkontrolle: es gab eine 503");
        foreach (var (senke, zeilen) in new[] { ("Konsole", instanz.Konsolenprotokoll()), ("Datei", instanz.Dateiprotokoll()) })
        {
            var zeilenDerAbweisung = zeilen.Where(zeile => zeile.Ereignis == "passwort.aenderung-abgewiesen" && zeile.Text("grund") == "passwort.ueberlastet").ToList();
            Assert.That(zeilenDerAbweisung, Has.Count.EqualTo(ueberlastet.Length), $"{senke}: je 503 eine Zeile der Passwortänderung");
            var anfragen = zeilenDerAbweisung.Select(zeile => zeile.Anfrage).ToHashSet();
            var abweisungen = zeilen.Where(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Zahl("status") == 503).ToList();
            Assert.That(abweisungen, Has.Count.EqualTo(ueberlastet.Length), $"{senke}: je 503 genau eine Zeile anfrage.abgewiesen");
            var dieserAnfragen = zeilen.Where(zeile => anfragen.Contains(zeile.Anfrage)).ToList();
            Assert.That(dieserAnfragen.Select(zeile => zeile.Roh), Has.None.Contain(Marke), $"{senke}: der Anmeldename steht in keiner Zeile der 503-Anfragen");
        }
    }

    [Test]
    public async Task Wenn_viele_aenderungen_gleichzeitig_auf_einen_pruefplatz_warten_dann_503_passwort_ueberlastet_und_deren_versuch_zaehlt_nicht()
    {
        var einPlatz = new Dictionary<string, string> { ["DOTNET_PROCESSOR_COUNT"] = "2" };
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync(umgebung: einPlatz);
        var passwort = new EigenesPasswort(instanz);

        var antworten = await FlutVonAenderungenAsync(passwort, "flut");

        var ueberlastet = antworten.Where(versuch => versuch.Antwort.Status == 503).ToArray();
        var geprueft = antworten.Where(versuch => versuch.Antwort.Status == 400).ToArray();
        Assert.That(geprueft, Is.Not.Empty, "Positivkontrolle: der erste Versuch bekam den Platz und wurde geprüft");
        Assert.That(ueberlastet, Is.Not.Empty);
        Assert.That(ueberlastet.Length + geprueft.Length, Is.EqualTo(antworten.Length));
        Assert.That(ueberlastet.Select(versuch => versuch.Antwort.Inhalt).Distinct(), Is.EqualTo(new[] { "{\"fehler\":\"passwort.ueberlastet\"}" }));
        Assert.That(ueberlastet.All(versuch => versuch.Antwort.Kopfzeilen.Contains("retry-after: 1")), Is.True);
        Assert.That(ueberlastet.All(versuch => versuch.Antwort.GesetzteCookies.Length == 0), Is.True);

        var abgewiesener = ueberlastet[0];
        await passwort.GegebenFehlversucheBeimAendernAsync(abgewiesener.Sitzung, 5);
        var sechster = await passwort.AendereAsync(abgewiesener.Sitzung, Vertippt);
        Assert.That(sechster.Status, Is.EqualTo(429), "erst nach 5 geprüften Versuchen; die überlastete Änderung zählte nicht mit");
        Assert.That(await instanz.ProtokollEnthaeltBinnenSekundenAsync(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Zahl("status") == 429, 10), Is.True);
        var abgewiesen = instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Zahl("status") == 503).ToArray();
        Assert.That(abgewiesen, Has.Length.EqualTo(ueberlastet.Length), "je 503 genau eine Zeile anfrage.abgewiesen");
        Assert.That(abgewiesen.Select(zeile => zeile.Text("grund")).Distinct(), Is.EqualTo(new[] { "passwort.ueberlastet" }));
    }

    private const string Marke = "Kanbane-Marke-7741";

    private static async Task<(string Name, string Sitzung, Apiantwort Antwort)[]> FlutVonAenderungenAsync(EigenesPasswort passwort, string praefix)
    {
        var benutzer = new List<(string Name, string Sitzung)>();
        foreach (var nummer in Enumerable.Range(1, 30))
        {
            var name = $"{praefix}{nummer:00}";
            benutzer.Add((name, await passwort.BenutzerIstAngemeldetAsync(name, $"{name}-passwort-4711", $"f{nummer:00}")));
        }

        var versuche = benutzer.Select(person => Task.Run(async () => (person.Name, person.Sitzung, Antwort: await passwort.AendereAsync(person.Sitzung, Vertippt)))).ToArray();
        return await Task.WhenAll(versuche);
    }
}
