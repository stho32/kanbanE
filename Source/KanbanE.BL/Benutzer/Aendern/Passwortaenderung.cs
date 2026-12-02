using KanbanE.BL.Benutzer.Anmelden;
using KanbanE.BL.Benutzer.Bremse;
using KanbanE.BL.Benutzer.Pruefplatz;

namespace KanbanE.BL.Benutzer.Aendern;

public sealed class Passwortaenderung(IPasswortaenderungsRepository repository, IPasswortverfahren passwort, Fehlversuchsbremse bremse,
    Pruefplatz.Pruefplatz pruefplatz, TimeProvider uhr)
{
    public async Task<Passwortaenderungsergebnis> AendernAsync(int benutzerId, string aktuellerIdHash, bool mussWechseln, string bisheriges,
        string neues, CancellationToken ct = default)
    {
        var regelverstoss = PruefeNeuesPasswort(neues);
        if (regelverstoss is not null)
        {
            return regelverstoss;
        }

        // Unter der Pflicht ist das vergebene Passwort als neues keines (R00039): ein Vergleich der beiden Eingaben,
        // vor Bremse und Hash, damit die Antwort nur von der Anfrage abhängt und nichts über das Gespeicherte verrät.
        var bleibtVergebenesPasswort = mussWechseln && string.Equals(bisheriges, neues, StringComparison.Ordinal);
        if (bleibtVergebenesPasswort)
        {
            return new Passwortaenderungsergebnis(Passwortaenderungsausgang.Unveraendert);
        }

        var entscheid = bremse.Buche(Zaehlschluessel.AusBenutzer(benutzerId));
        if (entscheid.IstGesperrt)
        {
            return new Passwortaenderungsergebnis(Passwortaenderungsausgang.Gesperrt, Wartezeit: entscheid.Wartezeit);
        }

        var buchung = entscheid.Buchung!;
        var istBisherigesZuLang = bisheriges.EnumerateRunes().Count() > Passwortregel.HoechstanzahlZeichen;
        if (istBisherigesZuLang)
        {
            return BisherigesFalsch(buchung);
        }

        var platz = await pruefplatz.BelegeOderNimmZurueckAsync(buchung, ct);
        if (platz is null)
        {
            return new Passwortaenderungsergebnis(Passwortaenderungsausgang.Ueberlastet);
        }

        using (platz)
        {
            return await AendereUnterDemPlatzAsync(buchung, benutzerId, aktuellerIdHash, mussWechseln, bisheriges, neues, ct);
        }
    }

    private async Task<Passwortaenderungsergebnis> AendereUnterDemPlatzAsync(Buchung buchung, int benutzerId, string aktuellerIdHash,
        bool mussWechseln, string bisheriges, string neues, CancellationToken ct)
    {
        var alt = await repository.LiesPasswortHashAsync(benutzerId, ct);
        if (alt is null)
        {
            return BisherigesFalsch(buchung);
        }

        if (!passwort.Stimmt(alt, bisheriges))
        {
            return BisherigesFalsch(buchung);
        }

        var neu = passwort.Hashe(neues);
        var pflichtwechsel = new Pflichtwechsel(mussWechseln, uhr.GetUtcNow());
        var beendet = await repository.AendereHashUndBeendeAndereSitzungenAsync(benutzerId, alt, neu, aktuellerIdHash, pflichtwechsel, ct);
        if (beendet is not int anzahl)
        {
            return BisherigesFalsch(buchung);
        }

        buchung.Erfolg();
        return new Passwortaenderungsergebnis(Passwortaenderungsausgang.Geaendert, anzahl);
    }

    private static Passwortaenderungsergebnis BisherigesFalsch(Buchung buchung)
    {
        var wartezeit = buchung.WartezeitNachFehlversuch;
        var begonnen = wartezeit is null ? null : new BegonneneWartezeit(buchung.Fehlversuche, wartezeit.Value);
        return new Passwortaenderungsergebnis(Passwortaenderungsausgang.BisherigesFalsch, Begonnen: begonnen);
    }

    private static Passwortaenderungsergebnis? PruefeNeuesPasswort(string neues)
    {
        return Passwortregel.Pruefe(neues) switch
        {
            Passwortpruefung.ZuKurz => new(Passwortaenderungsausgang.ZuKurz),
            Passwortpruefung.ZuLang => new(Passwortaenderungsausgang.ZuLang),
            Passwortpruefung.Gueltig => null,
            _ => throw new InvalidOperationException("Unbekannter Ausgang der Passwortregel.")
        };
    }
}
