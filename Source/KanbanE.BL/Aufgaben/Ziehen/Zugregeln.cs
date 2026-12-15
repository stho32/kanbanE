using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Aufgaben.Ziehen;

// Die Stelle `Zusatzregeln(agent)` aus A00055 und A00166: heute leer. I0045 (403, Entnahme aus einer Menschen-Spalte) und I0044 (409, WIP-Grenze der Zielspalte) setzen hier an,
// vor der Auswahl, damit kein Schloss entsteht, das sie zurücknehmen müssten (ADR-0110 Festlegung 2).
internal interface IZugregeln
{
    Task<Zugabweisung?> PruefeAsync(SqlTransaktion tx, Zugpruefung pruefung, CancellationToken ct);
}

internal sealed record Zugpruefung(AngemeldeterBenutzer Benutzer, int BoardId, Spaltenort Von, Spaltenort Nach);

internal sealed record Zugabweisung(int Status, string Code);

internal sealed class KeineZugregeln : IZugregeln
{
    public Task<Zugabweisung?> PruefeAsync(SqlTransaktion tx, Zugpruefung pruefung, CancellationToken ct) => Task.FromResult<Zugabweisung?>(null);
}
