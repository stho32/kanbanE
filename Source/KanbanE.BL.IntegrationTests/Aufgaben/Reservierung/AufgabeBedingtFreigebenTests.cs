using KanbanE.BL.Aufgaben.Reservierung;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Reservierung;

// R00165 B1773 (F0152), Angriffsmatrix I0074 D2, D3, D4, D6, D7, D9 (a)/(b), E2, E3, I1: Freigeben löscht nur die Reservierung, die der Mensch gesehen hat.
[TestFixture]
public sealed class AufgabeBedingtFreigebenTests
{
    [Test]
    public async Task D2_Wenn_die_gesehene_Reservierung_ablief_und_eine_andere_Instanz_uebernahm_dann_ist_es_geaendert_und_die_neue_bleibt()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");
        var gesehen = (await welt.LiestAsync(welt.St, welt.Login)).Kopf.Reservierung!.Beginn;
        welt.Uhr.Jetzt = Reservierungswelt.Jetzt.AddHours(25);
        await welt.ReserviertAsync(welt.Rev, welt.Login, "lauf-8");
        var zeile = await welt.ZeileAsync();
        var meldungen = welt.Verteiler.Meldungen.Count;

        var ergebnis = await welt.GibtFreiAsync(welt.St, welt.Login, null, gesehenerBeginn: gesehen);

        Assert.That(ergebnis, Is.TypeOf<Freigabeergebnis.Geaendert>());
        Assert.That(await welt.ZeileAsync(), Is.EqualTo(zeile), "die Reservierung von lauf-8 bleibt unverändert");
        Assert.That(await welt.HistorieAsync("aufgabe.freigegeben"), Is.Zero);
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(meldungen));
    }

    [Test]
    public async Task D3_Wenn_dieselbe_Instanz_dazwischen_verlaengerte_dann_ist_es_mit_dem_alten_Beginn_geaendert_und_mit_dem_neuen_frei()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");
        var alt = (await welt.LiestAsync(welt.St, welt.Login)).Kopf.Reservierung!.Beginn;
        welt.Uhr.Jetzt = Reservierungswelt.Jetzt.AddHours(1);
        await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");
        var neu = (await welt.LiestAsync(welt.St, welt.Login)).Kopf.Reservierung!.Beginn;
        var zeile = await welt.ZeileAsync();

        var mitAltem = await welt.GibtFreiAsync(welt.St, welt.Login, null, gesehenerBeginn: alt);
        var zeileDanach = await welt.ZeileAsync();
        var mitNeuem = await welt.GibtFreiAsync(welt.St, welt.Login, null, gesehenerBeginn: neu);

        Assert.That(neu, Is.GreaterThan(alt), "Kontrolle: die Verlängerung hat den Beginn verschoben");
        Assert.That(mitAltem, Is.TypeOf<Freigabeergebnis.Geaendert>());
        Assert.That(zeileDanach, Is.EqualTo(zeile), "bei 409 bleibt die verlängerte Zeile");
        Assert.That(mitNeuem, Is.TypeOf<Freigabeergebnis.Freigegeben>());
        Assert.That(await welt.ZeilenAsync(), Is.Zero);
    }

    [Test]
    public async Task D4_Wenn_ein_Mensch_mit_dem_gesehenen_Beginn_freigibt_der_noch_gilt_dann_loest_es_wie_ohne_Beginn()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");
        var gesehen = (await welt.LiestAsync(welt.St, welt.Login)).Kopf.Reservierung!.Beginn;

        var ergebnis = await welt.GibtFreiAsync(welt.St, welt.Login, "lauf-9", gesehenerBeginn: gesehen.ToOffset(TimeSpan.FromHours(2)));

        Assert.That(ergebnis, Is.TypeOf<Freigabeergebnis.Freigegeben>(), "als Zeitpunkt verglichen, nie als Zeichenkette");
        Assert.That(await welt.ZeilenAsync(), Is.Zero);
        Assert.That(await welt.HistorieAsync("aufgabe.freigegeben"), Is.EqualTo(1));
    }

    [Test]
    public async Task D4_Wenn_der_gesehene_Beginn_um_einen_Tick_abweicht_dann_ist_es_geaendert_in_beide_Richtungen()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");
        var gesehen = (await welt.LiestAsync(welt.St, welt.Login)).Kopf.Reservierung!.Beginn;

        var davor = await welt.GibtFreiAsync(welt.St, welt.Login, null, gesehenerBeginn: gesehen.AddTicks(-1));
        var danach = await welt.GibtFreiAsync(welt.St, welt.Login, null, gesehenerBeginn: gesehen.AddTicks(1));

        Assert.That(new[] { davor, danach }, Has.All.TypeOf<Freigabeergebnis.Geaendert>());
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task D6_Wenn_ein_fremder_Agent_mit_dem_richtigen_oder_falschen_Beginn_freigibt_dann_ist_es_immer_vergeben_nie_geaendert_und_nie_frei()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");
        var richtig = (await welt.LiestAsync(welt.St, welt.Login)).Kopf.Reservierung!.Beginn;
        var zeile = await welt.ZeileAsync();

        var mitRichtigem = await welt.GibtFreiAsync(welt.Rev, welt.Login, "lauf-9", gesehenerBeginn: richtig);
        var mitFalschem = await welt.GibtFreiAsync(welt.Rev, welt.Login, "lauf-9", gesehenerBeginn: richtig.AddHours(-1));
        var mitRichtigemUndFremderKennung = await welt.GibtFreiAsync(welt.Rev, welt.Login, "lauf-7", gesehenerBeginn: richtig);

        Assert.That(new[] { mitRichtigem, mitFalschem, mitRichtigemUndFremderKennung }, Has.All.TypeOf<Freigabeergebnis.Vergeben>());
        Assert.That(await welt.ZeileAsync(), Is.EqualTo(zeile));
    }

    [Test]
    public async Task D6_Wenn_ein_nur_eingeladener_Mensch_mit_gueltigem_Beginn_freigibt_dann_ist_es_verboten()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");
        var richtig = (await welt.LiestAsync(welt.St, welt.Login)).Kopf.Reservierung!.Beginn;

        var ergebnis = await welt.GibtFreiAsync(welt.Ei, welt.Login, null, gesehenerBeginn: richtig);

        Assert.That(ergebnis, Is.TypeOf<Freigabeergebnis.OhneBearbeitungsrecht>());
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task D7_Wenn_die_Karte_frei_oder_abgelaufen_ist_dann_ist_es_ohne_Schloss_mit_beliebigem_Beginn_und_lebend_mit_fremdem_Beginn_geaendert()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        var irgendwann = Reservierungswelt.Jetzt.AddDays(-3);
        Assert.That(await welt.GibtFreiAsync(welt.St, welt.Login, null, gesehenerBeginn: irgendwann), Is.TypeOf<Freigabeergebnis.OhneSchloss>(), "nie reserviert");
        await welt.LegeZeileAnAsync(welt.Login, welt.Entw, "lauf-7", Reservierungswelt.Jetzt.AddHours(-24));

        var genau24 = await welt.GibtFreiAsync(welt.St, welt.Login, null, gesehenerBeginn: irgendwann);
        await welt.SetzeBeginnAsync(welt.Login, Reservierungswelt.Jetzt.AddHours(-24).AddTicks(1));
        var kontrolle = await welt.GibtFreiAsync(welt.St, welt.Login, null, gesehenerBeginn: irgendwann);

        Assert.That(genau24, Is.TypeOf<Freigabeergebnis.OhneSchloss>(), "genau 24 Stunden sind frei");
        Assert.That(kontrolle, Is.TypeOf<Freigabeergebnis.Geaendert>(), "einen Tick früher ist die Reservierung lebend");
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task E3_Wenn_der_Superadmin_ohne_Boardrecht_mit_altem_Beginn_freigibt_dann_ist_es_geaendert_und_mit_richtigem_frei()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");
        var richtig = (await welt.LiestAsync(welt.St, welt.Login)).Kopf.Reservierung!.Beginn;

        var alt = await welt.GibtFreiAsync(welt.Sa, welt.Login, null, gesehenerBeginn: richtig.AddMinutes(-5));
        var gehalt = await welt.GibtFreiAsync(welt.Sa, welt.Login, null, gesehenerBeginn: richtig);

        Assert.That(alt, Is.TypeOf<Freigabeergebnis.Geaendert>(), "der Durchgriff des Superadmins umgeht den Vergleich nicht");
        Assert.That(gehalt, Is.TypeOf<Freigabeergebnis.Freigegeben>());
    }

    [Test]
    public async Task I1_Wenn_ein_Agent_eines_anderen_Benutzers_dieselbe_Kennung_nutzt_dann_ist_es_vergeben_auch_mit_richtigem_Beginn()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");
        var richtig = (await welt.LiestAsync(welt.St, welt.Login)).Kopf.Reservierung!.Beginn;

        var ergebnis = await welt.GibtFreiAsync(welt.Rev, welt.Login, "lauf-7", gesehenerBeginn: richtig);

        Assert.That(ergebnis, Is.TypeOf<Freigabeergebnis.Vergeben>(), "Besitz ist das Paar aus Benutzer und Kennung");
    }

    [Test]
    public async Task D9a_Wenn_eine_Uebernahme_nach_dem_gesperrten_Lesen_am_Haken_wartet_dann_entscheidet_sie_danach_und_loest_die_freie_Karte_neu()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        await welt.ReserviertAsync(welt.Entw, welt.Login, "lauf-7");
        var gesehen = (await welt.LiestAsync(welt.St, welt.Login)).Kopf.Reservierung!.Beginn;
        Task<Reservierungsergebnis>? uebernahme = null;
        var haken = new Reservierungshaken(NachDemGesperrtenLesen: async _ =>
        {
            uebernahme = welt.ReserviertAsync(welt.Rev, welt.Login, "lauf-8");
            Assert.That(await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, uebernahme), Is.True, "der Übernahmeversuch wartet auf die gesperrte Zeile");
        });

        var freigabe = await welt.GibtFreiAsync(welt.St, welt.Login, null, haken, gesehen);

        Assert.That(freigabe, Is.TypeOf<Freigabeergebnis.Freigegeben>());
        Assert.That(((Reservierungsergebnis.Reserviert)await uebernahme!).Art, Is.EqualTo(Reservierungsart.Neu), "nach dem Lösen ist die Karte frei, nie ein Verklemmen oder 500");
        Assert.That((await welt.ZeileAsync()).Split('|')[2], Is.EqualTo("lauf-8"));
        Assert.That(await welt.HistorieAsync("aufgabe.freigegeben"), Is.EqualTo(1));
    }
}
