using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Fremdtext;
using KanbanE.BL.Klassenvorgabe;
using Microsoft.Data.SqlClient;
using Serilog;

namespace KanbanE.BL.Aufgaben.Sammeln;

// Interactor der Interaction I0036 (A00153): Felder vieler Aufgaben in einem Aufruf ändern, alles oder nichts. Reihenfolge nach ADR-0098 Entscheidung 4: Tür und Zählung
// (vor jeder Datenbank), Form aller Einträge, doppelte Aufgabe, dann eine Transaktion — Scheiben aufsteigend sperren, je Eintrag in Anfragereihenfolge 404, 403, 409, Klasse,
// mengenweise schreiben —, nach dem Commit je Board eine Meldung. Die Entscheidung je Eintrag ist die des Einzelwegs.
public sealed class AufgabenGesammeltAendern
{
    private const string Meldungsart = "aufgaben.geaendert";
    private const int VerklemmungsOpfer = 1205;

    private readonly string _verbindung;
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Sammelhaken _haken;
    private readonly SqlZugriff _sql = new();
    private readonly AufgabenRepository _aufgaben = new();
    private readonly PlatzRepository _plaetze = new();
    private readonly KlassenwahlRepository _klassen = new();
    private readonly EreignisRepository _ereignisse = new();

    public AufgabenGesammeltAendern(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler) : this(verbindung, uhr, verteiler, Sammelhaken.Keine) { }

    internal AufgabenGesammeltAendern(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler, Sammelhaken haken)
    {
        _verbindung = verbindung;
        _uhr = uhr;
        _verteiler = verteiler;
        _haken = haken;
    }

    public async Task<Sammelaenderungsergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, byte[] koerper, CancellationToken ct = default)
    {
        var istText = Jsonkoerper.IstTextgueltig(koerper);
        if (!istText)
        {
            return new Sammelaenderungsergebnis.AnfrageUngueltig();
        }

        var gezaehlt = Sammelzaehlung.Zaehle(koerper, "aenderungen");
        var form = gezaehlt switch
        {
            Sammelzaehlergebnis.Gezaehlt => Sammelform.Pruefe(koerper),
            _ => null
        };
        var abgewiesen = Abweisung(gezaehlt, form);
        if (abgewiesen is not null)
        {
            return abgewiesen;
        }

        var eintraege = ((Sammelformergebnis.Geprueft)form!).Eintraege;
        var jetzt = _uhr.GetUtcNow();
        var schreibung = await SchreibeMitWiederholungAsync(benutzer, eintraege, jetzt, ct);
        foreach (var meldung in schreibung.Meldungen)
        {
            await _verteiler.MeldenAsync(meldung);
        }

        return schreibung.Ergebnis;
    }

    // Wird der Aufruf Opfer einer Verklemmung der Datenbank (1205), ist nichts geschrieben: er läuft genau einmal von vorn, mit neuer Verbindung und neuer Transaktion und nach einer
    // kurzen, zufälligen Pause, damit die beiden Gegner nicht im Gleichschritt wieder aufeinandertreffen. Wird auch er Opfer, ist das Ergebnis Konflikt (409), nie eine Ausnahme.
    private async Task<Sammelschreibung> SchreibeMitWiederholungAsync(AngemeldeterBenutzer benutzer, IReadOnlyList<Sammeleintrag> eintraege, DateTimeOffset jetzt, CancellationToken ct)
    {
        try
        {
            return await VersuchAsync(benutzer, eintraege, jetzt, ct);
        }
        catch (SqlException fehler) when (fehler.Number == VerklemmungsOpfer)
        {
            Log.Warning("sammel.verklemmt versuch={Versuch} eintraege={Eintraege}", 1, eintraege.Count);
        }

        await Task.Delay(Random.Shared.Next(10, 60), ct);
        try
        {
            return await VersuchAsync(benutzer, eintraege, jetzt, ct);
        }
        catch (SqlException fehler) when (fehler.Number == VerklemmungsOpfer)
        {
            Log.Warning("sammel.verklemmt versuch={Versuch} eintraege={Eintraege}", 2, eintraege.Count);
            return Sammelschreibung.Ohne(new Sammelaenderungsergebnis.Konflikt());
        }
    }

    private Task<Sammelschreibung> VersuchAsync(AngemeldeterBenutzer benutzer, IReadOnlyList<Sammeleintrag> eintraege, DateTimeOffset jetzt, CancellationToken ct) =>
        _sql.MitVerbindungAsync(_verbindung, sql => sql.InTransaktionAsync(tx => SchreibeAsync(tx, benutzer, eintraege, jetzt, ct), ct), ct);

    // Was ohne Datenbank feststeht: null heißt „weiter zur Transaktion“.
    private static Sammelaenderungsergebnis? Abweisung(Sammelzaehlergebnis gezaehlt, Sammelformergebnis? form) => (gezaehlt, form) switch
    {
        (Sammelzaehlergebnis.ZuViele, _) => new Sammelaenderungsergebnis.ZuViele(),
        (Sammelzaehlergebnis.Leer, _) => new Sammelaenderungsergebnis.Leer(),
        (Sammelzaehlergebnis.Ungueltig, _) => new Sammelaenderungsergebnis.AnfrageUngueltig(),
        (_, Sammelformergebnis.WurzelUngueltig) => new Sammelaenderungsergebnis.AnfrageUngueltig(),
        (_, Sammelformergebnis.EintragFalsch falsch) => new Sammelaenderungsergebnis.EintragUngueltig(falsch.Index, falsch.Code),
        (_, Sammelformergebnis.Doppelt doppelt) => new Sammelaenderungsergebnis.Doppelt(doppelt.Index),
        _ => null
    };

    private async Task<Sammelschreibung> SchreibeAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, IReadOnlyList<Sammeleintrag> eintraege, DateTimeOffset jetzt,
        CancellationToken ct)
    {
        var kennungen = eintraege.Select(eintrag => eintrag.Aufgabe).ToArray();
        var staende = new Dictionary<Guid, GesperrterAufgabenstand>(kennungen.Length);
        foreach (var scheibe in Sammelreihenfolge.Aufsteigend(kennungen))
        {
            foreach (var gesperrt in await _aufgaben.SperreStaendeAsync(tx, scheibe, ct))
            {
                staende[gesperrt.Id] = gesperrt.Stand;
            }
        }

        var mitBeschreibung = eintraege.Where(eintrag => eintrag.Geprueft.Beschreibung is not null && staende.ContainsKey(eintrag.Aufgabe)).Select(eintrag => eintrag.Aufgabe).ToArray();
        if (mitBeschreibung.Length > 0)
        {
            foreach (var (kennung, text) in await _aufgaben.LiesBeschreibungenAsync(tx, mitBeschreibung, ct))
            {
                staende[kennung] = staende[kennung] with { Text = text };
            }
        }

        if (_haken.NachDemSperren is { } nachDemSperren)
        {
            await nachDemSperren(ct);
        }

        var entschieden = await EntscheideAsync(tx, benutzer, eintraege, staende, kennungen, ct);
        if (entschieden is not Sammelentscheidungsergebnis.Entschieden alle)
        {
            return Sammelschreibung.Ohne(((Sammelentscheidungsergebnis.Abgewiesen)entschieden).Ergebnis);
        }

        var geaenderte = alle.Eintraege.Where(entscheidung => entscheidung.Aenderungen is not null).ToList();
        var zeilen = alle.Eintraege.Select(entscheidung => Zeile(entscheidung)).ToList();
        if (geaenderte.Count == 0)
        {
            return Sammelschreibung.Ohne(new Sammelaenderungsergebnis.Unveraendert(zeilen));
        }

        await new Sammelschreiber(_aufgaben, _ereignisse, _haken).SchreibeAsync(tx, benutzer, geaenderte, jetzt, ct);
        var meldungen = await BildeMeldungenAsync(tx, geaenderte, jetzt, ct);
        return new Sammelschreibung(new Sammelaenderungsergebnis.Geaendert(zeilen), meldungen);
    }

    private async Task<Sammelentscheidungsergebnis> EntscheideAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, IReadOnlyList<Sammeleintrag> eintraege,
        Dictionary<Guid, GesperrterAufgabenstand> staende, Guid[] kennungen, CancellationToken ct)
    {
        var mitLabels = eintraege.Where(eintrag => eintrag.Geprueft.Labels is not null).Select(eintrag => eintrag.Aufgabe).ToArray();
        var labels = new Dictionary<Guid, Labelliste>();
        if (mitLabels.Length > 0)
        {
            labels = await _aufgaben.LiesLabelsDerAufgabenAsync(tx, mitLabels, ct);
        }

        var plaetze = await _plaetze.LiesSichtbareJeAufgabeAsync(tx, benutzer, kennungen, ct);
        return await Sammelentscheidung.EntscheideAsync(benutzer, eintraege, staende, labels, plaetze, (schluessel, boards) =>
        {
            _haken.BeiKlassenfrage?.Invoke(boards);
            return _klassen.KlasseFuerBoardsAsync(tx, schluessel, boards, ct);
        });
    }

    private async Task<IReadOnlyList<GeschriebenesEreignis>> BildeMeldungenAsync(SqlTransaktion tx, List<Eintragsentscheidung> geaenderte, DateTimeOffset jetzt, CancellationToken ct)
    {
        var kennungen = geaenderte.Select(entscheidung => entscheidung.Eintrag.Aufgabe).ToArray();
        var boards = await _plaetze.LiesBoardsDerAufgabenAsync(tx, kennungen, ct);
        var jeBoard = Sammelmeldungen.JeBoard(kennungen, boards);
        if (jeBoard.Count == 0)
        {
            return [];
        }

        var nummern = await _ereignisse.NaechsteMeldungsnummernAsync(tx, jeBoard.Count, ct);
        return jeBoard.Select((eintrag, stelle) => new GeschriebenesEreignis(nummern[stelle], eintrag.BoardId, Meldungsart, jetzt, Zahl: eintrag.Zahl)).ToList();
    }

    private static Sammelzeile Zeile(Eintragsentscheidung entscheidung)
    {
        var hatGeaendert = entscheidung.Aenderungen is not null;
        var version = entscheidung.Stand.Version;
        if (hatGeaendert)
        {
            version++;
        }

        return new Sammelzeile(entscheidung.Eintrag.Aufgabe, version, hatGeaendert);
    }

    private sealed record Sammelschreibung(Sammelaenderungsergebnis Ergebnis, IReadOnlyList<GeschriebenesEreignis> Meldungen)
    {
        public static Sammelschreibung Ohne(Sammelaenderungsergebnis ergebnis) => new(ergebnis, []);
    }
}
