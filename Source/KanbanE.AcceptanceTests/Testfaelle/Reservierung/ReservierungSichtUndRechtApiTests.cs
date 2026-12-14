using KanbanE.AcceptanceTests.Testsprache.Aufgaben;

namespace KanbanE.AcceptanceTests.Testfaelle.Reservierung;

// Angriffsmatrix I0037 C1, C2 und B13/B14 in der Welt des Lesens: mi bearbeitet, jb ist eingeladen (403), „Gehalt prüfen“ liegt nur auf „Personal“ (404 für mi
// und jb), der Superadmin ohne Boardrecht darf über den Durchgriff. Jede Zelle gilt für Sitzung und Key, Reservieren und Freigeben, unabhängig vom Kopf.
[TestFixture]
[Category("Akzeptanz")]
public sealed class ReservierungSichtUndRechtApiTests
{
    [Test]
    public async Task C1_Eingeladener_bekommt_403_Unsichtbare_404_und_beide_Antworten_haengen_nie_vom_Instanzkopf_ab()
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await welt.MiAsync();
        var jb = await welt.JbAsync();
        var jbKey = await welt.GegebenJbHatEinenKeyAsync();
        var miKey = await welt.GegebenMiHatEinenKeyAsync();
        var unbekannt = Guid.NewGuid().ToString();

        foreach (var methode in new[] { "POST", "DELETE" })
        {
            foreach (var (name, cookie, key) in new (string, string?, string?)[] { ("jb Sitzung", jb, null), ("jb Key", null, jbKey) })
            {
                foreach (var kopf in new[] { Array.Empty<string>(), ["lauf-7"] })
                {
                    var antwort = await welt.WennReserviertOderFreigegebenWirdAsync(methode, welt.Login.ToString(), cookie, key, kopf);
                    Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((403, "{\"fehler\":\"recht.fehlt\"}")), $"{methode} {name} Kopf {kopf.Length}");
                }

                var formfehler = await welt.WennReserviertOderFreigegebenWirdAsync(methode, welt.Login.ToString(), cookie, key, "lauf 7");
                Assert.That((formfehler.Status, formfehler.Inhalt), Is.EqualTo((400, "{\"fehler\":\"instanz.ungueltig\"}")), $"{methode} {name} Form vor Recht");
            }

            foreach (var (name, cookie, key) in new (string, string?, string?)[] { ("mi Sitzung", mi, null), ("mi Key", null, miKey), ("jb Sitzung", jb, null), ("jb Key", null, jbKey) })
            {
                var erwartet = new List<(int, string)>();
                foreach (var aufgabe in new[] { welt.Gehalt.ToString(), unbekannt })
                {
                    foreach (var kopf in new[] { Array.Empty<string>(), ["lauf-7"] })
                    {
                        var antwort = await welt.WennReserviertOderFreigegebenWirdAsync(methode, aufgabe, cookie, key, kopf);
                        erwartet.Add((antwort.Status, antwort.Inhalt));
                    }
                }

                Assert.That(erwartet.Distinct().ToList(), Is.EqualTo(new[] { (404, "{\"fehler\":\"aufgabe.nicht-gefunden\"}") }),
                    $"{methode} {name}: unsichtbar gleicht unbekannt, mit und ohne Kopf");
            }
        }

        Assert.That(await welt.ReservierungenAsync(), Is.Zero);
    }

    [Test]
    public async Task C1_B12_mi_reserviert_ohne_Kopf_400_mit_Kopf_200_und_der_Superadmin_darf_ohne_Boardrecht_ueber_den_Durchgriff()
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await welt.MiAsync();
        var saKey = await welt.GegebenSuperadminHatEinenKeyAsync();

        var ohneKopf = await welt.WennReserviertOderFreigegebenWirdAsync("POST", welt.Login.ToString(), mi, null);
        Assert.That((ohneKopf.Status, ohneKopf.Inhalt), Is.EqualTo((400, "{\"fehler\":\"instanz.fehlt\"}")));
        var ohneKopfDelete = await welt.WennReserviertOderFreigegebenWirdAsync("DELETE", welt.Login.ToString(), mi, null);
        Assert.That(ohneKopfDelete.Status, Is.EqualTo(204), "ohne Schloss ist Freigeben ohne Kopf folgenlos");
        var mitKopf = await welt.WennReserviertOderFreigegebenWirdAsync("POST", welt.Login.ToString(), mi, null, "lauf-7");
        Assert.That(mitKopf.Status, Is.EqualTo(200), mitKopf.Inhalt);

        var superadminSitzung = await welt.WennReserviertOderFreigegebenWirdAsync("POST", welt.Gehalt.ToString(), welt.Superadmin, null, "lauf-1");
        var superadminKey = await welt.WennReserviertOderFreigegebenWirdAsync("POST", welt.Gehalt.ToString(), null, saKey, "lauf-1");
        Assert.That(superadminSitzung.Status, Is.EqualTo(200), superadminSitzung.Inhalt);
        Assert.That(superadminKey.Status, Is.EqualTo(200), "dieselbe Kennung, derselbe Benutzer: verlängert");
        var superadminOhneKopf = await welt.WennReserviertOderFreigegebenWirdAsync("POST", welt.Rechnung.ToString(), welt.Superadmin, null);
        Assert.That(superadminOhneKopf.Status, Is.EqualTo(400));
        Assert.That((await welt.WennReserviertOderFreigegebenWirdAsync("DELETE", welt.Gehalt.ToString(), welt.Superadmin, null)).Status, Is.EqualTo(204));
    }
}
