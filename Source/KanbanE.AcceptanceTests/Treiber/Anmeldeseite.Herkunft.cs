namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    private Herkunftsabschnitt? _herkunft;

    public Herkunftsabschnitt Herkunft => _herkunft ??= new Herkunftsabschnitt(_seite);

    public Task SetzeBreiteAsync(int breite) => _seite.SetViewportSizeAsync(breite, 800);

    public Task LadeNeuAsync() => _seite.ReloadAsync();
}
