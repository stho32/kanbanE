using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Nummernkreise;

public enum Praefixbestaetigung
{
    Gleich,
    Unveraenderlich,
    PraefixUngueltig,
    KreisUnbekannt,
    KeinRecht
}

// Ein Präfix ist nie änderbar (R00100 US-2): PUT /api/nummernkreise/{praefix} bestätigt nur, was schon dasteht. Reihenfolge: Recht → Pfad kann ein Kreis sein →
// Körper hat die Form → Kreis existiert → gleich oder nicht änderbar; der Vergleich ist ordinal (Angriffsmatrix I0025 P7, P12).
public sealed class NummernkreisPraefixBestaetigen(string verbindung)
{
    private readonly SqlZugriff _sql = new();
    private readonly NummernkreisRepository _nummernkreise = new();

    public async Task<(Praefixbestaetigung Ausgang, GlobalerNummernkreis? Kreis)> AusfuehrenAsync(AngemeldeterBenutzer benutzer, string praefixImPfad,
        string praefixImKoerper, CancellationToken ct = default)
    {
        var darfPflegen = Instanzrecht.DarfNummernkreisePflegen(benutzer);
        if (!darfPflegen)
        {
            return (Praefixbestaetigung.KeinRecht, null);
        }

        var kannDerPfadEinKreisSein = Nummernkreispraefix.IstGueltig(praefixImPfad);
        if (!kannDerPfadEinKreisSein)
        {
            return (Praefixbestaetigung.KreisUnbekannt, null);
        }

        var hatDerKoerperDieForm = Nummernkreispraefix.IstGueltig(praefixImKoerper);
        if (!hatDerKoerperDieForm)
        {
            return (Praefixbestaetigung.PraefixUngueltig, null);
        }

        var kreis = await _sql.MitVerbindungAsync(verbindung,
            sql => sql.InTransaktionAsync(tx => _nummernkreise.LiesGlobalenAsync(tx, praefixImPfad, ct), ct), ct);
        if (kreis is null)
        {
            return (Praefixbestaetigung.KreisUnbekannt, null);
        }

        var nenntDerKoerperDenselbenKreis = string.Equals(praefixImKoerper, kreis.Praefix, StringComparison.Ordinal);
        if (!nenntDerKoerperDenselbenKreis)
        {
            return (Praefixbestaetigung.Unveraenderlich, null);
        }

        return (Praefixbestaetigung.Gleich, kreis);
    }
}
