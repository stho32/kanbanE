using KanbanE.BL.Reservierungen;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Nummernkreise;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Aufgaben.Reservierung;

// Reiner Leser von dbo.AufgabeReservierung (A00177, ADR-0119): die lebenden Reservierungen der Aufgaben mit Platz auf dem Board, älteste zuerst, ohne Sperrhinweis (ADR-0031).
// Die Frist steht nur in Reservierungssicht.Lebend mit @Jetzt aus dem TimeProvider; der Index IX_AufgabeReservierung_Beginn (Migration 0056) macht daraus eine Suche, und der Hinweis
// hält den Plan fest, weil @Jetzt ein Parameter ist. Die Reihenfolge (Beginn, AufgabeId) und der Vergleich des Cursors stehen in SQL (uniqueidentifier sortiert dort anders als Guid.CompareTo).
internal sealed class BoardReservierungenRepository(string verbindung)
{
    private static readonly string Zeilenabfrage = $$"""
        SELECT TOP (@MitFortsetzung) r.AufgabeId, a.Titel, {{Kreissichtbarkeit.Spalte("n", "n.Kennung")}} AS Kennung, {{Kreissichtbarkeit.Spalte("n", "a.Nummer")}} AS Nummer,
               {{Kreissichtbarkeit.Spalte("n", "n.Art")}} AS KreisArt, pe.Kuerzel, pe.Name, r.Instanz, r.Beginn
          FROM dbo.AufgabeReservierung r WITH (INDEX (IX_AufgabeReservierung_Beginn), FORCESEEK)
          JOIN dbo.Person              pe ON pe.Id = r.PersonId
          JOIN dbo.Aufgabe             a  ON a.Id = r.AufgabeId
          LEFT JOIN dbo.Nummernkreis   n  ON n.Id = a.NummernkreisId
         WHERE {{Reservierungssicht.Lebend}}
           AND EXISTS
               (
                   SELECT 1
                     FROM dbo.Platz p
                    WHERE p.BoardId = @BoardId
                      AND p.AufgabeId = r.AufgabeId
               )
         ORDER BY r.Beginn, r.AufgabeId;
        """;

    private static readonly string ZeilenabfrageNachCursor = Zeilenabfrage.Replace("ORDER BY r.Beginn, r.AufgabeId",
        "AND (r.Beginn > @NachBeginn OR (r.Beginn = @NachBeginn AND r.AufgabeId > @NachAufgabe))\n ORDER BY r.Beginn, r.AufgabeId", StringComparison.Ordinal);

    private static readonly string Anzahlabfrage = $$"""
        SELECT COUNT(*)
          FROM dbo.AufgabeReservierung r WITH (INDEX (IX_AufgabeReservierung_Beginn), FORCESEEK)
         WHERE {{Reservierungssicht.Lebend}}
           AND EXISTS
               (
                   SELECT 1
                     FROM dbo.Platz p
                    WHERE p.BoardId = @BoardId
                      AND p.AufgabeId = r.AufgabeId
               );
        """;

    private readonly SqlZugriff _sql = new();

    internal static string ZeilenabfrageText(bool mitCursor) => mitCursor ? ZeilenabfrageNachCursor : Zeilenabfrage;

    internal static string AnzahlabfrageText => Anzahlabfrage;

    public async Task<(int Anzahl, IReadOnlyList<Boardreservierung> Zeilen, Reservierungscursor? Weiter, long GelieferteZeilen)> LiesAsync(AngemeldeterBenutzer benutzer, int boardId,
        Reservierungsleseform form, DateTimeOffset jetzt, CancellationToken ct)
    {
        List<Abfrageparameter> parameter = [.. Sichtbarkeitsfilter.Parameter(benutzer), new("@BoardId", boardId), new("@Jetzt", jetzt), new("@MitFortsetzung", form.Limit + 1)];
        var sql = Zeilenabfrage;
        if (form.Nach is not null)
        {
            sql = ZeilenabfrageNachCursor;
            parameter.Add(new("@NachBeginn", new DateTimeOffset(form.Nach.BeginnTicks, TimeSpan.Zero)));
            parameter.Add(new("@NachAufgabe", form.Nach.Aufgabe));
        }

        return await _sql.MitVerbindungAsync(verbindung, async sqlVerbindung =>
        {
            sqlVerbindung.ZaehleGelieferteZeilen();
            var zeilen = await sqlVerbindung.LiesAsync(sql, parameter, LiesZeile, ct);
            var anzahl = (await sqlVerbindung.LiesAsync(Anzahlabfrage, [new("@BoardId", boardId), new("@Jetzt", jetzt)], leser => leser.GetInt32(0), ct)).Single();
            var gelieferte = zeilen.Take(form.Limit).ToList();
            Reservierungscursor? weiter = null;
            var gibtEsWeitere = zeilen.Count > form.Limit;
            if (gibtEsWeitere)
            {
                var letzte = gelieferte[^1];
                weiter = new Reservierungscursor(letzte.Reservierung.Beginn.UtcTicks, letzte.Aufgabe);
            }

            return (anzahl, (IReadOnlyList<Boardreservierung>)gelieferte, weiter, sqlVerbindung.GelieferteZeilen());
        }, ct);
    }

    private static Boardreservierung LiesZeile(SqlDataReader leser)
    {
        Aufgabennummer? nummer = null;
        var hatNummer = !leser.IsDBNull(3);
        if (hatNummer)
        {
            nummer = new Aufgabennummer(Nummernkreisarten.Aus(leser.GetString(4)), leser.GetString(2), leser.GetInt64(3));
        }

        var beginn = leser.GetFieldValue<DateTimeOffset>(8);
        var bild = new Reservierungsbild(new Reservierungsperson(leser.GetString(5), leser.GetString(6)), leser.GetString(7), beginn, Reservierungsfrist.LaeuftAb(beginn));
        return new Boardreservierung(leser.GetGuid(0), nummer, leser.GetString(1), bild);
    }
}
