using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    internal IPage Seite => _seite;

    internal string Basisadresse => _adresse;
}
