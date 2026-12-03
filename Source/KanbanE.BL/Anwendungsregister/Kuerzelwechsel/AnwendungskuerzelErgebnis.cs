namespace KanbanE.BL.Anwendungsregister.Kuerzelwechsel;

public abstract record AnwendungskuerzelErgebnis
{
    private AnwendungskuerzelErgebnis() { }

    public sealed record Gezaehlt(Anwendungskuerzelfolgen Folgen) : AnwendungskuerzelErgebnis;
    public sealed record Gewechselt(Anwendung Anwendung, int AnwendungId) : AnwendungskuerzelErgebnis;
    public sealed record Abgewiesen(string Fehler) : AnwendungskuerzelErgebnis;
}
