namespace KanbanE.BL.Benutzer.Anlegen;

public sealed record Anlegeergebnis(Anlegeausgang Ausgang, Benutzerangaben? Angaben, string? Fehlercode)
{
    public static readonly Anlegeergebnis KeinRecht = new(Anlegeausgang.KeinRecht, null, "recht.fehlt");
    public static readonly Anlegeergebnis KuerzelVergeben = new(Anlegeausgang.KuerzelVergeben, null, "benutzer.kuerzel-vergeben");
    public static readonly Anlegeergebnis AnmeldenameVergeben = new(Anlegeausgang.AnmeldenameVergeben, null, "benutzer.anmeldename-vergeben");

    public static Anlegeergebnis Ungueltig(string fehlercode)
    {
        return new Anlegeergebnis(Anlegeausgang.Ungueltig, null, fehlercode);
    }

    public static Anlegeergebnis ErfolgMit(Benutzerangaben angaben)
    {
        return new Anlegeergebnis(Anlegeausgang.BenutzerAngelegt, angaben, null);
    }
}
