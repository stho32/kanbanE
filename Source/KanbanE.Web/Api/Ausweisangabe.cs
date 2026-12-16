namespace KanbanE.Web.Api;

// Wie ein Agent seinen Key sendet — derselbe Wortlaut im Kopf „ausweis“ der Wegliste, im OpenAPI-Dokument und auf der Seite.
// Kein Wert ist ein gültiger Key: der Platzhalter passt nicht auf die Form kbe_ plus 43 Zeichen (Angriffsmatrix I0031 D3).
internal sealed record Ausweisangabe(string Kopf, string Form, string Beispiel, string Woher, string Ohne, string NurSitzung, string Flut)
{
    public static readonly Ausweisangabe Standard = new(
        Kopf: "Authorization",
        Form: "Bearer kbe_<43 Zeichen>",
        Beispiel: "GET /api/wer",
        Woher: "Seite „Eigene API-Keys“ der Oberfläche (ein Key gehört einem Benutzer und hat genau dessen Rechte)",
        Ohne: "401 anmeldung.erforderlich mit WWW-Authenticate: Bearer realm=\"kanbanE\"; ohne Key oder mit ungültigem Key antworten nur die Wege mit Zugang „anonym“",
        NurSitzung: "403 anmeldung.sitzung-erforderlich an Wegen mit Zugang „sitzung“",
        Flut: "503 anfrage.zu-viele mit Retry-After: 1 an jedem Weg außer den anonymen, wenn ein Key in einer Sekunde mehr Anfragen stellt als die Instanz erlaubt; sie kommt vor Wer-Kopf, Rechten und Körper");

    public Werangabe Wer { get; } = Werangabe.Standard;

    public string Satz() => $"Kopfzeile {Kopf}: {Form}; erster Aufruf {Beispiel}. Den Key legt der Benutzer an unter: {Woher}.";
}
