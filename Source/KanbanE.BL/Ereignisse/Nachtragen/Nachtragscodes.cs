namespace KanbanE.BL.Ereignisse.Nachtragen;

// Die Abweisungsgründe des Nachtragens (ADR-0074): ein Ort, damit Leser, Interactors und Endpunkte dieselben Wörter tragen.
public static class Nachtragscodes
{
    public const string Ungueltig = "zeitpunkt.ungueltig";
    public const string RechtFehlt = "zeitpunkt.recht-fehlt";
    public const string Zukunft = "zeitpunkt.zukunft";
    public const string ZuFrueh = "zeitpunkt.zu-frueh";
    public const string VorVerlauf = "zeitpunkt.vor-verlauf";
}
