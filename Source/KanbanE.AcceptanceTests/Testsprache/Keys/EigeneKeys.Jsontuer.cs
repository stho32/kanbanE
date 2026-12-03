using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Keys;

internal sealed partial class EigeneKeys
{
    // R00060 K2, Angriffsmatrix I0207 F1: der Feldname wird vor und hinter „name“ gelesen.
    public async Task DannWeistDieAnlageEinenFeldnamenMitErsatzzeichenAbAsync()
    {
        var vorher = await AnzahlKeysAsync(mi);
        foreach (var inhalt in new[] { """{"\ud83d":"a","name":"x"}""", """{"name":"x","\ud83d":"a"}""" })
        {
            ApiKeyApi.PruefeAbgewiesen(await _api.SendeAnlageAsync(inhalt, mi), 400, "anfrage.ungueltig");
        }

        Assert.That(await AnzahlKeysAsync(mi), Is.EqualTo(vorher));
    }
}
