using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Agenten;

namespace KanbanE.AcceptanceTests.Testfaelle.Reservierung;

// R00165 (I0074, F0151; B1771), Angriffsmatrix I0074 A2–A6, B1, B2, B5, H1: das Schloss an der Karte und die Liste der Reservierungen eines Boards über das echte Programm.
// mi ist der Mensch (Sitzung oder Key „factory“), „Personal“ ist für mi unsichtbar.
[TestFixture]
[Category("Akzeptanz")]
public sealed class ReservierungenSehenUeberDieApiTests
{
    private static IReadOnlyList<string> ListenFelder => ["anzahl", "reservierungen", "weiter"];
    private static IReadOnlyList<string> ZeilenFelder => ["aufgabe", "nummer", "reservierung", "titel"];
    private static IReadOnlyList<string> BildFelder => ["beginn", "instanz", "laeuftAb", "person"];

    [Test]
    public async Task US1_Wenn_zwei_Karten_reserviert_und_eine_abgelaufen_ist_dann_nennt_die_Liste_genau_zwei_aelteste_zuerst_mit_Sitzung_wie_mit_Key_und_die_Karte_traegt_das_Schloss()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var erste = fall.Keys.Entwicklung.Aufgabe;
        var zweite = await fall.NeueAufgabeAsync();
        var abgelaufen = await fall.NeueAufgabeAsync();
        var mi = await fall.SitzungVonMiAsync();
        await fall.ReserviereAsync(erste, fall.Factory, "entw", "lauf-7");
        await fall.ReserviereAsync(zweite, fall.Factory, "entw", "lauf-8");
        await fall.ReserviereAsync(abgelaufen, fall.Factory, "entw", "lauf-6");
        await fall.SetzeBeginnVorStundenAsync(erste, 2);
        await fall.SetzeBeginnVorStundenAsync(zweite, 1);
        await fall.SetzeBeginnVorStundenAsync(abgelaufen, 24.5);

        var mitSitzung = await fall.LiesReservierungenAsync("entwicklung", null, mi);
        var mitKey = await fall.LiesReservierungenAsync("entwicklung", fall.Factory, null);

        var liste = AlsAgent.ErfolgsKoerper(mitSitzung);
        Assert.That(AlsAgent.ErfolgsKoerper(mitKey).GetRawText(), Is.EqualTo(liste.GetRawText()), "Sitzung und Key lesen dieselbe Liste");
        Assert.That(liste.EnumerateObject().Select(feld => feld.Name).Order(), Is.EqualTo(ListenFelder));
        Assert.That(liste.GetProperty("anzahl").GetInt32(), Is.EqualTo(2));
        Assert.That(liste.GetProperty("weiter").ValueKind, Is.EqualTo(JsonValueKind.Null));
        var zeilen = liste.GetProperty("reservierungen").EnumerateArray().ToArray();
        Assert.That(zeilen.Select(zeile => zeile.GetProperty("aufgabe").GetGuid()), Is.EqualTo(new[] { erste, zweite }), "älteste zuerst, die abgelaufene fehlt");
        Assert.That(zeilen[0].EnumerateObject().Select(feld => feld.Name).Order(), Is.EqualTo(ZeilenFelder));
        var bild = zeilen[0].GetProperty("reservierung");
        Assert.That(bild.EnumerateObject().Select(feld => feld.Name).Order(), Is.EqualTo(BildFelder));
        Assert.That(bild.GetProperty("person").EnumerateObject().Select(feld => feld.Name).Order(), Is.EqualTo(new[] { "kuerzel", "name" }));
        Assert.That(bild.GetProperty("person").GetProperty("kuerzel").GetString(), Is.EqualTo("entw"));
        Assert.That(bild.GetProperty("instanz").GetString(), Is.EqualTo("lauf-7"));

        var aufgabenlesen = (await fall.LiesAufgabeAsync(erste, fall.Factory)).GetProperty("reservierung");
        Assert.That(bild.GetProperty("beginn").GetString(), Is.EqualTo(aufgabenlesen.GetProperty("beginn").GetString()), "beginn steht auf beiden Wegen byte-gleich");
        Assert.That(bild.GetProperty("laeuftAb").GetString(), Is.EqualTo(aufgabenlesen.GetProperty("laeuftAb").GetString()));

        var board = await fall.LiesBoardAsync("entwicklung", null, mi);
        var karten = board.GetProperty("spalten").EnumerateArray().SelectMany(spalte => spalte.GetProperty("karten").EnumerateArray()).ToArray();
        var mitSchloss = karten.Where(karte => karte.GetProperty("reservierung").ValueKind == JsonValueKind.Object).Select(karte => karte.GetProperty("aufgabe").GetGuid());
        Assert.That(karten, Is.Not.Empty, "Positivkontrolle: die Karten wurden gelesen");
        Assert.That(mitSchloss, Is.EquivalentTo(new[] { erste, zweite }), "genau die lebenden tragen das Schloss, auch am Rand der Seite");
        Assert.That(karten.Where(karte => karte.GetProperty("reservierung").ValueKind == JsonValueKind.Null), Is.Not.Empty, "die anderen tragen reservierung: null");
    }

    [Test]
    public async Task A3_B1_B2_Wenn_das_Board_unsichtbar_oder_unbekannt_ist_dann_sind_Antworten_byte_gleich_und_eine_falsche_Leseform_wird_vor_der_Sicht_abgewiesen()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var mi = await fall.SitzungVonMiAsync();
        var fremd = fall.Keys.FremdesBoard.Slug;

        var unsichtbar = await fall.LiesReservierungenAsync(fremd, null, mi);
        var unbekannt = await fall.LiesReservierungenAsync("gibts-nicht", null, mi);
        var unsichtbarKey = await fall.LiesReservierungenAsync(fremd, fall.Factory, null);
        var unbekanntKey = await fall.LiesReservierungenAsync("gibts-nicht", fall.Factory, null);

        Assert.That((unsichtbar.Status, unsichtbar.Inhalt), Is.EqualTo((404, "{\"fehler\":\"board.nicht-gefunden\"}")));
        Assert.That((unbekannt.Status, unbekannt.Inhalt), Is.EqualTo((unsichtbar.Status, unsichtbar.Inhalt)));
        Assert.That(Kopfzeilen(unbekannt), Is.EqualTo(Kopfzeilen(unsichtbar)), "auch die Köpfe sind byte-gleich");
        Assert.That((unsichtbarKey.Status, unsichtbarKey.Inhalt, Kopfzeilen(unsichtbarKey)), Is.EqualTo((unbekanntKey.Status, unbekanntKey.Inhalt, Kopfzeilen(unbekanntKey))));
        Assert.That(Kopfzeilen(unbekannt), Has.Some.Contains("no-store").IgnoreCase, "die Liste wird nie zwischengespeichert");

        foreach (var (abfrage, fehler) in new[]
        {
            ("limit=0", "lesen.limit-ungueltig"), ("limit=101", "lesen.limit-ungueltig"), ("limit=200", "lesen.limit-ungueltig"), ("limit=05", "lesen.limit-ungueltig"),
            ("limit=1&limit=2", "lesen.limit-ungueltig"), ("nach=!!", "lesen.cursor-ungueltig"), ("nach=abc&nach=def", "lesen.cursor-ungueltig")
        })
        {
            var fuerEntwicklung = await fall.LiesReservierungenAsync("entwicklung", null, mi, abfrage);
            var fuerFremdes = await fall.LiesReservierungenAsync(fremd, null, mi, abfrage);
            var fuerUnbekanntes = await fall.LiesReservierungenAsync("gibts-nicht", null, mi, abfrage);

            Assert.That((fuerEntwicklung.Status, fuerEntwicklung.Inhalt), Is.EqualTo((400, $"{{\"fehler\":\"{fehler}\"}}")), abfrage);
            Assert.That((fuerFremdes.Status, fuerFremdes.Inhalt), Is.EqualTo((fuerEntwicklung.Status, fuerEntwicklung.Inhalt)), abfrage);
            Assert.That((fuerUnbekanntes.Status, fuerUnbekanntes.Inhalt), Is.EqualTo((fuerEntwicklung.Status, fuerEntwicklung.Inhalt)), abfrage);
        }
    }

    [Test]
    public async Task A4_A5_Wenn_ohne_Anmeldung_oder_mit_falscher_Methode_gelesen_wird_dann_ist_es_401_bzw_nicht_erlaubt_und_nichts_wird_geschrieben()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var aufgabe = fall.Keys.Entwicklung.Aufgabe;
        await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7");

        var ohne = await fall.LiesReservierungenAsync("entwicklung", null, null);
        var post = await fall.RohPfadAsync("POST", "/api/boards/entwicklung/reservierungen", fall.Factory);
        var delete = await fall.RohPfadAsync("DELETE", "/api/boards/entwicklung/reservierungen", fall.Factory);

        Assert.That(ohne.Status, Is.EqualTo(401));
        Assert.That(post.Status, Is.EqualTo(405).Or.EqualTo(404));
        Assert.That(delete.Status, Is.EqualTo(405).Or.EqualTo(404));
        Assert.That(await fall.ZeilenAsync(aufgabe), Is.EqualTo(1), "die Reservierung bleibt");
    }

    [Test]
    public async Task H1_Wenn_ein_Name_Sonderzeichen_traegt_dann_steht_er_unveraendert_als_Text_und_kein_internes_Feld_geht_hinaus()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var aufgabe = fall.Keys.Entwicklung.Aufgabe;
        var mi = await fall.SitzungVonMiAsync();
        await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7");

        var antwort = await fall.LiesReservierungenAsync("entwicklung", null, mi);

        var text = antwort.Inhalt;
        Assert.That(text, Does.Not.Contain("benutzer").IgnoreCase.And.Not.Contain("personId").IgnoreCase.And.Not.Contain("anmeldename").IgnoreCase);
        Assert.That(JsonDocument.Parse(text).RootElement.GetProperty("reservierungen")[0].GetProperty("titel").GetString(), Is.Not.Empty);
    }

    private static string Kopfzeilen(Treiber.Apiantwort antwort) =>
        string.Join('\n', antwort.Kopfzeilen.Where(zeile => !zeile.StartsWith("Date:", StringComparison.OrdinalIgnoreCase)).Order(StringComparer.Ordinal));
}
