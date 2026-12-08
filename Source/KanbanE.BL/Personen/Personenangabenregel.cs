namespace KanbanE.BL.Personen;

public static class Personenangabenregel
{
    private const string Mensch = "human";
    private const string Agent = "agent";

    internal static (Personenangaben? Angaben, string? Fehlercode) Pruefe(Personenrohangaben roh)
    {
        var kuerzelIstGueltig = Kuerzelregel.IstGueltig(roh.Kuerzel);
        if (!kuerzelIstGueltig)
        {
            return (null, "kuerzel.ungueltig");
        }

        var name = Personenname.GueltigerAnzeigename(roh.Name);
        if (name is null)
        {
            return (null, "name.ungueltig");
        }

        return roh.Art switch
        {
            Mensch => (new Personenangaben(roh.Kuerzel, name, Personenart.Mensch), null),
            Agent => (new Personenangaben(roh.Kuerzel, name, Personenart.Agent), null),
            _ => (null, "art.ungueltig")
        };
    }

    public static bool IstMensch(string art) => art == Mensch;

    public static string ArtAlsText(Personenart art) => art switch
    {
        Personenart.Mensch => Mensch,
        Personenart.Agent => Agent,
        _ => throw new ArgumentOutOfRangeException(nameof(art), art, "Unbekannte Personenart.")
    };
}
