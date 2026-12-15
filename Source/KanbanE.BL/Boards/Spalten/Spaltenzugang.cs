using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards.Spalten;

// Der Zugang der vier Handlungen an den Spalten (ADR-0078 Entscheidungen 4 und 8) über den gemeinsamen Boardeinstellungszugang (ADR-0082 Entscheidung 5):
// Sitzung, Sichtbarkeit und Recht vor dem Körper; jede Handlung danach unter der Sperre der Boardzeile mit erneut gelesenem Recht.
// Hier steht nur noch die Abbildung auf Spaltenzugriff und Spaltenergebnis; die Sperrfolge Board → Spalte → Platz bleibt (X00007).
public sealed class Spaltenzugang(string verbindung)
{
    private readonly Boardeinstellungszugang _zugang = new(verbindung, Einstellungszugangsart.SitzungOderKeyAlsEigenePerson);

    public async Task<Spaltenzugriff> PruefeAsync(AngemeldeterBenutzer benutzer, string slug, CancellationToken ct)
    {
        var zugriff = await _zugang.PruefeAsync(benutzer, slug, ct);
        return zugriff switch
        {
            Einstellungszugriff.Erlaubt erlaubt => new Spaltenzugriff.Erlaubt(erlaubt.BoardId),
            Einstellungszugriff.SitzungErforderlich => new Spaltenzugriff.SitzungErforderlich(),
            Einstellungszugriff.BoardUnbekannt => new Spaltenzugriff.BoardUnbekannt(),
            Einstellungszugriff.KeinRecht verboten => new Spaltenzugriff.KeinRecht(verboten.BoardId),
            _ => throw new InvalidOperationException("Der Ausgang der Vorprüfung am Boardeinstellungszugang ist unbekannt.")
        };
    }

    internal Task<Spaltenergebnis> UnterSperreAsync(AngemeldeterBenutzer benutzer, int boardId, Func<SqlTransaktion, Task<Spaltenergebnis>> aktion,
        Func<CancellationToken, Task>? vorSperre, CancellationToken ct) =>
        _zugang.UnterSperreAsync(benutzer, boardId, aktion, Abgewiesen, vorSperre, ct);

    private static Spaltenergebnis Abgewiesen(Einstellungsabweisung abweisung) => abweisung switch
    {
        Einstellungsabweisung.SitzungErforderlich => new Spaltenergebnis.SitzungErforderlich(),
        Einstellungsabweisung.BoardUnbekannt => new Spaltenergebnis.BoardUnbekannt(),
        Einstellungsabweisung.KeinRecht verboten => new Spaltenergebnis.KeinRecht(verboten.BoardId),
        _ => throw new InvalidOperationException("Die Abweisung am Boardeinstellungszugang ist unbekannt.")
    };
}
