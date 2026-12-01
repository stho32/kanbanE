namespace KanbanE.BL.Signale;

public sealed record Signal(string Schluessel, string Bezeichnung, string Farbe, bool Eingebaut = false);

internal enum SignalAusgang
{
    Erfolg,
    Unbekannt,
    SchluesselVergeben,
    BezeichnungVergeben,
    ZuViele
}
