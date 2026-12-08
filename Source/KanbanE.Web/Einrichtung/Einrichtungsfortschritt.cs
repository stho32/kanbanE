using KanbanE.BL.Instanz;

namespace KanbanE.Web.Einrichtung;

// Nach einem gelungenen Schritt der Einrichtung (Superadmin, Ablage festgelegt) gilt das Gemerkte von
// GET /api/instanz nicht mehr; sonst zeigte die Oberfläche bis zu 2 s den alten Schritt.
internal static class Einrichtungsfortschritt
{
    public static void Setze(IApplicationBuilder app, Instanzgesundheit gesundheit)
    {
        app.Use(async (kontext, weiter) =>
        {
            await weiter(kontext);
            var warSchritt = HttpMethods.IsPost(kontext.Request.Method) && IstSchritt(kontext.Request.Path);
            var istGelungen = kontext.Response.StatusCode is >= 200 and < 300;
            if (warSchritt && istGelungen)
            {
                gesundheit.Verwerfe();
            }
        });
    }

    private static bool IstSchritt(PathString pfad) =>
        pfad.Equals(new PathString(Einrichtungsendpunkt.Pfad), StringComparison.OrdinalIgnoreCase)
        || pfad.Equals(new PathString(Ablageendpunkt.Pfad), StringComparison.OrdinalIgnoreCase);
}
