using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Verzeichnis;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Aufgaben.Lesen;

// Interactor der Interaction I0099: Die Sichtbarkeit wird als erste Abfrage entschieden, für eine unbekannte und eine nicht sichtbare
// Aufgabe gleich; Kopf und Zuständige liest erst, wer sie sehen darf. Die Antwort nennt nur die Boards dieser einen sichtbaren Menge.
public sealed class AufgabeLesen(string verbindung, TimeProvider uhr)
{
    private readonly SqlZugriff _sql = new();
    private readonly PlatzRepository _plaetze = new();
    private readonly AufgabenleseRepository _aufgaben = new();
    private readonly Abhaengigkeitensicht _abhaengigkeiten = new();

    public async Task<Aufgabenleseergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, string? kennungAusDerAdresse, CancellationToken ct = default)
    {
        var kennung = Aufgabenkennung.Aus(kennungAusDerAdresse);
        if (kennung is not null)
        {
            return await _sql.MitVerbindungAsync(verbindung, sql => LiesGezaehltAsync(sql, benutzer, kennung, ct), ct);
        }

        var eigeneAdresse = EigeneAufgabenadresse.Aus(kennungAusDerAdresse);
        if (eigeneAdresse is null)
        {
            return new Aufgabenleseergebnis.UngueltigeAufgabenkennung();
        }

        return await _sql.MitVerbindungAsync(verbindung, sql => LiesUeberEigeneAdresseAsync(sql, benutzer, eigeneAdresse, ct), ct);
    }

    // Der Direktweg über Kreis und Nummer: die Sichtbarkeit der Aufgabe und des Kreises steht schon in der Auflösung (eine Abfrage für unbekannt, verborgen und unsichtbar), danach liest der Weg wie über die GUID.
    public async Task<Aufgabenleseergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, string? kreis, string? nummer, CancellationToken ct = default)
    {
        var adresse = Nummernadresse.Aus(kreis, nummer);
        if (adresse is null)
        {
            return new Aufgabenleseergebnis.UngueltigeAufgabenkennung();
        }

        return await _sql.MitVerbindungAsync(verbindung, sql => LiesUeberNummernadresseAsync(sql, benutzer, adresse, ct), ct);
    }

    private async Task<Aufgabenleseergebnis> LiesUeberNummernadresseAsync(SqlVerbindung sql, AngemeldeterBenutzer benutzer, Nummernadresse adresse, CancellationToken ct)
    {
        sql.ZaehleGelieferteZeilen();
        var kennung = await _aufgaben.LiesSichtbareKennungAsync(sql, benutzer, adresse, ct);
        if (kennung is null)
        {
            return new Aufgabenleseergebnis.KeineSichtbareAufgabe(null, Lesemass(sql));
        }

        return await LiesGezaehltAsync(sql, benutzer, kennung, ct);
    }

    // Auch die Rautenform löst Kreis, Nummer und Sichtbarkeit in einer Abfrage auf (R00158): ein verborgener Kreis kostet und liefert dasselbe wie ein unbekannter.
    private async Task<Aufgabenleseergebnis> LiesUeberEigeneAdresseAsync(SqlVerbindung sql, AngemeldeterBenutzer benutzer,
        EigeneAufgabenadresse adresse, CancellationToken ct)
    {
        sql.ZaehleGelieferteZeilen();
        var kennung = await _aufgaben.LiesSichtbareKennungAsync(sql, benutzer, adresse, ct);
        if (kennung is null)
        {
            return new Aufgabenleseergebnis.KeineSichtbareAufgabe(null, Lesemass(sql));
        }

        return await LiesGezaehltAsync(sql, benutzer, kennung, ct);
    }

    private async Task<Aufgabenleseergebnis> LiesGezaehltAsync(SqlVerbindung sql, AngemeldeterBenutzer benutzer, Aufgabenkennung kennung,
        CancellationToken ct)
    {
        sql.ZaehleGelieferteZeilen();
        var boards = await _plaetze.LiesSichtbareDerAufgabeAsync(sql, benutzer, kennung.Wert, ct);
        var siehtKeinBoardDerAufgabe = !boards.SiehtDieAufgabe;
        if (siehtKeinBoardDerAufgabe)
        {
            return new Aufgabenleseergebnis.KeineSichtbareAufgabe(kennung, Lesemass(sql));
        }

        var kopf = await _aufgaben.LiesKopfAsync(sql, benutzer, kennung, uhr.GetUtcNow(), ct);
        if (kopf is null)
        {
            return new Aufgabenleseergebnis.KeineSichtbareAufgabe(kennung, Lesemass(sql));
        }

        kopf = await MitSichtbarerQuelleAsync(sql, benutzer, kopf, ct);
        var zustaendige = await _aufgaben.LiesZustaendigeAsync(sql, kennung, ct);
        var felder = await _aufgaben.LiesFelderAsync(sql, kennung, boards, ct);
        var herkunft = await _aufgaben.LiesHerkunftAsync(sql, kennung, ct);
        var commits = await _aufgaben.LiesCommitsAsync(sql, kennung, ct);
        var signale = await _aufgaben.LiesSignaleAsync(sql, kennung, ct);
        var teilaufgaben = await _aufgaben.LiesTeilaufgabenAsync(sql, kennung, ct);
        var abhaengigkeiten = await _abhaengigkeiten.LiesAsync(sql, benutzer, kennung.Wert, ct);
        var befund = Ansichtenbefund.Keiner with { HatCommits = commits.Commitanzahl > 0 };
        var bild = new Aufgabenbild(kopf, zustaendige, herkunft, commits, signale, boards, Ansichtenliste.Rechne(befund), Bearbeitungsrecht.Gilt(benutzer, boards), felder, teilaufgaben, abhaengigkeiten);
        return new Aufgabenleseergebnis.AufgabeGelesen(bild, Lesemass(sql));
    }

    // Der Rückverweis erscheint nur, wenn der Leser ein nicht gelöschtes Board der Quelle sieht (der Superadmin immer; ADR-0056 Festlegung 7): dieselbe Frage wie
    // für jede Aufgabe, über dieselben Plätze. Ohne Ausgliederung kostet das keine Abfrage; sonst eine.
    private async Task<Aufgabenkopf> MitSichtbarerQuelleAsync(SqlVerbindung sql, AngemeldeterBenutzer benutzer, Aufgabenkopf kopf, CancellationToken ct)
    {
        if (kopf.Quelle is null || benutzer.IstSuperadmin)
        {
            return kopf;
        }

        var plaetze = await _plaetze.LiesSichtbareDerAufgabeAsync(sql, benutzer, kopf.Quelle.Kennung.Wert, ct);
        var siehtDieQuelle = plaetze.Platzanzahl > 0;
        if (siehtDieQuelle)
        {
            return kopf;
        }

        return kopf with { Quelle = null };
    }

    private static Lesemass Lesemass(SqlVerbindung sql) => new(sql.GelieferteAbfragen(), sql.GelieferteZeilen());
}
