using KanbanE.BL.IntegrationTests.Aufgaben.Teilaufgaben;
using System.Text.Json;
using KanbanE.BL.Aufgaben.Ausgliedern;
using KanbanE.BL.Aufgaben.Teilaufgaben;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Ausgliedern;

// B0858 und B0857 (R00088 K1, K2, K6, K8; Angriffsmatrix I0229 K1–K6, T1–T8, H1–H4, S10, S11): der Erfolgsweg gegen SQL Server — was die neue Aufgabe bekommt, was nicht,
// was die Quelle behält und was gemeldet wird.
[TestFixture]
public sealed class TeilaufgabeAusgliedernTests
{
    [Test]
    public async Task K1_Wenn_mi_B_ausgliedert_dann_steht_B_oben_in_Zu_erledigen_mit_Klasse_und_Labels_ohne_alles_andere_und_die_Quelle_behaelt_A_und_C_im_selben_Stand()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (a, b, c) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        welt.Welt.Verteiler.Meldungen.Clear();
        var quelleVorher = await welt.Welt.StandAsync(welt.T1);
        var neueNummer = await welt.NaechsteNummerAsync();

        var ergebnis = await welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 1);

        var neu = Ausgliederungswelt.Ausgegliedert(ergebnis);
        Assert.That((neu.Kreis, neu.Nummer, neu.Titel, neu.Board, neu.Spaltenname), Is.EqualTo(("entwicklung", neueNummer, "B", "entwicklung", "Zu erledigen")));
        Assert.That(neueNummer, Is.EqualTo(3), "Positivkontrolle: die Welt steht auf entwicklung#3");
        Assert.That(await welt.Welt.ZeilenAsync(welt.T1), Is.EqualTo(new[] { $"1|{a}|A|0|1", $"2|{c}|C|0|1" }), "A und C an Stelle 1 und 2, nichts lückenhaft");
        Assert.That(await welt.FelderDerAufgabeAsync(neu.Id), Is.EqualTo("B|-|bug|1|ui,Team Web|0|0|0|0|-"),
            "Titel, keine Beschreibung, Klasse, Labels, Stand 1 — und keine Zuständigen, Signale, Herkunft, Kommentare, Fälligkeit");
        Assert.That(await welt.FelderDerAufgabeAsync(welt.T1), Does.Contain("Marke-Besch-234").And.Contain("|2|1|1|1|2026-12-24"), "Positivkontrolle: die Marken stehen an der Quelle");
        Assert.That(await welt.Welt.StandAsync(welt.T1), Is.EqualTo(quelleVorher), "Stand und „zuletzt geändert“ der Quelle bleiben (S11)");
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT CONCAT(QuelleAufgabeId, '|', TeilaufgabeId, '|', BenutzerId) FROM dbo.AufgabeAusgliederung WHERE AufgabeId = '{neu.Id}';"),
            Is.EqualTo($"{welt.T1}|{b}|{welt.Mi.Id}").IgnoreCase, "genau eine Zeile: Quelle, Teilaufgabe, Benutzer");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeAusgliederung;"), Is.EqualTo(1));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT CONCAT(p.BoardId, '|', s.Name, '|', IIF(p.Position <= 0, 'oben', 'unten')) FROM dbo.Platz p JOIN dbo.Spalte s ON s.Id = p.SpalteId WHERE p.AufgabeId = '{neu.Id}';"),
            Is.EqualTo($"{welt.Entwicklung.Id}|Zu erledigen|oben"), "genau ein Platz, nur auf dem Zielboard");
        var verlaufNeu = await welt.HistorieAllerAsync(neu.Id);
        Assert.That(verlaufNeu.Select(zeile => zeile.Split('|')[0]), Is.EqualTo(new[] { "aufgabe.angelegt", "aufgabe.klasse", "aufgabe.labels", "aufgabe.ausgegliedert" }));
        Assert.That(verlaufNeu[1], Does.StartWith("aufgabe.klasse|-|{\"klasseId\":"));
        Assert.That(verlaufNeu[2], Is.EqualTo("aufgabe.labels|-|[\"ui\",\"Team Web\"]"), "Vorgänger NULL, Labels als Liste");
        Assert.That(verlaufNeu[3], Is.EqualTo($"aufgabe.ausgegliedert|-|{{\"quelleAufgabeId\":\"{welt.T1}\",\"teilaufgabeId\":\"{b}\"}}"));
        var verlaufQuelle = (await welt.Welt.HistorieAsync(welt.T1)).Last();
        Assert.That(verlaufQuelle, Is.EqualTo(
            $"teilaufgabe.entfernt|{{\"teilaufgabeId\":\"{b}\",\"text\":\"B\",\"erledigt\":false,\"version\":1,\"nach\":\"{a}\",\"neueAufgabeId\":\"{neu.Id}\"}}|-|{welt.Mi.Id}|{welt.Mi.EigenePersonId}"),
            "Text und Kennung der neuen Aufgabe, ohne position");
        Assert.That(string.Concat(verlaufNeu) + verlaufQuelle, Does.Not.Contain("position").And.Not.Contain("Marke-").And.Not.Contain("slug").And.Not.Contain("entwicklung"),
            "keine Position, kein Slug, nichts Übernommenes im Verlauf");
        _ = c;
    }

    [Test]
    public async Task K1_H4_Wenn_B_ausgegliedert_wird_dann_geht_je_Board_der_Quelle_eine_Aenderung_und_fuer_das_Ziel_eine_Anlage_nach_dem_Commit_ohne_Inhalt()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, b, _) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        welt.Welt.Verteiler.Meldungen.Clear();

        var neu = Ausgliederungswelt.Ausgegliedert(await welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 1));

        var meldungen = welt.Welt.Verteiler.Meldungen.ToArray();
        Assert.That(meldungen.Select(meldung => meldung.WarSichtbar), Is.All.True, "gemeldet erst nach dem Commit");
        var geaendert = meldungen.Where(meldung => meldung.Ereignis.Art == "aufgabe.geaendert").Select(meldung => (meldung.Ereignis.BoardId, meldung.Ereignis.AufgabeId)).ToArray();
        Assert.That(geaendert, Is.EquivalentTo(new[]
        {
            (welt.Entwicklung.Id, (Guid?)welt.T1), (welt.Personal.Id, (Guid?)welt.T1), (welt.Betrieb.Id, (Guid?)welt.T1)
        }), "je nicht gelöschtem Board der Quelle genau eine, mit der Kennung der Quelle (Archiv ist gelöscht)");
        var angelegt = meldungen.Where(meldung => meldung.Ereignis.Art == "aufgabe.angelegt").Select(meldung => meldung.Ereignis).ToArray();
        Assert.That(angelegt, Has.Length.EqualTo(1));
        Assert.That((angelegt[0].BoardId, angelegt[0].AufgabeId, angelegt[0].SpalteId), Is.EqualTo((welt.Entwicklung.Id, (Guid?)neu.Id, (int?)neu.SpalteId)));
        Assert.That(meldungen, Has.Length.EqualTo(4), "höchstens Boards der Quelle + 1");
    }

    [Test]
    public async Task K2_Wenn_eine_Zielspalte_gewaehlt_ist_dann_steht_die_neue_Aufgabe_oben_in_dieser_Spalte_und_eine_fremde_oder_entfernte_Spalte_ist_unzulaessig()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, b, c) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        var inArbeit = Boardwelt.Spalte(welt.Entwicklung, "In Arbeit").Id;
        var fremdeSpalte = Boardwelt.Spalte(welt.Vertrieb, "In Arbeit").Id;
        var vorher = await welt.BestandAsync();

        var fremd = await welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 1, fremdeSpalte);
        var unbekannt = await welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 1, 999_999);
        Assert.That(fremd, Is.EqualTo(new Ausgliederungsergebnis.UnzulaessigeSpalte(new KanbanE.BL.Aufgaben.Lesen.Aufgabenkennung(welt.T1))));
        Assert.That(unbekannt, Is.EqualTo(fremd), "unbekannt und fremd sind dieselbe Antwort");
        Assert.That(await welt.BestandAsync(), Is.EqualTo(vorher), "nichts geschrieben, keine Nummer verbraucht");

        var neu = Ausgliederungswelt.Ausgegliedert(await welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 1, inArbeit));

        Assert.That((neu.Spaltenname, neu.SpalteId), Is.EqualTo(("In Arbeit", inArbeit)));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT CONCAT(SpalteId, '|', BoardId) FROM dbo.Platz WHERE AufgabeId = '{neu.Id}';"),
            Is.EqualTo($"{inArbeit}|{welt.Entwicklung.Id}"), "die Neuanlage landet nie in einer fremden Spalte");
        await welt.Welt.Lese.Welt.EntferneSpalteAsync(welt.Entwicklung, "In Arbeit");
        var entfernt = await welt.AusgliedernAsync(welt.Mi, welt.T1, c, "entwicklung", 1, inArbeit);
        Assert.That(entfernt, Is.TypeOf<Ausgliederungsergebnis.UnzulaessigeSpalte>(), "M17: eine entfernte Spalte des Zielboards ist unzulässig");
    }

    [Test]
    public async Task K6_T1_Wenn_der_Text_200_oder_500_Codepunkte_hat_dann_ist_der_Titel_gekuerzt_und_die_Beschreibung_der_volle_Text_mit_einer_Historienzeile()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var genau = new string('a', 199) + "b";
        var lang = string.Concat(Enumerable.Repeat("😀", 500));
        var mitLeerraum = "a" + new string(' ', 250) + "b";
        var g = await welt.Welt.LegeAnUndLiesAsync(welt.Mi, welt.T1, genau);
        var l = await welt.Welt.LegeAnUndLiesAsync(welt.Mi, welt.T1, lang);
        var s = await welt.Welt.LegeAnUndLiesAsync(welt.Mi, welt.T1, mitLeerraum.Replace(' ', 'x'));

        var ausGenau = Ausgliederungswelt.Ausgegliedert(await welt.AusgliedernAsync(welt.Mi, welt.T1, g, "entwicklung", 1));
        var ausLang = Ausgliederungswelt.Ausgegliedert(await welt.AusgliedernAsync(welt.Mi, welt.T1, l, "entwicklung", 1));
        var ausLang2 = Ausgliederungswelt.Ausgegliedert(await welt.AusgliedernAsync(welt.Mi, welt.T1, s, "entwicklung", 1));

        Assert.That(ausGenau.Titel, Is.EqualTo(genau));
        Assert.That(await welt.FelderDerAufgabeAsync(ausGenau.Id), Does.StartWith(genau + "|-|"), "200 Codepunkte: keine Beschreibung");
        Assert.That((await welt.HistorieAllerAsync(ausGenau.Id)).Select(zeile => zeile.Split('|')[0]), Does.Not.Contain("aufgabe.beschreibung"));
        Assert.That(ausLang.Titel, Is.EqualTo(string.Concat(Enumerable.Repeat("😀", 199)) + "…"), "199 Codepunkte + „…“ = 200");
        Assert.That(ausLang.Titel.EnumerateRunes().Count(), Is.EqualTo(200));
        Assert.That(await welt.FelderDerAufgabeAsync(ausLang.Id), Does.Contain("|" + lang + "|"), "Beschreibung: der volle Text, 500 Codepunkte");
        var beschreibungen = (await welt.HistorieAllerAsync(ausLang.Id)).Where(zeile => zeile.StartsWith("aufgabe.beschreibung|", StringComparison.Ordinal)).ToArray();
        Assert.That(beschreibungen, Is.EqualTo(new[] { "aufgabe.beschreibung|-|" + lang }), "eine Historienzeile mit dem vollen Text");
        Assert.That(ausLang2.Titel.EnumerateRunes().Count(), Is.EqualTo(200));
        var verlaufQuelle = (await welt.Welt.HistorieAsync(welt.T1)).Where(zeile => zeile.StartsWith("teilaufgabe.entfernt|", StringComparison.Ordinal)).Skip(1).First();
        using var wert = JsonDocument.Parse(verlaufQuelle.Split('|')[1]);
        Assert.That(wert.RootElement.GetProperty("text").GetString(), Is.EqualTo(lang), "der volle Text steht auch im Verlauf der Quelle");
    }

    [Test]
    public async Task K8_Wenn_B_ausgegliedert_wurde_dann_ist_das_Wiederherstellen_ein_Konflikt_und_die_Kennung_fuer_die_Anlage_vergeben()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, b, c) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        Ausgliederungswelt.Ausgegliedert(await welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 1));
        await welt.Welt.EntferneAsync(welt.Mi, welt.T1, [Teilaufgabenwelt.Wunsch(c, 1)]);
        var vorher = await welt.BestandAsync();

        var wiederhergestellt = await welt.Welt.StelleWiederHerAsync(welt.Mi, welt.T1, [b]);
        var anlage = await welt.Welt.LegeAnAsync(welt.Mi, welt.T1, "B", b);

        Assert.That(wiederhergestellt, Is.TypeOf<Teilaufgabenergebnis.Ausgegliedert>());
        Assert.That(anlage, Is.TypeOf<Teilaufgabenergebnis.KennungVergeben>());
        Assert.That(await welt.BestandAsync(), Is.EqualTo(vorher), "keine Duplikat-Teilaufgabe, nichts geschrieben");
        Assert.That(await welt.Welt.StelleWiederHerAsync(welt.Mi, welt.T1, [c]), Is.TypeOf<Teilaufgabenergebnis.Wiederhergestellt>(), "Positivkontrolle: eine nur entfernte kommt zurück");
    }

    [Test]
    public async Task K4_Wenn_der_Superadmin_oder_ein_Bearbeiter_auf_ein_anderes_Board_der_Quelle_ausgliedert_dann_entsteht_die_Aufgabe_dort()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, b, c) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        var g = await welt.Welt.LegeAnUndLiesAsync(welt.Sa, welt.T3, "G");

        var nachPersonal = Ausgliederungswelt.Ausgegliedert(await welt.AusgliedernAsync(welt.Sa, welt.T1, b, "personal", 1));
        var nachBetrieb = Ausgliederungswelt.Ausgegliedert(await welt.AusgliedernAsync(welt.Sa, welt.T1, c, "betrieb", 1));
        var gehalt = Ausgliederungswelt.Ausgegliedert(await welt.AusgliedernAsync(welt.Sa, welt.T3, g, "personal", 1));

        Assert.That((nachPersonal.Board, nachPersonal.Kreis), Is.EqualTo(("personal", "personal")));
        Assert.That(nachBetrieb.Board, Is.EqualTo("betrieb"));
        Assert.That(gehalt.Board, Is.EqualTo("personal"));
        Assert.That(await welt.FelderDerAufgabeAsync(nachPersonal.Id), Does.StartWith("B|-|bug|1|ui,Team Web|"), "Klasse und Labels reisen auch auf ein anderes Board");
    }

    [Test]
    public async Task T6_Wenn_die_Quelle_weder_Klasse_noch_Labels_hat_oder_20_Labels_dann_entsteht_die_Aufgabe_ohne_Zeilen_dafuer_oder_mit_allen_Labels()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var a = await welt.Welt.LegeAnUndLiesAsync(welt.Mi, welt.T2, "A");
        var b = await welt.Welt.LegeAnUndLiesAsync(welt.Mi, welt.T1, "B");
        await welt.Welt.Lese.GibLabelsAsync(welt.T1, 20);

        var ohne = Ausgliederungswelt.Ausgegliedert(await welt.AusgliedernAsync(welt.Mi, welt.T2, a, "entwicklung", 1));
        var mitLabels = Ausgliederungswelt.Ausgegliedert(await welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 1));

        Assert.That((await welt.HistorieAllerAsync(ohne.Id)).Select(zeile => zeile.Split('|')[0]), Is.EqualTo(new[] { "aufgabe.angelegt", "aufgabe.ausgegliedert" }),
            "ohne Klasse und Labels keine Zeilen dafür");
        Assert.That(await welt.FelderDerAufgabeAsync(ohne.Id), Is.EqualTo("A|-|-|1|-|0|0|0|0|-"));
        var labels = (await welt.FelderDerAufgabeAsync(mitLabels.Id)).Split('|')[4].Split(',');
        Assert.That(labels, Has.Length.EqualTo(20), "alle 20 Labels übernommen");
    }

    [Test]
    public async Task T6_E5_Wenn_die_Klasse_der_Quelle_aus_der_Vorgabe_genommen_wurde_dann_wird_sie_trotzdem_uebernommen_und_es_gibt_keinen_Fehler()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, b, _) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        await Datenbank.FuehreAusAsync(welt.Verbindung, "DELETE FROM dbo.Klassenvorgabe;");

        var neu = Ausgliederungswelt.Ausgegliedert(await welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 1));

        Assert.That(await welt.FelderDerAufgabeAsync(neu.Id), Does.StartWith("B|-|bug|1|"), "wie der Bestand sie anzeigt: übernommen, nie 500");
    }

    [Test]
    public async Task T7_Wenn_ein_anderer_Benutzer_ausgliedert_dann_ist_er_Autor_und_die_Zeit_ist_jetzt_nicht_die_der_Quelle()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, b, _) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        var spaeter = new DateTimeOffset(2026, 12, 7, 12, 30, 0, TimeSpan.Zero);
        welt.Welt.StelleUhr(spaeter);

        var neu = Ausgliederungswelt.Ausgegliedert(await welt.AusgliedernAsync(welt.Sa, welt.T1, b, "entwicklung", 1));

        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung,
            $"SELECT CONCAT(AngelegtVonBenutzerId, '|', GeaendertVonBenutzerId, '|', FORMAT(AngelegtAm, 'O')) FROM dbo.Aufgabe WHERE Id = '{neu.Id}';"),
            Is.EqualTo($"{welt.Sa.Id}|{welt.Sa.Id}|{spaeter:O}"), "Benutzer der Sitzung, nicht der Autor der Quelle; Zeit = jetzt");
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT STRING_AGG(CAST(BenutzerId AS NVARCHAR(10)), ',') FROM dbo.AufgabeEreignis WHERE (AufgabeId = '{neu.Id}' AND Art IN ('aufgabe.angelegt', 'aufgabe.ausgegliedert')) OR (AufgabeId = '{welt.T1}' AND Art = 'teilaufgabe.entfernt');"),
            Is.EqualTo($"{welt.Sa.Id},{welt.Sa.Id},{welt.Sa.Id}"));
    }

    [Test]
    public async Task S10_Wenn_die_Quelle_100_Teilaufgaben_hat_oder_die_letzte_ausgegliedert_wird_dann_gelingt_es_und_die_Quelle_nimmt_wieder_100_auf()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        await welt.Welt.FuelleAsync(welt.T1, 100);
        var zeilen = await welt.Welt.ZeilenAsync(welt.T1);
        var erste = Guid.Parse(zeilen[0].Split('|')[1]);
        Assert.That(zeilen, Has.Length.EqualTo(100));

        var neu = Ausgliederungswelt.Ausgegliedert(await welt.AusgliedernAsync(welt.Mi, welt.T1, erste, "entwicklung", 1));
        var wieder = await welt.Welt.LegeAnAsync(welt.Mi, welt.T1, "Hundertste");

        Assert.That(neu.Titel, Is.EqualTo("T1"));
        Assert.That((await welt.Welt.ZeilenAsync(welt.T1)).Length, Is.EqualTo(100), "99 + die neue, Stellen lückenlos 1…100");
        Assert.That(wieder, Is.TypeOf<Teilaufgabenergebnis.Angelegt>(), "die ausgegliederte zählt nicht mehr");
        Assert.That((await welt.Welt.ZeilenAsync(welt.T1)).Select(zeile => zeile.Split('|')[0]), Is.EqualTo(Enumerable.Range(1, 100).Select(zahl => zahl.ToString())));
        var letzte = await welt.Welt.LegeAnUndLiesAsync(welt.Mi, welt.T2, "Einzige");
        Assert.That(Ausgliederungswelt.Ausgegliedert(await welt.AusgliedernAsync(welt.Mi, welt.T2, letzte, "entwicklung", 1)).Titel, Is.EqualTo("Einzige"));
        Assert.That(await welt.Welt.ZeilenAsync(welt.T2), Is.Empty, "die letzte Teilaufgabe: die Liste ist leer");
    }

    [Test]
    public async Task T3_Wenn_der_Altbestand_eine_Zeichenfolge_traegt_die_die_heutige_Titel_oder_Beschreibungsregel_abweist_dann_ist_es_ein_400_ohne_Schreiben_und_kein_Fehler()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var kurz = Guid.NewGuid();
        var lang = Guid.NewGuid();
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            INSERT INTO dbo.AufgabeTeilaufgabe (Id, AufgabeId, Position, Text, AngelegtAm, AngelegtVonBenutzerId, AngelegtVonPersonId, GeaendertAm, GeaendertVonBenutzerId, GeaendertVonPersonId)
                 SELECT v.Id, '{welt.T1}', v.Position, v.Text, SYSDATETIMEOFFSET(), b.Id, b.PersonId, SYSDATETIMEOFFSET(), b.Id, b.PersonId
                   FROM (VALUES ('{kurz}', 1, N'zwei' + NCHAR(10) + N'Zeilen'), ('{lang}', 2, REPLICATE(N'x', 250) + NCHAR(0))) v (Id, Position, Text)
                  CROSS JOIN dbo.Benutzer b
                  WHERE b.Id = {welt.Mi.Id};
            """);
        var vorher = await welt.BestandAsync();

        var ergebnisKurz = await welt.AusgliedernAsync(welt.Mi, welt.T1, kurz, "entwicklung", 1);
        var ergebnisLang = await welt.AusgliedernAsync(welt.Mi, welt.T1, lang, "entwicklung", 1);

        var erwartet = new Ausgliederungsergebnis.TextUngueltig(new KanbanE.BL.Aufgaben.Lesen.Aufgabenkennung(welt.T1));
        Assert.That(ergebnisKurz, Is.EqualTo(erwartet));
        Assert.That(ergebnisLang, Is.EqualTo(erwartet));
        Assert.That(await welt.BestandAsync(), Is.EqualTo(vorher), "nichts geschrieben, keine Nummer verbraucht");
    }

    [Test]
    public async Task S1_Wenn_ein_veralteter_Stand_kommt_dann_ist_es_ein_Konflikt_ohne_Folgen_und_mit_dem_neuen_Stand_gelingt_es()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, b, _) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        await welt.Welt.AendereAsync(welt.Sa, welt.T1, b, new Teilaufgabenaenderung("B2", null, null, 1));
        welt.Welt.Verteiler.Meldungen.Clear();
        var vorher = await welt.BestandAsync();

        var veraltet = await welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 1);

        Assert.That(veraltet, Is.EqualTo(new Ausgliederungsergebnis.Veraltet(new KanbanE.BL.Aufgaben.Lesen.Aufgabenkennung(welt.T1))));
        Assert.That(await welt.BestandAsync(), Is.EqualTo(vorher), "keine Aufgabe, keine Nummer, keine Ereignisse");
        Assert.That(welt.Welt.Verteiler.Meldungen, Is.Empty);
        var neu = Ausgliederungswelt.Ausgegliedert(await welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 2));
        Assert.That(neu.Titel, Is.EqualTo("B2"), "mit Stand 2 gliedert „B2“ aus");
    }

    [Test]
    public async Task S4_Wenn_die_Anfrage_nach_Erfolg_wiederholt_wird_dann_ist_die_Teilaufgabe_weg_und_es_entsteht_keine_zweite_Aufgabe()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, b, _) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        Ausgliederungswelt.Ausgegliedert(await welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 1));
        welt.Welt.Verteiler.Meldungen.Clear();
        var vorher = await welt.BestandAsync();

        var zweites = await welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 1);

        Assert.That(zweites, Is.EqualTo(new Ausgliederungsergebnis.TeilaufgabeNichtGefunden(new KanbanE.BL.Aufgaben.Lesen.Aufgabenkennung(welt.T1))));
        Assert.That(await welt.BestandAsync(), Is.EqualTo(vorher), "keine zweite Aufgabe, keine zweite Zeile, Zähler unverändert");
        Assert.That(welt.Welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task L4_Wenn_die_Quelle_klein_oder_gross_ist_dann_fragt_das_Ausgliedern_gleich_oft_die_Datenbank()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var klein = await welt.Welt.LegeAnUndLiesAsync(welt.Mi, welt.T2, "Klein");
        await welt.Welt.FuelleAsync(welt.T1, 100);
        await welt.Welt.Lese.GibLabelsAsync(welt.T1, 20);
        var gross = Guid.Parse((await welt.Welt.ZeilenAsync(welt.T1))[0].Split('|')[1]);
        using var zaehler = new Befehlszaehler(welt.Verbindung);
        var ohneNebenabfragen = welt.Ausgliedern(verteiler: new LeererEreignisverteiler());

        var vorKlein = zaehler.Stand;
        Ausgliederungswelt.Ausgegliedert(await welt.AusgliedernAsync(welt.Mi, welt.T2, klein, "entwicklung", 1, interactor: ohneNebenabfragen));
        var kleinBefehle = zaehler.Stand - vorKlein;
        var vorGross = zaehler.Stand;
        Ausgliederungswelt.Ausgegliedert(await welt.AusgliedernAsync(welt.Mi, welt.T1, gross, "entwicklung", 1, interactor: ohneNebenabfragen));
        var grossBefehle = zaehler.Stand - vorGross;

        Assert.That(kleinBefehle, Is.GreaterThan(10), "Positivkontrolle: der Zähler zählt");
        Assert.That(grossBefehle - kleinBefehle, Is.InRange(0, 12), $"eine feste Zahl Befehle, nicht je Teilaufgabe, Label oder Verlaufszeile (klein {kleinBefehle}, groß {grossBefehle})");
        Assert.That(grossBefehle, Is.LessThan(60));
    }
}
