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
    public async Task Wenn_viele_aenderungen_gleichzeitig_auf_einen_pruefplatz_warten_dann_503_passwort_ueberlastet_und_deren_versuch_zaehlt_nicht()
    {
        var einPlatz = new Dictionary<string, string> { ["DOTNET_PROCESSOR_COUNT"] = "2" };
        await using var instanz = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync(umgebung: einPlatz);
        var passwort = new EigenesPasswort(instanz);
        var benutzer = new List<(string Name, string Sitzung)>();
        foreach (var nummer in Enumerable.Range(1, 30))
        {
            var name = $"flut{nummer:00}";
            benutzer.Add((name, await passwort.BenutzerIstAngemeldetAsync(name, $"{name}-passwort-4711")));
        }

        var versuche = benutzer.Select(person => Task.Run(async () => (person.Name, person.Sitzung, Antwort: await passwort.AendereAsync(person.Sitzung, Vertippt)))).ToArray();
        var antworten = await Task.WhenAll(versuche);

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
}
