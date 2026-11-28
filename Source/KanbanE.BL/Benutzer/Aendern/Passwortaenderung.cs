using KanbanE.BL.Benutzer.Anmelden;

namespace KanbanE.BL.Benutzer.Aendern;

public sealed class Passwortaenderung(IPasswortaenderungsRepository repository, IPasswortverfahren passwort)
{
    private static readonly Passwortaenderungsergebnis BisherigesFalsch = new(Passwortaenderungsausgang.BisherigesFalsch);

    public async Task<Passwortaenderungsergebnis> AendernAsync(int benutzerId, string aktuellerIdHash, string bisheriges, string neues, CancellationToken ct = default)
    {
        var regelverstoss = PruefeLaengen(bisheriges, neues);
        if (regelverstoss is not null)
        {
            return regelverstoss;
        }

        var alt = await repository.LiesPasswortHashAsync(benutzerId, ct);
        if (alt is null)
        {
            return BisherigesFalsch;
        }

        if (!passwort.Stimmt(alt, bisheriges))
        {
            return BisherigesFalsch;
        }

        var neu = passwort.Hashe(neues);
        var beendet = await repository.AendereHashUndBeendeAndereSitzungenAsync(benutzerId, alt, neu, aktuellerIdHash, ct);
        if (beendet is int anzahl)
        {
            return new Passwortaenderungsergebnis(Passwortaenderungsausgang.Geaendert, anzahl);
        }

        return BisherigesFalsch;
    }

    private static Passwortaenderungsergebnis? PruefeLaengen(string bisheriges, string neues)
    {
        return Passwortregel.Pruefe(neues) switch
        {
            Passwortpruefung.ZuKurz => new(Passwortaenderungsausgang.ZuKurz),
            Passwortpruefung.ZuLang => new(Passwortaenderungsausgang.ZuLang),
            Passwortpruefung.Gueltig => PruefeHoechstlaengeDesBisherigen(bisheriges),
            _ => throw new InvalidOperationException("Unbekannter Ausgang der Passwortregel.")
        };
    }

    private static Passwortaenderungsergebnis? PruefeHoechstlaengeDesBisherigen(string bisheriges)
    {
        var istZuLang = bisheriges.EnumerateRunes().Count() > Passwortregel.HoechstanzahlZeichen;
        if (istZuLang)
        {
            return BisherigesFalsch;
        }

        return null;
    }
}
