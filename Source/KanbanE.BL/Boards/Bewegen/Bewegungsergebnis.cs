namespace KanbanE.BL.Boards.Bewegen;

public abstract record Bewegungsergebnis
{
    public sealed record Bewegt(int BoardId, Guid Aufgabe, Spalte Von, Spalte Nach, bool HatSichBewegt, bool Nachgetragen = false) : Bewegungsergebnis;
    public sealed record UngueltigeForm(string Grund, int? BoardId) : Bewegungsergebnis;
    public sealed record ZugOhneSichtbaresBoard : Bewegungsergebnis;
    public sealed record ZugOhneBearbeitungsrecht(int BoardId, Guid Aufgabe) : Bewegungsergebnis;
    public sealed record ZugOhneNachtragsrecht(int BoardId, Guid Aufgabe) : Bewegungsergebnis;
    public sealed record ZugMitAbgewiesenemZeitpunkt(string Grund, int BoardId, Guid Aufgabe) : Bewegungsergebnis;
    public sealed record ZugVorDemVerlauf(int BoardId, Guid Aufgabe) : Bewegungsergebnis;
    public sealed record ZugInUnzulaessigeSpalte(int BoardId, Guid Aufgabe) : Bewegungsergebnis;
    public sealed record AufgabeNichtGefunden(int BoardId, Guid Aufgabe) : Bewegungsergebnis;

    public sealed record Spalte(int Id, string Name);
}
