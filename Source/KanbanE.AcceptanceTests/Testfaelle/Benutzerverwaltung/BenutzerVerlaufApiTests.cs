using System.Text.Json;
using KanbanE.AcceptanceTests.Treiber;
using Welt = KanbanE.AcceptanceTests.Testsprache.Benutzerverwaltung.Benutzerverwaltung;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzerverwaltung;

// R00036, Kriterium „Verlauf“ über den API-Treiber (Angriffsmatrix I0019–I0021 H12, H14).
[TestFixture]
[Category("Akzeptanz")]
public class BenutzerVerlaufApiTests
{
    [Test]
    public async Task Wenn_jb_angelegt_neu_gesetzt_und_ersetzt_wurde_dann_liefert_der_verlauf_drei_eintraege_neueste_zuerst()
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync();
        var gesetzt = await welt.WennDerSuperadminEinPasswortSetztAsync(Welt.Jb, Welt.NeuesVonJb);
        var cookie = await new PasswortpflichtApi(welt.Instanz).MeldeAnUndErsetzeDasVergebenePasswortAsync(Welt.Jb, Welt.NeuesVonJb, "jb-drittes-passwort-99");

        var verlauf = await welt.WennDerSuperadminDenVerlaufLiestAsync(Welt.Jb);

        Assert.That((gesetzt.Status, verlauf.Status), Is.EqualTo((204, 200)), verlauf.Inhalt);
        Assert.That(cookie, Is.Not.Empty);
        using var dokument = JsonDocument.Parse(verlauf.Inhalt);
        Assert.That(dokument.RootElement.EnumerateObject().Select(feld => feld.Name), Is.EqualTo(new[] { "eintraege" }));
        var eintraege = dokument.RootElement.GetProperty("eintraege").EnumerateArray().ToList();
        Assert.That(eintraege.Select(eintrag => eintrag.GetProperty("art").GetString()), Is.EqualTo(new[]
        {
            "benutzer.passwort-ersetzt", "benutzer.passwort-gesetzt", "benutzer.passwort-ersetzt", "benutzer.angelegt"
        }), "neueste zuerst: das Ersetzen nach dem Neusetzen, das Neusetzen, das Ersetzen nach der Anlage, die Anlage");
        Assert.That(eintraege.Select(eintrag => eintrag.EnumerateObject().Select(feld => feld.Name).Order().ToArray()),
            Has.All.EqualTo(new[] { "art", "durch", "zeitpunkt", "zusatz" }));
        Assert.That(eintraege.Select(Durch), Is.EqualTo(new[] { "jb/Jonas Bauer", "sa/Superadmin", "jb/Jonas Bauer", "sa/Superadmin" }));
        Assert.That(eintraege[1].GetProperty("zusatz").GetRawText(), Is.EqualTo("""{"beendeteSitzungen":2}"""));
        Assert.That(eintraege[3].GetProperty("zusatz").GetRawText(), Is.EqualTo("{}"), "das Kürzel aus dem Anlegen erscheint nicht");
        var zeiten = eintraege.Select(eintrag => eintrag.GetProperty("zeitpunkt").GetDateTimeOffset()).ToList();
        Assert.That(zeiten, Is.Ordered.Descending);
        Assert.That(verlauf.Inhalt, Does.Not.Contain("pbkdf2").And.Not.Contain(Welt.NeuesVonJb).And.Not.Contain("superadmin\""));
    }

    [Test]
    public async Task Wenn_der_notweg_das_passwort_des_superadmin_setzte_dann_nennt_sein_verlauf_durch_null()
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenEinNotwegFuerDenSuperadminAsync();

        var verlauf = await welt.WennDerSuperadminDenVerlaufLiestAsync("sa");

        Assert.That(verlauf.Status, Is.EqualTo(200), verlauf.Inhalt);
        using var dokument = JsonDocument.Parse(verlauf.Inhalt);
        var eintrag = dokument.RootElement.GetProperty("eintraege").EnumerateArray().Single();
        Assert.That(eintrag.GetProperty("art").GetString(), Is.EqualTo("benutzer.passwort-notweg"));
        Assert.That(eintrag.GetProperty("durch").ValueKind, Is.EqualTo(JsonValueKind.Null));
    }

    [TestCase("", 20)]
    [TestCase("?limit=100", 25)]
    [TestCase("?limit=1", 1)]
    public async Task Wenn_jb_25_verlaufszeilen_hat_dann_begrenzt_limit_die_eintraege(string abfrage, int erwartet)
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync();
        for (var nummer = 0; nummer < 23; nummer++)
        {
            Assert.That((await welt.WennDerSuperadminEinPasswortSetztAsync(Welt.Jb, $"Neusetzen-{nummer:00}-2026")).Status, Is.EqualTo(204));
        }

        var verlauf = await welt.WennDerSuperadminDenVerlaufLiestAsync(Welt.Jb, abfrage);

        Assert.That(verlauf.Status, Is.EqualTo(200));
        using var dokument = JsonDocument.Parse(verlauf.Inhalt);
        Assert.That(dokument.RootElement.GetProperty("eintraege").GetArrayLength(), Is.EqualTo(erwartet));
        var gelesen = welt.Protokoll().Last(zeile => zeile.Ereignis == "benutzer.verlauf-gelesen");
        Assert.That(gelesen.Text("zeilen"), Is.EqualTo(erwartet.ToString()), "gezählt an der einen Lesestelle");
    }

    [TestCase("?limit=0")]
    [TestCase("?limit=01")]
    [TestCase("?limit=101")]
    [TestCase("?limit=abc")]
    [TestCase("?limit=1&limit=2")]
    public async Task Wenn_limit_ungueltig_ist_dann_400_lesen_limit_ungueltig(string abfrage)
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();

        var verlauf = await welt.WennDerSuperadminDenVerlaufLiestAsync("sa", abfrage);

        Assert.That((verlauf.Status, verlauf.Inhalt), Is.EqualTo((400, "{\"fehler\":\"lesen.limit-ungueltig\"}")));
    }

    [Test]
    public async Task Wenn_ohne_sitzung_als_mi_oder_fuer_unbekannt_gelesen_wird_dann_401_403_und_404()
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();

        var ohne = await welt.WennMitCookieDerVerlaufGelesenWirdAsync(null, "sa");
        var miFremd = await welt.WennMitCookieDerVerlaufGelesenWirdAsync(welt.CookieVonMi, "sa");
        var miEigen = await welt.WennMitCookieDerVerlaufGelesenWirdAsync(welt.CookieVonMi, Welt.Mi);
        var unbekannt = await welt.WennDerSuperadminDenVerlaufLiestAsync("zz");
        var suche = await welt.WennDerSuperadminDenVerlaufLiestAsync("suche");

        Assert.That((ohne.Status, ohne.Inhalt), Is.EqualTo((401, "{\"fehler\":\"anmeldung.erforderlich\"}")));
        Assert.That((miFremd.Status, miFremd.Inhalt), Is.EqualTo((403, "{\"fehler\":\"recht.fehlt\"}")));
        Assert.That((miEigen.Status, miEigen.Inhalt), Is.EqualTo((403, "{\"fehler\":\"recht.fehlt\"}")));
        Assert.That((unbekannt.Status, unbekannt.Inhalt), Is.EqualTo((404, "{\"fehler\":\"benutzer.unbekannt\"}")));
        Assert.That((suche.Status, suche.Inhalt), Is.EqualTo((404, "{\"fehler\":\"benutzer.unbekannt\"}")));
    }

    private static string Durch(JsonElement eintrag)
    {
        var durch = eintrag.GetProperty("durch");
        return $"{durch.GetProperty("kuerzel").GetString()}/{durch.GetProperty("name").GetString()}";
    }
}
