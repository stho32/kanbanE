using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anmelden;
using KanbanE.BL.Benutzer.Anmeldungseinrichten;
using KanbanE.BL.Benutzer.Bremse;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Personen;
using KanbanE.BL.Personen.Zustand;

namespace KanbanE.BL.Benutzerverwaltung.Anmeldungseinrichten;

// Interactor der Interaction I0206: Recht, Form, Vorprüfung ohne Sperre, ein Hash, dann Prüfung unter der Sperre der Person, Anlage und Ereignis
// in einer Transaktion. Die Vorprüfung entscheidet nichts; sie verhindert nur den Hash für einen sicheren 404/409. Kein Wurf über die Grenze
// außer einer unerwarteten Datenbankverletzung.
public sealed class AnmeldungEinrichten
{
    private const string AnmeldenameVergeben = "benutzer.anmeldename-vergeben";
    private const string HatBenutzer = "person.hat-benutzer";

    private readonly string _verbindung;
    private readonly IPasswortverfahren _passwort;
    private readonly Fehlversuchsbremse _bremse;
    private readonly TimeProvider _uhr;
    private readonly Anmeldungshaken _haken;
    private readonly SqlZugriff _sql = new();
    private readonly PersonenRepository _personen = new();
    private readonly BenutzerRepository _benutzer;

    public AnmeldungEinrichten(string verbindung, IPasswortverfahren passwort, Fehlversuchsbremse bremse, TimeProvider uhr)
        : this(verbindung, passwort, bremse, uhr, Anmeldungshaken.Keiner)
    {
    }

    internal AnmeldungEinrichten(string verbindung, IPasswortverfahren passwort, Fehlversuchsbremse bremse, TimeProvider uhr, Anmeldungshaken haken)
    {
        _verbindung = verbindung;
        _passwort = passwort;
        _bremse = bremse;
        _uhr = uhr;
        _haken = haken;
        _benutzer = new BenutzerRepository(verbindung);
    }

    public async Task<Anmeldungseinrichtung> AusfuehrenAsync(AngemeldeterBenutzer aufrufer, string kuerzel, string anmeldename, string passwort,
        CancellationToken ct)
    {
        var darfEinrichten = Instanzrecht.DarfAnmeldungEinrichten(aufrufer);
        if (!darfEinrichten)
        {
            return new Anmeldungseinrichtung.KeinRecht();
        }

        var pruefung = Anmeldungsangabenregel.Pruefe(anmeldename, passwort);
        if (pruefung.Angaben is not Anmeldungsangaben angaben)
        {
            return new Anmeldungseinrichtung.Ungueltig(pruefung.Fehlercode!);
        }

        var abweisung = await VorpruefeAsync(kuerzel, ct);
        if (abweisung is not null)
        {
            return abweisung;
        }

        var hash = _passwort.Hashe(angaben.Passwort);
        await _haken.NachDerVorpruefung();
        var ergebnis = await _sql.MitVerbindungAsync(_verbindung,
            sql => sql.InTransaktionAsync(tx => RichteUnterSperreEinAsync(tx, aufrufer, kuerzel, angaben.Anmeldename, hash, ct), ct), ct);
        if (ergebnis is Anmeldungseinrichtung.Eingerichtet eingerichtet)
        {
            SetzeBremseZurueck(eingerichtet);
        }

        return ergebnis;
    }

    private Task<Anmeldungseinrichtung?> VorpruefeAsync(string kuerzel, CancellationToken ct) =>
        _sql.MitVerbindungAsync(_verbindung, sql => sql.InTransaktionAsync(async tx =>
        {
            var person = await _personen.LiesOhneSperreNachKuerzelAsync(tx, kuerzel, ct);
            return Abweisung(person);
        }, ct), ct);

    private async Task<Anmeldungseinrichtung> RichteUnterSperreEinAsync(SqlTransaktion tx, AngemeldeterBenutzer aufrufer, string kuerzel, string anmeldename,
        Passworthash hash, CancellationToken ct)
    {
        var person = await _personen.SperreFuerAnmeldungAsync(tx, kuerzel, ct);
        await _haken.NachDemSperren();
        var abweisung = Abweisung(person);
        if (abweisung is not null)
        {
            return abweisung;
        }

        var neu = new NeueAnmeldung(person!.Id, anmeldename, hash, aufrufer.Id, _uhr.GetUtcNow());
        var anlage = await _benutzer.RichteAnmeldungEinAsync(tx, neu, ct);
        return anlage switch
        {
            Anmeldungsanlage.Angelegt angelegt => new Anmeldungseinrichtung.Eingerichtet(kuerzel, anmeldename, angelegt.BenutzerId, person.Id),
            Anmeldungsanlage.AnmeldenameVergeben => new Anmeldungseinrichtung.Abgewiesen(AnmeldenameVergeben),
            Anmeldungsanlage.HatBenutzer => new Anmeldungseinrichtung.Abgewiesen(HatBenutzer),
            _ => throw new InvalidOperationException("Unbekannter Ausgang der Anlage einer Anmeldung.")
        };
    }

    // Eine Abweisung aus den Merkmalen der Person; null heißt: einrichten.
    private static Anmeldungseinrichtung? Abweisung(Personenmerkmale? person)
    {
        if (person is null)
        {
            return new Anmeldungseinrichtung.Unbekannt();
        }

        var entscheid = Anmeldungseinrichtungsregel.Entscheide(person);
        if (entscheid == Anmeldungseinrichtungsentscheid.Einrichten)
        {
            return null;
        }

        return new Anmeldungseinrichtung.Abgewiesen(Anmeldungseinrichtungsregel.Fehlercode(entscheid));
    }

    // Die Fehlversuche galten einem Namen, den es noch nicht gab (oder einem anderen Benutzer): mit der Anmeldung beginnt der Zähler neu.
    private void SetzeBremseZurueck(Anmeldungseinrichtung.Eingerichtet eingerichtet)
    {
        _bremse.SetzeZurueck(Zaehlschluessel.AusBenutzer(eingerichtet.BenutzerId));
        _bremse.SetzeZurueck(Anmeldeschluessel.Aus(null, eingerichtet.Anmeldename));
    }
}
