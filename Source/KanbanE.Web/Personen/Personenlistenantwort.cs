using System.Collections.ObjectModel;
using System.Text.Json.Serialization;

namespace KanbanE.Web.Personen;

// Die Antwort für jeden Zugang außer dem Superadmin mit Sitzung: der Typ kennt die Anmeldung nicht, kein Schlüssel kann je erscheinen (Angriffsmatrix I0233 R3).
internal sealed record Personenlistenantwort(ReadOnlyCollection<Personenlistenantwort.Eintrag> Eintraege, int Seite, int ProSeite, int Gesamt)
{
    public sealed record Eintrag(string Kuerzel, string Name, string Art, bool MitBenutzer, string Zustand);
}

// Die Antwort für den Superadmin mit Sitzung: zusätzlich je Zeile mit Benutzer das Feld `anmeldung`; bei Personen ohne Benutzer fehlt der Schlüssel.
internal sealed record Personenlistemitanmeldungantwort(ReadOnlyCollection<Personenlistemitanmeldungantwort.Eintrag> Eintraege, int Seite, int ProSeite, int Gesamt)
{
    public sealed record Eintrag(string Kuerzel, string Name, string Art, bool MitBenutzer, string Zustand,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Anmeldungsantwort? Anmeldung = null);

    public sealed record Anmeldungsantwort(string Anmeldename, string Zustand, DateTimeOffset AngelegtAm, bool IstSuperadmin);
}
