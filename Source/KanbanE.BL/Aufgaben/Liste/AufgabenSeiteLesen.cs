using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Verzeichnis;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Aufgaben.Liste;

// Interactor der Interaction I0035 (ADR-0097): die Aufgaben, die der Aufrufer sieht, neueste zuerst, seitenweise, mit Filtern; mit `gesamt=ja` nennt die erste Seite auch die Zahl
// (ADR-0123: eine Abfrage mehr, die eine Zeile liefert).
// Rangfolge: Namen und Formen aller Parameter (400), danach die Existenz — Board und Spalte (404, für verborgen und nicht vorhanden dieselbe), Klasse, Signal, Zuständige (400).
// Die Form hängt nur am Wert, nie an Recht oder Sichtbarkeit; ohne Form-Fehler kostet eine Seite höchstens drei Abfragen, gleich für jedes limit.
// Der Adapter reicht die Abfragewerte roh herein (A00151 sah eine geprüfte Abfrage vor), damit er dünn bleibt und die Form an einer Stelle geprüft wird.
public sealed class AufgabenSeiteLesen(string verbindung)
{
    private readonly SqlZugriff _sql = new();
    private readonly AufgabenlisteRepository _liste = new();

    public async Task<Aufgabenseitenergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, IReadOnlyDictionary<string, Abfragewert> werte, CancellationToken ct = default)
    {
        var form = Aufgabenabfrageform.Lies(werte);
        if (form is Aufgabenabfrageergebnis.FormFalsch falsch)
        {
            return new Aufgabenseitenergebnis.FormFalsch(falsch.Grund);
        }

        var abfrage = ((Aufgabenabfrageergebnis.Gelesen)form).Abfrage;
        return await _sql.MitVerbindungAsync(verbindung, sql => LiesAsync(sql, benutzer, abfrage, ct), ct);
    }

    private async Task<Aufgabenseitenergebnis> LiesAsync(SqlVerbindung sql, AngemeldeterBenutzer benutzer, Aufgabenabfrage abfrage, CancellationToken ct)
    {
        sql.ZaehleGelieferteZeilen();
        int? boardId = null;
        var hatFilterMitNachschlagen = abfrage.Board is not null || abfrage.Klasse is not null && abfrage.Klasse != Aufgabenabfrage.OhneKlasse
            || abfrage.Signal is not null && abfrage.Signal != Aufgabenabfrage.IrgendeinSignal || abfrage.Zustaendige is not null;
        if (hatFilterMitNachschlagen)
        {
            var aufloesung = await _liste.LoeseAufAsync(sql, benutzer, abfrage, ct);
            var abweisung = Abweisung(abfrage, aufloesung);
            if (abweisung is not null)
            {
                return abweisung;
            }

            boardId = aufloesung.BoardId;
        }

        var seite = await _liste.LiesSeiteAsync(sql, benutzer, abfrage, boardId, ct);
        if (abfrage.Gesamt)
        {
            seite = seite with { Gesamt = await _liste.ZaehleAsync(sql, benutzer, abfrage, boardId, ct) };
        }

        return new Aufgabenseitenergebnis.Gelesen(seite, abfrage, new Lesemass(sql.GelieferteAbfragen(), sql.GelieferteZeilen()));
    }

    private static Aufgabenseitenergebnis? Abweisung(Aufgabenabfrage abfrage, Filteraufloesung aufloesung)
    {
        var hatBoardOhneTreffer = abfrage.Board is not null && aufloesung.BoardId is null;
        if (hatBoardOhneTreffer)
        {
            return new Aufgabenseitenergebnis.BoardUnbekannt();
        }

        var hatSpalteOhneTreffer = abfrage.Spalte is not null && !aufloesung.SpalteGibtEs;
        if (hatSpalteOhneTreffer)
        {
            return new Aufgabenseitenergebnis.SpalteUnbekannt();
        }

        var istKlasseUnbekannt = abfrage.Klasse is not null && abfrage.Klasse != Aufgabenabfrage.OhneKlasse && !aufloesung.KlasseGibtEs;
        var istSignalUnbekannt = abfrage.Signal is not null && abfrage.Signal != Aufgabenabfrage.IrgendeinSignal && !aufloesung.SignalGibtEs;
        var istZustaendigeUnbekannt = abfrage.Zustaendige is not null && !aufloesung.ZustaendigeGibtEs;
        if (istKlasseUnbekannt || istSignalUnbekannt || istZustaendigeUnbekannt)
        {
            return new Aufgabenseitenergebnis.FilterwertUnbekannt();
        }

        return null;
    }
}
