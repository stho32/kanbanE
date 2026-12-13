namespace KanbanE.Web.Api;

// R00134: die Kurzform der Endpunkteliste. Nur Felder mit endlichem Wertevorrat; Freitext steht in der Vollform und in den Einzelheiten je Weg.
internal sealed record Kurzwegliste(Ausweisangabe Ausweis, Wegehinweis Mehr, IReadOnlyList<Kurzeintrag> Endpunkte);

internal sealed record Kurzeintrag(string Methode, string Pfad, string Anonym, string Zugangsgrenze, string? Wirkung, string? Mindeststufe, string? Nachtragsstufe);

// Feste Sätze mit relativen Adressen: nichts davon hängt an der Anfrage (kein Host, kein Eingabewert).
internal sealed record Wegehinweis(string Weg, string Voll, string Dokument)
{
    public static readonly Wegehinweis Standard = new(
        Weg: "GET /api/endpunkte?weg=<Pfad> (Pfad wie in der Liste, mit {…}) nennt je Methode Zusammenfassung, Fehlercodes, Körperschema und Abfragen.",
        Voll: "GET /api/endpunkte?format=voll nennt zusätzlich die Zusammenfassung jedes Wegs.",
        Dokument: "GET /api/openapi.json ist die vollständige Beschreibung als OpenAPI 3.1.");
}
