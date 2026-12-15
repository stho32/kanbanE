using KanbanE.BL.Benutzer.Handelnde;

namespace KanbanE.Web.Api;

// Wie ein Agent mit dem Key als Rolle auftritt — derselbe Wortlaut in der Wegliste (ausweis.wer), im OpenAPI-Dokument und auf der Seite (ADR-0072 Festlegung 8).
internal sealed record Werangabe(string Kopf, string Form, string Regeln, IReadOnlyList<string> Codes, string Beispiel)
{
    public static readonly Werangabe Standard = new(
        Kopf: "X-KanbanE-Wer",
        Form: "Kürzel der handelnden Person: 1–8 Zeichen aus a–z und 0–9, genau so geschrieben, ohne Leerraum",
        Regeln: "Nur mit Key, bei jedem Aufruf; höchstens einmal und nie leer (400 wer.ungueltig). Erlaubt sind die eigene Person des Key-Eigentümers und jeder "
            + "aktive Agent, nie ein anderer Mensch (403). Ein umbenanntes Kürzel wird nie umgeleitet. Rechte und Sichtbarkeit bleiben beim Eigentümer des Keys. "
            + "Ein Agent ändert nie Einstellungen eines Boards (403 agent.einstellung-gesperrt).",
        Codes: Wercodes.Alle,
        Beispiel: "GET /api/wer mit Authorization: Bearer kbe_<43 Zeichen> und X-KanbanE-Wer: entw nennt person entw und ueberKey true");

    public string Satz() => $"Kopfzeile {Kopf}: {Form}. {Regeln} Codes: {string.Join(", ", Codes)}. Beispiel: {Beispiel}.";

    public string ParameterText() => $"{Form}. Nur mit Key; höchstens einmal, nie leer. Fehler: 400 {Wercodes.Ungueltig}, 403 {string.Join(" | ", Codes.Skip(1))}.";
}
