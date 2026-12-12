using KanbanE.BL.Aufgaben.Kommentare;
using KanbanE.BL.Ereignisse.Nachtragen;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Kommentare;

// B0573, B0574 (R00049 K1, K2; Angriffsmatrix I0105 Kontrollpaar K1, K2, K4, B1–B6, D3, M1, U4, W1, W3, W4) gegen SQL Server mit
// aufzeichnendem Verteiler und gestellter Uhr; Wettläufe deterministisch über Haken.
[TestFixture]
public sealed class KommentierenTests
{
    [Test]
    public async Task K1_Wenn_mi_und_danach_der_Superadmin_kommentieren_dann_stehen_beide_per_Primaerschluessel_der_Stand_bleibt_und_je_Board_eine_Meldung()
    {
        await using var welt = await Kommentarwelt.AnlegenAsync();
        var standVorher = await welt.StandAsync(welt.Login);

        var erster = Kommentarwelt.Angehaengt(await welt.KommentiertAsync(welt.Mi, welt.Login, "Erster"));
        welt.StelleUhr(Kommentarwelt.Zehn.AddMinutes(1));
        var zweiter = Kommentarwelt.Angehaengt(await welt.KommentiertAsync(welt.Superadmin, welt.Login, "Zweiter **fett**"));

        Assert.That(erster, Is.EqualTo(new Kommentar(erster.Id, "Erster", new Kommentarperson("mi", "Mira Imhof"), Zeitangabe.Jetzt(Kommentarwelt.Zehn))));
        Assert.That(zweiter.Person.Kuerzel, Is.EqualTo("sa"));
        Assert.That(zweiter.Id, Is.GreaterThan(erster.Id));
        Assert.That(await welt.GespeicherteAsync(welt.Login), Is.EqualTo(new[]
        {
            $"Erster|{welt.Mi.Id}|{welt.Mi.EigenePersonId}|2026-12-02T10:00:00+00:00",
            $"Zweiter **fett**|{welt.Superadmin.Id}|{welt.Superadmin.EigenePersonId}|2026-12-02T10:01:00+00:00"
        }));
        Assert.That(await welt.StandAsync(welt.Login), Is.EqualTo(standVorher), "Version, GeaendertAm, GeaendertVonBenutzerId bleiben (U4)");
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(4), "zwei Kommentare × zwei Boards");
        Assert.That(welt.Meldungen(), Is.All.EndsWith($"|aufgabe.kommentiert|{welt.Login}|sichtbar"), "erst nach dem Commit");
        Assert.That(welt.Meldungen().Select(meldung => meldung.Split('|')[0]).Distinct(),
            Is.EquivalentTo(new[] { welt.Lese.Entwicklung.Id.ToString(), welt.Lese.Personal.Id.ToString() }));
    }

    [Test]
    public async Task K2_E1_Wenn_der_Text_leer_ungueltig_oder_zu_lang_ist_dann_wird_vor_der_Aufgabe_abgewiesen_auch_an_unsichtbaren()
    {
        await using var welt = await Kommentarwelt.AnlegenAsync();
        var faelle = new (string Text, Kommentargrund Grund)[]
        {
            ("", Kommentargrund.Leer), ("   ", Kommentargrund.Leer), ("​", Kommentargrund.Leer), ("a\u0000", Kommentargrund.Ungueltig),
            ("\ud83d", Kommentargrund.Ungueltig), (new string('a', 20_001), Kommentargrund.ZuLang)
        };

        foreach (var aufgabe in new[] { welt.Login, welt.Gehalt, Guid.NewGuid() })
        {
            foreach (var (text, grund) in faelle)
            {
                Assert.That(await welt.KommentiertAsync(welt.Mi, aufgabe, text), Is.EqualTo(new Kommentarergebnis.KommentarAbgewiesen(grund)), grund.ToString());
            }
        }

        Assert.That(await welt.AnzahlAsync(), Is.Zero);
        Assert.That(welt.Meldungen(), Is.Empty);
        Kommentarwelt.Angehaengt(await welt.KommentiertAsync(welt.Mi, welt.Login, "."));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(2), "Positivkontrolle: der gültige Text meldet");
    }

    [Test]
    public async Task B1_B2_B3_K4_Wenn_jb_ohne_Recht_mi_an_fremder_unbekannter_oder_nur_geloeschter_Aufgabe_kommentiert_dann_verraet_keine_Antwort_etwas()
    {
        await using var welt = await Kommentarwelt.AnlegenAsync();
        var archiv = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Lese.Welt, "Archiv");
        await welt.Lese.Welt.GewaehreAsync(archiv, welt.Mi, 2);
        var imArchiv = await welt.Lese.LegeAnAsync(archiv, "Archiviert", "Zu erledigen");
        await welt.Lese.LegeAuchAufAsync(welt.Lese.Personal, "Erledigt", imArchiv);
        await welt.Lese.Welt.LoescheBoardAsync(archiv);
        var ohnePlatz = await welt.Lese.LegeOhnePlatzAnAsync("Ohne Platz");

        var unsichtbar = new[]
        {
            await welt.KommentiertAsync(welt.Mi, welt.Gehalt, "x"), await welt.KommentiertAsync(welt.Mi, Guid.NewGuid(), "x"),
            await welt.KommentiertAsync(welt.Mi, imArchiv, "x"), await welt.KommentiertAsync(welt.Mi, ohnePlatz, "x")
        };
        var jb = await welt.KommentiertAsync(welt.Jb, welt.Login, "Marke");
        var superadminUnbekannt = await welt.KommentiertAsync(welt.Superadmin, Guid.NewGuid(), "x");

        Assert.That(unsichtbar, Is.All.EqualTo(new Kommentarergebnis.KommentarOhneSichtbareAufgabe()), "nie Recht fehlt an Unsichtbarem");
        Assert.That(superadminUnbekannt, Is.EqualTo(new Kommentarergebnis.KommentarOhneSichtbareAufgabe()));
        Assert.That(jb, Is.EqualTo(new Kommentarergebnis.OhneBearbeitungsrecht(new(welt.Login))));
        Assert.That(await welt.AnzahlAsync(), Is.Zero);
        Assert.That(welt.Meldungen(), Is.Empty);
        Kommentarwelt.Angehaengt(await welt.KommentiertAsync(welt.Superadmin, welt.Gehalt, "Superadmin"));
        Kommentarwelt.Angehaengt(await welt.KommentiertAsync(welt.Superadmin, ohnePlatz, "ohne Board"));
        Assert.That(welt.Meldungen().Select(meldung => meldung.Split('|')[0]), Is.EqualTo(new[] { welt.Lese.Personal.Id.ToString() }),
            "Superadmin: an Gehalt eine Meldung an Personal, ohne Platz keine (K4)");
    }

    [Test]
    public async Task B4_B5_Wenn_das_Recht_nach_der_Sperre_wechselt_dann_gilt_es_frisch_je_Aufruf_und_unter_der_Sperre()
    {
        await using var welt = await Kommentarwelt.AnlegenAsync();
        Kommentarwelt.Angehaengt(await welt.KommentiertAsync(welt.Mi, welt.Login, "vorher"));
        await welt.Lese.Welt.EntziehAsync(welt.Lese.Entwicklung, welt.Mi);
        await welt.Lese.Welt.GewaehreAsync(welt.Lese.Entwicklung, welt.Mi, 1);

        var herabgesetzt = await welt.KommentiertAsync(welt.Mi, welt.Login, "x");
        await welt.Lese.Welt.EntziehAsync(welt.Lese.Entwicklung, welt.Mi);
        var entzogen = await welt.KommentiertAsync(welt.Mi, welt.Login, "x");

        Assert.That(herabgesetzt, Is.EqualTo(new Kommentarergebnis.OhneBearbeitungsrecht(new(welt.Login))));
        Assert.That(entzogen, Is.EqualTo(new Kommentarergebnis.KommentarOhneSichtbareAufgabe()));
        await welt.Lese.Welt.GewaehreAsync(welt.Lese.Entwicklung, welt.Mi, 2);
        var haken = new Kommentarhaken(NachDemSperren: async ct => await welt.Lese.Welt.LoescheBoardAsync(welt.Lese.Entwicklung));
        var unterDerSperre = await welt.KommentiertAsync(welt.Mi, welt.Login, "x", haken);
        Assert.That(unterDerSperre, Is.EqualTo(new Kommentarergebnis.KommentarOhneSichtbareAufgabe()), "Board gelöscht zwischen Sperre und Rechteprüfung");
        Assert.That(await welt.AnzahlAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task W4_Wenn_nach_dem_Einfuegen_etwas_wirft_dann_bleibt_keine_Zeile_und_keine_Meldung()
    {
        await using var welt = await Kommentarwelt.AnlegenAsync();
        var haken = new Kommentarhaken(NachDemEinfuegen: _ => throw new InvalidOperationException("Abbruch nach dem Einfügen"));

        Assert.ThrowsAsync<InvalidOperationException>(() => welt.KommentiertAsync(welt.Mi, welt.Login, "x", haken));

        Assert.That(await welt.AnzahlAsync(), Is.Zero);
        Assert.That(welt.Meldungen(), Is.Empty);
    }

    [Test]
    public async Task W1_W3_Wenn_20_Kommentare_gleichzeitig_kommen_dann_stehen_20_Zeilen_mit_verschiedenen_Ids_und_gleiche_Texte_zweimal()
    {
        await using var welt = await Kommentarwelt.AnlegenAsync();
        var historieVorher = await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeEreignis;");

        var ergebnisse = await Task.WhenAll(Enumerable.Range(1, 20).Select(nummer => welt.KommentiertAsync(welt.Mi, welt.Login, "gleich")));

        var ids = ergebnisse.Select(Kommentarwelt.Angehaengt).Select(kommentar => kommentar.Id).ToArray();
        Assert.That(ids.Distinct().Count(), Is.EqualTo(20));
        Assert.That(await welt.GespeicherteAsync(welt.Login), Has.Length.EqualTo(20));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(40));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeEreignis;"), Is.EqualTo(historieVorher),
            "ein Kommentar schreibt keine Historienzeile");
    }
}
