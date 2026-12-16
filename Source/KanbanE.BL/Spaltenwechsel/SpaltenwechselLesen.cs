using KanbanE.BL.Abfragen;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Verzeichnis;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Boards.Spalten;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Personen;

namespace KanbanE.BL.Spaltenwechsel;

// Interactor der Interaction I0043 (ADR-0111, A00167): die Spaltenwechsel eines Boards, das der Aufrufer sieht, in der Folge (Zeitpunkt, Nr), seitenweise, mit Filtern.
// Rangfolge: Form aller Parameter (400: Namen und Filter, nach, limit), danach das Board (404, für unbekannt, unsichtbar, archiviert und gelöscht dieselbe) — die Form hängt nur am Wert, nie an Recht
// oder Sichtbarkeit. Je Seite genau eine Abfrage der Seite und je Besitzer eine für die ganze Seite (Spaltennamen, Aufgabenangaben, Personen): die Zahl der Abfragen hängt nicht von limit ab.
// Der Adapter reicht die Abfragewerte roh herein, damit er dünn bleibt und die Form an einer Stelle geprüft wird.
public sealed class SpaltenwechselLesen(string verbindung)
{
    private readonly SqlZugriff _sql = new();
    private readonly RechteRepository _rechte = new(verbindung);
    private readonly WechselRepository _wechsel = new();
    private readonly SpaltennamenRepository _spalten = new();
    private readonly AufgabenangabenRepository _aufgaben = new();
    private readonly HistorienpersonenRepository _personen = new();

    public async Task<Wechselergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, string slug, IReadOnlyDictionary<string, Abfragewert> werte, CancellationToken ct = default)
    {
        var form = Wechselabfrageform.Lies(werte);
        if (form is Wechselabfrageergebnis.FormFalsch falsch)
        {
            return new Wechselergebnis.FormFalsch(falsch.Grund);
        }

        var board = await _rechte.FindeSichtbaresAsync(benutzer, slug, ct);
        if (board is null)
        {
            return new Wechselergebnis.BoardUnbekannt();
        }

        var abfrage = ((Wechselabfrageergebnis.Gelesen)form).Abfrage;
        return await _sql.MitVerbindungAsync(verbindung, sql => LiesAsync(sql, benutzer, board.Id, abfrage, ct), ct);
    }

    private async Task<Wechselergebnis> LiesAsync(SqlVerbindung sql, AngemeldeterBenutzer benutzer, int boardId, Wechselabfrage abfrage, CancellationToken ct)
    {
        sql.ZaehleGelieferteZeilen();
        var zeilen = await _wechsel.LiesSeiteAsync(sql, boardId, abfrage, ct);
        var gelieferte = zeilen.Take(abfrage.Limit).ToList();
        var gibtEsWeitere = zeilen.Count > abfrage.Limit;
        Wechselcursor? weiter = null;
        if (gibtEsWeitere)
        {
            weiter = Wechselcursor.Aus(gelieferte[^1].Zeitpunkt, gelieferte[^1].Nr);
        }

        var elemente = await StatteAusAsync(sql, benutzer, boardId, gelieferte, ct);
        return new Wechselergebnis.Gelesen(new Spaltenwechselseite(elemente, weiter), abfrage, new Lesemass(sql.GelieferteAbfragen(), sql.GelieferteZeilen()));
    }

    // Je Besitzer eine Mengenabfrage für die ganze Seite; eine leere Seite braucht keine.
    private async Task<IReadOnlyList<Spaltenwechselzeile>> StatteAusAsync(SqlVerbindung sql, AngemeldeterBenutzer benutzer, int boardId, List<Wechselzeile> zeilen, CancellationToken ct)
    {
        var istLeer = zeilen.Count == 0;
        if (istLeer)
        {
            return [];
        }

        var spalten = await _spalten.LiesDesBoardsAsync(sql, boardId, ct);
        var sichtbareAufgaben = await _aufgaben.LiesSichtbareAsync(sql, benutzer, zeilen.Select(zeile => zeile.AufgabeId).Distinct().ToList(), ct);
        var personen = await _personen.LiesAsync(sql, zeilen.Where(zeile => zeile.PersonId is not null).Select(zeile => zeile.PersonId!.Value).Distinct().ToList(),
            zeilen.Select(zeile => zeile.BenutzerId).Distinct().ToList(), ct);
        return zeilen.Select(zeile => Bilde(zeile, spalten, sichtbareAufgaben, personen)).ToList();
    }

    private static Spaltenwechselzeile Bilde(Wechselzeile zeile, IReadOnlyDictionary<int, Boardspaltenname> spalten, IReadOnlyDictionary<Guid, Aufgabenangabe> aufgaben, Historienpersonen personen)
    {
        var aufgabe = aufgaben.GetValueOrDefault(zeile.AufgabeId, new Aufgabenangabe(zeile.AufgabeId, false, null, null));
        Wechselspalte? von = null;
        if (zeile.VonSpalteId is int vonId)
        {
            von = Wechselspalte.Aus(vonId, spalten);
        }

        // Der Benutzer führt zur Person, die den Key hält; eine Zeile vor I0062 hat keine PersonId und nennt dann diese Person selbst.
        var halter = personen.JeBenutzer[zeile.BenutzerId];
        var handelnde = halter.Person;
        Historienperson? ueber = null;
        if (zeile.PersonId is int personId)
        {
            handelnde = personen.JePerson[personId];
            var stehtEinMenschDazwischen = personId != halter.PersonId;
            if (stehtEinMenschDazwischen)
            {
                ueber = halter.Person;
            }
        }

        return new Spaltenwechselzeile(zeile.Nr, aufgabe, von, Wechselspalte.Aus(zeile.NachSpalteId, spalten), zeile.Zeitpunkt, zeile.GeschriebenAm, zeile.Nachgetragen, handelnde, ueber);
    }
}
