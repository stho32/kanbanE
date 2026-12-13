using System.Text.Json;

namespace KanbanE.BL.Boards.Fever;

// Die Woche: 5 (Arbeitstage) oder 7 (Kalendertage) als ganze JSON-Zahl. Das Feld heißt „wochentage“, damit die Auflösung „woche“ nicht gemeint ist.
public static class Feverwochentage
{
    public static readonly IReadOnlyList<int> Erlaubt = [5, 7];

    // null heißt: keine zulässige Woche.
    public static int? Pruefe(JsonElement wert) => FeverGanzzahl.PruefeAusListe(wert, Erlaubt);
}
