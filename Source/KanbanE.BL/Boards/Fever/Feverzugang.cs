using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards.Fever;

// Der Zugang der Handlung an den Fever-Einstellungen eines Boards: der gemeinsame Boardeinstellungszugang (ADR-0086 Entscheidung 5), hier nur die Abbildung der Abweisungen auf
// Feverergebnis. Kein eigener Zugangscode, keine eigene Sperre der Boardzeile.
public sealed class Feverzugang(string verbindung)
{
    private readonly Boardeinstellungszugang _zugang = new(verbindung);

    public static bool HatSitzung(AngemeldeterBenutzer benutzer) => Boardeinstellungszugang.HatSitzung(benutzer);

    public Task<Einstellungszugriff> PruefeAsync(AngemeldeterBenutzer benutzer, string slug, CancellationToken ct) => _zugang.PruefeAsync(benutzer, slug, ct);

    internal Task<Feverergebnis> UnterSperreAsync(AngemeldeterBenutzer benutzer, int boardId, Func<SqlTransaktion, Task<Feverergebnis>> aktion,
        Func<CancellationToken, Task>? vorSperre, CancellationToken ct) =>
        _zugang.UnterSperreAsync(benutzer, boardId, aktion, Abgewiesen, vorSperre, ct);

    private static Feverergebnis Abgewiesen(Einstellungsabweisung abweisung) => abweisung switch
    {
        Einstellungsabweisung.SitzungErforderlich => new Feverergebnis.SitzungErforderlich(),
        Einstellungsabweisung.BoardUnbekannt => new Feverergebnis.BoardUnbekannt(),
        Einstellungsabweisung.KeinRecht verboten => new Feverergebnis.KeinRecht(verboten.BoardId),
        _ => throw new InvalidOperationException("Die Abweisung am Boardeinstellungszugang ist unbekannt.")
    };
}
