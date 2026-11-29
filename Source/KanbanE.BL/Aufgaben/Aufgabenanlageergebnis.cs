namespace KanbanE.BL.Aufgaben;

public abstract record Aufgabenanlageergebnis
{
    public sealed record AufgabeAngelegt(AngelegteAufgabe Aufgabe) : Aufgabenanlageergebnis;
    public sealed record TitelAbgelehnt : Aufgabenanlageergebnis;
    public sealed record ZustaendigeAbgelehnt : Aufgabenanlageergebnis;
    public sealed record OhneBoard : Aufgabenanlageergebnis;
    public sealed record OhneSichtbaresBoard : Aufgabenanlageergebnis;
    public sealed record OhneBearbeitungsrecht : Aufgabenanlageergebnis;
    public sealed record UnzulaessigeSpalte : Aufgabenanlageergebnis;
    public sealed record UnbekannteZustaendige(Kuerzelliste Kuerzel) : Aufgabenanlageergebnis;
}
