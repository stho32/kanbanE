using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anlegen;
using KanbanE.BL.Benutzer.Anmelden;
using KanbanE.BL.Benutzer.Bremse;
using KanbanE.BL.Benutzerverwaltung.Anmeldungseinrichten;
using KanbanE.BL.Benutzerverwaltung.Kuerzelwechsel;
using KanbanE.BL.Benutzerverwaltung.Zustandswechsel;
using KanbanE.BL.IntegrationTests.Benutzer.Anlegen;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Personen.Zustand;

namespace KanbanE.BL.IntegrationTests.Benutzerverwaltung.Anmeldungseinrichten;

// B0677 (R00059, Angriffsmatrix I0206 K1, A1, A3, A9, Z1–Z9, W1–W6, N1–N3, H1, H2, E3, E6): der Interactor über echte Datenbank.
[TestFixture]
public sealed class AnmeldungEinrichtenTests
{
    private const string Nirgends = "Server=127.0.0.1,1;Database=gibtEsNicht;User Id=x;Password=x;Connect Timeout=1";
    private const string Erstpasswort = "Erstpasswort-2026";

    [Test]
    public async Task K1_Z9_E3_H1_Wenn_der_Superadmin_pk_die_Anmeldung_pkoch_einrichtet_dann_haengt_genau_eine_Benutzerzeile_an_derselben_Person()
    {
        await using var welt = await Anmeldungswelt.AnlegenAsync();
        var interactor = Interactor(welt, out var hasher);
        var pk = await welt.PersonIdAsync("pk");
        var personVorher = await welt.PersonenzeileAsync("pk");
        var personenVorher = await welt.AnzahlPersonenAsync();
        var jetzt = welt.Uhr.Jetzt;

        var ergebnis = await interactor.AusfuehrenAsync(welt.Superadmin, "pk", "pkoch", Erstpasswort, default);

        var eingerichtet = ergebnis as Anmeldungseinrichtung.Eingerichtet;
        Assert.That(eingerichtet, Is.Not.Null, ergebnis.ToString());
        Assert.That((eingerichtet!.Kuerzel, eingerichtet.Anmeldename, eingerichtet.PersonId), Is.EqualTo(("pk", "pkoch", pk)));
        Assert.That(await welt.AnzahlBenutzerzeilenAnAsync("pk"), Is.EqualTo(1));
        Assert.That(await welt.BenutzerzeileAnAsync("pk"),
            Is.EqualTo($"pkoch|0|1|{welt.Superadmin.Id}|{jetzt:O}|offen|{GestelltesPasswortverfahren.FesterHash.Wert}"),
            "kein Superadmin, Passwortpflicht gesetzt, vom Superadmin eingerichtet, Hash statt Klartext");
        Assert.That(await welt.PersonenzeileAsync("pk"), Is.EqualTo(personVorher), "Id, Kürzel, Name, Art, Anleger und Zustand der Person bleiben");
        Assert.That(await welt.AnzahlPersonenAsync(), Is.EqualTo(personenVorher), "keine neue Person");
        Assert.That(await welt.ZustaendigeAsync("Login reparieren"), Is.EqualTo("pk"));
        Assert.That(await welt.ZustaendigeAsync("Testfall schreiben"), Is.EqualTo("mi,pk"));
        Assert.That(hasher.AnzahlHashes, Is.EqualTo(1));
        Assert.That(await welt.NeueSitzungenKeysUndRechteAnAsync("pk"), Is.EqualTo(0), "weder Sitzung noch Key noch Board-Recht werden mitgegeben");
        Assert.That(await welt.EreignisseAsync(), Is.EqualTo($"{eingerichtet.BenutzerId}|{welt.Superadmin.Id}|benutzer.anmeldung-eingerichtet|{{\"wiedereingerichtet\":false}}|{jetzt:O}"),
            "genau ein Ereignis, der Wert nennt weder Kürzel noch Anmeldename noch Name");
        await welt.PruefeInvariantenAsync();
    }

    [Test]
    public async Task A1_A3_Wenn_der_Aufrufer_kein_Superadmin_mit_Sitzung_ist_dann_ist_es_kein_Recht_ohne_Datenbank_und_ohne_Hash()
    {
        var hasher = new GestelltesPasswortverfahren();
        var interactor = new AnmeldungEinrichten(Nirgends, hasher, new Fehlversuchsbremse(TimeProvider.System), TimeProvider.System);
        var superadmin = new AngemeldeterBenutzer(1, "admin", "sa", true, Sitzungswert.IdHashVon("x"), false, 1, Zugangsart.Sitzung);
        var aufrufer = new[]
        {
            superadmin with { IstSuperadmin = false },
            superadmin with { Zugang = Zugangsart.Key },
            superadmin with { IstSuperadmin = false, Zugang = Zugangsart.Key }
        };

        foreach (var wer in aufrufer)
        {
            foreach (var kuerzel in new[] { "pk", "jb", "entw", "hk", "tk", "sa", "zz", "PK", "pk " })
            {
                var ergebnis = await interactor.AusfuehrenAsync(wer, kuerzel, "pkoch", Erstpasswort, default);

                Assert.That(ergebnis, Is.EqualTo(new Anmeldungseinrichtung.KeinRecht()), $"{wer.Zugang}/{wer.IstSuperadmin}/{kuerzel}");
            }
        }

        Assert.That(hasher.AnzahlHashes, Is.EqualTo(0));
    }

    [Test]
    public async Task A3_Positivkontrolle_Wenn_dieselben_Eingaben_der_Superadmin_mit_Sitzung_schickt_dann_ist_es_kein_Recht_Fehler()
    {
        await using var welt = await Anmeldungswelt.AnlegenAsync();
        var interactor = Interactor(welt, out _);

        var key = await interactor.AusfuehrenAsync(welt.SuperadminMitKey, "pk", "pkoch", Erstpasswort, default);
        var mi = await interactor.AusfuehrenAsync(welt.Mi, "pk", "pkoch", Erstpasswort, default);
        var sitzung = await interactor.AusfuehrenAsync(welt.Superadmin, "pk", "pkoch", Erstpasswort, default);

        Assert.That(key, Is.EqualTo(new Anmeldungseinrichtung.KeinRecht()));
        Assert.That(mi, Is.EqualTo(new Anmeldungseinrichtung.KeinRecht()));
        Assert.That(sitzung, Is.TypeOf<Anmeldungseinrichtung.Eingerichtet>());
    }

    [Test]
    public async Task A9_K11_Wenn_zwei_Fehler_zugleich_vorliegen_dann_gewinnt_die_Form_vor_unbekannt_und_vor_dem_Zustand_ohne_Datenbank_und_ohne_Hash()
    {
        var hasher = new GestelltesPasswortverfahren();
        var interactor = new AnmeldungEinrichten(Nirgends, hasher, new Fehlversuchsbremse(TimeProvider.System), TimeProvider.System);
        var superadmin = new AngemeldeterBenutzer(1, "admin", "sa", true, Sitzungswert.IdHashVon("x"), false, 1, Zugangsart.Sitzung);

        var nameVorUnbekannt = await interactor.AusfuehrenAsync(superadmin, "PK", "p koch", Erstpasswort, default);
        var nameVorAgent = await interactor.AusfuehrenAsync(superadmin, "entw", "p koch", Erstpasswort, default);
        var passwortVorGeloescht = await interactor.AusfuehrenAsync(superadmin, "tk", "pkoch", new string('x', 11), default);
        var nameVorPasswort = await interactor.AusfuehrenAsync(superadmin, "pk", "p koch", "kurz", default);

        Assert.That(nameVorUnbekannt, Is.EqualTo(new Anmeldungseinrichtung.Ungueltig("anmeldename.ungueltig")));
        Assert.That(nameVorAgent, Is.EqualTo(new Anmeldungseinrichtung.Ungueltig("anmeldename.ungueltig")));
        Assert.That(passwortVorGeloescht, Is.EqualTo(new Anmeldungseinrichtung.Ungueltig("passwort.zu-kurz")));
        Assert.That(nameVorPasswort, Is.EqualTo(new Anmeldungseinrichtung.Ungueltig("anmeldename.ungueltig")));
        Assert.That(hasher.AnzahlHashes, Is.EqualTo(0));
    }

    [TestCase("hk", "person.stillgelegt")]
    [TestCase("jb", "person.hat-benutzer")]
    [TestCase("mi", "person.hat-benutzer")]
    [TestCase("sa", "person.hat-benutzer")]
    [TestCase("tk", "benutzer.geloescht")]
    [TestCase("entw", "person.ist-agent")]
    [TestCase("arch", "person.ist-agent")]
    [TestCase("7", "person.ist-agent")]
    public async Task Z2_Z7_Wenn_die_Person_nicht_Zustand_1_ist_dann_ist_sie_abgewiesen_ohne_Hash_ohne_Zeile_und_ohne_Ereignis(string kuerzel, string erwartet)
    {
        await using var welt = await Anmeldungswelt.AnlegenAsync();
        var interactor = Interactor(welt, out var hasher);
        var standVorher = await welt.StandAsync();
        var jbVorher = await welt.BenutzerzeileAnAsync("jb");

        var ergebnis = await interactor.AusfuehrenAsync(welt.Superadmin, kuerzel, "pkoch", Erstpasswort, default);

        Assert.That(ergebnis, Is.EqualTo(new Anmeldungseinrichtung.Abgewiesen(erwartet)));
        Assert.That(await welt.StandAsync(), Is.EqualTo(standVorher), "keine Tabelle ändert sich");
        Assert.That(await welt.BenutzerzeileAnAsync("jb"), Is.EqualTo(jbVorher), "das Passwort eines Bestehenden wird nie überschrieben");
        Assert.That(hasher.AnzahlHashes, Is.EqualTo(0), "die Vorprüfung geht dem Hash voraus");
        Assert.That(await welt.AnzahlEreignisseAsync(), Is.EqualTo(0));
        Assert.That(await interactor.AusfuehrenAsync(welt.Superadmin, "pk", "pkoch", Erstpasswort, default), Is.TypeOf<Anmeldungseinrichtung.Eingerichtet>(), "Positivkontrolle");
    }

    [TestCase("zz")]
    [TestCase("PK")]
    [TestCase("Pk")]
    [TestCase("pk ")]
    [TestCase(" pk")]
    [TestCase("pk\n")]
    [TestCase("pk ")]
    [TestCase("pk​")]
    [TestCase("ｐｋ")]
    [TestCase("рk")]
    [TestCase("pḱ")]
    [TestCase("3")]
    [TestCase("10")]
    [TestCase("")]
    [TestCase("pkpkpkpkpk")]
    public async Task Z6_P1_P3_P7_Wenn_das_Kuerzel_binaer_keine_Person_trifft_dann_ist_sie_unbekannt_auch_nicht_ueber_die_Id_ohne_Hash(string kuerzel)
    {
        await using var welt = await Anmeldungswelt.AnlegenAsync();
        var interactor = Interactor(welt, out var hasher);
        var standVorher = await welt.StandAsync();

        var ergebnis = await interactor.AusfuehrenAsync(welt.Superadmin, kuerzel, "pkoch", Erstpasswort, default);

        Assert.That(ergebnis, Is.EqualTo(new Anmeldungseinrichtung.Unbekannt()));
        Assert.That(await welt.StandAsync(), Is.EqualTo(standVorher));
        Assert.That(hasher.AnzahlHashes, Is.EqualTo(0));
        Assert.That(await interactor.AusfuehrenAsync(welt.Superadmin, "pk", "pkoch", Erstpasswort, default), Is.TypeOf<Anmeldungseinrichtung.Eingerichtet>(), "Positivkontrolle");
    }

    [TestCase("jb")]
    [TestCase("JB")]
    [TestCase("Jb")]
    [TestCase("superadmin")]
    [TestCase("SUPERADMIN")]
    [TestCase("tk")]
    public async Task N1_N2_N3_Wenn_der_Anmeldename_schon_vergeben_ist_auch_ohne_Gross_Klein_und_auch_der_eines_Geloeschten_dann_bleibt_pk_ohne_Benutzer(string name)
    {
        await using var welt = await Anmeldungswelt.AnlegenAsync();
        var interactor = Interactor(welt, out _);
        var standVorher = await welt.StandAsync();

        var ergebnis = await interactor.AusfuehrenAsync(welt.Superadmin, "pk", name, Erstpasswort, default);

        Assert.That(ergebnis, Is.EqualTo(new Anmeldungseinrichtung.Abgewiesen("benutzer.anmeldename-vergeben")));
        Assert.That(await welt.AnzahlBenutzerzeilenAnAsync("pk"), Is.EqualTo(0));
        Assert.That(await welt.StandAsync(), Is.EqualTo(standVorher), "auch das Ereignis wird erst nach der Anlage geschrieben");
        Assert.That(await interactor.AusfuehrenAsync(welt.Superadmin, "pk", "pkoch", Erstpasswort, default), Is.TypeOf<Anmeldungseinrichtung.Eingerichtet>(), "Positivkontrolle: ein freier Name geht");
        await welt.PruefeInvariantenAsync();
    }

    [Test]
    public async Task W1_Wenn_zwanzig_gleichzeitig_fuer_pk_verschiedene_Anmeldenamen_einrichten_dann_gelingt_einer_und_neunzehn_melden_hat_Benutzer()
    {
        await using var welt = await Anmeldungswelt.AnlegenAsync();
        var interactor = Interactor(welt, out _);

        var ergebnisse = await Task.WhenAll(Enumerable.Range(1, 20).Select(nummer =>
            Task.Run(() => interactor.AusfuehrenAsync(welt.Superadmin, "pk", $"pk{nummer:D2}", Erstpasswort, default))));

        Assert.That(ergebnisse.OfType<Anmeldungseinrichtung.Eingerichtet>().Count(), Is.EqualTo(1));
        Assert.That(ergebnisse.OfType<Anmeldungseinrichtung.Abgewiesen>().Where(a => a.Fehlercode == "person.hat-benutzer").Count(), Is.EqualTo(19),
            "1 + 19 = 20: nie eine Ausnahme, nie ein anderer Code");
        Assert.That(await welt.AnzahlBenutzerzeilenAnAsync("pk"), Is.EqualTo(1));
        Assert.That(await welt.AnzahlEreignisseAsync(), Is.EqualTo(1));
        var gewinner = ergebnisse.OfType<Anmeldungseinrichtung.Eingerichtet>().Single().Anmeldename;
        Assert.That((await welt.BenutzerzeileAnAsync("pk")).Split('|')[0], Is.EqualTo(gewinner), "die 19 Verlierer hinterlassen keinen Anmeldenamen");
        await welt.PruefeInvariantenAsync();
    }

    [Test]
    public async Task W2_Wenn_pk_zwischen_Sperre_und_Anlage_stillgelegt_werden_soll_dann_wartet_das_Stilllegen_und_endet_mit_hat_Benutzer()
    {
        await using var welt = await Anmeldungswelt.AnlegenAsync();
        var weiter = new TaskCompletionSource();
        var erreicht = new TaskCompletionSource();
        var interactor = Interactor(welt, out _, nachDemSperren: async () =>
        {
            erreicht.TrySetResult();
            await weiter.Task;
        });
        var stilllegen = new PersonZustandSetzen(welt.Verbindung, welt.Uhr);

        var einrichten = Task.Run(() => interactor.AusfuehrenAsync(welt.Superadmin, "pk", "pkoch", Erstpasswort, default));
        await erreicht.Task.WaitAsync(TimeSpan.FromSeconds(20));
        var still = Task.Run(() => stilllegen.AusfuehrenAsync(welt.Superadmin, "pk", "stillgelegt", default));
        var stillWartet = await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, still);
        weiter.SetResult();

        Assert.That(stillWartet, Is.True, "das Stilllegen wartet auf die Sperre der Person, statt dazwischen zu committen");
        Assert.That(await einrichten, Is.TypeOf<Anmeldungseinrichtung.Eingerichtet>());
        Assert.That(await still, Is.EqualTo(new Zustandssetzung.HatBenutzer()));
        Assert.That((await welt.PersonenzeileAsync("pk")).EndsWith("|aktiv", StringComparison.Ordinal), Is.True);
        await welt.PruefeInvariantenAsync();
    }

    [Test]
    public async Task W2_Gegenrichtung_Wenn_das_Stilllegen_zuerst_sperrt_dann_wartet_das_Einrichten_und_meldet_stillgelegt()
    {
        await using var welt = await Anmeldungswelt.AnlegenAsync();
        var einrichten = Task.FromResult<Anmeldungseinrichtung>(new Anmeldungseinrichtung.Unbekannt());
        var interactor = Interactor(welt, out _);
        var stilllegen = new PersonZustandSetzen(welt.Verbindung, welt.Uhr, new Zustandshaken(async () =>
        {
            einrichten = Task.Run(() => interactor.AusfuehrenAsync(welt.Superadmin, "pk", "pkoch", Erstpasswort, default));
            await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, einrichten);
        }));

        var still = await stilllegen.AusfuehrenAsync(welt.Superadmin, "pk", "stillgelegt", default);

        Assert.That(still, Is.TypeOf<Zustandssetzung.Gesetzt>());
        Assert.That(await einrichten, Is.EqualTo(new Anmeldungseinrichtung.Abgewiesen("person.stillgelegt")));
        Assert.That(await welt.AnzahlBenutzerzeilenAnAsync("pk"), Is.EqualTo(0));
        await welt.PruefeInvariantenAsync();
    }

    [Test]
    public async Task W3_E7_Wenn_pk_zwischen_Sperre_und_Anlage_umbenannt_werden_soll_dann_wartet_das_Umbenennen_und_die_Antwort_nennt_das_gesperrte_Kuerzel()
    {
        await using var welt = await Anmeldungswelt.AnlegenAsync();
        var weiter = new TaskCompletionSource();
        var erreicht = new TaskCompletionSource();
        var interactor = Interactor(welt, out _, nachDemSperren: async () =>
        {
            erreicht.TrySetResult();
            await weiter.Task;
        });
        var umbenennen = new KuerzelAendern(welt.Verbindung, welt.Uhr);
        var pk = await welt.PersonIdAsync("pk");

        var einrichten = Task.Run(() => interactor.AusfuehrenAsync(welt.Superadmin, "pk", "pkoch", Erstpasswort, default));
        await erreicht.Task.WaitAsync(TimeSpan.FromSeconds(20));
        var wechsel = Task.Run(() => umbenennen.AendereAsync(welt.Superadmin, "pk", "px", true, default));
        var wechselWartet = await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, wechsel);
        weiter.SetResult();

        var eingerichtet = await einrichten;
        await wechsel;
        Assert.That(wechselWartet, Is.True, "das Umbenennen wartet auf die Sperre der Person");
        Assert.That(eingerichtet, Is.TypeOf<Anmeldungseinrichtung.Eingerichtet>());
        Assert.That(((Anmeldungseinrichtung.Eingerichtet)eingerichtet).Kuerzel, Is.EqualTo("pk"), "das Kürzel galt zum Commit der Einrichtung");
        Assert.That(await welt.AnzahlBenutzerzeilenAnAsync("px"), Is.EqualTo(1), "die Benutzerzeile hängt an derselben Person, die jetzt px heißt");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Benutzer WHERE PersonId = {pk};"), Is.EqualTo(1));
    }

    [Test]
    public async Task W3_Gegenrichtung_Wenn_pk_umbenannt_wird_bevor_das_Einrichten_sperrt_dann_ist_pk_unbekannt_und_px_gelingt()
    {
        await using var welt = await Anmeldungswelt.AnlegenAsync();
        var wechsel = await new KuerzelAendern(welt.Verbindung, welt.Uhr).AendereAsync(welt.Superadmin, "pk", "px", true, default);
        var interactor = Interactor(welt, out _);

        var alt = await interactor.AusfuehrenAsync(welt.Superadmin, "pk", "pkoch", Erstpasswort, default);
        var neu = await interactor.AusfuehrenAsync(welt.Superadmin, "px", "pkoch", Erstpasswort, default);

        Assert.That(wechsel, Is.TypeOf<Kuerzelaenderung.Gewechselt>());
        Assert.That(alt, Is.EqualTo(new Anmeldungseinrichtung.Unbekannt()), "ein abgelöstes Kürzel wird nie umgeleitet");
        Assert.That(neu, Is.TypeOf<Anmeldungseinrichtung.Eingerichtet>());
    }

    [Test]
    public async Task W4_Wenn_Benutzer_anlegen_zwischen_Sperre_und_Anlage_denselben_Namen_nimmt_dann_meldet_das_Einrichten_vergeben_und_pk_bleibt_ohne_Benutzer()
    {
        await using var welt = await Anmeldungswelt.AnlegenAsync();
        var weiter = new TaskCompletionSource();
        var erreicht = new TaskCompletionSource();
        var interactor = Interactor(welt, out _, nachDemSperren: async () =>
        {
            erreicht.TrySetResult();
            await weiter.Task;
        });
        var anlegen = new BenutzerAnlegen(new BenutzerRepository(welt.Verbindung), new GestelltesPasswortverfahren(), welt.Uhr);

        var einrichten = Task.Run(() => interactor.AusfuehrenAsync(welt.Superadmin, "pk", "pkoch", Erstpasswort, default));
        await erreicht.Task.WaitAsync(TimeSpan.FromSeconds(20));
        var angelegt = await anlegen.AnlegenAsync(welt.Superadmin, new Benutzerrohangaben("PKOCH", "zq", "Zoe Quast", Erstpasswort));
        weiter.SetResult();

        Assert.That(angelegt.Ausgang, Is.EqualTo(Anlegeausgang.BenutzerAngelegt));
        Assert.That(await einrichten, Is.EqualTo(new Anmeldungseinrichtung.Abgewiesen("benutzer.anmeldename-vergeben")), "Groß/Klein zählt als gleich");
        Assert.That(await welt.AnzahlBenutzerzeilenAnAsync("pk"), Is.EqualTo(0));
        Assert.That(await welt.AnzahlBenutzerzeilenAnAsync("zq"), Is.EqualTo(1));
        await welt.PruefeInvariantenAsync();
    }

    [Test]
    public async Task W4_Wettlauf_Wenn_Einrichten_und_Benutzer_anlegen_denselben_Namen_gleichzeitig_wollen_dann_gelingt_genau_einer_und_der_Verlierer_hinterlaesst_keine_Person()
    {
        for (var lauf = 0; lauf < 10; lauf++)
        {
            await using var welt = await Anmeldungswelt.AnlegenAsync();
            var interactor = Interactor(welt, out _);
            var anlegen = new BenutzerAnlegen(new BenutzerRepository(welt.Verbindung), new GestelltesPasswortverfahren(), welt.Uhr);
            var personenVorher = await welt.AnzahlPersonenAsync();

            var einrichten = Task.Run(() => interactor.AusfuehrenAsync(welt.Superadmin, "pk", "pkoch", Erstpasswort, default));
            var neu = Task.Run(() => anlegen.AnlegenAsync(welt.Superadmin, new Benutzerrohangaben("pkoch", "zq", "Zoe Quast", Erstpasswort)));
            var einrichtenErgebnis = await einrichten;
            var anlegenErgebnis = await neu;

            var einrichtenGewinnt = einrichtenErgebnis is Anmeldungseinrichtung.Eingerichtet;
            var anlegenGewinnt = anlegenErgebnis.Ausgang == Anlegeausgang.BenutzerAngelegt;
            Assert.That(einrichtenGewinnt ^ anlegenGewinnt, Is.True, $"genau einer gewinnt (Lauf {lauf})");
            if (einrichtenGewinnt)
            {
                Assert.That(anlegenErgebnis.Ausgang, Is.EqualTo(Anlegeausgang.AnmeldenameVergeben));
                Assert.That(await welt.AnzahlPersonenAsync(), Is.EqualTo(personenVorher), "der Verlierer „Benutzer anlegen“ hinterlässt keine Person (Rollback)");
            }
            else
            {
                Assert.That(einrichtenErgebnis, Is.EqualTo(new Anmeldungseinrichtung.Abgewiesen("benutzer.anmeldename-vergeben")));
                Assert.That(await welt.AnzahlBenutzerzeilenAnAsync("pk"), Is.EqualTo(0));
            }

            await welt.PruefeInvariantenAsync();
        }
    }

    [Test]
    public async Task W5_Wenn_pk_und_qa_gleichzeitig_denselben_Namen_wollen_dann_gelingt_einer_und_die_Verliererin_bleibt_ohne_Benutzer()
    {
        await using var welt = await Anmeldungswelt.AnlegenAsync();
        var weiter = new TaskCompletionSource();
        var erreicht = new TaskCompletionSource();
        var haltend = Interactor(welt, out _, nachDemSperren: async () =>
        {
            erreicht.TrySetResult();
            await weiter.Task;
        });
        var freier = Interactor(welt, out _);

        var pk = Task.Run(() => haltend.AusfuehrenAsync(welt.Superadmin, "pk", "gemeinsam", Erstpasswort, default));
        await erreicht.Task.WaitAsync(TimeSpan.FromSeconds(20));
        var qa = await freier.AusfuehrenAsync(welt.Superadmin, "qa", "gemeinsam", Erstpasswort, default);
        weiter.SetResult();

        Assert.That(qa, Is.TypeOf<Anmeldungseinrichtung.Eingerichtet>());
        Assert.That(await pk, Is.EqualTo(new Anmeldungseinrichtung.Abgewiesen("benutzer.anmeldename-vergeben")));
        Assert.That(await welt.AnzahlBenutzerzeilenAnAsync("pk"), Is.EqualTo(0));
        Assert.That(await welt.AnzahlBenutzerzeilenAnAsync("qa"), Is.EqualTo(1));
        await welt.PruefeInvariantenAsync();
    }

    [TestCase("stilllegen", "person.stillgelegt")]
    [TestCase("benutzer", "person.hat-benutzer")]
    [TestCase("umbenennen", null)]
    public async Task W6_Wenn_sich_pk_zwischen_Vorpruefung_und_Transaktion_aendert_dann_gilt_die_Pruefung_unter_der_Sperre(string aenderung, string? erwarteterCode)
    {
        await using var welt = await Anmeldungswelt.AnlegenAsync();
        var andere = Interactor(welt, out _);
        var interactor = Interactor(welt, out var hasher, nachDerVorpruefung: async () =>
        {
            switch (aenderung)
            {
                case "stilllegen":
                    await new PersonZustandSetzen(welt.Verbindung, welt.Uhr).AusfuehrenAsync(welt.Superadmin, "pk", "stillgelegt", default);
                    break;
                case "benutzer":
                    await andere.AusfuehrenAsync(welt.Superadmin, "pk", "andererName", Erstpasswort, default);
                    break;
                default:
                    await new KuerzelAendern(welt.Verbindung, welt.Uhr).AendereAsync(welt.Superadmin, "pk", "px", true, default);
                    break;
            }
        });

        var ergebnis = await interactor.AusfuehrenAsync(welt.Superadmin, "pk", "pkoch", Erstpasswort, default);

        if (erwarteterCode is null)
        {
            Assert.That(ergebnis, Is.EqualTo(new Anmeldungseinrichtung.Unbekannt()));
        }
        else
        {
            Assert.That(ergebnis, Is.EqualTo(new Anmeldungseinrichtung.Abgewiesen(erwarteterCode)));
        }

        Assert.That(hasher.AnzahlHashes, Is.EqualTo(1), "der Hash nach der Vorprüfung ist zulässig, die Entscheidung fällt unter der Sperre");
        Assert.That(await welt.AnzahlBenutzerzeilenAnAsync("pk") + await welt.AnzahlBenutzerzeilenAnAsync("px"), Is.EqualTo(aenderung == "benutzer" ? 1 : 0));
        await welt.PruefeInvariantenAsync();
    }

    [Test]
    public async Task H2_Wenn_Abweisungen_vorkommen_dann_hinterlassen_sie_kein_Ereignis_und_nur_die_Einrichtung_eines()
    {
        await using var welt = await Anmeldungswelt.AnlegenAsync();
        var interactor = Interactor(welt, out _);

        await interactor.AusfuehrenAsync(welt.Mi, "pk", "pkoch", Erstpasswort, default);
        await interactor.AusfuehrenAsync(welt.Superadmin, "pk", "p koch", Erstpasswort, default);
        await interactor.AusfuehrenAsync(welt.Superadmin, "zz", "pkoch", Erstpasswort, default);
        await interactor.AusfuehrenAsync(welt.Superadmin, "jb", "pkoch", Erstpasswort, default);
        await interactor.AusfuehrenAsync(welt.Superadmin, "pk", "jb", Erstpasswort, default);
        var anzahlVorDerEinrichtung = await welt.AnzahlEreignisseAsync();
        await interactor.AusfuehrenAsync(welt.Superadmin, "pk", "pkoch", Erstpasswort, default);

        Assert.That(anzahlVorDerEinrichtung, Is.EqualTo(0));
        Assert.That(await welt.AnzahlEreignisseAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task E6_Wenn_vor_der_Einrichtung_Fehlversuche_unter_dem_Namen_gezaehlt_wurden_dann_beginnt_der_Zaehler_mit_der_Anmeldung_neu()
    {
        await using var welt = await Anmeldungswelt.AnlegenAsync();
        var bremse = new Fehlversuchsbremse(welt.Uhr);
        var interactor = new AnmeldungEinrichten(welt.Verbindung, new GestelltesPasswortverfahren(), bremse, welt.Uhr);
        var schluesselVorher = Anmeldeschluessel.Aus(null, "pkoch");
        var gesperrt = false;
        for (var versuch = 0; versuch < 10 && !gesperrt; versuch++)
        {
            gesperrt = bremse.Buche(schluesselVorher) is { } entscheid && entscheid.IstGesperrt;
        }

        var ergebnis = await interactor.AusfuehrenAsync(welt.Superadmin, "pk", "pkoch", Erstpasswort, default);

        Assert.That(gesperrt, Is.True, "Positivkontrolle: die Fehlversuche sperren den unbekannten Namen");
        Assert.That(ergebnis, Is.TypeOf<Anmeldungseinrichtung.Eingerichtet>());
        Assert.That(bremse.Buche(schluesselVorher).IstGesperrt, Is.False, "der Zähler des Namens ist zurückgesetzt");
        var benutzerId = ((Anmeldungseinrichtung.Eingerichtet)ergebnis).BenutzerId;
        Assert.That(bremse.Buche(Zaehlschluessel.AusBenutzer(benutzerId)).IstGesperrt, Is.False);
    }

    private static AnmeldungEinrichten Interactor(Anmeldungswelt welt, out GestelltesPasswortverfahren hasher, Func<Task>? nachDerVorpruefung = null,
        Func<Task>? nachDemSperren = null)
    {
        hasher = new GestelltesPasswortverfahren();
        var haken = new Anmeldungshaken(nachDerVorpruefung ?? (() => Task.CompletedTask), nachDemSperren ?? (() => Task.CompletedTask));
        return new AnmeldungEinrichten(welt.Verbindung, hasher, new Fehlversuchsbremse(welt.Uhr), welt.Uhr, haken);
    }
}
