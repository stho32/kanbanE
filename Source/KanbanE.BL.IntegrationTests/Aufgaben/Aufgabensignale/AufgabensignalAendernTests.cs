using KanbanE.BL.Aufgaben.Aufgabensignale;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Aufgabensignale;

// B0585–B0587 (R00050 K1–K3; Angriffsmatrix I0110 K1, K3, K4, E1–E4, B1, B2, B3, B5, M3, M9, S1, S2, S4–S6, S8, H1, H2) gegen SQL Server
// mit aufzeichnendem Verteiler; Wettläufe deterministisch über Haken.
[TestFixture]
public sealed class AufgabensignalAendernTests
{
    [Test]
    public async Task K1_S1_H1_Wenn_mi_setzt_wiederholt_ein_zweites_setzt_zuruecknimmt_und_wiederholt_dann_rechnet_das_Rechenbeispiel()
    {
        await using var welt = await Signalwelt.AnlegenAsync();
        var mi = welt.Mi;

        var gesetzt = Signalwelt.Geaendert(await welt.SetztAsync(mi, welt.Login, "fragen"));
        Assert.That(await welt.GetrageneAsync(welt.Login), Is.EqualTo(new[] { "fragen" }));
        var wiederholt = Signalwelt.Unveraendert(await welt.SetztAsync(mi, welt.Login, "fragen"));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(2), "keine Meldung ohne Änderung");
        var zweites = Signalwelt.Geaendert(await welt.SetztAsync(mi, welt.Login, "wartet"));
        Assert.That(await welt.GetrageneAsync(welt.Login), Is.EqualTo(new[] { "fragen", "wartet" }));
        var zurueck = Signalwelt.Geaendert(await welt.NimmtZurueckAsync(mi, welt.Login, "fragen"));
        var nochmal = Signalwelt.Unveraendert(await welt.NimmtZurueckAsync(mi, welt.Login, "fragen"));

        Assert.That(new[] { gesetzt, wiederholt, zweites, zurueck, nochmal }.Select(bild => bild.Kopf.Version), Is.EqualTo(new[] { 2, 2, 3, 4, 4 }));
        Assert.That(new[] { gesetzt, wiederholt, zweites, zurueck, nochmal }.Select(Signalwelt.Signale),
            Is.EqualTo(new[] { "fragen", "fragen", "fragen,wartet", "wartet", "wartet" }), "die Antwort ist die Leseantwort mit den Signalen (B0588)");
        Assert.That(await welt.GetrageneAsync(welt.Login), Is.EqualTo(new[] { "wartet" }));
        Assert.That(await welt.StandAsync(welt.Login), Is.EqualTo($"4|{Signalwelt.Jetzt:O}|{mi.Id}"));
        var person = $"{mi.Id}|{mi.EigenePersonId}|<null>";
        var fragen = await welt.IdAsync("fragen");
        var wartet = await welt.IdAsync("wartet");
        Assert.That(await welt.HistorieAsync(welt.Login), Is.EqualTo(new[]
        {
            $"aufgabe.signal|{Signalwelt.Wert(fragen)}|<null>|{person}",
            $"aufgabe.signal|{Signalwelt.Wert(wartet)}|<null>|{person}",
            $"aufgabe.signal|<null>|{Signalwelt.Wert(fragen)}|{person}"
        }), "je Änderung eine Zeile per Primärschlüssel, ohne Schlüssel");
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(6));
        Assert.That(welt.Meldungen(), Is.All.EndsWith($"|aufgabe.geaendert|{welt.Login}|sichtbar"), "erst nach dem Commit");
        Assert.That(welt.Meldungen().Select(meldung => meldung.Split('|')[0]).Distinct(),
            Is.EquivalentTo(new[] { welt.Lese.Entwicklung.Id.ToString(), welt.Lese.Personal.Id.ToString() }));
    }

    [Test]
    public async Task K2_E1_E2_P3_P4_Wenn_Form_eingebaut_oder_nicht_eingerichtet_dann_wird_vor_der_Aufgabe_abgewiesen_auch_an_unsichtbaren()
    {
        await using var welt = await Signalwelt.AnlegenAsync();
        var gehalt = await welt.Lese.LegeAnAsync(welt.Lese.Personal, "Gehalt prüfen", "Zu erledigen");
        Signalwelt.Geaendert(await welt.SetztAsync(welt.Superadmin, gehalt, "fragen"));
        Signalwelt.Geaendert(await welt.SetztAsync(welt.Mi, welt.Login, "fragen"));
        welt.Verteiler.Meldungen.Clear();
        var signaleVorher = await welt.ZeilenAsync("dbo.Signal");

        foreach (var aufgabe in new[] { welt.Login, gehalt, Guid.NewGuid() })
        {
            foreach (var element in new[] { "Fragen", "FRAGEN", "fragen ", " fragen", "fragen\n", "fragen ", "fragen​", "ｆragen", "fr%61gen",
                         "a-", "s234567890123456789012345", "DUE", "" })
            {
                Assert.That(await welt.SetztAsync(welt.Mi, aufgabe, element), Is.TypeOf<Aufgabensignalergebnis.SchluesselUngueltig>(), element);
                Assert.That(await welt.NimmtZurueckAsync(welt.Mi, aufgabe, element), Is.TypeOf<Aufgabensignalergebnis.SchluesselUngueltig>(), element);
            }

            Assert.That(await welt.SetztAsync(welt.Mi, aufgabe, "due"), Is.TypeOf<Aufgabensignalergebnis.SignalEingebaut>());
            Assert.That(await welt.NimmtZurueckAsync(welt.Mi, aufgabe, "due"), Is.TypeOf<Aufgabensignalergebnis.SignalEingebaut>());
            foreach (var element in new[] { "xyz", "any", "marke-signal-110", "frag", "fragenx" })
            {
                Assert.That(await welt.SetztAsync(welt.Mi, aufgabe, element), Is.TypeOf<Aufgabensignalergebnis.SignalUnbekannt>(), element);
            }
        }

        Assert.That(await welt.GetrageneAsync(welt.Login), Is.EqualTo(new[] { "fragen" }), "P3: fragen mit Leerraum nimmt fragen nie zurück");
        Assert.That(await welt.GetrageneAsync(gehalt), Is.EqualTo(new[] { "fragen" }));
        Assert.That(await welt.GetrageneAsync(welt.Zweite), Is.Empty);
        Assert.That(welt.Meldungen(), Is.Empty);
        Assert.That(await welt.StandAsync(welt.Login), Does.StartWith("2|"));
        Assert.That(await welt.ZeilenAsync("dbo.Signal"), Is.EqualTo(signaleVorher));
        Signalwelt.Geaendert(await welt.NimmtZurueckAsync(welt.Mi, welt.Login, "fragen"));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(2), "Positivkontrolle");
    }

    [Test]
    public async Task E2_E3_Wenn_viele_nie_eingerichtete_Schluessel_gesetzt_oder_zurueckgenommen_werden_dann_entsteht_keine_Identitaet()
    {
        await using var welt = await Signalwelt.AnlegenAsync();
        var identitaeten = await welt.ZeilenAsync("dbo.Signal");
        var einrichtungen = await welt.ZeilenAsync("dbo.Signaleinrichtung");

        for (var nummer = 1; nummer <= 1000; nummer++)
        {
            var schluessel = $"x{nummer:0000}";
            Assert.That(await welt.SetztAsync(welt.Mi, welt.Login, schluessel), Is.TypeOf<Aufgabensignalergebnis.SignalUnbekannt>(), schluessel);
            Signalwelt.Unveraendert(await welt.NimmtZurueckAsync(welt.Mi, welt.Login, schluessel));
        }

        Assert.That(await welt.ZeilenAsync("dbo.Signal"), Is.EqualTo(identitaeten));
        Assert.That(await welt.ZeilenAsync("dbo.Signaleinrichtung"), Is.EqualTo(einrichtungen));
        Assert.That(await welt.StandAsync(welt.Login), Does.StartWith("1|"));
        Assert.That(welt.Meldungen(), Is.Empty);
    }

    [Test]
    public async Task K2_B1_B2_B3_B5_Wenn_jb_ohne_Recht_mi_an_fremder_unbekannter_oder_nur_geloeschter_Aufgabe_aendert_dann_verraet_keine_Antwort_etwas()
    {
        await using var welt = await Signalwelt.AnlegenAsync();
        var gehalt = await welt.Lese.LegeAnAsync(welt.Lese.Personal, "Gehalt prüfen", "Zu erledigen");
        var archiv = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Lese.Welt, "Archiv");
        await welt.Lese.Welt.GewaehreAsync(archiv, welt.Mi, 2);
        var imArchiv = await welt.Lese.LegeAnAsync(archiv, "Archiviert", "Zu erledigen");
        Signalwelt.Geaendert(await welt.SetztAsync(welt.Mi, imArchiv, "wartet"));
        await welt.Lese.Welt.LoescheBoardAsync(archiv);
        var voll = await welt.Lese.LegeAnAsync(welt.Lese.Personal, "Voll", "Zu erledigen");
        await welt.GibSignaleAsync(voll, 50);
        Signalwelt.Geaendert(await welt.SetztAsync(welt.Superadmin, gehalt, "wartet"));
        welt.Verteiler.Meldungen.Clear();

        var unsichtbar = new List<Aufgabensignalergebnis>();
        foreach (var aufgabe in new[] { gehalt, Guid.NewGuid(), imArchiv, voll })
        {
            unsichtbar.Add(await welt.SetztAsync(welt.Mi, aufgabe, "fragen"));
            unsichtbar.Add(await welt.SetztAsync(welt.Mi, aufgabe, "wartet"));
            unsichtbar.Add(await welt.NimmtZurueckAsync(welt.Mi, aufgabe, "wartet"));
            unsichtbar.Add(await welt.NimmtZurueckAsync(welt.Mi, aufgabe, "fragen"));
            unsichtbar.Add(await welt.NimmtZurueckAsync(welt.Mi, aufgabe, "xyz"));
        }

        Signalwelt.Geaendert(await welt.SetztAsync(welt.Mi, welt.Login, "wartet"));
        welt.Verteiler.Meldungen.Clear();
        var jb = new[]
        {
            await welt.SetztAsync(welt.Jb, welt.Login, "fragen"), await welt.SetztAsync(welt.Jb, welt.Login, "wartet"),
            await welt.NimmtZurueckAsync(welt.Jb, welt.Login, "wartet"), await welt.NimmtZurueckAsync(welt.Jb, welt.Login, "fragen"),
            await welt.NimmtZurueckAsync(welt.Jb, welt.Login, "xyz")
        };

        Assert.That(unsichtbar, Is.All.TypeOf<Aufgabensignalergebnis.SignalOhneSichtbareAufgabe>(), "nie unverändert oder zu viele an Unsichtbarem");
        Assert.That(jb, Is.All.TypeOf<Aufgabensignalergebnis.OhneBearbeitungsrecht>(), "Recht vor zu viele vor unverändert");
        Assert.That(welt.Meldungen(), Is.Empty);
        Assert.That(await welt.GetrageneAsync(gehalt), Is.EqualTo(new[] { "wartet" }));
        Assert.That(await welt.GetrageneAsync(imArchiv), Is.EqualTo(new[] { "wartet" }));
        Assert.That(await welt.GetrageneAsync(welt.Login), Is.EqualTo(new[] { "wartet" }));
        await welt.Lese.Welt.EntziehAsync(welt.Lese.Entwicklung, welt.Mi);
        await welt.Lese.Welt.GewaehreAsync(welt.Lese.Entwicklung, welt.Mi, 1);
        Assert.That(await welt.SetztAsync(welt.Mi, welt.Zweite, "fragen"), Is.TypeOf<Aufgabensignalergebnis.OhneBearbeitungsrecht>(), "B3: frisch je Aufruf");
        await welt.Lese.Welt.EntziehAsync(welt.Lese.Entwicklung, welt.Mi);
        Assert.That(await welt.SetztAsync(welt.Mi, welt.Zweite, "fragen"), Is.TypeOf<Aufgabensignalergebnis.SignalOhneSichtbareAufgabe>());
        var ohnePlatz = await welt.Lese.LegeOhnePlatzAnAsync("Ohne Platz");
        Signalwelt.Geaendert(await welt.SetztAsync(welt.Superadmin, gehalt, "fragen"));
        Signalwelt.Geaendert(await welt.SetztAsync(welt.Superadmin, ohnePlatz, "fragen"));
        Assert.That(welt.Meldungen().Select(meldung => meldung.Split('|')[0]), Is.EqualTo(new[] { welt.Lese.Personal.Id.ToString() }),
            "Superadmin: an Gehalt eine Meldung an Personal, ohne Platz keine");
    }

    [Test]
    public async Task S2_Wenn_die_Aufgabe_50_Signale_traegt_dann_ist_das_51_zu_viel_und_ein_getragenes_bleibt_unveraendert()
    {
        await using var welt = await Signalwelt.AnlegenAsync();
        await welt.GibSignaleAsync(welt.Login, 49);
        Signalwelt.Geaendert(await welt.SetztAsync(welt.Mi, welt.Login, "fragen"));

        var einundfuenfzigstes = await welt.SetztAsync(welt.Mi, welt.Login, "wartet");
        var getragenes = await welt.SetztAsync(welt.Mi, welt.Login, "fragen");

        Assert.That(einundfuenfzigstes, Is.EqualTo(new Aufgabensignalergebnis.ZuVieleSignale(new Aufgabenkennung(welt.Login))));
        Signalwelt.Unveraendert(getragenes);
        Assert.That(await welt.GetrageneAsync(welt.Login), Has.Length.EqualTo(50));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(2), "nur das 50.");
        Signalwelt.Geaendert(await welt.NimmtZurueckAsync(welt.Mi, welt.Login, "fragen"));
        Signalwelt.Geaendert(await welt.SetztAsync(welt.Mi, welt.Login, "wartet"));
    }

    [Test]
    public async Task S2_Wenn_zwei_Schreiber_beide_das_50_Signal_setzen_wollen_dann_gelingt_genau_einer()
    {
        await using var welt = await Signalwelt.AnlegenAsync();
        await welt.GibSignaleAsync(welt.Login, 49);
        Task<Aufgabensignalergebnis>? zweiter = null;
        var haken = new Aufgabensignalhaken(VorDemSchreiben: async _ =>
        {
            zweiter = welt.SetztAsync(welt.Superadmin, welt.Login, "wartet");
            await welt.WarteBisBlockiertOderFertigAsync(zweiter);
        });

        var erster = await welt.SetztAsync(welt.Mi, welt.Login, "fragen", haken);
        var ergebnisZweiter = await zweiter!;

        Signalwelt.Geaendert(erster);
        Assert.That(ergebnisZweiter, Is.TypeOf<Aufgabensignalergebnis.ZuVieleSignale>());
        Assert.That(await welt.GetrageneAsync(welt.Login), Has.Length.EqualTo(50));
    }

    [Test]
    public async Task S4_Wenn_zwei_dasselbe_Signal_gleichzeitig_setzen_dann_eine_Zeile_ein_Stand_eine_Historienzeile()
    {
        await using var welt = await Signalwelt.AnlegenAsync();
        Task<Aufgabensignalergebnis>? zweiter = null;
        var haken = new Aufgabensignalhaken(VorDemSchreiben: async _ =>
        {
            zweiter = welt.SetztAsync(welt.Superadmin, welt.Login, "fragen");
            await welt.WarteBisBlockiertOderFertigAsync(zweiter);
        });

        var erster = await welt.SetztAsync(welt.Mi, welt.Login, "fragen", haken);
        var ergebnisZweiter = await zweiter!;

        Signalwelt.Geaendert(erster);
        Signalwelt.Unveraendert(ergebnisZweiter);
        Assert.That(await welt.GetrageneAsync(welt.Login), Is.EqualTo(new[] { "fragen" }));
        Assert.That(await welt.StandAsync(welt.Login), Does.StartWith("2|"));
        Assert.That(await welt.HistorieAsync(welt.Login), Has.Length.EqualTo(1));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(2));
    }

    [Test]
    public async Task S5_Wenn_zwei_dasselbe_Signal_gleichzeitig_zuruecknehmen_dann_ein_Stand_eine_Historienzeile()
    {
        await using var welt = await Signalwelt.AnlegenAsync();
        Signalwelt.Geaendert(await welt.SetztAsync(welt.Mi, welt.Login, "fragen"));
        Task<Aufgabensignalergebnis>? zweiter = null;
        var haken = new Aufgabensignalhaken(VorDemSchreiben: async _ =>
        {
            zweiter ??= welt.NimmtZurueckAsync(welt.Superadmin, welt.Login, "fragen");
            await welt.WarteBisBlockiertOderFertigAsync(zweiter);
        });

        var erster = await welt.NimmtZurueckAsync(welt.Mi, welt.Login, "fragen", haken);
        var ergebnisZweiter = await zweiter!;

        Signalwelt.Geaendert(erster);
        Signalwelt.Unveraendert(ergebnisZweiter);
        Assert.That(await welt.StandAsync(welt.Login), Does.StartWith("3|"));
        Assert.That(await welt.HistorieAsync(welt.Login), Has.Length.EqualTo(2));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(4));
    }

    [Test]
    public async Task K3_E4_M3_M9_Wenn_der_Superadmin_ein_getragenes_Signal_entfernt_dann_bleibt_es_an_den_Aufgaben_und_laesst_sich_nur_zuruecknehmen()
    {
        await using var welt = await Signalwelt.AnlegenAsync();
        Signalwelt.Geaendert(await welt.SetztAsync(welt.Mi, welt.Login, "fragen"));
        Signalwelt.Geaendert(await welt.SetztAsync(welt.Mi, welt.Zweite, "fragen"));
        var standLogin = await welt.StandAsync(welt.Login);
        var standZweite = await welt.StandAsync(welt.Zweite);
        var dritte = await welt.Lese.LegeAnAsync(welt.Lese.Entwicklung, "Dritte", "Zu erledigen");
        welt.Verteiler.Meldungen.Clear();

        await welt.EntferneAsync("fragen");

        Assert.That(await welt.StandAsync(welt.Login), Is.EqualTo(standLogin), "M9: Entfernen ändert keine Aufgabe");
        Assert.That(await welt.StandAsync(welt.Zweite), Is.EqualTo(standZweite));
        Assert.That(await welt.GetrageneAsync(welt.Login), Is.EqualTo(new[] { "fragen" }));
        Assert.That(welt.Meldungen(), Is.Empty, "keine Meldung an die Boards");
        Assert.That(await welt.SetztAsync(welt.Mi, dritte, "fragen"), Is.TypeOf<Aufgabensignalergebnis.SignalUnbekannt>());
        Assert.That(await welt.SetztAsync(welt.Mi, welt.Login, "fragen"), Is.TypeOf<Aufgabensignalergebnis.SignalUnbekannt>(),
            "E3: auch an einer Aufgabe, die es schon trägt");
        var zurueck = Signalwelt.Geaendert(await welt.NimmtZurueckAsync(welt.Mi, welt.Login, "fragen"));
        Assert.That(zurueck.Kopf.Version, Is.EqualTo(3));
        Assert.That(await welt.HistorieAsync(welt.Login), Has.Some.StartsWith($"aufgabe.signal|<null>|{Signalwelt.Wert(await welt.IdAsync("fragen"))}"));
        Signalwelt.Unveraendert(await welt.NimmtZurueckAsync(welt.Mi, dritte, "fragen"));
        await welt.RichteEinAsync("neu", "Neu", "teal");
        Assert.That(await welt.IdAsync("neu"), Is.Not.EqualTo(await welt.IdAsync("fragen")));
        Assert.That(await welt.GetrageneAsync(welt.Zweite), Is.EqualTo(new[] { "fragen" }), "die Zweite zeigt nicht neu");
        await welt.RichteEinAsync("fragen", "Fragen offen", "blue");
        Assert.That(await welt.StandAsync(welt.Zweite), Is.EqualTo(standZweite));
        Signalwelt.Geaendert(await welt.SetztAsync(welt.Mi, dritte, "fragen"));
        var loeschen = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(welt.Verbindung, "DELETE FROM dbo.Signal WHERE Schluessel = 'fragen';"));
        Assert.That(loeschen!.Number, Is.EqualTo(547));
    }

    [Test]
    public async Task S6_Wenn_der_Superadmin_das_Signal_zwischen_Aufloesen_und_Schreiben_entfernt_dann_traegt_die_Aufgabe_ein_entferntes()
    {
        await using var welt = await Signalwelt.AnlegenAsync();
        var haken = new Aufgabensignalhaken(NachDerAufloesung: async _ => await welt.EntferneAsync("fragen"));

        var ergebnis = await welt.SetztAsync(welt.Mi, welt.Login, "fragen", haken);

        Signalwelt.Geaendert(ergebnis);
        Assert.That(await welt.GetrageneAsync(welt.Login), Is.EqualTo(new[] { "fragen" }), "nie ein Verweis ins Leere: die Identität bleibt");
        Signalwelt.Geaendert(await welt.NimmtZurueckAsync(welt.Mi, welt.Login, "fragen"));
    }

    [Test]
    public async Task S8_Wenn_nach_der_Historienzeile_ein_Fehler_auftritt_dann_bleiben_Signal_Stand_und_Historie_und_es_gibt_keine_Meldung()
    {
        await using var welt = await Signalwelt.AnlegenAsync();
        await Datenbank.FuehreAusAsync(welt.Verbindung, """
            CREATE TRIGGER dbo.Haken_NachHistorie ON dbo.AufgabeEreignis AFTER INSERT AS
            BEGIN
                THROW 50099, N'Haken nach der Historienzeile', 1;
            END;
            """);

        var fehler = Assert.ThrowsAsync<SqlException>(() => welt.SetztAsync(welt.Mi, welt.Login, "fragen"));

        Assert.That(fehler!.Number, Is.EqualTo(50099));
        Assert.That(await welt.GetrageneAsync(welt.Login), Is.Empty);
        Assert.That(await welt.StandAsync(welt.Login), Does.StartWith("1|"));
        Assert.That(welt.Meldungen(), Is.Empty);
    }
}
