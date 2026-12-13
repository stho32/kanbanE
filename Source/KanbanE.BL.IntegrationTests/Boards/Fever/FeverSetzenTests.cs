using KanbanE.BL.Boardkopie;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Boards.Fever;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards.Fever;

// B1336–B1341 (R00131, Angriffsmatrix I0081 E1–E8, G1–G12, H1–H8, J1–J7): Lesestelle, Handlung, Ereignis und Duplizieren gegen den SQL Server.
[TestFixture]
public sealed class FeverSetzenTests
{
    private const int Laeufe = 50;
    private static readonly DateOnly Ziel = new(2027, 3, 31);

    [Test]
    public async Task Wenn_nichts_gesetzt_ist_dann_gelten_die_Vorgaben_alle_sieben_Felder_stehen_in_vorgabe_ausser_Puffer_und_Zieltermin_und_Lesen_legt_keine_Zeile_an()
    {
        await using var welt = await Feverwelt.MitBoardAsync();

        var stand = await welt.Lesestelle.LiesAsync(welt.Board.Id);

        Assert.That(Text(stand!), Is.EqualTo(Text(new Fevereinstellung(null, 95, 5, new Feverzone(10, 70), new Feverzone(30, 100), 1, null, ["perzentil", "wochentage", "gelb", "rot", "aufloesung"]))));
        Assert.That(await welt.ZeilenAsync(), Is.Zero, "Lesen legt keine Zeile an");
    }

    [Test]
    public async Task Wenn_die_Lesestelle_ein_unbekanntes_oder_gelöschtes_Board_liest_dann_liefert_sie_nichts()
    {
        await using var welt = await Feverwelt.MitBoardAsync();

        Assert.That(await welt.Lesestelle.LiesAsync(999999), Is.Null);
    }

    [Test]
    public async Task Wenn_die_Lesestelle_liest_dann_ist_es_eine_einzige_Anweisung()
    {
        await using var welt = await Feverwelt.MitBoardAsync();
        using var zaehler = new Abfragezaehler(welt.Verbindung);
        var vorher = zaehler.Messe();

        await welt.Lesestelle.LiesAsync(welt.Board.Id);

        Assert.That(Abfragezaehler.Unterschied(vorher, zaehler.Messe())[Abfragezaehler.Fever], Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_ein_Wert_gesetzt_wird_dann_steht_er_in_der_Zeile_und_alle_anderen_Spalten_bleiben_NULL_mit_einem_Ereignis_und_einem_Weckruf_ohne_Inhalt()
    {
        await using var welt = await Feverwelt.MitBoardAsync();

        var ergebnis = await welt.SetzeAsync(Feverwelt.Aenderung(puffer: Feverangabe<int>.Setze(14)));

        var stand = ((Feverergebnis.Gesetzt)ergebnis).Stand;
        Assert.That(stand.Puffer, Is.EqualTo(14));
        Assert.That(stand.Vorgabe, Is.EqualTo(new[] { "perzentil", "wochentage", "gelb", "rot", "aufloesung" }));
        Assert.That((await welt.ZeileAsync()).Split('|').Take(7), Is.EqualTo(new[] { "14", "-", "-", "---", "---", "-", "-" }), "nur die eigene Spalte ist geschrieben");
        Assert.That(await welt.VerlaufswerteAsync("board.fever-gesetzt"), Is.EqualTo("{\"puffer\":null}>{\"puffer\":14}"));
        Assert.That(welt.Verteiler.Meldungen.Select(meldung => (meldung.Ereignis.Art, meldung.WarSichtbar)), Is.EqualTo(new[] { ("board.fever-geaendert", true) }));
    }

    [Test]
    public async Task Wenn_mehrere_Felder_in_einem_Zug_gesetzt_werden_dann_ist_es_ein_Ereignis_mit_Alt_und_Neu_nur_der_geaenderten()
    {
        await using var welt = await Feverwelt.MitBoardAsync();
        await welt.SetzeAsync(Feverwelt.Aenderung(puffer: Feverangabe<int>.Setze(14), perzentil: Feverangabe<int>.Setze(85)));
        welt.Verteiler.Meldungen.Clear();

        var ergebnis = await welt.SetzeAsync(Feverwelt.Aenderung(perzentil: Feverangabe<int>.Setze(70), gelb: Feverangabe<Feverzone>.Setze(new Feverzone(20, 60)),
            zieltermin: Feverangabe<DateOnly>.Setze(Ziel), aufloesung: Feverangabe<int>.Setze(7)));

        Assert.That(ergebnis, Is.TypeOf<Feverergebnis.Gesetzt>());
        Assert.That(await welt.VerlaufAsync("board.fever-gesetzt"), Is.EqualTo(2));
        Assert.That((await welt.VerlaufswerteAsync("board.fever-gesetzt")).Split(';')[1],
            Is.EqualTo("{\"perzentil\":85,\"gelb\":null,\"aufloesung\":null,\"zieltermin\":null}>{\"perzentil\":70,\"gelb\":{\"von\":20,\"bis\":60},\"aufloesung\":\"woche\",\"zieltermin\":\"2027-03-31\"}"));
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(1));
        Assert.That((await welt.ZeileAsync()).Split('|').Take(7), Is.EqualTo(new[] { "14", "70", "-", "20-60", "---", "7", "2027-03-31" }));
    }

    [Test]
    public async Task Wenn_derselbe_Stand_noch_einmal_gesetzt_wird_dann_aendert_sich_nichts_kein_Ereignis_kein_Weckruf_keine_Zeile()
    {
        await using var welt = await Feverwelt.MitBoardAsync();

        var ergebnis = await welt.SetzeAsync(Feverwelt.Aenderung(puffer: Feverangabe<int>.Zuruecksetzen, perzentil: Feverangabe<int>.Zuruecksetzen));

        Assert.That(ergebnis, Is.TypeOf<Feverergebnis.Unveraendert>());
        Assert.That(await welt.ZeilenAsync(), Is.Zero, "Zurücksetzen auf einem Board ohne Zeile legt keine an");
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);

        await welt.SetzeAsync(Feverwelt.Aenderung(puffer: Feverangabe<int>.Setze(10)));
        var zeile = await welt.ZeileAsync();
        welt.Verteiler.Meldungen.Clear();
        var nochmal = await welt.SetzeAsync(Feverwelt.Aenderung(puffer: Feverangabe<int>.Setze(10)));

        Assert.That(nochmal, Is.TypeOf<Feverergebnis.Unveraendert>());
        Assert.That(await welt.ZeileAsync(), Is.EqualTo(zeile), "kein Schreiben, auch der Änderungsstempel bleibt");
        Assert.That(await welt.VerlaufAsync("board.fever-gesetzt"), Is.EqualTo(1));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task Wenn_ein_Wert_der_Vorgabe_gleicht_aber_noch_nicht_gesetzt_war_dann_ist_das_eine_wirksame_Aenderung_und_vorgabe_verliert_das_Feld()
    {
        await using var welt = await Feverwelt.MitBoardAsync();

        var ergebnis = await welt.SetzeAsync(Feverwelt.Aenderung(perzentil: Feverangabe<int>.Setze(95)));

        var stand = ((Feverergebnis.Gesetzt)ergebnis).Stand;
        Assert.That(stand.Vorgabe, Does.Not.Contain("perzentil"), "ausdrücklich gesetzt, auch wenn gleich der Vorgabe");
        Assert.That(await welt.VerlaufAsync("board.fever-gesetzt"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_ein_Feld_zurueckgesetzt_wird_dann_wird_die_Spalte_NULL_und_die_anderen_bleiben_und_vorgabe_nennt_das_Feld_wieder()
    {
        await using var welt = await Feverwelt.MitBoardAsync();
        await welt.SetzeAsync(Feverwelt.Aenderung(puffer: Feverangabe<int>.Setze(14), perzentil: Feverangabe<int>.Setze(85)));

        var ergebnis = await welt.SetzeAsync(Feverwelt.Aenderung(perzentil: Feverangabe<int>.Zuruecksetzen));

        var stand = ((Feverergebnis.Gesetzt)ergebnis).Stand;
        Assert.That((stand.Puffer, stand.Perzentil), Is.EqualTo(((int?)14, 95)));
        Assert.That(stand.Vorgabe, Does.Contain("perzentil"));
        Assert.That(await welt.VerlaufswerteAsync("board.fever-gesetzt"), Does.EndWith("{\"perzentil\":85}>{\"perzentil\":null}"));
    }

    [Test]
    public async Task Wenn_Gelb_ueber_Rot_gerutscht_waere_dann_ist_es_400_am_gemischten_Stand_und_nichts_wird_geschrieben()
    {
        await using var welt = await Feverwelt.MitBoardAsync();
        await welt.SetzeAsync(Feverwelt.Aenderung(gelb: Feverangabe<Feverzone>.Setze(new Feverzone(10, 70))));
        var zeile = await welt.ZeileAsync();
        welt.Verteiler.Meldungen.Clear();

        var ergebnis = await welt.SetzeAsync(Feverwelt.Aenderung(rot: Feverangabe<Feverzone>.Setze(new Feverzone(5, 90))));

        Assert.That(ergebnis, Is.EqualTo(new Feverergebnis.WertUngueltig(welt.Board.Id, "fever.zonen-ungueltig")), "Rot beginnt vor Gelb (gegen den gespeicherten Stand geprüft)");
        Assert.That(await welt.ZeileAsync(), Is.EqualTo(zeile));
        Assert.That(await welt.VerlaufAsync("board.fever-gesetzt"), Is.EqualTo(1));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task Wenn_die_Zone_zurueckgesetzt_wird_die_den_Stand_haelt_dann_wird_es_abgewiesen_und_nichts_geschrieben()
    {
        await using var welt = await Feverwelt.MitBoardAsync();
        await welt.SetzeAsync(Feverwelt.Aenderung(gelb: Feverangabe<Feverzone>.Setze(new Feverzone(40, 80)), rot: Feverangabe<Feverzone>.Setze(new Feverzone(50, 90))));
        var zeile = await welt.ZeileAsync();

        var ergebnis = await welt.SetzeAsync(Feverwelt.Aenderung(rot: Feverangabe<Feverzone>.Zuruecksetzen));

        Assert.That(ergebnis, Is.EqualTo(new Feverergebnis.WertUngueltig(welt.Board.Id, "fever.zonen-ungueltig")), "Rot 30→100 (Vorgabe) läge vor Gelb 40→80");
        Assert.That(await welt.ZeileAsync(), Is.EqualTo(zeile));
    }

    [Test]
    public async Task Wenn_ein_Board_ohne_Recht_oder_gar_nicht_sichtbar_ist_dann_weist_schon_der_Zugang_ab_und_unter_der_Sperre_wird_das_Recht_erneut_geprueft()
    {
        await using var welt = await Feverwelt.MitBoardAsync();
        var erlaubt = await welt.ErlaubtAsync(welt.Mi);

        await welt.Welt.EntziehAsync(welt.Board, welt.Mi);
        await welt.Welt.GewaehreAsync(welt.Board, welt.Mi, 1);
        var ergebnis = await welt.Setzen.AusfuehrenAsync(welt.Mi, erlaubt, Feverwelt.Aenderung(puffer: Feverangabe<int>.Setze(14)), default);

        Assert.That(ergebnis, Is.EqualTo(new Feverergebnis.KeinRecht(welt.Board.Id)), "das Recht fiel zwischen Vorprüfung und Sperre weg");
        Assert.That(await welt.ZeilenAsync(), Is.Zero);
        Assert.That(await welt.Zugang.PruefeAsync(welt.Welt.Jb, welt.Board.Slug, default), Is.TypeOf<Einstellungszugriff.BoardUnbekannt>(), "jb sieht das Board nicht");
        Assert.That(await welt.Zugang.PruefeAsync(welt.Mi, welt.Board.Slug, default), Is.TypeOf<Einstellungszugriff.KeinRecht>());
    }

    [Test]
    public async Task Wenn_zwei_Handlungen_verschiedene_Felder_auf_einem_Board_ohne_Zeile_setzen_dann_entsteht_genau_eine_Zeile_mit_beiden_Werten_in_beiden_Reihenfolgen_je_50_Laeufe_ohne_Verklemmung()
    {
        await using var welt = await Feverwelt.MitBoardAsync();
        for (var lauf = 0; lauf < Laeufe; lauf++)
        {
            await Datenbank.FuehreAusAsync(welt.Verbindung, $"DELETE FROM dbo.BoardFever WHERE BoardId = {welt.Board.Id};");
            var amHaken = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var frei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var haltend = new FeverSetzen(welt.Zugang, welt.Welt.Uhr, welt.Verteiler, null, async (schritt, ct) =>
            {
                amHaken.TrySetResult();
                await frei.Task.WaitAsync(ct);
            });
            var pufferZuerst = lauf % 2 == 0;
            var erster = Task.Run(() => welt.SetzeAsync(pufferZuerst ? Feverwelt.Aenderung(puffer: Feverangabe<int>.Setze(14)) : Feverwelt.Aenderung(perzentil: Feverangabe<int>.Setze(85)), null, haltend));
            await amHaken.Task.WaitAsync(TimeSpan.FromSeconds(10));
            var zweiter = Task.Run(() => welt.SetzeAsync(pufferZuerst ? Feverwelt.Aenderung(perzentil: Feverangabe<int>.Setze(85)) : Feverwelt.Aenderung(puffer: Feverangabe<int>.Setze(14))));
            Assert.That(await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, zweiter), Is.True, $"Lauf {lauf}: der zweite wartet auf die Boardsperre");
            frei.SetResult();

            Assert.That(await erster.WaitAsync(TimeSpan.FromSeconds(10)), Is.TypeOf<Feverergebnis.Gesetzt>(), $"Lauf {lauf}");
            Assert.That(await zweiter.WaitAsync(TimeSpan.FromSeconds(10)), Is.TypeOf<Feverergebnis.Gesetzt>(), $"Lauf {lauf}");
            Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1), $"Lauf {lauf}: eine Zeile, kein Primärschlüsselfehler");
            Assert.That((await welt.ZeileAsync()).Split('|').Take(2), Is.EqualTo(new[] { "14", "85" }), $"Lauf {lauf}: beide Werte stehen");
        }
    }

    [Test]
    public async Task Wenn_zwei_Handlungen_je_eine_Zone_setzen_die_erst_zusammen_gueltig_ist_dann_prueft_die_zweite_gegen_den_Stand_der_ersten()
    {
        await using var welt = await Feverwelt.MitBoardAsync();
        await welt.SetzeAsync(Feverwelt.Aenderung(gelb: Feverangabe<Feverzone>.Setze(new Feverzone(10, 70)), rot: Feverangabe<Feverzone>.Setze(new Feverzone(30, 100))));
        var amHaken = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var frei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var haltend = new FeverSetzen(welt.Zugang, welt.Welt.Uhr, welt.Verteiler, null, async (schritt, ct) =>
        {
            amHaken.TrySetResult();
            await frei.Task.WaitAsync(ct);
        });
        var ersterHebtGelb = Task.Run(() => welt.SetzeAsync(Feverwelt.Aenderung(gelb: Feverangabe<Feverzone>.Setze(new Feverzone(20, 90))), null, haltend));
        await amHaken.Task.WaitAsync(TimeSpan.FromSeconds(10));
        var zweiterSenktRot = Task.Run(() => welt.SetzeAsync(Feverwelt.Aenderung(rot: Feverangabe<Feverzone>.Setze(new Feverzone(15, 80)))));
        Assert.That(await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, zweiterSenktRot), Is.True);
        frei.SetResult();

        Assert.That(await ersterHebtGelb.WaitAsync(TimeSpan.FromSeconds(10)), Is.TypeOf<Feverergebnis.Gesetzt>());
        Assert.That(await zweiterSenktRot.WaitAsync(TimeSpan.FromSeconds(10)), Is.EqualTo(new Feverergebnis.WertUngueltig(welt.Board.Id, "fever.zonen-ungueltig")), "gegen Gelb 20→90 geprüft, nicht gegen den alten Stand");
        Assert.That((await welt.ZeileAsync()).Split('|')[3], Is.EqualTo("20-90"));
        Assert.That((await welt.ZeileAsync()).Split('|')[4], Is.EqualTo("30-100"));
    }

    [Test]
    public async Task Wenn_ein_Board_mit_gesetzter_Einstellung_dupliziert_wird_dann_traegt_die_Kopie_alle_sieben_Werte_mit_dem_Kopierer_als_Audit_und_die_Vorlage_bleibt_ohne_Ereignis_in_der_Kopie()
    {
        await using var welt = await Feverwelt.MitBoardAsync();
        await welt.SetzeAsync(Feverwelt.Aenderung(puffer: Feverangabe<int>.Setze(14), perzentil: Feverangabe<int>.Setze(85), wochentage: Feverangabe<int>.Setze(7),
            gelb: Feverangabe<Feverzone>.Setze(new Feverzone(20, 60)), rot: Feverangabe<Feverzone>.Setze(new Feverzone(40, 90)), aufloesung: Feverangabe<int>.Setze(30), zieltermin: Feverangabe<DateOnly>.Setze(Ziel)));
        var vorher = await welt.ZeileAsync();

        var kopie = await DupliziereAsync(welt, "Kopie");

        var stand = await welt.Lesestelle.LiesAsync(kopie.Id);
        Assert.That(Text(stand!), Is.EqualTo(Text(new Fevereinstellung(14, 85, 7, new Feverzone(20, 60), new Feverzone(40, 90), 30, Ziel, []))));
        Assert.That(await welt.ZeileAsync(), Is.EqualTo(vorher), "die Vorlage bleibt byte-gleich");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.BoardFever WHERE BoardId = {kopie.Id} AND AngelegtVonBenutzerId = {welt.Mi.Id} AND GeaendertVonBenutzerId = {welt.Mi.Id};"), Is.EqualTo(1));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.BoardEreignis WHERE BoardId = {kopie.Id} AND Art = 'board.fever-gesetzt';"), Is.Zero, "die Kopie beginnt ohne dieses Ereignis");
    }

    [Test]
    public async Task Wenn_ein_anderes_Board_ebenfalls_eine_Zeile_hat_dann_kopiert_die_Kopie_nur_die_Zeile_der_Vorlage()
    {
        await using var welt = await Feverwelt.MitBoardAsync();
        await welt.SetzeAsync(Feverwelt.Aenderung(puffer: Feverangabe<int>.Setze(14)));
        var anderes = await welt.Welt.MiLegtAnAsync("Betrieb");
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            INSERT INTO dbo.BoardFever (BoardId, Puffer, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 VALUES ({anderes.Id}, 99, SYSDATETIMEOFFSET(), {welt.Mi.Id}, SYSDATETIMEOFFSET(), {welt.Mi.Id});
            """);

        var kopie = await DupliziereAsync(welt, "Kopie unter Fremden");

        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.BoardFever WHERE BoardId = {kopie.Id};"), Is.EqualTo(1), "eine Zeile, nicht eine je Board");
        Assert.That((await welt.Lesestelle.LiesAsync(kopie.Id))!.Puffer, Is.EqualTo(14), "die der Vorlage, nicht die des anderen Boards");
    }

    [Test]
    public async Task Wenn_die_Vorlage_keine_Zeile_hat_dann_hat_die_Kopie_keine_und_liest_die_Vorgaben()
    {
        await using var welt = await Feverwelt.MitBoardAsync();

        var kopie = await DupliziereAsync(welt, "Kopie leer");

        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.BoardFever WHERE BoardId = {kopie.Id};"), Is.Zero);
        Assert.That((await welt.Lesestelle.LiesAsync(kopie.Id))!.Vorgabe, Has.Count.EqualTo(5));
    }

    [Test]
    public async Task Wenn_die_Vorlage_waehrend_des_Kopierens_gesetzt_wird_dann_wartet_Setzen_und_die_Kopie_bleibt_ein_Stand()
    {
        await using var welt = await Feverwelt.MitBoardAsync();
        await welt.SetzeAsync(Feverwelt.Aenderung(puffer: Feverangabe<int>.Setze(14)));
        var amSchritt = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var frei = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var duplizieren = new BoardDuplizieren(welt.Verbindung, welt.Welt.Uhr, new LeererEreignisverteiler())
        {
            Haken = async (schritt, ct) =>
            {
                if (schritt == "nach-dem-fever")
                {
                    amSchritt.TrySetResult();
                    await frei.Task.WaitAsync(ct);
                }
            }
        };
        var kopieren = Task.Run(() => duplizieren.AusfuehrenAsync(welt.Mi, welt.Board.Slug, "Kopie Wettlauf"));
        await amSchritt.Task.WaitAsync(TimeSpan.FromSeconds(10));

        var setzer = Task.Run(() => welt.SetzeAsync(Feverwelt.Aenderung(puffer: Feverangabe<int>.Setze(30))));
        Assert.That(await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, setzer), Is.True, "Setzen wartet auf die Sperre der Vorlage");
        frei.SetResult();

        var kopie = ((Kopierergebnis.Dupliziert)await kopieren.WaitAsync(TimeSpan.FromSeconds(10))).Board;
        Assert.That(await setzer.WaitAsync(TimeSpan.FromSeconds(10)), Is.TypeOf<Feverergebnis.Gesetzt>());
        Assert.That((await welt.Lesestelle.LiesAsync(kopie.Id))!.Puffer, Is.EqualTo(14), "die Kopie trägt den Stand vor dem Setzen");
    }

    // Der Stand als Text, weil die Vorgabeliste ein Verweis ist und Record-Gleichheit sie nicht wertweise vergleicht.
    private static string Text(Fevereinstellung stand) => $"{stand.Puffer}|{stand.Perzentil}|{stand.Wochentage}|{stand.Gelb}|{stand.Rot}|{stand.AufloesungInTagen}|{stand.Zieltermin}|{string.Join(',', stand.Vorgabe)}";

    private static async Task<KanbanE.BL.Boards.Board> DupliziereAsync(Feverwelt welt, string titel)
    {
        var ausgang = await new BoardDuplizieren(welt.Verbindung, welt.Welt.Uhr, new LeererEreignisverteiler()).AusfuehrenAsync(welt.Mi, welt.Board.Slug, titel);
        Assert.That(ausgang, Is.TypeOf<Kopierergebnis.Dupliziert>());
        return ((Kopierergebnis.Dupliziert)ausgang).Board;
    }
}
