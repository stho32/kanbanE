using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Info;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Boards.Strom;

// Erst abonnieren, dann die Sichtbarkeit erneut prüfen: ein Entzug zwischen erster Prüfung und Abonnieren
// träfe sonst kein Abo, und der Strom lebte bis zum Herzschlag weiter.
public sealed class BoardstromAbonnieren
{
    private readonly BoardInfoLesen _info;
    private readonly Ereignisverteiler _verteiler;
    private readonly Func<Task> _vorDemAbonnieren;

    public BoardstromAbonnieren(BoardInfoLesen info, Ereignisverteiler verteiler)
        : this(info, verteiler, () => Task.CompletedTask)
    {
    }

    internal BoardstromAbonnieren(BoardInfoLesen info, Ereignisverteiler verteiler, Func<Task> vorDemAbonnieren)
    {
        _info = info;
        _verteiler = verteiler;
        _vorDemAbonnieren = vorDemAbonnieren;
    }

    public async Task<Ereignisverteiler.Abo?> AbonniereAsync(AngemeldeterBenutzer benutzer, string slug, CancellationToken ct)
    {
        var boardId = await _info.SichtbareBoardIdAsync(benutzer, slug, ct);
        if (boardId is not int id)
        {
            return null;
        }

        await _vorDemAbonnieren();
        var abo = _verteiler.Abonniere(id);
        try
        {
            var bleibtSichtbar = await _info.SichtbareBoardIdAsync(benutzer, slug, ct) == id;
            if (!bleibtSichtbar)
            {
                abo.Dispose();
                return null;
            }

            return abo;
        }
        catch
        {
            abo.Dispose();
            throw;
        }
    }

    // Ein Rechteereignis kann den Betrachter selbst betreffen: dann wird die Sichtbarkeit sofort geprüft, nicht erst am Herzschlag.
    public static bool VerlangtSichtbarkeitspruefung(GeschriebenesEreignis ereignis) =>
        KannBoardVerbergen(ereignis) || ereignis.Art.StartsWith("recht.", StringComparison.Ordinal);

    public static bool KannBoardVerbergen(GeschriebenesEreignis ereignis) =>
        ereignis.Art is EreignisRepository.BoardArchiviert or EreignisRepository.BoardGeloescht;
}
