namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    private Rechtemaske? _rechte;

    // Eine Maske je Seite: sie zählt die Schreibanfragen über die ganze Sitzung.
    internal Rechtemaske Rechte
    {
        get
        {
            if (_rechte is null)
            {
                _rechte = new Rechtemaske(_seite);
            }

            return _rechte;
        }
    }
}
