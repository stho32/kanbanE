using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Benutzer;

// Ereignisstrom unter der Pflicht (Angriffsmatrix I0017 E1, E6).
internal sealed partial class VergebenesPasswort
{
    public async Task DannOeffnetSichKeinStromAsync(string cookieVonJb)
    {
        var varianten = new (string Methode, string Pfad, string? LetzteId)[]
        {
            ("GET", "/api/ereignisse?board=entwicklung", null),
            ("GET", "/api/ereignisse?board=entwicklung", "0"),
            ("GET", "/api/ereignisse", null),
            ("GET", "/api/ereignisse?board=%00", null),
            ("HEAD", "/api/ereignisse?board=entwicklung", null),
            ("GET", "/api/ereignisse/?board=entwicklung", null),
            ("GET", "/API/EREIGNISSE?board=entwicklung", null)
        };
        foreach (var (methode, pfad, letzteId) in varianten)
        {
            IReadOnlyList<KeyValuePair<string, string>> koepfe = letzteId is null
                ? [new("Accept", "text/event-stream")]
                : [new("Accept", "text/event-stream"), new("Last-Event-ID", letzteId)];
            var antwort = await _api.RufeAsync(methode, pfad, cookieVonJb, zusatzkoepfe: koepfe);
            Assert.That(antwort.Status, Is.EqualTo(403), $"{methode} {pfad}");
            Assert.That(antwort.Kopfzeilen, Has.None.StartWith("content-type: text/event-stream"), $"{methode} {pfad}");
            if (methode == "GET")
            {
                Assert.That(PasswortpflichtApi.Fehler(antwort), Is.EqualTo(PasswortpflichtApi.Fehlercode), pfad);
                Assert.That(antwort.Inhalt, Does.Not.Contain("herzschlag"));
            }
        }
    }

    // Nach dem Wechsel legt jb ein eigenes Board an (sein Recht) und öffnet dessen Strom mit derselben Sitzung (E6).
    public async Task DannOeffnetDieselbeSitzungDenStromAsync(string cookie)
    {
        var board = await _api.SendeKoerperAsync("POST", "/api/boards", """{"titel":"Jonas Strom"}""", cookie);
        Assert.That(board.Status, Is.EqualTo(201), board.Inhalt);
        await instanz.LiesStromAsync($"/api/ereignisse?board={Textfeld(board, "slug")}", cookie, _ => Task.CompletedTask, 20);
    }

    // Tiefenverteidigung (Angriffsmatrix I0017 E4): greift die Pflicht bei offenem Strom, obwohl die Sitzung bleibt,
    // endet der Strom am Herzschlag mit Grund „passwortpflicht“. Nur über eine verletzte Invariante der Testumgebung erreichbar.
    public async Task DannEndetEinOffenerStromAmHerzschlagWennDiePflichtGreiftAsync(string cookie)
    {
        var board = await _api.SendeKoerperAsync("POST", "/api/boards", """{"titel":"Jonas Herzschlag"}""", cookie);
        Assert.That(board.Status, Is.EqualTo(201), board.Inhalt);
        await instanz.LiesStromAsync($"/api/ereignisse?board={Textfeld(board, "slug")}", cookie, async lies =>
        {
            await Passwortpflichtsetzer.SetzeBeiBestehenderSitzungAsync(datenbank.Verbindungszeichenfolge, Jb);
            await DannNenntWerDiePflichtAsync(cookie, true);
            Assert.ThrowsAsync<EndOfStreamException>(async () => await lies());
        }, 40);

        var ende = DateTime.UtcNow.AddSeconds(10);
        while (!instanz.Konsolenprotokoll().Any(IstStromEndeDurchPflicht) && DateTime.UtcNow < ende)
        {
            await Task.Delay(50);
        }

        Assert.That(instanz.Konsolenprotokoll().Any(IstStromEndeDurchPflicht), Is.True, "das Protokoll nennt strom.beendet grund=passwortpflicht");
    }

    // Angriffsmatrix I0017 E3 und I0019–I0021 H10: das Neusetzen (R00036) löscht die Sitzungen; das gestohlene Cookie gilt sofort nicht mehr,
    // ein offener Strom endet spätestens am nächsten Herzschlag.
    public async Task DannEndetEinOffenerStromWennDerSuperadminNeuSetztAsync(string cookie)
    {
        var board = await _api.SendeKoerperAsync("POST", "/api/boards", """{"titel":"Jonas Neusetzen"}""", cookie);
        Assert.That(board.Status, Is.EqualTo(201), board.Inhalt);
        await instanz.LiesStromAsync($"/api/ereignisse?board={Textfeld(board, "slug")}", cookie, async lies =>
        {
            var gesetzt = await DerSuperadminSetztNeuAsync(Jb, "jb-neu-gesetzt-2026");
            Assert.That(gesetzt.Status, Is.EqualTo(204), gesetzt.Inhalt);
            Assert.That((await _api.WerAsync(cookie)).Status, Is.EqualTo(401), "das Cookie gilt sofort nicht mehr");
            Assert.ThrowsAsync<EndOfStreamException>(async () =>
            {
                while (true)
                {
                    await lies();
                }
            });
        }, 45);
    }

    private static bool IstStromEndeDurchPflicht(Protokollzeile zeile) => zeile.Ereignis == "strom.beendet" && zeile.Text("grund") == "passwortpflicht";
}
