namespace KanbanE.BL.Klassenvorgabe;

public sealed class KlassenAuskunft(KlassenRepository repository)
{
    public async Task<Klassenliste> LiesVorgabeAsync(CancellationToken ct = default)
    {
        var klassen = await repository.LiesAsync(ct);
        return new Klassenliste(klassen);
    }

    // Die eine Lesestelle „wirksam“ (ADR-0082 Entscheidung 3): die Liste und ihre Quelle in einer Anweisung. Ein Board ohne Wahlzeile folgt der Vorgabe.
    public async Task<Klassenliste> WirksamFuerBoardAsync(int boardId, CancellationToken ct = default)
    {
        var listen = await repository.LiesWirksameAsync([boardId], ct);
        var liste = listen.Single();
        var klassen = liste.Klassen.Select(klasse => new Klasse(klasse.Schluessel, klasse.Bezeichnung, klasse.Farbe));
        return new Klassenliste(klassen, liste.Quelle);
    }
}
