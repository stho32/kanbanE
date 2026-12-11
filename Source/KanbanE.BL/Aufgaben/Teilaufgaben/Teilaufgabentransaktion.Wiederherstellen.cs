using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Aufgaben.Teilaufgaben;

// Wiederherstellen aus der Historie (ADR-0055 Entscheidung 3): Sperre und Recht an der einen Stelle, dann wird alles gelesen und geprüft (eine Abfrage auf den
// Verlauf), erst danach geschrieben; kollidiert eine Kennung beim Einfügen mit einer anderen Aufgabe, nimmt ein Rücksprung die ganze Menge zurück.
internal sealed partial class Teilaufgabentransaktion
{
    private const string Schreibbeginn = "Wiederherstellung";

    public Task<Mengenschreibung> StelleWiederHerAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, IReadOnlyList<Teilaufgabenkennung> kennungen,
        DateTimeOffset jetzt, CancellationToken ct) =>
        _sql.MitVerbindungAsync(verbindung, sql => sql.InTransaktionAsync(tx => StelleWiederHerUnterSperreAsync(tx, benutzer, kennung, kennungen, jetzt, ct), ct), ct);

    private async Task<Mengenschreibung> StelleWiederHerUnterSperreAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Aufgabenkennung kennung,
        IReadOnlyList<Teilaufgabenkennung> kennungen, DateTimeOffset jetzt, CancellationToken ct)
    {
        var abgewiesen = await SperreUndPruefeAsync(tx, benutzer, kennung, ct);
        if (abgewiesen is Teilaufgabenausgang ausgang)
        {
            return Mengenschreibung.Ohne(ausgang);
        }

        var ids = kennungen.Select(eintrag => eintrag.Wert).Distinct().ToArray();
        var bestand = await _teilaufgaben.LiesAlleDerAufgabeAsync(tx, kennung.Wert, ct);
        var vorhandene = bestand.Select(zeile => zeile.Eintrag.Id).ToHashSet();
        var gesuchte = ids.Where(id => !vorhandene.Contains(id)).ToArray();
        var spuren = new Dictionary<Guid, Entfernungsspur>();
        var anderswo = new HashSet<Guid>();
        if (gesuchte.Length > 0)
        {
            spuren = await _teilaufgaben.LiesJuengsteEntfernungenAsync(tx, kennung.Wert, gesuchte, ct);
            anderswo = (await _teilaufgaben.LiesAufgabenDerKennungenAsync(tx, gesuchte, ct)).Keys.ToHashSet();
        }

        var plan = Wiederherstellungsplan.Plane(ids, bestand, spuren, anderswo);
        if (plan.Abweisung is Teilaufgabenausgang abweisung)
        {
            return Mengenschreibung.Ohne(abweisung);
        }

        var istUnveraendert = plan.Einfuegungen.Count == 0;
        if (istUnveraendert)
        {
            return Mengenschreibung.Mit(Teilaufgabenausgang.Unveraendert, plan.Ergebnis);
        }

        await RufeHakenAsync(haken.VorDemSchreiben, ct);
        await tx.FuehreAusAsync($"SAVE TRANSACTION {Schreibbeginn};", [], ct);
        var istKollidiert = !await FuegeWiederEinAsync(tx, benutzer, kennung, bestand, plan, jetzt, ct);
        if (istKollidiert)
        {
            await tx.FuehreAusAsync($"ROLLBACK TRANSACTION {Schreibbeginn};", [], ct);
            return Mengenschreibung.Ohne(Teilaufgabenausgang.KennungVergeben);
        }

        await _teilaufgaben.SetzeReihenfolgeAsync(tx, kennung.Wert, plan.Reihenfolge, ct);
        await RufeHakenAsync(haken.NachDemSchreiben, ct);
        var nummer = await SchreibeWiederhergestelltAsync(tx, benutzer, kennung, plan, jetzt, ct);
        return await MitMengenmeldungenAsync(tx, kennung, Teilaufgabenausgang.Wiederhergestellt, plan.Ergebnis, plan.Einfuegungen.Count, nummer, jetzt, ct);
    }

    // Die Zeilen entstehen vorläufig hinter allen anderen; die endgültige Stelle setzt danach eine Anweisung.
    private async Task<bool> FuegeWiederEinAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, IReadOnlyList<Teilaufgabenzeile> bestand,
        Wiederherstellungsplan plan, DateTimeOffset jetzt, CancellationToken ct)
    {
        var position = bestand.Select(zeile => zeile.Position).DefaultIfEmpty(0).Max();
        foreach (var einfuegung in plan.Einfuegungen)
        {
            position++;
            var istEingefuegt = await _teilaufgaben.FuegeWiederEinAsync(tx, kennung.Wert, einfuegung, position, benutzer.Id, benutzer.HandelndePersonIdPflicht, jetzt, ct);
            if (!istEingefuegt)
            {
                return false;
            }

            await RufeHakenAsync(haken.NachJederEinfuegung, ct);
        }

        return true;
    }

    // Die Zeilen `teilaufgabe.wiederhergestellt` stehen in der Reihenfolge der Aufgabe.
    private async Task<long> SchreibeWiederhergestelltAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, Wiederherstellungsplan plan,
        DateTimeOffset jetzt, CancellationToken ct)
    {
        long nummer = 0;
        var istErstes = true;
        var reihenfolge = plan.Reihenfolge.ToList();
        foreach (var einfuegung in plan.Einfuegungen.OrderBy(einfuegung => reihenfolge.IndexOf(einfuegung.Spur.Id)))
        {
            var ereignis = einfuegung.Ereignis;
            nummer = await _ereignisse.AufgabeTeilaufgabeAnhaengenAsync(tx, kennung.Wert, benutzer, ereignis.Art, ereignis.AlterWert, ereignis.NeuerWert, jetzt, ct);
            if (istErstes)
            {
                await RufeHakenAsync(haken.NachDemErstenEreignis, ct);
                istErstes = false;
            }
        }

        return nummer;
    }
}
