using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

// R00145: die Welt des Lesens (mi bearbeitet „Entwicklung“, jb ist dort eingeladen, „Gehalt prüfen“ liegt nur auf „Personal“) mit den beiden Reservierungswegen,
// je mit Sitzung oder Key und mit dem Instanz-Kopf, wie ihn der Test verlangt.
internal sealed partial class AufgabeLesen
{
    public async Task<string> GegebenJbHatEinenKeyAsync()
    {
        var angelegt = await new ApiKeyApi(_welt.Instanz).LegeAnAsync("jbkey", await JbAsync());
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        using var json = JsonDocument.Parse(angelegt.Inhalt);
        return "Bearer " + json.RootElement.GetProperty("schluessel").GetString();
    }

    public async Task<string> GegebenSuperadminHatEinenKeyAsync()
    {
        var angelegt = await new ApiKeyApi(_welt.Instanz).LegeAnAsync("sakey", Superadmin);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        using var json = JsonDocument.Parse(angelegt.Inhalt);
        return "Bearer " + json.RootElement.GetProperty("schluessel").GetString();
    }

    public Task<Apiantwort> WennReserviertOderFreigegebenWirdAsync(string methode, string aufgabe, string? cookie, string? key, params string[] instanzen)
    {
        var koepfe = instanzen.Select(wert => new KeyValuePair<string, string>("X-KanbanE-Instanz", wert)).ToList();
        return _welt.Instanz.SendeAsync(new Apianfrage(new HttpMethod(methode), $"/api/aufgaben/{aufgabe}/reservierung", Cookie: cookie, Autorisierung: key,
            Zusatzkoepfe: koepfe));
    }

    public async Task<int> ReservierungenAsync() =>
        await Datenbankleser.LiesIntAsync(Testdatenbank, "SELECT COUNT(*) FROM dbo.AufgabeReservierung");
}
