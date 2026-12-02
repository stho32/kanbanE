using KanbanE.AcceptanceTests.Testsprache.Ablage;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Ablage;

public sealed class AblageordnerSehenTests
{
    [Test]
    public async Task Wenn_der_superadmin_den_ablageordner_ansieht_dann_nennt_die_ansicht_pfad_zustand_festlegung_und_keine_frueheren()
    {
        await using var instanz = await Ablageverwaltung.GegebenEineEingerichteteInstanzAsync();

        var antwort = await instanz.WennDerSuperadminDenAblageordnerAnsiehtAsync();

        var ansicht = Ablageverwaltung.AnsichtAus(antwort);
        Assert.That(ansicht, Is.EqualTo(ansicht with { Id = 1, Pfad = instanz.OrdnerA, Erreichbar = true, Schreibbar = true, HatPruefzeit = true, FestgelegtVon = "sa" }));
        Assert.That(ansicht.Frueher, Is.Empty);
        Assert.That(AblageApi.VerbietetZwischenspeicher(antwort), Is.True);
        Assert.That(antwort.Kopfzeilen, Has.None.StartWith("etag:").And.None.StartWith("last-modified:"));
        Assert.That(Directory.GetFileSystemEntries(instanz.OrdnerA), Is.Empty);
    }

    [Test]
    public async Task Wenn_ohne_sitzung_als_mi_mit_key_mit_fremder_herkunft_oder_unter_der_passwortpflicht_gelesen_wird_dann_wird_abgewiesen_ohne_pfad()
    {
        await using var instanz = await Ablageverwaltung.GegebenEineEingerichteteInstanzAsync("Marke-Ablage-4711");
        var api = instanz.Api;
        var mi = await instanz.MiMeldetSichAnAsync();
        var keyVonSa = await instanz.KeyVonAsync(instanz.Sa);
        var keyVonMi = await instanz.KeyVonAsync(mi);

        var abweisungen = new (Apiantwort Antwort, int Status, string Fehler)[]
        {
            (await api.LiesAsync(null), 401, "anmeldung.erforderlich"),
            (await api.LiesAsync("__Host-kanbanE-sitzung=erfunden"), 401, "anmeldung.erforderlich"),
            (await api.LiesAsync(mi), 403, "recht.fehlt"),
            (await api.LiesAsync(null, autorisierung: keyVonSa), 403, "anmeldung.sitzung-erforderlich"),
            (await api.LiesAsync(null, autorisierung: keyVonMi), 403, "anmeldung.sitzung-erforderlich"),
            (await api.LiesAsync(instanz.Sa, autorisierung: keyVonMi), 403, "anmeldung.sitzung-erforderlich"),
            (await api.LiesAsync(instanz.Sa, autorisierung: "Bearer falsch"), 401, "anmeldung.erforderlich"),
            (await api.LiesAsync(instanz.Sa, herkunft: "https://boese.example"), 403, "herkunft.unzulaessig"),
            (await api.LiesAsync(instanz.Sa, abrufStelle: "cross-site"), 403, "herkunft.unzulaessig"),
            (await api.LiesAsync(instanz.Sa, abrufStelle: "same-site"), 403, "herkunft.unzulaessig")
        };
        var eigeneHerkunft = await api.LiesAsync(instanz.Sa, herkunft: instanz.Einrichtung.Instanz.Adresse, abrufStelle: "same-origin");
        await Passwortpflichtsetzer.SetzeBeiBestehenderSitzungAsync(instanz.Einrichtung.Verbindungszeichenfolge, "superadmin");
        var unterPflicht = await api.LiesAsync(instanz.Sa);
        var keyUnterPflicht = await api.LiesAsync(null, autorisierung: keyVonSa);

        foreach (var (antwort, status, fehler) in abweisungen.Append((unterPflicht, 403, "passwort.wechsel-erforderlich"))
                     .Append((keyUnterPflicht, 403, "anmeldung.sitzung-erforderlich")))
        {
            Assert.That((antwort.Status, AblageApi.Fehlercode(antwort)), Is.EqualTo((status, fehler)), antwort.Inhalt);
            Assert.That(antwort.Inhalt, Does.Not.Contain("Marke-Ablage-4711"));
            Assert.That(AblageApi.VerbietetZwischenspeicher(antwort), Is.True);
        }
        Assert.That(eigeneHerkunft.Inhalt, Does.Contain("Marke-Ablage-4711"), "Positivkontrolle: der Weg nennt den Pfad dem Superadmin.");
    }

    [Test]
    public async Task Wenn_alle_registrierten_lesewege_abgetastet_werden_dann_steht_der_pfad_nur_in_der_ablageansicht_des_superadmin()
    {
        await using var instanz = await Ablageverwaltung.GegebenEineEingerichteteInstanzAsync("Marke-Ablage-4711");
        var mi = await instanz.MiMeldetSichAnAsync();
        var keyVonSa = await instanz.KeyVonAsync(instanz.Sa);
        var lesewege = instanz.Einrichtung.RegistrierteApiWege()
            .Where(weg => weg.StartsWith("GET ", StringComparison.Ordinal) && !weg.Contains('{'))
            .Select(weg => weg[4..])
            .ToList();

        var fundstellen = new List<string>();
        foreach (var weg in lesewege)
        {
            var kurzlebig = weg.Contains("strom", StringComparison.OrdinalIgnoreCase);
            if (kurzlebig)
            {
                continue;
            }
            foreach (var (wer, cookie, autorisierung) in new[] { ("sa", instanz.Sa, (string?)null), ("mi", mi, null), ("anonym", null, null), ("key-sa", null, keyVonSa) })
            {
                var antwort = await instanz.Api.LiesWegAsync(weg, cookie, autorisierung);
                if (antwort.Inhalt.Contains("Marke-Ablage-4711", StringComparison.Ordinal))
                {
                    fundstellen.Add($"{wer} {weg}");
                }
            }
        }

        Assert.That(lesewege, Has.Count.GreaterThanOrEqualTo(10).And.Contain("/api/instanz").And.Contain("/api/wer").And.Contain(AblageApi.Pfad));
        Assert.That(fundstellen, Is.EqualTo(new[] { "sa " + AblageApi.Pfad }));
    }

    [Test]
    public async Task Wenn_der_ordner_entfernt_wird_dann_ist_er_nicht_erreichbar_der_betrieb_laeuft_und_jeder_wechsel_steht_einmal_im_protokoll()
    {
        await using var instanz = await Ablageverwaltung.GegebenEineEingerichteteInstanzAsync();
        await instanz.WennDerSuperadminDenAblageordnerAnsiehtAsync();
        Directory.Delete(instanz.OrdnerA);

        var weg = new List<Ablageverwaltung.Ansicht>();
        for (var abruf = 0; abruf < 3; abruf++)
        {
            weg.Add(Ablageverwaltung.AnsichtAus(await instanz.WennDerSuperadminDenAblageordnerAnsiehtAsync()));
        }
        var boards = await instanz.Api.RufeAsync("GET", "/api/boards", instanz.Sa);
        var einrichtung = await instanz.Einrichtung.WennDieInstanzNachDerEinrichtungGefragtWirdAsync();
        var nichtErreichbar = instanz.ZeilenImProtokoll("ablage.nicht-erreichbar");
        Directory.CreateDirectory(instanz.OrdnerA);
        var wieder = Ablageverwaltung.AnsichtAus(await instanz.WennDerSuperadminDenAblageordnerAnsiehtAsync());
        await instanz.WennDerSuperadminDenAblageordnerAnsiehtAsync();

        Assert.That(weg.Select(ansicht => (ansicht.Erreichbar, ansicht.Schreibbar, ansicht.Pfad)), Is.All.EqualTo((false, false, instanz.OrdnerA)));
        Assert.That((boards.Status, einrichtung), Is.EqualTo((200, "abgeschlossen")));
        Assert.That(nichtErreichbar, Is.EqualTo(1));
        Assert.That((wieder.Erreichbar, wieder.Schreibbar), Is.EqualTo((true, true)));
        Assert.That(instanz.ZeilenImProtokoll("ablage.wieder-erreichbar"), Is.EqualTo(1));
        Assert.That(instanz.ZeilenImProtokoll("ablage.nicht-erreichbar"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_die_ablage_im_einrichtungsschritt_gelesen_wird_dann_antwortet_die_sperre_fuer_jeden()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        var api = new AblageApi(einrichtung.Instanz);
        var offen = await api.LiesAsync(null);
        var sa = await EingerichteteInstanz.LegeNurSuperadminFestAsync(einrichtung.Instanz);

        var antworten = new[] { await api.LiesAsync(sa), await api.LiesAsync(null), await api.LiesAsync(sa, herkunft: "https://boese.example"),
            await api.AendereAsync(1, einrichtung.Instanz.NeuerAblageordner(), sa) };

        Assert.That((offen.Status, AblageApi.Fehlercode(offen)), Is.EqualTo((409, "einrichtung.offen")));
        Assert.That(antworten.Select(antwort => (antwort.Status, AblageApi.Fehlercode(antwort))), Is.All.EqualTo((409, "einrichtung.ablage-fehlt")));
        Assert.That(await einrichtung.WennDieInstanzNachDerEinrichtungGefragtWirdAsync(), Is.EqualTo("ablage"));
    }
}
