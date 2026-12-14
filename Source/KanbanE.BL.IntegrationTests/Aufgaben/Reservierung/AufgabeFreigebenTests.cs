using KanbanE.BL.Aufgaben.Reservierung;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Reservierung;

// R00145 B1491–B1492, A00154 „Erster Test“ Schritte 5–7; Angriffsmatrix I0037 B1–B9, C2–C3.
[TestFixture]
public sealed class AufgabeFreigebenTests
{
    [Test]
    public async Task Wenn_der_Halter_freigibt_dann_ist_die_Zeile_weg_die_Historie_hat_den_Halter_und_die_Aufgabe_bleibt_unberuehrt()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");
        var stand = await welt.AufgabenstandAsync(welt.Login);
        var meldungen = welt.Verteiler.Meldungen.Count;

        var ergebnis = await welt.GibtFreiAsync(welt.Entw, welt.Login, "lauf-7");

        Assert.That(ergebnis, Is.TypeOf<Freigabeergebnis.Freigegeben>());
        Assert.That(await welt.ZeilenAsync(), Is.Zero);
        Assert.That(await welt.HistorieAsync("aufgabe.freigegeben"), Is.EqualTo(1));
        var historie = (string)(await Datenbank.LiesWertAsync(welt.Verbindung,
            "SELECT CONCAT(AlterWert, '#', ISNULL(NeuerWert, N'leer')) FROM dbo.AufgabeEreignis WHERE Art = N'aufgabe.freigegeben';"))!;
        Assert.That(historie, Is.EqualTo($"{{\"instanz\":\"lauf-7\",\"personId\":{welt.Entw.HandelndePersonId}}}#leer"));
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(meldungen + 1));
        Assert.That(await welt.AufgabenstandAsync(welt.Login), Is.EqualTo(stand));
        Assert.That((await welt.LiestAsync(welt.Hu, welt.Login)).Kopf.Reservierung, Is.Null);
    }

    [Test]
    public async Task Wenn_ein_Agent_ein_fremdes_lebendes_Schloss_freigeben_will_dann_ist_es_vergeben_und_nichts_aendert_sich()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");
        var zeile = await welt.ZeileAsync();
        var meldungen = welt.Verteiler.Meldungen.Count;

        var andereKennung = await welt.GibtFreiAsync(welt.Entw, welt.Login, "lauf-8");
        var ohneKennung = await welt.GibtFreiAsync(welt.Entw, welt.Login, null);
        var anderer = await welt.GibtFreiAsync(welt.Rev, welt.Login, "lauf-7");

        Assert.That(new[] { andereKennung, ohneKennung, anderer }, Has.All.TypeOf<Freigabeergebnis.Vergeben>());
        Assert.That(await welt.ZeileAsync(), Is.EqualTo(zeile));
        Assert.That(await welt.HistorieAsync("aufgabe.freigegeben"), Is.Zero);
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(meldungen));
    }

    [Test]
    public async Task Wenn_ein_Mensch_ein_fremdes_Schloss_freigibt_dann_gelingt_es_mit_und_ohne_Kennung_und_auch_dem_Superadmin()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();

        foreach (var (mensch, instanz) in new[] { (welt.Hu, (string?)null), (welt.St, "lauf-9"), (welt.Sa, null) })
        {
            await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");

            Assert.That(await welt.GibtFreiAsync(mensch, welt.Login, instanz), Is.TypeOf<Freigabeergebnis.Freigegeben>());
            Assert.That(await welt.ZeilenAsync(), Is.Zero);
        }

        Assert.That(await welt.HistorieAsync("aufgabe.freigegeben"), Is.EqualTo(3));
    }

    [Test]
    public async Task Wenn_nichts_oder_ein_abgelaufenes_Schloss_besteht_dann_ist_Freigeben_wirkungslos_fuer_jede_Art()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        Assert.That(await welt.GibtFreiAsync(welt.Entw, welt.Login, "lauf-7"), Is.TypeOf<Freigabeergebnis.OhneSchloss>());
        await welt.ReserviertAsync(welt.Rev, welt.Login, "lauf-8");
        welt.Uhr.Jetzt = Reservierungswelt.Jetzt.AddHours(24);
        var zeile = await welt.ZeileAsync();
        var meldungen = welt.Verteiler.Meldungen.Count;

        Assert.That(await welt.GibtFreiAsync(welt.Entw, welt.Login, "lauf-7"), Is.TypeOf<Freigabeergebnis.OhneSchloss>());
        Assert.That(await welt.GibtFreiAsync(welt.Hu, welt.Login, null), Is.TypeOf<Freigabeergebnis.OhneSchloss>());

        Assert.That(await welt.ZeileAsync(), Is.EqualTo(zeile), "die abgelaufene Zeile bleibt liegen, bis jemand übernimmt");
        Assert.That(await welt.HistorieAsync("aufgabe.freigegeben"), Is.Zero);
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(meldungen));
    }

    [Test]
    public async Task Wenn_Sicht_oder_Recht_fehlen_dann_kommt_nicht_gefunden_vor_verboten_und_nichts_wird_geloescht()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");

        Assert.That(await welt.GibtFreiAsync(welt.Ei, welt.Login, "lauf-7"), Is.TypeOf<Freigabeergebnis.OhneBearbeitungsrecht>());
        Assert.That(await welt.GibtFreiAsync(welt.Fr, welt.Login, "lauf-7"), Is.TypeOf<Freigabeergebnis.NichtGefunden>());
        Assert.That(await welt.GibtFreiAsync(welt.St, welt.Gehalt, null), Is.TypeOf<Freigabeergebnis.NichtGefunden>());
        Assert.That(await welt.GibtFreiAsync(welt.Hu, Guid.NewGuid(), null), Is.TypeOf<Freigabeergebnis.NichtGefunden>());
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_die_Art_der_handelnden_Person_in_der_Datenbank_Mensch_ist_dann_loest_sie_auch_als_Agent_im_Ausweis_und_umgekehrt()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");
        // Im Ausweis ist rev ein Agent, in der Datenbank ist die Person inzwischen ein Mensch: gilt der Stand der Transaktion, löst sie.
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.Person SET Art = 1 WHERE Id = {welt.Rev.HandelndePersonId};");

        var alsMenschInDerDatenbank = await welt.GibtFreiAsync(welt.Rev, welt.Login, "lauf-9");

        Assert.That(alsMenschInDerDatenbank, Is.TypeOf<Freigabeergebnis.Freigegeben>(), "die Art kommt aus der Datenbank der Transaktion, nie aus Ausweis, Sitzung oder Kopf");
        await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");
        // Umgekehrt: im Ausweis Mensch (hu), in der Datenbank Agent: ein fremdes Schloss bleibt.
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.Person SET Art = 2 WHERE Id = {welt.Hu.HandelndePersonId};");

        var alsAgentInDerDatenbank = await welt.GibtFreiAsync(welt.Hu, welt.Login, null);

        Assert.That(alsAgentInDerDatenbank, Is.TypeOf<Freigabeergebnis.Vergeben>());
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_nie_reserviert_wurde_und_Sicht_oder_Recht_fehlen_dann_ist_es_404_und_403_und_nie_204_ohne_Schloss()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();

        Assert.That(await welt.GibtFreiAsync(welt.Ei, welt.Login, null), Is.TypeOf<Freigabeergebnis.OhneBearbeitungsrecht>());
        Assert.That(await welt.GibtFreiAsync(welt.Fr, welt.Login, null), Is.TypeOf<Freigabeergebnis.NichtGefunden>());
        Assert.That(await welt.GibtFreiAsync(welt.St, welt.Gehalt, null), Is.TypeOf<Freigabeergebnis.NichtGefunden>());
        Assert.That(await welt.GibtFreiAsync(welt.Hu, Guid.NewGuid(), null), Is.TypeOf<Freigabeergebnis.NichtGefunden>());
        Assert.That(await welt.GibtFreiAsync(welt.Hu, welt.Login, null), Is.TypeOf<Freigabeergebnis.OhneSchloss>(), "Kontrolle: mit Recht und Sicht gibt es 204 ohne Wirkung");
    }

    [Test]
    public async Task Wenn_zwei_Freigaben_und_eine_Uebernahme_zusammentreffen_dann_loescht_genau_eine_und_die_Historie_hat_eine_Zeile()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");
        var vorCommit = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var weiter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var haken = new Reservierungshaken(VorDemCommit: async ct =>
        {
            vorCommit.SetResult();
            await weiter.Task.WaitAsync(ct);
        });
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var erste = welt.GibtFreiAsync(welt.Hu, welt.Login, null, haken);
        Task<Freigabeergebnis>? zweite = null;
        try
        {
            await vorCommit.Task.WaitAsync(frist.Token);
            zweite = welt.GibtFreiAsync(welt.St, welt.Login, null);
            Assert.That(await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, zweite), Is.True, "die zweite wartet auf die gesperrte Zeile");
        }
        finally
        {
            weiter.TrySetResult();
            await erste;
        }

        Assert.That(await erste, Is.TypeOf<Freigabeergebnis.Freigegeben>());
        Assert.That(await zweite!, Is.TypeOf<Freigabeergebnis.OhneSchloss>());
        Assert.That(await welt.HistorieAsync("aufgabe.freigegeben"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_der_Commit_beim_Freigeben_scheitert_dann_bleibt_die_Zeile_und_es_gibt_weder_Historie_noch_Meldung()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");
        var meldungen = welt.Verteiler.Meldungen.Count;
        var haken = new Reservierungshaken(VorDemCommit: _ => throw new InvalidOperationException("Probe vor Commit"));

        Assert.ThrowsAsync<InvalidOperationException>(() => welt.GibtFreiAsync(welt.Entw, welt.Login, "lauf-7", haken));

        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1));
        Assert.That(await welt.HistorieAsync("aufgabe.freigegeben"), Is.Zero);
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(meldungen));
    }
}
