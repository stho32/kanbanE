using KanbanE.BL.Reservierungen;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Reservierung;
using KanbanE.BL.Aufgaben.Ziehen;
using KanbanE.BL.IntegrationTests.Aufgaben.Reservierung;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Ziehen;

// R00156 B1620–B1622, A00166 „Erster Test“ Schritte 1, 2, 4, 5 und 8; Angriffsmatrix I0038 A2, C1, D2–D6, E1–E4.
[TestFixture]
public sealed class AufgabeZiehenTests
{
    [Test]
    public async Task Wenn_entw_zieht_dann_liegt_A_zuoberst_in_In_Arbeit_und_Schloss_Zustaendigkeit_Historie_und_Meldungen_stehen()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        var standA = await welt.StandAsync(welt.A);
        var wechselVorher = await welt.WechselAsync();

        var ergebnis = (Ziehergebnis.Gezogen)await welt.ZiehtAsync(welt.Welt.Entw, "Zu erledigen", null, "lauf-7");

        Assert.That(ergebnis.Aufgabe, Is.EqualTo(welt.A));
        Assert.That(ergebnis.Von.Name, Is.EqualTo("Zu erledigen"));
        Assert.That(ergebnis.Nach.Name, Is.EqualTo("In Arbeit"));
        Assert.That(ergebnis.Art, Is.EqualTo(Reservierungsart.Neu));
        Assert.That(ergebnis.Reservierung, Is.EqualTo(new Reservierungsbild(new Reservierungsperson("entw", "Entwickler"), "lauf-7", Reservierungswelt.Jetzt,
            Reservierungswelt.Jetzt.AddHours(24))));
        Assert.That(await welt.ObersteAsync("In Arbeit"), Is.EqualTo("A"));
        Assert.That(await welt.SpalteAsync(welt.B), Is.EqualTo("Zu erledigen"));
        Assert.That(await welt.ZustaendigeAsync(welt.A), Is.EqualTo(1));
        Assert.That(await welt.StandAsync(welt.A), Is.EqualTo(standA + 1));
        Assert.That(await welt.Welt.HistorieAsync("aufgabe.reserviert"), Is.EqualTo(1));
        Assert.That(await welt.Welt.HistorieAsync("aufgabe.zustaendige"), Is.EqualTo(1));
        Assert.That(await welt.WechselAsync(), Is.EqualTo(wechselVorher + 1));
        var arten = welt.Welt.Verteiler.Meldungen.Select(meldung => meldung.Ereignis.Art).ToList();
        Assert.That(arten, Is.EquivalentTo(new[] { "aufgabe.bewegt", "aufgabe.geaendert" }));
        Assert.That(welt.Welt.Verteiler.Meldungen.Select(meldung => meldung.WarSichtbar), Has.All.True, "erst nach dem Commit");
    }

    [Test]
    public async Task Wenn_eine_zweite_Instanz_zieht_dann_bekommt_sie_die_naechste_Karte()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        await welt.ZiehtAsync(welt.Welt.Entw, "Zu erledigen", null, "lauf-7");

        var ergebnis = (Ziehergebnis.Gezogen)await welt.ZiehtAsync(welt.Welt.Rev, "Zu erledigen", null, "lauf-8");

        Assert.That(ergebnis.Aufgabe, Is.EqualTo(welt.B));
    }

    [Test]
    public async Task Wenn_die_oberste_Karte_fremd_und_lebend_reserviert_ist_dann_nimmt_der_Aufruf_die_naechste_ohne_die_fremde_anzutasten()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        await welt.Welt.LegeZeileAnAsync(welt.A, welt.Welt.Rev, "lauf-8", Reservierungswelt.Jetzt);
        var zeile = await welt.Welt.ZeileAsync();

        var ergebnis = (Ziehergebnis.Gezogen)await welt.ZiehtAsync(welt.Welt.Entw, "Zu erledigen", null, "lauf-7");

        Assert.That(ergebnis.Aufgabe, Is.EqualTo(welt.B));
        Assert.That(await welt.SpalteAsync(welt.A), Is.EqualTo("Zu erledigen"));
        Assert.That(await welt.ZustaendigeAsync(welt.A), Is.EqualTo(0));
        Assert.That(zeile, Does.StartWith($"{welt.Welt.Tk.Id}|"));
    }

    [Test]
    public async Task C1_C2_dieselbe_Kennung_eines_anderen_Benutzers_und_eine_andere_Kennung_desselben_Benutzers_sind_fremd()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        await welt.Welt.LegeZeileAnAsync(welt.A, welt.Welt.Rev, "lauf-7", Reservierungswelt.Jetzt);
        await welt.Welt.LegeZeileAnAsync(welt.B, welt.Welt.Entw, "LAUF-7", Reservierungswelt.Jetzt);

        var ergebnis = (Ziehergebnis.Gezogen)await welt.ZiehtAsync(welt.Welt.Entw, "Zu erledigen", null, "lauf-7");

        Assert.That(ergebnis.Aufgabe, Is.EqualTo(welt.C), "A gehört einem anderen Benutzer (gleiche Kennung), B derselben Person mit anderer Schreibweise");
        Assert.That(ergebnis.Kandidaten, Is.EqualTo(1), "der Vorfilter überspringt beide selbst und vergleicht ordinal wie der Versuch (Äquivalenz)");
    }

    [Test]
    public async Task Wenn_die_fremde_Reservierung_genau_24_Stunden_alt_ist_dann_wird_sie_uebernommen()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        await welt.Welt.LegeZeileAnAsync(welt.A, welt.Welt.Rev, "lauf-8", Reservierungswelt.Jetzt);
        welt.Welt.Uhr.Jetzt = Reservierungswelt.Jetzt.AddHours(24);

        var ergebnis = (Ziehergebnis.Gezogen)await welt.ZiehtAsync(welt.Welt.Entw, "Zu erledigen", null, "lauf-7");

        Assert.That(ergebnis.Aufgabe, Is.EqualTo(welt.A));
        Assert.That(ergebnis.Art, Is.EqualTo(Reservierungsart.Uebernommen));
    }

    [Test]
    public async Task Wenn_die_oberste_Karte_der_eigenen_Instanz_gehoert_dann_wird_verlaengert_ohne_Reservierungshistorie()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        await welt.Welt.LegeZeileAnAsync(welt.A, welt.Welt.Entw, "lauf-7", Reservierungswelt.Jetzt.AddHours(-2));

        var ergebnis = (Ziehergebnis.Gezogen)await welt.ZiehtAsync(welt.Welt.Entw, "Zu erledigen", null, "lauf-7");

        Assert.That(ergebnis.Aufgabe, Is.EqualTo(welt.A));
        Assert.That(ergebnis.Art, Is.EqualTo(Reservierungsart.Verlaengert));
        Assert.That(await welt.Welt.HistorieAsync("aufgabe.reserviert"), Is.EqualTo(0));
    }

    [Test]
    public async Task Wenn_ohne_Instanz_gezogen_wird_dann_ist_es_InstanzFehlt_und_nichts_aendert_sich_und_ohne_Sicht_ist_es_404_vor_allem_anderen()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();

        var wechselVorher = await welt.WechselAsync();
        var ohneKennung = await welt.ZiehtAsync(welt.Welt.Entw, "Zu erledigen", null, null);
        var unsichtbar = await welt.ZiehtAsync(welt.Welt.Fr, "Zu erledigen", null, null);
        var ohneRecht = await welt.ZiehtAsync(welt.Welt.Ei, "Zu erledigen", null, "lauf-7");
        var unbekannt = await welt.ZiehtAsync(welt.Welt.Fr, "Zu erledigen", null, "lauf-7", "gibt-es-nicht");

        Assert.That(ohneKennung, Is.TypeOf<Ziehergebnis.InstanzFehlt>());
        Assert.That(unsichtbar, Is.TypeOf<Ziehergebnis.OhneSichtbaresBoard>());
        Assert.That(ohneRecht, Is.TypeOf<Ziehergebnis.OhneBearbeitungsrecht>());
        Assert.That(unbekannt, Is.TypeOf<Ziehergebnis.OhneSichtbaresBoard>());
        Assert.That(await welt.Welt.ZeilenAsync(), Is.EqualTo(0));
        Assert.That(await welt.WechselAsync(), Is.EqualTo(wechselVorher));
        Assert.That(welt.Welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task Wenn_von_die_letzte_Spalte_ist_und_nach_fehlt_dann_gibt_es_keine_Folgespalte_und_unbekannte_Spalten_sind_ungueltig()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();

        var keineFolge = await welt.ZiehtAsync(welt.Welt.Entw, "Erledigt", null, "lauf-7");
        var unbekannt = await welt.ZiehtAsync(welt.Welt.Entw, "Gibt es nicht", null, "lauf-7");
        var gleich = await welt.ZiehtAsync(welt.Welt.Entw, "Zu erledigen", "zu erledigen", "lauf-7");

        Assert.That(keineFolge, Is.TypeOf<Ziehergebnis.KeineFolgespalte>());
        Assert.That(unbekannt, Is.TypeOf<Ziehergebnis.UngueltigeSpalte>());
        Assert.That(gleich, Is.TypeOf<Ziehergebnis.UngueltigeSpalte>());
        Assert.That(await welt.Welt.ZeilenAsync(), Is.EqualTo(0));
    }

    [Test]
    public async Task Wenn_keine_Karte_frei_ist_dann_ist_nichts_frei_ohne_Schreiben_und_Meldung()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();

        var ergebnis = await welt.ZiehtAsync(welt.Welt.Entw, "In Arbeit", null, "lauf-7");

        Assert.That(ergebnis, Is.TypeOf<Ziehergebnis.NichtsFrei>());
        Assert.That(await welt.Welt.ZeilenAsync(), Is.EqualTo(0));
        Assert.That(welt.Welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task Wenn_eine_Karte_auf_zwei_Boards_liegt_dann_meldet_bewegt_nur_das_Zugboard_und_geaendert_beide()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        await welt.Welt.Lese.LegeAuchAufAsync(welt.Welt.Lese.Personal, "Zu erledigen", welt.A);

        await welt.ZiehtAsync(welt.Welt.Entw, "Zu erledigen", null, "lauf-7");

        var meldungen = welt.Welt.Verteiler.Meldungen.Select(meldung => (meldung.Ereignis.Art, meldung.Ereignis.BoardId)).ToList();
        Assert.That(meldungen, Is.EquivalentTo(new[]
        {
            ("aufgabe.bewegt", welt.Welt.Lese.Entwicklung.Id),
            ("aufgabe.geaendert", welt.Welt.Lese.Entwicklung.Id),
            ("aufgabe.geaendert", welt.Welt.Lese.Personal.Id)
        }));
    }

    [Test]
    public async Task Wenn_ein_Haken_nach_dem_Platz_wirft_dann_rollt_alles_zurueck_und_nichts_wird_gemeldet()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        var haken = new Zughaken(NachDemPlatz: _ => throw new InvalidOperationException("Absturz"));

        Assert.ThrowsAsync<InvalidOperationException>(() => welt.ZiehtAsync(welt.Welt.Entw, "Zu erledigen", null, "lauf-7", haken: haken));

        Assert.That(await welt.SpalteAsync(welt.A), Is.EqualTo("Zu erledigen"));
        Assert.That(await welt.Welt.ZeilenAsync(), Is.EqualTo(0));
        Assert.That(await welt.ZustaendigeAsync(welt.A), Is.EqualTo(0));
        Assert.That(await welt.Welt.HistorieAsync("aufgabe.reserviert"), Is.EqualTo(0));
        Assert.That(welt.Welt.Verteiler.Meldungen, Is.Empty);
    }
}
