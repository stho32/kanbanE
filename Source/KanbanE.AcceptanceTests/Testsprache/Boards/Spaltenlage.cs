using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Boards;

internal sealed class Spaltenlage(Rechtevergabe rechte) : IAsyncDisposable
{
    public const string Offen = "Zu erledigen";
    public const string Arbeit = "In Arbeit";
    public const string Fertig = "Erledigt";
    public static string[] Spalten => [Offen, Arbeit, Fertig];

    public static async Task<Spaltenlage> GegebenEntwicklungAsync()
    {
        var rechte = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        try
        {
            await rechte.GegebenHatAsync("tk", "bearbeiten");
            await rechte.GegebenHatAsync("jb", "eingeladen");
            return new Spaltenlage(rechte);
        }
        catch
        {
            await rechte.DisposeAsync();
            throw;
        }
    }

    public async Task<Anmeldeseite> WennEntwicklungOeffnetAsync(string person, int breite = 1280, bool dunkel = false)
    {
        var seite = await rechte.MeldeImBrowserAnAsync(person, dunkel, breite, alsTouch: breite != 1280);
        try
        {
            await seite.Spaltenlage.WechsleBoardAsync(Rechtevergabe.Board);
            await seite.Boardsicht.ZeigtTitelAsync("Entwicklung");
            return seite;
        }
        catch
        {
            await seite.DisposeAsync();
            throw;
        }
    }

    public Task GegebenPlanungAsync() => rechte.LegeBoardAnAsync("mi", "Planung");

    public Task BenenneUmAsync(string bisher, string neu) =>
        Spaltenbenennung.BenenneAsync(rechte.Verbindung, Rechtevergabe.Board, bisher, neu);

    public async Task GegebenVierSpaltenAsync()
    {
        await BenenneUmAsync(Fertig, "Prüfung");
        await SpaltenmenueBestand.ErgaenzeSpaltenAsync(rechte.Verbindung, Rechtevergabe.Board, [Fertig]);
    }

    public async Task GegebenLangerAnmeldenameAsync()
    {
        await rechte.GegebenBenutzerAsync("lg", "Langer Name", new string('w', 64));
        await rechte.GegebenHatAsync("lg", "administrator");
    }

    public async Task<string[]> GegebenSiebenFertigeKartenAsync()
    {
        string[] titel = [.. Enumerable.Range(1, 7).Select(nummer => $"Fertige Karte {nummer}")];
        foreach (var kartenname in titel)
        {
            await GegebenKarteAsync(Fertig, kartenname);
        }

        Array.Reverse(titel);
        return titel;
    }

    public async Task<Guid> GegebenKarteAsync(string spalte, string titel)
    {
        var spaltenId = await IdDerSpalteAsync(spalte);
        var antwort = await new AufgabeApi(rechte.Instanz).LegeAnAsync(rechte.Cookie("mi"), titel, Rechtevergabe.Board, spalte: spaltenId);
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        using var angelegt = JsonDocument.Parse(antwort.Inhalt);
        return angelegt.RootElement.GetProperty("id").GetGuid();
    }

    public async Task WennTomNachErledigtBewegtAsync(Guid karte)
    {
        var spaltenId = await IdDerSpalteAsync(Fertig);
        var antwort = await new BoardApi(rechte.Instanz).BewegeAsync(Rechtevergabe.Board, rechte.Cookie("tk"), karte, spaltenId, 1);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
    }

    public Task<int> IdDerSpalteAsync(string name) => Datenbankleser.SpalteAsync(rechte.Verbindung, Rechtevergabe.Board, name);

    public ValueTask DisposeAsync() => rechte.DisposeAsync();
}
