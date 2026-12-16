namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    private Verlaufsansicht? _verlauf;

    // Ein Treiber je Seite: er zählt die Lesungen des Weges von der ersten Anforderung an.
    public Verlaufsansicht Verlauf => _verlauf ??= new(_seite);
}
