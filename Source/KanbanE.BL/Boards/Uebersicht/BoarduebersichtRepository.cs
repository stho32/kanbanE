using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Ansicht;
using KanbanE.BL.Boards.Archivierung;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Boards.Suche;
using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Boards.Uebersicht;

internal sealed class BoarduebersichtRepository(string verbindung)
{
    private readonly SqlZugriff _sql = new();

    public async Task<Boarduebersichtergebnis.Gefunden> LiesAsync(AngemeldeterBenutzer benutzer, Boarduebersichtsform form, CancellationToken ct)
    {
        var abfrage = Abfrage(benutzer, form);
        Abfrageparameter[] parameter =
        [
            .. Sichtbarkeitsfilter.ArchivierteParameter(benutzer), new("@Eingeladen", (byte)Boardstufe.Eingeladen),
            new("@Suchtext", form.Suchtext ?? ""), new("@Start", (long)(form.Seite - 1) * form.ProSeite),
            new("@Fenster", form.ProSeite + 1), new("@Anzahl", form.ProSeite)
        ];
        var zeilen = await _sql.MitVerbindungAsync(verbindung,
            sql => sql.LiesAsync(abfrage, parameter, leser => LiesZeile(leser, benutzer.IstSuperadmin), ct), ct);
        var boards = zeilen.Select(z => z.Board).OfType<Boarduebersichtszeile>().ToList();
        return new(boards.AsReadOnly(), zeilen[0].Fenster > form.ProSeite, zeilen[0].Archivierte, form);
    }

    // Die Zählerzeile bleibt auch bei leerem Fenster erhalten. Der Fortsetzungseintrag kostet keine Kartenzählung.
    private static string Abfrage(AngemeldeterBenutzer benutzer, Boarduebersichtsform form)
    {
        var quelle = Quelle(benutzer, form.Zustand);
        var (filter, folge) = Sortierung(form);
        return $$"""
            WITH sichtbar AS
            (
                SELECT b.Id
                       {{quelle}}
            ), fenster AS
            (
                SELECT b.Id, b.Slug, b.Titel, b.StandardNummernkreisId, b.ArchiviertAm, b.ArchiviertVonBenutzerId,
                       r.Stufe, n.ZuletztAm, ROW_NUMBER() OVER (ORDER BY {{folge}}) AS Rang
                  FROM sichtbar s
                  JOIN dbo.Board b ON b.Id = s.Id
             LEFT JOIN dbo.BoardRecht r ON r.BoardId = b.Id AND r.BenutzerId = @BenutzerId
             LEFT JOIN dbo.BoardNutzung n ON n.BoardId = b.Id AND n.BenutzerId = @BenutzerId
                 WHERE {{Boardzustand.NichtGeloescht("b")}}
                       {{filter}}
              ORDER BY Rang
                OFFSET @Start ROWS FETCH NEXT @Fenster ROWS ONLY
            ), nummeriert AS
            (
                SELECT f.Id, f.Slug, f.Titel, f.StandardNummernkreisId, f.ArchiviertAm, f.ArchiviertVonBenutzerId,
                       f.Stufe, f.ZuletztAm, f.Rang, COUNT(*) OVER () AS Umfang
                  FROM fenster f
            ), archiv AS
            (
                {{BoardarchivAnzahlRepository.AnzahlSql}}
            )
            SELECT a.Archivierte, z.Umfang, z.Slug, z.Titel, z.Stufe, k.Kennung, z.ZuletztAm,
                   z.ArchiviertAm, p.Kuerzel, p.Name, zaehler.Karten
              FROM archiv a
         LEFT JOIN nummeriert z ON z.Rang <= @Start + @Anzahl
         LEFT JOIN dbo.Nummernkreis k ON k.Id = z.StandardNummernkreisId
         LEFT JOIN dbo.Benutzer u ON u.Id = z.ArchiviertVonBenutzerId
         LEFT JOIN dbo.Person p ON p.Id = u.PersonId
       CROSS APPLY
                   (
                       SELECT COUNT(*) AS Karten
                         FROM dbo.Platz platz WITH (FORCESEEK)
                         JOIN dbo.Board bezug ON bezug.Id = platz.BoardId
                        WHERE {{Boardzustand.NichtGeloescht("bezug")}}
                          AND platz.BoardId = z.Id
                   ) zaehler
          ORDER BY z.Rang;
       """;
    }

    private static string Quelle(AngemeldeterBenutzer benutzer, string zustand) => zustand switch
    {
        "archiviert" => Sichtbarkeitsfilter.QuelleArchivierteVerwaltbar,
        "aktiv" when benutzer.IstSuperadmin => Sichtbarkeitsfilter.QuelleFuerSuperadmin,
        "aktiv" => Sichtbarkeitsfilter.QuelleMitBoardrecht,
        _ => throw new InvalidOperationException("Unbekannter Boardzustand.")
    };

    private static (string Filter, string Folge) Sortierung(Boarduebersichtsform form)
    {
        const string titel = "b.Titel COLLATE Latin1_General_100_CI_AI_SC, b.Id";
        if (form.Suchtext is not null)
        {
            return (BoardsuchRepository.Treffer, BoardsuchRepository.Trefferfolge);
        }
        if (form.Sortierung == "titel")
        {
            return ("", titel);
        }
        return ("", "n.ZuletztAm DESC, " + titel);
    }

    private static (int Archivierte, int Fenster, Boarduebersichtszeile? Board) LiesZeile(SqlDataReader leser, bool superadmin)
    {
        var archivierte = leser.GetInt32(0);
        if (leser.IsDBNull(1))
        {
            return (archivierte, 0, null);
        }
        var stufe = (Boardstufe?)null;
        if (!leser.IsDBNull(4))
        {
            stufe = (Boardstufe)leser.GetByte(4);
        }
        var ueberSuperadmin = superadmin && stufe != Boardstufe.Administrator;
        var rolle = ueberSuperadmin ? Boardstufe.Administrator : stufe!.Value;
        ArchivierendePerson? person = null;
        if (!leser.IsDBNull(8))
        {
            person = new(leser.GetString(8), leser.GetString(9));
        }
        var board = new Boarduebersichtszeile(leser.GetString(2), leser.GetString(3), rolle.ToString().ToLowerInvariant(),
            ueberSuperadmin, leser.GetInt32(10), leser.GetString(5), leser.IsDBNull(6) ? null : leser.GetDateTimeOffset(6),
            leser.IsDBNull(7) ? null : leser.GetDateTimeOffset(7), person);
        return (archivierte, leser.GetInt32(1), board);
    }
}
