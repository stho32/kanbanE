using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Handelnde;
using KanbanE.BL.Personen;
using KanbanE.BL.Vorlieben;
using KanbanE.Web.Api;
using KanbanE.Web.Vorlieben;

namespace KanbanE.Web.Anmeldung;

internal static class Anmeldeendpunkt
{
    public static void Bilde(IEndpointRouteBuilder app, VorliebenAuskunft vorlieben, Handelndenaufloesung handelnde)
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

            var person = await LiesHandelndePersonAsync(handelnde, benutzer, kontext);
            return Results.Ok(new Werantwort(benutzer.Anmeldename, benutzer.Kuerzel, Instanzrecht.DarfSignalePflegen(benutzer),
                Instanzrecht.DarfKuerzelAendern(benutzer), Instanzrecht.DarfMenschenStilllegen(benutzer), Instanzrecht.DarfAnmeldungEinrichten(benutzer), zugang,
                benutzer.MussPasswortAendern, Vorliebenantwort.Aus(satz), person, benutzer.Handelnde is not null));
        };
        app.MapGet("/api/wer", lies).Wirkung(Wirkungen.Eigen).AuchMitKey().AuchBeiPasswortpflicht().Beschreibe("Nennt Anmeldename, Kürzel, Recht zur Signalpflege, Recht zum Ändern von Kürzeln, Recht zum Stilllegen von Menschen, Recht zur Benutzerverwaltung (Anmeldung einrichten; nur Superadmin mit Sitzung), Zugang, Passwortpflicht und die Vorlieben (Thema und Tastenkürzel) des angemeldeten Benutzers.").Produces<Werantwort>()
            .Fehler(503, "vorlieben.ueberlastet");
    }

    private static async Task<Werperson> LiesHandelndePersonAsync(Handelndenaufloesung handelnde, AngemeldeterBenutzer benutzer, HttpContext kontext)
    {
        var handelnder = benutzer.Handelnde;
        if (handelnder is not null)
        {
            return new Werperson(handelnder.Kuerzel, handelnder.Name, Artentext(handelnder.Art));
        }

        var eigene = await handelnde.LiesEigenePersonAsync(benutzer, kontext.RequestAborted);
        if (eigene is null)
        {
            throw new InvalidOperationException("Der angemeldete Benutzer hat keine Person.");
        }

        return new Werperson(eigene.Kuerzel, eigene.Name, Artentext(eigene.Art));
    }

    private static string Artentext(Personenart art) => art switch
    {
        Personenart.Mensch => "mensch",
        Personenart.Agent => "agent",
        _ => throw new ArgumentOutOfRangeException(nameof(art))
    };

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
