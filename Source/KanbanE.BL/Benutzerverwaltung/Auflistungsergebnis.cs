namespace KanbanE.BL.Benutzerverwaltung;

public abstract record Auflistungsergebnis
{
    public sealed record Aufgelistet(Benutzerliste Liste, Benutzerlistenform Form) : Auflistungsergebnis;
    public sealed record OhneVerwaltungsrecht : Auflistungsergebnis;
    public sealed record FormUngueltig(Benutzerlistenformgrund Grund) : Auflistungsergebnis;
}
