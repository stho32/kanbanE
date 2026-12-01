namespace KanbanE.BL.Benutzer.Notweg;

public sealed class Passwortpaar(string? passwort, string? wiederholung, bool istZeileZuLang = false)
{
    public string? Passwort { get; } = passwort;
    public string? Wiederholung { get; } = wiederholung;
    public bool IstZeileZuLang { get; } = istZeileZuLang;
}
