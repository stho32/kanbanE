using System.Reflection;
using System.Xml.Linq;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Ansicht;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Boards;

[TestFixture]
public sealed class KartenmetadatenLeseaufwandTests
{
    [TestCase(1)]
    [TestCase(50)]
    public async Task Wenn_Karten_je_zwanzig_Labels_und_Herkuenfte_tragen_dann_liefert_jeder_Leseweg_zwei_Abfragen_Karten_und_wartet_auf(int anzahl)
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        await welt.PlatziereVieleAsync(board, "Zu erledigen", anzahl);
        await BelegeMetadatenAsync(welt.Verbindung);
        await BelegeFortschrittAsync(welt.Verbindung);
        var spalte = Boardwelt.Spalte(board, "Zu erledigen").Id;
        var repository = new BoardleseRepository(welt.Verbindung);
        const int seitengroesse = 50;

        var sicht = await repository.LiesSpaltenAsync(welt.Mi, board.Id, new Boardleseform(seitengroesse), default);
        var erste = await repository.LiesSeiteAsync(welt.Mi, board.Id, spalte, new Kartenseitenform(null, seitengroesse), default);
        var cursorVorAllenKarten = new Kartencursor(spalte, long.MinValue);
        var folge = await repository.LiesSeiteAsync(welt.Mi, board.Id, spalte, new Kartenseitenform(cursorVorAllenKarten, seitengroesse), default);

        Assert.That((sicht.Abfragen, erste.Abfragen, folge.Abfragen), Is.EqualTo((2L, 2L, 2L)), "zwei Anweisungen je Seite, nie je Karte: die Karten und „wartet auf“ (I0109, B1788)");
        Assert.That((erste.GelieferteZeilen, folge.GelieferteZeilen), Is.EqualTo(((long)anzahl, (long)anzahl)));
        Assert.That(sicht.Spalten.Erste.Id, Is.EqualTo(spalte));
        PruefeKarten(sicht.Spalten.Erste.Seite, anzahl);
        PruefeKarten(erste.Seite!, anzahl);
        PruefeKarten(folge.Seite!, anzahl);
    }

    [Test]
    public async Task Wenn_zehntausend_Karten_Fortschritt_tragen_dann_liest_die_erste_Seite_hoechstens_zwei_Zeilen_je_Karte()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        await welt.PlatziereVieleAsync(board, "Zu erledigen", 10_000);
        await BelegeFortschrittAsync(welt.Verbindung);
        var spalte = Boardwelt.Spalte(board, "Zu erledigen").Id;

        const int seitengroesse = 50;
        var zeilen = await GeleseneFortschrittszeilenAsync(welt.Verbindung, welt.Mi, board.Id, spalte, seitengroesse);

        Assert.That(zeilen, Is.InRange(seitengroesse, 2 * seitengroesse));
        TestContext.Out.WriteLine($"Fortschritt: {zeilen} gelesene Zeilen für {seitengroesse} Karten.");
    }

    private static Task BelegeFortschrittAsync(string verbindung) =>
        Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.AufgabeFortschritt (AufgabeId, Prozent, Kurzstatus, GesetztAm, GesetztVonBenutzerId, GesetztVonPersonId)
                 SELECT a.Id, 0, N'Offen', a.AngelegtAm, a.AngelegtVonBenutzerId, b.PersonId
                   FROM dbo.Aufgabe a
                   JOIN dbo.Benutzer b ON b.Id = a.AngelegtVonBenutzerId;
            """);

    private static async Task<int> GeleseneFortschrittszeilenAsync(string ziel, AngemeldeterBenutzer benutzer, int boardId, int spalteId, int seitengroesse)
    {
        var abfrage = typeof(BoardleseRepository).GetField("LiesErsteSeite", BindingFlags.NonPublic | BindingFlags.Static)
            ?.GetValue(null) as string;
        Assert.That(abfrage, Is.Not.Null, "Plan derselben Abfrage, die die Anwendung ausführt");
        await using var verbindung = new SqlConnection(ziel);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = $"SET STATISTICS XML ON;\n{abfrage}\nSET STATISTICS XML OFF;";
        befehl.Parameters.AddWithValue("@BoardId", boardId);
        befehl.Parameters.AddWithValue("@SpalteId", spalteId);
        befehl.Parameters.AddWithValue("@KartenMitFortsetzung", seitengroesse + 1);
        befehl.Parameters.AddWithValue("@Jetzt", DateTimeOffset.UtcNow);
        foreach (var parameter in Sichtbarkeitsfilter.Parameter(benutzer))
        {
            befehl.Parameters.AddWithValue(parameter.Name, parameter.Wert);
        }

        await using var leser = await befehl.ExecuteReaderAsync();
        Assert.That(await leser.NextResultAsync(), Is.True, "SQL Server liefert den tatsächlichen Ausführungsplan");
        Assert.That(await leser.ReadAsync(), Is.True);
        var plan = XDocument.Parse(leser.GetString(0));
        XNamespace sql = "http://schemas.microsoft.com/sqlserver/2004/07/showplan";
        var operatoren = plan.Descendants(sql + "RelOp").Where(op => op.Elements()
            .SelectMany(kind => kind.Elements(sql + "Object")).Any(tabelle => (string?)tabelle.Attribute("Table") == "[AufgabeFortschritt]")).ToArray();
        Assert.That(operatoren, Is.Not.Empty);
        Assert.That(operatoren.Select(op => (string?)op.Attribute("PhysicalOp")), Is.All.EndsWith("Seek"));
        return operatoren.SelectMany(op => op.Elements(sql + "RunTimeInformation"))
            .SelectMany(laufzeit => laufzeit.Elements(sql + "RunTimeCountersPerThread")).Sum(zaehler => (int?)zaehler.Attribute("ActualRowsRead") ?? 0);
    }

    [Test]
    public async Task Wenn_der_Cursor_der_ersten_Seite_gelesen_wird_dann_zeigt_jede_Folgekarte_ihre_eigenen_Angaben_aus_zwei_Abfragen_Karten_und_wartet_auf()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var karten = await welt.PlatziereVieleAsync(board, "Zu erledigen", 3);
        await BelegeEigeneAngabenJeKarteAsync(welt.Verbindung, karten);
        var spalte = Boardwelt.Spalte(board, "Zu erledigen").Id;
        var repository = new BoardleseRepository(welt.Verbindung);

        var sicht = await repository.LiesSpaltenAsync(welt.Mi, board.Id, new Boardleseform(1), default);
        var erste = await repository.LiesSeiteAsync(welt.Mi, board.Id, spalte, new Kartenseitenform(null, 1), default);
        var zweite = await repository.LiesSeiteAsync(welt.Mi, board.Id, spalte, new Kartenseitenform(erste.Seite!.Weiter, 1), default);
        var dritte = await repository.LiesSeiteAsync(welt.Mi, board.Id, spalte, new Kartenseitenform(zweite.Seite!.Weiter, 1), default);
        var ueberZweiten = await repository.LiesSeiteAsync(welt.Mi, board.Id, spalte, new Kartenseitenform(erste.Seite.Weiter, 50), default);

        Assert.That((sicht.Abfragen, erste.Abfragen, zweite.Abfragen, dritte.Abfragen, ueberZweiten.Abfragen), Is.EqualTo((2L, 2L, 2L, 2L, 2L)), "zwei Anweisungen je Seite: die Karten und „wartet auf“ (I0109, B1788)");
        Assert.That((erste.GelieferteZeilen, zweite.GelieferteZeilen, dritte.GelieferteZeilen, ueberZweiten.GelieferteZeilen),
            Is.EqualTo((2L, 2L, 1L, 2L)), "je Seite Limit + 1 Karten gelesen, nie mehr");
        Assert.That(dritte.Seite!.Weiter, Is.Null);
        Assert.That(zweite.Seite.Weiter, Is.Not.Null);
        PruefeErsteKarte(sicht.Spalten.Erste.Seite.Karten[0], karten[0]);
        PruefeErsteKarte(erste.Seite.Karten[0], karten[0]);
        PruefeZweiteKarte(zweite.Seite.Karten[0], karten[1]);
        PruefeKarteOhneAngaben(dritte.Seite.Karten[0], karten[2]);
        Assert.That(ueberZweiten.Seite!.Karten.Kartenanzahl, Is.EqualTo(2));
        PruefeZweiteKarte(ueberZweiten.Seite.Karten[0], karten[1]);
        PruefeKarteOhneAngaben(ueberZweiten.Seite.Karten[1], karten[2]);
    }

    private static List<string> Auflisten(Kartenlabels labels)
    {
        var liste = new List<string>();
        foreach (var label in labels)
        {
            liste.Add(label);
        }

        return liste;
    }

    private static List<Kartenherkunft> Auflisten(Kartenherkuenfte herkuenfte)
    {
        var liste = new List<Kartenherkunft>();
        foreach (var herkunft in herkuenfte)
        {
            liste.Add(herkunft);
        }

        return liste;
    }

    private static void PruefeErsteKarte(Karte karte, Guid aufgabe)
    {
        Assert.That(karte.Aufgabe, Is.EqualTo(aufgabe));
        Assert.That(karte.Klasse, Is.EqualTo("bug"));
        Assert.That(Auflisten(karte.Labels), Is.EqualTo(new[] { "zeta" }));
        Assert.That(karte.Faellig, Is.EqualTo(new DateOnly(2026, 1, 1)));
        Assert.That(Auflisten(karte.Herkunft), Is.EqualTo(new[] { new Kartenherkunft("kx", "A1") }));
    }

    private static void PruefeZweiteKarte(Karte karte, Guid aufgabe)
    {
        Assert.That(karte.Aufgabe, Is.EqualTo(aufgabe));
        Assert.That(karte.Klasse, Is.EqualTo("feature"));
        Assert.That(Auflisten(karte.Labels), Is.EqualTo(new[] { "alpha", "beta" }), "nach Position, nicht nach Einfügereihenfolge");
        Assert.That(karte.Faellig, Is.EqualTo(new DateOnly(2026, 2, 3)));
        Assert.That(Auflisten(karte.Herkunft), Is.EqualTo(new[] { new Kartenherkunft("gw", "7"), new Kartenherkunft("kx", "I9") }),
            "Herkunft nach aktuellem Anwendungskürzel sortiert, kd wurde zu kx umbenannt");
    }

    private static void PruefeKarteOhneAngaben(Karte karte, Guid aufgabe)
    {
        Assert.That(karte.Aufgabe, Is.EqualTo(aufgabe));
        Assert.That(karte.Klasse, Is.Null);
        Assert.That(karte.Labels.Labelanzahl, Is.Zero);
        Assert.That(karte.Faellig, Is.Null);
        Assert.That(karte.Herkunft.Herkunftsanzahl, Is.Zero);
    }

    private static void PruefeKarten(Kartenseite seite, int anzahl)
    {
        Assert.That(seite.Karten.Kartenanzahl, Is.EqualTo(anzahl));
        foreach (var karte in seite.Karten)
        {
            Assert.That((karte.Labels.Labelanzahl, karte.Herkunft.Herkunftsanzahl), Is.EqualTo((20, 20)));
            Assert.That((karte.Fortschritt?.Prozent, karte.Fortschritt?.Kurzstatus), Is.EqualTo((0, "Offen")));
        }
    }

    private static Task BelegeEigeneAngabenJeKarteAsync(string verbindung, IReadOnlyList<Guid> karten) =>
        Datenbank.FuehreAusAsync(verbindung, $"""
            INSERT INTO dbo.Anwendung (Kuerzel, Name, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT k.Kuerzel, k.Name, SYSDATETIMEOFFSET(), MIN(b.Id)
                   FROM (VALUES ('kd', N'kanbanD'), ('gw', N'gitreviewA')) k (Kuerzel, Name)
                  CROSS JOIN dbo.Benutzer b
                  GROUP BY k.Kuerzel, k.Name;

            INSERT INTO dbo.Klasse (Schluessel)
                 VALUES ('bug'), ('feature');

            UPDATE dbo.Aufgabe
               SET KlasseId = (SELECT Id FROM dbo.Klasse WHERE Schluessel = 'bug'), Faellig = '2026-01-01'
             WHERE Id = '{karten[0]}';

            UPDATE dbo.Aufgabe
               SET KlasseId = (SELECT Id FROM dbo.Klasse WHERE Schluessel = 'feature'), Faellig = '2026-02-03'
             WHERE Id = '{karten[1]}';

            INSERT INTO dbo.AufgabeLabel (AufgabeId, Position, Label, Faltschluessel)
                 VALUES ('{karten[0]}', 1, N'zeta', N'ZETA'),
                        ('{karten[1]}', 2, N'beta', N'BETA'),
                        ('{karten[1]}', 1, N'alpha', N'ALPHA');

            INSERT INTO dbo.AufgabeHerkunft (AufgabeId, AnwendungId, Verweis)
                 SELECT '{karten[0]}', an.Id, N'A1'
                   FROM dbo.Anwendung an
                  WHERE an.Kuerzel = 'kd';

            INSERT INTO dbo.AufgabeHerkunft (AufgabeId, AnwendungId, Verweis)
                 SELECT '{karten[1]}', an.Id, v.Verweis
                   FROM dbo.Anwendung an
                   JOIN (VALUES ('kd', N'I9'), ('gw', N'7')) v (Kuerzel, Verweis) ON v.Kuerzel = an.Kuerzel;

            UPDATE dbo.Anwendung
               SET Kuerzel = 'kx'
             WHERE Kuerzel = 'kd';
            """);

    private static Task BelegeMetadatenAsync(string verbindung) =>
        Datenbank.FuehreAusAsync(verbindung, """
            INSERT INTO dbo.Anwendung (Kuerzel, Name, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT 'kd', N'kanbanD', SYSDATETIMEOFFSET(), MIN(b.Id)
                   FROM dbo.Benutzer b;

            INSERT INTO dbo.AufgabeLabel (AufgabeId, Position, Label, Faltschluessel)
                 SELECT a.Id, n.value, CONCAT(N'Label,', n.value), CONCAT(N'LABEL,', n.value)
                   FROM dbo.Aufgabe a
                  CROSS JOIN GENERATE_SERIES(1, 20) n;

            INSERT INTO dbo.AufgabeHerkunft (AufgabeId, AnwendungId, Verweis)
                 SELECT a.Id, an.Id, CONCAT(N'Verweis,', n.value)
                   FROM dbo.Aufgabe a
                  CROSS JOIN dbo.Anwendung an
                  CROSS JOIN GENERATE_SERIES(1, 20) n;
            """);
}
