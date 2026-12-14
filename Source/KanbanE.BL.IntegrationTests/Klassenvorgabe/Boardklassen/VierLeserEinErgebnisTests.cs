using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Boards;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Klassenvorgabe;
using static KanbanE.BL.IntegrationTests.Klassenvorgabe.KlassenRepositoryTests;

namespace KanbanE.BL.IntegrationTests.Klassenvorgabe.Boardklassen;

// B1254 (ADR-0082 „Durchsetzung (a)“, Pre-Mortem „fünfter Leser“): vier Leser — die Antwort des Boards, die Prüfung beim Ändern, die wählbaren Klassen und die Klasse der
// Aufgabe im Fenster — liefern für jedes Board dieselbe Menge von Schlüsseln. Abgetastet wird die ganze Menge (Zustand × Schlüssel × Lage der Aufgabe), nicht ein Beispiel.
[TestFixture]
public sealed class VierLeserEinErgebnisTests
{
    private static readonly IReadOnlyList<string> Schluessel = ["bug", "feature", "risiko", "geheim"];
    private static readonly Klasse Geheim = new("geheim", "Geheim", "purple");

    [Test]
    public async Task Wenn_alle_Zustaende_des_Boards_mit_Aufgaben_auf_einem_und_auf_zwei_Boards_abgetastet_werden_dann_nennen_alle_vier_Leser_dieselbe_Menge()
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        var versteckt = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Welt, "Personal");
        await welt.WaehleDirektAsync(versteckt.Id, Klassenquelle.Eigene, Geheim);
        var zustaende = new List<(string Name, Board Board, string[] Erwartet)>
        {
            ("ohne Wahl", await welt.BoardAsync("Ohne"), ["bug", "feature"]),
            ("eigene mit zwei", await welt.BoardAsync("Eigene"), ["risiko", "bug"]),
            ("eigene leer", await welt.BoardAsync("Leer"), []),
            ("keine", await welt.BoardAsync("Keine"), [])
        };
        await welt.WaehleDirektAsync(zustaende[1].Board.Id, Klassenquelle.Eigene, Klassenwelt.Risiko, Bug);
        await welt.WaehleDirektAsync(zustaende[2].Board.Id, Klassenquelle.Eigene);
        await welt.WaehleDirektAsync(zustaende[3].Board.Id, Klassenquelle.Keine);

        var abgetastet = 0;
        foreach (var (name, board, erwartet) in zustaende)
        {
            var antwort = await welt.Auskunft.WirksamFuerBoardAsync(board.Id, default);
            Assert.That(Menge(((Klasse[])[.. antwort]).Select(klasse => klasse.Schluessel)), Is.EqualTo(Menge(erwartet)), $"Board-Antwort: {name}");
            Assert.That(await GeprueftAsync(welt, board.Id), Is.EqualTo(Menge(erwartet)), $"Prüfung beim Ändern: {name}");
            foreach (var klasse in Schluessel)
            {
                foreach (var aufVerstecktemBoardAuch in new[] { false, true })
                {
                    var aufgabe = await LegeAufgabeAsync(welt, board, klasse, aufVerstecktemBoardAuch ? versteckt : null);
                    var felder = Aufgabenlesewelt.Gelesen(await new AufgabeLesen(welt.Verbindung, TimeProvider.System).AusfuehrenAsync(welt.Mi, aufgabe.ToString())).Felder;

                    Assert.That(Menge(((Klasse[])[.. felder.Waehlbar]).Select(k => k.Schluessel)), Is.EqualTo(Menge(erwartet)), $"wählbare Klassen: {name}, {klasse}, versteckt {aufVerstecktemBoardAuch}");
                    var hatFarbe = felder.Klasse is { Farbe: not null };
                    Assert.That(hatFarbe, Is.EqualTo(erwartet.Contains(klasse)), $"Klasse der Aufgabe mit Farbe genau dann, wenn wählbar: {name}, {klasse}, versteckt {aufVerstecktemBoardAuch}");
                    Assert.That(felder.Klasse?.Schluessel, Is.EqualTo(klasse), "der Schlüssel bleibt immer");
                    abgetastet++;
                }
            }
        }

        Assert.That(abgetastet, Is.EqualTo(32), "Positivkontrolle: vier Zustände × vier Schlüssel × zwei Lagen");
    }

    [Test]
    public async Task Wenn_die_Vorgabe_leer_ist_dann_sind_alle_vier_Leser_leer_und_die_Antwort_nennt_drei_verschiedene_Quellen()
    {
        await using var welt = await Klassenwelt.MitVorgabeAsync();
        var ohne = await welt.BoardAsync("Ohne");
        var leer = await welt.BoardAsync("Leer");
        var keine = await welt.BoardAsync("Keine");
        await welt.WaehleDirektAsync(leer.Id, Klassenquelle.Eigene);
        await welt.WaehleDirektAsync(keine.Id, Klassenquelle.Keine);

        var quellen = new List<Klassenquelle>();
        foreach (var board in new[] { ohne, leer, keine })
        {
            var antwort = await welt.Auskunft.WirksamFuerBoardAsync(board.Id, default);
            quellen.Add(antwort.Quelle);
            Assert.That(antwort.Anzahl, Is.Zero, $"Board-Antwort {board.Slug}");
            Assert.That(await GeprueftAsync(welt, board.Id), Is.Empty, $"Prüfung {board.Slug}");
            var aufgabe = await LegeAufgabeAsync(welt, board, "bug", null);
            var felder = Aufgabenlesewelt.Gelesen(await new AufgabeLesen(welt.Verbindung, TimeProvider.System).AusfuehrenAsync(welt.Mi, aufgabe.ToString())).Felder;
            Assert.That(felder.Waehlbar.Anzahl, Is.Zero, $"wählbare Klassen {board.Slug}");
            Assert.That(felder.Klasse, Is.EqualTo(new Aufgabenklasse("bug", null, null)), $"Klasse der Aufgabe {board.Slug}");
        }

        Assert.That(quellen, Is.EqualTo(new[] { Klassenquelle.Vorgabe, Klassenquelle.Eigene, Klassenquelle.Keine }), "drei Zustände, drei Quellen — auch bei leerer Vorgabe");
    }

    private static string Menge(IEnumerable<string> schluessel) => string.Join(",", schluessel.Order(StringComparer.Ordinal));

    private static async Task<string> GeprueftAsync(Klassenwelt welt, int boardId)
    {
        var bekannt = new List<string>();
        foreach (var schluessel in Schluessel)
        {
            var id = await new SqlZugriff().MitVerbindungAsync(welt.Verbindung, sql => sql.InTransaktionAsync(tx =>
                new KlassenwahlRepository().KlasseFuerBoardsAsync(tx, schluessel, [boardId], default), default));
            if (id is not null)
            {
                bekannt.Add(schluessel);
            }
        }

        return Menge(bekannt);
    }

    private long _position;

    private async Task<Guid> LegeAufgabeAsync(Klassenwelt welt, Board board, string klasse, Board? zweites)
    {
        var aufgabe = Guid.NewGuid();
        var position = Interlocked.Increment(ref _position) * 1024;
        await welt.Welt.PlatziereAsync(board, "Zu erledigen", position, aufgabe);
        if (zweites is not null)
        {
            await welt.Welt.PlatziereAsync(zweites, "Zu erledigen", position, aufgabe);
        }

        await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            IF NOT EXISTS (SELECT 1 FROM dbo.Klasse WHERE Schluessel = N'{klasse}')
                INSERT INTO dbo.Klasse (Schluessel) VALUES (N'{klasse}');

            UPDATE dbo.Aufgabe
               SET KlasseId = (SELECT Id FROM dbo.Klasse WHERE Schluessel = N'{klasse}')
             WHERE Id = '{aufgabe}';
            """);
        return aufgabe;
    }
}
