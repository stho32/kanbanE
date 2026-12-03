namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    private Kuerzeldialog? _kuerzeldialog;

    internal Kuerzeldialog Kuerzel => _kuerzeldialog ??= new Kuerzeldialog(_seite);
}
