using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Teilaufgaben;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Teilaufgaben;

// B0875 (R00089 K2, K3, K6; Angriffsmatrix I0198 B4, B5, W1–W9, W11, S6–S8, M2, M8, M10, M15) gegen SQL Server: Wiederherstellen aus der Historie derselben Aufgabe.
[TestFixture]
public sealed class TeilaufgabenWiederherstellenTests
{
    [Test]
    public async Task K2_Wenn_B_entfernt_und_wiederhergestellt_wird_dann_steht_es_mit_Kennung_Text_Haken_in_Stand_2_an_alter_Stelle_und_ein_zweites_Mal_aendert_nichts()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var a = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        var c = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "C");
        await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(b, 1)]);
        await welt.AendereAsync(welt.Mi, welt.Login, a, new Teilaufgabenaenderung("A2", null, null, 1));
        await welt.HakeAbAsync(welt.Mi, welt.Login, c);
        welt.Verteiler.Meldungen.Clear();
        var standVorher = await welt.StandAsync(welt.Login);

        var ergebnis = await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [b]);

        var wiederhergestellt = (Teilaufgabenergebnis.Wiederhergestellt)ergebnis;
        Assert.That(wiederhergestellt.Teilaufgaben, Is.EqualTo(new[] { new Teilaufgabeneintrag(b, "B", false, 2) }));
        Assert.That(wiederhergestellt.Wiederhergestellte, Is.EqualTo(1));
        Assert.That(await welt.ZeilenAsync(welt.Login), Is.EqualTo(new[] { $"1|{a}|A2|0|2", $"2|{b}|B|0|2", $"3|{c}|C|1|2" }), "M15: Stand alt + 1, hinter A");
        Assert.That((await welt.HistorieAsync(welt.Login)).Last(),
            Is.EqualTo($"teilaufgabe.wiederhergestellt|-|{{\"teilaufgabeId\":\"{b}\",\"text\":\"B\",\"erledigt\":false,\"version\":2,\"nach\":\"{a}\"}}|{welt.Mi.Id}|{welt.Mi.EigenePersonId}"));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(2));
        Assert.That(await welt.StandAsync(welt.Login), Is.EqualTo(standVorher));
        welt.Verteiler.Meldungen.Clear();
        var vorher = await welt.GesamtstandAsync();

        var zweites = await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [b]);

        Assert.That(((Teilaufgabenergebnis.Wiederhergestellt)zweites).Wiederhergestellte, Is.EqualTo(0));
        Assert.That(((Teilaufgabenergebnis.Wiederhergestellt)zweites).Teilaufgaben.Single().Version, Is.EqualTo(2));
        Assert.That(await welt.GesamtstandAsync(), Is.EqualTo(vorher), "keine Zeile, keine Historie");
        Assert.That(welt.Meldungen(), Is.Empty);
    }

    [Test]
    public async Task K3_Wenn_B_und_C_entfernt_waren_dann_ergibt_das_Wiederherstellen_beider_die_alte_Reihenfolge_und_das_von_C_allein_steht_hinter_A()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var a = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        var c = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "C");
        var d = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "D");
        await welt.HakeAbAsync(welt.Mi, welt.Login, b);
        await welt.HakeAbAsync(welt.Mi, welt.Login, c);
        await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(c, 2), Teilaufgabenwelt.Wunsch(b, 2)]);
        welt.Verteiler.Meldungen.Clear();

        var nurC = await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [c]);
        var reihenfolgeNurC = await welt.ReihenfolgeAsync(welt.Login);
        var rest = await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [b, c]);

        Assert.That(((Teilaufgabenergebnis.Wiederhergestellt)nurC).Wiederhergestellte, Is.EqualTo(1));
        Assert.That(reihenfolgeNurC, Is.EqualTo(new[] { "A", "C", "D" }), "C hinter A, nicht am Ende");
        Assert.That(((Teilaufgabenergebnis.Wiederhergestellt)rest).Wiederhergestellte, Is.EqualTo(1), "C steht schon, nur B kommt");
        Assert.That(await welt.ZeilenAsync(welt.Login), Is.EqualTo(new[] { $"1|{a}|A|0|1", $"2|{b}|B|1|3", $"3|{c}|C|1|3", $"4|{d}|D|0|1" }));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(4), "zwei wirksame Anfragen × zwei Boards");
    }

    [TestCase("BC")]
    [TestCase("CB")]
    public async Task B1_Wenn_B_und_C_hinter_A_und_danach_A_entfernt_wurden_dann_ergibt_jede_Anfragereihenfolge_D_B_C(string reihenfolge)
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var a = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        var c = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "C");
        await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "D");
        await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(b), Teilaufgabenwelt.Wunsch(c)]);
        await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(a)]);
        Guid[] kennungen = reihenfolge == "BC" ? [b, c] : [c, b];

        var ergebnis = await welt.StelleWiederHerAsync(welt.Mi, welt.Login, kennungen);

        Assert.That(((Teilaufgabenergebnis.Wiederhergestellt)ergebnis).Wiederhergestellte, Is.EqualTo(2));
        Assert.That(await welt.ReihenfolgeAsync(welt.Login), Is.EqualTo(new[] { "D", "B", "C" }), "ohne gemeinsamen Vorgänger bleibt die alte Reihenfolge");
        Assert.That((await welt.ZeilenAsync(welt.Login)).Select(zeile => zeile.Split('|')[0]), Is.EqualTo(new[] { "1", "2", "3" }));
    }

    [Test]
    public async Task K3_W9_Wenn_alle_hundert_in_umgekehrter_Reihenfolge_entfernt_und_in_beliebiger_Reihenfolge_wiederhergestellt_werden_dann_kehrt_die_alte_Reihenfolge_zurueck()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        await welt.FuelleAsync(welt.Login, 100);
        var vorher = await welt.ZeilenAsync(welt.Login);
        var alle = vorher.Select(zeile => Guid.Parse(zeile.Split('|')[1])).ToArray();
        await welt.EntferneAsync(welt.Mi, welt.Login, alle.Reverse().Select(id => Teilaufgabenwelt.Wunsch(id, 1)).ToArray());
        welt.Verteiler.Meldungen.Clear();

        var ergebnis = await welt.StelleWiederHerAsync(welt.Mi, welt.Login, alle.OrderBy(id => id).ToArray());

        Assert.That(((Teilaufgabenergebnis.Wiederhergestellt)ergebnis).Wiederhergestellte, Is.EqualTo(100));
        Assert.That((await welt.ZeilenAsync(welt.Login)).Select(zeile => zeile.Split('|')[0..3]).Select(teile => string.Join('|', teile.Select((t, i) => i == 0 ? t : t))),
            Is.EqualTo(vorher.Select(zeile => string.Join('|', zeile.Split('|')[0..3]))), "Stellen, Kennungen und Texte wie vorher");
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(2), "S11: 100 Teilaufgaben, zwei Boards, zwei Meldungen");
    }

    [Test]
    public async Task K6_Wenn_der_Vorgaenger_inzwischen_entfernt_ist_dann_steht_die_wiederhergestellte_Teilaufgabe_am_Ende()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var a = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        var c = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "C");
        await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(b)]);
        await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(a)]);

        await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [b]);

        Assert.That(await welt.ReihenfolgeAsync(welt.Login), Is.EqualTo(new[] { "C", "B" }));
        Assert.That(c, Is.Not.EqualTo(Guid.Empty));
    }

    [Test]
    public async Task K6_Wenn_99_Teilaufgaben_stehen_und_zwei_wiederhergestellt_werden_sollen_dann_ist_es_zu_viele_und_eine_allein_geht()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        await welt.FuelleAsync(welt.Login, 100);
        var alle = (await welt.ZeilenAsync(welt.Login)).Select(zeile => Guid.Parse(zeile.Split('|')[1])).ToArray();
        await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(alle[10]), Teilaufgabenwelt.Wunsch(alle[20])]);
        await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "Neu");
        welt.Verteiler.Meldungen.Clear();
        var vorher = await welt.GesamtstandAsync();

        var zwei = await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [alle[10], alle[20]]);

        Assert.That(zwei, Is.EqualTo(new Teilaufgabenergebnis.ZuVieleTeilaufgaben(new Aufgabenkennung(welt.Login))));
        Assert.That(await welt.GesamtstandAsync(), Is.EqualTo(vorher));
        Assert.That(welt.Meldungen(), Is.Empty);
        Assert.That(await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [alle[10]]), Is.TypeOf<Teilaufgabenergebnis.Wiederhergestellt>(), "99 + 1 = 100");
    }

    [Test]
    public async Task K6_W3_Wenn_die_Kennung_inzwischen_an_einer_anderen_Aufgabe_steht_dann_ist_sie_vergeben_und_nichts_wird_geschrieben()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        var c = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "C");
        await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(b), Teilaufgabenwelt.Wunsch(c)]);
        await welt.LegeAnAsync(welt.Mi, welt.Zweite, "Fremde B", b);
        welt.Verteiler.Meldungen.Clear();
        var vorher = await welt.GesamtstandAsync();

        var vergeben = await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [c, b]);

        Assert.That(vergeben, Is.EqualTo(new Teilaufgabenergebnis.KennungVergeben(new Aufgabenkennung(welt.Login))));
        Assert.That(await welt.GesamtstandAsync(), Is.EqualTo(vorher), "auch C ist nicht zurück: alles oder nichts");
        Assert.That(welt.Meldungen(), Is.Empty);
    }

    [Test]
    public async Task W1_W4_Wenn_eine_Kennung_nie_an_dieser_Aufgabe_entfernt_wurde_dann_ist_die_Antwort_gleich_ob_sie_nie_vergeben_war_oder_an_einer_fremden_Aufgabe_entfernt_wurde_oder_dort_steht()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var a = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");
        var e = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Zweite, "Marke-T2-198");
        var e2 = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Zweite, "Marke-T2b-198");
        var g = await welt.LegeAnUndLiesAsync(welt.Superadmin, welt.Gehalt, "Marke-T3-198");
        await welt.EntferneAsync(welt.Mi, welt.Zweite, [Teilaufgabenwelt.Wunsch(e2)]);
        await welt.EntferneAsync(welt.Superadmin, welt.Gehalt, [Teilaufgabenwelt.Wunsch(g)]);
        welt.Verteiler.Meldungen.Clear();
        var vorher = await welt.GesamtstandAsync();
        var erwartet = new Teilaufgabenergebnis.TeilaufgabeNichtGefunden(new Aufgabenkennung(welt.Login));

        foreach (var kennung in new[] { Guid.NewGuid(), e, e2, g })
        {
            Assert.That(await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [a, kennung]), Is.EqualTo(erwartet), $"Kennung {kennung}");
        }

        Assert.That(await welt.GesamtstandAsync(), Is.EqualTo(vorher), "M1: an Login entsteht nichts, an den anderen Aufgaben auch nicht");
        Assert.That(welt.Meldungen(), Is.Empty);
    }

    [Test]
    public async Task W2_Wenn_dieselbe_Kennung_an_zwei_Aufgaben_entfernt_wurde_dann_kommt_an_jeder_der_Text_der_eigenen_Entfernung()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "Bx");
        await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(b)]);
        await welt.LegeAnAsync(welt.Mi, welt.Zweite, "By", b);
        await welt.EntferneAsync(welt.Mi, welt.Zweite, [Teilaufgabenwelt.Wunsch(b)]);

        await welt.StelleWiederHerAsync(welt.Mi, welt.Zweite, [b]);
        var anLogin = await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [b]);

        Assert.That(await welt.ReihenfolgeAsync(welt.Zweite), Is.EqualTo(new[] { "By" }));
        Assert.That(anLogin, Is.TypeOf<Teilaufgabenergebnis.KennungVergeben>(), "an Zweite steht sie jetzt; Login darf sie nicht noch einmal anlegen");
    }

    [Test]
    public async Task W6_Wenn_ein_Text_eine_Kennung_einschleust_dann_wird_C_nicht_zu_B_und_B_kommt_mit_genau_seinem_Text_zurueck()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var c = Guid.NewGuid();
        var einschleusung = $"x\",\"teilaufgabeId\":\"{c}\",\"text\":\"y";
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, einschleusung);
        await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(b)]);

        var nachC = await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [c]);
        var nachB = await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [b]);

        Assert.That(nachC, Is.EqualTo(new Teilaufgabenergebnis.TeilaufgabeNichtGefunden(new Aufgabenkennung(welt.Login))));
        Assert.That(await welt.ReihenfolgeAsync(welt.Login), Is.EqualTo(new[] { einschleusung }), "byte-gleich");
        Assert.That(nachB, Is.TypeOf<Teilaufgabenergebnis.Wiederhergestellt>());
    }

    [Test]
    public async Task W5_M10_Wenn_der_Verlaufstext_die_heutige_Textregel_verletzt_dann_ist_der_Text_ungueltig_und_nichts_wird_geschrieben()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var a = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");
        var b = Guid.NewGuid();
        var c = Guid.NewGuid();
        await welt.SchreibeEreignisAsync(welt.Login, "teilaufgabe.entfernt", new { teilaufgabeId = b, text = "zwei\nZeilen", erledigt = false, version = 1, nach = a });
        await welt.SchreibeEreignisAsync(welt.Login, "teilaufgabe.entfernt", new { teilaufgabeId = c, text = new string('x', 501), erledigt = false, version = 1, nach = a });
        var vorher = await welt.GesamtstandAsync();

        Assert.That(await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [b]), Is.TypeOf<Teilaufgabenergebnis.TextUngueltig>());
        Assert.That(await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [c]), Is.TypeOf<Teilaufgabenergebnis.TextUngueltig>());
        Assert.That(await welt.GesamtstandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task W8_Wenn_B_mehrfach_entfernt_und_wiederhergestellt_und_geaendert_wurde_dann_kommt_die_jueengste_Entfernung_mit_Stand_plus_1()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var a = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(b, 1)]);
        await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [b]);
        await welt.AendereAsync(welt.Mi, welt.Login, b, new Teilaufgabenaenderung("B2", null, null, 2));
        await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(b, 3)]);

        await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [b]);

        Assert.That(await welt.ZeilenAsync(welt.Login), Is.EqualTo(new[] { $"1|{a}|A|0|1", $"2|{b}|B2|0|4" }));
    }

    [Test]
    public async Task B1_B4_B5_Wenn_das_Recht_oder_die_Sicht_fehlt_dann_ist_das_Wiederherstellen_abgewiesen_auch_Wochen_nach_dem_Entfernen()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(b)]);
        var g = await welt.LegeAnUndLiesAsync(welt.Superadmin, welt.Gehalt, "G");
        welt.Verteiler.Meldungen.Clear();
        var vorher = await welt.GesamtstandAsync();
        var verboten = new Teilaufgabenergebnis.OhneBearbeitungsrecht(new Aufgabenkennung(welt.Login));

        var eigene = await welt.StelleWiederHerAsync(welt.Jb, welt.Login, [b]);
        var fremde = await welt.StelleWiederHerAsync(welt.Jb, welt.Login, [g]);
        var unbekannte = await welt.StelleWiederHerAsync(welt.Jb, welt.Login, [Guid.NewGuid()]);
        await welt.Lese.Welt.EntziehAsync(welt.Lese.Entwicklung, welt.Mi);
        var nachEntzug = await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [b]);

        Assert.That(new[] { eigene, fremde, unbekannte }, Is.All.EqualTo(verboten), "B1: Recht vor Kennung");
        Assert.That(nachEntzug, Is.EqualTo(new Teilaufgabenergebnis.AufgabeNichtGefunden()), "B5: ohne jedes Recht an einem Board der Aufgabe ist sie unsichtbar");
        Assert.That(await welt.GesamtstandAsync(), Is.EqualTo(vorher), "M2: nichts wiederhergestellt");
        Assert.That(welt.Meldungen(), Is.Empty);
    }

    [Test]
    public async Task B4_Wenn_mi_nur_noch_eingeladen_ist_dann_ist_das_Wiederherstellen_verboten_obwohl_die_Aufgabe_noch_sichtbar_ist()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(b)]);
        await welt.Lese.Welt.EntziehAsync(welt.Lese.Entwicklung, welt.Mi);
        await welt.Lese.Welt.GewaehreAsync(welt.Lese.Entwicklung, welt.Mi, 1);

        var ergebnis = await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [b]);

        Assert.That(ergebnis, Is.EqualTo(new Teilaufgabenergebnis.OhneBearbeitungsrecht(new Aufgabenkennung(welt.Login))));
        Assert.That(await welt.ReihenfolgeAsync(welt.Login), Is.Empty);
    }

    [Test]
    public async Task S7_M8_B2_Wenn_die_dritte_Kennung_beim_Einfuegen_mit_einer_anderen_Aufgabe_kollidiert_dann_sind_zwei_Zeilen_eingefuegt_und_nichts_bleibt()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var b1 = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B1");
        var b2 = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B2");
        var b3 = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B3");
        await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(b1), Teilaufgabenwelt.Wunsch(b2), Teilaufgabenwelt.Wunsch(b3)]);
        welt.Verteiler.Meldungen.Clear();
        var vorher = await welt.GesamtstandAsync();
        var sichtbarNachJederEinfuegung = new List<int>();
        var haken = new Teilaufgabenhaken(
            VorDemSchreiben: async _ =>
            {
                // Eingefügt wird absteigend nach der Nummer der Entfernung (B3, B2, B1): B1 ist die dritte Einfügung.
                var besetzt = await welt.LegeAnAsync(welt.Mi, welt.Zweite, "Fremde", b1);
                Assert.That(besetzt, Is.TypeOf<Teilaufgabenergebnis.Angelegt>());
            },
            NachJederEinfuegung: async _ => sichtbarNachJederEinfuegung.Add(await welt.ZaehleUnbestaetigteAsync(welt.Login)));

        var ergebnis = await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [b1, b2, b3], haken);
        var nachBesetzen = await welt.GesamtstandAsync();

        Assert.That(sichtbarNachJederEinfuegung, Is.EqualTo(new[] { 1, 2 }), "zwei Einfügungen gelingen, erst die dritte kollidiert");
        Assert.That(ergebnis, Is.EqualTo(new Teilaufgabenergebnis.KennungVergeben(new Aufgabenkennung(welt.Login))), "der 2627 wird gefangen, nie ein 500");
        Assert.That(await welt.ReihenfolgeAsync(welt.Login), Is.Empty, "Rücksprung der zwei eingefügten Zeilen, keine Teilmenge");
        Assert.That((await welt.HistorieAsync(welt.Login)).Count(zeile => zeile.StartsWith("teilaufgabe.wiederhergestellt|", StringComparison.Ordinal)), Is.Zero);
        Assert.That(welt.Meldungen().Where(meldung => meldung.Contains(welt.Login.ToString())), Is.Empty);
        Assert.That(await welt.ReihenfolgeAsync(welt.Zweite), Is.EqualTo(new[] { "Fremde" }));
        Assert.That(nachBesetzen, Is.Not.EqualTo(vorher), "Kontrolle: die zweite Aufgabe hat sich verändert, die erste nicht");
    }

    [Test]
    public async Task S8_Wenn_zwei_Sitzungen_dieselbe_Menge_wiederherstellen_dann_schreibt_eine_und_die_andere_findet_alles_vor()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        var c = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "C");
        await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(b), Teilaufgabenwelt.Wunsch(c)]);
        var zweite = Task.FromResult<Teilaufgabenergebnis?>(null);
        var haken = new Teilaufgabenhaken(NachDemSperren: async _ =>
        {
            zweite = Task.Run<Teilaufgabenergebnis?>(async () => await welt.StelleWiederHerAsync(welt.Superadmin, welt.Login, [c, b]));
            await welt.WarteBisEinZugriffAnDerSperreHaengtAsync();
        });
        welt.Verteiler.Meldungen.Clear();

        var erste = await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [b, c], haken);

        Assert.That(((Teilaufgabenergebnis.Wiederhergestellt)erste).Wiederhergestellte, Is.EqualTo(2));
        Assert.That(((Teilaufgabenergebnis.Wiederhergestellt)(await zweite)!).Wiederhergestellte, Is.EqualTo(0));
        Assert.That(await welt.ReihenfolgeAsync(welt.Login), Is.EqualTo(new[] { "B", "C" }));
        Assert.That((await welt.HistorieAsync(welt.Login)).Count(zeile => zeile.StartsWith("teilaufgabe.wiederhergestellt|", StringComparison.Ordinal)), Is.EqualTo(2));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(2));
    }

    [Test]
    public async Task S6_Wenn_eine_Anlage_derselben_Kennung_neben_dem_Wiederherstellen_laeuft_dann_steht_B_genau_einmal_da()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(b)]);
        var anlage = Task.FromResult<Teilaufgabenergebnis?>(null);
        var haken = new Teilaufgabenhaken(NachDemSperren: async _ =>
        {
            anlage = Task.Run<Teilaufgabenergebnis?>(async () => await welt.LegeAnAsync(welt.Mi, welt.Login, "B", b));
            await welt.WarteBisEinZugriffAnDerSperreHaengtAsync();
        });

        var wiederherstellen = await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [b], haken);

        Assert.That(wiederherstellen, Is.TypeOf<Teilaufgabenergebnis.Wiederhergestellt>());
        Assert.That(await anlage, Is.EqualTo(new Teilaufgabenergebnis.Unveraendert(new Teilaufgabeneintrag(b, "B", false, 2))), "die Anlage sieht B und bleibt unverändert");
        Assert.That(await welt.ReihenfolgeAsync(welt.Login), Is.EqualTo(new[] { "B" }));
    }

    [TestCase("VorDemSchreiben")]
    [TestCase("NachDemSchreiben")]
    [TestCase("NachDemErstenEreignis")]
    public async Task S2_Wenn_ein_Haken_mitten_im_Wiederherstellen_wirft_dann_bleibt_der_Ausgangsstand(string wo)
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        var c = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "C");
        await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(b), Teilaufgabenwelt.Wunsch(c)]);
        welt.Verteiler.Meldungen.Clear();
        var vorher = await welt.GesamtstandAsync();
        Func<CancellationToken, Task> wirft = _ => throw new InvalidOperationException("Haken");
        var haken = wo switch
        {
            "VorDemSchreiben" => new Teilaufgabenhaken(VorDemSchreiben: wirft),
            "NachDemSchreiben" => new Teilaufgabenhaken(NachDemSchreiben: wirft),
            _ => new Teilaufgabenhaken(NachDemErstenEreignis: wirft)
        };

        Assert.ThrowsAsync<InvalidOperationException>(() => welt.StelleWiederHerAsync(welt.Mi, welt.Login, [b, c], haken));

        Assert.That(await welt.GesamtstandAsync(), Is.EqualTo(vorher));
        Assert.That(welt.Meldungen(), Is.Empty);
        Assert.That(await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [b, c]), Is.TypeOf<Teilaufgabenergebnis.Wiederhergestellt>(), "Positivkontrolle");
    }
}
