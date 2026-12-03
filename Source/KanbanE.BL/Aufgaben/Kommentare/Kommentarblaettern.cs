namespace KanbanE.BL.Aufgaben.Kommentare;

// Aus den neuesten limit + 1 Kommentaren vor der Schranke wird die Seite: aufsteigend, Cursor = Id des ältesten gezeigten, wenn es davor
// noch einen gibt.
internal static class Kommentarblaettern
{
    public static Kommentarseite Bilde(List<Kommentar> neuesteZuerst, int limit, int anzahl)
    {
        var gibtEsFruehere = neuesteZuerst.Count > limit;
        var seite = neuesteZuerst.Take(limit).Reverse().ToArray();
        long? frueher = null;
        if (gibtEsFruehere)
        {
            frueher = seite[0].Id;
        }

        return new Kommentarseite(new Kommentarliste(seite), anzahl, frueher);
    }
}
