using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards.Anwendungen;

// Der Zugang der beiden Handlungen an den Anwendungen eines Boards: der gemeinsame Boardeinstellungszugang (ADR-0083 Entscheidung 3, ADR-0082 Entscheidung 5), hier nur die Abbildung der
// Abweisungen auf Anwendungsbindungsergebnis. Kein eigener Zugangscode, keine eigene Sperre der Boardzeile.
public sealed class Anwendungsbindungszugang(string verbindung)
{
    private readonly Boardeinstellungszugang _zugang = new(verbindung);

    public static bool HatSitzung(AngemeldeterBenutzer benutzer) => Boardeinstellungszugang.HatSitzung(benutzer);

    // Die Form des Kürzels aus dem Pfad vor jeder Abfrage: der Fehlercode oder null.
    public static string? PruefeKuerzel(string kuerzel) => Anwendungskuerzel.Pruefe(kuerzel);

    public Task<Einstellungszugriff> PruefeAsync(AngemeldeterBenutzer benutzer, string slug, CancellationToken ct) => _zugang.PruefeAsync(benutzer, slug, ct);

    internal Task<Anwendungsbindungsergebnis> UnterSperreAsync(AngemeldeterBenutzer benutzer, int boardId, Func<SqlTransaktion, Task<Anwendungsbindungsergebnis>> aktion,
        Func<CancellationToken, Task>? vorSperre, CancellationToken ct) =>
        _zugang.UnterSperreAsync(benutzer, boardId, aktion, Abgewiesen, vorSperre, ct);

    private static Anwendungsbindungsergebnis Abgewiesen(Einstellungsabweisung abweisung) => abweisung switch
    {
        Einstellungsabweisung.SitzungErforderlich => new Anwendungsbindungsergebnis.SitzungErforderlich(),
        Einstellungsabweisung.BoardUnbekannt => new Anwendungsbindungsergebnis.BoardUnbekannt(),
        Einstellungsabweisung.KeinRecht verboten => new Anwendungsbindungsergebnis.KeinRecht(verboten.BoardId),
        _ => throw new InvalidOperationException("Die Abweisung am Boardeinstellungszugang ist unbekannt.")
    };
}
