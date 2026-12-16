using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Ereignisse.Nachtragen;
using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.Aufgaben.Sammeln;

// Schreibt die Zeilen einer Liste mengenweise in der Transaktion des Aufrufers (ADR-0122 Entscheidung 2, V2; A00182): Block 1 Aufgaben, Zuständige und Plätze,
// Block 2 der Verlauf (`aufgabe.angelegt` und Zugang), Block 3 Labels, Herkunft und die Zeilen der Felder; danach die Nummern aus einer Reservierung zuletzt.
// Je Block eine Anweisung je Scheibe zu höchstens 1000 Zeilen, nie je Zeile. Dieselben Zeilen in derselben Folge je Aufgabe wie der Einzelweg
// (Aufgabenanlegeschritt); die Gleichheit bewacht der Äquivalenztest. Nichts davon ist festgeschrieben, bevor der Aufrufer die Transaktion abschließt.
internal sealed class Listenschreiber(AufgabenRepository aufgaben, PlatzRepository plaetze, Aufgabenanlegeschritt anlegeschritt, NummernkreisRepository nummernkreise, Sammelhaken haken)
{
    // Das Ergebnis: je Zeile in Zeilenfolge die Nummer; die Zeile i trägt die i-te der Reservierung.
    public async Task<long> SchreibeAsync(SqlTransaktion tx, Anlageort ort, AngemeldeterBenutzer benutzer, Zeitangabe zeit, IReadOnlyList<Neueaufgabe> zeilen, CancellationToken ct)
    {
        var positionen = await plaetze.ReserviereObenAsync(tx, zeilen.Count, ct);
        await aufgaben.LegeAufgabenMengeAnAsync(tx, zeilen, benutzer.Id, zeit.GeschriebenAm, ct);
        await aufgaben.FuegeZustaendigeMengeEinAsync(tx, zeilen, ct);
        foreach (var scheibe in zeilen.Select((zeile, stelle) => (zeile.Id, positionen[stelle])).Chunk(Sammelgrenze.HoechstensZeilenJeAnweisung))
        {
            await plaetze.PlatziereMengeAsync(tx, ort, scheibe, ct);
        }

        await NachBlockAsync(1, ct);

        var anlagen = zeilen.Select(zeile => new Aufgabenanlage(zeile.Id, ort.BoardId, ort.SpalteId, benutzer.Id, benutzer.HandelndePersonId, zeile.Titel, zeile.PersonIds, zeit)).ToList();
        await anlegeschritt.SchreibeAnlageverlaufMengeAsync(tx, anlagen, ct);
        await NachBlockAsync(2, ct);

        await aufgaben.FuegeLabelsMengeEinAsync(tx, zeilen, ct);
        await aufgaben.FuegeHerkunftMengeEinAsync(tx, zeilen, ct);
        await anlegeschritt.SchreibeFeldverlaufMengeAsync(tx, benutzer, zeilen, zeit.GeschriebenAm, ct);
        await NachBlockAsync(3, ct);

        var erste = await nummernkreise.ReserviereAsync(tx, ort.KreisId, zeilen.Count, ct);
        if (haken.NachDerReservierung is { } nachDerReservierung)
        {
            await nachDerReservierung(ct);
        }

        await aufgaben.TrageNummernMengeEinAsync(tx, ort.KreisId, zeilen.Select((zeile, stelle) => (zeile.Id, erste + stelle)).ToList(), ct);
        return erste;
    }

    private async Task NachBlockAsync(int block, CancellationToken ct)
    {
        if (haken.NachSchreibblock is { } nachBlock)
        {
            await nachBlock(block, ct);
        }
    }
}
