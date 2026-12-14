namespace KanbanE.BL.Vorlieben;

// Interactor „Vorlieben setzen“: ändert nur die Vorlieben des Benutzers der Sitzung. Form und Wert werden vor jedem Zugriff geprüft:
// eine abgewiesene Änderung rührt die Datenbank nicht an (kein Lesen, kein Schreiben).
public sealed class VorliebenSetzen(IVorliebenzugriff zugriff, TimeProvider uhr)
{
    public async Task<Vorliebenergebnis> SetzeAsync(int benutzerId, IReadOnlyList<Vorliebenfeld> felder, CancellationToken ct = default)
    {
        var form = PruefeForm(felder);
        if (form is null)
        {
            return new Vorliebenergebnis.FormUngueltig();
        }

        var thema = Themaregel.Lies(form.Value.Wort);
        var unbekanntesWort = form.Value.Wort != null && thema == null;
        if (unbekanntesWort)
        {
            return new Vorliebenergebnis.WertUngueltig();
        }

        var aenderung = new Vorliebenaenderung(thema, form.Value.Tasten);
        try
        {
            var satz = await zugriff.SetzeAsync(benutzerId, aenderung, uhr.GetUtcNow(), ct);
            return new Vorliebenergebnis.Gesetzt(satz);
        }
        catch (VorliebenUeberlastetException)
        {
            return new Vorliebenergebnis.Ueberlastet();
        }
    }

    private static (string? Wort, bool? Tasten)? PruefeForm(IReadOnlyList<Vorliebenfeld> felder) => felder switch
    {
        [("thema", string wort, null)] => (wort, null),
        [("tastenkuerzel", null, bool an)] => (null, an),
        [("thema", string wort, null), ("tastenkuerzel", null, bool an)] => (wort, an),
        [("tastenkuerzel", null, bool an), ("thema", string wort, null)] => (wort, an),
        _ => null
    };
}
