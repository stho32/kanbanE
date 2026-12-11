using System.Text.Json;
using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Aufgaben.Aufgabenherkunft;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;
using Serilog.Core;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Aufgabenherkunft;

// B0535–B0537 (R00047 K1–K3; Angriffsmatrix I0108 B1, B2, B5, E2, E6, E7, H1, H2, R4, S1, S2, S4, S5, S10) gegen SQL Server mit
// aufzeichnendem Verteiler; Wettläufe deterministisch über Haken.
[TestFixture]
public sealed class AufgabenherkunftAendernTests
{
    [Test]
    public async Task K1_S1_H1_Wenn_mi_setzt_wiederholt_ein_zweites_setzt_entfernt_und_wiederholt_dann_rechnet_das_Rechenbeispiel()
    {
        await using var welt = await Herkunftswelt.AnlegenAsync();
        var mi = welt.Mi;

        var gesetzt = Herkunftswelt.Geaendert(await welt.SetztAsync(mi, welt.Rechnung, "kd:I0007"));
        var wiederholt = Herkunftswelt.Unveraendert(await welt.SetztAsync(mi, welt.Rechnung, "kd:I0007"));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(2), "keine Meldung ohne Änderung");
        var zweites = Herkunftswelt.Geaendert(await welt.SetztAsync(mi, welt.Rechnung, "kd:R00014"));
        var entfernt = Herkunftswelt.Geaendert(await welt.EntferntAsync(mi, welt.Rechnung, "kd:I0007"));
        var nochmal = Herkunftswelt.Unveraendert(await welt.EntferntAsync(mi, welt.Rechnung, "kd:I0007"));

        Assert.That(new[] { gesetzt, wiederholt, zweites, entfernt, nochmal }.Select(bild => bild.Kopf.Version), Is.EqualTo(new[] { 2, 2, 3, 4, 4 }));
        Assert.That(new[] { gesetzt, wiederholt, zweites, entfernt, nochmal }.Select(bild => string.Join(",", Aufgabenlesewelt.Herkunft(bild))),
            Is.EqualTo(new[] { "kd:I0007", "kd:I0007", "kd:I0007,kd:R00014", "kd:R00014", "kd:R00014" }));
        Assert.That(await welt.StandAsync(welt.Rechnung), Is.EqualTo($"4|{Herkunftswelt.Jetzt:O}|{mi.Id}"));
        var person = $"{mi.Id}|{mi.EigenePersonId}|<null>";
        Assert.That(await welt.HistorieAsync(welt.Rechnung), Is.EqualTo(new[]
        {
            $"aufgabe.herkunft|{Herkunftswelt.Wert(welt.Kd, "I0007")}|<null>|{person}",
            $"aufgabe.herkunft|{Herkunftswelt.Wert(welt.Kd, "R00014")}|<null>|{person}",
            $"aufgabe.herkunft|<null>|{Herkunftswelt.Wert(welt.Kd, "I0007")}|{person}"
        }), "je Änderung eine Zeile per Primärschlüssel, ohne Kürzel");
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(6));
        Assert.That(welt.Meldungen(), Is.All.EndsWith($"|aufgabe.geaendert|{welt.Rechnung}|sichtbar"), "erst nach dem Commit");
        Assert.That(welt.Meldungen().Select(meldung => meldung.Split('|')[0]).Distinct(),
            Is.EquivalentTo(new[] { welt.Lese.Entwicklung.Id.ToString(), welt.Lese.Personal.Id.ToString() }));
    }

    [Test]
    public async Task K2_E1_E2_Wenn_Form_oder_Register_nicht_passen_dann_wird_vor_der_Aufgabe_abgewiesen_auch_an_unsichtbaren()
    {
        await using var welt = await Herkunftswelt.AnlegenAsync();
        var gehalt = await welt.Lese.LegeAnAsync(welt.Lese.Personal, "Gehalt prüfen", "Zu erledigen");

        foreach (var aufgabe in new[] { welt.Rechnung, gehalt, Guid.NewGuid() })
        {
            foreach (var element in new[] { "I0007", ":I0007", "kd:", "kd:I 0007", "KD:I0007", "kd:‮I0007", "kd:" + new string('a', 101) })
            {
                Assert.That(await welt.SetztAsync(welt.Mi, aufgabe, element), Is.TypeOf<Aufgabenherkunftsergebnis.HerkunftUngueltig>(), element);
                Assert.That(await welt.EntferntAsync(welt.Mi, aufgabe, element), Is.TypeOf<Aufgabenherkunftsergebnis.HerkunftUngueltig>(), element);
            }

            foreach (var element in new[] { "xx:I0007", "zzzzzzzz:I0007" })
            {
                Assert.That(await welt.SetztAsync(welt.Mi, aufgabe, element), Is.TypeOf<Aufgabenherkunftsergebnis.AnwendungUnbekannt>(), element);
                Assert.That(await welt.EntferntAsync(welt.Mi, aufgabe, element), Is.TypeOf<Aufgabenherkunftsergebnis.AnwendungUnbekannt>(), element);
            }
        }

        Assert.That(welt.Meldungen(), Is.Empty);
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeHerkunft;"), Is.Zero);
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Aufgabe WHERE Version <> 1;"), Is.Zero);
        Herkunftswelt.Geaendert(await welt.SetztAsync(welt.Mi, welt.Rechnung, "kd2:I0007"));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(2), "Positivkontrolle: kd2 ist registriert und nirgends benutzt");
    }

    [Test]
    public async Task K3_B1_B2_B5_Wenn_jb_ohne_Recht_mi_an_fremder_unbekannter_oder_nur_geloeschter_Aufgabe_aendert_dann_verraet_keine_Antwort_etwas()
    {
        await using var welt = await Herkunftswelt.AnlegenAsync();
        var gehalt = await welt.Lese.LegeAnAsync(welt.Lese.Personal, "Gehalt prüfen", "Zu erledigen");
        var archiv = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Lese.Welt, "Archiv");
        await welt.Lese.Welt.GewaehreAsync(archiv, welt.Mi, 2);
        var imArchiv = await welt.Lese.LegeAnAsync(archiv, "Archiviert", "Zu erledigen");
        await welt.Lese.Welt.LoescheBoardAsync(archiv);
        var voll = await welt.Lese.LegeAnAsync(welt.Lese.Personal, "Voll", "Zu erledigen");
        await welt.GibHerkunftAsync(voll, 20);
        await welt.GibHerkunftAsync(gehalt, 1);
        await welt.GibHerkunftAsync(welt.Rechnung, 20);

        var unsichtbar = new List<Aufgabenherkunftsergebnis>();
        foreach (var aufgabe in new[] { gehalt, Guid.NewGuid(), imArchiv, voll })
        {
            unsichtbar.Add(await welt.SetztAsync(welt.Mi, aufgabe, "kd:I0007"));
            unsichtbar.Add(await welt.SetztAsync(welt.Mi, aufgabe, "kd:h01"));
            unsichtbar.Add(await welt.EntferntAsync(welt.Mi, aufgabe, "kd:h01"));
            unsichtbar.Add(await welt.EntferntAsync(welt.Mi, aufgabe, "kd:I0007"));
        }

        var jb = new[]
        {
            await welt.SetztAsync(welt.Jb, welt.Rechnung, "kd:I0007"), await welt.SetztAsync(welt.Jb, welt.Rechnung, "kd:h01"),
            await welt.EntferntAsync(welt.Jb, welt.Rechnung, "kd:h01"), await welt.EntferntAsync(welt.Jb, welt.Rechnung, "kd:I0007")
        };

        Assert.That(unsichtbar, Is.All.TypeOf<Aufgabenherkunftsergebnis.HerkunftOhneSichtbareAufgabe>(), "nie unverändert oder zu viele an Unsichtbarem");
        Assert.That(jb, Is.All.TypeOf<Aufgabenherkunftsergebnis.OhneBearbeitungsrecht>(), "Recht vor zu viele vor unverändert");
        Assert.That(welt.Meldungen(), Is.Empty);
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeEreignis WHERE Art = 'aufgabe.herkunft';"), Is.Zero);
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Aufgabe WHERE Version <> 1;"), Is.Zero);
        var ohnePlatz = await welt.Lese.LegeOhnePlatzAnAsync("Ohne Platz");
        Herkunftswelt.Geaendert(await welt.SetztAsync(welt.Superadmin, gehalt, "kd:I0007"));
        Herkunftswelt.Geaendert(await welt.SetztAsync(welt.Superadmin, ohnePlatz, "kd:I0007"));
        Assert.That(welt.Meldungen().Select(meldung => meldung.Split('|')[0]), Is.EqualTo(new[] { welt.Lese.Personal.Id.ToString() }),
            "Superadmin: an Gehalt eine Meldung an Personal, ohne Platz keine");
    }

    [Test]
    public async Task K2_Wenn_die_Aufgabe_20_Herkuenfte_hat_dann_ist_die_21_zu_viel_und_eine_vorhandene_bleibt_unveraendert()
    {
        await using var welt = await Herkunftswelt.AnlegenAsync();
        await welt.GibHerkunftAsync(welt.Rechnung, 20);

        var einundzwanzigste = await welt.SetztAsync(welt.Mi, welt.Rechnung, "kd:h21");
        var vorhandene = await welt.SetztAsync(welt.Mi, welt.Rechnung, "kd:h20");

        Assert.That(einundzwanzigste, Is.EqualTo(new Aufgabenherkunftsergebnis.ZuVieleHerkuenfte(new KanbanE.BL.Aufgaben.Lesen.Aufgabenkennung(welt.Rechnung))));
        Herkunftswelt.Unveraendert(vorhandene);
        Assert.That(await welt.GespeicherteHerkunftAsync(welt.Rechnung), Has.Length.EqualTo(20));
        Assert.That(welt.Meldungen(), Is.Empty);
        Herkunftswelt.Geaendert(await welt.EntferntAsync(welt.Mi, welt.Rechnung, "kd:h20"));
        Herkunftswelt.Geaendert(await welt.SetztAsync(welt.Mi, welt.Rechnung, "kd:h21"));
    }

    [Test]
    public async Task S2_Wenn_zwei_Schreiber_beide_die_20_Herkunft_setzen_wollen_dann_gelingt_genau_einer()
    {
        await using var welt = await Herkunftswelt.AnlegenAsync();
        await welt.GibHerkunftAsync(welt.Rechnung, 19);
        Task<Aufgabenherkunftsergebnis>? zweiter = null;
        var haken = new Aufgabenherkunftshaken(VorDemSchreiben: async _ =>
        {
            zweiter = welt.SetztAsync(welt.Superadmin, welt.Rechnung, "kd:h20");
            await welt.WarteBisBlockiertOderFertigAsync(zweiter);
        });

        var erster = await welt.SetztAsync(welt.Mi, welt.Rechnung, "kd:h21", haken);
        var ergebnisZweiter = await zweiter!;

        Herkunftswelt.Geaendert(erster);
        Assert.That(ergebnisZweiter, Is.TypeOf<Aufgabenherkunftsergebnis.ZuVieleHerkuenfte>());
        Assert.That(await welt.GespeicherteHerkunftAsync(welt.Rechnung), Has.Length.EqualTo(20));
    }

    [Test]
    public async Task S4_Wenn_zwei_dasselbe_Element_gleichzeitig_setzen_dann_eine_Zeile_ein_Stand_eine_Historienzeile()
    {
        await using var welt = await Herkunftswelt.AnlegenAsync();
        Task<Aufgabenherkunftsergebnis>? zweiter = null;
        var haken = new Aufgabenherkunftshaken(VorDemSchreiben: async _ =>
        {
            zweiter = welt.SetztAsync(welt.Mi, welt.Rechnung, "kd:I0007");
            await welt.WarteBisBlockiertOderFertigAsync(zweiter);
        });

        var erster = await welt.SetztAsync(welt.Mi, welt.Rechnung, "kd:I0007", haken);
        var ergebnisZweiter = await zweiter!;

        Herkunftswelt.Geaendert(erster);
        Herkunftswelt.Unveraendert(ergebnisZweiter);
        Assert.That(await welt.GespeicherteHerkunftAsync(welt.Rechnung), Is.EqualTo(new[] { $"{welt.Kd}:I0007" }));
        Assert.That(await welt.StandAsync(welt.Rechnung), Does.StartWith("2|"));
        Assert.That(await welt.HistorieAsync(welt.Rechnung), Has.Length.EqualTo(1));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(2));
    }

    [Test]
    public async Task S5_Wenn_zwei_dasselbe_Element_gleichzeitig_entfernen_dann_ein_Stand_eine_Historienzeile()
    {
        await using var welt = await Herkunftswelt.AnlegenAsync();
        Herkunftswelt.Geaendert(await welt.SetztAsync(welt.Mi, welt.Rechnung, "kd:I0007"));
        Task<Aufgabenherkunftsergebnis>? zweiter = null;
        var haken = new Aufgabenherkunftshaken(VorDemSchreiben: async _ =>
        {
            zweiter ??= welt.EntferntAsync(welt.Superadmin, welt.Rechnung, "kd:I0007");
            await welt.WarteBisBlockiertOderFertigAsync(zweiter);
        });

        var erster = await welt.EntferntAsync(welt.Mi, welt.Rechnung, "kd:I0007", haken);
        var ergebnisZweiter = await zweiter!;

        Herkunftswelt.Geaendert(erster);
        Herkunftswelt.Unveraendert(ergebnisZweiter);
        Assert.That(await welt.StandAsync(welt.Rechnung), Does.StartWith("3|"));
        Assert.That(await welt.HistorieAsync(welt.Rechnung), Has.Length.EqualTo(2));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(4));
    }

    [Test]
    public async Task E6_E7_Wenn_Verweise_sich_nur_binaer_unterscheiden_dann_sind_es_zwei_und_Entfernen_trifft_genau_eines()
    {
        await using var welt = await Herkunftswelt.AnlegenAsync();

        Herkunftswelt.Geaendert(await welt.SetztAsync(welt.Mi, welt.Rechnung, "kd:I0007"));
        Herkunftswelt.Geaendert(await welt.SetztAsync(welt.Mi, welt.Rechnung, "kd:i0007"));
        Herkunftswelt.Geaendert(await welt.SetztAsync(welt.Mi, welt.Rechnung, "kd:Straße"));
        Herkunftswelt.Geaendert(await welt.EntferntAsync(welt.Mi, welt.Rechnung, "kd:i0007"));
        Herkunftswelt.Unveraendert(await welt.EntferntAsync(welt.Mi, welt.Rechnung, "kd:STRASSE"));
        Herkunftswelt.Unveraendert(await welt.SetztAsync(welt.Mi, welt.Rechnung, "kd:Straße"));

        Assert.That(await welt.GespeicherteHerkunftAsync(welt.Rechnung), Is.EqualTo(new[] { $"{welt.Kd}:I0007", $"{welt.Kd}:Straße" }));
        Assert.That(await welt.StandAsync(welt.Rechnung), Does.StartWith("5|"));
    }

    [Test]
    public async Task S10_Wenn_nach_der_Historienzeile_ein_Fehler_auftritt_dann_bleiben_Herkunft_Stand_und_Historie_und_es_gibt_keine_Meldung()
    {
        await using var welt = await Herkunftswelt.AnlegenAsync();
        await Datenbank.FuehreAusAsync(welt.Verbindung, """
            CREATE TRIGGER dbo.Haken_NachHistorie ON dbo.AufgabeEreignis AFTER INSERT AS
            BEGIN
                THROW 50099, N'Haken nach der Historienzeile', 1;
            END;
            """);

        var fehler = Assert.ThrowsAsync<SqlException>(() => welt.SetztAsync(welt.Mi, welt.Rechnung, "kd:I0007"));

        Assert.That(fehler!.Number, Is.EqualTo(50099));
        Assert.That(await welt.GespeicherteHerkunftAsync(welt.Rechnung), Is.Empty);
        Assert.That(await welt.StandAsync(welt.Rechnung), Does.StartWith("1|"));
        Assert.That(welt.Meldungen(), Is.Empty);
    }

    [Test]
    public async Task R4_Wenn_die_Anwendung_zwischen_Aufloesen_und_Schreiben_entfernt_wird_dann_ist_sie_unbekannt_und_nichts_geschrieben()
    {
        await using var welt = await Herkunftswelt.AnlegenAsync();
        var pflege = new AnwendungsregisterPflegen(new AnwendungRepository(welt.Verbindung), welt.Lese.Welt.Uhr, Logger.None);
        AnwendungspflegeErgebnis? entfernt = null;
        var haken = new Aufgabenherkunftshaken(NachDerAufloesung: async _ => entfernt = await pflege.EntfernenAsync(welt.Superadmin, "gw"));

        var ergebnis = await welt.SetztAsync(welt.Mi, welt.Rechnung, "gw:9", haken);

        Assert.That(entfernt!.Fehlercode, Is.Null, "gw war unbenutzt und ist fort");
        Assert.That(ergebnis, Is.TypeOf<Aufgabenherkunftsergebnis.AnwendungUnbekannt>());
        Assert.That(await welt.GespeicherteHerkunftAsync(welt.Rechnung), Is.Empty);
        Assert.That(await welt.StandAsync(welt.Rechnung), Does.StartWith("1|"));
        Assert.That(welt.Meldungen(), Is.Empty);
    }

    [TestCase("\",\"anwendungId\":99,\"x\":\"")]
    [TestCase("\\")]
    [TestCase("</script>")]
    [TestCase("😀😀😀")]
    public async Task H2_Wenn_der_Verweis_wie_JSON_aussieht_dann_ist_der_Historienwert_ein_Wert_mit_der_echten_Id(string verweis)
    {
        await using var welt = await Herkunftswelt.AnlegenAsync();

        var ergebnis = await welt.SetztAsync(welt.Mi, welt.Rechnung, "kd:" + verweis);

        Assert.That(((Aufgabenherkunftsergebnis.HerkunftGeaendert)ergebnis).Laenge, Is.EqualTo(verweis.EnumerateRunes().Count()));
        var wert = (string)(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT NeuerWert FROM dbo.AufgabeEreignis WHERE Art = 'aufgabe.herkunft';"))!;
        using var json = JsonDocument.Parse(wert);
        Assert.That(json.RootElement.EnumerateObject().Select(feld => feld.Name), Is.EqualTo(new[] { "anwendungId", "verweis" }));
        Assert.That(json.RootElement.GetProperty("anwendungId").GetInt32(), Is.EqualTo(welt.Kd));
        Assert.That(json.RootElement.GetProperty("verweis").GetString(), Is.EqualTo(verweis));
    }
}
