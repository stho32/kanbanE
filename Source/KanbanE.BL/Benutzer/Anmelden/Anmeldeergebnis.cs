namespace KanbanE.BL.Benutzer.Anmelden;

public sealed record Anmeldeergebnis(NeueSitzung? Sitzung, string Anmeldename)
{
    public static readonly Anmeldeergebnis Fehlgeschlagen = new(null, "");

    public bool IstAngemeldet => Sitzung is not null;
}
