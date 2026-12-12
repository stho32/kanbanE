using KanbanE.BL.Aufgaben.Kommentare;

namespace KanbanE.Web.Aufgaben;

// Dünner Adapter: die Tür (Jsonanfrage.LiesObjektMitNachtrag, dritter Weg mit `zeitpunkt` nach Anlegen und Bewegen, ADR-0080) und der Leser im BL
// (Kommentarkoerperleser) urteilen; hier steht keine Regel. Ein Körper hinter der Tür, der kein Objekt ist, ist anfrage.ungueltig.
internal static class Kommentaranfrageleser
{
    public static Kommentarkoerper Lies(byte[] koerper)
    {
        using var dokument = Jsonanfrage.LiesObjektMitNachtrag(koerper);
        if (dokument is null)
        {
            return Kommentarkoerper.Abgewiesen("anfrage.ungueltig");
        }

        return Kommentarkoerperleser.Lies(dokument.RootElement);
    }
}
