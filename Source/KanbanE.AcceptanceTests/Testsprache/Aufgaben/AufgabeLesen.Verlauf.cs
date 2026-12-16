using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

// Bausteine der Testfälle „Verlauf der Karte über die API“ (R00169, ADR-0121) in der Testwelt aus R00042: Login nur auf „Entwicklung“, Rechnung auch auf „Personal“, Gehalt nur auf „Personal“.
internal sealed partial class AufgabeLesen
{
    // `abfrage` ist der Rest nach dem Pfad (leer oder mit „?“), unverändert wie gesendet.
    public Task<Apiantwort> WennDerVerlaufGelesenWirdAsync(string? cookie, string kennung, string abfrage = "", string? autorisierung = null) =>
        _welt.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, $"{Pfadanfang}{kennung}/verlauf{abfrage}", Cookie: cookie, Autorisierung: autorisierung, KoerperbytesLesen: true));

    // Beliebiger Pfad unter dem Weg (Schreibweisen, andere Methoden): die Anfrage geht unverändert hinaus.
    public Task<Apiantwort> WennDerPfadGesendetWirdAsync(string? cookie, HttpMethod methode, string pfad) =>
        _welt.Instanz.SendeAsync(new Apianfrage(methode, pfad, Cookie: cookie, KoerperbytesLesen: true));

    public async Task<IReadOnlyList<Testumgebung.Protokollzeile>> DasProtokollNachDemBeendenAsync()
    {
        await _welt.WennDerServerGeordnetBeendetWirdAsync();
        return _welt.Konsolenprotokoll();
    }

    public async Task WennMiDenTitelAendertUndZweimalBewegtAsync(Guid aufgabe, string neuerTitel)
    {
        var mi = await MiAsync();
        var geaendert = await WennFelderGesendetWerdenAsync(mi, aufgabe, new { titel = neuerTitel });
        Assert.That(geaendert.Status, Is.EqualTo(200), geaendert.Inhalt);
        foreach (var spalte in new[] { "Erledigt", "Zu erledigen" })
        {
            var bewegt = await WennBewegtWirdAsync(mi, AufgabeAnlegen.Board, aufgabe, await _welt.SpalteAsync(AufgabeAnlegen.Board, spalte));
            Assert.That(bewegt.Status, Is.EqualTo(200), bewegt.Inhalt);
        }
    }

    // Die Rechnung steht auch auf „Personal“; dort wird sie zugefügt und bewegt, mi sieht das Board nicht.
    public async Task GegebenDieRechnungWurdeAufPersonalZugefuegtUndBewegtAsync()
    {
        var benutzer = await BenutzerIdAsync(AnmeldenUndAbmelden.Mi);
        var person = await PersonIdAsync(AnmeldenUndAbmelden.Mi);
        await Verlaufsbestand.FuegeWechselAsync(_welt.Testdatenbank, Rechnung, "personal", null, "In Arbeit", 2, benutzer, person);
        await Verlaufsbestand.FuegeWechselAsync(_welt.Testdatenbank, Rechnung, "personal", "In Arbeit", "Zu erledigen", 3, benutzer, person);
    }

    // `anzahl` sichtbare Bewegungen auf „Entwicklung“, abwechselnd zwischen „In Arbeit“ und „Erledigt“, im Abstand einer Sekunde, eine Stunde vor der Gegenwart (spätere Änderungen stehen darüber); die neueste ist nachgetragen, wenn verlangt.
    public async Task GegebenDieAufgabeWurdeOftBewegtAsync(Guid aufgabe, int anzahl, bool neuesteNachgetragen = false)
    {
        var benutzer = await BenutzerIdAsync(AnmeldenUndAbmelden.Mi);
        var person = await PersonIdAsync(AnmeldenUndAbmelden.Mi);
        for (var i = 0; i < anzahl; i++)
        {
            var gerade = i % 2 == 0;
            await Verlaufsbestand.FuegeWechselAsync(_welt.Testdatenbank, aufgabe, "entwicklung", gerade ? "In Arbeit" : "Erledigt", gerade ? "Erledigt" : "In Arbeit",
                i - 3600, benutzer, person, nachgetragen: neuesteNachgetragen && i == anzahl - 1);
        }
    }

    public static IReadOnlyList<JsonElement> Eintraege(JsonElement antwort) => antwort.GetProperty("eintraege").EnumerateArray().ToList();
}
