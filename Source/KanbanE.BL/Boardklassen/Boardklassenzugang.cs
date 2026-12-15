using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Klassenvorgabe;

namespace KanbanE.BL.Boardklassen;

// Der Zugang der vier Handlungen an den Klassen eines Boards: der gemeinsame Boardeinstellungszugang (ADR-0082 Entscheidung 5), hier nur die Abbildung der
// Abweisungen auf Boardklassenergebnis. Kein eigener Zugangscode, keine eigene Sperre der Boardzeile.
public sealed class Boardklassenzugang(string verbindung)
{
    private readonly Boardeinstellungszugang _zugang = new(verbindung, Einstellungszugangsart.SitzungOderKeyAlsEigenePerson);

    public static bool DarfEinrichten(AngemeldeterBenutzer benutzer) => Boardeinstellungszugang.DarfEinrichten(benutzer);

    public Task<Einstellungszugriff> PruefeAsync(AngemeldeterBenutzer benutzer, string slug, CancellationToken ct) => _zugang.PruefeAsync(benutzer, slug, ct);

    internal Task<Boardklassenergebnis> UnterSperreAsync(AngemeldeterBenutzer benutzer, int boardId, Func<SqlTransaktion, Task<Boardklassenergebnis>> aktion,
        Func<CancellationToken, Task>? vorSperre, CancellationToken ct) =>
        _zugang.UnterSperreAsync(benutzer, boardId, aktion, Abgewiesen, vorSperre, ct);

    private static Boardklassenergebnis Abgewiesen(Einstellungsabweisung abweisung) => abweisung switch
    {
        Einstellungsabweisung.SitzungErforderlich => new Boardklassenergebnis.SitzungErforderlich(),
        Einstellungsabweisung.BoardUnbekannt => new Boardklassenergebnis.BoardUnbekannt(),
        Einstellungsabweisung.KeinRecht verboten => new Boardklassenergebnis.KeinRecht(verboten.BoardId),
        _ => throw new InvalidOperationException("Die Abweisung am Boardeinstellungszugang ist unbekannt.")
    };
}
