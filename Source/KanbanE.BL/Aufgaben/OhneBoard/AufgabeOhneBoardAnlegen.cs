using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse.Nachtragen;
using KanbanE.BL.Personen;

namespace KanbanE.BL.Aufgaben.OhneBoard;

// Interactor der Interaction I0098 (A00164, ADR-0108): eine Aufgabe ohne Board, ohne Platz und ohne Nummer. Jeder Angemeldete darf — es gibt kein Board, dessen Recht zu prüfen
// wäre. Titel und Zuständige laufen durch dieselben Regeln wie am Anlegen mit Board; Aufgabe, Zuständige und Ereignis entstehen in einer Transaktion, ohne Zähler und ohne Meldung.
public sealed class AufgabeOhneBoardAnlegen(string verbindung, TimeProvider uhr, Func<Guid> neueKennung)
{
    private readonly SqlZugriff _sql = new();
    private readonly PersonenRepository _personen = new();
    private readonly Aufgabenanlegeschritt _schritt = new();

    public async Task<OhneBoardAnlageergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, OhneBoardAnfrage anfrage, CancellationToken ct = default)
    {
        var geprueft = Aufgabeneingabepruefung.Pruefe(anfrage.Titel, anfrage.Zustaendige);
        if (geprueft is Aufgabeneingabeergebnis.UngueltigerTitel)
        {
            return new OhneBoardAnlageergebnis.TitelAbgelehnt();
        }

        if (geprueft is Aufgabeneingabeergebnis.UngueltigeZustaendige)
        {
            return new OhneBoardAnlageergebnis.ZustaendigeAbgelehnt();
        }

        var eingabe = ((Aufgabeneingabeergebnis.Gueltig)geprueft).Eingabe;
        var zeit = Zeitangabe.Jetzt(uhr.GetUtcNow());
        return await _sql.MitVerbindungAsync(verbindung, sql => sql.InTransaktionAsync(tx => SpeichereAsync(tx, benutzer, eingabe, zeit, ct), ct), ct);
    }

    private async Task<OhneBoardAnlageergebnis> SpeichereAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Aufgabeneingabe eingabe, Zeitangabe zeit, CancellationToken ct)
    {
        var zustaendige = await _personen.LoeseKuerzelAufAsync(tx, eingabe.Zustaendige.AlsListe(), ct);
        var sindUnbekannteDabei = zustaendige.Unbekannte.Count > 0;
        if (sindUnbekannteDabei)
        {
            return new OhneBoardAnlageergebnis.UnbekannteZustaendige(new Kuerzelliste(zustaendige.Unbekannte));
        }

        var sindStillgelegteDabei = zustaendige.Stillgelegte.Count > 0;
        if (sindStillgelegteDabei)
        {
            return new OhneBoardAnlageergebnis.StillgelegteZustaendige(new Kuerzelliste(zustaendige.Stillgelegte));
        }

        var id = neueKennung();
        await _schritt.LegeOhnePlatzAnAsync(tx, id, benutzer, eingabe.Titel, zustaendige.PersonIds, zeit, ct);
        return new OhneBoardAnlageergebnis.Angelegt(id, eingabe.Titel, eingabe.Zustaendige);
    }
}
