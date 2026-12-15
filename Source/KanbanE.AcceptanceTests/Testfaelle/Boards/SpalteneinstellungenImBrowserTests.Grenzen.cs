using KanbanE.AcceptanceTests.Testsprache.Boards;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

// R00149 F0121 B1536 (I0076): Seite und Server urteilen gleich — Abtastung gegen den echten Server an den Rändern: WIP-Grenze 0, 1, 9999, 10000 und Notiz aus 200 und 201 Emoji (Codepunkte,
// nicht UTF-16-Einheiten); die Seite sendet einen Wert genau dann, wenn der Server ihn mit 200 annimmt, und meldet ihn sonst am Feld, ohne zu senden.
public sealed partial class SpalteneinstellungenImBrowserTests
{
    [Test]
    public async Task Wenn_WIP_und_Notiz_an_den_Raendern_probiert_werden_dann_urteilen_Seite_und_Server_gleich()
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();
        var inArbeit = await welt.Einrichten.IdAsync("In Arbeit");
        await using var mi = await welt.Einrichten.ImBrowserAufEntwicklungAsync("mi");
        await mi.OeffneSpaltenUeberEinrichtenAsync();
        var emoji200 = string.Concat(Enumerable.Repeat("😀", 200));
        var emoji201 = emoji200 + "😀";
        var faelle = new List<(string Feld, string Wert, bool ServerNimmtAn)>();

        foreach (var (feld, nr, wert) in new[]
                 {
                     ("wipGrenze", Wip, "0"), ("wipGrenze", Wip, "1"), ("wipGrenze", Wip, "9999"), ("wipGrenze", Wip, "10000"),
                     ("notiz", Notiz, emoji200), ("notiz", Notiz, emoji201)
                 })
        {
            var eingabe = feld == "wipGrenze" ? mi.WipFeld("In Arbeit") : mi.NotizFeld("In Arbeit");
            var seiteSendet = await mi.SeiteSendetDenWertAsync("In Arbeit", eingabe, nr, wert);
            var rumpf = feld == "wipGrenze" ? $$"""{"wipGrenze":{{wert}}}""" : System.Text.Json.JsonSerializer.Serialize(new { notiz = wert });
            var server = await welt.Einrichten.Api.StelleEinAsync("entwicklung", inArbeit.ToString(), welt.Einrichten.Mi, rumpf);
            Assert.That(server.Status, Is.AnyOf(200, 400), server.Inhalt);
            faelle.Add((feld, wert.Length > 20 ? $"{wert.EnumerateRunes().Count()} Zeichen" : wert, server.Status == 200));
            Assert.That(seiteSendet, Is.EqualTo(server.Status == 200), $"{feld} {faelle[^1].Wert}: Seite sendet {seiteSendet}, Server antwortet {server.Status}");
        }

        Assert.That(faelle.Select(fall => fall.ServerNimmtAn), Is.EqualTo(new[] { false, true, true, false, true, false }), "Positivkontrolle: der Server urteilt an den Rändern wie die Anforderung");
    }
}
