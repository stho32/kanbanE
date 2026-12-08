using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Boards;

internal sealed class BoardDuplizieren(AnmeldenUndAbmelden anmeldung, string cookie, Apiantwort vorlage) : IAsyncDisposable
{
    private const string Vorlage = "vorlage-projekt";
    private const string Projekt = "projekt-alpha";
    private readonly BoardApi _api = new(anmeldung.Instanz);
    private Apiantwort? _antwort;

    public static async Task<BoardDuplizieren> GegebenMirasVorlageAsync()
    {
        var anmeldung = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        try
        {
            var cookie = await anmeldung.GegebenMiIstAngemeldetAsync();
            var api = new BoardApi(anmeldung.Instanz);
            var angelegt = await api.LegeAnAsync("Vorlage Projekt", cookie);
            BoardAnlegen.DannIstDasBoardAngelegt(angelegt, "Vorlage Projekt", Vorlage);
            var vorlage = await api.LiesAsync(Vorlage, cookie);
            Assert.That(vorlage.Status, Is.EqualTo(200), vorlage.Inhalt);
            return new BoardDuplizieren(anmeldung, cookie, vorlage);
        }
        catch
        {
            await anmeldung.DisposeAsync();
            throw;
        }
    }

    public async Task WennMiraDieVorlageDupliziertAsync() =>
        _antwort = await _api.SendeKopieAsync(Vorlage, """{"titel":"Projekt Alpha"}""", cookie);

    public async Task WennMiraMitZuGrossemKoerperDupliziertAsync(bool gestueckelt)
    {
        var rumpf = """{"titel":"Projekt Alpha"}""".PadRight(2049);
        _antwort = await _api.SendeKopieAsync(Vorlage, rumpf, cookie, gestueckelt);
    }

    public async Task DannGibtEsEinNeuesProjektUndDieVorlageIstUnveraendertAsync()
    {
        var antwort = FordereAntwort();
        BoardAnlegen.DannIstDasBoardAngelegt(antwort, "Projekt Alpha", Projekt);
        var kopie = await _api.LiesAsync(Projekt, cookie);
        Assert.That(kopie.Status, Is.EqualTo(200), kopie.Inhalt);
        var nachher = await _api.LiesAsync(Vorlage, cookie);
        Assert.That(nachher.Inhalt, Is.EqualTo(vorlage.Inhalt));
    }

    public async Task DannWirdDieZuGrosseAnfrageAbgewiesenAsync()
    {
        BoardAnlegen.DannWurdeAbgewiesen(FordereAntwort(), 413, "anfrage.zu-gross");
        var bestand = await Datenbankleser.BoardbestandAsync(anmeldung.TestdatenbankVerbindung);
        Assert.That(bestand, Is.EqualTo(new[] { 1, 1, 3, 1, 1 }));
    }

    private Apiantwort FordereAntwort() =>
        _antwort ?? throw new InvalidOperationException("Die Kopieranfrage wurde nicht gesendet.");

    public ValueTask DisposeAsync() => anmeldung.DisposeAsync();
}
