using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Spaltenwechsel;

// B1635 (R00157, ADR-0111; Angriffsmatrix I0043 A, B, D, E, F): der Weg GET /api/boards/{slug}/spaltenwechsel gegen das echte Programm, mit Sitzung und mit Key.
// Welt aus R00042: mi bearbeitet „Entwicklung“, jb ist dort eingeladen, „Personal“ gehört dem Superadmin (Gehalt prüfen).
[TestFixture]
[Category("Akzeptanz")]
public sealed class SpaltenwechselUeberDieApiTests
{
    private static readonly IReadOnlyList<string> AntwortFelder = ["wechsel", "weiter"];
    private static readonly IReadOnlyList<string> ElementFelder = ["aufgabe", "geschriebenAm", "nach", "nachgetragen", "nr", "person", "ueber", "von", "zeitpunkt"];
    private static readonly IReadOnlyList<string> AufgabenFelder = ["id", "nummer", "titel"];
    private static readonly IReadOnlyList<string> SpaltenFelder = ["entfernt", "id", "name"];
    private static readonly IReadOnlyList<string> PersonenFelder = ["kuerzel", "name"];
    private const string BoardUnbekannt = "board.nicht-gefunden";

    // F1: die Feldmenge ist festgeschrieben; jedes neue Feld macht diesen Test rot.
    [Test]
    public async Task F1_Wenn_mi_mit_Sitzung_und_mit_Key_liest_dann_ist_die_Antwort_gleich_zeitlich_geordnet_nicht_zwischenspeicherbar_und_hat_genau_die_festgeschriebenen_Felder()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var key = await fall.GegebenMiHatEinenKeyAsync();

        var mitSitzung = await fall.WennDieSpaltenwechselGelesenWerdenAsync(mi, "entwicklung");
        var mitKey = await fall.WennDieSpaltenwechselGelesenWerdenAsync(null, "entwicklung", autorisierung: key);

        var antwort = AufgabeLesen.DannIstGelesen(mitSitzung);
        AufgabeLesen.DannIstGelesen(mitKey);
        Assert.That(mitKey.Inhalt, Is.EqualTo(mitSitzung.Inhalt), "Sitzung und Key lesen dasselbe");
        Assert.That(AufgabeLesen.Felder(antwort), Is.EqualTo(AntwortFelder));
        var wechsel = antwort.GetProperty("wechsel").EnumerateArray().ToList();
        Assert.That(wechsel.Select(zeile => zeile.GetProperty("aufgabe").GetProperty("titel").GetString()), Is.EqualTo(new[] { "Login reparieren", "Rechnung prüfen" }), "Zugänge in der Folge ihrer Anlage");
        Assert.That(wechsel.Select(AufgabeLesen.Felder), Is.All.EqualTo(ElementFelder));
        Assert.That(wechsel.Select(zeile => AufgabeLesen.Felder(zeile.GetProperty("aufgabe"))), Is.All.EqualTo(AufgabenFelder));
        Assert.That(wechsel.Select(zeile => AufgabeLesen.Felder(zeile.GetProperty("nach"))), Is.All.EqualTo(SpaltenFelder));
        Assert.That(wechsel.Select(zeile => AufgabeLesen.Felder(zeile.GetProperty("person"))), Is.All.EqualTo(PersonenFelder));
        Assert.That(wechsel.Select(zeile => zeile.GetProperty("von").ValueKind), Is.All.EqualTo(JsonValueKind.Null), "der Zugang hat kein von");
        Assert.That(wechsel.Select(zeile => zeile.GetProperty("nach").GetProperty("name").GetString()), Is.EqualTo(new[] { "In Arbeit", "Zu erledigen" }));
        Assert.That(wechsel.Select(zeile => zeile.GetProperty("person").GetProperty("kuerzel").GetString()), Is.All.EqualTo("mi"));
        Assert.That(wechsel.Select(zeile => zeile.GetProperty("ueber").ValueKind), Is.All.EqualTo(JsonValueKind.Null));
        Assert.That(wechsel.Select(zeile => zeile.GetProperty("nachgetragen").GetBoolean()), Is.All.False);
        Assert.That(antwort.GetProperty("weiter").ValueKind, Is.EqualTo(JsonValueKind.Null));
        Assert.That(mitSitzung.Inhalt, Does.Not.Contain("Personal").And.Not.Contain("Gehalt").And.Not.Contain("eingang").And.Not.Contain("anmeldename"));
    }

    [Test]
    public async Task D6_Wenn_limit_1_gesetzt_wird_dann_fuehrt_weiter_zur_naechsten_Seite_und_die_letzte_hat_kein_weiter()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();

        var erste = AufgabeLesen.DannIstGelesen(await fall.WennDieSpaltenwechselGelesenWerdenAsync(mi, "entwicklung", "?limit=1"));
        var weiter = erste.GetProperty("weiter").GetString()!;
        var zweite = AufgabeLesen.DannIstGelesen(await fall.WennDieSpaltenwechselGelesenWerdenAsync(mi, "entwicklung", "?limit=1&nach=" + Uri.EscapeDataString(weiter)));

        Assert.That(erste.GetProperty("wechsel")[0].GetProperty("aufgabe").GetProperty("titel").GetString(), Is.EqualTo("Login reparieren"));
        Assert.That(weiter, Does.Match("^[A-Za-z0-9_-]{1,64}$"));
        Assert.That(zweite.GetProperty("wechsel")[0].GetProperty("aufgabe").GetProperty("titel").GetString(), Is.EqualTo("Rechnung prüfen"));
        Assert.That(zweite.GetProperty("weiter").ValueKind, Is.EqualTo(JsonValueKind.Null));
    }

    [Test]
    public async Task D1_Wenn_nach_einer_Aufgabe_gefiltert_wird_dann_kommen_nur_ihre_Wechsel_und_ein_Wert_von_Personal_ergibt_eine_leere_Seite()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();

        var eigene = AufgabeLesen.DannIstGelesen(await fall.WennDieSpaltenwechselGelesenWerdenAsync(mi, "entwicklung", $"?aufgabe={fall.Login:D}"));
        var verborgen = AufgabeLesen.DannIstGelesen(await fall.WennDieSpaltenwechselGelesenWerdenAsync(mi, "entwicklung", $"?aufgabe={fall.Gehalt:D}"));
        var unbekannt = AufgabeLesen.DannIstGelesen(await fall.WennDieSpaltenwechselGelesenWerdenAsync(mi, "entwicklung", $"?aufgabe={Guid.NewGuid():D}"));

        Assert.That(eigene.GetProperty("wechsel").GetArrayLength(), Is.EqualTo(1));
        Assert.That(verborgen.GetRawText(), Is.EqualTo(unbekannt.GetRawText()), "ein Wert, den es nur auf Personal gibt, ist eine leere Seite wie ein Wert, den es nirgends gibt");
        Assert.That(verborgen.GetProperty("wechsel").GetArrayLength(), Is.Zero);
    }

    [Test]
    public async Task B1_Wenn_jb_Personal_oder_ein_unbekanntes_Board_liest_dann_antwortet_beides_byte_gleich_mit_404_und_der_Superadmin_sieht_Personal()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var jb = await fall.JbAsync();

        var personal = await fall.WennDieSpaltenwechselGelesenWerdenAsync(jb, "personal");
        var unbekannt = await fall.WennDieSpaltenwechselGelesenWerdenAsync(jb, "gibt-es-nicht");
        var eingeladen = await fall.WennDieSpaltenwechselGelesenWerdenAsync(jb, "entwicklung");
        var superadmin = AufgabeLesen.DannIstGelesen(await fall.WennDieSpaltenwechselGelesenWerdenAsync(fall.Superadmin, "personal"));

        AufgabeLesen.DannWurdeAbgewiesen(personal, 404, BoardUnbekannt);
        Assert.That(personal.Inhalt, Is.EqualTo(unbekannt.Inhalt));
        Assert.That(AufgabeLesen.VergleichbareKopfzeilen(personal), Is.EqualTo(AufgabeLesen.VergleichbareKopfzeilen(unbekannt)));
        Assert.That(eingeladen.Status, Is.EqualTo(200), "jb ist auf Entwicklung eingeladen");
        Assert.That(superadmin.GetProperty("wechsel").EnumerateArray().Select(zeile => zeile.GetProperty("aufgabe").GetProperty("titel").GetString()), Does.Contain("Gehalt prüfen"));
    }

    // E-Zeilen: Form vor Board, nur der Code, kein Echo.
    [TestCase("?aufgabe=x", 400, "lesen.filter-ungueltig")]
    [TestCase("?bord=1", 400, "lesen.filter-ungueltig")]
    [TestCase("?LIMIT=1", 400, "lesen.filter-ungueltig")]
    [TestCase("?ab=gestern", 400, "lesen.filter-ungueltig")]
    [TestCase("?ab=2026-12-01", 400, "lesen.filter-ungueltig")]
    [TestCase("?nachSpalte=0", 400, "lesen.filter-ungueltig")]
    [TestCase("?nachSpalte=1&nachSpalte=1", 400, "lesen.filter-ungueltig")]
    [TestCase("?ab=2026-12-02T00:00:00Z&bis=2026-12-01T00:00:00Z", 400, "lesen.filter-ungueltig")]
    [TestCase("?nach=%00", 400, "lesen.cursor-ungueltig")]
    [TestCase("?nach=MS4z", 400, "lesen.cursor-ungueltig")]
    [TestCase("?limit=0", 400, "lesen.limit-ungueltig")]
    [TestCase("?limit=201", 400, "lesen.limit-ungueltig")]
    [TestCase("?limit=abc", 400, "lesen.limit-ungueltig")]
    [TestCase("?limit=1&limit=2", 400, "lesen.filter-ungueltig")]
    [TestCase("?limit=1&limit=1", 400, "lesen.filter-ungueltig")]
    [TestCase("?limit=", 400, "lesen.limit-ungueltig")]
    [TestCase("?nach=", 400, "lesen.cursor-ungueltig")]
    [TestCase("?ab=", 400, "lesen.filter-ungueltig")]
    [TestCase("?=x", 400, "lesen.filter-ungueltig")]
    [TestCase("?limit[]=5", 400, "lesen.filter-ungueltig")]
    public async Task E_Wenn_die_Form_falsch_ist_dann_antwortet_der_Weg_nur_mit_dem_Code_gleich_fuer_sichtbar_und_unsichtbar(string abfrage, int status, string fehler)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var jb = await fall.JbAsync();

        var sichtbar = await fall.WennDieSpaltenwechselGelesenWerdenAsync(jb, "entwicklung", abfrage);
        var verborgen = await fall.WennDieSpaltenwechselGelesenWerdenAsync(jb, "personal", abfrage);
        var unbekannt = await fall.WennDieSpaltenwechselGelesenWerdenAsync(jb, "gibt-es-nicht", abfrage);

        AufgabeLesen.DannWurdeAbgewiesen(sichtbar, status, fehler);
        Assert.That(verborgen.Inhalt, Is.EqualTo(sichtbar.Inhalt));
        Assert.That(unbekannt.Inhalt, Is.EqualTo(sichtbar.Inhalt));
    }

    // D7: eine leere Abfragezeile ist keine Angabe — und nie still die ungefilterte Liste bei einem Namensfehler.
    [TestCase("?")]
    [TestCase("?&")]
    public async Task D7_Wenn_die_Abfragezeile_leer_ist_dann_gilt_sie_wie_keine_Angabe(string abfrage)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();

        var ohne = await fall.WennDieSpaltenwechselGelesenWerdenAsync(mi, "entwicklung");
        var leer = await fall.WennDieSpaltenwechselGelesenWerdenAsync(mi, "entwicklung", abfrage);

        Assert.That(leer.Status, Is.EqualTo(200), leer.Inhalt);
        Assert.That(leer.Inhalt, Is.EqualTo(ohne.Inhalt));
    }

    [Test]
    public async Task A_Wenn_der_Weg_ohne_Anmeldung_gelesen_wird_dann_antwortet_er_nicht_mit_Inhalt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();

        var antwort = await fall.WennDieSpaltenwechselGelesenWerdenAsync(null, "entwicklung");

        Assert.That(antwort.Status, Is.EqualTo(401), antwort.Inhalt);
        Assert.That(antwort.Inhalt, Does.Not.Contain("Login"));
    }

    // G1: das Protokoll nennt Namen und Zahlen, nie einen Wert des Aufrufers.
    [Test]
    public async Task G1_Wenn_gelesen_wird_dann_steht_eine_Zeile_mit_Zeilen_und_Filternamen_im_Protokoll_und_kein_Wert()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();

        await fall.WennDieSpaltenwechselGelesenWerdenAsync(mi, "entwicklung", $"?aufgabe={fall.Login:D}&limit=7");
        var protokoll = fall.GanzesProtokoll();

        var zeile = protokoll.Where(text => text.Contains("spaltenwechsel.gelesen", StringComparison.Ordinal)).Distinct().First();
        Assert.That(zeile, Does.Contain("aufgabe").And.Contain("limit=7").And.Contain("zeilen=1"));
        Assert.That(zeile, Does.Not.Contain(fall.Login.ToString("D")), "die Kennung des Aufrufers steht nie in der Zeile des Lesens");
    }
}
