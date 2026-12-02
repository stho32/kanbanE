using System.Text.Json;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Benutzer;

// Markenpasswort über alle Ausgänge des Wechsels (Angriffsmatrix I0017 I1, Leitplanke 11).
internal sealed partial class VergebenesPasswort
{
    public const string Marke = "Marke-7f3a-Passwort";
    private const string Suchkontrolle = "Pflicht-Protokoll-Suchkontrolle";

    public async Task DannStehtKeinPasswortImProtokollAsync(string cookieVonJb)
    {
        var gesendet = new List<string>();
        async Task<Apiantwort> SendeAsync(string inhalt, string typ = "application/json", string? autorisierung = null)
        {
            gesendet.Add(inhalt);
            return await _api.SendeKoerperAsync("PUT", PasswortpflichtApi.Passwortweg, inhalt, autorisierung is null ? cookieVonJb : null, autorisierung, typ);
        }

        PasswortpflichtApi.PruefeGesperrt(await _api.SendeKoerperAsync("POST", "/api/boards", """{"titel":"Marke-Board-17"}""", cookieVonJb), "Board");
        Assert.That(PasswortpflichtApi.Fehler(await SendeAsync(JsonSerializer.Serialize(new { bisheriges = Marke, neues = Marke }))), Is.EqualTo("passwort.unveraendert"));
        Assert.That(PasswortpflichtApi.Fehler(await SendeAsync(JsonSerializer.Serialize(new { bisheriges = Marke, neues = EigenesVonJb }))), Is.EqualTo("passwort.bisheriges-falsch"));
        Assert.That(PasswortpflichtApi.Fehler(await SendeAsync(JsonSerializer.Serialize(new { bisheriges = Vergebenes, neues = "Marke-7f3a" }))), Is.EqualTo("passwort.zu-kurz"));
        Assert.That(PasswortpflichtApi.Fehler(await SendeAsync(JsonSerializer.Serialize(new { bisheriges = Marke, neues = Marke }), "text/plain")), Is.EqualTo("anfrage.kein-json"));
        Assert.That(PasswortpflichtApi.Fehler(await SendeAsync("{\"bisheriges\":\"" + Marke)), Is.EqualTo("anfrage.ungueltig"));
        Assert.That((await SendeAsync(JsonSerializer.Serialize(new { bisheriges = Marke, neues = Marke + new string('x', 16 * 1024) }))).Status, Is.EqualTo(413));
        var gewechselt = await SendeAsync(JsonSerializer.Serialize(new { bisheriges = Vergebenes, neues = Marke }));
        Assert.That(gewechselt.Status, Is.EqualTo(204), gewechselt.Inhalt);
        Assert.That(gesendet.All(inhalt => inhalt.Contains("Marke-7f3a", StringComparison.Ordinal)), Is.True, "Positivkontrolle: die Marke steht im Gesendeten.");
        Assert.That((await _api.RufeAsync("GET", "/api/wer/" + Suchkontrolle, cookieVonJb)).Status, Is.EqualTo(404));
        await instanz.BeendeGeordnetAsync();

        foreach (var zeilen in new[] { instanz.Konsolenausgabe().ToArray(), instanz.RoheDateizeilen().ToArray() })
        {
            Assert.That(zeilen.Count(zeile => zeile.Contains(Suchkontrolle, StringComparison.Ordinal)), Is.GreaterThan(0), "Positivkontrolle der Suche");
            foreach (var teil in new[] { "Marke-7f", "7f3a-Pas", "Startpasswort", "jb-eigenes", "Marke-Board" })
            {
                Assert.That(zeilen.Count(zeile => zeile.Contains(teil, StringComparison.Ordinal)), Is.Zero, teil);
            }

            var eintraege = zeilen.Select(Protokollzeile.Lies).OfType<Protokollzeile>().ToArray();
            Assert.That(eintraege.Any(zeile => zeile.Ereignis == "passwort.geaendert" && zeile.Text("pflicht") == "ja"), Is.True);
            Assert.That(eintraege.Any(zeile => zeile.Ereignis == "passwort.aenderung-abgewiesen" && zeile.Text("grund") == "passwort.unveraendert"), Is.True);
        }
    }
}
