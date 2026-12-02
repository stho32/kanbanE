using System.Text.Json;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Bremse;
using KanbanE.BL.Benutzer.Keys;
using KanbanE.BL.Benutzer.Stilllegung;
using KanbanE.BL.Boards.Rechte.Verwaltung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Personen;

namespace KanbanE.BL.Benutzerverwaltung.Loeschen;

// Löschen ist Stilllegen (ADR-0043): Zugang, Keys, Rechte und Person enden in einer Transaktion, die Zeile bleibt für die Spur.
public sealed class BenutzerLoeschen
{
    private const string EreignisartGeloescht = "benutzer.geloescht";

    private readonly string _verbindung;
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Fehlversuchsbremse _bremse;
    private readonly Loeschhaken _haken;
    private readonly SqlZugriff _sql = new();
    private readonly BenutzerRepository _benutzer;
    private readonly ApiKeyRepository _keys;
    private readonly AlleRechteEntziehen _rechte = new();
    private readonly PersonenRepository _personen = new();
    private readonly BenutzerEreignisRepository _verlauf = new();

    public BenutzerLoeschen(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler, Fehlversuchsbremse bremse)
        : this(verbindung, uhr, verteiler, bremse, Loeschhaken.Keiner)
    {
    }

    internal BenutzerLoeschen(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler, Fehlversuchsbremse bremse, Loeschhaken haken)
    {
        _verbindung = verbindung;
        _uhr = uhr;
        _verteiler = verteiler;
        _bremse = bremse;
        _haken = haken;
        _benutzer = new BenutzerRepository(verbindung);
        _keys = new ApiKeyRepository(verbindung);
    }

    public async Task<Loeschergebnis> LoescheAsync(AngemeldeterBenutzer aufrufer, string kuerzelImPfad, CancellationToken ct)
    {
        var darfBenutzerVerwalten = Instanzrecht.DarfBenutzerVerwalten(aufrufer);
        if (!darfBenutzerVerwalten)
        {
            return new Loeschergebnis.OhneVerwaltungsrecht();
        }

        var kuerzel = Zielkuerzel.Aus(kuerzelImPfad);
        if (kuerzel is null)
        {
            return new Loeschergebnis.Unbekannt();
        }

        var ausgang = await _sql.MitVerbindungAsync(_verbindung,
            sql => sql.InTransaktionAsync(tx => LoescheUnterSperreAsync(tx, aufrufer, kuerzel, ct), ct), ct);
        if (ausgang.BenutzerId is int geloeschterBenutzer)
        {
            await MeldeNachDemCommitAsync(geloeschterBenutzer, ausgang.Meldungen);
        }

        return ausgang.Ergebnis;
    }

    private async Task<Loeschausgang> LoescheUnterSperreAsync(SqlTransaktion tx, AngemeldeterBenutzer aufrufer, string kuerzel, CancellationToken ct)
    {
        var ziel = await _benutzer.SperreNachKuerzelAsync(tx, kuerzel, ct);
        await _haken.NachDemSchritt(Loeschschritt.Sperre);
        if (ziel is null)
        {
            return Abgewiesen(new Loeschergebnis.Unbekannt());
        }

        if (ziel.IstSuperadmin)
        {
            return Abgewiesen(new Loeschergebnis.SuperadminNichtLoeschbar());
        }

        if (ziel.IstGeloescht)
        {
            return Abgewiesen(new Loeschergebnis.BereitsGeloescht());
        }

        return await LegeStillAsync(tx, aufrufer, ziel, ct);
    }

    private async Task<Loeschausgang> LegeStillAsync(SqlTransaktion tx, AngemeldeterBenutzer aufrufer, Loeschziel ziel, CancellationToken ct)
    {
        var jetzt = _uhr.GetUtcNow();
        var beendeteSitzungen = await _benutzer.BeendeAlleSitzungenAsync(tx, ziel.Id, ct);
        await _haken.NachDemSchritt(Loeschschritt.Sitzungen);
        var widerrufeneKeys = await _keys.WiderrufeAlleAsync(tx, ziel.Id, jetzt, ct);
        await _haken.NachDemSchritt(Loeschschritt.Keys);
        var entzug = await _rechte.EntziehenAsync(tx, ziel.Id, aufrufer, jetzt, ct);
        await _haken.NachDemSchritt(Loeschschritt.Rechte);
        await _personen.StilllegenAsync(tx, ziel.PersonId, jetzt, ct);
        await _haken.NachDemSchritt(Loeschschritt.Person);
        await _benutzer.MarkiereGeloeschtAsync(tx, ziel.Id, jetzt, ct);
        await _haken.NachDemSchritt(Loeschschritt.Zeile);
        var folgen = new Loeschfolgen(beendeteSitzungen, widerrufeneKeys, entzug);
        await _verlauf.AnhaengenAsync(tx, EreignisartGeloescht, ziel.Id, aufrufer.Id, folgen.AlsEreigniswert(), jetzt, ct);
        await _haken.NachDemSchritt(Loeschschritt.Ereignis);
        return new Loeschausgang(new Loeschergebnis.Geloescht(ziel.Kuerzel, entzug.Verwaiste), ziel.Id, entzug.Meldungen);
    }

    private async Task MeldeNachDemCommitAsync(int benutzerId, IReadOnlyList<GeschriebenesEreignis> meldungen)
    {
        _bremse.SetzeZurueck(Zaehlschluessel.AusBenutzer(benutzerId));
        foreach (var meldung in meldungen)
        {
            await _verteiler.MeldenAsync(meldung);
        }
    }

    private static Loeschausgang Abgewiesen(Loeschergebnis ergebnis) => new(ergebnis, null, []);

    private sealed record Loeschausgang(Loeschergebnis Ergebnis, int? BenutzerId, IReadOnlyList<GeschriebenesEreignis> Meldungen);

    // Der Verlauf nennt Zahlen und Boards per Primärschlüssel, nie Anmeldename, Name oder Hash (Betreiber-Regel 2026-12-02).
    private sealed record Loeschfolgen(int BeendeteSitzungen, int WiderrufeneKeys, Rechteentzug Entzug)
    {
        public string AlsEreigniswert()
        {
            var verwaisteBoardIds = new List<int>(Entzug.Verwaiste.Anzahl);
            foreach (var board in Entzug.Verwaiste)
            {
                verwaisteBoardIds.Add(board.Id);
            }

            return JsonSerializer.Serialize(new
            {
                beendeteSitzungen = BeendeteSitzungen,
                widerrufeneKeys = WiderrufeneKeys,
                entzogeneRechte = Entzug.AnzahlEntzogen,
                verwaisteBoardIds
            });
        }
    }
}
