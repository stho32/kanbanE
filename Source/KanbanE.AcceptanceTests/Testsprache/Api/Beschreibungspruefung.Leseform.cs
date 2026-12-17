using System.Globalization;
using System.Text;
using System.Text.Json;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

internal sealed partial class Beschreibungspruefung
{
    public async Task PruefeLeseformUeberJedenWegAsync()
    {
        var dokument = await _api.DokumentAsync();
        var (spalte, aufgabe) = await LegeLeseformbestandAnAsync();
        var wege = Abfragewege(spalte, aufgabe);
        PruefeAbfrageinventar(dokument, wege);
        var ohnePersonenliste = wege.Where(weg => weg.Vorlage != PersonenApi.Listenweg).ToArray();
        Assert.Throws<AssertionException>(() => PruefeAbfrageinventar(dokument, ohnePersonenliste),
            "Eine ausgelassene Personenliste muss im Inventar auffallen.");

        foreach (var weg in wege)
        {
            var antwort = await _api.LiesMitSitzungAsync(weg.GueltigerAbruf, _sitzung);
            Assert.That(antwort.Status, Is.EqualTo(200), $"{weg.Vorlage}: {antwort.Inhalt}");
            foreach (var (abfrage, fehler) in weg.Parameter.SelectMany(parameter => parameter.Abweisungen()))
            {
                var pfad = $"{weg.Pfad}?{abfrage}";
                await PruefeAbweisungAsync(pfad, fehler);
            }

            if (weg.Suche is { } suche)
            {
                await PruefeSuchtextlesartAsync(weg.Pfad, suche);
            }
        }
    }

    private async Task PruefeAbweisungAsync(string pfad, string fehler)
    {
        var abgewiesen = await _api.LiesMitSitzungAsync(pfad, _sitzung);
        Assert.That(abgewiesen.Status, Is.EqualTo(400), $"{pfad}: {abgewiesen.Inhalt}");
        Assert.That(Text(BeschreibungApi.LiesJson(abgewiesen), "fehler"), Is.EqualTo(fehler), pfad);
    }

    private async Task PruefeSuchtextlesartAsync(string pfad, Suchtextvertrag suche)
    {
        const string suchfehler = "lesen.suche-ungueltig";
        var ohneAngabe = await _api.LiesMitSitzungAsync(pfad, _sitzung);
        string[] leereAngaben = ["", "?q=", "?q=%20%20", "?q=%0A", "?q=%09", "?q=%20%0A%20"];
        foreach (var abfrage in leereAngaben)
        {
            if (suche.IstPflicht)
            {
                await PruefeAbweisungAsync(pfad + abfrage, suchfehler);
            }
            else
            {
                var leer = await _api.LiesMitSitzungAsync(pfad + abfrage, _sitzung);
                Assert.That((leer.Status, leer.Inhalt), Is.EqualTo((200, ohneAngabe.Inhalt)), pfad + abfrage);
            }
        }

        foreach (var text in new[] { "a\tb", "a\nb", "a\u0007b", new string('a', suche.Grenze + 1) })
        {
            await PruefeAbweisungAsync(pfad + "?q=" + Uri.EscapeDataString(text), suchfehler);
        }

        await PruefeGleichenSuchtextAsync(pfad, suche.Beispiel);
        await PruefeGleichenSuchtextAsync(pfad, string.Concat(Enumerable.Repeat("\U0001F600", suche.Grenze / 2)));
    }

    private async Task PruefeGleichenSuchtextAsync(string pfad, string suchtext)
    {
        var kanonisch = await _api.LiesMitSitzungAsync(pfad + "?q=" + Uri.EscapeDataString(suchtext), _sitzung);
        var mitRand = await _api.LiesMitSitzungAsync(pfad + "?q=%09" + Uri.EscapeDataString(suchtext) + "%20", _sitzung);
        Assert.That(kanonisch.Status, Is.EqualTo(200), kanonisch.Inhalt);
        Assert.That((mitRand.Status, mitRand.Inhalt), Is.EqualTo((200, kanonisch.Inhalt)), pfad);
    }

    private async Task<(int Spalte, Guid Aufgabe)> LegeLeseformbestandAnAsync()
    {
        var anlage = await _api.SendeJsonAsync("POST", BeschreibungApi.Boardanlageweg, """{"titel":"Vertrag"}""", _sitzung);
        Assert.That(anlage.Status, Is.EqualTo(201), anlage.Inhalt);
        var board = BeschreibungApi.LiesJson(anlage);
        var spalte = board.GetProperty("spalten")[0].GetProperty("id").GetInt32();
        var person = await _api.SendeJsonAsync("POST", PersonenApi.Listenweg, """{"kuerzel":"lesen","name":"Leserin","art":"human"}""", _sitzung);
        Assert.That(person.Status, Is.EqualTo(201), person.Inhalt);
        var anwendung = await _api.SendeJsonAsync("POST", "/api/anwendungen", """{"kuerzel":"lesen","name":"Lesewerkzeug"}""", _sitzung);
        Assert.That(anwendung.Status, Is.EqualTo(201), anwendung.Inhalt);
        var aufgabe = await _api.SendeJsonAsync("POST", "/api/aufgaben", """{"titel":"Vertragsaufgabe","board":"vertrag"}""", _sitzung);
        Assert.That(aufgabe.Status, Is.EqualTo(201), aufgabe.Inhalt);
        return (spalte, BeschreibungApi.LiesJson(aufgabe).GetProperty("id").GetGuid());
    }

    private static void PruefeAbfrageinventar(JsonElement dokument, IReadOnlyList<Abfrageweg> wege)
    {
        var beschrieben = OperationenAus(dokument)
            .Where(eintrag => eintrag.Key.Methode == "GET" && eintrag.Value.TryGetProperty("parameters", out _))
            .SelectMany(eintrag => eintrag.Value.GetProperty("parameters").EnumerateArray()
                .Where(parameter => Text(parameter, "in") == "query")
                .Select(parameter => (eintrag.Key.Pfad, Name: Text(parameter, "name"))));
        var geprobt = wege.SelectMany(weg => weg.Parameter.Select(parameter => (weg.Vorlage, parameter.Name)));

        // Der langlebige Ereignisstrom hat einen eigenen Treiber und eine eigene Status-/Abfrageprobe.
        Assert.That(beschrieben, Is.EquivalentTo(geprobt.Append((BeschreibungApi.Stromweg, "board"))));
    }

    private static Abfrageweg[] Abfragewege(int spalte, Guid aufgabe)
    {
        var seite = new Zahlparameter("seite", "lesen.seite-ungueltig", 1, int.MaxValue);
        var proSeite = new Zahlparameter("proSeite", "lesen.pro-seite-ungueltig", 1, 100);
        var q = new Einzelparameter("q", "lesen.suche-ungueltig", "a", "b");
        var neu = new Einzelparameter("neu", "anfrage.ungueltig", "anders", "anders");
        var kartenseite = $"/api/boards/vertrag/spalten/{spalte}/karten";
        var cursor = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{spalte}.16")).TrimEnd('=');
        return
        [
            new(BeschreibungApi.Benutzerweg, BeschreibungApi.Benutzerweg, "?seite=1", [q, seite, proSeite], new(false, 64, "superadmin")),
            new("/api/benutzer-suche", "/api/benutzer-suche", "?q=superadmin", [q], new(true, 64, "superadmin")),
            new("/api/benutzer/{kuerzel}/verlauf", "/api/benutzer/sa/verlauf", "?limit=1",
                [new Zahlparameter("limit", "lesen.limit-ungueltig", 1, 100)]),
            new(PersonenApi.Listenweg, PersonenApi.Listenweg, "?seite=2147483647",
                [q, seite, proSeite, new Einzelparameter("art", "lesen.art-ungueltig", "human", "agent"),
                    new Einzelparameter("filter", "lesen.filter-ungueltig", "agenten", "agenten")], new(false, 64, "leserin")),
            new(PersonenApi.Suchweg, PersonenApi.Suchweg, "?q=leserin", [q], new(true, 64, "leserin")),
            new(BeschreibungApi.Boardanlageweg, BeschreibungApi.Boardanlageweg, "?q=vertrag",
                [q, seite, proSeite, new Einzelparameter("sortierung", "lesen.sortierung-ungueltig", "zuletzt", "zuletzt")],
                new(false, 100, "vertrag")),
            new(BeschreibungApi.Boarduebersicht, BeschreibungApi.Boarduebersicht, "?zustand=aktiv&sortierung=titel",
                [q, seite, new Zahlparameter("proSeite", "lesen.pro-seite-ungueltig", 1, 50),
                    new Einzelparameter("zustand", "lesen.zustand-ungueltig", "aktiv", "archiviert"),
                    new Einzelparameter("sortierung", "lesen.sortierung-ungueltig", "titel", "zuletzt")]),
            new(BeschreibungApi.Archivliste, BeschreibungApi.Archivliste, "?seite=1&proSeite=101",
                [new Zahlparameter("seite", "anfrage.ungueltig", 1, int.MaxValue), new GekappteSeitengroesse()]),
            new("/api/boards/{slug}", "/api/boards/vertrag", "?kartenProSpalte=0",
                [new Zahlparameter("kartenProSpalte", "lesen.karten-pro-spalte-ungueltig", 0, 200)]),
            new(BeschreibungApi.Seitenweg, kartenseite, "?limit=1",
                [new Zahlparameter("limit", "lesen.limit-ungueltig", 1, 200),
                    new Einzelparameter("nach", "lesen.cursor-ungueltig", cursor, cursor)]),
            // I0035: eine doppelte Angabe gehört zur Form der Anfrage (Namen vor Werten), auch bei limit und nach; die Wertprüfungen stehen in AufgabenlisteUeberDieApiTests.
            new("/api/aufgaben", "/api/aufgaben", "?limit=1",
                [.. new[] { "board", "spalte", "klasse", "signal", "zustaendige", "label", "nach", "limit" }
                    .Select(name => new Einzelparameter(name, "lesen.filter-ungueltig", "1", "1")),
                    .. new[] { "ohneboard", "gesamt" }.Select(name => new Einzelparameter(name, "lesen.filter-ungueltig", "ja", "ja"))]),
            // I0043: wie die Liste der Aufgaben — eine doppelte Angabe gehört zur Form (Namen vor Werten); die Wertprüfungen stehen in SpaltenwechselUeberDieApiTests.
            new("/api/boards/{slug}/spaltenwechsel", "/api/boards/vertrag/spaltenwechsel", "?limit=1",
                [.. new[] { "aufgabe", "ab", "bis", "nachSpalte", "nach", "limit" }
                    .Select(name => new Einzelparameter(name, "lesen.filter-ungueltig", "1", "1"))]),
            // I0113: der Verlauf einer Aufgabe kennt nur limit und nach; jede Abweichung der Form ist `verlauf.ungueltig`, vor der Sicht der Aufgabe (Wertprüfungen in VerlaufswahlTests und VerlaufUeberDieApiTests).
            new("/api/aufgaben/{guid}/verlauf", $"/api/aufgaben/{aufgabe:D}/verlauf", "?limit=1",
                [new Zahlparameter("limit", "verlauf.ungueltig", 1, 100), new Einzelparameter("nach", "verlauf.ungueltig", "1.1", "1.1")]),
            // I0074: die Liste der Reservierungen eines Boards kennt nur limit (1 bis 100) und nach; jede Abweichung der Form ist ein Fehler der gemeinsamen Leseform (Wertprüfungen in ReservierungenSehenUeberDieApiTests).
            new("/api/boards/{slug}/reservierungen", "/api/boards/vertrag/reservierungen", "?limit=1",
                [new Zahlparameter("limit", "lesen.limit-ungueltig", 1, 100), new Einzelparameter("nach", "lesen.cursor-ungueltig", "!!", "!!")]),
            new(NummernkreiseApi.Pfad, NummernkreiseApi.Pfad, "?seite=1", [new Zahlparameter("seite", "lesen.seite-ungueltig", 1, 100000)]),
            new(Endpunktgrenzen.Pfad, Endpunktgrenzen.Pfad, Endpunktgrenzen.Kurz,
                [new Einzelparameter("weg", Endpunktgrenzen.Fehlerwert, "/api/boards", "/api/benutzer"),
                    new Einzelparameter("format", Endpunktgrenzen.Fehlerwert, "kurz", "voll")]),
            new(KuerzelApi.Folgenroute, "/api/personen/lesen/kuerzel-folgen", "?neu=anders", [neu]),
            new("/api/anwendungen/{kuerzel}/kuerzel-folgen", "/api/anwendungen/lesen/kuerzel-folgen", "?neu=anders", [neu])
        ];
    }

    private sealed record Suchtextvertrag(bool IstPflicht, int Grenze, string Beispiel);

    private sealed record Abfrageweg(string Vorlage, string Pfad, string GueltigeAbfrage, Abfrageparameter[] Parameter, Suchtextvertrag? Suche = null)
    {
        public string GueltigerAbruf => Pfad + GueltigeAbfrage;
    }

    private abstract record Abfrageparameter(string Name, string Fehlercode)
    {
        public abstract IEnumerable<(string Abfrage, string Fehler)> Abweisungen();
    }

    private sealed record Zahlparameter(string Name, string Fehlercode, int Kleinste, long Groesste) : Abfrageparameter(Name, Fehlercode)
    {
        public override IEnumerable<(string Abfrage, string Fehler)> Abweisungen()
        {
            string[] falscheZahlen = ["01", "%2B1", "%201", "1.0", "1e3", "%D9%A1",
                (Groesste + 1).ToString(CultureInfo.InvariantCulture)];
            foreach (var falsch in falscheZahlen)
            {
                yield return ($"{Name}={falsch}", Fehlercode);
            }

            if (Kleinste == 1)
            {
                yield return ($"{Name}=0", Fehlercode);
            }

            yield return ($"{Name}=1&{Name}=1", Fehlercode);
        }
    }

    private sealed record Einzelparameter(string Name, string Fehlercode, string Erster, string Zweiter) : Abfrageparameter(Name, Fehlercode)
    {
        public override IEnumerable<(string Abfrage, string Fehler)> Abweisungen()
        {
            yield return ($"{Name}={Erster}&{Name}={Zweiter}", Fehlercode);
        }
    }

    private sealed record GekappteSeitengroesse() : Abfrageparameter("proSeite", "anfrage.ungueltig")
    {
        public override IEnumerable<(string Abfrage, string Fehler)> Abweisungen()
        {
            foreach (var wert in new[] { "0", "-1", "x", "01", "1&proSeite=1", "9223372036854775808" })
            {
                yield return ($"proSeite={wert}", Fehlercode);
            }
        }
    }
}
