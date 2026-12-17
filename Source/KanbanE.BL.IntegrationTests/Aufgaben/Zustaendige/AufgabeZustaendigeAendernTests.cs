using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Zustaendige;
using KanbanE.BL.Benutzerverwaltung.Kuerzelwechsel;
using KanbanE.BL.Benutzerverwaltung.Zustandswechsel;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Zustaendige;

// B0937–B0940 (R00096 K1–K3; Angriffsmatrix I0106 K1, K4, R1–R7, B1–B6, S1–S7, H1–H3, E1–E5) gegen SQL Server mit aufzeichnendem Verteiler;
// Wettläufe deterministisch über Haken, nicht über Threads.
[TestFixture]
public sealed class AufgabeZustaendigeAendernTests
{
    private const string UnerreichbareDatenbank =
        "Server=127.0.0.1,1;Database=keine;User Id=niemand;Password=keins;Connect Timeout=1;TrustServerCertificate=true";

    [Test]
    public async Task K1_S1_H1_H2_H3_B6_Wenn_mi_setzt_wiederholt_ein_zweites_setzt_entfernt_und_wiederholt_dann_rechnet_das_Rechenbeispiel()
    {
        await using var welt = await Zustaendigewelt.AnlegenAsync();
        var mi = welt.Mi;

        var gesetzt = Zustaendigewelt.Geaendert(await welt.SetztAsync(mi, welt.Login, "entw"));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(2), "je Board eine Meldung");
        var wiederholt = Zustaendigewelt.Unveraendert(await welt.SetztAsync(mi, welt.Login, "entw"));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(2), "keine Meldung ohne Änderung");
        var zweite = Zustaendigewelt.Geaendert(await welt.SetztAsync(mi, welt.Login, "ck"));
        var entfernt = Zustaendigewelt.Geaendert(await welt.EntferntAsync(mi, welt.Login, "entw"));
        var nochmal = Zustaendigewelt.Unveraendert(await welt.EntferntAsync(mi, welt.Login, "entw"));

        var antworten = new[] { gesetzt, wiederholt, zweite, entfernt, nochmal };
        Assert.That(antworten.Select(bild => bild.Kopf.Version), Is.EqualTo(new[] { 2, 2, 3, 4, 4 }));
        Assert.That(antworten.Select(Zustaendigewelt.Zustaendige), Is.EqualTo(new[]
        {
            "entw|Entwickler|False,mi|Mira Imhof|False", "entw|Entwickler|False,mi|Mira Imhof|False",
            "ck|Clara Kentner|False,entw|Entwickler|False,mi|Mira Imhof|False", "ck|Clara Kentner|False,mi|Mira Imhof|False",
            "ck|Clara Kentner|False,mi|Mira Imhof|False"
        }), "die Antwort ist die Leseantwort mit Name und stillgelegt");
        Assert.That(await welt.ZustaendigeAsync(welt.Login), Is.EqualTo(new[] { "ck", "mi" }));
        Assert.That(await welt.StandAsync(welt.Login), Is.EqualTo($"4|{Zustaendigewelt.Jetzt:O}|{mi.Id}"));
        var person = $"{mi.Id}|{mi.EigenePersonId}";
        var entw = await welt.PersonIdAsync("entw");
        var ck = await welt.PersonIdAsync("ck");
        Assert.That(await welt.HistorieAsync(welt.Login), Is.EqualTo(new[]
        {
            $"aufgabe.zustaendige|{Zustaendigewelt.Wert(entw)}|<null>|{person}",
            $"aufgabe.zustaendige|{Zustaendigewelt.Wert(ck)}|<null>|{person}",
            $"aufgabe.zustaendige|<null>|{Zustaendigewelt.Wert(entw)}|{person}"
        }), "je Änderung eine Zeile per Primärschlüssel (H1), drei Änderungen = drei Zeilen = drei Sprünge (H2)");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, """
            SELECT COUNT(*)
              FROM dbo.AufgabeEreignis
             WHERE AlterWert LIKE N'%entw%' OR NeuerWert LIKE N'%entw%' OR AlterWert LIKE N'%Clara%' OR NeuerWert LIKE N'%Clara%'
                OR AlterWert LIKE N'%ck%' OR NeuerWert LIKE N'%ck%';
            """), Is.Zero, "kein Kürzel und kein Name in irgendeiner Historienzeile");
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(6));
        Assert.That(welt.Meldungen(), Is.All.EndsWith($"|aufgabe.geaendert|{welt.Login}|sichtbar"), "erst nach dem Commit, nur Kennungen");
        Assert.That(welt.Meldungen().Select(meldung => meldung.Split('|')[0]).Distinct(),
            Is.EquivalentTo(new[] { welt.Lese.Entwicklung.Id.ToString(), welt.Lese.Personal.Id.ToString() }), "B6: je Board der Aufgabe, an kein anderes");
        Assert.That(welt.Meldungen().GroupBy(meldung => meldung).Select(gruppe => gruppe.Count()), Is.All.EqualTo(3), "je Board genau eine je Änderung");
    }

    [Test]
    public async Task K2_P3_P4_Wenn_die_Form_ungueltig_ist_dann_weist_der_Interactor_vor_der_Datenbank_ab_in_beiden_Richtungen()
    {
        var nieErreicht = new AufgabeZustaendigeAendern(UnerreichbareDatenbank, TimeProvider.System, new LeererEreignisverteiler());
        await using var welt = await Zustaendigewelt.AnlegenAsync();
        var benutzer = welt.Mi;
        var ungueltig = new[]
        {
            "MI", "Mi", "ENTW", "Entw", "abcdefghi", "a-", "-a", "_x", "a.b", "", " ", "entw ", " entw", "entw\t", "entw\n", "entw\r\n", "entw ", "entw​",
            "entw\0", "ｅntw", "еntw", "entẃ", "ık", "ſk", "Kk", "%65ntw", "e%256Etw", "entw%2F", "entw?x=1", "entw#x", "e/ntw", "..", ".", "%", "%G1",
            "\ud83d", "\ud83dx", new string('a', 1000)
        };

        foreach (var kuerzel in ungueltig)
        {
            foreach (var richtung in Enum.GetValues<Zustaendigenrichtung>())
            {
                var ergebnis = await nieErreicht.AusfuehrenAsync(benutzer, new Aufgabenkennung(Guid.NewGuid()), kuerzel, richtung);
                Assert.That(ergebnis, Is.TypeOf<Zustaendigenergebnis.KuerzelUngueltig>(), $"{richtung}: {kuerzel}");
            }
        }
    }

    [Test]
    public async Task K2_P3_P4_Wenn_ein_ungueltiges_Kuerzel_fast_wie_ein_vorhandenes_aussieht_dann_bleibt_der_Bestand_unveraendert()
    {
        await using var welt = await Zustaendigewelt.AnlegenAsync();
        Zustaendigewelt.Geaendert(await welt.SetztAsync(welt.Mi, welt.Login, "entw"));
        welt.Verteiler.Meldungen.Clear();
        var vorher = await welt.BestandAsync(welt.Login);
        var vorherZweite = await welt.BestandAsync(welt.Zweite);

        foreach (var kuerzel in new[] { "ENTW", "Entw", "entw ", " entw", "entw\t", "entw\n", "entw\r\n", "entw ", "entw​", "ｅntw", "еntw" })
        {
            Assert.That(await welt.EntferntAsync(welt.Mi, welt.Login, kuerzel), Is.TypeOf<Zustaendigenergebnis.KuerzelUngueltig>(), kuerzel);
            Assert.That(await welt.SetztAsync(welt.Mi, welt.Zweite, kuerzel), Is.TypeOf<Zustaendigenergebnis.KuerzelUngueltig>(), kuerzel);
        }

        Assert.That(await welt.ZustaendigeAsync(welt.Login), Is.EqualTo(new[] { "entw", "mi" }), "P3: entw mit Leerraum nimmt entw nie weg");
        Assert.That(await welt.BestandAsync(welt.Login), Is.EqualTo(vorher));
        Assert.That(await welt.BestandAsync(welt.Zweite), Is.EqualTo(vorherZweite));
        Assert.That(welt.Meldungen(), Is.Empty);
        Zustaendigewelt.Geaendert(await welt.EntferntAsync(welt.Mi, welt.Login, "entw"));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(2), "Positivkontrolle: das richtige Kürzel entfernt");
    }

    [Test]
    public async Task R1_R4_Wenn_das_Kuerzel_unbekannt_ist_dann_gilt_unbekannt_in_beiden_Richtungen_und_nie_ein_Praefix_oder_Verwandter()
    {
        await using var welt = await Zustaendigewelt.AnlegenAsync();
        await Datenbank.FuehreAusAsync(welt.Verbindung, "INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm) VALUES (N'entw2', N'Entwickler Zwei', 2, SYSDATETIMEOFFSET());");
        Zustaendigewelt.Geaendert(await welt.SetztAsync(welt.Mi, welt.Login, "entw2"));
        welt.Verteiler.Meldungen.Clear();
        var vorher = await welt.BestandAsync(welt.Login);

        foreach (var kuerzel in new[] { "xy", "ent", "entw3", "e", "a", "1", "entw22" })
        {
            Assert.That(await welt.SetztAsync(welt.Mi, welt.Login, kuerzel), Is.EqualTo(new Zustaendigenergebnis.PersonUnbekannt(new Aufgabenkennung(welt.Login))), kuerzel);
            Assert.That(await welt.EntferntAsync(welt.Mi, welt.Login, kuerzel), Is.TypeOf<Zustaendigenergebnis.PersonUnbekannt>(), kuerzel);
        }

        Assert.That(await welt.ZustaendigeAsync(welt.Login), Is.EqualTo(new[] { "entw2", "mi" }));
        Assert.That(await welt.BestandAsync(welt.Login), Is.EqualTo(vorher));
        Assert.That(welt.Meldungen(), Is.Empty);
        Zustaendigewelt.Geaendert(await welt.SetztAsync(welt.Mi, welt.Login, "entw"));
        Assert.That(await welt.ZustaendigeAsync(welt.Login), Is.EqualTo(new[] { "entw", "entw2", "mi" }), "R4: entw trifft nur entw, nie entw2");
        Zustaendigewelt.Geaendert(await welt.EntferntAsync(welt.Mi, welt.Login, "entw"));
        Assert.That(await welt.ZustaendigeAsync(welt.Login), Is.EqualTo(new[] { "entw2", "mi" }));
    }

    [Test]
    public async Task R2_K3_Wenn_vl_stillgelegt_ist_dann_wird_sie_nie_neu_gesetzt_aber_ein_getragenes_bleibt_lesbar_wiederholbar_und_entfernbar()
    {
        await using var welt = await Zustaendigewelt.AnlegenAsync();
        await welt.GibZustaendigeAsync(welt.Login, "vl");
        await welt.GibZustaendigeAsync(welt.Zweite, "mi");
        await welt.LegeStillAsync("vl");
        var standVorher = await welt.StandAsync(welt.Login);

        var neu = await welt.SetztAsync(welt.Mi, welt.Zweite, "vl");
        var schonGetragen = Zustaendigewelt.Unveraendert(await welt.SetztAsync(welt.Mi, welt.Login, "vl"));
        var nochmal = Zustaendigewelt.Unveraendert(await welt.SetztAsync(welt.Mi, welt.Login, "vl"));

        Assert.That(neu, Is.EqualTo(new Zustaendigenergebnis.PersonStillgelegt(new Aufgabenkennung(welt.Zweite))));
        Assert.That(Zustaendigewelt.Zustaendige(schonGetragen), Is.EqualTo("mi|Mira Imhof|False,vl|Vincent Lohr|True"), "stillgelegt: true in der Leseantwort");
        Assert.That(Zustaendigewelt.Zustaendige(nochmal), Is.EqualTo(Zustaendigewelt.Zustaendige(schonGetragen)));
        Assert.That(await welt.StandAsync(welt.Login), Is.EqualTo(standVorher), "unverändert: Stand, Zeit, Handelnder");
        Assert.That(welt.Meldungen(), Is.Empty);
        Assert.That(await welt.ZustaendigeAsync(welt.Zweite), Is.EqualTo(new[] { "mi" }));

        var entfernt = Zustaendigewelt.Geaendert(await welt.EntferntAsync(welt.Mi, welt.Login, "vl"));
        var danach = await welt.SetztAsync(welt.Mi, welt.Login, "vl");

        Assert.That(entfernt.Kopf.Version, Is.EqualTo(2));
        Assert.That(Zustaendigewelt.Zustaendige(entfernt), Is.EqualTo("mi|Mira Imhof|False"));
        Assert.That(danach, Is.TypeOf<Zustaendigenergebnis.PersonStillgelegt>(), "danach nie wieder zuständig");
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(2));
    }

    [Test]
    public async Task K3_Wenn_mi_die_letzte_Zustaendige_entfernt_dann_ist_die_Aufgabe_ohne_Zustaendige_gueltig()
    {
        await using var welt = await Zustaendigewelt.AnlegenAsync();

        var leer = Zustaendigewelt.Geaendert(await welt.EntferntAsync(welt.Mi, welt.Login, "mi"));
        var wieder = Zustaendigewelt.Geaendert(await welt.SetztAsync(welt.Mi, welt.Login, "mi"));

        Assert.That(leer.Zustaendige.Zustaendigenanzahl, Is.Zero);
        Assert.That(leer.Kopf.Version, Is.EqualTo(2));
        Assert.That(wieder.Kopf.Version, Is.EqualTo(3));
    }

    [Test]
    public async Task R3_Wenn_der_Superadmin_das_Kuerzel_pk_in_pa_wechselt_dann_ist_pk_unbekannt_in_beiden_Richtungen_und_nie_umgeleitet()
    {
        await using var welt = await Zustaendigewelt.AnlegenAsync();
        Zustaendigewelt.Geaendert(await welt.SetztAsync(welt.Mi, welt.Login, "pk"));
        welt.Verteiler.Meldungen.Clear();

        var wechsel = await new KuerzelAendern(welt.Verbindung, welt.Lese.Welt.Uhr).AendereAsync(welt.Superadmin, "pk", "pa", true, default);

        Assert.That(wechsel, Is.TypeOf<Kuerzelaenderung.Gewechselt>());
        var vorher = await welt.BestandAsync(welt.Login);
        Assert.That(await welt.SetztAsync(welt.Mi, welt.Zweite, "pk"), Is.TypeOf<Zustaendigenergebnis.PersonUnbekannt>());
        Assert.That(await welt.EntferntAsync(welt.Mi, welt.Login, "pk"), Is.TypeOf<Zustaendigenergebnis.PersonUnbekannt>());
        Assert.That(await welt.ZustaendigeAsync(welt.Login), Is.EqualTo(new[] { "mi", "pa" }), "die Zuständigkeit bleibt an der Person, jetzt unter pa");
        Assert.That(await welt.BestandAsync(welt.Login), Is.EqualTo(vorher));
        Zustaendigewelt.Geaendert(await welt.SetztAsync(welt.Mi, welt.Zweite, "pa"));
        Assert.That(await welt.ZustaendigeAsync(welt.Zweite), Is.EqualTo(new[] { "pa" }));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Person WHERE Kuerzel = N'pk';"), Is.Zero, "nichts wurde angelegt");
    }

    [Test]
    public async Task R5_Wenn_mi_beliebige_nicht_stillgelegte_Personen_setzt_dann_gelingt_es_und_gibt_der_Person_keine_Sicht()
    {
        await using var welt = await Zustaendigewelt.AnlegenAsync();

        foreach (var kuerzel in new[] { "entw", "ck", "jb", "acht8888", "sa" })
        {
            Zustaendigewelt.Geaendert(await welt.SetztAsync(welt.Mi, welt.Login, kuerzel));
        }

        Assert.That(await welt.ZustaendigeAsync(welt.Login), Is.EqualTo(new[] { "acht8888", "ck", "entw", "jb", "mi", "sa" }));
        Zustaendigewelt.Geaendert(await welt.SetztAsync(welt.Superadmin, welt.Gehalt, "jb"));
        var lesen = new AufgabeLesen(welt.Verbindung, TimeProvider.System);
        Assert.That(await lesen.AusfuehrenAsync(welt.Jb, welt.Gehalt.ToString()), Is.TypeOf<Aufgabenleseergebnis.KeineSichtbareAufgabe>(),
            "die Zuständigkeit gibt jb keine Sicht auf eine Aufgabe, die jb nicht sehen darf");
    }

    [Test]
    public async Task R6_Wenn_viele_nie_vergebene_Kuerzel_gesetzt_oder_entfernt_werden_dann_entsteht_keine_Person_und_keine_Zeile()
    {
        await using var welt = await Zustaendigewelt.AnlegenAsync();
        var personen = await welt.ZeilenAsync("dbo.Person");
        var zeilen = await welt.ZeilenAsync("dbo.AufgabeZustaendige");

        for (var nummer = 1; nummer <= 1000; nummer++)
        {
            var kuerzel = $"x{nummer:0000}";
            Assert.That(await welt.SetztAsync(welt.Mi, welt.Login, kuerzel), Is.TypeOf<Zustaendigenergebnis.PersonUnbekannt>(), kuerzel);
            if (nummer % 10 == 0)
            {
                Assert.That(await welt.EntferntAsync(welt.Mi, welt.Login, kuerzel), Is.TypeOf<Zustaendigenergebnis.PersonUnbekannt>(), kuerzel);
            }
        }

        Assert.That(await welt.ZeilenAsync("dbo.Person"), Is.EqualTo(personen));
        Assert.That(await welt.ZeilenAsync("dbo.AufgabeZustaendige"), Is.EqualTo(zeilen));
        Assert.That(await welt.StandAsync(welt.Login), Does.StartWith("1|"));
        Assert.That(welt.Meldungen(), Is.Empty);
    }

    [Test]
    public async Task R7_B1_B2_Wenn_jb_ohne_Recht_oder_mi_ohne_Sicht_aendert_dann_ist_die_Antwort_vom_Kuerzel_unabhaengig()
    {
        await using var welt = await Zustaendigewelt.AnlegenAsync();
        await welt.GibZustaendigeAsync(welt.Zweite, "vl");
        await welt.LegeStillAsync("vl");
        var archiv = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Lese.Welt, "Archiv");
        await welt.Lese.Welt.GewaehreAsync(archiv, welt.Mi, 2);
        var imArchiv = await welt.Lese.LegeAnAsync(archiv, "Archiviert", "Zu erledigen");
        await welt.Lese.Welt.LoescheBoardAsync(archiv);
        var kuerzel = new[] { "xy", "entw", "vl", "ck" };
        var unsichtbar = new List<(string, Zustaendigenergebnis)>();
        foreach (var aufgabe in new[] { welt.Gehalt, Guid.NewGuid(), imArchiv })
        {
            foreach (var eintrag in kuerzel)
            {
                unsichtbar.Add(($"setzen {eintrag}", await welt.SetztAsync(welt.Mi, aufgabe, eintrag)));
                unsichtbar.Add(($"entfernen {eintrag}", await welt.EntferntAsync(welt.Mi, aufgabe, eintrag)));
            }
        }

        var ohneRecht = new List<(string, Zustaendigenergebnis)>();
        foreach (var eintrag in kuerzel)
        {
            ohneRecht.Add(($"setzen {eintrag}", await welt.SetztAsync(welt.Jb, welt.Zweite, eintrag)));
            ohneRecht.Add(($"entfernen {eintrag}", await welt.EntferntAsync(welt.Jb, welt.Zweite, eintrag)));
        }

        Assert.That(unsichtbar.Where(eintrag => eintrag.Item2 is not Zustaendigenergebnis.ZustaendigeOhneSichtbareAufgabe).Select(eintrag => eintrag.Item1), Is.Empty,
            "R7/B2: an Unsichtbarem immer dieselbe Antwort, nie unbekannt, stillgelegt oder unverändert");
        Assert.That(ohneRecht.Where(eintrag => eintrag.Item2 is not Zustaendigenergebnis.OhneBearbeitungsrecht).Select(eintrag => eintrag.Item1), Is.Empty,
            "R7/B1: ohne Recht immer 403, nie 400");
        Assert.That(welt.Meldungen(), Is.Empty);
        Assert.That(await welt.ZustaendigeAsync(welt.Zweite), Is.EqualTo(new[] { "vl" }));
        Assert.That(await welt.ZustaendigeAsync(welt.Gehalt), Is.Empty);
    }

    [Test]
    public async Task B3_B4_Wenn_Recht_auf_irgendeinem_Board_genuegt_und_der_Superadmin_ohne_Recht_aendert_dann_wirken_die_Aufrufe_an_allen_Boards_der_Aufgabe()
    {
        await using var welt = await Zustaendigewelt.AnlegenAsync();
        var lesbar = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Lese.Welt, "Nurlesen");
        await welt.Lese.Welt.GewaehreAsync(lesbar, welt.Mi, 1);
        var nurLesbar = await welt.Lese.LegeAnAsync(lesbar, "Nur lesbar", "Zu erledigen");
        var auchBearbeitbar = await welt.Lese.LegeAnAsync(lesbar, "Auf zwei Boards", "Zu erledigen");
        await welt.Lese.LegeAuchAufAsync(welt.Lese.Entwicklung, "Zu erledigen", auchBearbeitbar);

        Zustaendigewelt.Geaendert(await welt.SetztAsync(welt.Mi, auchBearbeitbar, "entw"));
        Assert.That(welt.Meldungen().Select(meldung => meldung.Split('|')[0]),
            Is.EquivalentTo(new[] { lesbar.Id.ToString(), welt.Lese.Entwicklung.Id.ToString() }), "B3: Meldung an beide Boards");
        welt.Verteiler.Meldungen.Clear();
        Assert.That(await welt.SetztAsync(welt.Mi, nurLesbar, "entw"), Is.TypeOf<Zustaendigenergebnis.OhneBearbeitungsrecht>(), "B3: nur lesen = 403");
        Assert.That(await welt.EntferntAsync(welt.Mi, nurLesbar, "entw"), Is.TypeOf<Zustaendigenergebnis.OhneBearbeitungsrecht>());

        Zustaendigewelt.Geaendert(await welt.SetztAsync(welt.Superadmin, welt.Gehalt, "entw"));
        Zustaendigewelt.Geaendert(await welt.SetztAsync(welt.Superadmin, welt.Zweite, "entw"));
        Zustaendigewelt.Geaendert(await welt.EntferntAsync(welt.Superadmin, welt.Gehalt, "entw"));
        Assert.That(welt.Meldungen().Select(meldung => meldung.Split('|')[0]),
            Is.EqualTo(new[] { welt.Lese.Personal.Id.ToString(), welt.Lese.Entwicklung.Id.ToString(), welt.Lese.Personal.Id.ToString() }), "B4: Superadmin ohne Recht an allen");
        Assert.That(await welt.HistorieAsync(welt.Gehalt), Has.Length.EqualTo(2));
    }

    [Test]
    public async Task B5_Wenn_das_Recht_nach_dem_Sperren_entzogen_wird_dann_gilt_der_Stand_nach_der_Sperre()
    {
        await using var welt = await Zustaendigewelt.AnlegenAsync();
        var haken = new Zustaendigenhaken(NachDerSperre: async _ => await welt.Lese.Welt.EntziehAsync(welt.Lese.Entwicklung, welt.Mi));
        var vorher = await welt.BestandAsync(welt.Zweite);

        var ergebnis = await welt.SetztAsync(welt.Mi, welt.Zweite, "entw", haken);

        Assert.That(ergebnis, Is.TypeOf<Zustaendigenergebnis.ZustaendigeOhneSichtbareAufgabe>(), "entzogen heißt unsichtbar: nichts geschrieben");
        Assert.That(await welt.BestandAsync(welt.Zweite), Is.EqualTo(vorher));
        Assert.That(welt.Meldungen(), Is.Empty);
    }

    [Test]
    public async Task S2_Wenn_die_Aufgabe_20_Zustaendige_traegt_dann_ist_die_21_zu_viel_und_eine_getragene_bleibt_unveraendert()
    {
        await using var welt = await Zustaendigewelt.AnlegenAsync();
        await welt.Lese.GibZustaendigeAsync(welt.Zweite, 19);
        Zustaendigewelt.Geaendert(await welt.SetztAsync(welt.Mi, welt.Zweite, "entw"));
        var standVoll = await welt.BestandAsync(welt.Zweite);

        var einundzwanzigste = await welt.SetztAsync(welt.Mi, welt.Zweite, "ck");
        var gestillt = await welt.SetztAsync(welt.Mi, welt.Zweite, "entw");
        await welt.LegeStillAsync("z001");
        var stillgelegteGetragene = await welt.SetztAsync(welt.Mi, welt.Zweite, "z001");
        var stillgelegteNeue = await welt.SetztAsync(welt.Mi, welt.Zweite, "vl");
        await welt.LegeStillAsync("vl");
        var stillgelegteNeueNachher = await welt.SetztAsync(welt.Mi, welt.Zweite, "vl");

        Assert.That(einundzwanzigste, Is.EqualTo(new Zustaendigenergebnis.ZuVieleZustaendige(new Aufgabenkennung(welt.Zweite))));
        Zustaendigewelt.Unveraendert(gestillt);
        Zustaendigewelt.Unveraendert(stillgelegteGetragene);
        Assert.That(stillgelegteNeue, Is.TypeOf<Zustaendigenergebnis.ZuVieleZustaendige>());
        Assert.That(stillgelegteNeueNachher, Is.TypeOf<Zustaendigenergebnis.PersonStillgelegt>(), "E5: getragen vor stillgelegt vor Grenze");
        Assert.That(await welt.ZustaendigeAsync(welt.Zweite), Has.Length.EqualTo(20));
        Assert.That(await welt.BestandAsync(welt.Zweite), Is.EqualTo(standVoll));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(1), "nur das Setzen der 20.");
        Zustaendigewelt.Geaendert(await welt.EntferntAsync(welt.Mi, welt.Zweite, "z002"));
        Zustaendigewelt.Geaendert(await welt.SetztAsync(welt.Mi, welt.Zweite, "ck"));
    }

    [Test]
    public async Task S3_Wenn_zwei_Schreiber_beide_die_20_Zustaendige_setzen_wollen_dann_gelingt_genau_einer()
    {
        await using var welt = await Zustaendigewelt.AnlegenAsync();
        await welt.Lese.GibZustaendigeAsync(welt.Zweite, 19);
        Task<Zustaendigenergebnis>? zweiter = null;
        var haken = new Zustaendigenhaken(VorDemSchreiben: async _ =>
        {
            zweiter = welt.SetztAsync(welt.Superadmin, welt.Zweite, "ck");
            await welt.WarteBisBlockiertOderFertigAsync(zweiter);
        });

        var erster = await welt.SetztAsync(welt.Mi, welt.Zweite, "entw", haken);
        var ergebnisZweiter = await zweiter!;

        Zustaendigewelt.Geaendert(erster);
        Assert.That(ergebnisZweiter, Is.TypeOf<Zustaendigenergebnis.ZuVieleZustaendige>());
        Assert.That(await welt.ZustaendigeAsync(welt.Zweite), Has.Length.EqualTo(20), "nie 21");
        Assert.That(await welt.HistorieAsync(welt.Zweite), Has.Length.EqualTo(1));
    }

    [Test]
    public async Task S4_Wenn_zwei_dieselbe_Person_gleichzeitig_setzen_dann_eine_Zeile_ein_Stand_eine_Historienzeile()
    {
        await using var welt = await Zustaendigewelt.AnlegenAsync();
        Task<Zustaendigenergebnis>? zweiter = null;
        var haken = new Zustaendigenhaken(VorDemSchreiben: async _ =>
        {
            zweiter ??= welt.SetztAsync(welt.Superadmin, welt.Login, "ck");
            await welt.WarteBisBlockiertOderFertigAsync(zweiter);
        });

        var erster = await welt.SetztAsync(welt.Mi, welt.Login, "ck", haken);
        var ergebnisZweiter = await zweiter!;

        Zustaendigewelt.Geaendert(erster);
        Zustaendigewelt.Unveraendert(ergebnisZweiter);
        Assert.That(await welt.ZustaendigeAsync(welt.Login), Is.EqualTo(new[] { "ck", "mi" }));
        Assert.That(await welt.StandAsync(welt.Login), Does.StartWith("2|"));
        Assert.That(await welt.HistorieAsync(welt.Login), Has.Length.EqualTo(1));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(2));
    }

    [Test]
    public async Task S4_Wenn_zwei_dieselbe_Person_gleichzeitig_entfernen_oder_setzen_und_entfernen_dann_stimmt_die_Historie_mit_dem_Endzustand()
    {
        await using var welt = await Zustaendigewelt.AnlegenAsync();
        Task<Zustaendigenergebnis>? zweiter = null;
        var entfernenZweimal = new Zustaendigenhaken(VorDemSchreiben: async _ =>
        {
            zweiter ??= welt.EntferntAsync(welt.Superadmin, welt.Login, "mi");
            await welt.WarteBisBlockiertOderFertigAsync(zweiter);
        });

        var erster = await welt.EntferntAsync(welt.Mi, welt.Login, "mi", entfernenZweimal);
        var ergebnisZweiter = await zweiter!;

        Zustaendigewelt.Geaendert(erster);
        Zustaendigewelt.Unveraendert(ergebnisZweiter);
        Assert.That(await welt.StandAsync(welt.Login), Does.StartWith("2|"));
        zweiter = null;
        var setzenUndEntfernen = new Zustaendigenhaken(VorDemSchreiben: async _ =>
        {
            zweiter ??= welt.EntferntAsync(welt.Superadmin, welt.Login, "ck");
            await welt.WarteBisBlockiertOderFertigAsync(zweiter);
        });
        var setzen = await welt.SetztAsync(welt.Mi, welt.Login, "ck", setzenUndEntfernen);
        var entfernen = await zweiter!;

        Zustaendigewelt.Geaendert(setzen);
        Zustaendigewelt.Geaendert(entfernen);
        Assert.That(await welt.ZustaendigeAsync(welt.Login), Is.Empty, "die Reihenfolge der Sperre: zuerst setzen, dann entfernen");
        Assert.That(await welt.StandAsync(welt.Login), Does.StartWith("4|"));
        Assert.That(await welt.HistorieAsync(welt.Login), Has.Length.EqualTo(3), "H2: Stand + 1 je tatsächlicher Änderung");
    }

    [Test]
    public async Task S5_Wenn_ein_Setzen_und_ein_PATCH_mit_Version_gleichzeitig_laufen_dann_gibt_es_genau_eine_Reihenfolge_ohne_verlorenes_Update()
    {
        await using var welt = await Zustaendigewelt.AnlegenAsync();
        var aendern = new AufgabeAendern(welt.Verbindung, welt.Lese.Welt.Uhr, welt.Verteiler);
        var anfrage = new Aenderungsanfrage("Neue Beschreibung", 1);
        Task<Aenderungsergebnis>? patch = null;
        var setzenZuerst = new Zustaendigenhaken(VorDemSchreiben: async _ =>
        {
            patch = aendern.AusfuehrenAsync(welt.Mi, new Aufgabenkennung(welt.Login), anfrage);
            await welt.WarteBisBlockiertOderFertigAsync(patch);
        });

        var gesetzt = await welt.SetztAsync(welt.Mi, welt.Login, "ck", setzenZuerst);
        var abgewiesen = await patch!;

        Zustaendigewelt.Geaendert(gesetzt);
        Assert.That(abgewiesen, Is.TypeOf<Aenderungsergebnis.StandVeraltet>(), "das Setzen kam zuerst: der PATCH mit Version 1 ist veraltet");
        Assert.That(await welt.StandAsync(welt.Login), Does.StartWith("2|"));

        Task<Zustaendigenergebnis>? setzen = null;
        var patchZuerst = new Aenderungshaken(async _ =>
        {
            setzen = welt.SetztAsync(welt.Mi, welt.Zweite, "ck");
            await welt.WarteBisBlockiertOderFertigAsync(setzen);
        }, null);
        var angewendet = await new AufgabeAendern(welt.Verbindung, welt.Lese.Welt.Uhr, welt.Verteiler, patchZuerst)
            .AusfuehrenAsync(welt.Mi, new Aufgabenkennung(welt.Zweite), anfrage);
        var danach = await setzen!;

        Assert.That(angewendet, Is.TypeOf<Aenderungsergebnis.AufgabeGeaendert>());
        Assert.That(Zustaendigewelt.Geaendert(danach).Kopf.Version, Is.EqualTo(3), "das Setzen kam danach und zählt auf dem Stand des PATCH");
        Assert.That(await welt.ZustaendigeAsync(welt.Zweite), Is.EqualTo(new[] { "ck" }));
        Assert.That(await welt.HistorieAsync(welt.Zweite), Has.Length.EqualTo(1));
    }

    [Test]
    public async Task S6_Wenn_der_Superadmin_zwischen_Aufloesen_und_Schreiben_stilllegt_dann_wartet_das_Stilllegen_und_die_Zustaendigkeit_gilt_vorher()
    {
        await using var welt = await Zustaendigewelt.AnlegenAsync();
        Task<Zustandssetzung>? stilllegen = null;
        var haken = new Zustaendigenhaken(NachDerAufloesung: async _ =>
        {
            stilllegen = Task.Run(() => new PersonZustandSetzen(welt.Verbindung, welt.Lese.Welt.Uhr).AusfuehrenAsync(welt.Superadmin, "ck", "stillgelegt", default));
            await welt.WarteBisBlockiertOderFertigAsync(stilllegen);
        });

        var ergebnis = await welt.SetztAsync(welt.Mi, welt.Login, "ck", haken);
        var stillgelegt = await stilllegen!;

        Zustaendigewelt.Geaendert(ergebnis);
        Assert.That(stillgelegt, Is.TypeOf<Zustandssetzung.Gesetzt>());
        Assert.That(await welt.ZustaendigeAsync(welt.Login), Is.EqualTo(new[] { "ck", "mi" }), "gesetzt vor dem Stilllegen");
        var danach = await welt.SetztAsync(welt.Mi, welt.Zweite, "ck");
        Assert.That(danach, Is.TypeOf<Zustaendigenergebnis.PersonStillgelegt>(), "nach dem Stilllegen nie mehr neu");
    }

    [Test]
    public async Task S7_Wenn_nach_der_Historienzeile_ein_Fehler_auftritt_dann_bleiben_Zeile_Stand_und_Historie_und_es_gibt_keine_Meldung()
    {
        await using var welt = await Zustaendigewelt.AnlegenAsync();
        await Datenbank.FuehreAusAsync(welt.Verbindung, """
            CREATE TRIGGER dbo.Haken_NachHistorie ON dbo.AufgabeEreignis AFTER INSERT AS
            BEGIN
                THROW 50099, N'Haken nach der Historienzeile', 1;
            END;
            """);
        var vorher = await welt.BestandAsync(welt.Login);

        var setzen = Assert.ThrowsAsync<SqlException>(() => welt.SetztAsync(welt.Mi, welt.Login, "ck"));
        var entfernen = Assert.ThrowsAsync<SqlException>(() => welt.EntferntAsync(welt.Mi, welt.Login, "mi"));

        Assert.That(setzen!.Number, Is.EqualTo(50099));
        Assert.That(entfernen!.Number, Is.EqualTo(50099));
        Assert.That(await welt.ZustaendigeAsync(welt.Login), Is.EqualTo(new[] { "mi" }));
        Assert.That(await welt.BestandAsync(welt.Login), Is.EqualTo(vorher));
        Assert.That(welt.Meldungen(), Is.Empty);
    }

    [Test]
    public async Task S8_Wenn_die_Aufgabe_zwischen_Sperre_und_Schreiben_ohne_Sicht_wird_dann_gilt_nicht_gefunden_und_nichts_wird_geschrieben()
    {
        await using var welt = await Zustaendigewelt.AnlegenAsync();
        // Die Anlegerin behielte nach dem Löschen des Boards die Sicht (ADR-0123).
        await welt.Lese.Welt.GewaehreAsync(welt.Lese.Personal, welt.Mi, 2);
        var boardGeloescht = false;
        var haken = new Zustaendigenhaken(NachDerSperre: async _ =>
        {
            await welt.Lese.Welt.LoescheBoardAsync(welt.Lese.Personal);
            boardGeloescht = true;
        });
        var vorher = await welt.BestandAsync(welt.Gehalt);

        var ergebnis = await welt.SetztAsync(welt.Mi, welt.Gehalt, "ck", haken);

        Assert.That(boardGeloescht, Is.True);
        Assert.That(ergebnis, Is.TypeOf<Zustaendigenergebnis.ZustaendigeOhneSichtbareAufgabe>());
        Assert.That(await welt.BestandAsync(welt.Gehalt), Is.EqualTo(vorher));
        Assert.That(welt.Meldungen(), Is.Empty);
    }
}
