using System.Collections.ObjectModel;

namespace KanbanE.BL.Aufgaben.Lesen;

// Die drei Sichten der Kanten einer Aufgabe für den Leser (A00179): nur sichtbare Gegenstücke, geordnet nach Nummernkreis und Nummer; nirgends eine Zahl oder ein Hinweis auf Unsichtbares.
public sealed record Abhaengigkeitenbild(ReadOnlyCollection<Abhaengigkeitseintrag> Braucht, ReadOnlyCollection<Abhaengigkeitseintrag> GebrauchtVon, ReadOnlyCollection<Abhaengigkeitseintrag> Verwandt)
{
    public static readonly Abhaengigkeitenbild Keine = new(ReadOnlyCollection<Abhaengigkeitseintrag>.Empty, ReadOnlyCollection<Abhaengigkeitseintrag>.Empty, ReadOnlyCollection<Abhaengigkeitseintrag>.Empty);
}
