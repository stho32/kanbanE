namespace KanbanE.BL.Aufgaben.Sammeln;

// Das Ergebnis eines Sammelaufrufs (A00153). Fehler des ganzen Aufrufs tragen keinen Index, Fehler eines Eintrags den gesendeten (0-basiert).
public abstract record Sammelaenderungsergebnis
{
    private Sammelaenderungsergebnis() { }

    public sealed record Geaendert(IReadOnlyList<Sammelzeile> Zeilen) : Sammelaenderungsergebnis;
    public sealed record Unveraendert(IReadOnlyList<Sammelzeile> Zeilen) : Sammelaenderungsergebnis;
    public sealed record AnfrageUngueltig : Sammelaenderungsergebnis;
    public sealed record ZuViele : Sammelaenderungsergebnis;
    public sealed record Leer : Sammelaenderungsergebnis;
    public sealed record Doppelt(int Eintrag) : Sammelaenderungsergebnis;
    public sealed record EintragUngueltig(int Eintrag, string Code) : Sammelaenderungsergebnis;
    public sealed record EintragNichtGefunden(int Eintrag) : Sammelaenderungsergebnis;
    public sealed record EintragOhneRecht(int Eintrag) : Sammelaenderungsergebnis;
    public sealed record EintragVeraltet(int Eintrag) : Sammelaenderungsergebnis;
    public sealed record KlasseUnbekannt(int Eintrag) : Sammelaenderungsergebnis;
    // Die Datenbank hat den Aufruf zweimal als Opfer einer Verklemmung (1205) abgebrochen: nichts geschrieben, der Client darf es wiederholen.
    public sealed record Konflikt : Sammelaenderungsergebnis;
}

// Je Eintrag in Anfragereihenfolge: die Aufgabe (in der Schreibweise der Kennung), ihr Stand nach dem Aufruf und ob er sich änderte.
public sealed record Sammelzeile(Guid Aufgabe, int Version, bool Geaendert);
