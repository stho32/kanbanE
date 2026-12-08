namespace KanbanE.BL.Vorlieben;

// Interactor „Vorlieben lesen“: der Satz des Benutzers der Sitzung; fehlt die Zeile, gilt die Vorgabe und es wird nichts angelegt.
public sealed class VorliebenAuskunft(IVorliebenzugriff zugriff)
{
    // Wirft VorliebenUeberlastetException, wenn die Datenbank nicht antwortet; der Aufrufer entscheidet über die Antwort.
    public async Task<Anzeigevorlieben> LiesAsync(int benutzerId, CancellationToken ct = default)
    {
        var satz = await zugriff.LiesAsync(benutzerId, ct);
        return satz ?? Anzeigevorlieben.Vorgabe;
    }
}
