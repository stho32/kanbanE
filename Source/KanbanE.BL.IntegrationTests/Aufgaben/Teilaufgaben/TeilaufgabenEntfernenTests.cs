using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Teilaufgaben;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Teilaufgaben;

// B0874 (R00089 K1, K3, K4, K5; Angriffsmatrix I0198 B1–B3, B8, S1–S4, S10, S11, S13, H1–H3, H9, M2–M4, M7, M12): Entfernen einer Liste gegen SQL Server.
[TestFixture]
public sealed class TeilaufgabenEntfernenTests
{
    [Test]
    public async Task K1_Wenn_mi_B_aus_A_B_C_entfernt_dann_stehen_A_und_C_an_1_und_2_die_Historie_nennt_B_mit_nach_A_und_je_Board_geht_eine_Meldung_nach_dem_Commit()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var a = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        var c = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "C");
        var standVorher = await welt.StandAsync(welt.Login);
        welt.Verteiler.Meldungen.Clear();

        var ergebnis = await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(b, 1)]);

        var entfernt = (Teilaufgabenergebnis.Entfernt)ergebnis;
        Assert.That(entfernt.Aufgabe, Is.EqualTo(new Aufgabenkennung(welt.Login)));
        Assert.That(entfernt.Teilaufgaben, Is.EqualTo(new[] { new Teilaufgabeneintrag(b, "B", false, 1) }));
        Assert.That(await welt.ZeilenAsync(welt.Login), Is.EqualTo(new[] { $"1|{a}|A|0|1", $"2|{c}|C|0|1" }));
        var historie = await welt.HistorieAsync(welt.Login);
        Assert.That(historie.Last(), Is.EqualTo($"teilaufgabe.entfernt|{{\"teilaufgabeId\":\"{b}\",\"text\":\"B\",\"erledigt\":false,\"version\":1,\"nach\":\"{a}\"}}|-|{welt.Mi.Id}|{welt.Mi.EigenePersonId}"));
        Assert.That(historie.Last(), Does.Not.Contain("position").IgnoreCase.And.Not.Contain("index").And.Not.Contain("kuerzel"), "H1");
        Assert.That(await welt.StandAsync(welt.Login), Is.EqualTo(standVorher), "der Stand der Aufgabe bleibt");
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(2));
        Assert.That(welt.Meldungen(), Is.All.EndsWith("|sichtbar"), "erst nach dem Commit");
    }

    [Test]
    public async Task K3_Wenn_C_und_B_in_dieser_Reihenfolge_entfernt_werden_dann_ist_es_eine_Transaktion_die_Historie_steht_B_dann_C_und_es_gehen_zwei_Meldungen()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var a = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        var c = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "C");
        var d = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "D");
        await welt.HakeAbAsync(welt.Mi, welt.Login, b);
        await welt.HakeAbAsync(welt.Mi, welt.Login, c);
        welt.Verteiler.Meldungen.Clear();
        var vorher = (await welt.HistorieAsync(welt.Login)).Length;

        var ergebnis = await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(c, 2), Teilaufgabenwelt.Wunsch(b, 2)]);

        Assert.That(((Teilaufgabenergebnis.Entfernt)ergebnis).Teilaufgaben.Select(eintrag => eintrag.Text), Is.EqualTo(new[] { "B", "C" }), "Reihenfolge der Aufgabe");
        Assert.That(await welt.ZeilenAsync(welt.Login), Is.EqualTo(new[] { $"1|{a}|A|0|1", $"2|{d}|D|0|1" }));
        var neu = (await welt.HistorieAsync(welt.Login)).Skip(vorher).ToArray();
        Assert.That(neu.Select(zeile => zeile.Split('|')[0]), Is.All.EqualTo("teilaufgabe.entfernt"));
        Assert.That(neu.Select(zeile => zeile.Contains($"\"text\":\"B\"")), Is.EqualTo(new[] { true, false }), "B vor C");
        Assert.That(neu, Has.All.Contain($"\"nach\":\"{a}\""));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(2), "S11: zwei Entfernte × zwei Boards ergeben zwei Meldungen, nicht vier");
    }

    [Test]
    public async Task K4_S1_Wenn_ein_Stand_veraltet_ist_dann_wird_alles_abgewiesen_und_nichts_geschrieben_gemeldet_oder_gezaehlt()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        var c = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "C");
        await welt.HakeAbAsync(welt.Superadmin, welt.Login, b);
        welt.Verteiler.Meldungen.Clear();
        var vorher = await welt.GesamtstandAsync();

        var ergebnis = await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(b, 1), Teilaufgabenwelt.Wunsch(c, 1)]);

        Assert.That(ergebnis, Is.EqualTo(new Teilaufgabenergebnis.StandVeraltet(new Aufgabenkennung(welt.Login))));
        Assert.That(await welt.GesamtstandAsync(), Is.EqualTo(vorher));
        Assert.That(welt.Meldungen(), Is.Empty);
    }

    [Test]
    public async Task B3_K4_Wenn_eine_unbekannte_Kennung_und_ein_veralteter_Stand_zusammenkommen_dann_gilt_404_vor_409_in_jeder_Reihenfolge_und_die_Wiederholung_ist_404()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        var e = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Zweite, "E");
        var g = await welt.LegeAnUndLiesAsync(welt.Superadmin, welt.Gehalt, "G");
        await welt.HakeAbAsync(welt.Mi, welt.Login, b);
        var vorher = await welt.GesamtstandAsync();
        var erwartet = new Teilaufgabenergebnis.TeilaufgabeNichtGefunden(new Aufgabenkennung(welt.Login));

        foreach (var unbekannt in new[] { Guid.NewGuid(), e, g })
        {
            Assert.That(await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(b, 1), Teilaufgabenwelt.Wunsch(unbekannt, 1)]), Is.EqualTo(erwartet));
            Assert.That(await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(unbekannt, 1), Teilaufgabenwelt.Wunsch(b, 1)]), Is.EqualTo(erwartet));
        }

        Assert.That(await welt.GesamtstandAsync(), Is.EqualTo(vorher), "fremde und unbekannte Kennungen: nichts gelöscht, auch nicht in den anderen Aufgaben");
        Assert.That(await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(b, 2)]), Is.TypeOf<Teilaufgabenergebnis.Entfernt>());
        Assert.That(await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(b, 2)]), Is.EqualTo(erwartet), "Q10: die Wiederholung findet B nicht mehr");
    }

    [Test]
    public async Task B1_Wenn_jb_eingeladen_ist_dann_gilt_Recht_vor_Kennung_und_Stand_auch_mit_fremder_oder_unbekannter_Kennung()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        var g = await welt.LegeAnUndLiesAsync(welt.Superadmin, welt.Gehalt, "G");
        welt.Verteiler.Meldungen.Clear();
        var vorher = await welt.GesamtstandAsync();
        var erwartet = new Teilaufgabenergebnis.OhneBearbeitungsrecht(new Aufgabenkennung(welt.Login));

        var eigene = await welt.EntferneAsync(welt.Jb, welt.Login, [Teilaufgabenwelt.Wunsch(b, 1)]);
        var fremde = await welt.EntferneAsync(welt.Jb, welt.Login, [Teilaufgabenwelt.Wunsch(g, 1)]);
        var unbekannte = await welt.EntferneAsync(welt.Jb, welt.Login, [Teilaufgabenwelt.Wunsch(Guid.NewGuid(), 7)]);

        Assert.That(new[] { eigene, fremde, unbekannte }, Is.All.EqualTo(erwartet));
        Assert.That(await welt.GesamtstandAsync(), Is.EqualTo(vorher));
        Assert.That(welt.Meldungen(), Is.Empty);
    }

    [Test]
    public async Task B2_Wenn_die_Aufgabe_unsichtbar_oder_unbekannt_ist_dann_ist_die_Antwort_gleich_AufgabeNichtGefunden()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var g = await welt.LegeAnUndLiesAsync(welt.Superadmin, welt.Gehalt, "G");
        var vorher = await welt.GesamtstandAsync();

        var unsichtbar = await welt.EntferneAsync(welt.Mi, welt.Gehalt, [Teilaufgabenwelt.Wunsch(g, 1)]);
        var unbekannt = await welt.EntferneAsync(welt.Mi, Guid.NewGuid(), [Teilaufgabenwelt.Wunsch(g, 1)]);
        var ohneKennung = await welt.EntferneAsync(welt.Mi, Guid.NewGuid(), [Teilaufgabenwelt.Wunsch(Guid.NewGuid(), null)]);

        Assert.That(new[] { unsichtbar, unbekannt, ohneKennung }, Is.All.EqualTo(new Teilaufgabenergebnis.AufgabeNichtGefunden()));
        Assert.That(await welt.GesamtstandAsync(), Is.EqualTo(vorher));
        var superadmin = await welt.EntferneAsync(welt.Superadmin, welt.Gehalt, [Teilaufgabenwelt.Wunsch(g, 1)]);
        Assert.That(superadmin, Is.TypeOf<Teilaufgabenergebnis.Entfernt>(), "Kontrolle: der Superadmin darf");
    }

    [TestCase("VorDemSchreiben")]
    [TestCase("NachDemSchreiben")]
    [TestCase("NachDemErstenEreignis")]
    public async Task S2_S13_Wenn_ein_Haken_mitten_im_Entfernen_wirft_dann_bleibt_der_Ausgangsstand_ohne_Historie_und_Meldung_und_ohne_Haken_gehen_alle_drei(string wo)
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var a = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        var c = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "C");
        welt.Verteiler.Meldungen.Clear();
        var vorher = await welt.GesamtstandAsync();
        Func<CancellationToken, Task> wirft = _ => throw new InvalidOperationException("Haken");
        var haken = wo switch
        {
            "VorDemSchreiben" => new Teilaufgabenhaken(VorDemSchreiben: wirft),
            "NachDemSchreiben" => new Teilaufgabenhaken(NachDemSchreiben: wirft),
            _ => new Teilaufgabenhaken(NachDemErstenEreignis: wirft)
        };

        Assert.ThrowsAsync<InvalidOperationException>(() => welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(a), Teilaufgabenwelt.Wunsch(b), Teilaufgabenwelt.Wunsch(c)], haken));

        Assert.That(await welt.GesamtstandAsync(), Is.EqualTo(vorher), "M7: keine Zeile gelöscht, keine Historienzeile geblieben");
        Assert.That(welt.Meldungen(), Is.Empty);
        var ohneHaken = await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(a), Teilaufgabenwelt.Wunsch(b), Teilaufgabenwelt.Wunsch(c)]);
        Assert.That(((Teilaufgabenergebnis.Entfernt)ohneHaken).Teilaufgaben, Has.Count.EqualTo(3), "Positivkontrolle: ohne Haken gehen alle drei");
        Assert.That(await welt.ZeilenAsync(welt.Login), Is.Empty);
    }

    [Test]
    public async Task S3_Wenn_zwei_Sitzungen_dieselbe_Teilaufgabe_entfernen_dann_gewinnt_eine_und_die_andere_findet_sie_nicht_mehr()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        var zweite = Task.FromResult<Teilaufgabenergebnis?>(null);
        var haken = new Teilaufgabenhaken(NachDemSperren: async _ =>
        {
            zweite = Task.Run<Teilaufgabenergebnis?>(async () => await welt.EntferneAsync(welt.Superadmin, welt.Login, [Teilaufgabenwelt.Wunsch(b, 1)]));
            await welt.WarteBisEinZugriffAnDerSperreHaengtAsync();
            Assert.That(zweite.IsCompleted, Is.False, "die zweite hängt belegt an der Sperre der Aufgabe");
        });
        welt.Verteiler.Meldungen.Clear();

        var erste = await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(b, 1)], haken);

        Assert.That(erste, Is.TypeOf<Teilaufgabenergebnis.Entfernt>());
        Assert.That(await zweite, Is.EqualTo(new Teilaufgabenergebnis.TeilaufgabeNichtGefunden(new Aufgabenkennung(welt.Login))));
        Assert.That((await welt.HistorieAsync(welt.Login)).Count(zeile => zeile.StartsWith("teilaufgabe.entfernt|", StringComparison.Ordinal)), Is.EqualTo(1));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(2));
    }

    [Test]
    public async Task S4_Wenn_eine_Aenderung_gleichzeitig_mit_dem_Entfernen_laeuft_dann_ist_genau_eine_Reihenfolge_sichtbar_und_nie_geaendert_und_entfernt_ohne_Spur()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        var aenderung = Task.FromResult<Teilaufgabenergebnis?>(null);
        var haken = new Teilaufgabenhaken(NachDemSperren: async _ =>
        {
            aenderung = Task.Run<Teilaufgabenergebnis?>(async () => await welt.AendereAsync(welt.Superadmin, welt.Login, b, new Teilaufgabenaenderung("B2", null, null, 1)));
            await welt.WarteBisEinZugriffAnDerSperreHaengtAsync();
        });

        var entfernen = await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(b, 1)], haken);

        Assert.That(entfernen, Is.TypeOf<Teilaufgabenergebnis.Entfernt>());
        Assert.That(await aenderung, Is.EqualTo(new Teilaufgabenergebnis.TeilaufgabeNichtGefunden(new Aufgabenkennung(welt.Login))), "Entfernen zuerst: die Änderung findet B nicht");
        Assert.That(await welt.ZeilenAsync(welt.Login), Is.Empty);
    }

    [Test]
    public async Task S4_Wenn_eine_Aenderung_zuerst_die_Sperre_haelt_dann_wird_das_Entfernen_mit_dem_alten_Stand_als_veraltet_abgewiesen()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        var entfernen = Task.FromResult<Teilaufgabenergebnis?>(null);
        var haken = new Teilaufgabenhaken(NachDemSperren: async _ =>
        {
            entfernen = Task.Run<Teilaufgabenergebnis?>(async () => await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(b, 1)]));
            await welt.WarteBisEinZugriffAnDerSperreHaengtAsync();
        });

        var aenderung = await welt.AendereAsync(welt.Superadmin, welt.Login, b, new Teilaufgabenaenderung("B2", null, null, 1), haken);

        Assert.That(aenderung, Is.TypeOf<Teilaufgabenergebnis.Geaendert>());
        Assert.That(await entfernen, Is.EqualTo(new Teilaufgabenergebnis.StandVeraltet(new Aufgabenkennung(welt.Login))));
        Assert.That(await welt.ZeilenAsync(welt.Login), Has.Length.EqualTo(1));
    }

    [Test]
    public async Task S10_K5_Wenn_alle_hundert_oder_jede_zweite_in_einer_Anfrage_entfernt_werden_dann_stehen_die_Uebrigen_an_1_bis_n_mit_je_einer_Zeile_und_zwei_Meldungen()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        await welt.FuelleAsync(welt.Login, 100);
        var alle = (await welt.ZeilenAsync(welt.Login)).Select(zeile => Guid.Parse(zeile.Split('|')[1])).ToArray();
        welt.Verteiler.Meldungen.Clear();

        var jedeZweite = await welt.EntferneAsync(welt.Mi, welt.Login, alle.Where((_, index) => index % 2 == 1).Select(id => Teilaufgabenwelt.Wunsch(id)).ToArray());
        var rest = await welt.ZeilenAsync(welt.Login);
        var restKennungen = rest.Select(zeile => Guid.Parse(zeile.Split('|')[1])).ToArray();
        var allesRest = await welt.EntferneAsync(welt.Mi, welt.Login, restKennungen.Select(id => Teilaufgabenwelt.Wunsch(id, 1)).ToArray());

        Assert.That(((Teilaufgabenergebnis.Entfernt)jedeZweite).Teilaufgaben, Has.Count.EqualTo(50));
        Assert.That(rest.Select(zeile => zeile.Split('|')[0]), Is.EqualTo(Enumerable.Range(1, 50).Select(nummer => nummer.ToString())));
        Assert.That(((Teilaufgabenergebnis.Entfernt)allesRest).Teilaufgaben, Has.Count.EqualTo(50));
        Assert.That(await welt.ZeilenAsync(welt.Login), Is.Empty);
        Assert.That((await welt.HistorieAsync(welt.Login)).Count(zeile => zeile.StartsWith("teilaufgabe.entfernt|", StringComparison.Ordinal)), Is.EqualTo(100));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(4), "zwei Anfragen × zwei Boards, nicht 200");
    }

    [Test]
    public async Task B0874_Wenn_der_Entfernen_Schritt_in_einer_fremden_Transaktion_zurueckgerollt_wird_dann_ist_nichts_entfernt_und_er_prueft_weder_Sperre_noch_Recht()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var a = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        var vorher = await welt.GesamtstandAsync();
        var transaktion = new Teilaufgabentransaktion(welt.Verbindung, Teilaufgabenhaken.Keine);
        string[]? innen = null;

        Assert.ThrowsAsync<InvalidOperationException>(() => new SqlZugriff().MitVerbindungAsync(welt.Verbindung, sql => sql.InTransaktionAsync<int>(async tx =>
        {
            var zeilen = await new TeilaufgabenRepository().LiesAlleDerAufgabeAsync(tx, welt.Login, CancellationToken.None);
            var plan = Entfernungsplan.Plane(zeilen, [Teilaufgabenwelt.Wunsch(b)]);
            await transaktion.EntferneSchrittAsync(tx, welt.Jb, new Aufgabenkennung(welt.Login), plan, Teilaufgabenwelt.Zehn, CancellationToken.None);
            innen = (await new TeilaufgabenRepository().LiesAlleDerAufgabeAsync(tx, welt.Login, CancellationToken.None)).Select(zeile => zeile.Eintrag.Text).ToArray();
            throw new InvalidOperationException("Der Aufrufer rollt zurück.");
        }, CancellationToken.None), CancellationToken.None));

        Assert.That(innen, Is.EqualTo(new[] { "A" }), "der Schritt hat in der fremden Transaktion gelöscht, ohne Sperre und Recht zu prüfen");
        Assert.That(await welt.GesamtstandAsync(), Is.EqualTo(vorher), "nach dem Rücksprung ist nichts entfernt und keine Historie geblieben");
        Assert.That(a, Is.Not.EqualTo(Guid.Empty));
    }
}
