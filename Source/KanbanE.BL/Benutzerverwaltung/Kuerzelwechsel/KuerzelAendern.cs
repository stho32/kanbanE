using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Personen;
using KanbanE.BL.Personen.Kuerzelwechsel;

namespace KanbanE.BL.Benutzerverwaltung.Kuerzelwechsel;

// Reihenfolge: Recht vor jeder Abfrage, dann Person, Stand, neues Kürzel, Vergabe, Bestätigung, Schreiben.
public sealed class KuerzelAendern
{
    private readonly string _verbindung;
    private readonly TimeProvider _uhr;
    private readonly Kuerzelwechselhaken _haken;
    private readonly SqlZugriff _sql = new();
    private readonly KuerzelwechselRepository _wechsel = new();
    private readonly PersonenRepository _personen = new();

    public KuerzelAendern(string verbindung, TimeProvider uhr)
        : this(verbindung, uhr, Kuerzelwechselhaken.Keiner)
    {
    }

    internal KuerzelAendern(string verbindung, TimeProvider uhr, Kuerzelwechselhaken haken)
    {
        _verbindung = verbindung;
        _uhr = uhr;
        _haken = haken;
    }

    // Zählen schreibt nichts: ohne Schreibsperre, damit kein Anlegen darauf wartet; die Sperre nimmt erst der Wechsel.
    public Task<Kuerzelaenderung> LiesFolgenAsync(AngemeldeterBenutzer aufrufer, string kuerzel, string neu, CancellationToken ct) =>
        FuehreAusAsync(aufrufer, kuerzel, neu, mitSperre: false, null, (tx, ziel) => ZaehleAsync(tx, ziel, ct), ct);

    public Task<Kuerzelaenderung> AendereAsync(AngemeldeterBenutzer aufrufer, string kuerzel, string neu, bool bestaetigt,
        CancellationToken ct, string? erwarteterStand = null) =>
        FuehreAusAsync(aufrufer, kuerzel, neu, mitSperre: true, erwarteterStand,
            (tx, ziel) => WechsleBestaetigtAsync(tx, ziel, neu, bestaetigt, aufrufer.Id, ct), ct);

    private async Task<Kuerzelaenderung> FuehreAusAsync(AngemeldeterBenutzer aufrufer, string kuerzel, string neu, bool mitSperre,
        string? erwarteterStand, Func<SqlTransaktion, Kuerzelziel, Task<Kuerzelaenderung>> schritt, CancellationToken ct)
    {
        var darfKuerzelAendern = Instanzrecht.DarfKuerzelAendern(aufrufer);
        if (!darfKuerzelAendern)
        {
            return new Kuerzelaenderung.OhneKuerzelrecht();
        }

        var pruefung = Kuerzelwechselregel.Pruefe(kuerzel, neu);
        if (pruefung == Kuerzelwechselpruefung.AltesUnbekannt)
        {
            return new Kuerzelaenderung.PersonUnbekannt();
        }

        try
        {
            return await _sql.MitVerbindungAsync(_verbindung,
                sql => sql.InTransaktionAsync(tx => PruefeAsync(tx, kuerzel, neu, pruefung, mitSperre, erwarteterStand, schritt, ct), ct), ct);
        }
        catch (SchluesselBereitsVergebenException)
        {
            return new Kuerzelaenderung.NeuesVergeben();
        }
    }

    private async Task<Kuerzelaenderung> PruefeAsync(SqlTransaktion tx, string kuerzel, string neu, Kuerzelwechselpruefung pruefung, bool mitSperre,
        string? erwarteterStand, Func<SqlTransaktion, Kuerzelziel, Task<Kuerzelaenderung>> schritt, CancellationToken ct)
    {
        if (mitSperre)
        {
            await _haken.WarteVorDerSperreAsync();
            await _personen.SperreAnlagenAsync(tx, ct);
        }

        var ziel = mitSperre ? await _wechsel.SperreZielAsync(tx, kuerzel, ct) : await _wechsel.LiesZielAsync(tx, kuerzel, ct);
        if (ziel is null)
        {
            return new Kuerzelaenderung.PersonUnbekannt();
        }

        var hatAnderenStand = erwarteterStand is not null && erwarteterStand != StandVon(ziel.PersonId);
        if (hatAnderenStand)
        {
            return new Kuerzelaenderung.Ausgetauscht();
        }

        var abweisung = AbweisungDesNeuen(pruefung);
        if (abweisung is not null)
        {
            return abweisung;
        }

        var istVergeben = mitSperre ? await _personen.IstKuerzelVergebenUnterSperreAsync(tx, neu, ct) : await _personen.IstKuerzelVergebenAsync(tx, neu, ct);
        if (istVergeben)
        {
            return new Kuerzelaenderung.NeuesVergeben();
        }

        return await schritt(tx, ziel);
    }

    private static Kuerzelaenderung? AbweisungDesNeuen(Kuerzelwechselpruefung pruefung) => pruefung switch
    {
        Kuerzelwechselpruefung.Gueltig => null,
        Kuerzelwechselpruefung.NeuesUngueltig => new Kuerzelaenderung.NeuesUngueltig(),
        Kuerzelwechselpruefung.NeuesGleichAltes => new Kuerzelaenderung.NeuesGleichAltes(),
        _ => throw new ArgumentOutOfRangeException(nameof(pruefung), pruefung, "Unbekannter Ausgang der Prüfung des neuen Kürzels.")
    };

    private async Task<Kuerzelaenderung> ZaehleAsync(SqlTransaktion tx, Kuerzelziel ziel, CancellationToken ct)
    {
        await _haken.WarteVorDemZaehlenAsync();
        var folgen = await _wechsel.ZaehleFolgenAsync(tx, ziel, ct);
        return new Kuerzelaenderung.FolgenGezaehlt(folgen, StandVon(ziel.PersonId));
    }

    private static string StandVon(int personId) => FormattableString.Invariant($"\"person-{personId}\"");

    private async Task<Kuerzelaenderung> WechsleBestaetigtAsync(SqlTransaktion tx, Kuerzelziel ziel, string neu, bool bestaetigt, int handelnderBenutzerId,
        CancellationToken ct)
    {
        if (!bestaetigt)
        {
            return new Kuerzelaenderung.Unbestaetigt();
        }

        await _haken.VorDemSchreiben();
        await _wechsel.WechsleAsync(tx, ziel, neu, handelnderBenutzerId, _uhr.GetUtcNow(), ct);
        return new Kuerzelaenderung.Gewechselt(neu, ziel.Name, ziel.PersonId, ziel.BenutzerId);
    }
}
