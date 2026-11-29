namespace KanbanE.BL.Boards.Platzierung;

internal static class Platzvergabe
{
    internal const long Raster = 1L << 20;

    public static Platzentscheidung Bestimme(int index, long? links, long? rechts, long? hoechste)
    {
        var liegtOben = index <= 0 || hoechste is null;
        if (liegtOben)
        {
            return new Platzentscheidung.Oben();
        }

        if (rechts is null)
        {
            return BestimmeEnde(hoechste!.Value);
        }

        var linksVonDerLuecke = links.GetValueOrDefault();
        var luecke = (Int128)rechts.Value - linksVonDerLuecke;
        if (luecke < 2)
        {
            return new Platzentscheidung.Neuordnen();
        }

        return new Platzentscheidung.Zahl(linksVonDerLuecke + (long)(luecke / 2));
    }

    private static Platzentscheidung BestimmeEnde(long hoechste)
    {
        var hatNochPlatz = hoechste <= long.MaxValue - Raster;
        if (!hatNochPlatz)
        {
            return new Platzentscheidung.Neuordnen();
        }

        return new Platzentscheidung.Zahl(hoechste + Raster);
    }
}

internal abstract record Platzentscheidung
{
    internal sealed record Oben : Platzentscheidung;
    internal sealed record Zahl(long Position) : Platzentscheidung;
    internal sealed record Neuordnen : Platzentscheidung;
}
