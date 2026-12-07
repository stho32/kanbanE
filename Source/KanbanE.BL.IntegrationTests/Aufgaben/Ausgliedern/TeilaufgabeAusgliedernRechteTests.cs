using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben;
using KanbanE.BL.Aufgaben.Ausgliedern;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Ausgliedern;

// B0858 (R00088 K4, K5; Angriffsmatrix I0229 B1–B9, P2, P4, P6, P8, P9, H3, M1–M3, M17, M20): die zwei Rechtegrenzen, die Reihenfolge der Prüfungen und dass jede
// Abweisung nichts schreibt, nichts meldet und kein Orakel bietet.
[TestFixture]
public sealed class TeilaufgabeAusgliedernRechteTests
{
    private static Ausgliederungsergebnis.AufgabeNichtGefunden KeineAufgabe => new();

    private static Ausgliederungsergebnis.BoardNichtGefunden KeinBoard(Guid quelle) => new(new Aufgabenkennung(quelle));

    private static Ausgliederungsergebnis.OhneBearbeitungsrecht KeinRecht(Guid quelle) => new(new Aufgabenkennung(quelle));

    [Test]
    public async Task B1_Wenn_jb_eingeladen_ausgliedert_dann_ist_jede_Variante_dasselbe_403_und_nichts_geschieht()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, b, _) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        var e = await welt.Welt.LegeAnUndLiesAsync(welt.Mi, welt.T2, "E");
        welt.Welt.Verteiler.Meldungen.Clear();
        var vorher = await welt.BestandAsync();
        var erwartet = KeinRecht(welt.T1);

        foreach (var board in new[] { "entwicklung", "vertrieb", "gibts-nicht" })
        {
            foreach (var teilaufgabe in new[] { b, e, Guid.NewGuid() })
            {
                foreach (var spalte in new int?[] { null, 999_999 })
                {
                    var ergebnis = await welt.AusgliedernAsync(welt.Jb, welt.T1, teilaufgabe, board, 99, spalte);
                    Assert.That(ergebnis, Is.EqualTo(erwartet), $"{board} / {(teilaufgabe == b ? "gültig" : teilaufgabe == e ? "fremd" : "unbekannt")} / {spalte}");
                }
            }
        }

        Assert.That(await welt.BestandAsync(), Is.EqualTo(vorher));
        Assert.That(welt.Welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task B2_Wenn_mi_auf_Betrieb_nur_eingeladen_ist_dann_ist_das_Ziel_Betrieb_ein_403_obwohl_die_Quelle_dort_liegt_und_Entwicklung_geht()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, b, c) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        welt.Welt.Verteiler.Meldungen.Clear();
        var vorher = await welt.BestandAsync();

        var betrieb = await welt.AusgliedernAsync(welt.Mi, welt.T1, b, "betrieb", 1);

        Assert.That(betrieb, Is.EqualTo(KeinRecht(welt.T1)), "die zweite Grenze: das Recht am Zielboard, nicht „irgendwo an der Quelle“");
        Assert.That(await welt.BestandAsync(), Is.EqualTo(vorher), "keine neue Aufgabe auf Betrieb, obwohl Teilaufgabe und Stand gültig sind");
        Assert.That(welt.Welt.Verteiler.Meldungen, Is.Empty);
        Ausgliederungswelt.Ausgegliedert(await welt.AusgliedernAsync(welt.Mi, welt.T1, c, "entwicklung", 1));
    }

    [Test]
    public async Task B3_B9_Wenn_das_Zielboard_unbekannt_fremd_unsichtbar_oder_geloescht_ist_dann_ist_es_fuer_jeden_Akteur_derselbe_404_und_nie_ein_403()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, b, _) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        await welt.Welt.Lese.Welt.EntziehAsync(welt.Vertrieb, welt.Mi);
        var vorher = await welt.BestandAsync();
        string[] keinBoardDerQuelle = ["gibt-es-nicht", "vertrieb", "personal", "archiv", "leer"];

        foreach (var stufe in new byte[] { 0, 1, 2, 3 })
        {
            await welt.Welt.Lese.Welt.EntziehAsync(welt.Vertrieb, welt.Mi);
            if (stufe > 0)
            {
                await welt.Welt.Lese.Welt.GewaehreAsync(welt.Vertrieb, welt.Mi, stufe);
            }

            foreach (var board in keinBoardDerQuelle)
            {
                var ergebnis = await welt.AusgliedernAsync(welt.Mi, welt.T1, b, board, 1);
                Assert.That(ergebnis, Is.EqualTo(KeinBoard(welt.T1)), $"mi, {board}, Stufe {stufe} auf Vertrieb: 404, nie 403 für ein Board, das nicht die Quelle trägt");
            }
        }

        foreach (var board in new[] { "vertrieb", "archiv", "leer", "gibt-es-nicht" })
        {
            Assert.That(await welt.AusgliedernAsync(welt.Sa, welt.T1, b, board, 1), Is.EqualTo(KeinBoard(welt.T1)), $"auch der Superadmin: {board} ist kein Board der Quelle");
        }

        Assert.That(await welt.BestandAsync(), Is.EqualTo(vorher), "keine Platzierung auf einem Board außerhalb der Quelle, nichts geschrieben");
        Ausgliederungswelt.Ausgegliedert(await welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 1));
    }

    [TestCase("Entwicklung")]
    [TestCase(" entwicklung")]
    [TestCase("entwicklung ")]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("entwicklung\0")]
    [TestCase("ｅｎｔｗｉｃｋｌｕｎｇ")]
    [TestCase("entw¹cklung")]
    [TestCase("../personal")]
    [TestCase("%65ntwicklung")]
    [TestCase("entwicklung/personal")]
    [TestCase("' OR 1=1--")]
    [TestCase("entwicklung\r\nFAKE")]
    public async Task P4_Wenn_der_Slug_eine_falsche_Form_hat_dann_ist_es_dasselbe_404_wie_fuer_ein_unbekanntes_Board_ohne_Treffer_ueber_Kollation_oder_Ersatzzeichen(string slug)
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, b, _) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        var vorher = await welt.BestandAsync();

        var ergebnis = await welt.AusgliedernAsync(welt.Mi, welt.T1, b, slug, 1);

        Assert.That(ergebnis, Is.EqualTo(KeinBoard(welt.T1)));
        Assert.That(await welt.BestandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task P4_Wenn_der_Slug_die_Kelvin_Zeichen_oder_ein_punktloses_i_traegt_dann_trifft_die_Kollation_nicht_und_es_ist_dasselbe_404()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, b, _) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        var neuesBoard = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Welt.Lese.Welt, "Kontakte");
        await welt.Welt.Lese.Welt.GewaehreAsync(neuesBoard, welt.Mi, 2);
        await welt.Welt.Lese.LegeAuchAufAsync(neuesBoard, "Zu erledigen", welt.T1);
        var vorher = await welt.BestandAsync();

        Assert.That(await welt.AusgliedernAsync(welt.Mi, welt.T1, b, "kontakte", 1), Is.TypeOf<Ausgliederungsergebnis.Ausgegliedert>(), "Positivkontrolle");
        var c = await welt.Welt.LegeAnUndLiesAsync(welt.Mi, welt.T1, "C");
        vorher = await welt.BestandAsync();
        foreach (var slug in new[] { "Kontakte", "kontakteı", "kontaktés", "KONTAKTE" })
        {
            Assert.That(await welt.AusgliedernAsync(welt.Mi, welt.T1, c, slug, 1), Is.EqualTo(KeinBoard(welt.T1)), slug);
        }

        Assert.That(await welt.BestandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task B4_Wenn_zwei_Fehler_zugleich_vorliegen_dann_gilt_der_fruehere_Recht_vor_Wert()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, b, _) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        var g = await welt.Welt.LegeAnUndLiesAsync(welt.Sa, welt.T3, "G");
        var e = await welt.Welt.LegeAnUndLiesAsync(welt.Mi, welt.T2, "E");
        var vorher = await welt.BestandAsync();
        var fremdeSpalte = Boardwelt.Spalte(welt.Vertrieb, "In Arbeit").Id;

        (string Name, Ausgliederungsergebnis Erwartet, Func<Task<Ausgliederungsergebnis>> Aufruf)[] faelle =
        [
            ("T3 unsichtbar + Board unbekannt → 404 Aufgabe", KeineAufgabe, () => welt.AusgliedernAsync(welt.Mi, welt.T3, g, "gibt-es-nicht", 1)),
            ("JB + Board unbekannt → 403", KeinRecht(welt.T1), () => welt.AusgliedernAsync(welt.Jb, welt.T1, b, "gibt-es-nicht", 1)),
            ("MI + Board unbekannt + Teilaufgabe fremd → 404 Board", KeinBoard(welt.T1), () => welt.AusgliedernAsync(welt.Mi, welt.T1, e, "gibt-es-nicht", 1)),
            ("MI + Ziel Betrieb + Teilaufgabe fremd → 403", KeinRecht(welt.T1), () => welt.AusgliedernAsync(welt.Mi, welt.T1, e, "betrieb", 1)),
            ("MI + Ziel Betrieb + Spalte fremd → 403", KeinRecht(welt.T1), () => welt.AusgliedernAsync(welt.Mi, welt.T1, b, "betrieb", 1, fremdeSpalte)),
            ("MI + Spalte fremd + Teilaufgabe fremd → 400 Spalte", new Ausgliederungsergebnis.UnzulaessigeSpalte(new Aufgabenkennung(welt.T1)),
                () => welt.AusgliedernAsync(welt.Mi, welt.T1, e, "entwicklung", 1, fremdeSpalte)),
            ("MI + Teilaufgabe fremd + Stand beliebig → 404 Teilaufgabe", new Ausgliederungsergebnis.TeilaufgabeNichtGefunden(new Aufgabenkennung(welt.T1)),
                () => welt.AusgliedernAsync(welt.Mi, welt.T1, e, "entwicklung", 7)),
            ("nur der Stand veraltet → 409", new Ausgliederungsergebnis.Veraltet(new Aufgabenkennung(welt.T1)), () => welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 5))
        ];

        foreach (var (name, erwartet, aufruf) in faelle)
        {
            Assert.That(await aufruf(), Is.EqualTo(erwartet), name);
        }

        Assert.That(await welt.BestandAsync(), Is.EqualTo(vorher), "genau der frühere Fehler, nichts verändert");
    }

    [Test]
    public async Task P2_Wenn_die_Quelle_unbekannt_oder_unsichtbar_ist_dann_ist_es_dieselbe_404_in_jeder_Variante()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var g = await welt.Welt.LegeAnUndLiesAsync(welt.Sa, welt.T3, "G");
        var ohnePlatz = await welt.Welt.Lese.LegeOhnePlatzAnAsync("Ohne Platz");
        var vorher = await welt.BestandAsync();

        foreach (var aufgabe in new[] { Guid.NewGuid(), welt.T3, ohnePlatz })
        {
            foreach (var board in new[] { "entwicklung", "personal", "gibt-es-nicht" })
            {
                foreach (var version in new[] { 1, 99 })
                {
                    Assert.That(await welt.AusgliedernAsync(welt.Mi, aufgabe, g, board, version), Is.EqualTo(KeineAufgabe), $"{aufgabe} {board} {version}");
                }
            }
        }

        Assert.That(await welt.BestandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task P2_E3_Wenn_der_Superadmin_eine_Quelle_ohne_Platz_ausgliedern_will_dann_gibt_es_kein_Board_der_Quelle_und_es_ist_ein_404_fuer_das_Board()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var ohnePlatz = await welt.Welt.Lese.LegeOhnePlatzAnAsync("Ohne Platz");
        var t = await welt.Welt.LegeAnUndLiesAsync(welt.Sa, ohnePlatz, "T");

        var ergebnis = await welt.AusgliedernAsync(welt.Sa, ohnePlatz, t, "entwicklung", 1);

        Assert.That(ergebnis, Is.EqualTo(KeinBoard(ohnePlatz)), "das Ziel ist per Definition ein Board der Quelle");
    }

    [Test]
    public async Task P8_P9_Wenn_die_Teilaufgabe_zu_einer_anderen_Aufgabe_gehoert_oder_unbekannt_ist_dann_ist_es_dasselbe_404_ohne_Aufgabe_ohne_Nummer_und_ohne_Spur()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        await welt.GibT1KlasseLabelsUndMarkenAsync();
        var e = await welt.Welt.LegeAnUndLiesAsync(welt.Mi, welt.T2, "E");
        var g = await welt.Welt.LegeAnUndLiesAsync(welt.Sa, welt.T3, "G");
        var vorher = await welt.BestandAsync();
        var erwartet = new Ausgliederungsergebnis.TeilaufgabeNichtGefunden(new Aufgabenkennung(welt.T1));

        foreach (var teilaufgabe in new[] { e, g, Guid.NewGuid() })
        {
            Assert.That(await welt.AusgliedernAsync(welt.Mi, welt.T1, teilaufgabe, "entwicklung", 1), Is.EqualTo(erwartet));
        }

        var ersteVonT1 = Guid.Parse((await welt.Welt.ZeilenAsync(welt.T1))[0].Split('|')[1]);
        var anT2 = await welt.AusgliedernAsync(welt.Mi, welt.T2, ersteVonT1, "entwicklung", 1);
        Assert.That(anT2, Is.EqualTo(new Ausgliederungsergebnis.TeilaufgabeNichtGefunden(new Aufgabenkennung(welt.T2))), "die Teilaufgabe von T1 an T2");
        Assert.That(await welt.BestandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task B5_Wenn_Recht_oder_Sicht_zwischen_Lesen_und_Senden_entzogen_wurde_dann_gilt_der_Stand_jetzt_und_nichts_wird_angelegt()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, b, c) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        var vorher = await welt.BestandAsync();

        await welt.Welt.Lese.Welt.EntziehAsync(welt.Betrieb, welt.Mi);
        await welt.Welt.Lese.Welt.GewaehreAsync(welt.Betrieb, welt.Mi, 2);
        Assert.That(await welt.AusgliedernAsync(welt.Mi, welt.T1, b, "betrieb", 1), Is.TypeOf<Ausgliederungsergebnis.Ausgegliedert>(), "Positivkontrolle: mit bearbeiten geht Betrieb");
        await welt.Welt.Lese.Welt.EntziehAsync(welt.Betrieb, welt.Mi);
        await welt.Welt.Lese.Welt.GewaehreAsync(welt.Betrieb, welt.Mi, 1);
        var nachEntzug = await welt.AusgliedernAsync(welt.Mi, welt.T1, c, "betrieb", 1);
        await welt.Welt.Lese.Welt.LoescheBoardAsync(welt.Betrieb);
        var geloescht = await welt.AusgliedernAsync(welt.Sa, welt.T1, c, "betrieb", 1);
        await welt.Welt.Lese.Welt.EntziehAsync(welt.Entwicklung, welt.Mi);
        await welt.Welt.Lese.Welt.EntziehAsync(welt.Betrieb, welt.Mi);
        var unsichtbar = await welt.AusgliedernAsync(welt.Mi, welt.T1, c, "entwicklung", 1);

        Assert.That(nachEntzug, Is.EqualTo(KeinRecht(welt.T1)), "(b) Recht am Zielboard auf eingeladen");
        Assert.That(geloescht, Is.EqualTo(KeinBoard(welt.T1)), "(c) Zielboard gelöscht");
        Assert.That(unsichtbar, Is.EqualTo(KeineAufgabe), "(d) die Quelle ist unsichtbar geworden, byte-gleich zu „unbekannt“");
        Assert.That(await welt.Welt.ReihenfolgeAsync(welt.T1), Is.EqualTo(new[] { "A", "C" }), "„C“ bleibt, nichts angelegt");
        Assert.That(vorher, Is.Not.EqualTo(await welt.BestandAsync()), "Positivkontrolle: der eine Erfolg hat geschrieben");
    }

    [Test]
    public async Task B6_Wenn_die_Stufe_am_Zielboard_wechselt_dann_legt_das_Ausgliedern_genau_dort_an_wo_POST_api_aufgaben_anlegen_duerfte()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, _, _) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        await welt.Welt.Lese.Welt.GewaehreAsync(welt.Personal, welt.Jb, 2);
        var anlegen = new AufgabeAnlegen(welt.Verbindung, welt.Welt.Lese.Welt.Uhr, welt.Welt.Verteiler, Guid.NewGuid);

        (string Name, KanbanE.BL.Benutzer.AngemeldeterBenutzer Benutzer, byte? Stufe)[] faelle =
        [
            ("keine Stufe", welt.Jb, null), ("eingeladen", welt.Jb, 1), ("bearbeiten", welt.Jb, 2), ("Administrator", welt.Jb, 3), ("Superadmin", welt.Sa, null)
        ];
        foreach (var (name, benutzer, stufe) in faelle)
        {
            await welt.Welt.Lese.Welt.EntziehAsync(welt.Entwicklung, welt.Jb);
            if (stufe is byte wert)
            {
                await welt.Welt.Lese.Welt.GewaehreAsync(welt.Entwicklung, welt.Jb, wert);
            }

            var teilaufgabe = await welt.Welt.LegeAnUndLiesAsync(welt.Sa, welt.T1, name);
            var angelegt = await anlegen.AusfuehrenAsync(benutzer, new Aufgabenanfrage("Probe", "entwicklung", [], null));
            var ausgegliedert = await welt.AusgliedernAsync(benutzer, welt.T1, teilaufgabe, "entwicklung", 1);

            var anlegenKlasse = angelegt switch
            {
                Aufgabenanlageergebnis.AufgabeAngelegt => "ja",
                Aufgabenanlageergebnis.OhneBearbeitungsrecht => "kein Recht",
                Aufgabenanlageergebnis.OhneSichtbaresBoard => "kein Board",
                _ => "anders"
            };
            var ausgliedernKlasse = ausgegliedert switch
            {
                Ausgliederungsergebnis.Ausgegliedert => "ja",
                Ausgliederungsergebnis.OhneBearbeitungsrecht => "kein Recht",
                Ausgliederungsergebnis.BoardNichtGefunden => "kein Board",
                _ => "anders"
            };
            Assert.That(ausgliedernKlasse, Is.EqualTo(anlegenKlasse), $"{name}: dieselbe Entscheidung wie das Anlegen");
        }
    }

    [Test]
    public async Task H3_Wenn_eine_Abweisung_kommt_dann_schreibt_sie_weder_Ereignis_noch_Aufgabe_noch_Zaehler_und_meldet_nichts()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, b, _) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        welt.Welt.Verteiler.Meldungen.Clear();
        var vorher = await welt.BestandAsync();
        var naechste = await welt.NaechsteNummerAsync();

        await welt.AusgliedernAsync(welt.Jb, welt.T1, b, "entwicklung", 1);
        await welt.AusgliedernAsync(welt.Mi, welt.T1, b, "gibt-es-nicht", 1);
        await welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 9);
        await welt.AusgliedernAsync(welt.Mi, welt.T3, b, "entwicklung", 1);

        Assert.That(await welt.BestandAsync(), Is.EqualTo(vorher));
        Assert.That(welt.Welt.Verteiler.Meldungen, Is.Empty);
        Assert.That(await welt.NaechsteNummerAsync(), Is.EqualTo(naechste), "T8: keine Nummer verbraucht");
        Assert.That(Ausgliederungswelt.Ausgegliedert(await welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 1)).Nummer, Is.EqualTo(naechste), "die nächste Anlage bekommt sie ohne Lücke");
    }
}
