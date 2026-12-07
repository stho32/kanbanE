using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Aufgaben.Teilaufgaben;

// Entfernen einer Liste in einer Transaktion (ADR-0055 Entscheidung 2): Sperre und Sicht vor Recht an der einen Stelle, dann Kennungen vor Ständen,
// dann der Entfernen-Schritt. Eine Abweisung schreibt nichts; die Meldung geht erst nach dem Commit, je Board eine.
internal sealed partial class Teilaufgabentransaktion
{
    public Task<Mengenschreibung> EntferneAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, IReadOnlyList<Entfernungswunsch> wuensche,
        DateTimeOffset jetzt, CancellationToken ct) =>
        _sql.MitVerbindungAsync(verbindung, sql => sql.InTransaktionAsync(tx => EntferneUnterSperreAsync(tx, benutzer, kennung, wuensche, jetzt, ct), ct), ct);

    private async Task<Mengenschreibung> EntferneUnterSperreAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Aufgabenkennung kennung,
        IReadOnlyList<Entfernungswunsch> wuensche, DateTimeOffset jetzt, CancellationToken ct)
    {
        var abgewiesen = await SperreUndPruefeAsync(tx, benutzer, kennung, ct);
        if (abgewiesen is Teilaufgabenausgang ausgang)
        {
            return Mengenschreibung.Ohne(ausgang);
        }

        var zeilen = await _teilaufgaben.LiesAlleDerAufgabeAsync(tx, kennung.Wert, ct);
        var plan = Entfernungsplan.Plane(zeilen, wuensche);
        if (plan.Abweisung is Teilaufgabenausgang abweisung)
        {
            return Mengenschreibung.Ohne(abweisung);
        }

        await RufeHakenAsync(haken.VorDemSchreiben, ct);
        var nummer = await EntferneSchrittAsync(tx, benutzer, kennung, plan, jetzt, ct);
        var eintraege = plan.Entfernungen.Select(entfernung => entfernung.Zeile.Eintrag).ToArray();
        return await MitMengenmeldungenAsync(tx, kennung, Teilaufgabenausgang.Entfernt, eintraege, eintraege.Length, nummer, jetzt, ct);
    }

    // Für das Ausgliedern: liest unter der Sperre der Aufgabe alle Teilaufgaben und plant die Entfernung der einen mit der Kennung der neuen Aufgabe; „nicht gefunden“
    // (auch für eine Teilaufgabe einer anderen Aufgabe) und „veraltet“ stehen im Plan, geschrieben ist noch nichts.
    internal async Task<Entfernungsplan> PlaneAusgliederungAsync(SqlTransaktion tx, Aufgabenkennung kennung, Entfernungswunsch wunsch, Guid neueAufgabe, CancellationToken ct)
    {
        var zeilen = await _teilaufgaben.LiesAlleDerAufgabeAsync(tx, kennung.Wert, ct);
        return Entfernungsplan.Plane(zeilen, [wunsch], neueAufgabe);
    }

    // Der Entfernen-Schritt: löscht die Zeilen des Plans, verdichtet die Stellen und schreibt je Teilaufgabe eine Zeile `teilaufgabe.entfernt` in der Reihenfolge der
    // Aufgabe. Er nimmt keine Sperre und prüft kein Recht: wer ihn ruft (diese Transaktion, später das Ausgliedern aus seiner), hat beides unter
    // SperreUndPruefeAsync für diese Aufgabe geleistet und nimmt keine zweite Aufgabensperre mehr (Angriffsmatrix I0198 B8, S9).
    internal async Task<long> EntferneSchrittAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, Entfernungsplan plan,
        DateTimeOffset jetzt, CancellationToken ct)
    {
        var ids = plan.Entfernungen.Select(entfernung => entfernung.Zeile.Eintrag.Id).ToArray();
        var geloescht = await _teilaufgaben.LoescheAsync(tx, kennung.Wert, ids, ct);
        var istUnvollstaendig = geloescht != ids.Length;
        if (istUnvollstaendig)
        {
            throw new InvalidOperationException("Unter der Sperre der Aufgabe fehlte eine Teilaufgabe, die der Plan kannte.");
        }

        await _teilaufgaben.VerdichteAsync(tx, kennung.Wert, ct);
        await RufeHakenAsync(haken.NachDemSchreiben, ct);
        long nummer = 0;
        var istErstes = true;
        foreach (var entfernung in plan.Entfernungen)
        {
            var ereignis = entfernung.Ereignis;
            nummer = await _ereignisse.AufgabeTeilaufgabeAnhaengenAsync(tx, kennung.Wert, benutzer, ereignis.Art, ereignis.AlterWert, ereignis.NeuerWert, jetzt, ct);
            if (istErstes)
            {
                await RufeHakenAsync(haken.NachDemErstenEreignis, ct);
                istErstes = false;
            }
        }

        return nummer;
    }

    private async Task<Mengenschreibung> MitMengenmeldungenAsync(SqlTransaktion tx, Aufgabenkennung kennung, Teilaufgabenausgang ausgang,
        IReadOnlyList<Teilaufgabeneintrag> eintraege, int geschriebene, long nummer, DateTimeOffset jetzt, CancellationToken ct)
    {
        var boards = await _plaetze.LiesBoardsDerAufgabeAsync(tx, kennung.Wert, ct);
        var meldungen = boards.Select(board => new Ereignisse.GeschriebenesEreignis(nummer, board, Meldungsart, jetzt, kennung.Wert));
        return new Mengenschreibung(ausgang, eintraege, new Aufgaben.Aendern.Aenderungsmeldungen(meldungen), geschriebene);
    }
}
