using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anmelden;
using KanbanE.BL.Benutzer.Bremse;
using KanbanE.BL.Benutzer.Neusetzen;

namespace KanbanE.BL.Benutzerverwaltung.Passwortsetzen;

public sealed class PasswortSetzen(IPasswortsetzRepository repository, IPasswortverfahren passwort, Fehlversuchsbremse bremse, TimeProvider uhr)
{
    public async Task<Passwortsetzergebnis> SetzeAsync(AngemeldeterBenutzer aufrufer, string kuerzel, string neues, CancellationToken ct = default)
    {
        var darfBenutzerVerwalten = Instanzrecht.DarfBenutzerVerwalten(aufrufer);
        if (!darfBenutzerVerwalten)
        {
            return new Passwortsetzergebnis(Passwortsetzausgang.KeinRecht);
        }

        var regelverstoss = PruefeNeuesPasswort(neues);
        if (regelverstoss is not null)
        {
            return regelverstoss;
        }

        var ziel = await LiesZielAsync(kuerzel, ct);
        if (ziel is null)
        {
            return new Passwortsetzergebnis(Passwortsetzausgang.Unbekannt);
        }

        // Das Passwort des Superadmin ändert nur er selbst (mit dem bisherigen) oder der Notweg am Server (ADR-0043).
        if (ziel.IstSuperadmin)
        {
            return new Passwortsetzergebnis(Passwortsetzausgang.SuperadminNurNotweg);
        }

        if (ziel.IstGeloescht)
        {
            return new Passwortsetzergebnis(Passwortsetzausgang.Geloescht);
        }

        var setzung = new Passwortsetzung(ziel.BenutzerId, passwort.Hashe(neues), aufrufer.Id, uhr.GetUtcNow());
        var beendet = await repository.SetzePasswortUndBeendeSitzungenAsync(setzung, ct);
        // Zeilen werden nie entfernt: schreibt das UPDATE nichts, wurde das Ziel nach dem Lesen gelöscht.
        if (beendet is not int anzahl)
        {
            return new Passwortsetzergebnis(Passwortsetzausgang.Geloescht);
        }

        bremse.SetzeZurueck(Zaehlschluessel.AusBenutzer(ziel.BenutzerId));
        return new Passwortsetzergebnis(Passwortsetzausgang.Gesetzt, anzahl);
    }

    private static Passwortsetzergebnis? PruefeNeuesPasswort(string neues)
    {
        return Passwortregel.Pruefe(neues) switch
        {
            Passwortpruefung.ZuKurz => new(Passwortsetzausgang.PasswortZuKurz),
            Passwortpruefung.ZuLang => new(Passwortsetzausgang.PasswortZuLang),
            Passwortpruefung.Gueltig => null,
            _ => throw new InvalidOperationException("Unbekannter Ausgang der Passwortregel.")
        };
    }

    private async Task<Passwortziel?> LiesZielAsync(string pfadwert, CancellationToken ct)
    {
        var kuerzel = Zielkuerzel.Aus(pfadwert);
        if (kuerzel is null)
        {
            return null;
        }

        return await repository.LiesZielAsync(kuerzel, ct);
    }
}
