using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture, Category("Akzeptanz")]
public sealed class KartenmetadatenTests
{
    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_mi_Board_und_Kartenseiten_liest_dann_bleiben_die_Felder_auch_ohne_Klassenvorgabe(bool entfernt)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieVorgabeBugUndFeatureAsync();
        await fall.WennDerSuperadminDieFelderSetztAsync(fall.Login,
            new { klasse = "bug", labels = new[] { "ui", "team:web", "a,b" }, faellig = "2026-12-24" });
        if (entfernt)
        {
            await fall.GegebenDerSuperadminEntferntDieKlasseAsync("bug");
        }

        var ergebnisse = await fall.WennDasBoardUndSeineKartenseitenGelesenWerdenAsync();

        foreach (var login in KartenVon(ergebnisse, fall.Login))
        {
            Assert.That(Text(login, "klasse"), Is.EqualTo("bug"));
            Assert.That(Text(login, "faellig"), Is.EqualTo("2026-12-24"));
            Assert.That(login.GetProperty("labels").EnumerateArray().Select(label => label.GetString()),
                Is.EqualTo(new[] { "ui", "team:web", "a,b" }));
        }

        foreach (var rechnung in KartenVon(ergebnisse, fall.Rechnung))
        {
            Assert.That(rechnung.GetProperty("klasse").ValueKind, Is.EqualTo(JsonValueKind.Null));
            Assert.That(rechnung.GetProperty("faellig").ValueKind, Is.EqualTo(JsonValueKind.Null));
            Assert.That(rechnung.GetProperty("labels").GetArrayLength(), Is.Zero);
        }
    }

    [Test]
    public async Task Wenn_mi_die_Herkunft_liest_dann_gelten_ihre_Reihenfolge_und_das_heutige_Kuerzel()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieAnwendungAsync("kd", "kanbanD");
        await fall.GegebenDieAnwendungAsync("gw", "gitreviewA");
        await fall.GegebenDieHerkuenfteAsync(fall.Login, "kd", ["i0007", "R00014", "I0007"]);
        await fall.GegebenDieHerkunftAsync(fall.Login, "gw:a,b");

        var vorher = await fall.WennDasBoardUndSeineKartenseitenGelesenWerdenAsync();
        await fall.WennDerSuperadminDasAnwendungskuerzelWechseltAsync("kd", "kdx");
        var nachher = await fall.WennDasBoardUndSeineKartenseitenGelesenWerdenAsync();

        foreach (var karte in KartenVon(vorher, fall.Login))
        {
            Assert.That(AufgabeLesen.Herkunft(karte), Is.EqualTo(new[] { "gw:a,b", "kd:I0007", "kd:R00014", "kd:i0007" }));
        }
        foreach (var karte in KartenVon(nachher, fall.Login))
        {
            Assert.That(AufgabeLesen.Herkunft(karte), Is.EqualTo(new[] { "gw:a,b", "kdx:I0007", "kdx:R00014", "kdx:i0007" }));
        }
        foreach (var karte in KartenVon(nachher, fall.Rechnung))
        {
            Assert.That(AufgabeLesen.Herkunft(karte), Is.Empty);
        }
    }

    private static JsonElement[] KartenVon(JsonElement[] ergebnisse, Guid aufgabe)
    {
        var karten = ergebnisse.SelectMany(liste => liste.EnumerateArray())
            .Where(karte => karte.GetProperty("aufgabe").GetGuid() == aufgabe).ToArray();
        Assert.That(karten, Has.Length.EqualTo(2), "Karte in der Board-Antwort und in der Kartenseite");
        return karten;
    }

    private static string? Text(JsonElement karte, string feld)
    {
        Assert.That(karte.TryGetProperty(feld, out var wert), Is.True, $"Karte nennt {feld}");
        return wert.GetString();
    }
}
