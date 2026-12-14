using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testfaelle.Sichtbarkeit;

// B1468 (R00143; Angriffsmatrix I0035 B8, B10, F2, F5, G2, H2, J4, M16): die Zeilen, die zwei Mandanten, einen Key, den Cursor eines anderen, das Feld `eingang` und die Köpfe prüfen.
// Die Welt ist die des Sichtbarkeitstests: fr hat auf beiden Boards kein Recht, jb ist auf „Entwicklung“ eingeladen, ae Administrator von „Entwicklung“, mi Administratorin beider.
[TestFixture]
[Category("Akzeptanz")]
public class AufgabenlisteMatrixTests
{
    private const string Liste = "/api/aufgaben";

    [Test]
    public async Task B8_Wenn_ein_Mandant_ohne_Recht_liest_dann_ist_seine_Liste_leer_und_jedes_Board_und_jede_Aufgabe_ist_unbekannt_byte_gleich()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);

        var leer = await welt.LiesAsync(Liste, welt.FrSitzung);
        var entwicklung = await welt.LiesAsync($"{Liste}?board={Marker.Entwicklung}", welt.FrSitzung);
        var personal = await welt.LiesAsync($"{Liste}?board={Marker.Slug}", welt.FrSitzung);
        var unbekannt = await welt.LiesAsync($"{Liste}?board=gibt-es-nicht", welt.FrSitzung);
        var direkt = await welt.LiesAsync($"{Liste}/{Marker.Entwicklung}/3", welt.FrSitzung);
        var direktUnbekannt = await welt.LiesAsync($"{Liste}/gibt-es-nicht/3", welt.FrSitzung);

        Assert.That((leer.Status, JsonDocument.Parse(leer.Inhalt).RootElement.GetProperty("aufgaben").GetArrayLength()), Is.EqualTo((200, 0)), "fr sieht nichts");
        Assert.That(JsonDocument.Parse(leer.Inhalt).RootElement.GetProperty("weiter").ValueKind, Is.EqualTo(JsonValueKind.Null));
        foreach (var antwort in new[] { entwicklung, personal })
        {
            Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((unbekannt.Status, unbekannt.Inhalt)), "board ohne Recht = board, das es nicht gibt");
        }

        Assert.That(unbekannt.Status, Is.EqualTo(404));
        Assert.That((direkt.Status, direkt.Inhalt), Is.EqualTo((direktUnbekannt.Status, direktUnbekannt.Inhalt)), "Direktweg ohne Recht = unbekannter Kreis");
        Assert.That(direkt.Status, Is.EqualTo(404));
    }

    [Test]
    public async Task B10_Wenn_ein_Key_die_Liste_liest_dann_sieht_er_genau_die_Aufgaben_seines_Eigentuemers_und_nicht_die_eines_anderen()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);

        var jbSitzung = await welt.LiesAsync($"{Liste}?limit=200", welt.JbSitzung);
        var jbKey = await welt.LiesAsync($"{Liste}?limit=200", null, welt.JbBearer);
        var aeKey = await welt.LiesAsync($"{Liste}?limit=200", null, welt.AeBearer);
        var aeSitzung = await welt.LiesAsync($"{Liste}?limit=200", welt.AeSitzung);

        Assert.That(jbKey.Status, Is.EqualTo(200));
        Assert.That(jbKey.Inhalt, Is.EqualTo(jbSitzung.Inhalt), "der Key liest mit den Rechten des Eigentümers jb, nicht mehr und nicht weniger");
        Assert.That(aeKey.Inhalt, Is.EqualTo(aeSitzung.Inhalt), "der Key von ae liest wie ae");
        Assert.That(Markerscan.Funde(jbKey, Marker.Suchwerte), Is.Empty, "jb hat auf Personal kein Recht");
        Assert.That(Markerscan.Funde(aeKey, Marker.Suchwerte), Is.Empty, "ae hat auf Personal kein Recht");
    }

    // F2: ein Cursor aus der Antwort des Superadmins schaltet bei einem anderen Benutzer nichts frei; fr bekommt eine leere Seite, jb nur sein Sichtbares.
    [Test]
    public async Task F2_Wenn_ein_Cursor_aus_der_Antwort_eines_anderen_Benutzers_benutzt_wird_dann_gilt_nur_das_Sichtbare_des_Aufrufers()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);
        var erste = JsonDocument.Parse((await welt.LiesAsync($"{Liste}?limit=1", welt.Superadmin)).Inhalt).RootElement;
        var cursor = erste.GetProperty("weiter").GetString()!;

        var fremd = await welt.LiesAsync($"{Liste}?nach={Uri.EscapeDataString(cursor)}", welt.FrSitzung);
        var jb = await welt.LiesAsync($"{Liste}?nach={Uri.EscapeDataString(cursor)}", welt.JbSitzung);

        Assert.That(fremd.Status, Is.EqualTo(200));
        Assert.That(JsonDocument.Parse(fremd.Inhalt).RootElement.GetProperty("aufgaben").GetArrayLength(), Is.Zero);
        Assert.That(jb.Status, Is.EqualTo(200));
        Assert.That(Markerscan.Funde(jb, Marker.Suchwerte), Is.Empty);
    }

    // F5: `Eingang` kommt in keinem Feld der Antwort vor, nur im Cursor. Sentinel: die Werte der Datenbank liegen weit über jeder Id, Zähler und Spaltennummer der Welt.
    [Test]
    public async Task F5_Wenn_die_Eingaenge_einen_Sentinelwert_tragen_dann_steht_er_in_keinem_Feld_der_Liste_und_des_Direktwegs_ausser_im_Cursor()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);
        await using (var verbindung = new SqlConnection(welt.Verbindung))
        {
            await verbindung.OpenAsync();
            await using var befehl = new SqlCommand("UPDATE dbo.Aufgabe SET Eingang = Eingang + 7770000000", verbindung);
            Assert.That(await befehl.ExecuteNonQueryAsync(), Is.GreaterThan(0));
        }

        var liste = await welt.LiesAsync($"{Liste}?limit=2", welt.Superadmin);
        var direkt = await welt.LiesAsync($"{Liste}/{Marker.Entwicklung}/3", welt.Superadmin);
        var dokument = JsonDocument.Parse(liste.Inhalt).RootElement;
        var ohneCursor = string.Concat(dokument.GetProperty("aufgaben").EnumerateArray().Select(element => element.GetRawText()));

        Assert.That(dokument.GetProperty("weiter").GetString(), Is.Not.Null, "Positivkontrolle: die Seite hat einen Cursor");
        Assert.That(ohneCursor, Does.Not.Contain("7770000"), "kein Element trägt den Eingang");
        Assert.That(direkt.Status, Is.EqualTo(200));
        Assert.That(direkt.Inhalt, Does.Not.Contain("7770000"), "der Direktweg trägt den Eingang nicht");
    }

    // G2 und M16: die Köpfe der Liste und des Direktwegs sind die des Bestandsweges (Json mit Zeichensatz, nosniff, nicht zwischenspeicherbar).
    [Test]
    public async Task G2_M16_Wenn_Liste_und_Direktweg_antworten_dann_tragen_sie_die_Koepfe_des_Bestandswegs()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true);
        var bestand = await welt.LiesAsync($"/api/boards/{Marker.Entwicklung}", welt.Mi);

        foreach (var pfad in new[] { Liste, $"{Liste}/{Marker.Entwicklung}/3", $"{Liste}?board=gibt-es-nicht", $"{Liste}?limit=0" })
        {
            var antwort = await welt.LiesAsync(pfad, welt.Mi);
            foreach (var name in new[] { "content-type", "cache-control", "x-content-type-options" })
            {
                Assert.That(Kopf(antwort, name), Is.EqualTo(Kopf(bestand, name)), $"{pfad}: {name}");
            }
        }

        Assert.That(Kopf(bestand, "cache-control"), Is.Not.Empty, "Positivkontrolle: der Bestandsweg setzt den Kopf");
    }

    // J4: Massenzuweisung — ein Körperfeld `eingang` ändert den Eingang nie.
    [TestCase("eingang")]
    [TestCase("Eingang")]
    public async Task J4_Wenn_ein_Koerper_das_Feld_eingang_traegt_dann_bleibt_der_Eingang_der_Aufgabe_unveraendert(string feld)
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: false);
        var aufgabe = welt.Aufgaben[$"{Marker.Entwicklung}#3"];
        var vorher = await LiesEingangAsync(welt, aufgabe);

        var patch = await welt.SendeAsync("PATCH", $"/api/aufgaben/{aufgabe}", $$"""{"{{feld}}":5,"titel":"neu"}""", welt.Mi);
        var anlage = await welt.SendeAsync("POST", "/api/aufgaben", $$"""{"{{feld}}":1,"titel":"x","board":"{{Marker.Entwicklung}}"}""", welt.Mi);

        Assert.That(await LiesEingangAsync(welt, aufgabe), Is.EqualTo(vorher), $"PATCH {patch.Status} {patch.Inhalt}");
        Assert.That(anlage.Status, Is.Not.EqualTo(500), anlage.Inhalt);
    }

    private static string Kopf(Apiantwort antwort, string name) =>
        antwort.Kopfzeilen.FirstOrDefault(zeile => zeile.StartsWith(name + ":", StringComparison.OrdinalIgnoreCase))?.Split(':', 2)[1].Trim() ?? "";

    private static async Task<long> LiesEingangAsync(Sichtbarkeitswelt welt, Guid aufgabe)
    {
        await using var verbindung = new SqlConnection(welt.Verbindung);
        await verbindung.OpenAsync();
        await using var befehl = new SqlCommand("SELECT Eingang FROM dbo.Aufgabe WHERE Id = @Id", verbindung);
        befehl.Parameters.AddWithValue("@Id", aufgabe);
        return (long)(await befehl.ExecuteScalarAsync())!;
    }
}
