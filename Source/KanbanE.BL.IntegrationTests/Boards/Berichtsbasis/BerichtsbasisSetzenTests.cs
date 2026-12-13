using KanbanE.BL.Boards.Berichtsbasis;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Boards.Spalten;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards.Berichtsbasis;

// B1322–B1324, B1326 (R00130, Angriffsmatrix I0080 F1–F2, F6, G1–G3, H, J1–J4): die zwei Handlungen und die eine Lesestelle gegen den SQL Server.
[TestFixture]
public sealed class BerichtsbasisSetzenTests
{
    private static readonly DateOnly Erster = new(2026, 11, 1);

    [Test]
    public async Task Wenn_nichts_gesetzt_ist_dann_rechnet_das_Board_von_Anfang_an_und_bis_zur_Abschlussspalte_und_die_Lesestelle_legt_keine_Zeile_an()
    {
        await using var welt = await Berichtsbasiswelt.MitBoardAsync();

        var stand = await welt.Lesestelle.LiesAsync(welt.Board.Id);

        var erledigt = await welt.SpalteAsync("Erledigt");
        Assert.That(stand, Is.EqualTo(new Berichtsbasisstand(null, erledigt, "Erledigt", false, erledigt)));
        Assert.That(await welt.ZeilenAsync(), Is.Zero, "Lesen legt keine Zeile an");
    }

    [Test]
    public async Task Wenn_die_Lesestelle_ein_unbekanntes_Board_liest_dann_liefert_sie_nichts()
    {
        await using var welt = await Berichtsbasiswelt.MitBoardAsync();

        Assert.That(await welt.Lesestelle.LiesAsync(999999), Is.Null);
    }

    [Test]
    public async Task Wenn_Rechnen_ab_gesetzt_wird_dann_steht_der_Tag_in_der_Zeile_ein_Ereignis_im_Verlauf_und_ein_Weckruf_ohne_Inhalt_geht_hinaus()
    {
        await using var welt = await Berichtsbasiswelt.MitBoardAsync();

        var ergebnis = await welt.SetzeRechnenAbAsync(Erster);

        var erledigt = await welt.SpalteAsync("Erledigt");
        Assert.That(ergebnis, Is.EqualTo(new Berichtsbasisergebnis.Gesetzt(welt.Board.Id, new Berichtsbasisstand(Erster, erledigt, "Erledigt", false, erledigt))));
        Assert.That(await welt.Lesestelle.LiesAsync(welt.Board.Id), Is.EqualTo(((Berichtsbasisergebnis.Gesetzt)ergebnis).Stand), "Lese-Weg und Antwort sind derselbe Stand");
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1));
        Assert.That(await welt.VerlaufswerteAsync("board.rechnen-ab-gesetzt"), Is.EqualTo("-><JSON>".Replace("<JSON>", "\"2026-11-01\"")), "alt leer, neu das Datum");
        Assert.That(welt.Verteiler.Meldungen.Select(meldung => (meldung.Ereignis.Art, meldung.WarSichtbar)),
            Is.EqualTo(new[] { ("board.berichtsbasis-geaendert", true) }), "ein Weckruf, nach dem Commit (die Zeile war beim Melden sichtbar)");
    }

    [Test]
    public async Task Wenn_derselbe_Tag_noch_einmal_gesetzt_wird_dann_aendert_sich_nichts_kein_Ereignis_kein_Weckruf()
    {
        await using var welt = await Berichtsbasiswelt.MitBoardAsync();
        await welt.SetzeRechnenAbAsync(Erster);
        var zeile = await welt.ZeileAsync();
        var gemeldet = welt.Verteiler.Meldungen.Count;

        var ergebnis = await welt.SetzeRechnenAbAsync(Erster);

        Assert.That(ergebnis, Is.TypeOf<Berichtsbasisergebnis.Unveraendert>());
        Assert.That(await welt.ZeileAsync(), Is.EqualTo(zeile), "auch GeaendertAm bleibt");
        Assert.That(await welt.VerlaufAsync("board.rechnen-ab-gesetzt"), Is.EqualTo(1));
        Assert.That(welt.Verteiler.Meldungen.Count, Is.EqualTo(gemeldet));
    }

    [Test]
    public async Task Wenn_null_gesetzt_wird_dann_folgt_das_Board_wieder_von_Anfang_an_und_das_Ereignis_nennt_das_alte_Datum()
    {
        await using var welt = await Berichtsbasiswelt.MitBoardAsync();
        await welt.SetzeRechnenAbAsync(Erster);

        var ergebnis = await welt.SetzeRechnenAbAsync(null);

        Assert.That(((Berichtsbasisergebnis.Gesetzt)ergebnis).Stand.RechnenAb, Is.Null);
        Assert.That(await welt.VerlaufswerteAsync("board.rechnen-ab-gesetzt"), Is.EqualTo("->\"2026-11-01\";\"2026-11-01\">-"));
    }

    [Test]
    public async Task Wenn_null_auf_einem_Board_ohne_Zeile_gesetzt_wird_dann_entsteht_keine_Zeile_kein_Ereignis_kein_Weckruf()
    {
        await using var welt = await Berichtsbasiswelt.MitBoardAsync();

        var rechnen = await welt.SetzeRechnenAbAsync(null);
        var spalte = await welt.SetzeErledigtHeisstAsync(null);

        Assert.That(rechnen, Is.TypeOf<Berichtsbasisergebnis.Unveraendert>());
        Assert.That(spalte, Is.TypeOf<Berichtsbasisergebnis.Unveraendert>());
        Assert.That(await welt.ZeilenAsync(), Is.Zero);
        Assert.That(await welt.VerlaufAsync("board.rechnen-ab-gesetzt") + await welt.VerlaufAsync("board.erledigt-heisst-gesetzt"), Is.Zero);
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task Wenn_Erledigt_heisst_eine_Spalte_gesetzt_wird_dann_zaehlt_diese_und_das_Ereignis_nennt_Ids_und_nie_den_Namen()
    {
        await using var welt = await Berichtsbasiswelt.MitBoardAsync();
        var pruefung = await welt.SpalteAsync("Prüfung");
        var erledigt = await welt.SpalteAsync("Erledigt");

        var ergebnis = await welt.SetzeErledigtHeisstAsync(pruefung);

        Assert.That(ergebnis, Is.EqualTo(new Berichtsbasisergebnis.Gesetzt(welt.Board.Id, new Berichtsbasisstand(null, pruefung, "Prüfung", true, erledigt))));
        Assert.That(await welt.VerlaufswerteAsync("board.erledigt-heisst-gesetzt"), Is.EqualTo($"->{pruefung}"));
        Assert.That(await welt.VerlaufswerteAsync("board.erledigt-heisst-gesetzt"), Does.Not.Contain("Prüfung"));
        Assert.That(welt.Verteiler.Meldungen.Single().Ereignis.Art, Is.EqualTo("board.berichtsbasis-geaendert"));
    }

    [Test]
    public async Task Wenn_die_Abschlussspalte_ausdruecklich_gesetzt_wird_dann_ist_das_eine_Aenderung_und_haelt_beim_Wechsel_der_Abschlussspalte_fest()
    {
        await using var welt = await Berichtsbasiswelt.MitBoardAsync();
        var erledigt = await welt.SpalteAsync("Erledigt");

        var ergebnis = await welt.SetzeErledigtHeisstAsync(erledigt);

        Assert.That(((Berichtsbasisergebnis.Gesetzt)ergebnis).Stand.Gesetzt, Is.True, "gesetzt, obwohl es die Abschlussspalte ist");
        Assert.That(await welt.VerlaufAsync("board.erledigt-heisst-gesetzt"), Is.EqualTo(1));
        var neueAbschluss = ((Spaltenergebnis.Angelegt)await welt.Spalten.LegeAnAsync("Veröffentlicht")).SpalteId;
        var stand = await welt.Lesestelle.LiesAsync(welt.Board.Id);
        Assert.That(stand, Is.EqualTo(new Berichtsbasisstand(null, erledigt, "Erledigt", true, neueAbschluss)), "die Wahl bleibt, die Abschlussspalte ist die neue letzte");
    }

    [Test]
    public async Task Wenn_ohne_Wahl_die_Abschlussspalte_wechselt_dann_folgt_die_Lesestelle_ihr_in_einer_Anweisung_auch_bei_vielen_Spalten()
    {
        await using var welt = await Berichtsbasiswelt.MitBoardAsync();
        var neueAbschluss = 0;
        for (var nummer = 1; nummer <= 40; nummer++)
        {
            neueAbschluss = ((Spaltenergebnis.Angelegt)await welt.Spalten.LegeAnAsync($"Spalte {nummer}")).SpalteId;
        }

        using var zaehler = new Abfragezaehler(welt.Verbindung);
        var vorher = zaehler.Messe();
        var stand = await welt.Lesestelle.LiesAsync(welt.Board.Id);
        var unterschied = Abfragezaehler.Unterschied(vorher, zaehler.Messe());

        Assert.That(stand, Is.EqualTo(new Berichtsbasisstand(null, neueAbschluss, "Spalte 40", false, neueAbschluss)));
        Assert.That(unterschied[Abfragezaehler.Berichtsbasis], Is.EqualTo(1), "eine Anweisung, unabhängig von der Zahl der Spalten");
    }

    [Test]
    public async Task Wenn_Erledigt_heisst_zurueckgesetzt_wird_dann_bleibt_das_Datum_und_die_Spalte_folgt_wieder_der_Abschlussspalte()
    {
        await using var welt = await Berichtsbasiswelt.MitBoardAsync();
        var pruefung = await welt.SpalteAsync("Prüfung");
        var erledigt = await welt.SpalteAsync("Erledigt");
        await welt.SetzeRechnenAbAsync(Erster);
        await welt.SetzeErledigtHeisstAsync(pruefung);

        var ergebnis = await welt.SetzeErledigtHeisstAsync(null);

        Assert.That(((Berichtsbasisergebnis.Gesetzt)ergebnis).Stand, Is.EqualTo(new Berichtsbasisstand(Erster, erledigt, "Erledigt", false, erledigt)));
        Assert.That(await welt.VerlaufswerteAsync("board.erledigt-heisst-gesetzt"), Is.EqualTo($"->{pruefung};{pruefung}>-"));
    }

    [Test]
    public async Task Wenn_die_zweite_Einstellung_gesetzt_wird_dann_bleibt_die_erste_unberuehrt()
    {
        await using var welt = await Berichtsbasiswelt.MitBoardAsync();
        var pruefung = await welt.SpalteAsync("Prüfung");
        await welt.SetzeRechnenAbAsync(Erster);

        await welt.SetzeErledigtHeisstAsync(pruefung);

        Assert.That((await welt.ZeileAsync()).Split('|').Take(2), Is.EqualTo(new[] { "2026-11-01", pruefung.ToString() }));
        await welt.SetzeRechnenAbAsync(new DateOnly(2026, 12, 1));
        Assert.That((await welt.ZeileAsync()).Split('|').Take(2), Is.EqualTo(new[] { "2026-12-01", pruefung.ToString() }), "nur die eigene Spalte der Zeile wird geschrieben");
    }

    [Test]
    public async Task Wenn_die_Spalte_zu_einem_anderen_Board_gehoert_entfernt_oder_erfunden_ist_dann_ist_es_derselbe_Ausgang_und_nichts_wird_geschrieben()
    {
        await using var welt = await Berichtsbasiswelt.MitBoardAsync();
        var anderes = await welt.Welt.MiLegtAnAsync("Betrieb");
        var fremd = Boardwelt.Spalte(anderes, "Erledigt").Id;
        var entfernt = ((Spaltenergebnis.Angelegt)await welt.Spalten.LegeAnAsync("Weg")).SpalteId;
        await welt.Spalten.EntferneAsync(entfernt);
        var vorher = await welt.Spalten.ZeilenallerTabellenAsync();
        welt.Verteiler.Meldungen.Clear();

        foreach (var spalte in new[] { fremd, entfernt, 987654 })
        {
            Assert.That(await welt.SetzeErledigtHeisstAsync(spalte), Is.EqualTo(new Berichtsbasisergebnis.SpalteUnbekannt(welt.Board.Id)), $"Spalte {spalte}");
        }

        Assert.That(await welt.Spalten.ZeilenallerTabellenAsync(), Is.EqualTo(vorher), "keine Zeile, kein Ereignis, nichts");
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task Wenn_ein_Board_ohne_Recht_oder_gar_nicht_sichtbar_ist_dann_weist_schon_der_Zugang_ab_und_unter_der_Sperre_wird_das_Recht_erneut_geprueft()
    {
        await using var welt = await Berichtsbasiswelt.MitBoardAsync();
        var erlaubt = await welt.ErlaubtAsync(welt.Mi);

        await welt.Welt.EntziehAsync(welt.Board, welt.Mi);
        await welt.Welt.GewaehreAsync(welt.Board, welt.Mi, 1);
        var ergebnis = await welt.RechnenAb.AusfuehrenAsync(welt.Mi, erlaubt, Erster, default);

        Assert.That(ergebnis, Is.EqualTo(new Berichtsbasisergebnis.KeinRecht(welt.Board.Id)), "das Recht fiel zwischen Vorprüfung und Sperre weg");
        Assert.That(await welt.ZeilenAsync(), Is.Zero);
        Assert.That(await welt.Zugang.PruefeAsync(welt.Welt.Jb, welt.Board.Slug, default), Is.TypeOf<Einstellungszugriff.BoardUnbekannt>(), "jb sieht das Board nicht");
        Assert.That(await welt.Zugang.PruefeAsync(welt.Mi, welt.Board.Slug, default), Is.TypeOf<Einstellungszugriff.KeinRecht>());
    }
}
