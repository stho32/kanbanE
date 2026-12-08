using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;
using Serilog;

namespace KanbanE.BL.Nummernkreise;

// Legt einen globalen Nummernkreis an: Recht → Form → eine Transaktion (R00100, ADR-0061). Eine Abweisung wegen Recht oder Form berührt die Datenbank nicht;
// ihre Protokollzeile schreibt der Weg, die Anlegezeile nennt nur das gültige Präfix und die Benutzer-Id.
public sealed class NummernkreisAnlegen(string verbindung, ILogger protokoll)
{
    private readonly SqlZugriff _sql = new();
    private readonly NummernkreisRepository _nummernkreise = new();

    public async Task<Nummernkreisanlage> AusfuehrenAsync(AngemeldeterBenutzer benutzer, string praefix, CancellationToken ct = default)
    {
        var darfPflegen = Instanzrecht.DarfNummernkreisePflegen(benutzer);
        if (!darfPflegen)
        {
            return new Nummernkreisanlage(Nummernkreisanlageausgang.KeinRecht, null);
        }

        var istGueltig = Nummernkreispraefix.IstGueltig(praefix);
        if (!istGueltig)
        {
            return new Nummernkreisanlage(Nummernkreisanlageausgang.PraefixUngueltig, null);
        }

        try
        {
            var kreis = await _sql.MitVerbindungAsync(verbindung,
                sql => sql.InTransaktionAsync(tx => _nummernkreise.GlobalenAnlegenAsync(tx, praefix, ct), ct), ct);
            protokoll.Information("nummernkreis.angelegt praefix={Praefix} benutzerId={BenutzerId}", kreis.Praefix, benutzer.Id);
            return new Nummernkreisanlage(Nummernkreisanlageausgang.Angelegt, kreis);
        }
        catch (SchluesselBereitsVergebenException)
        {
            return new Nummernkreisanlage(Nummernkreisanlageausgang.PraefixVergeben, null);
        }
    }
}
