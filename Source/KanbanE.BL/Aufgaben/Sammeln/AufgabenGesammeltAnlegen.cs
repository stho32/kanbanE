using System.Text.Json;
using KanbanE.BL.Aufgaben.Schnelleingabe;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Ereignisse.Nachtragen;
using KanbanE.BL.Fremdtext;
using KanbanE.BL.Nummernkreise;
using KanbanE.BL.Personen;
using Serilog;

namespace KanbanE.BL.Aufgaben.Sammeln;

// Interactor der Interaction I0096, Feature F0162 (A00182, ADR-0122): die Zeilen einer Liste als Aufgaben auf einem Board anlegen, alles oder nichts. Reihenfolge nach ADR-0098
// Entscheidung 4: UTF-8, Zählung (vor jeder Datenbank), strenge Wurzel, Recht vor Wert (404, 403 byte-gleich zum Einzelweg), Kopf, Form aller Zeilen, dann eine Transaktion —
// Board noch aktiv, Spalte, Nachschlag in drei Mengenabfragen, je Zeile die Zusammenführung des Einzelwegs (der erste Fehler beendet), mengenweise schreiben, Nummern zuletzt —,
// nach dem Commit genau eine Meldung `aufgaben.angelegt` mit der Zahl. Die Regeln je Zeile sind die des Einzelwegs (Aufgabeneingabepruefung, Anlagezusammenfuehrung).
public sealed class AufgabenGesammeltAnlegen
{
    private const string Meldungsart = "aufgaben.angelegt";

    private readonly string _verbindung;
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Func<Guid> _neueKennung;
    private readonly Sammelhaken _haken;
    private readonly SqlZugriff _sql = new();
    private readonly RechteRepository _rechte;
    private readonly PlatzRepository _plaetze = new();
    private readonly AufgabenRepository _aufgaben = new();
    private readonly EreignisRepository _ereignisse = new();
    private readonly Schnelleingabenachschlag _nachschlag = new();
    private readonly Listenschreiber _schreiber;

    public AufgabenGesammeltAnlegen(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler, Func<Guid> neueKennung) : this(verbindung, uhr, verteiler, neueKennung, Sammelhaken.Keine) { }

    internal AufgabenGesammeltAnlegen(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler, Func<Guid> neueKennung, Sammelhaken haken)
    {
        _verbindung = verbindung;
        _uhr = uhr;
        _verteiler = verteiler;
        _neueKennung = neueKennung;
        _haken = haken;
        _rechte = new RechteRepository(verbindung);
        _schreiber = new Listenschreiber(_aufgaben, _plaetze, new Aufgabenanlegeschritt(), new NummernkreisRepository(), haken);
    }

    public async Task<Listenanlageergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, byte[] koerper, CancellationToken ct = default)
    {
        var istText = Jsonkoerper.IstTextgueltig(koerper);
        if (!istText)
        {
            return new Listenanlageergebnis.AnfrageUngueltig();
        }

        var gezaehlt = Sammelzaehlung.Zaehle(koerper, Listenform.Zeilenfeld);
        var abgewiesen = Abweisung(gezaehlt);
        if (abgewiesen is not null)
        {
            return abgewiesen;
        }

        using var dokument = Jsonkoerper.LiesObjekt(koerper);
        var wurzel = dokument is null ? null : Listenform.LiesWurzel(dokument.RootElement);
        if (wurzel is null)
        {
            return new Listenanlageergebnis.AnfrageUngueltig();
        }

        var hatBoard = !string.IsNullOrEmpty(wurzel.Board);
        if (!hatBoard)
        {
            return new Listenanlageergebnis.OhneBoard();
        }

        // Recht vor Wert (Angriffsmatrix I0096 B1, B2): wer das Board nicht sehen oder nicht bearbeiten darf, bekommt über keinen Wert der Liste ein Urteil.
        var board = await _rechte.FindeSichtbaresAsync(benutzer, wurzel.Board!, ct);
        if (board is null)
        {
            return new Listenanlageergebnis.OhneSichtbaresBoard();
        }

        var darfBearbeiten = board.Recht >= Boardstufe.Bearbeiten;
        if (!darfBearbeiten)
        {
            return new Listenanlageergebnis.OhneBearbeitungsrecht(board.Id);
        }

        var (kopf, kopffehler) = Listenform.LiesKopf(wurzel);
        if (kopf is null)
        {
            return new Listenanlageergebnis.KopfAbgelehnt(board.Id, kopffehler!);
        }

        var zeilen = Listenform.LiesZeilen(wurzel.Aufgaben);
        if (zeilen is Zeilenergebnis.Falsch falsch)
        {
            return new Listenanlageergebnis.EintragAbgelehnt(board.Id, falsch.Index, falsch.Code);
        }

        if (_haken.NachDerTuer is { } nachDerTuer)
        {
            await nachDerTuer(ct);
        }

        var plan = new Listenplan(benutzer, board.Id, kopf, ((Zeilenergebnis.Geprueft)zeilen).Zeilen, Zeitangabe.Jetzt(_uhr.GetUtcNow()));
        var schreibung = await SchreibeMitWiederholungAsync(plan, ct);
        foreach (var meldung in schreibung.Meldungen)
        {
            await _verteiler.MeldenAsync(meldung);
        }

        return schreibung.Ergebnis;
    }

    private static Listenanlageergebnis? Abweisung(Sammelzaehlergebnis gezaehlt) => gezaehlt switch
    {
        Sammelzaehlergebnis.ZuViele => new Listenanlageergebnis.ZuViele(),
        Sammelzaehlergebnis.Leer => new Listenanlageergebnis.Leer(),
        Sammelzaehlergebnis.Ungueltig => new Listenanlageergebnis.AnfrageUngueltig(),
        _ => null
    };

    // Wird der Aufruf Opfer einer Verklemmung der Datenbank (1205), ist nichts geschrieben: er läuft genau einmal von vorn, nach einer kurzen, zufälligen Pause; wird auch er
    // Opfer, ist das Ergebnis Konflikt (409), nie eine Ausnahme.
    private async Task<Listenschreibung> SchreibeMitWiederholungAsync(Listenplan plan, CancellationToken ct)
    {
        try
        {
            return await VersuchAsync(plan, ct);
        }
        catch (Exception fehler) when (SqlVerklemmung.IstOpfer(fehler))
        {
            Log.Warning("sammel.verklemmt versuch={Versuch} eintraege={Eintraege}", 1, plan.Zeilen.Count);
        }

        await Task.Delay(Random.Shared.Next(10, 60), ct);
        try
        {
            return await VersuchAsync(plan, ct);
        }
        catch (Exception fehler) when (SqlVerklemmung.IstOpfer(fehler))
        {
            Log.Warning("sammel.verklemmt versuch={Versuch} eintraege={Eintraege}", 2, plan.Zeilen.Count);
            return Listenschreibung.Ohne(new Listenanlageergebnis.Konflikt());
        }
    }

    private Task<Listenschreibung> VersuchAsync(Listenplan plan, CancellationToken ct) =>
        _sql.MitVerbindungAsync(_verbindung, sql => sql.InTransaktionAsync(tx => SchreibeAsync(tx, plan, ct), ct), ct);

    private async Task<Listenschreibung> SchreibeAsync(SqlTransaktion tx, Listenplan plan, CancellationToken ct)
    {
        var istNochAktiv = await _plaetze.IstBoardAmAnlageortAktivAsync(tx, plan.BoardId, ct);
        if (!istNochAktiv)
        {
            return Listenschreibung.Ohne(new Listenanlageergebnis.OhneSichtbaresBoard());
        }

        var ort = await _plaetze.LiesAnlageortAsync(tx, plan.BoardId, plan.Kopf.Spalte, ct);
        if (ort is null)
        {
            return Listenschreibung.Ohne(new Listenanlageergebnis.KopfAbgelehnt(plan.BoardId, "spalte.ungueltig"));
        }

        var nachschlag = await LiesNachschlagAsync(tx, plan, ct);
        var (abweisung, neue) = Entscheide(plan, nachschlag);
        if (abweisung is not null)
        {
            return Listenschreibung.Ohne(abweisung);
        }

        var erste = await _schreiber.SchreibeAsync(tx, ort, plan.Benutzer, plan.Zeit, neue!, ct);
        if (_haken.VorDemCommit is { } vorDemCommit)
        {
            await vorDemCommit(ct);
        }

        var nummern = await _ereignisse.NaechsteMeldungsnummernAsync(tx, 1, ct);
        var meldung = new GeschriebenesEreignis(nummern[0], ort.BoardId, Meldungsart, plan.Zeit.GeschriebenAm, Zahl: neue!.Count);
        var zeilen = neue.Select((aufgabe, stelle) => new Angelegtezeile(aufgabe.Id, new Aufgabennummer(ort.KreisArt, ort.Kreis, erste + stelle), aufgabe.Titel)).ToList();
        return new Listenschreibung(new Listenanlageergebnis.Angelegt(ort.Slug, ort.SpalteId, ort.Spaltenname, zeilen), [meldung]);
    }

    // Die Vereinigung aller Kürzel, Klassenschlüssel und Anwendungskürzel der Liste: je Art eine Abfrage, bei 1 und bei 5000 Zeilen gleich viele.
    private Task<Nachschlag> LiesNachschlagAsync(SqlTransaktion tx, Listenplan plan, CancellationToken ct)
    {
        var personen = (plan.Kopf.Zustaendige?.AlsListe() ?? []).Concat(plan.Zeilen.SelectMany(zeile => zeile.Zustaendige?.AlsListe() ?? [])).ToList();
        var klassen = plan.Zeilen.Where(zeile => zeile.Felder.Klasse is not null).Select(zeile => zeile.Felder.Klasse!).ToList();
        var anwendungen = plan.Zeilen.SelectMany(zeile => zeile.Felder.Herkunft.Select(angabe => angabe.Kuerzel)).ToList();
        return _nachschlag.LiesAsync(tx, plan.BoardId, personen, klassen, anwendungen, true, ct);
    }

    // Je Zeile in Zeilenfolge die Zusammenführung des Einzelwegs; der erste Fehler beendet. Danach die Auflösung der Zuständigen (unbekannt vor stillgelegt, wie am Einzelweg).
    private (Listenanlageergebnis? Abweisung, List<Neueaufgabe>? Neue) Entscheide(Listenplan plan, Nachschlag nachschlag)
    {
        var neue = new List<Neueaufgabe>(plan.Zeilen.Count);
        foreach (var zeile in plan.Zeilen)
        {
            var felder = Anlagezusammenfuehrung.Fuehre(Schnelleingabebild.OhneWoerter, zeile.Felder, nachschlag, false, zeile.Titel);
            var hatFehler = felder.Fehler.Count > 0;
            if (hatFehler)
            {
                return (new Listenanlageergebnis.EintragAbgelehnt(plan.BoardId, zeile.Index, felder.Fehler[0].Code), null);
            }

            var kuerzel = zeile.Zustaendige ?? plan.Kopf.Zustaendige;
            var personen = new List<Kuerzeltreffer>();
            foreach (var eintrag in kuerzel?.AlsListe() ?? [])
            {
                var istBekannt = nachschlag.Personen.TryGetValue(eintrag, out var treffer);
                if (!istBekannt)
                {
                    return (new Listenanlageergebnis.EintragAbgelehnt(plan.BoardId, zeile.Index, "zustaendige.unbekannt"), null);
                }

                personen.Add(treffer!);
            }

            var istStillgelegtDabei = personen.Any(person => person.IstStillgelegt);
            if (istStillgelegtDabei)
            {
                return (new Listenanlageergebnis.EintragAbgelehnt(plan.BoardId, zeile.Index, "zustaendige.stillgelegt"), null);
            }

            neue.Add(new Neueaufgabe(_neueKennung(), felder.Titel, felder.Klasse?.KlasseId, felder.Faellig, personen.Select(person => person.PersonId).ToList(), felder.Labels,
                felder.Herkunft.Select(herkunft => (herkunft.AnwendungId, herkunft.Verweis)).ToList()));
        }

        return (null, neue);
    }

    private sealed record Listenplan(AngemeldeterBenutzer Benutzer, int BoardId, Listenvorspann Kopf, IReadOnlyList<Listenzeile> Zeilen, Zeitangabe Zeit);

    private sealed record Listenschreibung(Listenanlageergebnis Ergebnis, IReadOnlyList<GeschriebenesEreignis> Meldungen)
    {
        public static Listenschreibung Ohne(Listenanlageergebnis ergebnis) => new(ergebnis, []);
    }
}
