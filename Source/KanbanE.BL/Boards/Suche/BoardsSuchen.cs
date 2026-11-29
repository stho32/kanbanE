using KanbanE.BL.Benutzer;

namespace KanbanE.BL.Boards.Suche;

internal sealed class BoardsSuchen(string verbindung)
{
    private readonly BoardsuchRepository _suche = new(verbindung);

    public Task<Trefferseite> AusfuehrenAsync(AngemeldeterBenutzer benutzer, string suchtext, int seite, int proSeite,
        CancellationToken ct) => _suche.SucheAsync(benutzer, suchtext, seite, proSeite, ct);
}
