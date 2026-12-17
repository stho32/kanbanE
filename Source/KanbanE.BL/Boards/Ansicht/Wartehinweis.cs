using System.Collections.ObjectModel;

namespace KanbanE.BL.Boards.Ansicht;

// „wartet auf“ an einer Karte (ADR-0120 Entscheidung 5, R00166): die Zahl der offenen Vorgänger, die der Leser sehen darf, und höchstens drei ihrer Nummern aufsteigend — nie ein Titel,
// nie etwas Unsichtbares.
public sealed record Wartehinweis(int Anzahl, ReadOnlyCollection<long> Erste)
{
    public const int HoechstensNummern = 3;
}
