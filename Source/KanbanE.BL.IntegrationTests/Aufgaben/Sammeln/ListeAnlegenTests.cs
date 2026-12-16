using System.Text;
using System.Text.Json;
using KanbanE.BL.Aufgaben.Sammeln;
using KanbanE.BL.IntegrationTests.Testhilfen;
using static KanbanE.BL.IntegrationTests.Aufgaben.Sammeln.Listenwelt;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Sammeln;

// R00171 (Angriffsmatrix I0096 K1–K5, B1–B3, B10, C1, C2, D1–D6, E1, F1, F3, F5, G1, G2, I2): das Anlegen einer Liste am Interactor — Kontrollpaar zuerst grün,
// dann Recht vor Wert, Zählung vor Datenbank, Form vor Zustand, alles oder nichts, Nummern und Plätze in Zeilenfolge, eine Meldung nach dem Commit.
[TestFixture]
public sealed class ListeAnlegenTests
{
    [Test]
    public async Task K1_Wenn_drei_Zeilen_kommen_dann_stehen_sie_von_oben_in_Zeilenfolge_mit_den_Nummern_1_bis_3_und_einer_Meldung()
    {
        await using var welt = await AnlegenAsync();
        var vorher = await welt.SpalteVonObenAsync(welt.Zuerledigen);
        var nummer0 = await welt.LetzteNummerAsync();

        var ergebnis = Angelegt(await welt.FuehreAusAsync(welt.Mi, welt.Koerper(Texte("A", "B", "C"))));

        Assert.That(ergebnis.Zeilen.Select(zeile => zeile.Titel), Is.EqualTo(new[] { "A", "B", "C" }));
        Assert.That(ergebnis.Zeilen.Select(zeile => zeile.Nummer.Nummer), Is.EqualTo(new[] { nummer0 + 1, nummer0 + 2, nummer0 + 3 }));
        Assert.That(await welt.SpalteVonObenAsync(welt.Zuerledigen), Is.EqualTo(new[] { "A", "B", "C" }.Concat(vorher)), "die erste Zeile liegt ganz oben");
        Assert.That(await welt.LetzteNummerAsync(), Is.EqualTo(nummer0 + 3));
        Assert.That(welt.Verteiler.Meldungen.Select(meldung => (meldung.Art, meldung.Zahl)), Is.EqualTo(new[] { ("aufgaben.angelegt", (int?)3) }));
    }

    [Test]
    public async Task K1_Wenn_angelegt_wird_dann_stehen_je_Aufgabe_Verlauf_Zugang_und_Zustaendige_wie_am_Einzelweg()
    {
        await using var welt = await AnlegenAsync();
        var koerper = welt.Koerper("{\"titel\":\"Fehler\",\"zustaendige\":[\"jb\"],\"klasse\":\"bug\",\"labels\":[\"ui\"],\"faellig\":\"2026-12-24\",\"herkunft\":[\"kd:K1\"]}");

        var ergebnis = Angelegt(await welt.FuehreAusAsync(welt.Mi, koerper));

        var id = ergebnis.Zeilen[0].Id;
        var arten = await welt.Verbindung.LiesArtenAsync(id);
        Assert.That(arten, Does.Contain("aufgabe.angelegt").And.Contain("aufgabe.klasse").And.Contain("aufgabe.labels").And.Contain("aufgabe.faellig").And.Contain("aufgabe.herkunft"));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.AufgabeZustaendige WHERE AufgabeId = '{id}';"), Is.EqualTo(1));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.AufgabeLabel WHERE AufgabeId = '{id}';"), Is.EqualTo(1));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.AufgabeHerkunft WHERE AufgabeId = '{id}';"), Is.EqualTo(1));
    }

    [Test]
    public async Task K4_Wenn_der_Superadmin_anlegt_dann_gelingt_es_wie_am_Einzelweg()
    {
        await using var welt = await AnlegenAsync();

        Angelegt(await welt.FuehreAusAsync(welt.Superadmin, welt.Koerper(Texte("A"))));
    }

    [Test]
    public async Task K5_Wenn_genau_5000_Zeilen_kommen_dann_entstehen_5000_Aufgaben_mit_lueckenlosen_Nummern()
    {
        await using var welt = await AnlegenAsync();
        var nummer0 = await welt.LetzteNummerAsync();

        var ergebnis = Angelegt(await welt.FuehreAusAsync(welt.Mi, welt.Koerper(Zeilen(5000))));

        Assert.That(ergebnis.Zeilen, Has.Count.EqualTo(5000));
        Assert.That(ergebnis.Zeilen.Select(zeile => zeile.Nummer.Nummer), Is.EqualTo(Enumerable.Range(1, 5000).Select(stelle => nummer0 + stelle)));
        Assert.That(await welt.LetzteNummerAsync(), Is.EqualTo(nummer0 + 5000));
    }

    [Test]
    public async Task C1_Wenn_5001_Zeilen_kommen_dann_sammel_zu_gross_ohne_Datenbankaufruf_und_leer_ist_leer()
    {
        await using var welt = await AnlegenAsync();
        using var befehle = new Befehlszaehler(welt.Verbindung);
        var nummer0 = await welt.LetzteNummerAsync();
        var vorher = befehle.Stand;

        var zuViele = await welt.FuehreAusAsync(welt.Mi, welt.Koerper(string.Join(',', Enumerable.Repeat("0", 5001))));
        var leer = await welt.FuehreAusAsync(welt.Mi, welt.Koerper(""));

        Assert.That(zuViele, Is.TypeOf<Listenanlageergebnis.ZuViele>());
        Assert.That(leer, Is.TypeOf<Listenanlageergebnis.Leer>());
        Assert.That(befehle.Stand, Is.EqualTo(vorher), "die Zählung steht vor jedem Datenbankaufruf");
        Assert.That(await welt.LetzteNummerAsync(), Is.EqualTo(nummer0));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [TestCase("{\"board\":\"entwicklung\",\"aufgaben\":[\"A\"],\"aufgaben\":[\"B\"]}", TestName = "C2_Feld_doppelt")]
    [TestCase("{\"board\":\"entwicklung\",\"Aufgaben\":[\"A\"]}", TestName = "C2_Schreibweise")]
    [TestCase("{\"board\":\"entwicklung\",\"aufgaben\":\"A\"}", TestName = "C2_aufgaben_ist_Text")]
    [TestCase("{\"board\":\"entwicklung\",\"zeitpunkt\":\"2020-01-01T00:00:00Z\",\"aufgaben\":[\"A\"]}", TestName = "D1_zeitpunkt")]
    [TestCase("{\"board\":\"entwicklung\",\"beschreibung\":\"x\",\"aufgaben\":[\"A\"]}", TestName = "D1_beschreibung")]
    [TestCase("{\"board\":\"entwicklung\",\"key\":\"k\",\"aufgaben\":[\"A\"]}", TestName = "D1_key")]
    [TestCase("{\"board\":\"entwicklung\",\"schnelleingabe\":true,\"aufgaben\":[\"A\"]}", TestName = "D1_schnelleingabe")]
    [TestCase("{\"board\":\"entwicklung\",\"__proto__\":{},\"aufgaben\":[\"A\"]}", TestName = "D1_proto")]
    [TestCase("{\"Board\":\"entwicklung\",\"aufgaben\":[\"A\"]}", TestName = "D1_Board_gross")]
    [TestCase("[\"A\"]", TestName = "D4_Wurzel_ist_Array")]
    [TestCase("", TestName = "D4_leer")]
    [TestCase("{\"board\":\"entwicklung\",\"aufgaben\":[\"A\"],}", TestName = "D4_Komma_am_Ende")]
    public async Task D_Wenn_die_Wurzel_nicht_stimmt_dann_anfrage_ungueltig_und_nichts_entsteht(string koerper)
    {
        await using var welt = await AnlegenAsync();
        var vorher = await welt.AufgabenAsync();

        var ergebnis = await welt.FuehreAusAsync(welt.Mi, koerper);

        Assert.That(ergebnis, Is.TypeOf<Listenanlageergebnis.AnfrageUngueltig>().Or.TypeOf<Listenanlageergebnis.Leer>());
        Assert.That(await welt.AufgabenAsync(), Is.EqualTo(vorher));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task D4_Wenn_der_Koerper_kein_gueltiges_UTF8_ist_dann_anfrage_ungueltig_ohne_Datenbank()
    {
        await using var welt = await AnlegenAsync();
        using var befehle = new Befehlszaehler(welt.Verbindung);

        var ergebnis = await welt.Anlegen().AusfuehrenAsync(welt.Mi, [0xff, 0xfe, 0x7b, 0x7d]);

        Assert.That(ergebnis, Is.TypeOf<Listenanlageergebnis.AnfrageUngueltig>());
        Assert.That(befehle.Stand, Is.Zero);
    }

    [TestCase("{\"titel\":\"A\",\"board\":\"personal\"}", TestName = "D2_board")]
    [TestCase("{\"titel\":\"A\",\"spalte\":1}", TestName = "D2_spalte")]
    [TestCase("{\"titel\":\"A\",\"id\":\"3f2a9c1e-0000-4000-8000-000000000001\"}", TestName = "D2_id")]
    [TestCase("{\"titel\":\"A\",\"nummer\":1}", TestName = "D2_nummer")]
    [TestCase("{\"titel\":\"A\",\"zeitpunkt\":\"2020-01-01T00:00:00Z\"}", TestName = "D2_zeitpunkt")]
    [TestCase("{\"titel\":\"A\",\"beschreibung\":\"x\"}", TestName = "D2_beschreibung")]
    [TestCase("{\"titel\":\"A\",\"key\":\"x\"}", TestName = "D2_key")]
    [TestCase("{\"Titel\":\"A\"}", TestName = "D2_Titel_gross")]
    [TestCase("{\"titel\":\"A\",\"titel\":\"B\"}", TestName = "D2_titel_doppelt")]
    [TestCase("{\"title\":\"A\"}", TestName = "D2_Schreibfehler")]
    [TestCase("42", TestName = "D3_Zahl")]
    [TestCase("null", TestName = "D3_null")]
    [TestCase("true", TestName = "D3_true")]
    [TestCase("[]", TestName = "D3_Array")]
    [TestCase("[\"A\"]", TestName = "D3_Array_mit_Text")]
    [TestCase("{}", TestName = "D3_leeres_Objekt")]
    [TestCase("{\"titel\":42}", TestName = "D3_titel_Zahl")]
    [TestCase("{\"titel\":null}", TestName = "D3_titel_null")]
    [TestCase("{\"titel\":[\"A\"]}", TestName = "D3_titel_Array")]
    public async Task D_Wenn_ein_Eintrag_nicht_die_Form_hat_dann_anfrage_ungueltig_mit_dem_kleinsten_Index_und_nichts_entsteht(string eintrag)
    {
        await using var welt = await AnlegenAsync();
        var vorher = await welt.AufgabenAsync();
        var nummer0 = await welt.LetzteNummerAsync();

        var ergebnis = await welt.FuehreAusAsync(welt.Mi, welt.Koerper($"\"A\",\"B\",{eintrag},{eintrag}"));

        Assert.That(ergebnis, Is.TypeOf<Listenanlageergebnis.EintragAbgelehnt>());
        var abgelehnt = (Listenanlageergebnis.EintragAbgelehnt)ergebnis;
        Assert.That(abgelehnt.Eintrag, Is.EqualTo(2));
        Assert.That(abgelehnt.Code, Is.AnyOf("anfrage.ungueltig", "titel.ungueltig"));
        Assert.That(await welt.AufgabenAsync(), Is.EqualTo(vorher));
        Assert.That(await welt.LetzteNummerAsync(), Is.EqualTo(nummer0));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [TestCase("a\\nb", TestName = "D5_LF")]
    [TestCase("a\\r\\nb", TestName = "D5_CRLF")]
    [TestCase("a\\u2028b", TestName = "D5_U2028")]
    [TestCase("a\\u0085b", TestName = "D5_U0085")]
    [TestCase("a\\u0000b", TestName = "D5_NUL")]
    [TestCase("a\\tb", TestName = "D5_TAB")]
    [TestCase("a\\u202eb", TestName = "D5_Bidi")]
    [TestCase("   ", TestName = "D5_nur_Leerzeichen")]
    [TestCase("", TestName = "D5_leer")]
    public async Task D5_Wenn_der_Titel_ein_Steuerzeichen_traegt_oder_leer_ist_dann_titel_ungueltig_mit_Index(string titel)
    {
        await using var welt = await AnlegenAsync();

        var ergebnis = await welt.FuehreAusAsync(welt.Mi, welt.Koerper($"\"ok\",\"{titel}\""));

        Assert.That(ergebnis, Is.EqualTo(new Listenanlageergebnis.EintragAbgelehnt(ergebnisBoard(ergebnis), 1, "titel.ungueltig")));
        Assert.That(await welt.AufgabenAsync(), Is.EqualTo(1), "nur „Login reparieren“");
    }

    [Test]
    public async Task D5_Wenn_der_Titel_200_Codepunkte_hat_dann_gilt_er_und_bei_201_nicht_auch_astral_und_NFD_wird_NFC()
    {
        await using var welt = await AnlegenAsync();
        var astral200 = string.Concat(Enumerable.Repeat("😀", 200));
        var astral201 = astral200 + "😀";

        var ok = Angelegt(await welt.FuehreAusAsync(welt.Mi, welt.Koerper(Texte(astral200, "Müller", "ZWJ‍ok"))));
        var zuLang = await welt.FuehreAusAsync(welt.Mi, welt.Koerper(Texte("A", astral201)));

        Assert.That(ok.Zeilen[1].Titel, Is.EqualTo("Müller"), "NFD wird NFC gespeichert");
        Assert.That(zuLang, Is.TypeOf<Listenanlageergebnis.EintragAbgelehnt>().With.Property("Eintrag").EqualTo(1));
    }

    [Test]
    public async Task D6_Wenn_der_Kopf_eine_fremde_oder_falsche_Spalte_nennt_dann_spalte_ungueltig_ohne_Eintrag_und_alle_gleich()
    {
        await using var welt = await AnlegenAsync();
        var fremd = (int)(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT MIN(s.Id) FROM dbo.Spalte s JOIN dbo.Board b ON b.Id = s.BoardId WHERE b.Slug <> 'entwicklung';"))!;
        var antworten = new List<Listenanlageergebnis>();

        foreach (var wert in new[] { fremd.ToString(), "999", "-1", "\"2\"", "2.0" })
        {
            antworten.Add(await welt.FuehreAusAsync(welt.Mi, welt.Koerper(Texte("A"), $"\"spalte\":{wert}")));
        }

        Assert.That(antworten, Has.All.TypeOf<Listenanlageergebnis.KopfAbgelehnt>().With.Property("Code").EqualTo("spalte.ungueltig"));
        Assert.That(antworten.Select(antwort => ((Listenanlageergebnis.KopfAbgelehnt)antwort).Code).Distinct().Count(), Is.EqualTo(1));
        Assert.That(await welt.AufgabenAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task D6_Wenn_die_Spalte_dieses_Boards_genannt_ist_dann_landen_die_Zeilen_dort()
    {
        await using var welt = await AnlegenAsync();
        var spalte = (int)(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT MAX(s.Id) FROM dbo.Spalte s JOIN dbo.Board b ON b.Id = s.BoardId WHERE b.Slug = 'entwicklung';"))!;

        var ergebnis = Angelegt(await welt.FuehreAusAsync(welt.Mi, welt.Koerper(Texte("A", "B"), $"\"spalte\":{spalte}")));

        Assert.That(ergebnis.SpalteId, Is.EqualTo(spalte));
        Assert.That(await welt.SpalteVonObenAsync(spalte), Is.EqualTo(new[] { "A", "B" }));
    }

    [Test]
    public async Task B1_Wenn_der_Benutzer_das_Board_nicht_sieht_dann_ist_jede_Zeilenvariante_404_wie_unbekannt_und_ohne_Nachschlag()
    {
        await using var welt = await AnlegenAsync();
        var gleich = new[]
        {
            Texte("A"), Texte(new string('x', 201)), "42", "{\"titel\":\"A\",\"key\":\"x\"}", "{\"titel\":\"A\",\"klasse\":\"gibt-es-nicht\"}",
            "{\"titel\":\"A\",\"zustaendige\":[\"nobody\"]}"
        };
        using var befehle = new Befehlszaehler(welt.Verbindung);
        var vorher = await welt.AufgabenAsync();

        foreach (var zeilen in gleich)
        {
            var unbekannt = await welt.FuehreAusAsync(welt.Mi, welt.Koerper(zeilen, "\"spalte\":999", "gibt-es-nicht"));
            var unsichtbar = await welt.FuehreAusAsync(welt.Sammel.Felder.Jb with { }, welt.Koerper(zeilen, "\"spalte\":999", "personal"));
            Assert.That(unbekannt, Is.TypeOf<Listenanlageergebnis.OhneSichtbaresBoard>(), zeilen);
            Assert.That(unsichtbar, Is.TypeOf<Listenanlageergebnis.OhneSichtbaresBoard>(), zeilen);
        }

        Assert.That(await welt.AufgabenAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task B2_Wenn_der_Benutzer_nur_lesen_darf_dann_ist_jede_Zeilenvariante_403_und_die_Datenbank_wird_gleich_oft_gefragt()
    {
        await using var welt = await AnlegenAsync();
        var varianten = new[] { Texte("A"), Texte(new string('x', 201)), "42", "{\"titel\":\"A\",\"zeitpunkt\":\"x\"}", "{\"titel\":\"A\",\"klasse\":\"gibt-es-nicht\"}" };
        var zaehlungen = new List<long>();

        foreach (var zeilen in varianten)
        {
            using var befehle = new Befehlszaehler(welt.Verbindung);
            var ergebnis = await welt.FuehreAusAsync(welt.Jb, welt.Koerper(zeilen, "\"spalte\":999\"".TrimEnd('"')));
            zaehlungen.Add(befehle.Stand);
            Assert.That(ergebnis, Is.TypeOf<Listenanlageergebnis.OhneBearbeitungsrecht>(), zeilen);
        }

        Assert.That(zaehlungen.Distinct().Count(), Is.EqualTo(1), "die Zeilen werden vor dem Recht nie gedeutet");
        Assert.That(await welt.AufgabenAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task B3_Wenn_das_Board_fehlt_oder_kein_Text_ist_dann_board_fehlt_oder_anfrage_ungueltig()
    {
        await using var welt = await AnlegenAsync();

        var fehlt = await welt.FuehreAusAsync(welt.Mi, "{\"aufgaben\":[\"A\"]}");
        var leer = await welt.FuehreAusAsync(welt.Mi, "{\"board\":null,\"aufgaben\":[\"A\"]}");
        var array = await welt.FuehreAusAsync(welt.Mi, "{\"board\":[\"entwicklung\",\"personal\"],\"aufgaben\":[\"A\"]}");
        var zahl = await welt.FuehreAusAsync(welt.Mi, "{\"board\":1,\"aufgaben\":[\"A\"]}");

        Assert.That(new[] { fehlt, leer }, Has.All.TypeOf<Listenanlageergebnis.OhneBoard>());
        Assert.That(new[] { array, zahl }, Has.All.TypeOf<Listenanlageergebnis.AnfrageUngueltig>());
        Assert.That(await welt.AufgabenAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task B10_Wenn_das_Board_nach_der_Tuer_geloescht_wird_dann_entsteht_nichts_auf_ihm()
    {
        await using var welt = await AnlegenAsync();
        var haken = new Sammelhaken(null, null, null)
        {
            NachDerTuer = _ => Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.Board SET GeloeschtAm = SYSDATETIMEOFFSET() WHERE Slug = '{welt.Entwicklung}';")
        };

        var ergebnis = await welt.FuehreAusAsync(welt.Mi, welt.Koerper(Texte("A", "B")), haken);

        Assert.That(ergebnis, Is.TypeOf<Listenanlageergebnis.OhneSichtbaresBoard>());
        Assert.That(await welt.AufgabenAsync(), Is.EqualTo(1));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task F3_Wenn_der_Commit_scheitert_dann_steht_nichts_die_Nummer_ist_unverbraucht_und_keine_Meldung_geht_raus()
    {
        await using var welt = await AnlegenAsync();
        var nummer0 = await welt.LetzteNummerAsync();
        var ereignisse0 = await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeEreignis WHERE Art = 'aufgabe.angelegt';");
        var haken = new Sammelhaken(null, null, null) { VorDemCommit = _ => throw new InvalidOperationException("Strom weg") };

        Assert.ThrowsAsync<InvalidOperationException>(() => welt.FuehreAusAsync(welt.Mi, welt.Koerper(Texte("A", "B", "C")), haken));

        Assert.That(await welt.AufgabenAsync(), Is.EqualTo(1));
        Assert.That(await welt.LetzteNummerAsync(), Is.EqualTo(nummer0), "die Reservierung rollt mit zurück: keine Lücke");
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeEreignis WHERE Art = 'aufgabe.angelegt';"), Is.EqualTo(ereignisse0));
    }

    [TestCase(1, TestName = "F3_nach_Block_1")]
    [TestCase(2, TestName = "F3_nach_Block_2")]
    [TestCase(3, TestName = "F3_nach_Block_3")]
    public async Task F3_Wenn_nach_einem_Schreibblock_etwas_wirft_dann_steht_nichts_und_die_Nummern_sind_frei(int block)
    {
        await using var welt = await AnlegenAsync();
        var nummer0 = await welt.LetzteNummerAsync();
        var zustaendige0 = await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeZustaendige;");
        var haken = new Sammelhaken(null, (nummer, _) => nummer == block ? throw new InvalidOperationException("nach Block") : Task.CompletedTask, null);

        Assert.ThrowsAsync<InvalidOperationException>(() => welt.FuehreAusAsync(welt.Mi, welt.Koerper("{\"titel\":\"A\",\"zustaendige\":[\"jb\"],\"labels\":[\"x\"]},\"B\""), haken));

        Assert.That(await welt.AufgabenAsync(), Is.EqualTo(1));
        Assert.That(await welt.LetzteNummerAsync(), Is.EqualTo(nummer0));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeZustaendige;"), Is.EqualTo(zustaendige0));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task F5_Wenn_die_Liste_beim_Fehler_nach_der_Reservierung_endet_dann_vergibt_die_naechste_dieselbe_Nummer()
    {
        await using var welt = await AnlegenAsync();
        var nummer0 = await welt.LetzteNummerAsync();
        var haken = new Sammelhaken(null, null, null) { NachDerReservierung = _ => throw new InvalidOperationException("nach der Reservierung") };
        Assert.ThrowsAsync<InvalidOperationException>(() => welt.FuehreAusAsync(welt.Mi, welt.Koerper(Texte("A", "B")), haken));

        var danach = Angelegt(await welt.FuehreAusAsync(welt.Mi, welt.Koerper(Texte("C"))));

        Assert.That(danach.Zeilen[0].Nummer.Nummer, Is.EqualTo(nummer0 + 1), "keine Lücke");
    }

    [Test]
    public async Task F1_Wenn_Zeile_3_einen_Fehler_hat_dann_steht_nichts_und_der_Kreis_ist_unveraendert()
    {
        await using var welt = await AnlegenAsync();
        var nummer0 = await welt.LetzteNummerAsync();

        var ergebnis = await welt.FuehreAusAsync(welt.Mi, welt.Koerper("\"A\",\"B\",{\"titel\":\"C\",\"klasse\":\"gibt-es-nicht\"},\"D\""));

        Assert.That(ergebnis, Is.TypeOf<Listenanlageergebnis.EintragAbgelehnt>().With.Property("Eintrag").EqualTo(2).And.Property("Code").EqualTo("klasse.unbekannt"));
        Assert.That(await welt.AufgabenAsync(), Is.EqualTo(1));
        Assert.That(await welt.LetzteNummerAsync(), Is.EqualTo(nummer0));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task I2_Wenn_Zeile_1_eine_stillgelegte_Person_und_Zeile_3_einen_Formfehler_hat_dann_gewinnt_die_Form()
    {
        await using var welt = await AnlegenAsync();
        await Datenbank.FuehreAusAsync(welt.Verbindung, "UPDATE dbo.Person SET StillgelegtAm = SYSDATETIMEOFFSET() WHERE Kuerzel = N'jb';");

        var form = await welt.FuehreAusAsync(welt.Mi, welt.Koerper("{\"titel\":\"A\",\"zustaendige\":[\"jb\"]},\"B\",42"));
        var zustand = await welt.FuehreAusAsync(welt.Mi, welt.Koerper("{\"titel\":\"A\",\"zustaendige\":[\"jb\"]},\"B\",\"C\""));
        var unbekannt = await welt.FuehreAusAsync(welt.Mi, welt.Koerper("\"A\",{\"titel\":\"B\",\"zustaendige\":[\"nobody\"]}"));

        Assert.That(form, Is.TypeOf<Listenanlageergebnis.EintragAbgelehnt>().With.Property("Eintrag").EqualTo(2).And.Property("Code").EqualTo("anfrage.ungueltig"));
        Assert.That(zustand, Is.TypeOf<Listenanlageergebnis.EintragAbgelehnt>().With.Property("Eintrag").EqualTo(0).And.Property("Code").EqualTo("zustaendige.stillgelegt"));
        Assert.That(unbekannt, Is.TypeOf<Listenanlageergebnis.EintragAbgelehnt>().With.Property("Eintrag").EqualTo(1).And.Property("Code").EqualTo("zustaendige.unbekannt"));
        Assert.That(await welt.AufgabenAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task K_Wenn_der_Kopf_Zustaendige_nennt_dann_sind_sie_Vorbelegung_und_der_Eintrag_ersetzt_sie_als_Ganzes()
    {
        await using var welt = await AnlegenAsync();

        var ergebnis = Angelegt(await welt.FuehreAusAsync(welt.Mi, welt.Koerper("\"A\",{\"titel\":\"B\",\"zustaendige\":[\"jb\"]},{\"titel\":\"C\",\"zustaendige\":[]}", "\"zustaendige\":[\"mi\"]")));

        string[] Zustaendige(Guid id) => ((string)Datenbank.LiesWertAsync(welt.Verbindung,
            $"SELECT ISNULL(STRING_AGG(p.Kuerzel, ',') WITHIN GROUP (ORDER BY p.Kuerzel), N'') FROM dbo.AufgabeZustaendige z JOIN dbo.Person p ON p.Id = z.PersonId WHERE z.AufgabeId = '{id}';").Result!).Split(',', StringSplitOptions.RemoveEmptyEntries);
        Assert.That(Zustaendige(ergebnis.Zeilen[0].Id), Is.EqualTo(new[] { "mi" }));
        Assert.That(Zustaendige(ergebnis.Zeilen[1].Id), Is.EqualTo(new[] { "jb" }));
        Assert.That(Zustaendige(ergebnis.Zeilen[2].Id), Is.Empty);
    }

    [Test]
    public async Task E1_Wenn_Titel_Sonderzeichen_tragen_dann_werden_sie_woertlich_gespeichert_und_nichts_anderes_veraendert()
    {
        await using var welt = await AnlegenAsync();
        var titel = new[] { "a\"b", "a\\b", "x'; DROP TABLE dbo.Aufgabe;--", "a\",\"x\":1}", "[{\"a\":1}]", "%_[]^", "${x}{{y}}", "}]," };

        var ergebnis = Angelegt(await welt.FuehreAusAsync(welt.Mi, welt.Koerper(Texte(titel))));

        Assert.That(ergebnis.Zeilen.Select(zeile => zeile.Titel), Is.EqualTo(titel));
        foreach (var zeile in ergebnis.Zeilen)
        {
            Assert.That(await welt.Sammel.TitelAsync(zeile.Id), Is.EqualTo(zeile.Titel));
        }

        Assert.That(await welt.AufgabenAsync(), Is.EqualTo(1 + titel.Length));
    }

    [Test]
    public async Task E1_Wenn_ein_Fremdtext_den_Marker_traegt_dann_nennt_keine_Fehlerantwort_ihn()
    {
        await using var welt = await AnlegenAsync();

        var ergebnis = await welt.FuehreAusAsync(welt.Mi, welt.Koerper("{\"titel\":\"Zebrafink\",\"klasse\":\"Zebrafink\"}"));

        Assert.That(JsonSerializer.Serialize(ergebnis, ergebnis.GetType()), Does.Not.Contain("Zebrafink"));
    }

    [Test]
    public async Task E4_Wenn_die_Klasse_unbekannt_ist_dann_klasse_unbekannt_mit_Eintrag()
    {
        await using var welt = await AnlegenAsync();

        var ergebnis = await welt.FuehreAusAsync(welt.Mi, welt.Koerper("{\"titel\":\"A\",\"klasse\":\"kl-zzz\"}"));

        Assert.That(ergebnis, Is.EqualTo(new Listenanlageergebnis.EintragAbgelehnt(ergebnisBoard(ergebnis), 0, "klasse.unbekannt")));
    }

    [Test]
    public async Task E3_Wenn_Zustaendige_Labels_oder_Herkunft_doppelt_sind_dann_entsteht_keine_Verletzung_und_die_Antwort_ist_201()
    {
        await using var welt = await AnlegenAsync();

        var ergebnis = await welt.FuehreAusAsync(welt.Mi, welt.Koerper("{\"titel\":\"A\",\"zustaendige\":[\"jb\",\"jb\"],\"labels\":[\"ui\",\"ui\"]},{\"titel\":\"B\",\"labels\":[\"UI\",\"ui\"],\"herkunft\":[\"kd:1\",\"kd:1\"]}"));

        Angelegt(ergebnis);
        Assert.That(await welt.AufgabenAsync(), Is.EqualTo(3));
    }

    [Test]
    public async Task F5_Wenn_20_Listen_zu_je_10_gleichzeitig_kommen_dann_sind_die_Nummern_1_bis_200_lueckenlos_ohne_Konflikt()
    {
        await using var welt = await AnlegenAsync();
        var nummer0 = await welt.LetzteNummerAsync();

        var ergebnisse = await Task.WhenAll(Enumerable.Range(0, 20).Select(stelle => welt.FuehreAusAsync(welt.Mi, welt.Koerper(Zeilen(10, $"L{stelle}-")))));

        foreach (var ergebnis in ergebnisse)
        {
            var eigene = Angelegt(ergebnis).Zeilen.Select(zeile => zeile.Nummer.Nummer).ToArray();
            Assert.That(eigene, Is.EqualTo(Enumerable.Range(0, 10).Select(stelle => eigene[0] + stelle)), "die Nummern einer Liste sind zusammenhängend und in Zeilenfolge");
        }

        var nummern = ergebnisse.SelectMany(ergebnis => Angelegt(ergebnis).Zeilen.Select(zeile => zeile.Nummer.Nummer)).Order().ToArray();
        Assert.That(nummern, Is.EqualTo(Enumerable.Range(1, 200).Select(stelle => nummer0 + stelle)));
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(20));
    }

    [Test]
    public async Task F5_Wenn_zwei_Listen_gleichzeitig_kommen_dann_mischen_sich_ihre_Plaetze_nicht()
    {
        await using var welt = await AnlegenAsync();

        await Task.WhenAll(Enumerable.Range(0, 6).Select(stelle => welt.FuehreAusAsync(welt.Mi, welt.Koerper(Zeilen(7, $"L{stelle}-")))));

        var spalte = await welt.SpalteVonObenAsync(welt.Zuerledigen);
        var folge = spalte.Where(titel => titel.StartsWith('L')).ToArray();
        for (var liste = 0; liste < 6; liste++)
        {
            var eigene = folge.Select((titel, stelle) => (titel, stelle)).Where(paar => paar.titel.StartsWith($"L{liste}-")).Select(paar => paar.stelle).ToArray();
            Assert.That(eigene.Max() - eigene.Min(), Is.EqualTo(6), $"Liste {liste} steht zusammenhängend");
            Assert.That(eigene.Select(stelle => folge[stelle]), Is.EqualTo(Enumerable.Range(0, 7).Select(zeile => $"L{liste}-{zeile}")), $"Liste {liste} in Zeilenfolge");
        }
    }

    [Test]
    public async Task C6_Wenn_Zeilen_zunehmen_dann_bleibt_die_Zahl_der_Anweisungen_je_Scheibe_konstant()
    {
        await using var welt = await AnlegenAsync();
        var stand = new Dictionary<int, long>();

        foreach (var anzahl in new[] { 1, 10, 1000, 5000 })
        {
            using var befehle = new Befehlszaehler(welt.Verbindung);
            Angelegt(await welt.FuehreAusAsync(welt.Mi, welt.Koerper(Zeilen(anzahl, $"M{anzahl}-"))));
            stand[anzahl] = befehle.Stand;
        }

        Assert.That(stand[10], Is.EqualTo(stand[1]), "unabhängig von der Zeilenzahl in der Scheibe");
        Assert.That(stand[1000], Is.LessThanOrEqualTo(stand[1] + 6));
        Assert.That(stand[5000], Is.LessThanOrEqualTo(stand[1] * 5 + 10), $"höchstens je Scheibe zu 1000 gleich viele: {string.Join(", ", stand)}");
    }

    // Maß-Probe (c) des Auftrags (B1822): die Plätze entstehen aus einer Reservierung der Sequenz und stehen strikt in Zeilenfolge, die erste Zeile ganz oben.
    [TestCase(1)]
    [TestCase(10)]
    [TestCase(1000)]
    public async Task C_Wenn_n_Zeilen_kommen_dann_stehen_die_Plaetze_strikt_in_Zeilenfolge_von_oben(int anzahl)
    {
        await using var welt = await AnlegenAsync();
        await welt.FuehreAusAsync(welt.Mi, welt.Koerper(Texte("Alt")));
        var erwartet = Enumerable.Range(0, anzahl).Select(stelle => $"P{stelle}").Append("Alt").ToArray();

        Angelegt(await welt.FuehreAusAsync(welt.Mi, welt.Koerper(Zeilen(anzahl, "P"))));

        Assert.That(await welt.SpalteVonObenAsync(welt.Zuerledigen), Is.EqualTo(erwartet));
        var positionen = (string)(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT STRING_AGG(CAST(CAST(Position AS NVARCHAR(30)) AS NVARCHAR(MAX)), ',') FROM dbo.Platz WHERE SpalteId = {welt.Zuerledigen};"))!;
        var zahlen = positionen.Split(',').Select(long.Parse).ToArray();
        Assert.That(zahlen.Distinct().Count(), Is.EqualTo(zahlen.Length), "jeder Platz hat eine eigene Position");
    }

    // Der Eingang kommt aus der Spaltenvorgabe der Tabelle (nur die Migration nennt ihn); die Liste hält ihn mit ORDER BY in Zeilenfolge, auch über die Scheibengrenze.
    [TestCase(10)]
    [TestCase(2500)]
    public async Task J_Wenn_eine_Liste_angelegt_wird_dann_steigt_der_Eingang_in_Zeilenfolge(int anzahl)
    {
        await using var welt = await AnlegenAsync();

        var ergebnis = Angelegt(await welt.FuehreAusAsync(welt.Mi, welt.Koerper(Zeilen(anzahl, "E"))));

        var json = (string)(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT (SELECT a.Titel AS t, a.Eingang AS e FROM dbo.Aufgabe a WHERE a.Titel LIKE N'E%' FOR JSON PATH);"))!;
        var nachTitel = JsonSerializer.Deserialize<JsonElement>(json).EnumerateArray()
            .Select(zeile => (Stelle: int.Parse(zeile.GetProperty("t").GetString()![1..]), Eingang: zeile.GetProperty("e").GetInt64()))
            .OrderBy(zeile => zeile.Stelle).Select(zeile => zeile.Eingang).ToArray();
        Assert.That(ergebnis.Zeilen, Has.Count.EqualTo(anzahl));
        Assert.That(nachTitel, Is.Ordered.Ascending.And.Unique, "jede spätere Zeile hat den höheren Eingang");
    }

    private static int ergebnisBoard(Listenanlageergebnis ergebnis) => ergebnis is Listenanlageergebnis.EintragAbgelehnt abgelehnt ? abgelehnt.BoardId : -1;
}

internal static class Verlaufsabfrage
{
    public static async Task<string[]> LiesArtenAsync(this string verbindung, Guid aufgabe)
    {
        var json = (string?)await Datenbank.LiesWertAsync(verbindung, $"SELECT (SELECT Art AS a FROM dbo.AufgabeEreignis WHERE AufgabeId = '{aufgabe}' ORDER BY Nr FOR JSON PATH);");
        return json is null ? [] : JsonSerializer.Deserialize<JsonElement>(json).EnumerateArray().Select(zeile => zeile.GetProperty("a").GetString()!).ToArray();
    }
}
