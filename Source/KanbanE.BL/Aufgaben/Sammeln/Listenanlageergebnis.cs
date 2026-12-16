using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.Aufgaben.Sammeln;

// Das Ergebnis des Anlegens einer Liste (A00182, ADR-0122). Fehler des ganzen Aufrufs tragen keinen Index, Fehler einer Zeile den gesendeten (0-basiert).
public abstract record Listenanlageergebnis
{
    private Listenanlageergebnis() { }

    public sealed record Angelegt(string Board, int SpalteId, string Spaltenname, IReadOnlyList<Angelegtezeile> Zeilen) : Listenanlageergebnis;
    public sealed record AnfrageUngueltig : Listenanlageergebnis;
    public sealed record ZuViele : Listenanlageergebnis;
    public sealed record Leer : Listenanlageergebnis;
    public sealed record OhneBoard : Listenanlageergebnis;
    public sealed record OhneSichtbaresBoard : Listenanlageergebnis;
    public sealed record OhneBearbeitungsrecht(int BoardId) : Listenanlageergebnis;
    // Ein Fehler des Kopfes (`spalte.ungueltig`, `zustaendige.ungueltig`): ohne Index.
    public sealed record KopfAbgelehnt(int BoardId, string Code) : Listenanlageergebnis;
    public sealed record EintragAbgelehnt(int BoardId, int Eintrag, string Code) : Listenanlageergebnis;
    // Die Datenbank hat den Aufruf zweimal als Opfer einer Verklemmung (1205) abgebrochen: nichts geschrieben, der Client darf es wiederholen.
    public sealed record Konflikt : Listenanlageergebnis;
}

// Eine angelegte Zeile in Zeilenfolge: Kennung, Nummer (Art, Kreis, Zahl) und der gespeicherte Titel.
public sealed record Angelegtezeile(Guid Id, Aufgabennummer Nummer, string Titel);
