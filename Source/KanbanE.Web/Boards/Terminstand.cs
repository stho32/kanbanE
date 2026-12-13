using KanbanE.BL.Abfragen;

namespace KanbanE.Web.Boards;

// Der gesehene Stand am `DELETE` eines Termins steht in der Adresse (`?version=n`, nie ein Körper): fehlt der Schlüssel, ist er nicht gelesen (die Handlung antwortet 400 `anfrage.ungueltig`);
// jede andere Lesart (leer, zweimal, Vorzeichen, Dezimalzahl, Leerraum, führende Null, Nicht-ASCII-Ziffern, zu groß für eine ganze Zahl) ist ein Fehler, nie „der erste gewinnt“. Gelesen wird
// nach der Leseform des Projekts (Abfragewert, Ziffernspanne); der Bereich des Stands selbst prüft die Handlung.
internal static class Terminstand
{
    public static Standlesung Lies(IQueryCollection abfrage)
    {
        var wert = Abfragewert.Aus(abfrage["version"]);
        var istNichtGenannt = wert.Text is null && !wert.KommtMehrfach;
        if (istNichtGenannt)
        {
            return new Standlesung(null, false);
        }

        var version = Ziffernspanne.Lies(wert, 1, 1, long.MaxValue);
        return new Standlesung(version, version is null);
    }
}

internal readonly record struct Standlesung(long? Version, bool IstUngueltig);
