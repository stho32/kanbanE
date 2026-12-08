namespace KanbanE.BL.Vorlieben;

// Interactor „Vorlieben setzen“: ändert nur die Vorlieben des Benutzers der Sitzung. Form und Wert werden vor jedem Zugriff geprüft:
// eine abgewiesene Änderung rührt die Datenbank nicht an (kein Lesen, kein Schreiben).
public sealed class VorliebenSetzen(IVorliebenzugriff zugriff, TimeProvider uhr)
{
    private const string Themafeld = "thema";

    public async Task<Vorliebenergebnis> SetzeAsync(int benutzerId, IReadOnlyList<Vorliebenfeld> felder, CancellationToken ct = default)
    {
        var hatGenauDasThemafeldAlsText = felder is [{ Name: Themafeld, Text: not null }];
        if (!hatGenauDasThemafeldAlsText)
        {
            return new Vorliebenergebnis.FormUngueltig();
        }

        var thema = Themaregel.Lies(felder[0].Text);
        if (thema is not Thema gewaehlt)
        {
            return new Vorliebenergebnis.WertUngueltig();
        }

        try
        {
            var satz = await zugriff.SetzeThemaAsync(benutzerId, gewaehlt, uhr.GetUtcNow(), ct);
            return new Vorliebenergebnis.Gesetzt(satz);
        }
        catch (VorliebenUeberlastetException)
        {
            return new Vorliebenergebnis.Ueberlastet();
        }
    }
}
