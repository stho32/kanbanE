using System.Text.Json;
using KanbanE.BL.Aufgaben;
using KanbanE.BL.Boards.Bewegen;
using KanbanE.BL.Boards.Spalten;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards.Spalten;

// R00117 F0080, Wettlauf: Entfernen gegen das Anlegen einer Karte und das Bewegen in dieselbe Spalte, je in beiden Haken-Reihenfolgen, je 50 Läufe.
// Matrix I0075 D1/D2 (Anlegen), D4 (Bewegen), D9 (Nachrücken ohne Verklemmung); der Mutant „XLOCK → UPDLOCK“ macht D1 und D2 rot (siehe Bericht).
[TestFixture]
public sealed class SpalteEntfernenWettlaufTests
{
    private const int Laeufe = 50;

    [Test]
    public async Task Wenn_das_Anlegen_zuerst_die_Spalte_gelesen_hat_dann_wartet_das_Entfernen_zaehlt_den_Platz_und_wird_409_je_50_Laeufe()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        await Wettlaufprobe.InstalliereAsync(welt.Verbindung);
        for (var lauf = 0; lauf < Laeufe; lauf++)
        {
            var spalte = ((Spaltenergebnis.Angelegt)await welt.LegeAnAsync($"Blockiert {lauf}")).SpalteId;

            var ergebnis = await Wettlaufprobe.SchreiberZuerstAsync(welt.Verbindung, spalte, Guid.NewGuid(), (s, kennung, haken) => LegeKarteAnAsync(welt, s, kennung, haken),
                (s, haken) => EntferneAsync(welt, s, haken));

            Assert.That(ergebnis.Entfernen, Is.EqualTo(new Spaltenergebnis.NichtLeer(welt.Board.Id, 1)), $"Lauf {lauf}");
            Assert.That(ergebnis.KarteAngenommen, Is.True, $"Lauf {lauf}");
            Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Platz WHERE SpalteId = {spalte};"), Is.EqualTo(1), $"Lauf {lauf}");
            Assert.That(await Wettlaufprobe.PlaetzeAufEntferntenSpaltenAsync(welt.Verbindung), Is.Zero, $"Lauf {lauf}");
            await Datenbank.FuehreAusAsync(welt.Verbindung, $"DELETE FROM dbo.Platz WHERE SpalteId = {spalte};");
            Assert.That(await welt.EntferneAsync(spalte), Is.TypeOf<Spaltenergebnis.Entfernt>(), "aufgeräumt, damit die Obergrenze nicht trifft");
        }
    }

    [Test]
    public async Task Wenn_das_Entfernen_zuerst_gezaehlt_hat_dann_wartet_das_Anlegen_und_wird_abgewiesen_je_50_Laeufe()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        await Wettlaufprobe.InstalliereAsync(welt.Verbindung);
        for (var lauf = 0; lauf < Laeufe; lauf++)
        {
            var spalte = ((Spaltenergebnis.Angelegt)await welt.LegeAnAsync($"Blockiert {lauf}")).SpalteId;

            var ergebnis = await Wettlaufprobe.EntfernenZuerstAsync(welt.Verbindung, spalte, Guid.NewGuid(), (s, kennung, haken) => LegeKarteAnAsync(welt, s, kennung, haken),
                (s, haken) => EntferneAsync(welt, s, haken));

            Assert.That(ergebnis.Entfernen, Is.EqualTo(new Spaltenergebnis.Entfernt(welt.Board.Id, spalte)), $"Lauf {lauf}");
            Assert.That(ergebnis.KarteAngenommen, Is.False, $"Lauf {lauf}");
            Assert.That(await Wettlaufprobe.PlaetzeAufEntferntenSpaltenAsync(welt.Verbindung), Is.Zero, $"Lauf {lauf}");
        }
    }

    [Test]
    public async Task Wenn_das_Bewegen_und_das_Entfernen_zusammentreffen_dann_wird_genau_eine_Handlung_abgewiesen_in_beiden_Reihenfolgen_je_50_Laeufe()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        await Wettlaufprobe.InstalliereAsync(welt.Verbindung);
        for (var lauf = 0; lauf < Laeufe; lauf++)
        {
            var zuerstSchreiber = lauf % 2 == 0;
            var spalte = ((Spaltenergebnis.Angelegt)await welt.LegeAnAsync($"Blockiert {lauf}")).SpalteId;
            var kennung = Guid.NewGuid();
            await welt.PlatziereAsync(await welt.IdAsync("Zu erledigen"), 1024 + lauf, kennung);
            Func<int, Guid, Func<Task>, Task<bool>> bewege = (s, karte, haken) => BewegeAsync(welt, s, karte, haken);
            Func<int, Func<CancellationToken, Task>?, Task<Spaltenergebnis>> entferne = (s, haken) => EntferneAsync(welt, s, haken);

            Wettlaufprobe.Lauf ergebnis;
            if (zuerstSchreiber)
            {
                ergebnis = await Wettlaufprobe.SchreiberZuerstAsync(welt.Verbindung, spalte, kennung, bewege, entferne);
            }
            else
            {
                ergebnis = await Wettlaufprobe.EntfernenZuerstAsync(welt.Verbindung, spalte, kennung, bewege, entferne);
            }

            var genauEineAbgewiesen = ergebnis.KarteAngenommen != (ergebnis.Entfernen is Spaltenergebnis.Entfernt);
            Assert.That(genauEineAbgewiesen, Is.True, $"Lauf {lauf}: genau eine der beiden Handlungen wird abgewiesen ({ergebnis})");
            Assert.That(await Wettlaufprobe.PlaetzeAufEntferntenSpaltenAsync(welt.Verbindung), Is.Zero, $"Lauf {lauf}");
        }
    }

    [Test]
    public async Task Wenn_das_Entfernen_die_folgenden_Spalten_nachruecken_laesst_und_dort_eine_Karte_liegt_dann_gibt_es_keine_Verklemmung_je_50_Laeufe()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        await Wettlaufprobe.InstalliereAsync(welt.Verbindung);
        var spaeter = await welt.IdAsync("Erledigt");
        for (var lauf = 0; lauf < Laeufe; lauf++)
        {
            var spalte = ((Spaltenergebnis.Angelegt)await welt.LegeAnAsync($"Blockiert {lauf}", 1)).SpalteId;

            var ergebnis = await Wettlaufprobe.SchreiberZuerstAsync(welt.Verbindung, spaeter, Guid.NewGuid(), (s, kennung, haken) => LegeKarteAnAsync(welt, s, kennung, haken),
                (_, haken) => EntferneAsync(welt, spalte, haken));

            Assert.That(ergebnis.Entfernen, Is.EqualTo(new Spaltenergebnis.Entfernt(welt.Board.Id, spalte)), $"Lauf {lauf}");
            Assert.That(ergebnis.KarteAngenommen, Is.True, $"Lauf {lauf}");
            Assert.That(await welt.FolgeAsync(), Is.EqualTo("Zu erledigen|In Arbeit|Erledigt"), $"Lauf {lauf}");
            Assert.That(await welt.PositionenAsync(), Is.EqualTo("1,2,3"), $"Lauf {lauf}");
        }
    }

    // Die Zählung nimmt READCOMMITTEDLOCK (wie die Lesungen des Bewegens, ADR-0031): unter READ_COMMITTED_SNAPSHOT sähe sie einen noch nicht abgeschlossenen
    // Platz nicht. Der Schreiber hier legt den Platz ohne Lesesperre auf der Spalte an, so dass nur die Zählung ihn bemerken kann.
    [Test]
    public async Task Wenn_ein_Platz_in_der_Spalte_noch_nicht_abgeschlossen_ist_dann_wartet_die_Zaehlung_darauf_und_das_Entfernen_ist_409()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var spalte = ((Spaltenergebnis.Angelegt)await welt.LegeAnAsync("Blockiert")).SpalteId;
        var kennung = Guid.NewGuid();
        await using var verbindung = new Microsoft.Data.SqlClient.SqlConnection(welt.Verbindung);
        await verbindung.OpenAsync();
        await using var offen = (Microsoft.Data.SqlClient.SqlTransaction)await verbindung.BeginTransactionAsync();
        await using (var befehl = verbindung.CreateCommand())
        {
            befehl.Transaction = offen;
            befehl.CommandText = $"""
                INSERT INTO dbo.Aufgabe (Id, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                     VALUES ('{kennung}', N'Offen', SYSDATETIMEOFFSET(), {welt.Welt.Mi.Id}, SYSDATETIMEOFFSET(), {welt.Welt.Mi.Id});

                INSERT INTO dbo.Platz (BoardId, SpalteId, Position, AufgabeId)
                     VALUES ({welt.Board.Id}, {spalte}, 1024, '{kennung}');
                """;
            await befehl.ExecuteNonQueryAsync();
        }

        var entfernen = Task.Run(() => EntferneAsync(welt, spalte, null));
        Assert.That(await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, entfernen), Is.True, "die Zählung wartet auf den offenen Platz");
        await offen.CommitAsync();

        Assert.That(await entfernen.WaitAsync(TimeSpan.FromSeconds(10)), Is.EqualTo(new Spaltenergebnis.NichtLeer(welt.Board.Id, 1)));
        Assert.That(await Wettlaufprobe.PlaetzeAufEntferntenSpaltenAsync(welt.Verbindung), Is.Zero);
    }

    private static async Task<bool> LegeKarteAnAsync(Spaltenwelt welt, int spalte, Guid kennung, Func<Task> haken)
    {
        _ = haken;
        var anlegen = new AufgabeAnlegen(welt.Verbindung, welt.Welt.Uhr, new LeererEreignisverteiler(), () => kennung);
        var ergebnis = await anlegen.AusfuehrenAsync(welt.Welt.Mi, new Aufgabenanfrage($"Karte {kennung}", "entwicklung", null, spalte));
        if (ergebnis is Aufgabenanlageergebnis.AufgabeAngelegt)
        {
            return true;
        }

        Assert.That(ergebnis, Is.TypeOf<Aufgabenanlageergebnis.UnzulaessigeSpalte>(), "ein Anlegen in eine entfernte Spalte ist abgewiesen, sonst nichts");
        return false;
    }

    private static async Task<bool> BewegeAsync(Spaltenwelt welt, int spalte, Guid karte, Func<Task> haken)
    {
        var interactor = new KarteBewegen(welt.Verbindung, welt.Welt.Uhr, new LeererEreignisverteiler());
        var schritte = new Bewegungsschritte(_ => haken(), _ => Task.CompletedTask);
        var roh = JsonSerializer.SerializeToElement(new { aufgabe = karte, spalte, index = 0 });
        var ergebnis = await interactor.AusfuehrenAsync(welt.Welt.Mi, "entwicklung", roh, schritte);
        if (ergebnis is Bewegungsergebnis.Bewegt)
        {
            return true;
        }

        Assert.That(ergebnis, Is.TypeOf<Bewegungsergebnis.ZugInUnzulaessigeSpalte>(), "ein Zug in eine entfernte Spalte ist abgewiesen, sonst nichts");
        return false;
    }

    private static async Task<Spaltenergebnis> EntferneAsync(Spaltenwelt welt, int spalte, Func<CancellationToken, Task>? nachZaehlung)
    {
        var entfernen = new SpalteEntfernen(welt.Zugang, welt.Welt.Uhr, welt.Verteiler, Spaltenverweise.Bestand, null, nachZaehlung);
        return await entfernen.AusfuehrenAsync(welt.Welt.Mi, await welt.ErlaubtAsync(welt.Welt.Mi), spalte, default);
    }
}
