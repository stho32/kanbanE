using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Klassenvorgabe;
using Microsoft.Data.SqlClient;
using static KanbanE.BL.IntegrationTests.Klassenvorgabe.KlassenRepositoryTests;

namespace KanbanE.BL.IntegrationTests.Klassenvorgabe.Boardklassen;

// B1251, erster Test (ADR-0082 Entscheidung 3, N1): die Lesestelle „wirksam“ liefert Quelle und Liste aus der Spalte der Wahlzeile in einer Anweisung (RCSI).
[TestFixture]
public sealed class WirksameKlassenTests
{
    [Test]
    public async Task Wenn_das_Board_keine_Wahlzeile_hat_dann_folgt_es_der_Vorgabe_und_wenn_es_eigene_Zeilen_oder_keine_hat_dann_gilt_der_Zustand_seiner_Wahl()
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        var folgt = await welt.BoardAsync("Folgt");
        var eigene = await welt.BoardAsync("Eigene");
        var leer = await welt.BoardAsync("Leer");
        var keine = await welt.BoardAsync("Keine");
        await welt.WaehleDirektAsync(eigene.Id, Klassenquelle.Eigene, Klassenwelt.Risiko, Bug with { Bezeichnung = "Defekt" });
        await welt.WaehleDirektAsync(leer.Id, Klassenquelle.Eigene);
        await welt.WaehleDirektAsync(keine.Id, Klassenquelle.Keine);

        var folgeliste = await welt.LiesAsync(folgt.Id);
        var eigeneliste = await welt.LiesAsync(eigene.Id);
        var leereliste = await welt.LiesAsync(leer.Id);
        var keineliste = await welt.LiesAsync(keine.Id);

        Assert.That(folgeliste.Quelle, Is.EqualTo(Klassenquelle.Vorgabe));
        Assert.That((Klasse[])[.. folgeliste], Is.EqualTo(new[] { Bug, Feature }), "ohne Wahlzeile gilt die Vorgabe in Anlegereihenfolge");
        Assert.That(eigeneliste.Quelle, Is.EqualTo(Klassenquelle.Eigene));
        Assert.That((Klasse[])[.. eigeneliste], Is.EqualTo(new[] { Klassenwelt.Risiko, Bug with { Bezeichnung = "Defekt" } }), "eigene Zeilen in ihrer Reihenfolge, nicht die der Vorgabe");
        Assert.That(leereliste.Quelle, Is.EqualTo(Klassenquelle.Eigene), "eigene ohne Zeilen bleibt `eigene`");
        Assert.That(leereliste.Anzahl, Is.Zero);
        Assert.That(keineliste.Quelle, Is.EqualTo(Klassenquelle.Keine));
        Assert.That(keineliste.Anzahl, Is.Zero);
    }

    [Test]
    public async Task Wenn_die_Vorgabe_leer_ist_dann_unterscheiden_sich_eigene_leer_und_keine_in_der_Quelle_und_beide_Listen_sind_leer()
    {
        await using var welt = await Klassenwelt.MitVorgabeAsync();
        var a = await welt.BoardAsync("A");
        var b = await welt.BoardAsync("B");
        var c = await welt.BoardAsync("C");
        await welt.WaehleDirektAsync(a.Id, Klassenquelle.Eigene);
        await welt.WaehleDirektAsync(b.Id, Klassenquelle.Keine);

        var listen = new[] { await welt.LiesAsync(a.Id), await welt.LiesAsync(b.Id), await welt.LiesAsync(c.Id) };

        Assert.That(listen.Select(liste => liste.Quelle), Is.EqualTo(new[] { Klassenquelle.Eigene, Klassenquelle.Keine, Klassenquelle.Vorgabe }),
            "die Quelle kommt aus der Spalte, nicht aus der Zeilenzahl (Mutant „COUNT = 0 ⇒ Keine“ wird rot)");
        Assert.That(listen.Select(liste => liste.Anzahl), Is.EqualTo(new[] { 0, 0, 0 }));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardKlasse;"), Is.Zero);
    }

    // Eine zweite Sitzung schreibt den Wechsel in Schritten und hält die Transaktion offen: der Leser sieht bei jedem Zwischenstand den bestätigten Stand ganz, nie `Vorgabe` mit
    // eigenen Zeilen und nie `Eigene` mit halber Liste (je 50 Läufe, beide Richtungen).
    [TestCase(true)]
    [TestCase(false)]
    public async Task Wenn_der_Wechsel_zwischen_den_Schreibschritten_gelesen_wird_dann_sieht_der_Leser_nie_einen_gerissenen_Stand(bool zurueckZurVorgabe)
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        var board = await welt.BoardAsync("Wechsel");
        var defekt = Bug with { Bezeichnung = "Defekt" };
        Klasse[] eigene = [Klassenwelt.Risiko, defekt];
        Klasse[] vorgabe = [Bug, Feature];
        for (var lauf = 0; lauf < 50; lauf++)
        {
            if (zurueckZurVorgabe)
            {
                await welt.WaehleDirektAsync(board.Id, Klassenquelle.Eigene, eigene);
                await WechselAsync(welt, [$"DELETE FROM dbo.BoardKlasse WHERE BoardId = {board.Id};", $"DELETE FROM dbo.BoardKlassenwahl WHERE BoardId = {board.Id};"],
                    (Klassenquelle.Eigene, eigene), (Klassenquelle.Vorgabe, vorgabe), board.Id);
                continue;
            }

            await WechselAsync(welt, [Wahl(board.Id, welt.Mi.Id), Zeile(board.Id, "risiko", "Risiko", "orange", 1, welt.Mi.Id), Zeile(board.Id, "bug", "Defekt", "red", 2, welt.Mi.Id)],
                (Klassenquelle.Vorgabe, vorgabe), (Klassenquelle.Eigene, eigene), board.Id);
            await Datenbank.FuehreAusAsync(welt.Verbindung, $"DELETE FROM dbo.BoardKlasse WHERE BoardId = {board.Id}; DELETE FROM dbo.BoardKlassenwahl WHERE BoardId = {board.Id};");
        }
    }

    // Positivkontrolle: derselbe Aufbau reißt einen Leser mit zwei Anweisungen (erst die Quelle, dann die Zeilen) — erst dadurch beweist die Probe oben etwas.
    [Test]
    public async Task Wenn_ein_Leser_Quelle_und_Zeilen_in_zwei_Anweisungen_liest_dann_reisst_ihn_der_Wechsel_dazwischen()
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        var board = await welt.BoardAsync("Riss");
        await welt.WaehleDirektAsync(board.Id, Klassenquelle.Eigene, Klassenwelt.Risiko);

        var quelle = (string)(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT Quelle FROM dbo.BoardKlassenwahl WHERE BoardId = {board.Id};"))!;
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"DELETE FROM dbo.BoardKlasse WHERE BoardId = {board.Id}; DELETE FROM dbo.BoardKlassenwahl WHERE BoardId = {board.Id};");
        var zeilen = await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Klassenvorgabe;");

        Assert.That((quelle, zeilen), Is.EqualTo(("eigene", 2)), "der gerissene Leser meldet `eigene` mit den Zeilen der Vorgabe");
        var ganz = await welt.LiesAsync(board.Id);
        Assert.That((ganz.Quelle, ganz.Anzahl), Is.EqualTo((Klassenquelle.Vorgabe, 2)));
    }

    // Die Schritte laufen in einer offenen Transaktion einer zweiten Sitzung; nach jedem Schritt liest der Leser, erst nach dem Commit sieht er den neuen Stand.
    private static async Task WechselAsync(Klassenwelt welt, string[] schritte, (Klassenquelle Quelle, Klasse[] Klassen) vorher, (Klassenquelle Quelle, Klasse[] Klassen) nachher,
        int boardId)
    {
        await using var verbindung = new SqlConnection(welt.Verbindung);
        await verbindung.OpenAsync();
        await using var transaktion = (SqlTransaction)await verbindung.BeginTransactionAsync();
        var nummer = 0;
        foreach (var schritt in schritte)
        {
            await using var befehl = verbindung.CreateCommand();
            befehl.Transaction = transaktion;
            befehl.CommandText = schritt;
            await befehl.ExecuteNonQueryAsync();
            nummer++;
            await PruefeAsync(welt, boardId, vorher, $"nach Schritt {nummer} vor dem Commit");
        }

        await transaktion.CommitAsync();
        await PruefeAsync(welt, boardId, nachher, "nach dem Commit");
    }

    private static async Task PruefeAsync(Klassenwelt welt, int boardId, (Klassenquelle Quelle, Klasse[] Klassen) erwartet, string wann)
    {
        var liste = await welt.LiesAsync(boardId);
        Assert.That((liste.Quelle, Klassen: (Klasse[])[.. liste]), Is.EqualTo((erwartet.Quelle, erwartet.Klassen)), wann);
    }

    private static string Wahl(int boardId, int benutzerId) => $"""
        INSERT INTO dbo.BoardKlassenwahl (BoardId, Quelle, GesetztAm, GesetztVonBenutzerId)
             VALUES ({boardId}, 'eigene', SYSDATETIMEOFFSET(), {benutzerId});
        """;

    private static string Zeile(int boardId, string schluessel, string bezeichnung, string farbe, int position, int benutzerId) => $"""
        IF NOT EXISTS (SELECT 1 FROM dbo.Klasse WHERE Schluessel = N'{schluessel}')
            INSERT INTO dbo.Klasse (Schluessel) VALUES (N'{schluessel}');

        INSERT INTO dbo.BoardKlasse (BoardId, KlasseId, Bezeichnung, Farbe, Position, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             SELECT {boardId}, k.Id, N'{bezeichnung}', '{farbe}', {position}, SYSDATETIMEOFFSET(), {benutzerId}, SYSDATETIMEOFFSET(), {benutzerId}
               FROM dbo.Klasse k
              WHERE k.Schluessel = N'{schluessel}';
        """;
}
