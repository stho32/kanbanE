namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    private Zustaendigenabschnitt? _zustaendige;

    public Zustaendigenabschnitt Aufgabenzustaendige => _zustaendige ??= new Zustaendigenabschnitt(_seite);
}
