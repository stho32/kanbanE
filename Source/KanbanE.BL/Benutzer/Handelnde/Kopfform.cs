namespace KanbanE.BL.Benutzer.Handelnde;

internal sealed record Kopfform(Kopfart Art, string? Kuerzel)
{
    public static readonly Kopfform KeinKopf = new(Kopfart.KeinKopf, null);
    public static readonly Kopfform Ungueltig = new(Kopfart.Ungueltig, null);

    public static Kopfform VonKuerzel(string kuerzel) => new(Kopfart.Kuerzel, kuerzel);
}
