using KanbanE.BL.Benutzer;
using KanbanE.BL.Vorlieben;
using KanbanE.Web.Api;
using KanbanE.Web.Vorlieben;

namespace KanbanE.Web.Anmeldung;

internal static class Anmeldeendpunkt
{
    public static void Bilde(IEndpointRouteBuilder app, VorliebenAuskunft vorlieben)
    {
        Func<HttpContext, Task<IResult>> lies = async kontext =>
        {
            var benutzer = Anmeldepflicht.BenutzerAus(kontext);
            var zugang = Anmeldepflicht.Zugangstext(benutzer.Zugang);
            var satz = await LiesVorliebenAsync(vorlieben, benutzer.Id, kontext);
            if (satz is null)
            {
                return Bremsantwort.Ueberlastet(kontext.Response, "vorlieben.ueberlastet");
            }

            return Results.Ok(new Werantwort(benutzer.Anmeldename, benutzer.Kuerzel, Instanzrecht.DarfSignalePflegen(benutzer),
                Instanzrecht.DarfKuerzelAendern(benutzer), Instanzrecht.DarfMenschenStilllegen(benutzer), Instanzrecht.DarfAnmeldungEinrichten(benutzer), zugang,
                benutzer.MussPasswortAendern, Vorliebenantwort.Aus(satz)));
        };
        app.MapGet("/api/wer", lies).AuchMitKey().AuchBeiPasswortpflicht().Beschreibe("Nennt Anmeldename, Kürzel, Recht zur Signalpflege, Recht zum Ändern von Kürzeln, Recht zum Stilllegen von Menschen, Recht zur Benutzerverwaltung (Anmeldung einrichten; nur Superadmin mit Sitzung), Zugang, Passwortpflicht und die Vorlieben (Thema) des angemeldeten Benutzers.").Produces<Werantwort>()
            .Fehler(503, "vorlieben.ueberlastet");
    }

    private static async Task<Anzeigevorlieben?> LiesVorliebenAsync(VorliebenAuskunft vorlieben, int benutzerId, HttpContext kontext)
    {
        try
        {
            return await vorlieben.LiesAsync(benutzerId, kontext.RequestAborted);
        }
        catch (VorliebenUeberlastetException)
        {
            return null;
        }
    }
}
