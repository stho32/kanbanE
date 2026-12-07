using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anmeldungseinrichten;
using KanbanE.BL.Benutzerverwaltung.Zustandswechsel;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Personen;
using KanbanE.BL.Personen.Zustand;

namespace KanbanE.BL.IntegrationTests.Benutzerverwaltung.Anmeldungseinrichten;

// B0676 (R00059, Angriffsmatrix I0206 P1–P3, W1, W2, W4): Person unter Sperre lesen und Anmeldung anlegen, mit dem Haken zwischen Lesen und Schreiben.
[TestFixture]
public sealed class AnmeldungsanlageTests
{
    private static readonly Passworthash Hash = new("hash");

    [Test]
    public async Task Wenn_pk_unter_Sperre_gelesen_wird_dann_kommen_die_Merkmale_mit_Id_und_PK_oder_pk_mit_Leerzeichen_treffen_nichts()
    {
        await using var welt = await Anmeldungswelt.AnlegenAsync();
        var personen = new PersonenRepository();
        var pk = await welt.PersonIdAsync("pk");

        var treffer = await welt.InTransaktionAsync(tx => personen.SperreFuerAnmeldungAsync(tx, "pk", default));
        var andere = new List<Personenmerkmale?>();
        foreach (var kuerzel in new[] { "PK", "pk ", "ｐｋ", "3", "tk" })
        {
            andere.Add(await welt.InTransaktionAsync(tx => personen.SperreFuerAnmeldungAsync(tx, kuerzel, default)));
        }

        Assert.That(treffer, Is.EqualTo(new Personenmerkmale(pk, "Paula Koch", Personenart.Mensch, Benutzerstand.Keiner, Personenzustand.Aktiv)));
        Assert.That(andere.Take(4), Is.All.Null, "binär: weder Groß/Klein noch Auffüllen noch Vollbreite noch die Id treffen pk");
        Assert.That(andere[4], Is.EqualTo(new Personenmerkmale(await welt.PersonIdAsync("tk"), "Tom Klein", Personenart.Mensch, Benutzerstand.Geloescht, Personenzustand.Stillgelegt)));
    }

    [Test]
    public async Task Wenn_angelegt_wird_dann_steht_genau_eine_Benutzerzeile_an_derselben_Person_mit_Passwortpflicht_und_einem_Ereignis_per_Id()
    {
        await using var welt = await Anmeldungswelt.AnlegenAsync();
        var benutzer = new BenutzerRepository(welt.Verbindung);
        var pk = await welt.PersonIdAsync("pk");

        var ausgang = await welt.InTransaktionAsync(tx =>
            benutzer.RichteAnmeldungEinAsync(tx, new NeueAnmeldung(pk, "pkoch", Hash, welt.Superadmin.Id, welt.Uhr.Jetzt), default));

        var angelegt = ausgang as Anmeldungsanlage.Angelegt;
        Assert.That(angelegt, Is.Not.Null);
        Assert.That(await welt.BenutzerzeileAnAsync("pk"), Is.EqualTo($"pkoch|0|1|{welt.Superadmin.Id}|{welt.Uhr.Jetzt:O}|offen|hash"));
        Assert.That(await welt.EreignisseAsync(),
            Is.EqualTo($"{angelegt!.BenutzerId}|{welt.Superadmin.Id}|benutzer.anmeldung-eingerichtet|{{\"wiedereingerichtet\":false}}|{welt.Uhr.Jetzt:O}"));
    }

    [Test]
    public async Task Wenn_der_Anmeldename_oder_die_Person_schon_belegt_sind_dann_meldet_die_Anlage_den_Schluessel_und_wirft_nicht()
    {
        await using var welt = await Anmeldungswelt.AnlegenAsync();
        var benutzer = new BenutzerRepository(welt.Verbindung);
        var pk = await welt.PersonIdAsync("pk");
        var jb = await welt.PersonIdAsync("jb");

        var vergeben = await welt.InTransaktionAsync(tx =>
            benutzer.RichteAnmeldungEinAsync(tx, new NeueAnmeldung(pk, "JB", Hash, welt.Superadmin.Id, welt.Uhr.Jetzt), default));
        var hatBenutzer = await welt.InTransaktionAsync(tx =>
            benutzer.RichteAnmeldungEinAsync(tx, new NeueAnmeldung(jb, "ganzAnders", Hash, welt.Superadmin.Id, welt.Uhr.Jetzt), default));

        Assert.That(vergeben, Is.TypeOf<Anmeldungsanlage.AnmeldenameVergeben>(), "UQ_Benutzer_Anmeldename gilt ohne Groß/Klein");
        Assert.That(hatBenutzer, Is.TypeOf<Anmeldungsanlage.HatBenutzer>(), "UQ_Benutzer_Person übersetzt: 409 statt 500");
        Assert.That(await welt.AnzahlEreignisseAsync(), Is.EqualTo(0));
    }

    [Test]
    public async Task Wenn_eine_andere_Verletzung_auftritt_dann_bleibt_es_eine_Ausnahme_und_kein_vergeben()
    {
        await using var welt = await Anmeldungswelt.AnlegenAsync();
        var benutzer = new BenutzerRepository(welt.Verbindung);

        Assert.That(async () => await welt.InTransaktionAsync(tx =>
                benutzer.RichteAnmeldungEinAsync(tx, new NeueAnmeldung(9999, "pkoch", Hash, welt.Superadmin.Id, welt.Uhr.Jetzt), default)),
            Throws.Exception, "Fremdschlüssel auf eine Person, die es nicht gibt, ist kein „vergeben“");
    }

    [Test]
    public async Task Wenn_die_Transaktion_nach_der_Anlage_scheitert_dann_hinterlaesst_der_Rollback_keine_Zeile()
    {
        await using var welt = await Anmeldungswelt.AnlegenAsync();
        var benutzer = new BenutzerRepository(welt.Verbindung);
        var pk = await welt.PersonIdAsync("pk");
        var zeilenVorher = await welt.AnzahlBenutzerzeilenAsync();

        Assert.That(async () => await welt.InTransaktionAsync<int>(async tx =>
        {
            await benutzer.RichteAnmeldungEinAsync(tx, new NeueAnmeldung(pk, "pkoch", Hash, welt.Superadmin.Id, welt.Uhr.Jetzt), default);
            throw new InvalidOperationException("später Fehler");
        }), Throws.InvalidOperationException);

        Assert.That(await welt.AnzahlBenutzerzeilenAsync(), Is.EqualTo(zeilenVorher));
        Assert.That(await welt.AnzahlEreignisseAsync(), Is.EqualTo(0));
    }

    [Test]
    public async Task Wenn_zwei_gleichzeitig_ohne_Sperre_lesen_und_schreiben_dann_meldet_der_zweite_hat_Benutzer_und_wirft_nicht()
    {
        await using var welt = await Anmeldungswelt.AnlegenAsync();
        var benutzer = new BenutzerRepository(welt.Verbindung);
        var personen = new PersonenRepository();
        var pk = await welt.PersonIdAsync("pk");
        var beideHabenGelesen = new TaskCompletionSource();
        var gelesen = 0;

        async Task<Anmeldungsanlage> VersucheAsync(string name) => await welt.InTransaktionAsync(async tx =>
        {
            await personen.LiesOhneSperreNachKuerzelAsync(tx, "pk", default);
            if (Interlocked.Increment(ref gelesen) == 2)
            {
                beideHabenGelesen.SetResult();
            }

            await beideHabenGelesen.Task.WaitAsync(TimeSpan.FromSeconds(20));
            return await benutzer.RichteAnmeldungEinAsync(tx, new NeueAnmeldung(pk, name, Hash, welt.Superadmin.Id, welt.Uhr.Jetzt), default);
        });

        var ausgaenge = await Task.WhenAll(Task.Run(() => VersucheAsync("pkoch")), Task.Run(() => VersucheAsync("paula")));

        Assert.That(ausgaenge.OfType<Anmeldungsanlage.Angelegt>().Count(), Is.EqualTo(1));
        Assert.That(ausgaenge.OfType<Anmeldungsanlage.HatBenutzer>().Count(), Is.EqualTo(1), "UQ_Benutzer_Person hält, und die Übersetzung macht daraus 409");
        Assert.That(await welt.AnzahlBenutzerzeilenAnAsync("pk"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_ein_zweiter_Aufruf_waehrend_der_Sperre_stilllegen_will_dann_wartet_er_und_liest_danach_hat_Benutzer()
    {
        await using var welt = await Anmeldungswelt.AnlegenAsync();
        var benutzer = new BenutzerRepository(welt.Verbindung);
        var personen = new PersonenRepository();
        var pk = await welt.PersonIdAsync("pk");
        var weiter = new TaskCompletionSource();
        var gesperrt = new TaskCompletionSource();

        var einrichten = Task.Run(() => welt.InTransaktionAsync(async tx =>
        {
            await personen.SperreFuerAnmeldungAsync(tx, "pk", default);
            gesperrt.SetResult();
            await weiter.Task;
            return await benutzer.RichteAnmeldungEinAsync(tx, new NeueAnmeldung(pk, "pkoch", Hash, welt.Superadmin.Id, welt.Uhr.Jetzt), default);
        }));
        await gesperrt.Task.WaitAsync(TimeSpan.FromSeconds(20));
        var stilllegen = Task.Run(() => new PersonZustandSetzen(welt.Verbindung, welt.Uhr).AusfuehrenAsync(welt.Superadmin, "pk", "stillgelegt", default));
        var wartet = await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, stilllegen);
        weiter.SetResult();

        Assert.That(wartet, Is.True);
        Assert.That(await einrichten, Is.TypeOf<Anmeldungsanlage.Angelegt>());
        Assert.That(await stilllegen, Is.EqualTo(new Zustandssetzung.HatBenutzer()));
        await welt.PruefeInvariantenAsync();
    }

    [Test]
    public async Task Positivkontrolle_Wenn_ohne_Sperre_gelesen_wird_dann_committet_das_Stilllegen_dazwischen_und_die_Invariante_bricht()
    {
        await using var welt = await Anmeldungswelt.AnlegenAsync();
        var benutzer = new BenutzerRepository(welt.Verbindung);
        var personen = new PersonenRepository();
        var pk = await welt.PersonIdAsync("pk");

        await welt.InTransaktionAsync(async tx =>
        {
            await personen.LiesOhneSperreNachKuerzelAsync(tx, "pk", default);
            var stillgelegt = await new PersonZustandSetzen(welt.Verbindung, welt.Uhr).AusfuehrenAsync(welt.Superadmin, "pk", "stillgelegt", default);
            Assert.That(stillgelegt, Is.TypeOf<Zustandssetzung.Gesetzt>(), "ohne Sperrhinweis wartet das Stilllegen nicht");
            return await benutzer.RichteAnmeldungEinAsync(tx, new NeueAnmeldung(pk, "pkoch", Hash, welt.Superadmin.Id, welt.Uhr.Jetzt), default);
        });

        Assert.That(async () => await welt.PruefeInvariantenAsync(), Throws.TypeOf<AssertionException>(),
            "eine stillgelegte Person mit offener Benutzerzeile: die Probe misst, was die Sperre verhindert");
    }
}
