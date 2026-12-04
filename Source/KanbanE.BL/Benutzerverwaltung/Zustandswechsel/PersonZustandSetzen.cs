using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Personen;
using KanbanE.BL.Personen.Zustand;

namespace KanbanE.BL.Benutzerverwaltung.Zustandswechsel;

// Interactor der Interaction I0134: Ausweis, Zielzustand, Person unter Sperre, Regel, Wechsel und Ereignis in einer Transaktion.
// Der Zielzustand wird vor jeder Abfrage geprüft; ohne Sitzung ändert sich nie etwas, auch nicht für einen Key des Superadmins.
public sealed class PersonZustandSetzen
{
    private readonly string _verbindung;
    private readonly TimeProvider _uhr;
    private readonly Zustandshaken _haken;
    private readonly SqlZugriff _sql = new();
    private readonly PersonenRepository _personen = new();

    public PersonZustandSetzen(string verbindung, TimeProvider uhr)
        : this(verbindung, uhr, Zustandshaken.Keiner)
    {
    }

    internal PersonZustandSetzen(string verbindung, TimeProvider uhr, Zustandshaken haken)
    {
        _verbindung = verbindung;
        _uhr = uhr;
        _haken = haken;
    }

    public async Task<Zustandssetzung> AusfuehrenAsync(AngemeldeterBenutzer aufrufer, string kuerzel, string? zielzustand, CancellationToken ct)
    {
        var darfZustandAendern = Instanzrecht.DarfPersonenzustandAendern(aufrufer);
        if (!darfZustandAendern)
        {
            return new Zustandssetzung.KeinRecht();
        }

        var ziel = Zustandsregel.LiesZiel(zielzustand);
        if (ziel is not Personenzustand gewuenschterZustand)
        {
            return new Zustandssetzung.Ungueltig();
        }

        return await _sql.MitVerbindungAsync(_verbindung,
            sql => sql.InTransaktionAsync(tx => SetzeUnterSperreAsync(tx, aufrufer, kuerzel, gewuenschterZustand, ct), ct), ct);
    }

    private async Task<Zustandssetzung> SetzeUnterSperreAsync(SqlTransaktion tx, AngemeldeterBenutzer aufrufer, string kuerzel,
        Personenzustand ziel, CancellationToken ct)
    {
        var person = await _personen.SperreNachKuerzelAsync(tx, kuerzel, ct);
        await _haken.NachDemSperren();
        if (person is null)
        {
            return new Zustandssetzung.Unbekannt();
        }

        var entscheid = Zustandsregel.Entscheide(Instanzrecht.DarfMenschenStilllegen(aufrufer), person, ziel);
        if (entscheid == Zustandsentscheid.Setzen)
        {
            return await WechsleAsync(tx, aufrufer.Id, person, ziel, ct);
        }

        return Abweisung(entscheid, person);
    }

    private static Zustandssetzung Abweisung(Zustandsentscheid entscheid, Personenmerkmale person) => entscheid switch
    {
        Zustandsentscheid.Unveraendert => new Zustandssetzung.Unveraendert(person),
        Zustandsentscheid.KeinRecht => new Zustandssetzung.KeinRecht(),
        Zustandsentscheid.HatBenutzer => new Zustandssetzung.HatBenutzer(),
        Zustandsentscheid.BenutzerGeloescht => new Zustandssetzung.BenutzerGeloescht(),
        _ => throw new ArgumentOutOfRangeException(nameof(entscheid), entscheid, "Unbekannter Entscheid der Zustandsregel.")
    };

    // Das Ereignis hängt an der geänderten Zeile: eine Zeile, die schon im Zielzustand stand, ändert nichts und hinterlässt nichts.
    private async Task<Zustandssetzung> WechsleAsync(SqlTransaktion tx, int handelnderBenutzerId, Personenmerkmale person, Personenzustand ziel,
        CancellationToken ct)
    {
        var jetzt = _uhr.GetUtcNow();
        var nachher = person with { Zustand = ziel };
        var wurdeGeaendert = await SchreibeZustandAsync(tx, person.Id, ziel, jetzt, ct);
        if (!wurdeGeaendert)
        {
            return new Zustandssetzung.Unveraendert(nachher);
        }

        await _personen.HaengeEreignisAnAsync(tx, person.Id, ziel, handelnderBenutzerId, jetzt, ct);
        return new Zustandssetzung.Gesetzt(nachher);
    }

    private Task<bool> SchreibeZustandAsync(SqlTransaktion tx, int personId, Personenzustand ziel, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        if (ziel == Personenzustand.Stillgelegt)
        {
            return _personen.StilllegenAsync(tx, personId, zeitpunkt, ct);
        }

        return _personen.ZurueckholenAsync(tx, personId, ct);
    }
}
