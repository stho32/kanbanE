namespace KanbanE.BL.Benutzer;

public sealed class Einrichtung
{
    private readonly IBenutzerRepository _repository;
    private readonly IZufall _zufall;
    private readonly TimeProvider _uhr;
    private readonly Passwort _passwort;
    private volatile bool _abgeschlossenIstGemerkt;

    public Einrichtung(IBenutzerRepository repository, IZufall zufall, TimeProvider uhr)
    {
        _repository = repository;
        _zufall = zufall;
        _uhr = uhr;
        _passwort = new Passwort(zufall);
    }

    public async Task<Einrichtungszustand> ZustandAsync(CancellationToken ct = default)
    {
        if (_abgeschlossenIstGemerkt)
        {
            return Einrichtungszustand.Abgeschlossen;
        }

        var superadminIstVorhanden = await _repository.IstSuperadminVorhandenAsync(ct);
        if (!superadminIstVorhanden)
        {
            return Einrichtungszustand.Offen;
        }

        _abgeschlossenIstGemerkt = true;
        return Einrichtungszustand.Abgeschlossen;
    }

    public async Task<Einrichtungsergebnis> SuperadminFestlegenAsync(string passwort, CancellationToken ct = default)
    {
        var zustand = await ZustandAsync(ct);
        if (zustand == Einrichtungszustand.Abgeschlossen)
        {
            return new Einrichtungsergebnis(Einrichtungsausgang.Abgeschlossen, null);
        }

        var pruefung = Passwortregel.Pruefe(passwort);
        if (pruefung != Passwortpruefung.Gueltig)
        {
            return new Einrichtungsergebnis(AusgangBeiRegelverstoss(pruefung), null);
        }

        var hash = _passwort.Hashe(passwort);
        var sitzung = Sitzungswert.StelleAus(_zufall.Bytes(Sitzungswert.ZufallInByte), _uhr.GetUtcNow());
        var gespeichert = await _repository.LegeSuperadminMitSitzungAnAsync(hash, sitzung, ct);
        _abgeschlossenIstGemerkt = true;
        if (gespeichert == Festlegeergebnis.Abgeschlossen)
        {
            return new Einrichtungsergebnis(Einrichtungsausgang.Abgeschlossen, null);
        }

        return new Einrichtungsergebnis(Einrichtungsausgang.Festgelegt, sitzung);
    }

    private static Einrichtungsausgang AusgangBeiRegelverstoss(Passwortpruefung pruefung)
    {
        switch (pruefung)
        {
            case Passwortpruefung.ZuKurz:
                return Einrichtungsausgang.PasswortZuKurz;
            case Passwortpruefung.ZuLang:
                return Einrichtungsausgang.PasswortZuLang;
            default:
                throw new ArgumentOutOfRangeException(nameof(pruefung), pruefung, "Kein Regelverstoß.");
        }
    }
}
