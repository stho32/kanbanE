namespace KanbanE.BL.Boards.Fever;

// Der gespeicherte Stand und eine Änderung ergeben den neuen Stand (ADR-0086 Entscheidung 3): genannte Felder werden gesetzt oder zurückgesetzt, alle übrigen bleiben. Gelb liegt an
// keinem der beiden Enden über Rot — geprüft am wirksamen Stand mit Vorgaben, auch nach einem Zurücksetzen. Der gleiche Zeilenwert ist keine Änderung; ein gesetzter Wert, der der
// Vorgabe gleicht, ist eine (die Zeile trägt ihn, und „Vorgabe“ ändert sich).
internal static class Fevermischung
{
    public static Fevermischungsergebnis Mische(Feverzeile bisher, Feveraenderung aenderung)
    {
        var neu = new Feverzeile(
            Nimm(bisher.Puffer, aenderung.Puffer), Nimm(bisher.Perzentil, aenderung.Perzentil), Nimm(bisher.Wochentage, aenderung.Wochentage),
            NimmZone(bisher.Gelb, aenderung.Gelb), NimmZone(bisher.Rot, aenderung.Rot), Nimm(bisher.Aufloesung, aenderung.Aufloesung), NimmTag(bisher.Zieltermin, aenderung.Zieltermin));

        List<Fevergeaendertes> wechsel = [];
        Vergleiche(wechsel, Feverfelder.Puffer, bisher.Puffer, neu.Puffer, wert => wert);
        Vergleiche(wechsel, Feverfelder.Perzentil, bisher.Perzentil, neu.Perzentil, wert => wert);
        Vergleiche(wechsel, Feverfelder.Wochentage, bisher.Wochentage, neu.Wochentage, wert => wert);
        Vergleiche(wechsel, Feverfelder.Gelb, bisher.Gelb, neu.Gelb, zone => new Dictionary<string, int> { ["von"] = zone.Von, ["bis"] = zone.Bis });
        Vergleiche(wechsel, Feverfelder.Rot, bisher.Rot, neu.Rot, zone => new Dictionary<string, int> { ["von"] = zone.Von, ["bis"] = zone.Bis });
        Vergleiche(wechsel, Feverfelder.Aufloesung, bisher.Aufloesung, neu.Aufloesung, Feveraufloesung.Wort);
        Vergleiche(wechsel, Feverfelder.Zieltermin, bisher.Zieltermin, neu.Zieltermin, Fevertermin.Text);

        var aendertNichts = wechsel.Count == 0;
        if (aendertNichts)
        {
            return new Fevermischungsergebnis.Unveraendert();
        }

        var liegtGelbUeberRot = neu.WirksamesGelb.Von > neu.WirksamesRot.Von || neu.WirksamesGelb.Bis > neu.WirksamesRot.Bis;
        if (liegtGelbUeberRot)
        {
            return new Fevermischungsergebnis.ZonenUngueltig();
        }

        return new Fevermischungsergebnis.Geaendert(neu, wechsel);
    }

    private static int? Nimm(int? bisher, Feverangabe<int> angabe) => angabe.Genannt ? angabe.Wert : bisher;

    private static Feverzone? NimmZone(Feverzone? bisher, Feverangabe<Feverzone> angabe) => angabe.Genannt ? angabe.Wert : bisher;

    private static DateOnly? NimmTag(DateOnly? bisher, Feverangabe<DateOnly> angabe) => angabe.Genannt ? angabe.Wert : bisher;

    private static void Vergleiche<T>(List<Fevergeaendertes> wechsel, string feld, T? bisher, T? neu, Func<T, object> alsWert) where T : struct
    {
        var istGleich = Nullable.Equals(bisher, neu);
        if (istGleich)
        {
            return;
        }

        wechsel.Add(new Fevergeaendertes(feld, bisher is T alt ? alsWert(alt) : null, neu is T jetzt ? alsWert(jetzt) : null));
    }
}

// Ein geändertes Feld mit altem und neuem Wert so, wie der Verlauf sie führt: Zahl, Wort, Datum als Text, Zone als {von, bis} — null heißt leer.
internal sealed record Fevergeaendertes(string Feld, object? Alt, object? Neu);

internal abstract record Fevermischungsergebnis
{
    private Fevermischungsergebnis() { }

    public sealed record Unveraendert : Fevermischungsergebnis;
    public sealed record ZonenUngueltig : Fevermischungsergebnis;
    public sealed record Geaendert(Feverzeile Neu, IReadOnlyList<Fevergeaendertes> Wechsel) : Fevermischungsergebnis;
}
