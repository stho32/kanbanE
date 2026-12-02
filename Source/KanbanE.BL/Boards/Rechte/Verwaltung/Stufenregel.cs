namespace KanbanE.BL.Boards.Rechte.Verwaltung;

public static class Stufenregel
{
    private const string Eingeladen = "eingeladen";
    private const string Bearbeiten = "bearbeiten";
    private const string Administrator = "administrator";

    public static Boardstufe? Lies(string? wort) => wort switch
    {
        Eingeladen => Boardstufe.Eingeladen,
        Bearbeiten => Boardstufe.Bearbeiten,
        Administrator => Boardstufe.Administrator,
        _ => null
    };

    public static string Wort(Boardstufe stufe) => stufe switch
    {
        Boardstufe.Eingeladen => Eingeladen,
        Boardstufe.Bearbeiten => Bearbeiten,
        Boardstufe.Administrator => Administrator,
        _ => throw new ArgumentOutOfRangeException(nameof(stufe), stufe, "Unbekannte Stufe.")
    };
}
