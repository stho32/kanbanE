using KanbanE.BL.Benutzer.Anmelden;

namespace KanbanE.BL.Benutzer.Anlegen;

public sealed class BenutzerAnlegen
{
    private readonly IBenutzerRepository _repository;
    private readonly IPasswortverfahren _passwort;
    private readonly TimeProvider _uhr;

    public BenutzerAnlegen(IBenutzerRepository repository, IPasswortverfahren passwort, TimeProvider uhr)
    {
        _repository = repository;
        _passwort = passwort;
        _uhr = uhr;
    }

    public async Task<Anlegeergebnis> AnlegenAsync(AngemeldeterBenutzer aufrufer, Benutzerrohangaben rohangaben, CancellationToken ct = default)
    {
        var darfBenutzerVerwalten = Instanzrecht.DarfBenutzerVerwalten(aufrufer);
        if (!darfBenutzerVerwalten)
        {
            return Anlegeergebnis.KeinRecht;
        }

        var pruefung = Benutzerangabenregel.Pruefe(rohangaben);
        if (pruefung.Angaben is null)
        {
            return Anlegeergebnis.Ungueltig(pruefung.Fehlercode!);
        }

        var hash = _passwort.Hashe(rohangaben.Passwort);
        var neuerBenutzer = new NeuerBenutzer(pruefung.Angaben, hash, aufrufer.Id, _uhr.GetUtcNow());
        var ausgang = await _repository.LegeBenutzerMitPersonAnAsync(neuerBenutzer, ct);
        return ErgebnisAus(ausgang, pruefung.Angaben);
    }

    private static Anlegeergebnis ErgebnisAus(Anlegeausgang ausgang, Benutzerangaben angaben)
    {
        switch (ausgang)
        {
            case Anlegeausgang.BenutzerAngelegt:
                return Anlegeergebnis.ErfolgMit(angaben);
            case Anlegeausgang.KuerzelVergeben:
                return Anlegeergebnis.KuerzelVergeben;
            case Anlegeausgang.AnmeldenameVergeben:
                return Anlegeergebnis.AnmeldenameVergeben;
            default:
                throw new ArgumentOutOfRangeException(nameof(ausgang), ausgang, "Das Repository liefert nur BenutzerAngelegt oder einen vergebenen Schlüssel.");
        }
    }
}
