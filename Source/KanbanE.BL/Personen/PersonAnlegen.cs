using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Personen;

public sealed class PersonAnlegen(string verbindungszeichenfolge, TimeProvider uhr)
{
    private readonly PersonenRepository _repository = new();
    private readonly SqlZugriff _sql = new();

    public async Task<Personenanlage> AnlegenAsync(int aufrufenderBenutzerId, Personenrohangaben roh, CancellationToken ct)
    {
        var (angaben, fehlercode) = Personenangabenregel.Pruefe(roh);
        if (angaben is null)
        {
            return new Personenanlage.Ungueltig(fehlercode!);
        }

        var person = new NeuePerson(angaben.Kuerzel, angaben.Name, angaben.Art, uhr.GetUtcNow(), aufrufenderBenutzerId);
        var (ausgang, _) = await SpeichereAsync(person, ct);
        return ErgebnisAus(ausgang, angaben);
    }

    // Verletzt ein gleichzeitiger Schreiber das Register, bricht der Auslöser die Transaktion ab: gemeldet wird erst danach.
    private async Task<(Personenspeicherung Ausgang, int? Id)> SpeichereAsync(NeuePerson person, CancellationToken ct)
    {
        try
        {
            return await _sql.MitVerbindungAsync(verbindungszeichenfolge, verbindung =>
                verbindung.InTransaktionAsync(transaktion => _repository.LegeUnterObergrenzeAnAsync(transaktion, person, ct), ct), ct);
        }
        catch (SqlException fehler) when (Kuerzelverletzung.LiegtVor(fehler.Number, fehler.Message))
        {
            return (Personenspeicherung.KuerzelVergeben, null);
        }
    }

    private static Personenanlage ErgebnisAus(Personenspeicherung ausgang, Personenangaben angaben) => ausgang switch
    {
        Personenspeicherung.Angelegt => new Personenanlage.PersonAngelegt(angaben),
        Personenspeicherung.KuerzelVergeben => new Personenanlage.KuerzelVergeben(),
        Personenspeicherung.ZuViele => new Personenanlage.ZuViele(),
        _ => throw new ArgumentOutOfRangeException(nameof(ausgang), ausgang, "Unbekannter Ausgang der Personenspeicherung.")
    };
}
