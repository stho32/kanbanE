using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards.Platzierung;

internal sealed class Platzieren(PlatzRepository plaetze)
{
    public async Task<bool> AnAsync(SqlTransaktion tx, int board, Guid aufgabe, Bewegungsort ort, int index, CancellationToken ct)
    {
        var nachbarn = await plaetze.LiesNachbarnAsync(tx, board, aufgabe, ort.Nach.Id, index, ct);
        var bleibt = BleibtAnDerStelle(ort, nachbarn);
        if (bleibt)
        {
            return false;
        }

        var position = await VergibPositionAsync(tx, board, aufgabe, ort.Nach.Id, index, nachbarn, ct);
        await plaetze.VerlegeAsync(tx, board, aufgabe, ort.Nach.Id, position, ct);
        return true;
    }

    private static bool BleibtAnDerStelle(Bewegungsort ort, Platznachbarn nachbarn)
    {
        var liegtHinterDemLinken = nachbarn.Links is null || ort.BisherigePosition > nachbarn.Links.Value;
        var liegtVorDemRechten = nachbarn.Rechts is null || ort.BisherigePosition < nachbarn.Rechts.Value;
        return ort.Von.Id == ort.Nach.Id && liegtHinterDemLinken && liegtVorDemRechten;
    }

    private async Task<long> VergibPositionAsync(SqlTransaktion tx, int board, Guid aufgabe, int spalte, int index,
        Platznachbarn nachbarn, CancellationToken ct)
    {
        var entscheidung = Bestimme(index, nachbarn);
        if (entscheidung is Platzentscheidung.Neuordnen)
        {
            await plaetze.NeuordnenAsync(tx, board, spalte, Platzvergabe.Raster, ct);
            nachbarn = await plaetze.LiesNachbarnAsync(tx, board, aufgabe, spalte, index, ct);
            entscheidung = Bestimme(index, nachbarn);
        }

        return entscheidung switch
        {
            Platzentscheidung.Oben => await plaetze.ZiehePlatzObenAsync(tx, ct),
            Platzentscheidung.Zahl zahl => zahl.Position,
            _ => throw new InvalidOperationException("Nach dem Neuordnen fehlt eine freie Position.")
        };
    }

    private static Platzentscheidung Bestimme(int index, Platznachbarn nachbarn)
    {
        var hoechsterBekannterNachbar = nachbarn.Rechts ?? nachbarn.Links;
        return Platzvergabe.Bestimme(index, nachbarn.Links, nachbarn.Rechts, hoechsterBekannterNachbar);
    }
}
