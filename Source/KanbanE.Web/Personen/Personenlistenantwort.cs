using System.Collections.ObjectModel;
using System.Text.Json.Serialization;
using KanbanE.Web.Benutzerverwaltung;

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

    // `VerwaisteBoards` nur bei gelöschten Benutzern (leer, wenn keines mehr verwaist ist); bei allen anderen fehlt der Schlüssel — nur an dieser Eigenschaft, nie als
    // globale Option (Angriffsmatrix I0233 E9): ein globales `WhenWritingNull` ließe auch die leere Liste verschwinden, ein globales `Always` ein `null` erscheinen.
    public sealed record Anmeldungsantwort(string Anmeldename, string Zustand, DateTimeOffset AngelegtAm, bool IstSuperadmin,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ReadOnlyCollection<Loeschantwort.VerwaistesBoard>? VerwaisteBoards = null);
}
