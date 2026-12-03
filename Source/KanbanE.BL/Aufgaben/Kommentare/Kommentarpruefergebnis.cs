namespace KanbanE.BL.Aufgaben.Kommentare;

public abstract record Kommentarpruefergebnis
{
    private Kommentarpruefergebnis() { }

    public sealed record KommentarGueltig(Kommentartext Kommentar) : Kommentarpruefergebnis;

    public sealed record KommentarUngueltig(Kommentargrund Grund) : Kommentarpruefergebnis;
}
