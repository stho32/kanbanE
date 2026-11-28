namespace KanbanE.BL.IntegrationTests.Benutzer.Anmelden;

internal sealed class HaltendesPasswortverfahren : ZaehlendesPasswortverfahren
{
    private static readonly TimeSpan Frist = TimeSpan.FromSeconds(30);

    private readonly SemaphoreSlim _angehalten = new(0);
    private readonly ManualResetEventSlim _freigabe = new(false);

    public async Task WarteBisAngehaltenAsync(int anzahl)
    {
        for (var erreicht = 0; erreicht < anzahl; erreicht++)
        {
            var istAngehalten = await _angehalten.WaitAsync(Frist);
            Assert.That(istAngehalten, Is.True, $"nur {erreicht} von {anzahl} Prüfungen sind angehalten");
        }
    }

    public void Halte()
    {
        while (_angehalten.Wait(0))
        {
        }

        _freigabe.Reset();
    }

    public void Gib()
    {
        _freigabe.Set();
    }

    protected override void BeiPruefung()
    {
        _angehalten.Release();
        _freigabe.Wait(Frist);
    }
}
