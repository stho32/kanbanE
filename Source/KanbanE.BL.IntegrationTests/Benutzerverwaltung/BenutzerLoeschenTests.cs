using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Bremse;
using KanbanE.BL.Benutzerverwaltung.Loeschen;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Boards.Rechte.Verwaltung;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Boards.Rechte;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;
using static KanbanE.BL.IntegrationTests.Boards.Rechte.Rechteproben;

namespace KanbanE.BL.IntegrationTests.Benutzerverwaltung;

// B0412: Benutzer löschen als eine Transaktion (ADR-0043, Matrix I1, I3, I6, I10, I12, G7 von I0087).
[TestFixture]
public sealed class BenutzerLoeschenTests
{
    private const string NichtErreichbar = "Server=127.0.0.1,1;Database=nirgends;User Id=sa;Password=x;Connect Timeout=1;TrustServerCertificate=true";
    private static readonly DateTimeOffset Loeschzeit = Rechtewelt.Zehn.AddHours(1);

    [Test]
    public async Task Wenn_der_Superadmin_tk_loescht_dann_enden_Sitzungen_Keys_und_Rechte_die_Person_ist_stillgelegt_und_Altsystem_verwaist()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var fall = await TkMitAllemAsync(welt);
        var verteiler = new AufzeichnenderVerteiler(welt.Verbindung);
        var bremse = new Fehlversuchsbremse(welt.Uhr);
        bremse.Buche(Zaehlschluessel.AusBenutzer(welt.Tk.Id));
        welt.Uhr.Jetzt = Loeschzeit;

        var ergebnis = await new BenutzerLoeschen(welt.Verbindung, welt.Uhr, verteiler, bremse).LoescheAsync(welt.Sa, "tk", default);

        var geloescht = (Loeschergebnis.Geloescht)ergebnis;
        Assert.That((geloescht.Kuerzel, geloescht.VerwaisteBoards.Anzahl, geloescht.VerwaisteBoards[0]),
            Is.EqualTo(("tk", 1, new VerwaistesBoard(fall.Altsystem.Id, "altsystem", "Altsystem"))));
        Assert.That(await ZaehleAsync(welt, $"SELECT COUNT(*) FROM dbo.Sitzung WHERE BenutzerId = {welt.Tk.Id};"), Is.EqualTo(0));
        Assert.That(await ZaehleAsync(welt, $"SELECT COUNT(*) FROM dbo.Sitzung WHERE BenutzerId = {welt.Mi.Id};"), Is.EqualTo(1), "mi bleibt angemeldet");
        Assert.That(await ZaehleAsync(welt, $"SELECT COUNT(*) FROM dbo.ApiKey WHERE BenutzerId = {welt.Tk.Id} AND WiderrufenAm = '{Loeschzeit:O}';"),
            Is.EqualTo(2), "beide Key-Zeilen bleiben, widerrufen");
        Assert.That(await ZaehleAsync(welt, $"SELECT COUNT(*) FROM dbo.BoardRecht WHERE BenutzerId = {welt.Tk.Id};"), Is.EqualTo(0));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"""
            SELECT CONCAT(FORMAT(b.GeloeschtAm, 'O'), '|', FORMAT(p.StillgelegtAm, 'O'))
              FROM dbo.Benutzer b
              JOIN dbo.Person   p ON p.Id = b.PersonId
             WHERE b.Id = {welt.Tk.Id};
            """), Is.EqualTo($"{Loeschzeit:O}|{Loeschzeit:O}"));
        Assert.That(await VerlaufAsync(welt), Is.EqualTo(
            $$"""benutzer.geloescht|{{welt.Sa.Id}}|{"beendeteSitzungen":2,"widerrufeneKeys":2,"entzogeneRechte":2,"verwaisteBoardIds":[{{fall.Altsystem.Id}}]}"""));
        Assert.That((await welt.RechtereignisseAsync(fall.Altsystem)).Count(e => e.Art == "recht.entzogen"), Is.EqualTo(1));
        Assert.That((await welt.RechtereignisseAsync(fall.Entwicklung)).Count(e => e.Art == "recht.entzogen"), Is.EqualTo(1));
        Assert.That(verteiler.Meldungen.Select(m => (m.Ereignis.Art, m.WarSichtbar)), Is.EqualTo(Enumerable.Repeat(("recht.entzogen", true), 2)),
            "gemeldet erst nach dem Commit");
        Assert.That(bremse.AnzahlEintraege, Is.EqualTo(0), "die Fehlversuchsbremse von tk ist zurückgesetzt");
    }

    [Test]
    public async Task Wenn_der_Superadmin_tk_loescht_dann_sieht_er_Altsystem_weiter_und_mi_sieht_es_nicht()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        await TkMitAllemAsync(welt);

        await Loeschen(welt).LoescheAsync(welt.Sa, "tk", default);

        var rechte = new RechteRepository(welt.Verbindung);
        Assert.That(await rechte.FindeSichtbaresAsync(welt.Sa, "altsystem", default), Is.Not.Null);
        Assert.That(await rechte.FindeSichtbaresAsync(welt.Mi, "altsystem", default), Is.Null);
        Assert.That(await ZaehleAsync(welt, "SELECT COUNT(*) FROM dbo.Board WHERE Slug = 'altsystem' AND GeloeschtAm IS NULL;"), Is.EqualTo(1),
            "kein Board verschwindet");
    }

    [TestCase("tk")]
    [TestCase("mi")]
    [TestCase("../")]
    public async Task Wenn_mi_loescht_dann_kein_Recht_ohne_jede_Abfrage(string kuerzel)
    {
        await using var welt = await Rechtewelt.AnlegenAsync();

        var ergebnis = await new BenutzerLoeschen(NichtErreichbar, welt.Uhr, new LeererEreignisverteiler(), new Fehlversuchsbremse(welt.Uhr))
            .LoescheAsync(welt.Mi, kuerzel, default);

        Assert.That(ergebnis, Is.EqualTo(new Loeschergebnis.OhneVerwaltungsrecht()));
    }

    [TestCase("../")]
    [TestCase("j\u0000b")]
    [TestCase("abcdefghi")]
    [TestCase("")]
    public async Task Wenn_das_Kuerzel_formfalsch_ist_dann_unbekannt_ohne_jede_Abfrage(string kuerzel)
    {
        await using var welt = await Rechtewelt.AnlegenAsync();

        var ergebnis = await new BenutzerLoeschen(NichtErreichbar, welt.Uhr, new LeererEreignisverteiler(), new Fehlversuchsbremse(welt.Uhr))
            .LoescheAsync(welt.Sa, kuerzel, default);

        Assert.That(ergebnis, Is.EqualTo(new Loeschergebnis.Unbekannt()));
    }

    [Test]
    public void Wenn_die_Datenbank_nicht_erreichbar_ist_und_das_Kuerzel_passt_dann_fragt_das_Loeschen_sie()
    {
        var uhr = new Benutzer.GestellteUhr(Rechtewelt.Zehn);
        var superadmin = new AngemeldeterBenutzer(1, "superadmin", "sa", true, "", false, 1, Zugangsart.Sitzung);

        Assert.ThrowsAsync<SqlException>(() => new BenutzerLoeschen(NichtErreichbar, uhr, new LeererEreignisverteiler(), new Fehlversuchsbremse(uhr))
            .LoescheAsync(superadmin, "tk", default), "Positivkontrolle der Proben „ohne jede Abfrage“");
    }

    [TestCase("sa")]
    [TestCase("SA")]
    [TestCase("zz")]
    public async Task Wenn_der_Superadmin_sich_oder_ein_unbekanntes_Kuerzel_loescht_dann_bleibt_alles_wie_es_war(string kuerzel)
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        await TkMitAllemAsync(welt);
        var vorher = await GesamtzustandAsync(welt);

        var ergebnis = await Loeschen(welt).LoescheAsync(welt.Sa, kuerzel, default);

        Loeschergebnis erwartet = new Loeschergebnis.SuperadminNichtLoeschbar();
        if (kuerzel == "zz")
        {
            erwartet = new Loeschergebnis.Unbekannt();
        }

        Assert.That(ergebnis, Is.EqualTo(erwartet));
        Assert.That(await GesamtzustandAsync(welt), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_jb_zweimal_geloescht_wird_dann_ist_das_zweite_Mal_bereits_geloescht_ohne_neue_Zeile()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var loeschen = Loeschen(welt);
        var erstes = await loeschen.LoescheAsync(welt.Sa, "jb", default);
        var vorher = await GesamtzustandAsync(welt);

        var zweites = await loeschen.LoescheAsync(welt.Sa, "JB", default);

        Assert.That(erstes, Is.TypeOf<Loeschergebnis.Geloescht>());
        Assert.That(zweites, Is.EqualTo(new Loeschergebnis.BereitsGeloescht()));
        Assert.That(await GesamtzustandAsync(welt), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_tk_zwanzigmal_gleichzeitig_geloescht_wird_dann_genau_einmal_geloescht_und_neunzehnmal_bereits_geloescht()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        await TkMitAllemAsync(welt);
        var loeschen = Loeschen(welt);

        var ergebnisse = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => loeschen.LoescheAsync(welt.Sa, "tk", default)));

        Assert.That(ergebnisse.Count(e => e is Loeschergebnis.Geloescht), Is.EqualTo(1));
        Assert.That(ergebnisse.Count(e => e is Loeschergebnis.BereitsGeloescht), Is.EqualTo(19));
        Assert.That(await ZaehleAsync(welt, "SELECT COUNT(*) FROM dbo.BenutzerEreignis WHERE Art = 'benutzer.geloescht';"), Is.EqualTo(1));
    }

    // G7 von I0087, I6: das Vergeben wartet an der Benutzerzeile, bis das Löschen endet, und findet dann einen Gelöschten.
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public async Task Wenn_mi_tk_waehrend_des_Loeschens_ein_Recht_gibt_dann_bleibt_keine_Zeile_fuer_tk_und_keine_Verklemmung(int lauf)
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var fall = await TkMitAllemAsync(welt);
        var setzen = new RechtSetzen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());
        Task<Rechtergebnis>? vergabe = null;
        var loeschen = new BenutzerLoeschen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler(), new Fehlversuchsbremse(welt.Uhr),
            new Loeschhaken(async schritt =>
            {
                if (schritt != Loeschschritt.Sperre)
                {
                    return;
                }

                vergabe = Task.Run(() => setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "tk", Koerper("administrator"), default));
                await WarteBisEineAnfrageBlockiertIstAsync(welt);
            }));

        var ergebnis = await loeschen.LoescheAsync(welt.Sa, "tk", default);
        var vergeben = await vergabe!;

        Assert.That(ergebnis, Is.TypeOf<Loeschergebnis.Geloescht>(), $"Lauf {lauf}");
        Assert.That(vergeben, Is.EqualTo(new Rechtergebnis.ZielUnbekannt(fall.Entwicklung.Id)), $"Lauf {lauf}");
        Assert.That(await ZaehleAsync(welt, $"SELECT COUNT(*) FROM dbo.BoardRecht WHERE BenutzerId = {welt.Tk.Id};"), Is.EqualTo(0), $"Lauf {lauf}");
    }

    [Test]
    public async Task Wenn_das_Loeschen_zwischen_Vorpruefung_und_Sperre_des_Vergebens_faellt_dann_bleibt_keine_Zeile_fuer_tk()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var fall = await TkMitAllemAsync(welt);
        var loeschen = Loeschen(welt);
        var setzen = new RechtSetzen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler(),
            NachDerVorpruefung(async () => await loeschen.LoescheAsync(welt.Sa, "tk", default)));

        var vergeben = await setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "tk", Koerper("administrator"), default);

        Assert.That(vergeben, Is.EqualTo(new Rechtergebnis.ZielUnbekannt(fall.Entwicklung.Id)));
        Assert.That(await ZaehleAsync(welt, $"SELECT COUNT(*) FROM dbo.BoardRecht WHERE BenutzerId = {welt.Tk.Id};"), Is.EqualTo(0));
        var ohneLoeschen = new RechtSetzen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());
        Assert.That(await ohneLoeschen.AusfuehrenAsync(welt.Mi, "entwicklung", "jb", Koerper("administrator"), default),
            Is.TypeOf<Rechtergebnis.RechtGesetzt>(), "Positivkontrolle: ohne Löschen gelingt die Vergabe");
    }

    // I12 (Sollte, nur über Fehlerinjektion erreichbar): scheitert ein Schritt, bleibt alles, und das nächste Löschen gelingt.
    [TestCaseSource(nameof(AlleSchritte))]
    public async Task Wenn_ein_Schritt_scheitert_dann_rollt_alles_zurueck_und_das_naechste_Loeschen_gelingt(Loeschschritt fehlschritt)
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        await TkMitAllemAsync(welt);
        var vorher = await GesamtzustandAsync(welt);
        var scheitert = new BenutzerLoeschen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler(), new Fehlversuchsbremse(welt.Uhr),
            new Loeschhaken(schritt =>
            {
                if (schritt == fehlschritt)
                {
                    throw new InvalidOperationException($"Fehler nach {schritt}");
                }

                return Task.CompletedTask;
            }));

        Assert.ThrowsAsync<InvalidOperationException>(() => scheitert.LoescheAsync(welt.Sa, "tk", default));

        Assert.That(await GesamtzustandAsync(welt), Is.EqualTo(vorher));
        Assert.That(await Loeschen(welt).LoescheAsync(welt.Sa, "tk", default), Is.TypeOf<Loeschergebnis.Geloescht>());
    }

    private static IEnumerable<Loeschschritt> AlleSchritte() => Enum.GetValues<Loeschschritt>();

    private static BenutzerLoeschen Loeschen(Rechtewelt welt) =>
        new(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler(), new Fehlversuchsbremse(welt.Uhr));

    private static Task<int> ZaehleAsync(Rechtewelt welt, string sql) => Datenbank.ZaehleAsync(welt.Verbindung, sql);

    private static async Task WarteBisEineAnfrageBlockiertIstAsync(Rechtewelt welt)
    {
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (true)
        {
            var blockiert = await ZaehleAsync(welt,
                "SELECT COUNT(*) FROM sys.dm_exec_requests WHERE blocking_session_id <> 0 AND database_id = DB_ID();");
            if (blockiert > 0)
            {
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(20), frist.Token);
        }
    }

    private static async Task<TkFall> TkMitAllemAsync(Rechtewelt welt)
    {
        var altsystem = await welt.LegeBoardAnAsync(welt.Tk, "Altsystem");
        var entwicklung = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        await welt.GibAsync(entwicklung, welt.Tk, Boardstufe.Bearbeiten);
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            INSERT INTO dbo.Sitzung (IdHash, BenutzerId, Beginn, ZuletztGesehen, Ablauf)
                 VALUES ('{Sitzungswert.IdHashVon("tk-1")}', {welt.Tk.Id}, SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET(), DATEADD(DAY, 1, SYSDATETIMEOFFSET())),
                        ('{Sitzungswert.IdHashVon("tk-2")}', {welt.Tk.Id}, SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET(), DATEADD(DAY, 1, SYSDATETIMEOFFSET())),
                        ('{Sitzungswert.IdHashVon("mi-1")}', {welt.Mi.Id}, SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET(), DATEADD(DAY, 1, SYSDATETIMEOFFSET()));

            INSERT INTO dbo.ApiKey (KeyId, BenutzerId, Name, SchluesselHash, AngelegtAm)
                 VALUES (NEWID(), {welt.Tk.Id}, N'factory', REPLICATE('a', 64), SYSDATETIMEOFFSET()),
                        (NEWID(), {welt.Tk.Id}, N'skript', REPLICATE('b', 64), SYSDATETIMEOFFSET());
            """);
        return new TkFall(altsystem, entwicklung);
    }

    // Alles, was ein Löschen ändern könnte: Benutzer, Personen, Sitzungen, Keys, Rechte, Ereignisse beider Arten.
    private static async Task<string> GesamtzustandAsync(Rechtewelt welt) =>
        (string)(await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT CONCAT(
                       (SELECT STRING_AGG(CONCAT(Id, ':', ISNULL(FORMAT(GeloeschtAm, 'O'), '-')), ',') FROM dbo.Benutzer), '|',
                       (SELECT STRING_AGG(CONCAT(Id, ':', ISNULL(FORMAT(StillgelegtAm, 'O'), '-')), ',') FROM dbo.Person), '|',
                       (SELECT COUNT(*) FROM dbo.Sitzung), '|',
                       (SELECT COUNT(*) FROM dbo.ApiKey WHERE WiderrufenAm IS NULL), '|',
                       (SELECT COUNT(*) FROM dbo.BoardRecht), '|',
                       (SELECT COUNT(*) FROM dbo.BoardEreignis), '|',
                       (SELECT COUNT(*) FROM dbo.BenutzerEreignis));
            """))!;

    private static async Task<string> VerlaufAsync(Rechtewelt welt) =>
        (string)(await Datenbank.LiesWertAsync(welt.Verbindung, $"""
            SELECT STRING_AGG(CONCAT(Art, '|', BenutzerId, '|', NeuerWert), ';')
              FROM dbo.BenutzerEreignis
             WHERE BetroffenerBenutzerId = {welt.Tk.Id};
            """))!;

    private sealed record TkFall(Board Altsystem, Board Entwicklung);
}
