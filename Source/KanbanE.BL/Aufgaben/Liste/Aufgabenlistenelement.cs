using KanbanE.BL.Boards.Ansicht;
using KanbanE.BL.Boards.Platzierung;

namespace KanbanE.BL.Aufgaben.Liste;

// Ein Element der Liste: dieselbe Karte wie in der Boardsicht plus die Boards, die der Aufrufer sieht. Eine verwaiste Aufgabe (nur für den Superadmin) hat keines.
// Der Eingang gehört nicht dazu: er steht nur im Cursor.
public sealed record Aufgabenlistenelement(Karte Karte, IReadOnlyList<Aufgabenboard> Boards);
