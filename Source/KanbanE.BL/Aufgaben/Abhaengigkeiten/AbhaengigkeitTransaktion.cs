using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Aufgaben.Abhaengigkeiten;

// Eine Transaktion je Aufruf (ADR-0120 N2): der Stapel unter dem Schloss, danach in derselben Transaktion die Historienzeile an der Aufgabe im Pfad; die Meldungen sendet erst der Aufrufer nach dem Commit.
// Kein Versionssprung und kein UPDLOCK auf dbo.Aufgabe (N6, Angriffsmatrix Z31, Z54): die Kante ändert weder Version noch Änderungszeit einer der beiden Aufgaben.
internal sealed class AbhaengigkeitTransaktion(string verbindung, AbhaengigkeitRepository repository)
{
    private const string Meldungsart = "aufgabe.geaendert";

    private readonly SqlZugriff _sql = new();
    private readonly PlatzRepository _plaetze = new();
    private readonly EreignisRepository _ereignisse = new();

    public Task<Abhaengigkeitsschreibung> SchreibeAsync(AngemeldeterBenutzer benutzer, Abhaengigkeitsart art, Abhaengigkeitsrichtung richtung, Guid wartend, Guid gegenstueck,
        DateTimeOffset jetzt, CancellationToken ct) =>
        _sql.MitVerbindungAsync(verbindung,
            sql => sql.InTransaktionAsync(tx => SchreibeUnterSchlossAsync(tx, benutzer, art, richtung, wartend, gegenstueck, jetzt, ct), ct), ct);

    private async Task<Abhaengigkeitsschreibung> SchreibeUnterSchlossAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Abhaengigkeitsart art, Abhaengigkeitsrichtung richtung,
        Guid wartend, Guid gegenstueck, DateTimeOffset jetzt, CancellationToken ct)
    {
        var ergebnis = await repository.SchreibeAsync(tx, art, richtung, wartend, gegenstueck, Abhaengigkeitsgrenzen.HoechsteBesuchte, Abhaengigkeitsgrenzen.HoechsteEbenen, ct);
        var hatGeaendert = ergebnis.Ausgang is Stapelausgang.Gesetzt or Stapelausgang.Entfernt;
        if (!hatGeaendert)
        {
            return new Abhaengigkeitsschreibung(ergebnis, []);
        }

        var gesetzt = ergebnis.Ausgang == Stapelausgang.Gesetzt;
        var nummer = await _ereignisse.AufgabeKanteAnhaengenAsync(tx, wartend, benutzer, art, gesetzt, gegenstueck, jetzt, ct);
        var boardsDerWartenden = await _plaetze.LiesBoardsDerAufgabeAsync(tx, wartend, ct);
        var boardsDesGegenstuecks = await _plaetze.LiesBoardsDerAufgabeAsync(tx, gegenstueck, ct);
        var meldungen = boardsDerWartenden.Distinct().Select(board => new GeschriebenesEreignis(nummer, board, Meldungsart, jetzt, wartend))
            .Concat(boardsDesGegenstuecks.Distinct().Select(board => new GeschriebenesEreignis(nummer, board, Meldungsart, jetzt, gegenstueck)));
        return new Abhaengigkeitsschreibung(ergebnis, meldungen.ToList());
    }
}
