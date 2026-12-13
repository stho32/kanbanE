using System.Text.Json;
using KanbanE.BL.Abfragen;

namespace KanbanE.BL.Boards.Fever;

// Das Perzentil: genau 50, 70, 85 oder 95 als ganze JSON-Zahl. Die Liste steht hier einmal; die Oberfläche trägt ihre eigene Liste, beide werden gegengeprobt.
public static class Feverperzentil
{
    public static readonly IReadOnlyList<int> Erlaubt = [50, 70, 85, 95];

    // null heißt: kein zulässiges Perzentil.
    public static int? Pruefe(JsonElement wert) => FeverGanzzahl.PruefeAusListe(wert, Erlaubt);
}
