using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards.Berichtsbasis;

// Der Zugang der beiden Handlungen an der Berichtsbasis eines Boards: der gemeinsame Boardeinstellungszugang (ADR-0085 Entscheidung 5), hier nur die Abbildung der Abweisungen auf
// Berichtsbasisergebnis. Kein eigener Zugangscode, keine eigene Sperre der Boardzeile.
public sealed class Berichtsbasiszugang(string verbindung)
{
    private readonly Boardeinstellungszugang _zugang = new(verbindung);

    public static bool HatSitzung(AngemeldeterBenutzer benutzer) => Boardeinstellungszugang.HatSitzung(benutzer);

    public Task<Einstellungszugriff> PruefeAsync(AngemeldeterBenutzer benutzer, string slug, CancellationToken ct) => _zugang.PruefeAsync(benutzer, slug, ct);

    internal Task<Berichtsbasisergebnis> UnterSperreAsync(AngemeldeterBenutzer benutzer, int boardId, Func<SqlTransaktion, Task<Berichtsbasisergebnis>> aktion,
        Func<CancellationToken, Task>? vorSperre, CancellationToken ct) =>
        _zugang.UnterSperreAsync(benutzer, boardId, aktion, Abgewiesen, vorSperre, ct);

    private static Berichtsbasisergebnis Abgewiesen(Einstellungsabweisung abweisung) => abweisung switch
    {
        Einstellungsabweisung.SitzungErforderlich => new Berichtsbasisergebnis.SitzungErforderlich(),
        Einstellungsabweisung.BoardUnbekannt => new Berichtsbasisergebnis.BoardUnbekannt(),
        Einstellungsabweisung.KeinRecht verboten => new Berichtsbasisergebnis.KeinRecht(verboten.BoardId),
        _ => throw new InvalidOperationException("Die Abweisung am Boardeinstellungszugang ist unbekannt.")
    };
}
