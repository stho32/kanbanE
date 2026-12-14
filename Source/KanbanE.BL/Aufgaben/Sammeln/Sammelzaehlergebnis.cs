namespace KanbanE.BL.Aufgaben.Sammeln;

public abstract record Sammelzaehlergebnis
{
    private Sammelzaehlergebnis() { }

    public sealed record Gezaehlt(int Anzahl) : Sammelzaehlergebnis;
    public sealed record ZuViele : Sammelzaehlergebnis;
    public sealed record Leer : Sammelzaehlergebnis;
    public sealed record Ungueltig : Sammelzaehlergebnis;
}
