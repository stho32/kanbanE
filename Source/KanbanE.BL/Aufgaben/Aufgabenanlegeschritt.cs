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

    // Haltepunkte für Wettlauf- und Abbruchproben (Angriffsmatrix I0098 V5, V6): nach der Sperre der Aufgabenzeile, vor dem Zähler; nach dem Eintragen der Nummer.
    internal Func<CancellationToken, Task> NachDerSperre { get; init; } = _ => Task.CompletedTask;

    internal Func<CancellationToken, Task> NachDerNummer { get; init; } = _ => Task.CompletedTask;

    // Die Aufgabe ohne Board (ADR-0108 Festlegung 3): Aufgabe, Zuständige und `aufgabe.angelegt` ohne Board. Kein Platz, kein Zugang, kein Zähler — die Nummer kommt erst
    // beim ersten Platz (NummeriereWennNochKeineAsync). Rechte prüft der Aufrufer, hier gibt es kein Board, dessen Recht zu prüfen wäre.
    public async Task LegeOhnePlatzAnAsync(SqlTransaktion tx, Guid id, AngemeldeterBenutzer benutzer, string titel, IReadOnlyList<int> zustaendigePersonIds,
        Zeitangabe zeit, CancellationToken ct)
    {
        await _aufgaben.EinfuegenAsync(tx, id, titel, zustaendigePersonIds, benutzer.Id, zeit.GeschriebenAm, ct);
        await _ereignisse.AufgabeOhneBoardAngelegtAnhaengenAsync(tx, id, benutzer, titel, zustaendigePersonIds, zeit, ct);
    }

    // Der erste Platz einer Aufgabe (ADR-0108 Festlegung 4, Aufrufer: das Auflegen auf ein Board, I0129): als letzter Schreibvorgang der Transaktion, nach dem Platz.
    // Unter der Sperre der Aufgabenzeile entscheidet sich, ob die Aufgabe schon eine Nummer trägt: dann bleibt sie, ohne Zählerschritt; sonst zieht die Aufgabe genau eine Nummer
    // aus dem Kreis des Zielboards, und das Eintragen trifft genau die eine Zeile ohne Nummer.
    public async Task<long> NummeriereWennNochKeineAsync(SqlTransaktion tx, Anlageort ort, Guid aufgabeId, CancellationToken ct)
    {
        var stand = await _aufgaben.SperreNummerAsync(tx, aufgabeId, ct) ?? throw new InvalidOperationException("Die Aufgabe, die eine Nummer bekommen soll, gibt es nicht.");
        await NachDerSperre(ct);
        if (stand.Nummer is long vorhanden)
        {
            return vorhanden;
        }

        var nummer = await _nummernkreise.NaechsteAsync(tx, ort.KreisId, ct);
        await _aufgaben.NummerEintragenAsync(tx, aufgabeId, ort.KreisId, nummer, ct);
        await NachDerNummer(ct);
        return nummer;
    }

    // Der Verlauf einer Liste (A00182) mengenweise: `aufgabe.angelegt` und Zugang je Aufgabe in Zeilenfolge, je Anweisung eine Scheibe. Die Zeilen sind die von LegeAnAsync.
    public async Task SchreibeAnlageverlaufMengeAsync(SqlTransaktion tx, IReadOnlyList<Aufgabenanlage> anlagen, CancellationToken ct)
    {
        await _ereignisse.AufgabenAngelegtMengeAnhaengenAsync(tx, anlagen, ct);
        await _ereignisse.ZugaengeMengeAnhaengenAsync(tx, anlagen, ct);
    }

    public Task SchreibeFeldverlaufMengeAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, IReadOnlyList<Neueaufgabe> zeilen, DateTimeOffset jetzt, CancellationToken ct) =>
        _ereignisse.AufgabeFelderMengeAnhaengenAsync(tx, benutzer, Felderverlauf(zeilen), jetzt, ct);

    // Die Zeilen der Felder einer Liste (A00182) in der Reihenfolge von SchreibeFelderAsync: je Aufgabe Klasse, Labels, Fälligkeit, Herkunft. Hier und nicht im Listenschreiber,
    // weil Ereigniswerte nur an den bekannten Schreibstellen entstehen.
    private static List<Feldzeile> Felderverlauf(IReadOnlyList<Neueaufgabe> zeilen)
    {
        var verlauf = new List<Feldzeile>();
        foreach (var zeile in zeilen)
        {
            if (zeile.KlasseId is int klasse)
            {
                verlauf.Add(new Feldzeile(zeile.Id, "aufgabe.klasse", null, Historienwerte.Klasse(klasse)));
            }

            var hatLabels = zeile.Labels.Labelanzahl > 0;
            if (hatLabels)
            {
                verlauf.Add(new Feldzeile(zeile.Id, "aufgabe.labels", null, Historienwerte.Labels(zeile.Labels)));
            }

            if (zeile.Faellig is DateOnly faellig)
            {
                verlauf.Add(new Feldzeile(zeile.Id, "aufgabe.faellig", null, Historienwerte.Faelligkeit(faellig)));
            }

            foreach (var (anwendungId, verweis) in zeile.Herkunft)
            {
                verlauf.Add(new Feldzeile(zeile.Id, "aufgabe.herkunft", null, System.Text.Json.JsonSerializer.Serialize(new { anwendungId, verweis })));
            }
        }

        return verlauf;
    }

    public async Task<long> NummeriereAsync(SqlTransaktion tx, Anlageort ort, Guid id, CancellationToken ct)
    {
        var nummer = await _nummernkreise.NaechsteAsync(tx, ort.KreisId, ct);
        await _aufgaben.NummerEintragenAsync(tx, id, ort.KreisId, nummer, ct);
        return nummer;
    }
}
