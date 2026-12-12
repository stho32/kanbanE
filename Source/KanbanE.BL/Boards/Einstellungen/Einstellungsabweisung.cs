namespace KanbanE.BL.Boards.Einstellungen;

// Was unter der Sperre der Boardzeile gegen eine Handlung spricht, bevor sie beginnt; jedes Topic bildet es auf sein Ergebnis ab.
public abstract record Einstellungsabweisung
{
    private Einstellungsabweisung() { }

    public sealed record SitzungErforderlich : Einstellungsabweisung;
    public sealed record BoardUnbekannt : Einstellungsabweisung;
    public sealed record KeinRecht(int BoardId) : Einstellungsabweisung;
}
