using KanbanE.BL.Abfragen;

namespace KanbanE.BL.Benutzerverwaltung;

public static class Benutzersuchpruefung
{
    public static string? Pruefe(Abfragewert q)
    {
        var gelesen = Suchtext.Lies(q, Benutzerlistenpruefung.HoechsteSuchlaenge);
        return (gelesen as Suchtextergebnis.Text)?.Wert;
    }
}
