using System.Text.Json;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Benutzer;

internal static class EingerichteteInstanz
{
    internal static async Task<(string Cookie, string Ordner)> RichteEinAsync(Testinstanz instanz, string passwort = SuperadminFestlegen.Beispielpasswort)
    {
        var cookie = await LegeNurSuperadminFestAsync(instanz, passwort);
        var ordner = await LegeAblageFestAsync(instanz, cookie);
        return (cookie, ordner);
    }

    internal static async Task<string> LegeNurSuperadminFestAsync(Testinstanz instanz, string passwort = SuperadminFestlegen.Beispielpasswort)
    {
        var inhalt = JsonSerializer.Serialize(new { passwort });
        var antwort = await instanz.SendeAsync(new Apianfrage(HttpMethod.Post, SuperadminFestlegen.Einrichtungspfad, inhalt, "application/json"));
        var cookie = SuperadminFestlegen.SitzungscookieAus(antwort);
        if (antwort.Status != 200 || cookie is null)
        {
            throw new InvalidOperationException($"Die Passwort-Festlegung antwortete {antwort.Status}: {antwort.Inhalt}");
        }

        return cookie;
    }

    internal static async Task<string> VervollstaendigeBestandAsync(Testinstanz instanz)
    {
        var cookie = await MeldeAnAsync(instanz, "superadmin", SuperadminFestlegen.Beispielpasswort);
        await LegeAblageFestAsync(instanz, cookie);
        return cookie;
    }

    internal static async Task<string> MeldeAnAsync(Testinstanz instanz, string anmeldename, string passwort)
    {
        var inhalt = JsonSerializer.Serialize(new { anmeldename, passwort });
        var antwort = await instanz.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/sitzung", inhalt, "application/json"));
        return SuperadminFestlegen.SitzungscookieAus(antwort)
            ?? throw new InvalidOperationException($"Die Anmeldung im Bestand antwortete {antwort.Status}: {antwort.Inhalt}");
    }

    internal static async Task<string> LegeAblageFestAsync(Testinstanz instanz, string cookie)
    {
        var ordner = instanz.NeuerAblageordner();
        var antwort = await SendeAblageAsync(instanz, ordner, cookie);
        if (antwort.Status != 200)
        {
            throw new InvalidOperationException($"Die Ablage-Festlegung antwortete {antwort.Status}: {antwort.Inhalt}");
        }
        return ordner;
    }

    internal static Task<Apiantwort> SendeAblageAsync(Testinstanz instanz, string pfad, string? cookie,
        string? herkunft = null, string? abrufStelle = null, string typ = "application/json")
    {
        var inhalt = JsonSerializer.Serialize(new { pfad });
        return SendeAblagekoerperAsync(instanz, inhalt, cookie, herkunft, abrufStelle, typ);
    }

    internal static Task<Apiantwort> SendeAblagekoerperAsync(Testinstanz instanz, string inhalt, string? cookie,
        string? herkunft = null, string? abrufStelle = null, string typ = "application/json") =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/einrichtung/ablage", inhalt, typ, cookie, herkunft, abrufStelle));
}
