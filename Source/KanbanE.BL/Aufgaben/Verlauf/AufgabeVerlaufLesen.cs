using KanbanE.BL.Benutzer.Verzeichnis;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Aufgaben.Verlauf;

// Interactor der Interaction I0113 (ADR-0121): die Sicht der Aufgabe als erste Abfrage (für unbekannt und unsichtbar gleich), dann die Seite aus einer Abfrage für Zählung und Seite, die Verweise der Seite in
// einer weiteren — nie je Eintrag. Wer die Aufgabe sieht, bekommt jede Zeile in der Sicht, die er zur Lesezeit hat (Voll, ohne Ort, anonym; Verborgenes fehlt).
public sealed class AufgabeVerlaufLesen(string verbindung)
{
    private readonly SqlZugriff _sql = new();
    private readonly PlatzRepository _plaetze = new();
    private readonly AufgabenverlaufRepository _verlauf = new();
    private readonly VerlaufsverweiseRepository _verweise = new();

    public Task<Aufgabenverlaufsergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, Verlaufswahl wahl, CancellationToken ct = default) =>
        _sql.MitVerbindungAsync(verbindung, sql => LiesAsync(sql, benutzer, kennung, wahl, ct), ct);

    private async Task<Aufgabenverlaufsergebnis> LiesAsync(SqlVerbindung sql, AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, Verlaufswahl wahl, CancellationToken ct)
    {
        sql.ZaehleGelieferteZeilen();
        var plaetze = await _plaetze.LiesSichtbareDerAufgabeAsync(sql, benutzer, kennung.Wert, ct);
        if (!plaetze.SiehtDieAufgabe)
        {
            return new Aufgabenverlaufsergebnis.VerlaufOhneSichtbareAufgabe(kennung, Lesemass(sql));
        }

        var lesung = await _verlauf.LiesAsync(sql, benutzer, kennung.Wert, wahl, ct);
        var bedarf = Verlaufsdarstellung.SammleBedarf(lesung.Zeilen);
        var verweise = await _verweise.LiesAsync(sql, benutzer, kennung.Wert, bedarf, ct);
        var eintraege = lesung.Zeilen.Select(zeile => Verlaufsdarstellung.Bilde(zeile, verweise)).ToList();
        return new Aufgabenverlaufsergebnis.VerlaufGelesen(kennung, new Verlaufsseite(eintraege, lesung.Anzahl, lesung.Weiter), Lesemass(sql), wahl.Limit);
    }

    private static Lesemass Lesemass(SqlVerbindung sql) => new(sql.GelieferteAbfragen(), sql.GelieferteZeilen());
}
