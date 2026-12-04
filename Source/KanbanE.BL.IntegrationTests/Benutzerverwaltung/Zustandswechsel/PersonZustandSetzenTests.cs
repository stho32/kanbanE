using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Bremse;
using KanbanE.BL.Benutzerverwaltung.Loeschen;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Personen;
using KanbanE.BL.Benutzerverwaltung.Zustandswechsel;
using KanbanE.BL.IntegrationTests.Personen.Zustand;
using KanbanE.BL.Personen.Zustand;

namespace KanbanE.BL.IntegrationTests.Benutzerverwaltung.Zustandswechsel;

// B0642 (R00054, Angriffsmatrix I0134 A1–A3, A9, H3, W2–W4): der Interactor über echte Datenbank, Uhr gestellt.
[TestFixture]
public sealed class PersonZustandSetzenTests
{
    private const string Nirgends = "Server=127.0.0.1,1;Database=gibtEsNicht;User Id=x;Password=x;Connect Timeout=1";

    [Test]
    public async Task Wenn_mi_entw_stilllegt_und_zurueckholt_dann_steht_je_Wechsel_ein_Ereignis_mit_mi_und_ein_gleicher_Zustand_aendert_nichts()
    {
        await using var welt = await Zustandswelt.AnlegenAsync();
        var entw = await welt.PersonIdAsync("entw");
        var interactor = new PersonZustandSetzen(welt.Verbindung, welt.Uhr);

        var stillzeit = welt.Uhr.Jetzt;
        var zurueckzeit = stillzeit.AddHours(1);
        var still = await interactor.AusfuehrenAsync(welt.Mi, "entw", "stillgelegt", default);
        var zeileNachStilllegen = await welt.ZeileDerPersonAsync("entw");
        var ereignisseNachStilllegen = await welt.EreignisseAsync();
        var nochmal = await interactor.AusfuehrenAsync(welt.Mi, "entw", "stillgelegt", default);
        welt.Uhr.Jetzt = zurueckzeit;
        var zurueck = await interactor.AusfuehrenAsync(welt.Mi, "entw", "aktiv", default);
        var nochmalAktiv = await interactor.AusfuehrenAsync(welt.Mi, "entw", "aktiv", default);

        var entwStill = new Personenmerkmale(entw, "Entwickler", Personenart.Agent, Benutzerstand.Keiner, Personenzustand.Stillgelegt);
        var entwAktiv = entwStill with { Zustand = Personenzustand.Aktiv };
        Assert.That(still, Is.EqualTo(new Zustandssetzung.Gesetzt(entwStill)));
        Assert.That(zeileNachStilllegen, Is.EqualTo($"entw|Entwickler|2|{stillzeit:O}"));
        Assert.That(ereignisseNachStilllegen, Is.EqualTo($"{entw}|person.stillgelegt|{stillzeit:O}|{welt.Mi.Id}"));
        Assert.That(nochmal, Is.EqualTo(new Zustandssetzung.Unveraendert(entwStill)));
        Assert.That(zurueck, Is.EqualTo(new Zustandssetzung.Gesetzt(entwAktiv)));
        Assert.That(nochmalAktiv, Is.EqualTo(new Zustandssetzung.Unveraendert(entwAktiv)));
        Assert.That(await welt.ZeileDerPersonAsync("entw"), Is.EqualTo("entw|Entwickler|2|aktiv"));
        Assert.That(await welt.EreignisseAsync(), Is.EqualTo($"{ereignisseNachStilllegen};{entw}|person.zurueckgeholt|{zurueckzeit:O}|{welt.Mi.Id}"),
            "genau zwei Ereignisse, die zwei Wechsel; die zwei gleichen Aufrufe schrieben keines");
    }

    [Test]
    public async Task Wenn_ein_Mensch_ohne_Benutzer_gewechselt_werden_soll_dann_darf_es_nur_der_Superadmin()
    {
        await using var welt = await Zustandswelt.AnlegenAsync();
        var interactor = new PersonZustandSetzen(welt.Verbindung, welt.Uhr);
        var hk = await welt.PersonIdAsync("hk");

        var ohneRecht = new List<Zustandssetzung>();
        foreach (var ziel in new[] { "stillgelegt", "aktiv" })
        {
            ohneRecht.Add(await interactor.AusfuehrenAsync(welt.Mi, "hk", ziel, default));
            ohneRecht.Add(await interactor.AusfuehrenAsync(welt.Jb, "hk", ziel, default));
        }

        var zeileVorSuperadmin = await welt.ZeileDerPersonAsync("hk");
        var durchSuperadmin = await interactor.AusfuehrenAsync(welt.Superadmin, "hk", "stillgelegt", default);

        Assert.That(ohneRecht, Is.All.EqualTo(new Zustandssetzung.KeinRecht()));
        Assert.That(zeileVorSuperadmin, Is.EqualTo("hk|Hanna Kurz|1|aktiv"));
        Assert.That(await welt.AnzahlEreignisseAsync(), Is.EqualTo(1));
        Assert.That(durchSuperadmin, Is.EqualTo(new Zustandssetzung.Gesetzt(
            new Personenmerkmale(hk, "Hanna Kurz", Personenart.Mensch, Benutzerstand.Keiner, Personenzustand.Stillgelegt))));
        Assert.That(await welt.EreignisseAsync(), Does.Contain($"{hk}|person.stillgelegt|").And.EndWith($"|{welt.Superadmin.Id}"));
    }

    [Test]
    public async Task Wenn_die_Person_einen_Benutzer_hat_dann_geht_es_fuer_niemanden_und_ohne_Aenderung_und_Ereignis()
    {
        await using var welt = await Zustandswelt.AnlegenAsync();
        var interactor = new PersonZustandSetzen(welt.Verbindung, welt.Uhr);
        var zeilenVorher = new[] { await welt.ZeileDerPersonAsync("jb"), await welt.ZeileDerPersonAsync("sa"), await welt.ZeileDerPersonAsync("tk") };

        var jbStill = await interactor.AusfuehrenAsync(welt.Superadmin, "jb", "stillgelegt", default);
        var jbAktiv = await interactor.AusfuehrenAsync(welt.Superadmin, "jb", "aktiv", default);
        var saSelbst = await interactor.AusfuehrenAsync(welt.Superadmin, "sa", "stillgelegt", default);
        var tkAktiv = await interactor.AusfuehrenAsync(welt.Superadmin, "tk", "aktiv", default);
        var tkStill = await interactor.AusfuehrenAsync(welt.Superadmin, "tk", "stillgelegt", default);
        var jbDurchMi = await interactor.AusfuehrenAsync(welt.Mi, "jb", "stillgelegt", default);
        var tkDurchMi = await interactor.AusfuehrenAsync(welt.Mi, "tk", "aktiv", default);

        Assert.That(new[] { jbStill, jbAktiv, saSelbst }, Is.All.EqualTo(new Zustandssetzung.HatBenutzer()));
        Assert.That(new[] { tkAktiv, tkStill }, Is.All.EqualTo(new Zustandssetzung.BenutzerGeloescht()));
        Assert.That(new[] { jbDurchMi, tkDurchMi }, Is.All.EqualTo(new Zustandssetzung.KeinRecht()));
        Assert.That(new[] { await welt.ZeileDerPersonAsync("jb"), await welt.ZeileDerPersonAsync("sa"), await welt.ZeileDerPersonAsync("tk") }, Is.EqualTo(zeilenVorher));
        Assert.That(await welt.AnzahlEreignisseAsync(), Is.EqualTo(0));
    }

    [TestCase("zz")]
    [TestCase("ENTW")]
    [TestCase("entw ")]
    [TestCase("4")]
    [TestCase("9")]
    [TestCase("")]
    public async Task Wenn_das_Kuerzel_keine_Person_trifft_dann_ist_sie_unbekannt_und_nichts_ist_geschrieben(string kuerzel)
    {
        await using var welt = await Zustandswelt.AnlegenAsync();
        var interactor = new PersonZustandSetzen(welt.Verbindung, welt.Uhr);

        var ergebnis = await interactor.AusfuehrenAsync(welt.Superadmin, kuerzel, "stillgelegt", default);

        Assert.That(ergebnis, Is.EqualTo(new Zustandssetzung.Unbekannt()));
        Assert.That(await welt.AnzahlEreignisseAsync(), Is.EqualTo(0));
        Assert.That(await interactor.AusfuehrenAsync(welt.Superadmin, "entw", "stillgelegt", default), Is.TypeOf<Zustandssetzung.Gesetzt>(), "Positivkontrolle");
    }

    [TestCase("Stillgelegt")]
    [TestCase("STILLGELEGT")]
    [TestCase("stillgelegt ")]
    [TestCase("inaktiv")]
    [TestCase("geloescht")]
    [TestCase("")]
    [TestCase(null)]
    public async Task Wenn_der_Zielzustand_ungueltig_ist_dann_antwortet_der_Interactor_ohne_die_Datenbank_zu_fragen(string? zustand)
    {
        var interactor = new PersonZustandSetzen(Nirgends, new GestellteUhr(new DateTimeOffset(2026, 12, 4, 9, 0, 0, TimeSpan.Zero)));

        var ergebnis = await interactor.AusfuehrenAsync(Beliebig(false, Zugangsart.Sitzung), "entw", zustand, default);

        Assert.That(ergebnis, Is.EqualTo(new Zustandssetzung.Ungueltig()));
    }

    [Test]
    public async Task Wenn_der_Aufrufer_einen_Key_benutzt_dann_ist_es_kein_Recht_auch_fuer_den_Superadmin_und_ohne_die_Datenbank_zu_fragen()
    {
        var interactor = new PersonZustandSetzen(Nirgends, new GestellteUhr(new DateTimeOffset(2026, 12, 4, 9, 0, 0, TimeSpan.Zero)));

        var ergebnis = await interactor.AusfuehrenAsync(Beliebig(true, Zugangsart.Key), "entw", "stillgelegt", default);

        Assert.That(ergebnis, Is.EqualTo(new Zustandssetzung.KeinRecht()));
    }

    [Test]
    public async Task Wenn_zwanzig_gleichzeitig_entw_stilllegen_dann_gibt_es_genau_ein_Ereignis_und_nie_eine_Ausnahme()
    {
        await using var welt = await Zustandswelt.AnlegenAsync();
        var interactor = new PersonZustandSetzen(welt.Verbindung, welt.Uhr);

        var ergebnisse = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Task.Run(() => interactor.AusfuehrenAsync(welt.Mi, "entw", "stillgelegt", default))));

        Assert.That(ergebnisse.OfType<Zustandssetzung.Gesetzt>().Count(), Is.EqualTo(1));
        Assert.That(ergebnisse.OfType<Zustandssetzung.Unveraendert>().Count(), Is.EqualTo(19));
        Assert.That(await welt.AnzahlEreignisseAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_zehn_stilllegen_und_zehn_zurueckholen_dann_ist_die_Zahl_der_Ereignisse_die_der_Wechsel_und_das_letzte_nennt_den_Endzustand()
    {
        await using var welt = await Zustandswelt.AnlegenAsync();
        var interactor = new PersonZustandSetzen(welt.Verbindung, welt.Uhr);
        var ziele = Enumerable.Range(0, 20).Select(nummer => nummer % 2 == 0 ? "stillgelegt" : "aktiv").ToList();

        var ergebnisse = await Task.WhenAll(ziele.Select(ziel => Task.Run(() => interactor.AusfuehrenAsync(welt.Mi, "entw", ziel, default))));

        var wechsel = ergebnisse.OfType<Zustandssetzung.Gesetzt>().Count();
        var ereignisse = (await welt.EreignisseAsync()).Split(';', StringSplitOptions.RemoveEmptyEntries);
        Assert.That(ereignisse, Has.Length.EqualTo(wechsel));
        Assert.That(ergebnisse.Length, Is.EqualTo(wechsel + ergebnisse.OfType<Zustandssetzung.Unveraendert>().Count()), "nie eine Ausnahme, nie ein anderer Ausgang");
        var letzteArt = ereignisse[^1].Split('|')[1];
        var endzustand = await welt.ZeileDerPersonAsync("entw");
        Assert.That(endzustand.EndsWith("|aktiv", StringComparison.Ordinal), Is.EqualTo(letzteArt == "person.zurueckgeholt"));
        for (var stelle = 1; stelle < ereignisse.Length; stelle++)
        {
            Assert.That(ereignisse[stelle].Split('|')[1], Is.Not.EqualTo(ereignisse[stelle - 1].Split('|')[1]), "Wechsel wechseln sich ab");
        }
    }

    [Test]
    public async Task Wenn_das_Loeschen_des_Benutzers_jb_zwischen_Sperre_und_Entscheid_kommt_dann_wartet_es_und_der_Zustandsweg_antwortet_409_ohne_Ereignis()
    {
        await using var welt = await Zustandswelt.AnlegenAsync();
        var weiter = new TaskCompletionSource();
        var erreicht = new TaskCompletionSource();
        var interactor = new PersonZustandSetzen(welt.Verbindung, welt.Uhr, new Zustandshaken(async () =>
        {
            erreicht.TrySetResult();
            await weiter.Task;
        }));

        var zustand = Task.Run(() => interactor.AusfuehrenAsync(welt.Superadmin, "jb", "stillgelegt", default));
        await erreicht.Task.WaitAsync(TimeSpan.FromSeconds(20));
        var loeschen = Task.Run(() => Loeschen(welt).LoescheAsync(welt.Superadmin, "jb", default));
        var loeschenWartet = await WarteBisBlockiertAsync(welt, loeschen);
        weiter.SetResult();

        Assert.That(loeschenWartet, Is.True, "das Löschen wartet auf die Sperre der Person");
        Assert.That(await zustand, Is.EqualTo(new Zustandssetzung.HatBenutzer()));
        Assert.That(await loeschen, Is.TypeOf<Loeschergebnis.Geloescht>());
        Assert.That(await welt.AnzahlEreignisseAsync(), Is.EqualTo(0));
        Assert.That(await AktiveMitGeloeschtemBenutzerAsync(welt), Is.EqualTo(0));
    }

    [Test]
    public async Task Wenn_das_Loeschen_zuerst_die_Person_sperrt_dann_wartet_der_Zustandsweg_und_antwortet_danach_benutzer_geloescht_ohne_Ereignis()
    {
        await using var welt = await Zustandswelt.AnlegenAsync();
        var zustand = Task.FromResult<Zustandssetzung>(new Zustandssetzung.Unbekannt());
        var interactor = new PersonZustandSetzen(welt.Verbindung, welt.Uhr);
        var loeschenHaelt = new BenutzerLoeschen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler(), new Fehlversuchsbremse(welt.Uhr),
            new Loeschhaken(async schritt =>
            {
                if (schritt != Loeschschritt.Sperre)
                {
                    return;
                }

                zustand = Task.Run(() => interactor.AusfuehrenAsync(welt.Superadmin, "jb", "aktiv", default));
                await WarteBisBlockiertAsync(welt, zustand);
            }));

        var geloescht = await loeschenHaelt.LoescheAsync(welt.Superadmin, "jb", default);

        Assert.That(geloescht, Is.TypeOf<Loeschergebnis.Geloescht>());
        Assert.That(await zustand, Is.EqualTo(new Zustandssetzung.BenutzerGeloescht()));
        Assert.That(await welt.AnzahlEreignisseAsync(), Is.EqualTo(0));
        Assert.That(await AktiveMitGeloeschtemBenutzerAsync(welt), Is.EqualTo(0));
    }

    private static AngemeldeterBenutzer Beliebig(bool istSuperadmin, Zugangsart zugang) =>
        new(1, "x", "sa", istSuperadmin, Sitzungswert.IdHashVon("x"), false, 1, zugang);

    private static BenutzerLoeschen Loeschen(Zustandswelt welt) =>
        new(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler(), new Fehlversuchsbremse(welt.Uhr));

    private static Task<int> AktiveMitGeloeschtemBenutzerAsync(Zustandswelt welt) => Datenbank.ZaehleAsync(welt.Verbindung, """
        SELECT COUNT(*)
          FROM dbo.Person p
          JOIN dbo.Benutzer b ON b.PersonId = p.Id
         WHERE b.GeloeschtAm IS NOT NULL
           AND p.StillgelegtAm IS NULL;
        """);

    // Ein Löschen oder Zustandsweg, der auf die Sperre wartet, steht in der Datenbank als blockierte Anfrage; sein Task ist nicht fertig.
    private static async Task<bool> WarteBisBlockiertAsync(Zustandswelt welt, Task wartender)
    {
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (!frist.IsCancellationRequested)
        {
            var blockiert = await Datenbank.ZaehleAsync(welt.Verbindung,
                "SELECT COUNT(*) FROM sys.dm_exec_requests WHERE blocking_session_id <> 0 AND database_id = DB_ID();");
            if (blockiert > 0)
            {
                return !wartender.IsCompleted;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(20));
        }

        return false;
    }
}
