using KanbanE.BL.Benutzer.Anmelden;
using KanbanE.BL.Start;

namespace KanbanE.BL.Benutzer.Notweg;

public sealed class SuperadminNotweg(IBenutzerRepository repository, IPasswortverfahren passwort, TimeProvider uhr)
{
    public async Task<Notwegausgang> SetzeNeuAsync(IPassworteingabe eingabe, string osBenutzer, CancellationToken ct = default)
    {
        for (var versuch = 1; versuch <= eingabe.MaximaleVersuche; versuch++)
        {
            ct.ThrowIfCancellationRequested();
            var paar = eingabe.Lies();
            var status = Pruefe(paar);
            if (status == Notwegstatus.Gesetzt && paar.Passwort is { } gueltig)
            {
                return await HasheUndSpeichereAsync(gueltig, osBenutzer, ct);
            }

            var keinWeitererVersuch = versuch == eingabe.MaximaleVersuche ||
                status is Notwegstatus.KeineEingabe or Notwegstatus.ZeileZuLang;
            if (keinWeitererVersuch)
            {
                return new Notwegausgang(status);
            }

            eingabe.MeldeFehlversuch(status);
        }

        throw new InvalidOperationException("Die Passworteingabe braucht mindestens einen Versuch.");
    }

    private async Task<Notwegausgang> HasheUndSpeichereAsync(string eingabe, string osBenutzer, CancellationToken ct)
    {
        Passworthash? hash = null;
        try
        {
            hash = passwort.Hashe(eingabe);
            return await SpeichereAsync(hash, osBenutzer, ct);
        }
        catch (Exception fehler) when (fehler is not OperationCanceledException)
        {
            if (hash is not null)
            {
                throw Startausgang.SchuetzeDiagnose(fehler, [eingabe, hash.Wert]);
            }

            throw Startausgang.SchuetzeDiagnose(fehler, [eingabe]);
        }
    }

    private static Notwegstatus Pruefe(Passwortpaar paar)
    {
        if (paar.IstZeileZuLang)
        {
            return Notwegstatus.ZeileZuLang;
        }

        var eingabeFehlt = paar.Passwort is null || paar.Wiederholung is null;
        if (eingabeFehlt)
        {
            return Notwegstatus.KeineEingabe;
        }

        var eingabenVerschieden = !string.Equals(paar.Passwort, paar.Wiederholung, StringComparison.Ordinal);
        if (eingabenVerschieden)
        {
            return Notwegstatus.EingabenVerschieden;
        }

        return Passwortregel.Pruefe(paar.Passwort!) switch
        {
            Passwortpruefung.ZuKurz => Notwegstatus.PasswortZuKurz,
            Passwortpruefung.ZuLang => Notwegstatus.PasswortZuLang,
            Passwortpruefung.Gueltig => Notwegstatus.Gesetzt,
            _ => throw new InvalidOperationException("Unbekanntes Ergebnis der Passwortregel.")
        };
    }

    private async Task<Notwegausgang> SpeichereAsync(Passworthash hash, string osBenutzer, CancellationToken ct)
    {
        var beendet = await repository.ErsetzeSuperadminPasswortAsync(hash, osBenutzer, uhr.GetUtcNow(), ct);
        if (beendet is int anzahl)
        {
            return new Notwegausgang(Notwegstatus.Gesetzt, anzahl);
        }

        return new Notwegausgang(Notwegstatus.KeinSuperadmin);
    }
}
