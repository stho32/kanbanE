using KanbanE.BL.Aufgaben;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Ansicht;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Boards;

// I0184 / R00023 US-1: Die Board-Sicht wartet nicht auf ein offenes Anlegen und verklemmt sich nicht mit ihm.
// W1 hängt nach dem Platz und vor der Nummer im Haken (OffenesAnlegen), W2 beginnt später und wird vor W1 fertig.
[TestFixture]
public sealed class BoardLesenNebenAnlegenTests
{
    private static readonly Guid W1 = Guid.Parse("a1a1a1a1-0000-4000-8000-000000000001");
    private static readonly Guid W2 = Guid.Parse("b2b2b2b2-0000-4000-8000-000000000002");
    private static readonly TimeSpan Frist = TimeSpan.FromSeconds(5);

    [Test]
    public async Task Wenn_ein_Anlegen_offen_und_ein_spaeteres_fertig_ist_dann_antwortet_das_Board_ohne_zu_warten_und_ohne_Verklemmung()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var inArbeit = Boardwelt.Spalte(board, "In Arbeit").Id;
        Assert.That(Nummer(await Anlegen(welt, Guid.NewGuid()).AusfuehrenAsync(welt.Mi, Anfrage("Erste", null))), Is.EqualTo(1));
        await OffenesAnlegen.InstalliereAsync(welt.Verbindung);
        await OffenesAnlegen.MerkeVorAsync(welt.Verbindung, W1);
        Task<Aufgabenanlageergebnis>? a = null;
        Task<Boardleseergebnis>? leser = null;
        try
        {
            a = Anlegen(welt, W1).AusfuehrenAsync(welt.Mi, Anfrage("A", inArbeit));
            await OffenesAnlegen.WarteBisAmHakenAsync(welt.Verbindung, W1, a);
            var b = Anlegen(welt, W2).AusfuehrenAsync(welt.Mi, Anfrage("B", inArbeit));
            Assert.That(Nummer(await b), Is.EqualTo(2), "B ist als zweites abgeschlossen, obwohl A früher begann");

            leser = new BoardAnsehen(welt.Verbindung).AusfuehrenAsync(welt.Mi, "entwicklung", new(null, false));
            var fertig = await Task.WhenAny(leser, Task.Delay(Frist)) == leser;
            if (!fertig)
            {
                await OffenesAnlegen.GibFreiAsync(welt.Verbindung);
                var nachFreigabe = await Task.WhenAny(leser, Task.Delay(Frist)) == leser ? await Ausgang(leser) : "noch immer offen";
                Assert.Fail($"Das Board war nach {Frist.TotalSeconds} s nicht fertig (wartet auf das offene Anlegen A); nach der Freigabe: {nachFreigabe}");
            }

            var vorFreigabe = (await leser) as Boardleseergebnis.Gefunden;
            Assert.That(vorFreigabe, Is.Not.Null);
            Assert.That(Beschreibe(vorFreigabe!.Sicht), Is.EqualTo(new[] { "Zu erledigen: #1 Erste", "In Arbeit: #2 B", "Erledigt:" }),
                "das Board zeigt #1 und #2, ohne A");

            await OffenesAnlegen.GibFreiAsync(welt.Verbindung);
            Assert.That(Nummer(await a), Is.EqualTo(3), "nach dem Abschluss trägt A die Nummer 3");
            var danach = (Boardleseergebnis.Gefunden)await new BoardAnsehen(welt.Verbindung).AusfuehrenAsync(welt.Mi, "entwicklung", new(null, false));
            Assert.That(Beschreibe(danach.Sicht), Is.EqualTo(new[] { "Zu erledigen: #1 Erste", "In Arbeit: #2 B, #3 A", "Erledigt:" }),
                "der Platz folgt dem Beginn des Anlegens, die Nummer dem Abschluss: B oben, A darunter");
        }
        finally
        {
            await OffenesAnlegen.GibFreiAsync(welt.Verbindung);
            await LasseAusklingenAsync(a, leser);
        }
    }

    private static AufgabeAnlegen Anlegen(Boardwelt welt, Guid kennung) =>
        new(welt.Verbindung, welt.Uhr, new AufzeichnenderVerteiler(welt.Verbindung), () => kennung);

    private static Aufgabenanfrage Anfrage(string titel, int? spalte) => new(titel, "entwicklung", ["mi"], spalte);

    private static long Nummer(Aufgabenanlageergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.TypeOf<Aufgabenanlageergebnis.AufgabeAngelegt>());
        return ((Aufgabenanlageergebnis.AufgabeAngelegt)ergebnis).Aufgabe.Nummer;
    }

    private static async Task<string> Ausgang(Task<Boardleseergebnis> leser)
    {
        try
        {
            await leser;
            return "gelesen";
        }
        catch (SqlException fehler)
        {
            return $"SqlException {fehler.Number}";
        }
    }

    private static async Task LasseAusklingenAsync(params Task?[] aufgaben)
    {
        foreach (var aufgabe in aufgaben)
        {
            if (aufgabe is null)
            {
                continue;
            }

            await Task.WhenAny(aufgabe, Task.Delay(Frist));
            _ = aufgabe.Exception;
        }
    }

    private static string[] Beschreibe(Boardsicht sicht)
    {
        var zeilen = new List<string>();
        foreach (var spalte in sicht.Spalten)
        {
            var karten = new List<string>();
            foreach (var karte in spalte.Seite.Karten)
            {
                karten.Add($"#{karte.Nummer?.Nummer} {karte.Titel}");
            }

            zeilen.Add($"{spalte.Name}: {string.Join(", ", karten)}".TrimEnd());
        }

        return [.. zeilen];
    }
}
