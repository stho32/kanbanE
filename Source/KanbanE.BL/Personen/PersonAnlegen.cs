using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Personen;

public sealed class PersonAnlegen(string verbindungszeichenfolge, TimeProvider uhr)
{
    private readonly PersonenRepository _repository = new();
    private readonly SqlZugriff _sql = new();

    public async Task<Personenanlage> AnlegenAsync(AngemeldeterBenutzer aufrufer, Personenrohangaben roh, CancellationToken ct)
    {
        var (angaben, fehlercode) = Personenangabenregel.Pruefe(roh);
        if (angaben is null)
        {
            return new Personenanlage.Ungueltig(fehlercode!);
        }

        var person = new NeuePerson(angaben.Kuerzel, angaben.Name, angaben.Art, uhr.GetUtcNow(), aufrufer.Id);
        var (ausgang, _) = await SpeichereAsync(person, ct);
        return ErgebnisAus(ausgang, angaben);
    }

    private Task<(Personenspeicherung Ausgang, int? Id)> SpeichereAsync(NeuePerson person, CancellationToken ct) =>
        _sql.MitVerbindungAsync(verbindungszeichenfolge, verbindung =>
            verbindung.InTransaktionAsync(transaktion => _repository.LegeUnterObergrenzeAnAsync(transaktion, person, ct), ct), ct);

    private static Personenanlage ErgebnisAus(Personenspeicherung ausgang, Personenangaben angaben) => ausgang switch
    {
        Personenspeicherung.Angelegt => new Personenanlage.Angelegt(angaben),
        Personenspeicherung.KuerzelVergeben => new Personenanlage.KuerzelVergeben(),
        Personenspeicherung.ZuViele => new Personenanlage.ZuViele(),
        _ => throw new ArgumentOutOfRangeException(nameof(ausgang), ausgang, "Unbekannter Ausgang der Personenspeicherung.")
    };
}
