using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00086 K4, K5, K8, K9 und Angriffsmatrix I0070 R1–R6 über den API-Treiber gegen das echte Programm (B0836, B0839):
// der Strom nennt bei Zug, Umsortieren und Anlage Aufgabe und Spalten, nie Inhalte, und nur im Strom des Boards, auf dem es geschah.
[TestFixture]
[Category("Akzeptanz")]
public sealed class ZugUndAnlageImStromTests
{
    private const string Marke = "Zebrafink-232";

    [Test]
    public async Task K4_K5_K8_R1_R2_R4_R5_Wenn_ein_Agent_bewegt_umordnet_und_anlegt_dann_nennt_jeder_Strom_nur_Kennungen_seines_Boards_je_Aktion_einmal()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var eZu = await fall.SpalteAsync("entwicklung", "Zu erledigen");
        var eIn = await fall.SpalteAsync("entwicklung", "In Arbeit");
        var pZu = await fall.SpalteAsync("personal", "Zu erledigen");
        var pIn = await fall.SpalteAsync("personal", "In Arbeit");
        var entwicklung = new List<(string? Art, JsonElement Daten)>();
        var personal = new List<(string? Art, JsonElement Daten)>();
        Guid angelegt = Guid.Empty;

        await fall.LiesStromAsync(mi, "entwicklung", async liesE =>
        {
            await fall.LiesStromAsync(fall.Superadmin, "personal", async liesP =>
            {
                // „Rechnung prüfen“ hat zwei Plätze: Zu erledigen auf Entwicklung, In Arbeit auf Personal (K6).
                Assert.That((await fall.WennBewegtWirdAsync(mi, "entwicklung", fall.Rechnung, eIn)).Status, Is.EqualTo(200));
                entwicklung.Add(Nimm(await liesE()));
                Assert.That((await fall.WennBewegtWirdAsync(fall.Superadmin, "personal", fall.Gehalt, pIn)).Status, Is.EqualTo(200));
                personal.Add(Nimm(await liesP()));
                Assert.That((await fall.WennBewegtWirdAsync(mi, "entwicklung", fall.Login, eIn, platz: 1)).Status, Is.EqualTo(200));
                entwicklung.Add(Nimm(await liesE()));
                var neu = await fall.WennAngelegtWirdAsync(mi, $"Export {Marke}", "entwicklung", eZu);
                Assert.That(neu.Status, Is.EqualTo(201), neu.Inhalt);
                angelegt = JsonDocument.Parse(neu.Inhalt).RootElement.GetProperty("id").GetGuid();
                entwicklung.Add(Nimm(await liesE()));

                // R5: dieselbe Lage noch einmal (Antwort 200, nichts geändert) und ein abgewiesener Zug melden nichts; die Kontrolle
                // danach ist der nächste Rahmen beider Ströme.
                Assert.That((await fall.WennBewegtWirdAsync(mi, "entwicklung", fall.Login, eIn, platz: 1)).Status, Is.EqualTo(200));
                Assert.That((await fall.WennBewegtWirdAsync(mi, "entwicklung", fall.Rechnung, 2_000_000_000)).Status, Is.InRange(400, 499));
                Assert.That((await fall.WennBewegtWirdAsync(await fall.JbAsync(), "entwicklung", fall.Rechnung, eZu)).Status, Is.InRange(400, 499));
                var titel = await fall.WennFelderGesendetWerdenAsync(mi, fall.Rechnung, new { titel = $"Rechnung {Marke}" });
                Assert.That(titel.Status, Is.EqualTo(200), titel.Inhalt);
                entwicklung.Add(Nimm(await liesE()));
                personal.Add(Nimm(await liesP()));
            });
        });

        Assert.That(entwicklung.Select(rahmen => rahmen.Art), Is.EqualTo(new[]
        {
            "aufgabe.bewegt", "aufgabe.umgeordnet", "aufgabe.angelegt", "aufgabe.geaendert"
        }));
        Assert.That(personal.Select(rahmen => rahmen.Art), Is.EqualTo(new[] { "aufgabe.bewegt", "aufgabe.geaendert" }));
        AssertZug(entwicklung[0].Daten, fall.Rechnung, eIn, eZu);
        AssertZug(personal[0].Daten, fall.Gehalt, pIn, pZu);
        AssertZug(entwicklung[1].Daten, fall.Login, eIn, eIn);
        Assert.That(Schluessel(entwicklung[2].Daten), Is.EqualTo(new[] { "id", "art", "board", "zeit", "aufgabe", "spalte" }));
        Assert.That(entwicklung[2].Daten.GetProperty("aufgabe").GetGuid(), Is.EqualTo(angelegt));
        Assert.That(entwicklung[2].Daten.GetProperty("spalte").GetInt32(), Is.EqualTo(eZu));
        foreach (var rahmen in new[] { entwicklung[3], personal[1] })
        {
            Assert.That(Schluessel(rahmen.Daten), Is.EqualTo(new[] { "id", "art", "board", "zeit", "aufgabe" }));
            Assert.That(rahmen.Daten.GetProperty("aufgabe").GetGuid(), Is.EqualTo(fall.Rechnung));
        }

        // R4: keine Spalte eines Boards in einem fremden Strom; K9: kein Inhalt in keinem Rahmen.
        Assert.That(Spalten(entwicklung).Distinct(), Is.SubsetOf(new[] { eZu, eIn }));
        Assert.That(Spalten(personal).Distinct(), Is.SubsetOf(new[] { pZu, pIn }));
        Assert.That(Spalten(entwicklung).Concat(Spalten(personal)), Is.Not.Empty, "Positivkontrolle: es kamen Spalten");
        foreach (var rahmen in entwicklung.Concat(personal))
        {
            Assert.That(rahmen.Daten.GetRawText(), Does.Not.Contain("Zebrafink").And.Not.Contain("Rechnung").And.Not.Contain("Login")
                .And.Not.Contain("Gehalt").And.Not.Contain("Export"));
        }
    }

    // R3 am echten Weg: ein Ereignis ohne Werte gibt es hier nicht — die Datei prüft nur, dass die Zahlen der Köpfe Zahlen sind.
    [Test]
    public async Task R2_Wenn_ein_Zug_gemeldet_wird_dann_nennen_Spalten_die_Ids_der_Board_Antwort_derselben_Person()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var jb = await fall.JbAsync();
        var mi = await fall.MiAsync();
        var eIn = await fall.SpalteAsync("entwicklung", "In Arbeit");
        var eZu = await fall.SpalteAsync("entwicklung", "Zu erledigen");
        (string? Art, JsonElement Daten) rahmen = default;

        await fall.LiesStromAsync(jb, "entwicklung", async lies =>
        {
            Assert.That((await fall.WennBewegtWirdAsync(mi, "entwicklung", fall.Rechnung, eIn)).Status, Is.EqualTo(200));
            rahmen = Nimm(await lies());
        });

        var lesung = await fall.WennDieSpalteGelesenWirdAsync(jb, "entwicklung", rahmen.Daten.GetProperty("spalte").GetInt32().ToString());
        Assert.That(lesung.Status, Is.EqualTo(200), "Positivkontrolle: die Spalte aus dem Rahmen liest jb");
        Assert.That(lesung.Inhalt, Does.Contain("Rechnung prüfen"), "der Titel steht in der Lese-Antwort, nicht im Rahmen");
        Assert.That(rahmen.Daten.GetProperty("spalte").ValueKind, Is.EqualTo(JsonValueKind.Number));
        Assert.That(rahmen.Daten.GetProperty("vonSpalte").GetInt32(), Is.EqualTo(eZu));
    }

    // N1/N2: das Nachlesen prüft Recht und Zugehörigkeit frisch; „Spalte eines anderen Boards“ und „Spalte gibt es nicht“ sehen gleich aus;
    // keine kanonische Zahl in der Spalte ist seit #34 (R00112) ein Formfehler 400 `spalte.ungueltig`.
    [Test]
    public async Task N2_Wenn_eine_Spalte_zu_einem_anderen_Board_gehoert_oder_fehlt_dann_antwortet_das_Nachlesen_byte_gleich_mit_404()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var pIn = await fall.SpalteAsync("personal", "In Arbeit");
        var eIn = await fall.SpalteAsync("entwicklung", "In Arbeit");

        var kontrolle = await fall.WennDieSpalteGelesenWirdAsync(mi, "entwicklung", eIn.ToString());
        Assert.That(kontrolle.Status, Is.EqualTo(200), "Positivkontrolle: die eigene Spalte");
        var fremdeSpalte = await fall.WennDieSpalteGelesenWirdAsync(mi, "entwicklung", pIn.ToString());
        var fremdesBoard = await fall.WennDieSpalteGelesenWirdAsync(mi, "personal", eIn.ToString());
        var gibtEsNicht = await fall.WennDieSpalteGelesenWirdAsync(mi, "entwicklung", "99999");
        Assert.That(gibtEsNicht.Status, Is.EqualTo(404));
        foreach (var antwort in new[] { fremdeSpalte, fremdesBoard })
        {
            Assert.That(antwort.Status, Is.EqualTo(404));
            Assert.That(antwort.Inhalt, Is.EqualTo(gibtEsNicht.Inhalt));
            Assert.That(OhneDatum(antwort.Kopfzeilen), Is.EqualTo(OhneDatum(gibtEsNicht.Kopfzeilen)));
        }

        foreach (var wert in new[] { "0", "-1", "2147483648", "1e0", "abc" })
        {
            var abgewiesen = await fall.WennDieSpalteGelesenWirdAsync(mi, "entwicklung", wert);
            Assert.That(abgewiesen.Status, Is.EqualTo(400), wert);
            Assert.That(abgewiesen.Inhalt, Is.EqualTo("{\"fehler\":\"spalte.ungueltig\"}"), $"{wert}: Formfehler statt 404 (R00112, #34)");
            Assert.That(abgewiesen.Inhalt, Is.Not.EqualTo(gibtEsNicht.Inhalt), $"{wert}: Tippfehler unterscheidet sich von der fehlenden Spalte");
        }
    }

    // V2: der Strom liefert nichts nach, auch mit `Last-Event-ID` in jeder Form; die Nummern der neuen Rahmen steigen.
    [Test]
    public async Task V2_Wenn_ein_Strom_mit_Last_Event_ID_beginnt_dann_kommt_kein_alter_Rahmen_nach()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();
        var eIn = await fall.SpalteAsync("entwicklung", "In Arbeit");
        var eZu = await fall.SpalteAsync("entwicklung", "Zu erledigen");
        Assert.That((await fall.WennBewegtWirdAsync(mi, "entwicklung", fall.Rechnung, eIn)).Status, Is.EqualTo(200));
        Assert.That((await fall.WennAngelegtWirdAsync(mi, "Alt", "entwicklung", eZu)).Status, Is.EqualTo(201));
        var nummern = new List<long>();

        foreach (var letzteId in new[] { "0", "1", "999999999999", "-1", "abc", "" })
        {
            await fall.LiesStromAsync(jb, "entwicklung", async lies =>
            {
                var ziel = nummern.Count % 2 == 0 ? eZu : eIn;
                Assert.That((await fall.WennBewegtWirdAsync(mi, "entwicklung", fall.Rechnung, ziel)).Status, Is.EqualTo(200));
                var rahmen = Nimm(await lies());
                Assert.That(rahmen.Daten.GetProperty("aufgabe").GetGuid(), Is.EqualTo(fall.Rechnung), $"Last-Event-ID {letzteId}: der erste Rahmen ist der neue");
                Assert.That(rahmen.Daten.GetProperty("spalte").GetInt32(), Is.EqualTo(ziel));
                nummern.Add(rahmen.Daten.GetProperty("id").GetInt64());
            }, letzteId);
        }

        Assert.That(nummern, Is.Ordered.Ascending.And.Unique);
    }

    // K9: nach dem Entzug kommt kein Rahmen `aufgabe.bewegt` mehr; der Strom endet mit dem Schlussrahmen.
    [Test]
    public async Task K9_V3_Wenn_jb_das_Recht_verliert_dann_bekommt_sein_Strom_nach_dem_Schlussrahmen_keinen_Zug_mehr()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var jb = await fall.JbAsync();
        var mi = await fall.MiAsync();
        var eIn = await fall.SpalteAsync("entwicklung", "In Arbeit");
        var eZu = await fall.SpalteAsync("entwicklung", "Zu erledigen");
        var rahmen = new List<string?>();

        await fall.LiesStromAsync(jb, "entwicklung", async lies =>
        {
            Assert.That((await fall.WennMiJbDasRechtEntziehtAsync(mi)).Status, Is.EqualTo(204));
            for (var zug = 0; zug < 5; zug++)
            {
                Assert.That((await fall.WennBewegtWirdAsync(mi, "entwicklung", fall.Rechnung, zug % 2 == 0 ? eIn : eZu)).Status, Is.EqualTo(200));
            }

            for (var gelesen = await lies(); gelesen is not null; gelesen = await lies())
            {
                rahmen.Add(gelesen.Art);
            }
        });

        Assert.That(rahmen, Is.EqualTo(new[] { "zugriff.beendet" }), "der Schlussrahmen, danach kein Zug mehr");

        // N1: das Nachlesen prüft das Recht frisch — auch mit einer Spalte, die jb eben noch gelesen hat, ist die Antwort 404 ohne Inhalt.
        var nachlesen = await fall.WennDieSpalteGelesenWirdAsync(jb, "entwicklung", eIn.ToString());
        Assert.That(nachlesen.Status, Is.EqualTo(404));
        Assert.That(nachlesen.Inhalt, Does.Not.Contain("Rechnung").And.Not.Contain("Login"));
    }

    private static (string? Art, JsonElement Daten) Nimm(Stromrahmen? rahmen)
    {
        Assert.That(rahmen, Is.Not.Null);
        return (rahmen!.Art, JsonDocument.Parse(rahmen.Daten).RootElement);
    }

    private static void AssertZug(JsonElement daten, Guid aufgabe, int spalte, int vonSpalte)
    {
        Assert.That(Schluessel(daten), Is.EqualTo(new[] { "id", "art", "board", "zeit", "aufgabe", "spalte", "vonSpalte" }));
        Assert.That(daten.GetProperty("aufgabe").GetString(), Is.EqualTo(aufgabe.ToString("D")));
        Assert.That(daten.GetProperty("spalte").ValueKind, Is.EqualTo(JsonValueKind.Number));
        Assert.That(daten.GetProperty("spalte").GetInt32(), Is.EqualTo(spalte));
        Assert.That(daten.GetProperty("vonSpalte").GetInt32(), Is.EqualTo(vonSpalte));
    }

    private static string[] Schluessel(JsonElement daten) => daten.EnumerateObject().Select(feld => feld.Name).ToArray();

    private static int[] Spalten(IEnumerable<(string? Art, JsonElement Daten)> rahmen) =>
        rahmen.SelectMany(eintrag => new[] { "spalte", "vonSpalte" }
                .Where(feld => eintrag.Daten.TryGetProperty(feld, out _))
                .Select(feld => eintrag.Daten.GetProperty(feld).GetInt32()))
            .ToArray();

    private static string[] OhneDatum(string[] kopfzeilen) =>
        kopfzeilen.Where(kopf => !kopf.StartsWith("date:", StringComparison.OrdinalIgnoreCase)).ToArray();
}
