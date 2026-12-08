using KanbanE.BL.Benutzer;
using Serilog;

namespace KanbanE.BL.Transkripterfassung;

// Setzt die Vorgabe „Transkripte erfassen“ als absoluten Wert: Recht → bedingtes Schreiben mit Setzer und Zeit → Protokollzeile (R00098, ADR-0059).
// Eine Abweisung wegen fehlenden Rechts berührt die Datenbank nicht; ihre Protokollzeile schreibt der Weg.
public sealed class TranskriptvorgabeSetzen
{
    private readonly TranskripterfassungRepository _repository;
    private readonly TimeProvider _uhr;
    private readonly ILogger _protokoll;

    public TranskriptvorgabeSetzen(string verbindung, TimeProvider uhr, ILogger protokoll)
        : this(new TranskripterfassungRepository(verbindung), uhr, protokoll) { }

    internal TranskriptvorgabeSetzen(TranskripterfassungRepository repository, TimeProvider uhr, ILogger protokoll)
    {
        _repository = repository;
        _uhr = uhr;
        _protokoll = protokoll;
    }

    public async Task<Transkriptvorgabeausgang> SetzeAsync(AngemeldeterBenutzer benutzer, bool erfassen, CancellationToken ct = default)
    {
        var darfSetzen = Instanzrecht.DarfTranskriptvorgabeSetzen(benutzer);
        if (!darfSetzen)
        {
            return Transkriptvorgabeausgang.KeinRecht;
        }

        var bisher = await _repository.SetzeVorgabeAsync(erfassen, benutzer.Id, _uhr.GetUtcNow(), ct);
        if (bisher is not { } bisherigerWert)
        {
            return Transkriptvorgabeausgang.Unveraendert;
        }

        _protokoll.Information("transkripte.vorgabe-gesetzt von={Von} nach={Nach} benutzerId={BenutzerId}",
            Wortlaut(bisherigerWert), Wortlaut(erfassen), benutzer.Id);
        return Transkriptvorgabeausgang.Gesetzt;
    }

    private static string Wortlaut(bool erfassen) => erfassen ? "an" : "aus";
}
