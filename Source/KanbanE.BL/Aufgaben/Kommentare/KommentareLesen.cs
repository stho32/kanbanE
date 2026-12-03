using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Verzeichnis;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Aufgaben.Kommentare;

// Interactor der Interaction I0105 (Lesen): Sichtbarkeit wie beim Lesen der Aufgabe als erste Abfrage, für unbekannt und unsichtbar
// gleich; die Seite liest erst, wer ein Board der Aufgabe sieht (oder der Superadmin eine vorhandene Aufgabe).
public sealed class KommentareLesen(string verbindung)
{
    private readonly SqlZugriff _sql = new();
    private readonly PlatzRepository _plaetze = new();
    private readonly KommentarleseRepository _kommentare = new();

    public Task<Kommentarleseergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, Kommentarseitenwahl wahl,
        CancellationToken ct = default) =>
        _sql.MitVerbindungAsync(verbindung, sql => LiesGezaehltAsync(sql, benutzer, kennung, wahl, ct), ct);

    private async Task<Kommentarleseergebnis> LiesGezaehltAsync(SqlVerbindung sql, AngemeldeterBenutzer benutzer, Aufgabenkennung kennung,
        Kommentarseitenwahl wahl, CancellationToken ct)
    {
        sql.ZaehleGelieferteZeilen();
        var sichtbar = await SiehtDieAufgabeAsync(sql, benutzer, kennung, ct);
        if (!sichtbar)
        {
            return new Kommentarleseergebnis.KommentareOhneSichtbareAufgabe(kennung, Lesemass(sql));
        }

        var anzahl = await _kommentare.ZaehleAsync(sql, kennung.Wert, ct);
        var schranke = long.MaxValue;
        if (wahl.Frueher is long frueher)
        {
            schranke = frueher;
        }

        var neuesteZuerst = await _kommentare.LiesNeuesteZuerstAsync(sql, kennung.Wert, schranke, wahl.Limit, ct);
        var seite = Kommentarblaettern.Bilde(neuesteZuerst, wahl.Limit, anzahl);
        return new Kommentarleseergebnis.KommentarseiteGelesen(kennung, seite, Lesemass(sql));
    }

    private async Task<bool> SiehtDieAufgabeAsync(SqlVerbindung sql, AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, CancellationToken ct)
    {
        var plaetze = await _plaetze.LiesSichtbareDerAufgabeAsync(sql, benutzer, kennung.Wert, ct);
        var siehtEinBoardDerAufgabe = plaetze.Platzanzahl > 0;
        if (siehtEinBoardDerAufgabe)
        {
            return true;
        }

        if (!benutzer.IstSuperadmin)
        {
            return false;
        }

        return await _kommentare.GibtEsAsync(sql, kennung.Wert, ct);
    }

    private static Lesemass Lesemass(SqlVerbindung sql) => new(sql.GelieferteAbfragen(), sql.GelieferteZeilen());
}
