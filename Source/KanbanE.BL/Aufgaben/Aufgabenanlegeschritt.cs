using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Schnelleingabe;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Ereignisse.Nachtragen;
using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.Aufgaben;

// Der Schreibkern des Anlegens (ADR-0056 Festlegung 4): läuft in der Transaktion des Aufrufers, öffnet keine eigene Verbindung und prüft keine Rechte —
// wer ihn ruft, hat Board, Recht und Spalte vorher an seiner einen Stelle geprüft. Die Nummer ist ein eigener Schritt, damit sie der letzte
// Schreibvorgang bleibt (die Sperre auf dem Zähler hält bis zum Commit), auch wenn der Aufrufer danach nichts mehr schreibt.
internal sealed class Aufgabenanlegeschritt
{
    private readonly PlatzRepository _plaetze = new();
    private readonly AufgabenRepository _aufgaben = new();
    private readonly EreignisRepository _ereignisse = new();
    private readonly NummernkreisRepository _nummernkreise = new();
    private readonly Feldhistorie _historie = new();

    // Aufgabe, Zuständige, Platz oben, `aufgabe.angelegt` (mit dem Schlüssel in Speicherform, wenn die Karte mit `key` angelegt wird) und Zugang;
    // das Ergebnis ist die Meldung, die der Aufrufer nach dem Commit abschickt.
    public async Task<GeschriebenesEreignis> LegeAnAsync(SqlTransaktion tx, Anlageort ort, Guid id, AngemeldeterBenutzer benutzer, string titel,
        IReadOnlyList<int> zustaendigePersonIds, Zeitangabe zeit, CancellationToken ct, string? schluessel = null)
    {
        var anlage = new Aufgabenanlage(id, ort.BoardId, ort.SpalteId, benutzer.Id, benutzer.HandelndePersonId, titel, zustaendigePersonIds, zeit, schluessel);
        await _aufgaben.EinfuegenAsync(tx, id, titel, zustaendigePersonIds, benutzer.Id, zeit.GeschriebenAm, ct);
        await _plaetze.PlatziereObenAsync(tx, ort, id, ct);
        var ereignis = await _ereignisse.AufgabeAngelegtAnhaengenAsync(tx, anlage, ct);
        await _ereignisse.ZugangAnhaengenAsync(tx, anlage, ct);
        return ereignis;
    }

    // Klasse und Labels wie das Ausgliedern, danach Fälligkeit und Herkunft; je gesetztem Feld eine Zeile in der Reihenfolge des Änderungsweges, der Stand bleibt 1 (I0095).
    public async Task SchreibeFelderAsync(SqlTransaktion tx, Guid id, AngemeldeterBenutzer benutzer, Anlagezusammenfuehrung felder, DateTimeOffset jetzt, CancellationToken ct)
    {
        int? klasseId = felder.Klasse?.KlasseId;
        await _aufgaben.SchreibeUebernahmeAsync(tx, id, klasseId, felder.Labels, null, ct);
        await _historie.HaengeUebernahmeAnAsync(tx, id, benutzer, klasseId, felder.Labels, null, jetzt, ct);
        if (felder.Faellig is DateOnly faellig)
        {
            await _aufgaben.SchreibeFaelligkeitDerNeuenAsync(tx, id, faellig, ct);
            await _ereignisse.AufgabeFeldAnhaengenAsync(tx, id, benutzer, "aufgabe.faellig", null, Historienwerte.Faelligkeit(faellig), jetzt, ct);
        }

        foreach (var herkunft in felder.Herkunft)
        {
            await _aufgaben.FuegeHerkunftEinAsync(tx, id, herkunft.AnwendungId, herkunft.Verweis, ct);
            await _ereignisse.AufgabeHerkunftAnhaengenAsync(tx, id, benutzer, herkunft.AnwendungId, herkunft.Verweis, true, jetzt, ct);
        }
    }

    public async Task<long> NummeriereAsync(SqlTransaktion tx, Anlageort ort, Guid id, CancellationToken ct)
    {
        var nummer = await _nummernkreise.NaechsteAsync(tx, ort.KreisId, ct);
        await _aufgaben.NummerEintragenAsync(tx, id, ort.KreisId, nummer, ct);
        return nummer;
    }
}
