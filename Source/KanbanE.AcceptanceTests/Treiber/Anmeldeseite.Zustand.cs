namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    private Zustandsdialog? _zustandsdialog;

    internal Zustandsdialog Zustand => _zustandsdialog ??= new Zustandsdialog(_seite);
}
