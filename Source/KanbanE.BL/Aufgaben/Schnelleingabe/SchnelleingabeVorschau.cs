using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Aufgaben.Schnelleingabe;

// Interactor des Trockenlaufs der Schnelleingabe (I0095, ADR-0104 Entscheidung 6): dieselbe Rohtextzerlegung, dieselbe Auflösung und dieselbe Zusammenführung wie die Anlage,
// aber ohne Sperre und ohne zu schreiben. Reihenfolge wie die Anlage: Recht vor Wert — wer das Board nicht bearbeiten darf, erfährt über den Text nichts.
public sealed class SchnelleingabeVorschau(string verbindung, TimeProvider uhr)
{
    private readonly SqlZugriff _sql = new();
    private readonly RechteRepository _rechte = new(verbindung);
    private readonly Schnelleingabenachschlag _nachschlag = new();

    // Haltepunkt für Proben: wird vor jeder Rohtextzerlegung gerufen, nie davor (Recht vor Wert).
    internal Action VorDerZerlegung { get; init; } = () => { };

    public async Task<Vorschauergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Vorschauanfrage anfrage, CancellationToken ct = default)
    {
        var hatBoard = !string.IsNullOrEmpty(anfrage.Board);
        if (!hatBoard)
        {
            return new Vorschauergebnis.OhneBoard();
        }

        var board = await _rechte.FindeSichtbaresAsync(benutzer, anfrage.Board!, ct);
        if (board is null)
        {
            return new Vorschauergebnis.OhneSichtbaresBoard();
        }

        var darfBearbeiten = board.Recht >= Boardstufe.Bearbeiten;
        if (!darfBearbeiten)
        {
            return new Vorschauergebnis.OhneBearbeitungsrecht(board.Id);
        }

        var hatText = anfrage.Text is not null;
        if (!hatText)
        {
            return new Vorschauergebnis.TextUngueltig(board.Id);
        }

        var (ausgang, speicherform) = Schnelleingaberohtext.Pruefe(anfrage.Text);
        if (ausgang == Rohtextausgang.ZuLang)
        {
            return new Vorschauergebnis.ZuLang(board.Id);
        }

        if (ausgang == Rohtextausgang.Ungueltig)
        {
            return new Vorschauergebnis.Bild(new Vorschaubild(string.Empty, [], null, [], null, [], [], [new Vorschaufehler("titel", "titel.ungueltig")]), board.Id);
        }

        VorDerZerlegung();
        var zerlegung = Schnelleingabezerlegung.Zerlege(speicherform!);
        var hatKandidatenfehler = zerlegung.Kandidatenfehler.Count > 0;
        if (hatKandidatenfehler)
        {
            var fehler = zerlegung.Kandidatenfehler.Select(eintrag => new Vorschaufehler(eintrag.Feld, eintrag.Code, eintrag.Kuerzel)).ToList();
            return new Vorschauergebnis.Bild(new Vorschaubild(speicherform!, [], null, [], null, [], [], fehler), board.Id);
        }

        var heute = new Serverkalendertag(uhr).Heute();
        var felder = await _sql.MitVerbindungAsync(verbindung, sql => sql.InTransaktionAsync(async tx =>
        {
            var nachschlag = await _nachschlag.LiesAsync(tx, board.Id, zerlegung, Gesendetefelder.Keine, false, ct);
            var bild = Schnelleingabebildner.Bilde(zerlegung, nachschlag, heute);
            return Anlagezusammenfuehrung.Fuehre(bild, Gesendetefelder.Keine, nachschlag, true, null);
        }, ct), ct);
        return new Vorschauergebnis.Bild(Abbilden(felder), board.Id);
    }

    private static Vorschaubild Abbilden(Anlagezusammenfuehrung felder)
    {
        var labels = new List<string>();
        foreach (var label in felder.Labels)
        {
            labels.Add(label.Text);
        }

        Vorschauklasse? klasse = null;
        if (felder.Klasse is { } erkannte)
        {
            klasse = new Vorschauklasse(erkannte.Schluessel, erkannte.Bezeichnung, erkannte.Farbe);
        }

        return new Vorschaubild(felder.Titel,
            felder.Zustaendige.Select(treffer => new Vorschauperson(treffer.Kuerzel, treffer.Name)).ToList(),
            klasse, labels, felder.FaelligkeitText,
            felder.Herkunft.Select(herkunft => new Vorschauherkunft(herkunft.Anwendung, herkunft.Verweis)).ToList(),
            felder.Text, felder.Fehler.Select(fehler => new Vorschaufehler(fehler.Feld, fehler.Code, fehler.Kuerzel)).ToList());
    }
}
