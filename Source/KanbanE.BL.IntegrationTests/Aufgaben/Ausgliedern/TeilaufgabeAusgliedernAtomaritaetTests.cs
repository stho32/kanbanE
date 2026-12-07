using KanbanE.BL.IntegrationTests.Aufgaben.Teilaufgaben;
using KanbanE.BL.Aufgaben.Ausgliedern;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Teilaufgaben;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Ausgliedern;

// B0858 (R00088 K2, K3; Angriffsmatrix I0229 S2–S9, T8, H4, M6–M8, M12, M19): alles oder nichts an jeder Nahtstelle, Wettläufe über Haken statt Threads, die Nummer als
// letzter Schreibvorgang und die Meldung erst nach dem Commit.
[TestFixture]
public sealed class TeilaufgabeAusgliedernAtomaritaetTests
{
    private sealed class Abbruchprobe : Exception;

    private static readonly (string Name, Func<Func<CancellationToken, Task>, Ausgliederungshaken> Haken)[] Naehte =
    [
        ("nach dem Anlegen, vor dem Entfernen", wirft => new Ausgliederungshaken(NachDemAnlegen: wirft)),
        ("nach dem Entfernen, vor der Zeile AufgabeAusgliederung", wirft => new Ausgliederungshaken(NachDemEntfernen: wirft)),
        ("nach der Zeile AufgabeAusgliederung, vor aufgabe.ausgegliedert", wirft => new Ausgliederungshaken(NachDerSpur: wirft)),
        ("nach der Nummer, vor dem Commit", wirft => new Ausgliederungshaken(NachDerNummer: wirft))
    ];

    [Test]
    public async Task S2_S5_Wenn_der_Vorgang_an_irgendeiner_Nahtstelle_abbricht_dann_steht_der_Ausgangsstand_ohne_Luecke_und_die_Wiederholung_ergibt_genau_eine_Aufgabe()
    {
        foreach (var (name, hakenBau) in Naehte)
        {
            await using var welt = await Ausgliederungswelt.AnlegenAsync();
            var (_, b, _) = await welt.GibT1KlasseLabelsUndMarkenAsync();
            welt.Welt.Verteiler.Meldungen.Clear();
            var vorher = await welt.BestandAsync();
            var naechste = await welt.NaechsteNummerAsync();
            var aufgabenVorher = await welt.AnzahlAufgabenAsync();
            var abbrechend = welt.Ausgliedern(haken: hakenBau(_ => throw new Abbruchprobe()));

            Assert.ThrowsAsync<Abbruchprobe>(() => welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 1, interactor: abbrechend), name);

            Assert.That(await welt.BestandAsync(), Is.EqualTo(vorher), $"{name}: keine Aufgabe, kein Platz, keine Zeile, kein Ereignis (Quelle und neue), Zähler und Teilaufgabe unverändert");
            Assert.That(welt.Welt.Verteiler.Meldungen, Is.Empty, $"{name}: 0 Meldungen");
            var wieder = Ausgliederungswelt.Ausgegliedert(await welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 1));
            Assert.That(wieder.Nummer, Is.EqualTo(naechste), $"{name}: die nächste Nummer ohne Lücke");
            Assert.That(await welt.AnzahlAufgabenAsync(), Is.EqualTo(aufgabenVorher + 1), $"{name}: genau eine neue Aufgabe nach der Wiederholung");
        }
    }

    [Test]
    public async Task S2_Wenn_der_Haken_nach_der_Pruefung_wirft_dann_ist_auch_nichts_angelegt()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, b, _) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        var vorher = await welt.BestandAsync();

        Assert.ThrowsAsync<Abbruchprobe>(() => welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 1,
            interactor: welt.Ausgliedern(haken: new Ausgliederungshaken(NachDerPruefung: _ => throw new Abbruchprobe()))));

        Assert.That(await welt.BestandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task S2_Wenn_das_Entfernen_selbst_nach_dem_ersten_Ereignis_abbricht_dann_bleibt_die_Teilaufgabe_und_die_Aufgabe_ist_nicht_da()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, b, _) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        var vorher = await welt.BestandAsync();

        Assert.ThrowsAsync<Abbruchprobe>(() => welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 1,
            interactor: welt.Ausgliedern(teilaufgabenhaken: new Teilaufgabenhaken(NachDemErstenEreignis: _ => throw new Abbruchprobe()))));
        Assert.ThrowsAsync<Abbruchprobe>(() => welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 1,
            interactor: welt.Ausgliedern(teilaufgabenhaken: new Teilaufgabenhaken(NachDemSchreiben: _ => throw new Abbruchprobe()))));

        Assert.That(await welt.BestandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task S2_e_Wenn_der_Weckruf_nach_dem_Commit_wirft_dann_bleiben_die_Daten_und_die_Antwort_ist_der_Erfolg()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, b, _) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        var vorher = await welt.BestandAsync();

        var ergebnis = await welt.Ausgliedern(verteiler: null, kennung: null).AusfuehrenAsync(welt.Mi, new Aufgabenkennung(welt.T1), new Teilaufgabenkennung(b),
            new Ausgliederungsanfrage("entwicklung", 1, null));
        var werfend = new TeilaufgabeAusgliedern(welt.Verbindung, welt.Welt.Lese.Welt.Uhr, new WerfenderVerteiler(), Guid.NewGuid);
        var c = (await welt.Welt.ZeilenAsync(welt.T1))[1].Split('|')[1];
        var mitFehler = await werfend.AusfuehrenAsync(welt.Mi, new Aufgabenkennung(welt.T1), new Teilaufgabenkennung(Guid.Parse(c)), new Ausgliederungsanfrage("entwicklung", 1, null));

        Assert.That(ergebnis, Is.TypeOf<Ausgliederungsergebnis.Ausgegliedert>());
        Assert.That(mitFehler, Is.TypeOf<Ausgliederungsergebnis.Ausgegliedert>(), "ein Fehler beim Wecken ändert die Schreibung und die Antwort nicht");
        Assert.That(await welt.BestandAsync(), Is.Not.EqualTo(vorher));
        Assert.That(await welt.Welt.ReihenfolgeAsync(welt.T1), Is.EqualTo(new[] { "A" }), "beide ausgegliedert, A bleibt");
    }

    [Test]
    public async Task H4_M6_Wenn_die_Meldungen_gesendet_werden_dann_ist_die_Schreibung_schon_festgeschrieben()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, b, _) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        welt.Welt.Verteiler.Meldungen.Clear();

        await welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 1);

        Assert.That(welt.Welt.Verteiler.Meldungen.Count(meldung => meldung.WarSichtbar), Is.EqualTo(4), "jede Meldung bestätigt ihre Zeile in der Datenbank");
        Assert.That(welt.Welt.Verteiler.Meldungen.Count(meldung => !meldung.WarSichtbar), Is.Zero, "keine vor dem Commit");
    }

    [Test]
    public async Task S3_Wenn_zwei_Anfragen_dieselbe_Teilaufgabe_zugleich_ausgliedern_wollen_dann_gewinnt_genau_eine_und_die_andere_findet_sie_nicht_mehr()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, b, _) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        var gehalten = new TaskCompletionSource();
        var erste = welt.Ausgliedern(teilaufgabenhaken: new Teilaufgabenhaken(NachDemSperren: async _ => await gehalten.Task));
        var vorher = await welt.AnzahlAufgabenAsync();

        var ersteAufgabe = welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 1, interactor: erste);
        var zweiteAufgabe = welt.AusgliedernAsync(welt.Sa, welt.T1, b, "entwicklung", 1, interactor: welt.Ausgliedern(teilaufgabenhaken: new Teilaufgabenhaken()));
        await welt.Welt.WarteBisEinZugriffAnDerSperreHaengtAsync();
        gehalten.SetResult();
        var ergebnisse = await Task.WhenAll(ersteAufgabe, zweiteAufgabe);

        Assert.That(ergebnisse.Count(ergebnis => ergebnis is Ausgliederungsergebnis.Ausgegliedert), Is.EqualTo(1), "genau ein 201");
        Assert.That(ergebnisse.Count(ergebnis => ergebnis is Ausgliederungsergebnis.TeilaufgabeNichtGefunden), Is.EqualTo(1), "die andere: die Teilaufgabe ist unter der Sperre schon weg");
        Assert.That(await welt.AnzahlAufgabenAsync(), Is.EqualTo(vorher + 1), "nie zwei Aufgaben");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeAusgliederung;"), Is.EqualTo(1));
    }

    [Test]
    public async Task S6_Wenn_Ausgliedern_und_Aendern_derselben_Teilaufgabe_zugleich_laufen_dann_gilt_entweder_der_geprueften_Stand_oder_es_ist_ein_Konflikt()
    {
        foreach (var ausgliedernZuerst in new[] { true, false })
        {
            await using var welt = await Ausgliederungswelt.AnlegenAsync();
            var (_, b, _) = await welt.GibT1KlasseLabelsUndMarkenAsync();
            var gehalten = new TaskCompletionSource();
            var aufgabenVorher = await welt.AnzahlAufgabenAsync();
            var haken = new Teilaufgabenhaken(NachDemSperren: async _ => await gehalten.Task);
            Task<Ausgliederungsergebnis> ausgliedern;
            Task<Teilaufgabenergebnis> aendern;
            if (ausgliedernZuerst)
            {
                ausgliedern = welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 1, interactor: welt.Ausgliedern(teilaufgabenhaken: haken));
                await Task.Delay(300);
                aendern = welt.Welt.AendereAsync(welt.Sa, welt.T1, b, new Teilaufgabenaenderung("B neu", null, null, 1));
            }
            else
            {
                aendern = welt.Welt.AendereAsync(welt.Sa, welt.T1, b, new Teilaufgabenaenderung("B neu", null, null, 1), haken);
                await Task.Delay(300);
                ausgliedern = welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 1);
            }

            await welt.Welt.WarteBisEinZugriffAnDerSperreHaengtAsync();
            gehalten.SetResult();
            await Task.WhenAll(ausgliedern, aendern);

            if (ausgliedernZuerst)
            {
                Assert.That((await ausgliedern), Is.TypeOf<Ausgliederungsergebnis.Ausgegliedert>());
                Assert.That(Ausgliederungswelt.Ausgegliedert(await ausgliedern).Titel, Is.EqualTo("B"), "die neue Aufgabe trägt den geprüften Text");
                Assert.That(await aendern, Is.TypeOf<Teilaufgabenergebnis.TeilaufgabeNichtGefunden>(), "das PATCH findet die Teilaufgabe nicht mehr");
            }
            else
            {
                Assert.That(await aendern, Is.TypeOf<Teilaufgabenergebnis.Geaendert>());
                Assert.That(await ausgliedern, Is.TypeOf<Ausgliederungsergebnis.Veraltet>(), "das Ändern gewann: das Ausgliedern ist ein Konflikt");
                Assert.That(await welt.AnzahlAufgabenAsync(), Is.EqualTo(aufgabenVorher), "keine neue Aufgabe mit altem Stand und neuem Text");
            }
        }
    }

    [Test]
    public async Task S7_Wenn_zugleich_angelegt_und_ausgegliedert_wird_dann_bleiben_die_Stellen_lueckenlos_und_es_gibt_weder_Deadlock_noch_Duplikat()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, b, c) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        var gehalten = new TaskCompletionSource();
        var ausgliedern = welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 1,
            interactor: welt.Ausgliedern(teilaufgabenhaken: new Teilaufgabenhaken(NachDemSperren: async _ => await gehalten.Task)));
        await Task.Delay(300);
        var anlegen = welt.Welt.LegeAnAsync(welt.Mi, welt.T1, "Neu");
        var entfernen = welt.Welt.EntferneAsync(welt.Mi, welt.T1, [Teilaufgabenwelt.Wunsch(c, 1)]);
        await welt.Welt.WarteBisEinZugriffAnDerSperreHaengtAsync();
        gehalten.SetResult();

        await Task.WhenAll(ausgliedern, anlegen, entfernen);

        Assert.That(await ausgliedern, Is.TypeOf<Ausgliederungsergebnis.Ausgegliedert>());
        var stellen = (await welt.Welt.ZeilenAsync(welt.T1)).Select(zeile => zeile.Split('|')[0]).ToArray();
        Assert.That(stellen, Is.EqualTo(Enumerable.Range(1, stellen.Length).Select(zahl => zahl.ToString())), "lückenlos 1…n");
    }

    [Test]
    public async Task S8_Wenn_zwanzigmal_Ausgliedern_gleichzeitig_mit_Anlegen_auf_demselben_Zielboard_laeuft_dann_gibt_es_keinen_Deadlock_und_die_Nummern_sind_lueckenlos()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var texte = Enumerable.Range(1, 20).Select(zahl => $"Teil {zahl}").ToArray();
        var kennungen = new List<Guid>();
        foreach (var text in texte)
        {
            kennungen.Add(await welt.Welt.LegeAnUndLiesAsync(welt.Mi, welt.T1, text));
        }

        var naechste = await welt.NaechsteNummerAsync();
        var ausgliedern = kennungen.Select(kennung => Task.Run(() => welt.AusgliedernAsync(welt.Mi, welt.T1, kennung, "entwicklung", 1))).ToArray();
        var anlegen = Enumerable.Range(0, 20).Select(zahl => Task.Run(() => new KanbanE.BL.Aufgaben.AufgabeAnlegen(welt.Verbindung, welt.Welt.Lese.Welt.Uhr, new LeererEreignisverteiler(), Guid.NewGuid)
            .AusfuehrenAsync(welt.Mi, new KanbanE.BL.Aufgaben.Aufgabenanfrage($"Anlage {zahl}", "entwicklung", [], null)))).ToArray();

        var ergebnisse = await Task.WhenAll(ausgliedern);
        await Task.WhenAll(anlegen);

        Assert.That(ergebnisse, Is.All.TypeOf<Ausgliederungsergebnis.Ausgegliedert>(), "kein 1205, kein 2627, kein 500");
        var nummern = await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT STRING_AGG(CAST(Nummer AS NVARCHAR(10)), ',') WITHIN GROUP (ORDER BY Nummer) FROM dbo.Aufgabe WHERE NummernkreisId = (SELECT Id FROM dbo.Nummernkreis WHERE Kennung = N'entwicklung');");
        Assert.That(nummern, Is.EqualTo(string.Join(',', Enumerable.Range(1, (int)naechste - 1 + 40))), "eindeutig und ohne Lücke");
        Assert.That(await welt.Welt.ZeilenAsync(welt.T1), Is.Empty);
    }

    [Test]
    public async Task S9_Wenn_das_Recht_am_Zielboard_nach_der_Pruefung_entzogen_wird_dann_ist_das_Ergebnis_vor_oder_nach_dem_Entzug_nie_ein_Teilzustand()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, b, _) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        var vorher = await welt.BestandAsync();
        var entzogen = new Ausgliederungshaken(NachDerPruefung: async _ =>
        {
            await welt.Welt.Lese.Welt.EntziehAsync(welt.Entwicklung, welt.Mi);
            await welt.Welt.Lese.Welt.GewaehreAsync(welt.Entwicklung, welt.Mi, 1);
        });

        var ergebnis = await welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 1, interactor: welt.Ausgliedern(haken: entzogen));

        var istVor = ergebnis is Ausgliederungsergebnis.Ausgegliedert;
        if (istVor)
        {
            Assert.That(await welt.Welt.ReihenfolgeAsync(welt.T1), Is.EqualTo(new[] { "A", "C" }), "Erfolg heißt: Aufgabe da und Teilaufgabe weg");
            Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeAusgliederung;"), Is.EqualTo(1));
        }
        else
        {
            Assert.That(await welt.BestandAsync(), Is.EqualTo(vorher), "sonst nichts");
        }
    }

    [Test]
    public async Task T8_M8_Wenn_die_Nummer_gezogen_wird_dann_ist_es_der_letzte_Schreibvorgang_nach_dem_Entfernen_und_der_Spur()
    {
        await using var welt = await Ausgliederungswelt.AnlegenAsync();
        var (_, b, _) = await welt.GibT1KlasseLabelsUndMarkenAsync();
        var vorher = await welt.NaechsteNummerAsync() - 1;
        var gesehen = new List<long>();
        async Task<long> LetzteUnbestaetigtAsync() =>
            (long)(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT Letzte FROM dbo.Nummernkreis WITH (NOLOCK) WHERE Kennung = N'entwicklung';"))!;
        var haken = new Ausgliederungshaken(
            NachDemAnlegen: async _ => gesehen.Add(await LetzteUnbestaetigtAsync()),
            NachDemEntfernen: async _ => gesehen.Add(await LetzteUnbestaetigtAsync()),
            NachDerSpur: async _ => gesehen.Add(await LetzteUnbestaetigtAsync()),
            NachDerNummer: async _ => gesehen.Add(await LetzteUnbestaetigtAsync()));

        await welt.AusgliedernAsync(welt.Mi, welt.T1, b, "entwicklung", 1, interactor: welt.Ausgliedern(haken: haken));

        Assert.That(gesehen, Is.EqualTo(new[] { vorher, vorher, vorher, vorher + 1 }), "der Zähler bewegt sich erst nach dem Entfernen und der Spur");
    }

    private sealed class WerfenderVerteiler : IEreignisverteiler
    {
        public Task MeldenAsync(GeschriebenesEreignis ereignis) => throw new InvalidOperationException("Weckruf kaputt");
    }
}
