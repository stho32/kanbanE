namespace KanbanE.BL.Signale;

public sealed record Signal(string Schluessel, string Bezeichnung, string Farbe, bool Eingebaut = false);

public enum SignalAusgang
{
    Erfolg,
    Unbekannt,
    SchluesselVergeben,
    BezeichnungVergeben,
    ZuViele
}
