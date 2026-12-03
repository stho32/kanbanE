using System.Collections.ObjectModel;
using System.Text.Json.Serialization;

namespace KanbanE.Web.Benutzerverwaltung;

internal sealed record Benutzerlistenantwort(ReadOnlyCollection<Benutzerlistenantwort.Eintrag> Eintraege, int Seite, int ProSeite, int Gesamt)
{
    // Löschzeit und verwaiste Boards stehen nur bei Gelöschten im Eintrag (R00037).
    public sealed record Eintrag(string Kuerzel, string Name, string Anmeldename, string Zustand, DateTimeOffset AngelegtAm, bool IstSuperadmin,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DateTimeOffset? GeloeschtAm = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ReadOnlyCollection<Loeschantwort.VerwaistesBoard>? VerwaisteBoards = null);
}
