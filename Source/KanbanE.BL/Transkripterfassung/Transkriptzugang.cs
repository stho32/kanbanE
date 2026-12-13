using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Transkripterfassung;

// Der Zugang der beiden Handlungen an „Transkripte erfassen“ eines Boards: der gemeinsame Boardeinstellungszugang (ADR-0087 Entscheidung 3, ADR-0082), hier nur die Abbildung der
// Abweisungen auf Transkriptergebnis. Kein eigener Zugangscode, keine eigene Sperre der Boardzeile.
public sealed class Transkriptzugang(string verbindung)
{
    private readonly Boardeinstellungszugang _zugang = new(verbindung);

    public static bool HatSitzung(AngemeldeterBenutzer benutzer) => Boardeinstellungszugang.HatSitzung(benutzer);

    public Task<Einstellungszugriff> PruefeAsync(AngemeldeterBenutzer benutzer, string slug, CancellationToken ct) => _zugang.PruefeAsync(benutzer, slug, ct);

    internal Task<Transkriptergebnis> UnterSperreAsync(AngemeldeterBenutzer benutzer, int boardId, Func<SqlTransaktion, Task<Transkriptergebnis>> aktion,
        Func<CancellationToken, Task>? vorSperre, CancellationToken ct) =>
        _zugang.UnterSperreAsync(benutzer, boardId, aktion, Abgewiesen, vorSperre, ct);

    private static Transkriptergebnis Abgewiesen(Einstellungsabweisung abweisung) => abweisung switch
    {
        Einstellungsabweisung.SitzungErforderlich => new Transkriptergebnis.SitzungErforderlich(),
        Einstellungsabweisung.BoardUnbekannt => new Transkriptergebnis.BoardUnbekannt(),
        Einstellungsabweisung.KeinRecht verboten => new Transkriptergebnis.KeinRecht(verboten.BoardId),
        _ => throw new InvalidOperationException("Die Abweisung am Boardeinstellungszugang ist unbekannt.")
    };
}
