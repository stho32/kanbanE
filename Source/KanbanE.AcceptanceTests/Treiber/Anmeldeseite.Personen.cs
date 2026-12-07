namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class Anmeldeseite
{
    internal Personenmaske Personen => new(_seite);

    internal Einrichtungsmaske Einrichten => new(_seite);
}
