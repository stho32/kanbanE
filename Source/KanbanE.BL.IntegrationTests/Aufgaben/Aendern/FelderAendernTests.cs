using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Tests.Aufgaben.Aendern;
using static KanbanE.BL.IntegrationTests.Aufgaben.Aendern.Felderwelt;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Aendern;

// B0515–B0517 (R00045 K1–K4, US-1, US-2; Angriffsmatrix I0101 B1, B2, KL2, KL3, LA4, LA5, FA3, P1, P2, P6–P8, H1) gegen SQL Server
// mit aufzeichnendem Verteiler.
[TestFixture]
public sealed class FelderAendernTests
{
    [Test]
    public async Task K1_Wenn_mi_vier_Felder_mit_Stand_1_setzt_dann_Stand_2_vier_Historienzeilen_und_je_Board_eine_Meldung_nach_dem_Commit()
    {
        await using var welt = await Felderwelt.AnlegenAsync();
        var bug = await welt.KlasseIdAsync("bug");
        var mi = $"{welt.Mi.Id}|{welt.Mi.EigenePersonId}|<null>";

        var ergebnis = await welt.AendertAsync(welt.Mi, welt.Login,
            Felder("Login absichern", new Feldwert("bug"), [" ui ", "UI", "Team Web"], new Feldwert("2026-12-24"), 1));

        var bild = Geaendert(ergebnis);
        Assert.That((bild.Kopf.Titel, bild.Felder.Klasse?.Schluessel, bild.Felder.Klasse?.Bezeichnung, bild.Felder.Faellig, bild.Kopf.Version),
            Is.EqualTo(("Login absichern", "bug", "Fehler", new DateOnly(2026, 12, 24), 2)));
        Assert.That(Labels(bild), Is.EqualTo(new[] { "ui", "Team Web" }));
        Assert.That(await welt.HistorieAsync(welt.Login), Is.EqualTo(new[]
        {
            $"aufgabe.titel|Login reparieren|Login absichern|{mi}",
            $"aufgabe.klasse|<null>|{{\"klasseId\":{bug}}}|{mi}",
            $"aufgabe.labels|[]|[\"ui\",\"Team Web\"]|{mi}",
            $"aufgabe.faellig|<null>|2026-12-24|{mi}"
        }));
        Assert.That(welt.Meldungen(), Is.EquivalentTo(new[]
        {
            $"{welt.Lese.Entwicklung.Id}|aufgabe.geaendert|{welt.Login}|sichtbar", $"{welt.Lese.Personal.Id}|aufgabe.geaendert|{welt.Login}|sichtbar"
        }), "eine Meldung je Board, nicht je Feld, erst nach dem Commit");
        Assert.That(((Aenderungsergebnis.AufgabeGeaendert)ergebnis).Mass,
            Is.EqualTo(new Aenderungsmass("titel,klasse,labels,faellig", null, 15, 2, 10, bug)));
    }

    [Test]
    public async Task K1_P7_Wenn_dieselben_Werte_erneut_kommen_dann_bleibt_der_Stand_und_entfernen_rechnet_drei_Zeilen()
    {
        await using var welt = await Felderwelt.AnlegenAsync();
        var vier = Felder("Login absichern", new Feldwert("bug"), [" ui ", "UI", "Team Web"], new Feldwert("2026-12-24"), 1);
        Geaendert(await welt.AendertAsync(welt.Mi, welt.Login, vier));

        var nochmal = await welt.AendertAsync(welt.Mi, welt.Login, vier with { Version = 2 });
        var gleicheSchreibung = await welt.AendertAsync(welt.Mi, welt.Login, Felder(labels: ["ui", "Team Web"], version: 2));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(2), "keine Meldung ohne Änderung");
        var entfernt = await welt.AendertAsync(welt.Mi, welt.Login, Felder(klasse: new Feldwert(null), labels: [], faellig: new Feldwert(null), version: 2));

        Assert.That(Unveraendert(nochmal).Kopf.Version, Is.EqualTo(2));
        Assert.That(Unveraendert(gleicheSchreibung).Kopf.Version, Is.EqualTo(2));
        var bild = Geaendert(entfernt);
        Assert.That((bild.Kopf.Version, bild.Felder.Klasse, bild.Felder.Faellig, Labels(bild).Length), Is.EqualTo((3, (Aufgabenklasse?)null, (DateOnly?)null, 0)));
        var historie = await welt.HistorieAsync(welt.Login);
        Assert.That(historie, Has.Length.EqualTo(7));
        Assert.That(historie.Skip(4).Select(zeile => string.Join('|', zeile.Split('|')[0], zeile.Split('|')[2])),
            Is.EqualTo(new[] { "aufgabe.klasse|<null>", "aufgabe.labels|[]", "aufgabe.faellig|<null>" }));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(4));
    }

    [Test]
    public async Task K2_C5_Wenn_ein_Feld_unter_gueltigen_ungueltig_ist_dann_wird_vor_der_Datenbank_abgewiesen_und_nichts_geschrieben()
    {
        await using var welt = await Felderwelt.AnlegenAsync();
        var unsichtbar = await welt.Lese.LegeAnAsync(welt.Lese.Personal, "Gehalt prüfen", "Zu erledigen");
        var vorher = await welt.AbtastungAsync(welt.Login);

        var faellig = await welt.AendertAsync(welt.Mi, welt.Login, Felder("Neu", labels: ["ui"], faellig: new Feldwert("24.12.2026"), version: 1));
        var titel = await welt.AendertAsync(welt.Mi, welt.Login, Felder("", labels: ["ui"]));
        var labels = await welt.AendertAsync(welt.Mi, welt.Login, Felder("Neu", labels: Enumerable.Range(1, 21).Select(nummer => $"l{nummer}").ToArray()));
        var beschreibung = await welt.AendertAsync(welt.Mi, welt.Login, Felder("Neu", beschreibung: "a\0"));
        var anUnsichtbarer = await welt.AendertAsync(welt.Mi, unsichtbar, Felder("", labels: ["ui"]));

        Assert.That(faellig, Is.EqualTo(new Aenderungsergebnis.FeldUngueltig(Feldgrund.FaelligUngueltig)));
        Assert.That(titel, Is.EqualTo(new Aenderungsergebnis.FeldUngueltig(Feldgrund.TitelUngueltig)));
        Assert.That(labels, Is.EqualTo(new Aenderungsergebnis.FeldUngueltig(Feldgrund.LabelsUngueltig)));
        Assert.That(beschreibung, Is.EqualTo(new Aenderungsergebnis.AenderungUngueltig(Beschreibungsgrund.UngueltigesZeichen)));
        Assert.That(anUnsichtbarer, Is.EqualTo(titel), "Formfehler hängen nicht von der Aufgabe ab (B1)");
        Assert.That(await welt.AbtastungAsync(welt.Login), Is.EqualTo(vorher));
        Assert.That(await welt.HistorieAsync(welt.Login), Is.Empty);
        Assert.That(welt.Meldungen(), Is.Empty);
    }

    [Test]
    public async Task K3_KL2_Wenn_die_gesetzte_Klasse_nicht_mehr_gefuehrt_wird_dann_bleibt_sie_unveraendert_mitgeschickt_und_jede_andere_Schreibung_ist_unbekannt()
    {
        await using var welt = await Felderwelt.AnlegenAsync();
        var zweite = await welt.Lese.LegeAnAsync(welt.Lese.Entwicklung, "Rechnung prüfen", "Zu erledigen");
        Geaendert(await welt.AendertAsync(welt.Mi, welt.Login, Felder(klasse: new Feldwert("bug"))));
        await welt.EntferneKlasseAsync("bug");

        var titelMitAlterKlasse = await welt.AendertAsync(welt.Mi, welt.Login, Felder("Neu", new Feldwert("bug")));
        var grossGeschrieben = await welt.AendertAsync(welt.Mi, welt.Login, Felder(klasse: new Feldwert("BUG")));
        var mitLeerzeichen = await welt.AendertAsync(welt.Mi, welt.Login, Felder(klasse: new Feldwert("bug ")));
        var anDerZweiten = await welt.AendertAsync(welt.Mi, zweite, Felder("Neu", new Feldwert("bug")));
        var unbekannt = await welt.AendertAsync(welt.Mi, zweite, Felder(klasse: new Feldwert("xyz")));

        var bild = Geaendert(titelMitAlterKlasse);
        Assert.That((bild.Kopf.Titel, bild.Felder.Klasse?.Schluessel, bild.Felder.Klasse?.Bezeichnung), Is.EqualTo(("Neu", "bug", (string?)null)),
            "ohne Bezeichnung und Farbe, weil kein Board sie mehr führt");
        Assert.That(new[] { grossGeschrieben, mitLeerzeichen, anDerZweiten, unbekannt }, Is.All.TypeOf<Aenderungsergebnis.KlasseUnbekannt>());
        Assert.That((await welt.HistorieAsync(welt.Login)).Select(zeile => zeile.Split('|')[0]), Is.EqualTo(new[] { "aufgabe.klasse", "aufgabe.titel" }));
        Assert.That(await welt.HistorieAsync(zweite), Is.Empty, "nichts halb gespeichert");
    }

    [Test]
    public async Task B1_B2_Wenn_jb_ohne_Recht_oder_mi_an_unsichtbarer_Aufgabe_eine_unbekannte_Klasse_oder_einen_alten_Stand_sendet_dann_Recht_vor_Stand_vor_Klasse()
    {
        await using var welt = await Felderwelt.AnlegenAsync();
        var unsichtbar = await welt.Lese.LegeAnAsync(welt.Lese.Personal, "Gehalt prüfen", "Zu erledigen");
        const string titel = "Gehalt prüfen";

        Aenderungsergebnis[] jb =
        [
            await welt.AendertAsync(welt.Jb, welt.Login, Felder("x")), await welt.AendertAsync(welt.Jb, welt.Login, Felder(klasse: new Feldwert("xyz"))),
            await welt.AendertAsync(welt.Jb, welt.Login, Felder(klasse: new Feldwert("bug"), version: 99)),
            await welt.AendertAsync(welt.Jb, welt.Login, Felder("Login reparieren"))
        ];
        Aenderungsergebnis[] miUnsichtbar =
        [
            await welt.AendertAsync(welt.Mi, unsichtbar, Felder(klasse: new Feldwert("xyz"))), await welt.AendertAsync(welt.Mi, unsichtbar, Felder(titel)),
            await welt.AendertAsync(welt.Mi, unsichtbar, Felder(klasse: new Feldwert("bug"), version: 99)),
            await welt.AendertAsync(welt.Mi, Guid.NewGuid(), Felder(klasse: new Feldwert("xyz")))
        ];
        var veraltetVorKlasse = await welt.AendertAsync(welt.Mi, welt.Login, Felder(klasse: new Feldwert("xyz"), version: 99));

        Assert.That(jb, Is.All.TypeOf<Aenderungsergebnis.OhneBearbeitungsrecht>());
        Assert.That(miUnsichtbar, Is.All.TypeOf<Aenderungsergebnis.AenderungOhneSichtbareAufgabe>(), "nie klasse.unbekannt, 409 oder „unverändert“");
        Assert.That(veraltetVorKlasse, Is.TypeOf<Aenderungsergebnis.StandVeraltet>());
        Assert.That(welt.Klassenfragen, Is.Empty, "die Klasse wird erst nach Sichtbarkeit, Recht und Stand gefragt");
        Assert.That(welt.Meldungen(), Is.Empty);
    }

    [Test]
    public async Task KL3_Wenn_eine_Klasse_geprueft_wird_dann_nur_ueber_die_sichtbaren_nicht_geloeschten_Boards_der_Aufgabe()
    {
        await using var welt = await Felderwelt.AnlegenAsync();
        var archiv = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Lese.Welt, "Archiv");
        await welt.Lese.LegeAuchAufAsync(archiv, "Zu erledigen", welt.Login);
        await welt.Lese.Welt.LoescheBoardAsync(archiv);
        var ohneBoard = await welt.Lese.LegeOhnePlatzAnAsync("Ohne Board");

        Geaendert(await welt.AendertAsync(welt.Mi, welt.Login, Felder(klasse: new Feldwert("bug"))));
        Geaendert(await welt.AendertAsync(welt.Superadmin, welt.Login, Felder(klasse: new Feldwert("feature"))));
        Geaendert(await welt.AendertAsync(welt.Superadmin, ohneBoard, Felder("Neu", new Feldwert("bug"))));

        Assert.That(welt.Klassenfragen[0], Is.EqualTo(new[] { welt.Lese.Entwicklung.Id }), "mi sieht „Personal“ nicht");
        Assert.That(welt.Klassenfragen[1], Is.EquivalentTo(new[] { welt.Lese.Entwicklung.Id, welt.Lese.Personal.Id }), "nie das gelöschte Archiv");
        Assert.That(welt.Klassenfragen[2], Is.Empty, "Aufgabe ohne Board: die Vorgabe gilt (F4)");
    }

    [Test]
    public async Task P1_Wenn_genau_ein_Feld_gesendet_wird_dann_aendert_sich_nur_dieses_samt_Stand()
    {
        await using var welt = await Felderwelt.AnlegenAsync();
        Geaendert(await welt.AendertAsync(welt.Mi, welt.Login,
            Felder("Login absichern", new Feldwert("bug"), ["ui", "Team Web"], new Feldwert("2026-12-24"), beschreibung: "## Plan")));
        var einzeln = new (string Feld, Aenderungsanfrage Anfrage, string[] Spalten)[]
        {
            ("titel", Felder("Anders"), ["Aufgabe.Titel"]),
            ("klasse", Felder(klasse: new Feldwert("feature")), ["Aufgabe.KlasseId"]),
            ("labels", Felder(labels: ["ui"]), ["Labels"]),
            ("faellig", Felder(faellig: new Feldwert("2027-01-02")), ["Aufgabe.Faellig"]),
            ("beschreibung", Felder(beschreibung: "## Anders"), ["Beschreibung"])
        };

        foreach (var (feld, anfrage, spalten) in einzeln)
        {
            var vorher = await welt.AbtastungAsync(welt.Login);
            welt.Lese.Welt.Uhr.Jetzt = welt.Lese.Welt.Uhr.Jetzt.AddMinutes(1);
            Geaendert(await welt.AendertAsync(welt.Superadmin, welt.Login, anfrage));
            var nachher = await welt.AbtastungAsync(welt.Login);

            var geaendert = nachher.Where(spalte => vorher[spalte.Key] != spalte.Value).Select(spalte => spalte.Key)
                .Where(spalte => spalte != "Aufgabe.GeaendertVonBenutzerId");
            Assert.That(geaendert, Is.EquivalentTo(spalten.Concat(["Aufgabe.Version", "Aufgabe.GeaendertAm"])), feld);
        }
    }

    [TestCase(null, "beide")]
    [TestCase(1, "einer")]
    public async Task P2_P8_Wenn_ein_zweiter_Schreiber_zwischen_Sperren_und_Schreiben_kommt_dann_wartet_er_und_kein_Feld_geht_verloren(int? version, string gewinnt)
    {
        await using var welt = await Felderwelt.AnlegenAsync();
        Task<Aenderungsergebnis>? zweiter = null;

        var erster = await welt.AendertAsync(welt.Mi, welt.Login, Felder("Von mi", version: version), async ct =>
        {
            zweiter = welt.AendertAsync(welt.Superadmin, welt.Login, Felder(labels: ["von-sa"], version: version));
            await welt.WarteBisEinSchreiberWartetAsync();
        });
        var ergebnisDesZweiten = await zweiter!;

        Geaendert(erster);
        var gelesen = Aufgabenlesewelt.Gelesen(await welt.Lese.LiestAsync(welt.Superadmin, welt.Login.ToString()));
        if (gewinnt == "beide")
        {
            Geaendert(ergebnisDesZweiten);
            Assert.That((gelesen.Kopf.Titel, string.Join(",", Labels(gelesen)), gelesen.Kopf.Version), Is.EqualTo(("Von mi", "von-sa", 3)),
                "Labels von sa und Titel von mi bleiben, je ein Stand");
            Assert.That(await welt.HistorieAsync(welt.Login), Has.Length.EqualTo(2));
            return;
        }

        Assert.That(ergebnisDesZweiten, Is.TypeOf<Aenderungsergebnis.StandVeraltet>(), "nie beide 200 mit demselben Stand");
        Assert.That((gelesen.Kopf.Titel, Labels(gelesen).Length, gelesen.Kopf.Version), Is.EqualTo(("Von mi", 0, 2)));
    }

    [TestCaseSource(typeof(Labelpaare), nameof(Labelpaare.Alle))]
    public async Task LA4_Wenn_zwei_Labels_nur_fuer_eine_Lesart_gleich_sind_dann_speichert_SQL_Server_genau_die_Liste_der_Anwendung(string erstes,
        string zweites, int labels)
    {
        await using var welt = await Felderwelt.AnlegenAsync();

        var bild = Geaendert(await welt.AendertAsync(welt.Mi, welt.Login, Felder(labels: [erstes, zweites])));
        var gelesen = Aufgabenlesewelt.Gelesen(await welt.Lese.LiestAsync(welt.Mi, welt.Login.ToString()));

        Assert.That(Labels(bild), Has.Length.EqualTo(labels));
        Assert.That(Labels(gelesen), Is.EqualTo(Labels(bild)), "Antwort = Speicher = Rücklesen");
    }

    [Test]
    public async Task LA5_Wenn_nur_die_Schreibung_eines_Labels_wechselt_dann_ist_es_eine_Aenderung_und_der_Speicher_folgt_ohne_Schluesselfehler()
    {
        await using var welt = await Felderwelt.AnlegenAsync();
        Geaendert(await welt.AendertAsync(welt.Mi, welt.Login, Felder(labels: ["ui", "Straße"])));

        var gross = Geaendert(await welt.AendertAsync(welt.Mi, welt.Login, Felder(labels: ["UI", "ｕｉ", "STRASSE"])));
        var umgestellt = Geaendert(await welt.AendertAsync(welt.Mi, welt.Login, Felder(labels: ["STRASSE", "UI"])));

        Assert.That(Labels(gross), Is.EqualTo(new[] { "UI", "ｕｉ", "STRASSE" }));
        Assert.That(Labels(umgestellt), Is.EqualTo(new[] { "STRASSE", "UI" }), "die Reihenfolge ist eine Änderung (F7)");
        Assert.That(umgestellt.Kopf.Version, Is.EqualTo(4));
    }

    // Code-Review #101 (Sollte): gleich viele Labels, anderer Text — der Vergleich darf nicht an der Anzahl enden.
    [Test]
    public async Task F7_Wenn_gleich_viele_Labels_einen_anderen_Text_tragen_dann_ist_es_eine_Aenderung_mit_einer_Historienzeile()
    {
        await using var welt = await Felderwelt.AnlegenAsync();
        Geaendert(await welt.AendertAsync(welt.Mi, welt.Login, Felder(labels: ["ui"])));

        var anders = Geaendert(await welt.AendertAsync(welt.Mi, welt.Login, Felder(labels: ["ux"])));

        Assert.That(Labels(anders), Is.EqualTo(new[] { "ux" }));
        Assert.That(anders.Kopf.Version, Is.EqualTo(3));
        var historie = await welt.HistorieAsync(welt.Login);
        Assert.That(historie.Select(zeile => string.Join('|', zeile.Split('|').Take(3))),
            Is.EqualTo(new[] { "aufgabe.labels|[]|[\"ui\"]", "aufgabe.labels|[\"ui\"]|[\"ux\"]" }));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(4), "je Änderung eine Meldung an beide Boards");
    }

    [Test]
    public async Task FA3_H1_Wenn_die_Uhr_des_Servers_nahe_Mitternacht_steht_dann_ist_die_Faelligkeit_der_gesendete_Tag_und_die_Historie_kennt_keine_Kuerzel()
    {
        await using var welt = await Felderwelt.AnlegenAsync();
        welt.Lese.Welt.Uhr.Jetzt = new DateTimeOffset(2026, 12, 23, 23, 30, 0, TimeSpan.Zero);

        var bild = Geaendert(await welt.AendertAsync(welt.Mi, welt.Login,
            Felder("Login absichern", new Feldwert("bug"), ["ui"], new Feldwert("2026-12-24"))));
        await Datenbank.FuehreAusAsync(welt.Verbindung, """
            UPDATE dbo.Klassenvorgabe
               SET Bezeichnung = N'Defekt'
             WHERE Bezeichnung = N'Fehler';
            """);
        var historie = await welt.HistorieAsync(welt.Login);
        var werte = await Datenbank.LiesWertAsync(welt.Verbindung, $"""
            SELECT STRING_AGG(CAST(CONCAT(ISNULL(AlterWert, N''), N'|', ISNULL(NeuerWert, N'')) AS NVARCHAR(MAX)), N'~')
              FROM dbo.AufgabeEreignis
             WHERE Art IN ('aufgabe.titel', 'aufgabe.klasse', 'aufgabe.labels', 'aufgabe.faellig');
            """);

        Assert.That(bild.Felder.Faellig, Is.EqualTo(new DateOnly(2026, 12, 24)));
        Assert.That(historie[3], Does.StartWith("aufgabe.faellig|<null>|2026-12-24|"));
        Assert.That(historie, Is.EqualTo(await welt.HistorieAsync(welt.Login)), "eine Umbenennung der Klasse ändert keine Historie");
        Assert.That((string)werte!, Does.Not.Contain("kuerzel").And.Not.Contain("slug").And.Not.Contain("schluessel")
            .And.Not.Contain("zustaendige").And.Not.Contain("bug").And.Not.Contain("Fehler"));
    }
}
