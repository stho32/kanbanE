using KanbanE.BL.Nummernkreise;
using System.Diagnostics;
using System.Text.Json;
using KanbanE.BL.Aufgaben;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Ansicht;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Aufgaben;

[TestFixture]
public sealed class AufgabeAnlegenTests
{
    private static readonly Guid Kennung = Guid.Parse("94949494-0000-4000-8000-000000000094");

    [Test]
    public async Task Wenn_mi_Login_reparieren_anlegt_dann_entstehen_Aufgabe_Zustaendige_Platz_Nummer_1_Anlegen_und_Zugang_und_die_Meldung_kommt_nach_dem_Commit()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var verteiler = new AufzeichnenderVerteiler(welt.Verbindung);
        var anlegen = new AufgabeAnlegen(welt.Verbindung, welt.Uhr, verteiler, () => Kennung);

        var ergebnis = await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Login reparieren", ["mi"]));

        var aufgabe = Angelegt(ergebnis);
        var zuErledigen = Boardwelt.Spalte(board, "Zu erledigen");
        Assert.That(aufgabe, Is.EqualTo(aufgabe with { Id = Kennung, Kreis = "entwicklung", Nummer = 1, Titel = "Login reparieren",
            BoardId = board.Id, Board = "entwicklung", SpalteId = zuErledigen.Id, Spaltenname = "Zu erledigen" }));
        Assert.That(await ZeileAsync(welt, $"""
            SELECT CONCAT(a.Titel, '|', k.Kennung, '|', a.Nummer, '|', a.AngelegtVonBenutzerId, '|', IIF(a.AngelegtAm = a.GeaendertAm, 1, 0))
              FROM dbo.Aufgabe a
              JOIN dbo.Nummernkreis k ON k.Id = a.NummernkreisId
             WHERE a.Id = '{Kennung}';
            """), Is.EqualTo($"Login reparieren|entwicklung|1|{welt.Mi.Id}|1"));
        Assert.That(await ZeileAsync(welt, "SELECT STRING_AGG(PersonId, ',') FROM dbo.AufgabeZustaendige;"), Is.EqualTo($"{welt.Mi.EigenePersonId}"));
        Assert.That(await ZeileAsync(welt, "SELECT CONCAT(SpalteId, '|', Position, '|', AufgabeId) FROM dbo.Platz;"),
            Is.EqualTo($"{zuErledigen.Id}|0|{Kennung}"));
        Assert.That(await ZeileAsync(welt, "SELECT CONCAT(Art, '|', BenutzerId, '|', ISNULL(PersonId, -1), '|', BoardId, '|', Nachgetragen) FROM dbo.AufgabeEreignis;"),
            Is.EqualTo($"aufgabe.angelegt|{welt.Mi.Id}|{welt.Mi.EigenePersonId}|{board.Id}|0"));
        Assert.That(await ZeileAsync(welt, "SELECT CONCAT(ISNULL(VonSpalteId, -1), '|', NachSpalteId, '|', BenutzerId, '|', PersonId, '|', AufgabeId) FROM dbo.Spaltenwechsel;"),
            Is.EqualTo($"-1|{zuErledigen.Id}|{welt.Mi.Id}|{welt.Mi.EigenePersonId}|{Kennung}"));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT Zeitpunkt FROM dbo.AufgabeEreignis"), Is.EqualTo(Boardwelt.Zehn));
        using var wert = JsonDocument.Parse((string)(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT NeuerWert FROM dbo.AufgabeEreignis"))!);
        Assert.That(wert.RootElement.GetProperty("titel").GetString(), Is.EqualTo("Login reparieren"));
        Assert.That(wert.RootElement.GetProperty("zustaendigeIds")[0].GetInt32(), Is.EqualTo(welt.Mi.EigenePersonId));
        Assert.That(wert.RootElement.TryGetProperty("nummer", out _), Is.False, "die Nummer steht in der Zeile der Aufgabe");
        var beleg = verteiler.Meldungen.Single();
        Assert.That(beleg.WarSichtbar, Is.True, "gemeldet erst nach dem Commit");
        Assert.That(beleg.Ereignis, Is.EqualTo(beleg.Ereignis with { Art = "aufgabe.angelegt", BoardId = board.Id, AufgabeId = Kennung, SpalteId = zuErledigen.Id }));
    }

    [Test]
    public async Task Wenn_jb_ohne_Recht_eingeladen_mit_bearbeiten_oder_der_Superadmin_anlegt_dann_entscheidet_die_Stufe()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var anlegen = Anlegen(welt);

        var ohneRecht = await anlegen.AusfuehrenAsync(welt.Jb, Anfrage("Login reparieren", ["jb"]));
        var gibtsnicht = await anlegen.AusfuehrenAsync(welt.Jb, Anfrage("Login reparieren", ["jb"], "gibtsnicht"));
        await welt.GewaehreAsync(board, welt.Jb, 1);
        var eingeladen = await anlegen.AusfuehrenAsync(welt.Jb, Anfrage("Login reparieren", ["jb"]));
        var bestandNachAbweisungen = await BestandAsync(welt);
        await welt.EntziehAsync(board, welt.Jb);
        await welt.GewaehreAsync(board, welt.Jb, 2);
        var bearbeiten = await anlegen.AusfuehrenAsync(welt.Jb, Anfrage("Login reparieren", ["jb"]));
        var superadmin = await anlegen.AusfuehrenAsync(welt.Superadmin, Anfrage("Logout reparieren", ["sa"]));

        Assert.That(ohneRecht, Is.TypeOf<Aufgabenanlageergebnis.OhneSichtbaresBoard>());
        Assert.That(gibtsnicht, Is.TypeOf<Aufgabenanlageergebnis.OhneSichtbaresBoard>());
        Assert.That(eingeladen, Is.TypeOf<Aufgabenanlageergebnis.OhneBearbeitungsrecht>());
        Assert.That(bestandNachAbweisungen, Is.EqualTo(new long[] { 0, 0, 0, 0, 0, 0 }));
        Assert.That(Angelegt(bearbeiten).Nummer, Is.EqualTo(1));
        Assert.That(Angelegt(superadmin).Nummer, Is.EqualTo(2));
    }

    [TestCase("xy")]
    [TestCase("MI")]
    [TestCase("")]
    [TestCase("michaela")]
    public async Task Wenn_ein_Kuerzel_keiner_Person_gehoert_dann_ist_es_unbekannt_und_nichts_wird_geschrieben(string fremd)
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await welt.MiLegtAnAsync("Entwicklung");
        var verteiler = new AufzeichnenderVerteiler(welt.Verbindung);
        var anlegen = new AufgabeAnlegen(welt.Verbindung, welt.Uhr, verteiler, Guid.NewGuid);

        var ergebnis = await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Login reparieren", ["mi", fremd]));

        var unbekannt = (Aufgabenanlageergebnis.UnbekannteZustaendige)ergebnis;
        Assert.That(unbekannt.Kuerzel.Kuerzelanzahl, Is.EqualTo(1));
        Assert.That(unbekannt.Kuerzel[0], Is.EqualTo(fremd));
        Assert.That(await BestandAsync(welt), Is.EqualTo(new long[] { 0, 0, 0, 0, 0, 0 }));
        Assert.That(verteiler.Meldungen, Is.Empty);
        Assert.That(Angelegt(await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Login reparieren", ["mi", "jb", "sa"]))).Nummer, Is.EqualTo(1),
            "Positivkontrolle: bekannte Kürzel, keine Nummer verbraucht");
    }

    [Test]
    public async Task Wenn_eine_Spalte_gewaehlt_entfernt_oder_fremd_ist_dann_legt_das_Anlegen_dort_an_oder_weist_ab()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var planung = await welt.MiLegtAnAsync("Planung");
        var anlegen = Anlegen(welt);
        var inArbeit = Boardwelt.Spalte(board, "In Arbeit").Id;

        var gewaehlt = await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Z", ["mi"], spalte: inArbeit));
        var fremd = await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("W", ["mi"], spalte: Boardwelt.Spalte(planung, "In Arbeit").Id));
        await welt.EntferneSpalteAsync(board, "Zu erledigen");
        var ohneErsteSpalte = await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("V", ["mi"]));
        var entfernt = await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("U", ["mi"], spalte: Boardwelt.Spalte(board, "Zu erledigen").Id));

        Assert.That(Angelegt(gewaehlt).Spaltenname, Is.EqualTo("In Arbeit"));
        Assert.That(fremd, Is.TypeOf<Aufgabenanlageergebnis.UnzulaessigeSpalte>());
        Assert.That(Angelegt(ohneErsteSpalte).Spaltenname, Is.EqualTo("In Arbeit"), "erste aktive Spalte nach Position");
        Assert.That(entfernt, Is.TypeOf<Aufgabenanlageergebnis.UnzulaessigeSpalte>());
        Assert.That(await BestandAsync(welt), Is.EqualTo(new long[] { 2, 2, 2, 2, 2, 2 }));
    }

    [Test]
    public async Task Wenn_mi_X_und_Y_vor_A_und_B_anlegt_dann_liest_die_Sicht_Y_X_A_B_mit_Nummer_Titel_und_Zustaendigen_und_A_B_behalten_ihre_Plaetze()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        await welt.PlatziereAsync(board, "Zu erledigen", 10, a);
        await welt.PlatziereAsync(board, "Zu erledigen", 20, b);
        var anlegen = Anlegen(welt);

        var x = Angelegt(await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("X", ["mi", "jb"])));
        var y = Angelegt(await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Y", [])));
        var sicht = await new BoardAnsehen(welt.Verbindung).AusfuehrenAsync(welt.Mi, "entwicklung", new("3", false));
        var folge = await new KartenSeiteLesen(welt.Verbindung).AusfuehrenAsync(welt.Mi, "entwicklung", $"{Boardwelt.Spalte(board, "Zu erledigen").Id}",
            new(null, false), new("1", false));

        var gefunden = (Boardleseergebnis.Gefunden)sicht;
        var karten = Karten(gefunden.Sicht.Spalten[0].Seite);
        Assert.That(karten.Select(karte => karte.Aufgabe), Is.EqualTo(new[] { y.Id, x.Id, a }));
        Assert.That(karten[0].Nummer, Is.EqualTo(new Aufgabennummer(Nummernkreisart.Eigen, "entwicklung", 2)));
        Assert.That(karten[1].Nummer, Is.EqualTo(new Aufgabennummer(Nummernkreisart.Eigen, "entwicklung", 1)));
        Assert.That(karten[1].Titel, Is.EqualTo("X"));
        Assert.That(Kuerzel(karten[1]), Is.EqualTo(new[] { "jb", "mi" }));
        Assert.That(Kuerzel(karten[0]), Is.Empty);
        Assert.That(karten[2].Nummer, Is.Null, "Testumgebung: Aufgabe ohne Nummer");
        Assert.That(gefunden.Sicht.Spalten[0].Anzahl, Is.EqualTo(4));
        Assert.That(gefunden.GelieferteZeilen, Is.LessThanOrEqualTo(3 * (3 + 1)));
        var erste = Karten(((Kartenseitenergebnis.Gefunden)folge).Seite).Single();
        Assert.That(erste.Titel, Is.EqualTo("Y"));
        Assert.That(await ZeileAsync(welt, $"SELECT STRING_AGG(CONCAT(Position, ''), ',') WITHIN GROUP (ORDER BY Position) FROM dbo.Platz WHERE AufgabeId IN ('{a}', '{b}');"),
            Is.EqualTo("10,20"));
        Assert.That(await ZeileAsync(welt, "SELECT STRING_AGG(CONCAT(Position, ''), ',') WITHIN GROUP (ORDER BY Position) FROM dbo.Platz WHERE Position <= 0;"),
            Is.EqualTo("-1024,0"), "je Anlegen ein fallender Folgenwert ≤ 0");
    }

    // B0127, Probe der Folgeseite: der Cursor-Weg liest Nummer, Titel und Zuständige mit einer eigenen Abfrage,
    // die die erste Seite nicht deckt (Mutant „Titel nur auf der Folgeseite leer“ muss rot werden).
    [Test]
    public async Task Wenn_drei_nummerierte_Aufgaben_mit_limit_1_Seite_fuer_Seite_gelesen_werden_dann_tragen_auch_die_Folgeseiten_Nummer_Titel_und_Zustaendige()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var anlegen = Anlegen(welt);
        var a = Angelegt(await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Ohne Zuständige", [])));
        var b = Angelegt(await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Mit zwei Zuständigen", ["mi", "jb"])));
        var c = Angelegt(await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Mit einer Zuständigen", ["mi"])));
        var spalteId = Boardwelt.Spalte(board, "Zu erledigen").Id;
        var lesen = new KartenSeiteLesen(welt.Verbindung);

        var erste = Seite(await lesen.AusfuehrenAsync(welt.Mi, "entwicklung", $"{spalteId}", new(null, false), new("1", false)));
        var zweite = Seite(await lesen.AusfuehrenAsync(welt.Mi, "entwicklung", $"{spalteId}", new(erste.Weiter!.AlsText(), false), new("1", false)));
        var dritte = Seite(await lesen.AusfuehrenAsync(welt.Mi, "entwicklung", $"{spalteId}", new(zweite.Weiter!.AlsText(), false), new("1", false)));

        Assert.That(Karten(erste).Single(), Is.EqualTo(Karten(erste).Single() with { Aufgabe = c.Id, Nummer = new Aufgabennummer(Nummernkreisart.Eigen, "entwicklung", 3),
            Titel = "Mit einer Zuständigen" }));
        Assert.That(Kuerzel(Karten(erste).Single()), Is.EqualTo(new[] { "mi" }));
        var folgekarte = Karten(zweite).Single();
        Assert.That(folgekarte, Is.EqualTo(folgekarte with { Aufgabe = b.Id, Nummer = new Aufgabennummer(Nummernkreisart.Eigen, "entwicklung", 2), Titel = "Mit zwei Zuständigen" }));
        Assert.That(Kuerzel(folgekarte), Is.EqualTo(new[] { "jb", "mi" }));
        var letzte = Karten(dritte).Single();
        Assert.That(letzte, Is.EqualTo(letzte with { Aufgabe = a.Id, Nummer = new Aufgabennummer(Nummernkreisart.Eigen, "entwicklung", 1), Titel = "Ohne Zuständige" }));
        Assert.That(Kuerzel(letzte), Is.Empty);
        Assert.That(dritte.Weiter, Is.Null);
        Assert.That(new[] { erste.Anzahl, zweite.Anzahl, dritte.Anzahl }, Is.EqualTo(new[] { 3, 3, 3 }));
    }

    // Prüfen-dann-Handeln, deterministisch: die Zwischenstufe (Anlageort lesen) läuft mit gehaltener Transaktion; ein gleichzeitiges Entfernen
    // der Spalte muss warten (Lock-Timeout 1222), sonst legte das Anlegen eine Karte in eine Spalte, die gerade verschwindet.
    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_der_Anlageort_gelesen_und_die_Transaktion_gehalten_wird_dann_wartet_das_Entfernen_der_Spalte_bis_zum_Ende(bool ausdruecklicheSpalte)
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var zuErledigen = Boardwelt.Spalte(board, "Zu erledigen");
        var gewaehlt = zuErledigen;
        int? spalteId = null;
        if (ausdruecklicheSpalte)
        {
            gewaehlt = Boardwelt.Spalte(board, "In Arbeit");
            spalteId = gewaehlt.Id;
        }

        var entfernen = $"SET LOCK_TIMEOUT 500; UPDATE dbo.Spalte SET EntferntAm = SYSDATETIMEOFFSET() WHERE Id = {gewaehlt.Id};";
        SqlException? waehrendDerTransaktion = null;
        var ort = await new SqlZugriff().MitVerbindungAsync(welt.Verbindung, verbindung => verbindung.InTransaktionAsync(async transaktion =>
        {
            var gelesen = await new PlatzRepository().LiesAnlageortAsync(transaktion, board.Id, spalteId, CancellationToken.None);
            waehrendDerTransaktion = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(welt.Verbindung, entfernen));
            return gelesen;
        }, CancellationToken.None));

        Assert.That(ort!.SpalteId, Is.EqualTo(gewaehlt.Id));
        Assert.That(waehrendDerTransaktion!.Number, Is.EqualTo(1222), "das Entfernen wartet auf die Lesesperre und läuft in den Lock-Timeout");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Spalte WHERE Id = {gewaehlt.Id} AND EntferntAm IS NULL"), Is.EqualTo(1),
            "die Spalte ist noch da");
        await Datenbank.FuehreAusAsync(welt.Verbindung, entfernen);
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Spalte WHERE Id = {gewaehlt.Id} AND EntferntAm IS NULL"), Is.Zero,
            "Positivkontrolle: nach dem Ende der Transaktion lässt sich die Spalte entfernen");
    }

    // Haken am Repository ohne Testschnittstelle: ein Trigger der Test-Datenbank lässt die eine Anweisung scheitern.
    [TestCase("dbo.AufgabeZustaendige", "AFTER INSERT")]
    [TestCase("dbo.Platz", "AFTER INSERT")]
    [TestCase("dbo.AufgabeEreignis", "AFTER INSERT")]
    [TestCase("dbo.Spaltenwechsel", "AFTER INSERT")]
    [TestCase("dbo.Nummernkreis", "AFTER UPDATE")]
    public async Task Wenn_das_Anlegen_an_einer_Stelle_scheitert_dann_bleibt_nichts_der_Kreis_steht_und_die_naechste_bekommt_5(string tabelle, string art)
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await welt.MiLegtAnAsync("Entwicklung");
        var verteiler = new AufzeichnenderVerteiler(welt.Verbindung);
        var anlegen = new AufgabeAnlegen(welt.Verbindung, welt.Uhr, verteiler, Guid.NewGuid);
        foreach (var titel in new[] { "eins", "zwei", "drei", "vier" })
        {
            Angelegt(await anlegen.AusfuehrenAsync(welt.Mi, Anfrage(titel, ["mi"])));
        }

        var vorher = await BestandAsync(welt);
        var meldungenVorher = verteiler.Meldungen.Count;
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            CREATE TRIGGER dbo.TR_Haken ON {tabelle} {art}
            AS
            BEGIN
                THROW 50094, N'Haken', 1;
            END;
            """);

        var fehler = Assert.ThrowsAsync<SqlException>(() => anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Login reparieren", ["mi"])));

        Assert.That(fehler!.Number, Is.EqualTo(50094));
        Assert.That(vorher, Is.EqualTo(new long[] { 4, 4, 4, 4, 4, 4 }));
        Assert.That(await BestandAsync(welt), Is.EqualTo(vorher), "Aufgabe, Zuständige, Platz, Ereignis, Zugang und Kreis unverändert");
        Assert.That(verteiler.Meldungen, Has.Count.EqualTo(meldungenVorher), "keine Sicht wird benachrichtigt");
        await Datenbank.FuehreAusAsync(welt.Verbindung, "DROP TRIGGER dbo.TR_Haken;");
        Assert.That(Angelegt(await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Login reparieren", ["mi"]))).Nummer, Is.EqualTo(5));
    }

    [Test]
    public async Task Wenn_20_gleichzeitig_anlegen_und_jedes_zehnte_nach_der_Nummer_scheitert_dann_entstehen_1_bis_18_ohne_Verklemmung_mit_je_einem_Zaehlerschritt()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await welt.MiLegtAnAsync("Entwicklung");
        await Datenbank.FuehreAusAsync(welt.Verbindung, """
            CREATE TABLE dbo.ZaehlerProbe (Nr INT IDENTITY(1, 1) NOT NULL PRIMARY KEY);
            """);
        await Datenbank.FuehreAusAsync(welt.Verbindung, """
            CREATE TRIGGER dbo.TR_ZaehlerProbe ON dbo.Nummernkreis AFTER UPDATE
            AS
            BEGIN
                SET NOCOUNT ON;
                INSERT INTO dbo.ZaehlerProbe DEFAULT VALUES;
            END;
            """);
        await Datenbank.FuehreAusAsync(welt.Verbindung, """
            CREATE TRIGGER dbo.TR_ScheitertNachDerNummer ON dbo.Aufgabe AFTER UPDATE
            AS
            BEGIN
                IF EXISTS (SELECT 1 FROM inserted WHERE Titel LIKE N'scheitert%')
                BEGIN
                    THROW 50094, N'Haken', 1;
                END;
            END;
            """);
        var anlegen = Anlegen(welt);
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var versuche = new Task<Aufgabenanlageergebnis>[20];
        for (var index = 0; index < versuche.Length; index++)
        {
            var titel = $"aufgabe {index}";
            if (index % 10 == 9)
            {
                titel = $"scheitert {index}";
            }

            versuche[index] = LegeNachStartAnAsync(start.Task, anlegen, welt.Mi, titel);
        }

        using var leserStopp = new CancellationTokenSource();
        var leser = LiesDieSichtFortlaufendAsync(welt, leserStopp.Token);
        start.SetResult();
        var ausgaenge = await AusgaengeAsync(versuche);
        await leserStopp.CancelAsync();
        var lesezeiten = await leser;

        Assert.That(ausgaenge.Fehlernummern, Is.EqualTo(new[] { 50094, 50094 }), "nur die zwei Haken, keine Verklemmung (1205)");
        Assert.That(ausgaenge.Nummern.Order(), Is.EqualTo(Enumerable.Range(1, 18).Select(nummer => (long)nummer)));
        Assert.That(await BestandAsync(welt), Is.EqualTo(new long[] { 18, 18, 18, 18, 18, 18 }));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(DISTINCT Position) FROM dbo.Platz"), Is.EqualTo(18));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.ZaehlerProbe"), Is.EqualTo(18),
            "genau ein Zählerschritt je gelungenem Anlegen; die zwei gescheiterten sind zurückgerollt");
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT CAST(current_value AS BIGINT) FROM sys.sequences WHERE name = N'PlatzOben'"),
            Is.EqualTo(-19 * 1024L), "genau ein Platzwert je Anlegen, auch für die zwei gescheiterten");
        var p95 = Perzentil95(lesezeiten);
        TestContext.Out.WriteLine($"Lastbeobachtung: {lesezeiten.Count} Board-Sichten während des Anlegens, p95 {p95} ms");
        Assert.That(lesezeiten, Is.Not.Empty);
    }

    private static async Task<Aufgabenanlageergebnis> LegeNachStartAnAsync(Task start, AufgabeAnlegen anlegen, AngemeldeterBenutzer mi, string titel)
    {
        await start;
        return await anlegen.AusfuehrenAsync(mi, Anfrage(titel, ["mi"]));
    }

    private static async Task<(List<long> Nummern, List<int> Fehlernummern)> AusgaengeAsync(Task<Aufgabenanlageergebnis>[] versuche)
    {
        var nummern = new List<long>();
        var fehlernummern = new List<int>();
        foreach (var versuch in versuche)
        {
            try
            {
                nummern.Add(Angelegt(await versuch).Nummer);
            }
            catch (SqlException fehler)
            {
                fehlernummern.Add(fehler.Number);
            }
        }

        return (nummern, fehlernummern);
    }

    private static async Task<List<long>> LiesDieSichtFortlaufendAsync(Boardwelt welt, CancellationToken stopp)
    {
        var ansehen = new BoardAnsehen(welt.Verbindung);
        var zeiten = new List<long>();
        while (!stopp.IsCancellationRequested)
        {
            var uhr = Stopwatch.StartNew();
            await ansehen.AusfuehrenAsync(welt.Mi, "entwicklung", new(null, false));
            zeiten.Add(uhr.ElapsedMilliseconds);
        }

        return zeiten;
    }

    private static long Perzentil95(List<long> zeiten)
    {
        var sortiert = zeiten.Order().ToList();
        var stelle = (int)Math.Ceiling(sortiert.Count * 0.95) - 1;
        return sortiert[Math.Max(stelle, 0)];
    }

    private static AufgabeAnlegen Anlegen(Boardwelt welt) => new(welt.Verbindung, welt.Uhr, new AufzeichnenderVerteiler(welt.Verbindung), Guid.NewGuid);

    private static Aufgabenanfrage Anfrage(string titel, string[] zustaendige, string board = "entwicklung", int? spalte = null) =>
        new(titel, board, zustaendige, spalte);

    private static AngelegteAufgabe Angelegt(Aufgabenanlageergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.TypeOf<Aufgabenanlageergebnis.AufgabeAngelegt>());
        return ((Aufgabenanlageergebnis.AufgabeAngelegt)ergebnis).Aufgabe;
    }

    private static Kartenseite Seite(Kartenseitenergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.TypeOf<Kartenseitenergebnis.Gefunden>());
        return ((Kartenseitenergebnis.Gefunden)ergebnis).Seite;
    }

    private static List<Karte> Karten(Kartenseite seite)
    {
        var karten = new List<Karte>();
        foreach (var karte in seite.Karten)
        {
            karten.Add(karte);
        }

        return karten;
    }

    private static string[] Kuerzel(Karte karte)
    {
        var kuerzel = new List<string>();
        foreach (var eintrag in karte.Zustaendige)
        {
            kuerzel.Add(eintrag);
        }

        return kuerzel.ToArray();
    }

    private static async Task<string?> ZeileAsync(Boardwelt welt, string sql) => (string?)await Datenbank.LiesWertAsync(welt.Verbindung, sql);

    // Aufgabe, Zuständige, Platz, Aufgabenereignis, Spaltenwechsel, Summe der Kreise.
    private static async Task<long[]> BestandAsync(Boardwelt welt)
    {
        string[] abfragen =
        [
            "SELECT COUNT_BIG(*) FROM dbo.Aufgabe", "SELECT COUNT_BIG(*) FROM dbo.AufgabeZustaendige", "SELECT COUNT_BIG(*) FROM dbo.Platz",
            "SELECT COUNT_BIG(*) FROM dbo.AufgabeEreignis", "SELECT COUNT_BIG(*) FROM dbo.Spaltenwechsel",
            "SELECT CAST(ISNULL(SUM(Letzte), 0) AS BIGINT) FROM dbo.Nummernkreis"
        ];
        var bestand = new long[abfragen.Length];
        for (var index = 0; index < abfragen.Length; index++)
        {
            bestand[index] = (long)(await Datenbank.LiesWertAsync(welt.Verbindung, abfragen[index]))!;
        }

        return bestand;
    }
}
