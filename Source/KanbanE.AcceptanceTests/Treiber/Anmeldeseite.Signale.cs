namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    private Signalabschnitt? _signale;

    public Signalabschnitt Aufgabensignale => _signale ??= new Signalabschnitt(_seite);
}
