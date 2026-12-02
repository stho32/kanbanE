using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anzeige;
using KanbanE.BL.Benutzer.Verzeichnis;

namespace KanbanE.BL.Boards.Rechte.Verwaltung;

public sealed class RechteLesen(string verbindung)
{
    private readonly RechteRepository _rechte = new(verbindung);
    private readonly BenutzeranzeigeRepository _benutzer = new(verbindung);

    public async Task<Leseergebnis> AusfuehrenAsync(AngemeldeterBenutzer aufrufer, string slug, CancellationToken ct)
    {
        var board = await _rechte.FindeSichtbaresAsync(aufrufer, slug, ct);
        if (board is null)
        {
            return new Leseergebnis.BoardUnbekannt();
        }

        var verwaltetDasBoard = RechteRepository.Darf(aufrufer, board, Boardstufe.Administrator);
        if (!verwaltetDasBoard)
        {
            return new Leseergebnis.NichtVerwaltet(board.Id);
        }

        var zeilen = await _rechte.LiesZeilenAsync(board.Id, ct);
        var anzeigen = await _benutzer.LiesAnzeigeAsync(BenutzerIds(zeilen), ct);
        return new Leseergebnis.Liste(board.Id, board.Slug, BildeListe(aufrufer, zeilen, anzeigen));
    }

    private static int[] BenutzerIds(Rechtzeilen zeilen)
    {
        var ids = new int[zeilen.Zeilenanzahl];
        for (var index = 0; index < ids.Length; index++)
        {
            ids[index] = zeilen[index].BenutzerId;
        }

        return ids;
    }

    private static Rechteliste BildeListe(AngemeldeterBenutzer aufrufer, Rechtzeilen zeilen, Benutzeranzeigen anzeigen)
    {
        var eintraege = new List<Rechteintrag>(zeilen.Zeilenanzahl);
        foreach (var zeile in zeilen)
        {
            var anzeige = anzeigen[zeile.BenutzerId];
            eintraege.Add(new Rechteintrag(zeile.BenutzerId, anzeige.Kuerzel, anzeige.Name, zeile.Stufe, zeile.Seit,
                zeile.BenutzerId == aufrufer.Id));
        }

        var lesemass = new Lesemass(zeilen.Lesemass.Abfragen + anzeigen.Lesemass.Abfragen,
            zeilen.Lesemass.GelieferteZeilen + anzeigen.Lesemass.GelieferteZeilen);
        return new Rechteliste(eintraege, lesemass);
    }
}
