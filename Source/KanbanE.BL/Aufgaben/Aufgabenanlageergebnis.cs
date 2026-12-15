namespace KanbanE.BL.Aufgaben;

public abstract record Aufgabenanlageergebnis
{
    public sealed record AufgabeAngelegt(AngelegteAufgabe Aufgabe) : Aufgabenanlageergebnis;
    // Der Schlüssel trifft eine Karte des Boards: ihr gespeicherter Stand, nichts wurde geschrieben; NachWettlauf nennt den Verlierer eines gleichzeitigen Aufrufs.
    public sealed record SchluesselGetroffen(AngelegteAufgabe Aufgabe, bool NachWettlauf) : Aufgabenanlageergebnis;
    public sealed record TitelAbgelehnt : Aufgabenanlageergebnis;
    public sealed record ZustaendigeAbgelehnt : Aufgabenanlageergebnis;
    public sealed record SchluesselAbgelehnt : Aufgabenanlageergebnis;
    public sealed record OhneBoard : Aufgabenanlageergebnis;
    public sealed record OhneSichtbaresBoard : Aufgabenanlageergebnis;
    public sealed record OhneBearbeitungsrecht(int BoardId) : Aufgabenanlageergebnis;
    public sealed record OhneNachtragsrecht(int BoardId) : Aufgabenanlageergebnis;
    public sealed record ZeitpunktAbgewiesen(string Grund, int BoardId) : Aufgabenanlageergebnis;
    public sealed record UnzulaessigeSpalte(int BoardId) : Aufgabenanlageergebnis;
    public sealed record UnbekannteZustaendige(int BoardId, Kuerzelliste Kuerzel) : Aufgabenanlageergebnis;
    public sealed record FeldAbgelehnt(int? BoardId, string Code) : Aufgabenanlageergebnis;
    public sealed record StillgelegteZustaendige(int BoardId, Kuerzelliste Kuerzel) : Aufgabenanlageergebnis;
}
