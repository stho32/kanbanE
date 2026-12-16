using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Boards.Spalten;
using KanbanE.BL.Personen;

namespace KanbanE.BL.Spaltenwechsel;

// Ein Spaltenwechsel, wie ihn der Leser sieht (ADR-0111): Von ist null beim Zugang, Spalten kommen mit heutigem Namen (auch entfernte), Aufgabe nur mit Kennung, wenn der Leser sie heute nicht sieht.
// Name ist null, wenn die Spalte nicht zum Board gehört (ein Datenfehler; ihr Name steht nie in der Antwort). Person ist, wer gehandelt hat; Ueber ist der Mensch, über dessen Key ein Agent
// handelte, und null, wenn niemand dazwischen stand. Nie Anmeldename, nie Benutzer-Id.
public sealed record Spaltenwechselzeile(long Nr, Aufgabenangabe Aufgabe, Wechselspalte? Von, Wechselspalte Nach, DateTimeOffset Zeitpunkt, DateTimeOffset GeschriebenAm, bool Nachgetragen,
    Historienperson Person, Historienperson? Ueber);

public sealed record Wechselspalte(int Id, string? Name, bool Entfernt)
{
    public static Wechselspalte Aus(int id, IReadOnlyDictionary<int, Boardspaltenname> namen)
    {
        if (namen.TryGetValue(id, out var spalte))
        {
            return new Wechselspalte(id, spalte.Name, spalte.Entfernt);
        }

        return new Wechselspalte(id, null, false);
    }
}
