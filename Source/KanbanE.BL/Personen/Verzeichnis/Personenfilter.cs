namespace KanbanE.BL.Personen.Verzeichnis;

// Die vier Filter zerlegen die Menge: jede Person steht in genau einem von ihnen, „Alle“ zeigt alle (ADR-0057, R00093).
public enum Personenfilter
{
    Alle,
    MitAnmeldung,
    OhneAnmeldung,
    Agenten,
    Stillgelegte
}
