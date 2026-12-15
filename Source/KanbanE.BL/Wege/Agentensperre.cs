using KanbanE.BL.Benutzer;

namespace KanbanE.BL.Wege;

// Die Sperre der Board-Einstellungen für Agenten (ADR-0101 Festlegung 3 und 4): eine reine Entscheidung aus dem Benutzer und der Wirkung des Wegs. Der Host ruft sie nach der
// Auflösung des Kopfes und vor dem Körper; der Code hängt nie am Board und nennt weder Weg noch Kopfwert.
public static class Agentensperre
{
    public const string Fehlercode = "agent.einstellung-gesperrt";

    public static string? Pruefe(AngemeldeterBenutzer benutzer, Wegwirkung? wirkung)
    {
        var istEinstellung = wirkung is { IstEinstellung: true };
        if (istEinstellung && benutzer.HandeltAlsAgent)
        {
            return Fehlercode;
        }

        return null;
    }
}
