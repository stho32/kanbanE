using KanbanE.BL.Aufgaben.Commits;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Commits;

// R00138, Angriffsmatrix I0122: das Fertig-Kriterium und die Zeilen der Matrix, die der Interactor trägt (Alles-oder-nichts, Wiederholbarkeit,
// Sichtbarkeit vor Recht, kein Versionssprung, Historie nur mit Neuem, Meldung nach dem Commit).
[TestFixture]
public sealed class CommitsHinterlegenTests
{
    [Test]
    public async Task Fertig_Wenn_ein_Aufruf_ein_unbekanntes_Kuerzel_enthaelt_dann_ist_nichts_gespeichert_und_der_erste_allein_wird_wie_er_kam_gespeichert()
    {
        await using var welt = await Commitswelt.AnlegenAsync();

        var mitUnbekannt = await welt.HinterlegtAsync(welt.Mi, welt.Rechnung, "kd:3f2a9c1", "xx:9c6b91f");
        var allein = await welt.HinterlegtAsync(welt.Mi, welt.Rechnung, "kd:3f2a9c1");
        var nochmal = await welt.HinterlegtAsync(welt.Mi, welt.Rechnung, "kd:3f2a9c1");

        Assert.That(mitUnbekannt, Is.TypeOf<Commitsergebnis.AnwendungUnbekannt>());
        Assert.That(Commitswelt.Commits(Commitswelt.Hinterlegt(allein)), Is.EqualTo(new[] { "kd:3f2a9c1" }));
        Assert.That(Commitswelt.Commits(Commitswelt.Unveraendert(nochmal)), Is.EqualTo(new[] { "kd:3f2a9c1" }));
        Assert.That(await welt.GespeicherteAsync(welt.Rechnung), Is.EqualTo(new[] { $"1:{welt.Welt.Kd}:3f2a9c1" }));
        Assert.That(await welt.HistorieAsync(welt.Rechnung), Has.Length.EqualTo(1), "die Wiederholung schreibt keine zweite Zeile");
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(2), "je Board eine Meldung, keine bei der Wiederholung");
    }

    [Test]
    public async Task T1_Wenn_der_Stand_der_Aufgabe_vorher_und_nachher_gelesen_wird_dann_ist_er_gleich()
    {
        await using var welt = await Commitswelt.AnlegenAsync();
        var vorher = await welt.StandAsync(welt.Rechnung);

        Commitswelt.Hinterlegt(await welt.HinterlegtAsync(welt.Mi, welt.Rechnung, "kd:3f2a9c1", "gw:aaaaaaa"));

        Assert.That(await welt.StandAsync(welt.Rechnung), Is.EqualTo(vorher), "kein Versionssprung, kein neuer Änderungsstempel");
    }

    [Test]
    public async Task Wenn_ein_Praefix_eines_vorhandenen_oder_umgekehrt_kommt_dann_gilt_er_als_doppelt_aber_nur_in_derselben_Anwendung()
    {
        await using var welt = await Commitswelt.AnlegenAsync();
        Commitswelt.Hinterlegt(await welt.HinterlegtAsync(welt.Mi, welt.Rechnung, "kd:3f2a9c1deadbeef"));

        var kurz = await welt.HinterlegtAsync(welt.Mi, welt.Rechnung, "kd:3f2a9c1");
        var andere = await welt.HinterlegtAsync(welt.Mi, welt.Rechnung, "gw:3f2a9c1");

        Commitswelt.Unveraendert(kurz);
        Assert.That(Commitswelt.Commits(Commitswelt.Hinterlegt(andere)), Is.EqualTo(new[] { "kd:3f2a9c1deadbeef", "gw:3f2a9c1" }));
    }

    [Test]
    public async Task Wenn_der_Aufruf_eine_Reihenfolge_hat_dann_bleibt_sie_in_Nr_und_Antwort_und_die_Historie_haelt_die_Ids()
    {
        await using var welt = await Commitswelt.AnlegenAsync();

        var bild = Commitswelt.Hinterlegt(await welt.HinterlegtAsync(welt.Mi, welt.Rechnung, "gw:bbbbbbb", "kd:aaaaaaa", "gw:bbbbbbb", "kd:ccccccc"));

        Assert.That(Commitswelt.Commits(bild), Is.EqualTo(new[] { "gw:bbbbbbb", "kd:aaaaaaa", "kd:ccccccc" }));
        Assert.That(Commitswelt.Ansichten(bild), Is.EqualTo(new[] { "inhalt", "zeiten", "details", "commits", "verlauf" }));
        var historie = await welt.HistorieAsync(welt.Rechnung);
        Assert.That(historie, Has.Length.EqualTo(1));
        Assert.That(historie[0], Does.StartWith($"aufgabe.commits|{{\"commits\":[{{\"anwendungId\":{welt.Welt.Gw},\"hash\":\"bbbbbbb\"}}"));
        Assert.That(historie[0], Does.Not.Contain("kd:").And.Not.Contain("\"kd\""));
    }

    [Test]
    public async Task R1_Wenn_jb_nur_lesen_darf_dann_403_und_nichts_ist_geschrieben()
    {
        await using var welt = await Commitswelt.AnlegenAsync();

        var ergebnis = await welt.HinterlegtAsync(welt.Jb, welt.Rechnung, "kd:3f2a9c1");

        Assert.That(ergebnis, Is.TypeOf<Commitsergebnis.OhneBearbeitungsrecht>());
        Assert.That(await welt.GespeicherteAsync(welt.Rechnung), Is.Empty);
        Assert.That(welt.Meldungen(), Is.Empty);
    }

    [Test]
    public async Task R2_Wenn_eine_Aufgabe_unbekannt_ist_oder_dem_Benutzer_verborgen_dann_404_und_der_Aufruf_ist_von_der_unbekannten_Aufgabe_nicht_zu_unterscheiden()
    {
        await using var welt = await Commitswelt.AnlegenAsync();
        var fremd = await welt.Welt.Lese.LegeOhnePlatzAnAsync("Ohne Platz");

        var unbekannt = await welt.HinterlegtAsync(welt.Mi, Guid.NewGuid(), "kd:3f2a9c1");
        var ohnePlatz = await welt.HinterlegtAsync(welt.Mi, fremd, "kd:3f2a9c1");

        Assert.That(unbekannt, Is.TypeOf<Commitsergebnis.NichtGefunden>());
        Assert.That(ohnePlatz, Is.TypeOf<Commitsergebnis.NichtGefunden>());
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeCommit;"), Is.Zero);
    }

    [Test]
    public async Task R7_Wenn_die_Aufgabe_nur_auf_archivierten_Boards_liegt_dann_ist_sie_auch_dem_Superadmin_unbekannt_und_nichts_ist_geschrieben()
    {
        await using var welt = await Commitswelt.AnlegenAsync();
        var nurArchiviert = await welt.Welt.Lese.LegeAnAsync(welt.Welt.Lese.Personal, "Archivierte", "Zu erledigen");
        await Datenbank.FuehreAusAsync(welt.Verbindung, "UPDATE dbo.Board SET ArchiviertAm = SYSDATETIMEOFFSET(), ArchiviertVonBenutzerId = " + welt.Superadmin.Id + " WHERE Id = " + welt.Welt.Lese.Personal.Id + ";");

        var superadmin = await welt.HinterlegtAsync(welt.Superadmin, nurArchiviert, "kd:3f2a9c1");
        var mitglied = await welt.HinterlegtAsync(welt.Mi, nurArchiviert, "kd:3f2a9c1");

        Assert.That(superadmin, Is.TypeOf<Commitsergebnis.NichtGefunden>());
        Assert.That(mitglied, Is.TypeOf<Commitsergebnis.NichtGefunden>());
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeCommit;"), Is.Zero);
    }

    [Test]
    public async Task T3_Wenn_501_Verweise_an_einer_Aufgabe_haengen_wuerden_dann_wird_nichts_gespeichert_und_vorhandene_bleiben()
    {
        await using var welt = await Commitswelt.AnlegenAsync();
        var erste = Enumerable.Range(0, 499).Select(nummer => "kd:a" + nummer.ToString("x8")).ToArray();
        Commitswelt.Hinterlegt(await welt.HinterlegtAsync(welt.Mi, welt.Rechnung, erste));

        var zweiMehr = await welt.HinterlegtAsync(welt.Mi, welt.Rechnung, "kd:b0000001", "kd:b0000002");
        var einMehr = await welt.HinterlegtAsync(welt.Mi, welt.Rechnung, "kd:b0000001");
        var schonDa = await welt.HinterlegtAsync(welt.Mi, welt.Rechnung, erste[0]);

        Assert.That(zweiMehr, Is.TypeOf<Commitsergebnis.ZuVieleAnDerAufgabe>());
        Commitswelt.Hinterlegt(einMehr);
        Commitswelt.Unveraendert(schonDa);
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeCommit;"), Is.EqualTo(500));
    }

    [Test]
    public async Task T2_Wenn_zwei_Aufrufe_denselben_Verweis_gleichzeitig_hinterlegen_dann_gibt_es_eine_Zeile_eine_Historienzeile_und_beide_bekommen_200()
    {
        await using var welt = await Commitswelt.AnlegenAsync();
        Task<Commitsergebnis>? zweiter = null;
        var haken = new Commitshaken(NachDemLesenDesBestands: async _ =>
        {
            zweiter ??= welt.HinterlegtAsync(welt.Superadmin, welt.Rechnung, "kd:3f2a9c1");
            await welt.Welt.WarteBisBlockiertOderFertigAsync(zweiter);
        });

        var erster = await welt.HinterlegtRohAsync(welt.Mi, welt.Rechnung, Commitswelt.Koerper("kd:3f2a9c1"), haken);
        var ergebnisZweiter = await zweiter!;

        Commitswelt.Hinterlegt(erster);
        Commitswelt.Unveraendert(ergebnisZweiter);
        Assert.That(await welt.GespeicherteAsync(welt.Rechnung), Has.Length.EqualTo(1));
        Assert.That(await welt.HistorieAsync(welt.Rechnung), Has.Length.EqualTo(1));
    }

    [Test]
    public async Task T7_Wenn_zwei_Aufrufe_dieselben_Anwendungen_in_umgekehrter_Reihenfolge_nennen_dann_gibt_es_kein_Deadlock()
    {
        await using var welt = await Commitswelt.AnlegenAsync();
        var gehalt = await welt.Welt.Lese.LegeAnAsync(welt.Welt.Lese.Entwicklung, "Gehalt prüfen", "Zu erledigen");
        Task<Commitsergebnis>? zweiter = null;
        var haken = new Commitshaken(NachDerErstenAnwendungssperre: async _ =>
        {
            zweiter ??= welt.HinterlegtAsync(welt.Superadmin, gehalt, "gw:2222222", "kd:1111111");
            await welt.Welt.WarteBisBlockiertOderFertigAsync(zweiter);
        });

        var erster = await welt.HinterlegtRohAsync(welt.Mi, welt.Rechnung, Commitswelt.Koerper("kd:1111111", "gw:2222222"), haken);
        var ergebnisZweiter = await zweiter!;

        Commitswelt.Hinterlegt(erster);
        Commitswelt.Hinterlegt(ergebnisZweiter);
    }

    [Test]
    public async Task R4_Wenn_die_Anwendung_zwischen_Aufloesen_und_Schreiben_entfernt_wird_dann_ist_sie_unbekannt_und_nichts_geschrieben()
    {
        await using var welt = await Commitswelt.AnlegenAsync();
        var haken = new Commitshaken(NachDerAufloesung: _ => Datenbank.FuehreAusAsync(welt.Verbindung,
            "DELETE FROM dbo.Anwendung WHERE Kuerzel = 'gw';"));

        var ergebnis = await welt.HinterlegtRohAsync(welt.Mi, welt.Rechnung, Commitswelt.Koerper("kd:3f2a9c1", "gw:aaaaaaa"), haken);

        Assert.That(ergebnis, Is.TypeOf<Commitsergebnis.AnwendungUnbekannt>());
        Assert.That(await welt.GespeicherteAsync(welt.Rechnung), Is.Empty);
        Assert.That(welt.Meldungen(), Is.Empty);
    }

    [Test]
    public async Task S10_Wenn_nach_der_Historienzeile_ein_Fehler_auftritt_dann_bleibt_nichts_stehen_und_es_gibt_keine_Meldung()
    {
        await using var welt = await Commitswelt.AnlegenAsync();
        await Datenbank.FuehreAusAsync(welt.Verbindung, """
            CREATE TRIGGER dbo.Haken_NachHistorie ON dbo.AufgabeEreignis AFTER INSERT AS
            BEGIN
                THROW 50099, N'Haken nach der Historienzeile', 1;
            END;
            """);

        Assert.ThrowsAsync<Microsoft.Data.SqlClient.SqlException>(() => welt.HinterlegtAsync(welt.Mi, welt.Rechnung, "kd:3f2a9c1"));

        Assert.That(await welt.GespeicherteAsync(welt.Rechnung), Is.Empty);
        Assert.That(welt.Meldungen(), Is.Empty);
    }

    [Test]
    public async Task Wenn_ein_Kuerzel_gewechselt_wurde_dann_zeigt_die_Antwort_das_heutige_und_das_alte_ist_unbekannt()
    {
        await using var welt = await Commitswelt.AnlegenAsync();
        Commitswelt.Hinterlegt(await welt.HinterlegtAsync(welt.Mi, welt.Rechnung, "kd:3f2a9c1"));
        await Datenbank.FuehreAusAsync(welt.Verbindung, "UPDATE dbo.Anwendung SET Kuerzel = 'kx' WHERE Kuerzel = 'kd';");

        var altesKuerzel = await welt.HinterlegtAsync(welt.Mi, welt.Rechnung, "kd:3f2a9c1");
        var neuesKuerzel = await welt.HinterlegtAsync(welt.Mi, welt.Rechnung, "kx:3f2a9c1");

        Assert.That(altesKuerzel, Is.TypeOf<Commitsergebnis.AnwendungUnbekannt>());
        Assert.That(Commitswelt.Commits(Commitswelt.Unveraendert(neuesKuerzel)), Is.EqualTo(new[] { "kx:3f2a9c1" }));
    }

    [TestCase(10)]
    [TestCase(100)]
    [TestCase(500)]
    public async Task L1_Wenn_mehr_Verweise_hinterlegt_werden_dann_bleibt_die_Zahl_der_Befehle_gleich_der_bei_zwei_Verweisen_derselben_Anwendungen(int anzahl)
    {
        await using var welt = await Commitswelt.AnlegenAsync();
        var andere = await welt.Welt.Lese.LegeAnAsync(welt.Welt.Lese.Entwicklung, "Andere", "Zu erledigen");
        await welt.Welt.Lese.LegeAuchAufAsync(welt.Welt.Lese.Personal, "Erledigt", andere);
        var einer = Commitswelt.Koerper("kd:00000000", "gw:00000001"); // je Anwendung eine Sperre: die Zahl der Anwendungen ist gleich, die der Verweise nicht
        var viele = Commitswelt.Koerper(Enumerable.Range(0, anzahl).Select(nummer => (nummer % 2 == 0 ? "kd:" : "gw:") + nummer.ToString("x8")).ToArray());

        using var befehle = new Befehlszaehler(welt.Verbindung);
        var start = befehle.Stand;
        Commitswelt.Hinterlegt(await welt.HinterlegtRohAsync(welt.Mi, andere, einer));
        var beiEinem = befehle.Stand - start;
        start = befehle.Stand;
        Commitswelt.Hinterlegt(await welt.HinterlegtRohAsync(welt.Mi, welt.Rechnung, viele));
        var beiVielen = befehle.Stand - start;

        Assert.That(beiVielen, Is.EqualTo(beiEinem), "die Zahl der Datenbankaufrufe hängt nicht von der Zahl der Verweise ab");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeCommit WHERE AufgabeId = '" + welt.Rechnung + "';"), Is.EqualTo(anzahl));
    }
}
