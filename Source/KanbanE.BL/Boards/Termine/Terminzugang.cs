using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards.Termine;

// Der Zugang der drei Handlungen an den Terminen eines Boards: der gemeinsame Boardeinstellungszugang (ADR-0084 Entscheidung 3), hier nur die Abbildung der Abweisungen auf Terminergebnis.
// Kein eigener Zugangscode, keine eigene Sperre der Boardzeile.
public sealed class Terminzugang(string verbindung)
{
    private readonly Boardeinstellungszugang _zugang = new(verbindung, Einstellungszugangsart.SitzungOderKeyAlsEigenePerson);

    public static bool DarfEinrichten(AngemeldeterBenutzer benutzer) => Boardeinstellungszugang.DarfEinrichten(benutzer);

    public Task<Einstellungszugriff> PruefeAsync(AngemeldeterBenutzer benutzer, string slug, CancellationToken ct) => _zugang.PruefeAsync(benutzer, slug, ct);

    internal Task<Terminergebnis> UnterSperreAsync(AngemeldeterBenutzer benutzer, int boardId, Func<SqlTransaktion, Task<Terminergebnis>> aktion, CancellationToken ct) =>
        _zugang.UnterSperreAsync(benutzer, boardId, aktion, Abgewiesen, null, ct);

    private static Terminergebnis Abgewiesen(Einstellungsabweisung abweisung) => abweisung switch
    {
        Einstellungsabweisung.SitzungErforderlich => new Terminergebnis.SitzungErforderlich(),
        Einstellungsabweisung.BoardUnbekannt => new Terminergebnis.BoardUnbekannt(),
        Einstellungsabweisung.KeinRecht verboten => new Terminergebnis.KeinRecht(verboten.BoardId),
        _ => throw new InvalidOperationException("Die Abweisung am Boardeinstellungszugang ist unbekannt.")
    };
}
