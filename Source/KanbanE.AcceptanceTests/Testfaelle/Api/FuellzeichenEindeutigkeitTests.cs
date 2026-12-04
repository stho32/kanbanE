using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Api;
using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Testsprache.Api.Fuellzeichenwelt;

namespace KanbanE.AcceptanceTests.Testfaelle.Api;

// R00081 K4 (B0801), Angriffsmatrix F0020 D: ein Wert, der sich von einem vorhandenen nur durch Füllzeichen am Rand unterscheidet,
// wird nie ein zweiter Eintrag — Klasse, Signal, Anwendung, Key-Name je Benutzer, das eingebaute Signal „Fällig“, Label einer Aufgabe, Boardadresse.
// Die Entscheidung fällt der eindeutige Index der Test-Datenbank, nicht eine Vorabfrage. Beispielzeichen stehen nur als Escape.
[TestFixture]
[Category("Akzeptanz")]
public sealed class FuellzeichenEindeutigkeitTests
{
    private static async Task<Fuellzeichenwelt> GegebenAlphaUeberallAsync()
    {
        var fall = await GegebenAsync();
        try
        {
            Assert.That((await fall.SendeAsync(fall.Superadmin, "POST", Klassenweg, Fuellzeichenwelt.Koerper(("schluessel", "alpha"), ("bezeichnung", "Alpha"), ("farbe", "amber")))).Status, Is.EqualTo(201));
            Assert.That((await fall.SendeAsync(fall.Superadmin, "POST", Signaleweg, Fuellzeichenwelt.Koerper(("schluessel", "alpha"), ("bezeichnung", "Alpha"), ("farbe", "amber")))).Status, Is.EqualTo(201));
            Assert.That((await fall.SendeAsync(fall.Superadmin, "POST", Anwendungenweg, Fuellzeichenwelt.Koerper(("kuerzel", "alpha"), ("name", "Alpha")))).Status, Is.EqualTo(201));
            Assert.That((await fall.SendeAsync(fall.Superadmin, "POST", Keysweg, Fuellzeichenwelt.Koerper(("name", "Alpha")))).Status, Is.EqualTo(201));
            return fall;
        }
        catch
        {
            await fall.DisposeAsync();
            throw;
        }
    }

    private static string[] Varianten(string fuellzeichen) => ["Alpha" + fuellzeichen, fuellzeichen + "Alpha", fuellzeichen + "Alpha" + fuellzeichen];

    private static async Task<long[]> ZahlenAsync(Fuellzeichenwelt fall) =>
    [
        await fall.ZaehleAsync("SELECT COUNT(*) FROM dbo.Klassenvorgabe;"),
        await fall.ZaehleAsync("SELECT COUNT(*) FROM dbo.Signaleinrichtung;"),
        await fall.ZaehleAsync("SELECT COUNT(*) FROM dbo.Anwendung;"),
        await fall.ZaehleAsync("SELECT COUNT(*) FROM dbo.ApiKey;")
    ];

    // D1: je Feld und je Füllzeichen drei Formen → 409 mit dem Code des Felds, die Zahl der Einträge bleibt.
    [Test]
    public async Task D1_Wenn_ein_Wert_sich_nur_durch_Fuellzeichen_am_Rand_von_Alpha_unterscheidet_dann_409_und_die_Zahl_der_Eintraege_bleibt()
    {
        await using var fall = await GegebenAlphaUeberallAsync();
        var vorher = await ZahlenAsync(fall);
        var falsch = new List<string>();
        var nummer = 0;

        foreach (var x in Fuellzeichen)
        {
            foreach (var wert in Varianten(x))
            {
                nummer++;
                var klasse = await fall.SendeAsync(fall.Superadmin, "POST", Klassenweg, Fuellzeichenwelt.Koerper(("schluessel", "k" + nummer), ("bezeichnung", wert), ("farbe", "amber")));
                var signal = await fall.SendeAsync(fall.Superadmin, "POST", Signaleweg, Fuellzeichenwelt.Koerper(("schluessel", "s" + nummer), ("bezeichnung", wert), ("farbe", "amber")));
                var anwendung = await fall.SendeAsync(fall.Superadmin, "POST", Anwendungenweg, Fuellzeichenwelt.Koerper(("kuerzel", "a" + nummer), ("name", wert)));
                var key = await fall.SendeAsync(fall.Superadmin, "POST", Keysweg, Fuellzeichenwelt.Koerper(("name", wert)));
                foreach (var (name, antwort, code) in new[]
                         {
                             ("Klasse", klasse, "klasse.bezeichnung-vergeben"), ("Signal", signal, "signal.bezeichnung-vergeben"),
                             ("Anwendung", anwendung, "anwendung.name-vergeben"), ("Key", key, "key.name-vergeben")
                         })
                {
                    if (antwort.Status != 409 || Code(antwort) != code)
                    {
                        falsch.Add($"{name} {Beschreibe(wert)}: {antwort.Status} {antwort.Inhalt}");
                    }
                }
            }
        }

        Assert.That(falsch, Is.Empty);
        Assert.That(await ZahlenAsync(fall), Is.EqualTo(vorher), "kein zweiter, gleich aussehender Eintrag");
    }

    // D2: das Umbenennen auf den gekürzten Namen eines anderen Eintrags weist der Index ab; der Eintrag behält seinen Namen.
    [Test]
    public async Task D2_Wenn_Beta_in_Alpha_mit_Fuellzeichen_umbenannt_wird_dann_409_und_Beta_heisst_weiter_Beta()
    {
        await using var fall = await GegebenAlphaUeberallAsync();
        Assert.That((await fall.SendeAsync(fall.Superadmin, "POST", Klassenweg, Fuellzeichenwelt.Koerper(("schluessel", "beta"), ("bezeichnung", "Beta"), ("farbe", "amber")))).Status, Is.EqualTo(201));
        Assert.That((await fall.SendeAsync(fall.Superadmin, "POST", Signaleweg, Fuellzeichenwelt.Koerper(("schluessel", "beta"), ("bezeichnung", "Beta"), ("farbe", "amber")))).Status, Is.EqualTo(201));
        Assert.That((await fall.SendeAsync(fall.Superadmin, "POST", Anwendungenweg, Fuellzeichenwelt.Koerper(("kuerzel", "beta"), ("name", "Beta")))).Status, Is.EqualTo(201));

        var klasse = await fall.SendeAsync(fall.Superadmin, "PUT", Klassenweg + "/beta", Fuellzeichenwelt.Koerper(("bezeichnung", "Alpha\u1160"), ("farbe", "blue")));
        var signal = await fall.SendeAsync(fall.Superadmin, "PUT", Signaleweg + "/beta", Fuellzeichenwelt.Koerper(("bezeichnung", "\u3164Alpha"), ("farbe", "blue")));
        var anwendung = await fall.SendeAsync(fall.Superadmin, "PUT", Anwendungenweg + "/beta", Fuellzeichenwelt.Koerper(("name", "\uFFA0Alpha\u2800")));

        DannAbgewiesen(klasse, 409, "klasse.bezeichnung-vergeben", "Klasse");
        DannAbgewiesen(signal, 409, "signal.bezeichnung-vergeben", "Signal");
        DannAbgewiesen(anwendung, 409, "anwendung.name-vergeben", "Anwendung");
        Assert.That(await fall.ZaehleAsync("SELECT COUNT(*) FROM dbo.Klassenvorgabe WHERE Bezeichnung = N'Beta';"), Is.EqualTo(1));
        Assert.That(await fall.ZaehleAsync("SELECT COUNT(*) FROM dbo.Signaleinrichtung WHERE Bezeichnung = N'Beta' AND Farbe = 'amber';"), Is.EqualTo(1));
        Assert.That(await fall.ZaehleAsync("SELECT COUNT(*) FROM dbo.Anwendung WHERE Name = N'Beta';"), Is.EqualTo(1));
    }

    // D3: Groß/Klein mit Füllzeichen — der Index kennt die Kollation, die Anwendung kürzt zuerst.
    [TestCase("ALPHA\u3164")]
    [TestCase("alpha\u2800")]
    public async Task D3_Wenn_der_Wert_nur_in_Gross_Klein_und_Fuellzeichen_abweicht_dann_409(string wert)
    {
        await using var fall = await GegebenAlphaUeberallAsync();

        var klasse = await fall.SendeAsync(fall.Superadmin, "POST", Klassenweg, Fuellzeichenwelt.Koerper(("schluessel", "gk"), ("bezeichnung", wert), ("farbe", "amber")));
        var signal = await fall.SendeAsync(fall.Superadmin, "POST", Signaleweg, Fuellzeichenwelt.Koerper(("schluessel", "gk"), ("bezeichnung", wert), ("farbe", "amber")));

        DannAbgewiesen(klasse, 409, "klasse.bezeichnung-vergeben", "Klasse");
        DannAbgewiesen(signal, 409, "signal.bezeichnung-vergeben", "Signal");
    }

    // D4: das eingebaute Signal „Fällig“ mit Füllzeichen am Rand trifft dieselbe Sperre wie „Fällig“ selbst.
    [TestCase("Fällig", "Kontrolle")]
    [TestCase("Fällig\u3164", "hinten")]
    [TestCase("\u2800Fällig", "vorn")]
    [TestCase("FÄLLIG\uFFA0", "Großschrift")]
    public async Task D4_Wenn_ein_Signal_dem_eingebauten_Faellig_mit_Fuellzeichen_gleicht_dann_409_signal_bezeichnung_vergeben(string bezeichnung, string fall)
    {
        await using var welt = await GegebenAsync();
        var vorher = await welt.ZaehleAsync("SELECT COUNT(*) FROM dbo.Signaleinrichtung;");

        var antwort = await welt.SendeAsync(welt.Superadmin, "POST", Signaleweg, Fuellzeichenwelt.Koerper(("schluessel", "faellig2"), ("bezeichnung", bezeichnung), ("farbe", "amber")));

        DannAbgewiesen(antwort, 409, "signal.bezeichnung-vergeben", fall);
        Assert.That(await welt.ZaehleAsync("SELECT COUNT(*) FROM dbo.Signaleinrichtung;"), Is.EqualTo(vorher));
    }

    // D5: die Änderung auf sich selbst mit Füllzeichen am Rand kollidiert nicht mit sich — gespeichert wird die gekürzte Fassung.
    [Test]
    public async Task D5_Wenn_Beta_sich_selbst_mit_Fuellzeichen_am_Rand_aendert_dann_200_ohne_409_und_der_Wert_wird_gekuerzt_gelesen()
    {
        await using var fall = await GegebenAsync();
        Assert.That((await fall.SendeAsync(fall.Superadmin, "POST", Klassenweg, Fuellzeichenwelt.Koerper(("schluessel", "beta"), ("bezeichnung", "Beta"), ("farbe", "amber")))).Status, Is.EqualTo(201));

        var antwort = await fall.SendeAsync(fall.Superadmin, "PUT", Klassenweg + "/beta", Fuellzeichenwelt.Koerper(("bezeichnung", "Beta\u2800"), ("farbe", "blue")));

        Assert.That((antwort.Status, Text(antwort, "bezeichnung")), Is.EqualTo((200, "Beta")), antwort.Inhalt);
        var gelesen = KlassenApi.LiesZeilen(await fall.SendeAsync(fall.Superadmin, "GET", Klassenweg));
        Assert.That(gelesen.Single(), Is.EqualTo(new Klassenzeile("beta", "Beta", "blue")));
    }

    // D6: zwei Anfragen gleichzeitig — genau eine gewinnt, die andere bekommt 409; die Entscheidung fällt der Index.
    [Test]
    public async Task D6_Wenn_Gamma_und_Gamma_mit_Fuellzeichen_gleichzeitig_gesendet_werden_dann_genau_eine_201_und_eine_409()
    {
        await using var fall = await GegebenAsync();
        var ergebnisse = new List<string>();

        for (var lauf = 0; lauf < 20; lauf++)
        {
            var name = $"Gamma{lauf}";
            var klassen = await Task.WhenAll(
                fall.SendeAsync(fall.Superadmin, "POST", Klassenweg, Fuellzeichenwelt.Koerper(("schluessel", $"ga{lauf}"), ("bezeichnung", name), ("farbe", "amber"))),
                fall.SendeAsync(fall.Superadmin, "POST", Klassenweg, Fuellzeichenwelt.Koerper(("schluessel", $"gb{lauf}"), ("bezeichnung", name + "\u3164"), ("farbe", "amber"))));
            var signale = await Task.WhenAll(
                fall.SendeAsync(fall.Superadmin, "POST", Signaleweg, Fuellzeichenwelt.Koerper(("schluessel", $"ga{lauf}"), ("bezeichnung", name), ("farbe", "amber"))),
                fall.SendeAsync(fall.Superadmin, "POST", Signaleweg, Fuellzeichenwelt.Koerper(("schluessel", $"gb{lauf}"), ("bezeichnung", "\u2800" + name), ("farbe", "amber"))));
            ergebnisse.Add(string.Join("/", klassen.Select(antwort => antwort.Status).Order()) + " " + string.Join("/", signale.Select(antwort => antwort.Status).Order()));
        }

        Assert.That(ergebnisse, Is.All.EqualTo("201/409 201/409"));
        Assert.That(await fall.ZaehleAsync("SELECT COUNT(*) FROM dbo.Klassenvorgabe WHERE Bezeichnung LIKE N'Gamma%';"), Is.EqualTo(20));
        Assert.That(fall.Instanz.Konsolenprotokoll().Count(zeile => zeile.Ereignis == "anfrage.fehlgeschlagen"), Is.Zero, "kein 5xx");
    }

    // D7: die Länge zählt den gespeicherten Wert an beiden Grenzen (Q6): Grenze plus Füllzeichen geht, Grenze plus eins plus Füllzeichen nicht.
    [Test]
    public async Task D7_Wenn_ein_Wert_an_der_Laengengrenze_Fuellzeichen_am_Rand_traegt_dann_zaehlt_die_gekuerzte_Laenge()
    {
        await using var fall = await GegebenAsync();
        var mi = await fall.MiAsync();
        var ergebnisse = new List<string>();

        async Task<string> PruefeAsync(string name, Func<string, Task<Apiantwort>> sende, string feld, int grenze, string ungueltig)
        {
            var an = await sende(new string('x', grenze) + "\u3164");
            var darueber = await sende("\u2800" + new string('x', grenze + 1));
            var gespeichert = an.Status is 200 or 201 ? Text(an, feld).Length : -1;
            if (an.Status is not (200 or 201) || gespeichert != grenze || darueber.Status != 400 || Code(darueber) != ungueltig)
            {
                return $"{name}: an {an.Status} gespeichert {gespeichert}; darüber {darueber.Status} {darueber.Inhalt}";
            }

            return "";
        }

        ergebnisse.Add(await PruefeAsync("Klasse", w => fall.SendeAsync(fall.Superadmin, "POST", Klassenweg, Fuellzeichenwelt.Koerper(("schluessel", "lk" + w.Length), ("bezeichnung", w), ("farbe", "amber"))),
            "bezeichnung", 60, "klasse.bezeichnung-ungueltig"));
        ergebnisse.Add(await PruefeAsync("Signal", w => fall.SendeAsync(fall.Superadmin, "POST", Signaleweg, Fuellzeichenwelt.Koerper(("schluessel", "ls" + w.Length), ("bezeichnung", w), ("farbe", "amber"))),
            "bezeichnung", 60, "signal.bezeichnung-ungueltig"));
        ergebnisse.Add(await PruefeAsync("Anwendung", w => fall.SendeAsync(fall.Superadmin, "POST", Anwendungenweg, Fuellzeichenwelt.Koerper(("kuerzel", "la" + w.Length % 10), ("name", w))),
            "name", 60, "anwendung.name-ungueltig"));
        ergebnisse.Add(await PruefeAsync("Key", w => fall.SendeAsync(mi, "POST", Keysweg, Fuellzeichenwelt.Koerper(("name", w))),
            "name", 64, "name.ungueltig"));
        ergebnisse.Add(await PruefeAsync("Aufgabentitel", w => fall.SendeAsync(mi, "POST", Aufgabenweg, Fuellzeichenwelt.Koerper(("titel", w), ("board", "entwicklung"))),
            "titel", 200, "titel.ungueltig"));
        ergebnisse.Add(await PruefeAsync("Person", w => fall.SendeAsync(mi, "POST", Personenweg, Fuellzeichenwelt.Koerper(("kuerzel", "lp" + w.Length % 10), ("name", w), ("art", "agent"))),
            "name", 200, "name.ungueltig"));
        var aufgabe = await fall.AufgabeEinsAsync();
        var labelAn = await fall.SendeAsync(mi, "PATCH", Aufgabenweg + "/" + aufgabe, Fuellzeichenwelt.Koerper(("labels", new[] { new string('x', 50) + "\u3164" })));
        var labelDarueber = await fall.SendeAsync(mi, "PATCH", Aufgabenweg + "/" + aufgabe, Fuellzeichenwelt.Koerper(("labels", new[] { "\u2800" + new string('x', 51) })));
        if (labelAn.Status != 200 || labelDarueber.Status != 400 || Code(labelDarueber) != "labels.ungueltig")
        {
            ergebnisse.Add($"Label: an {labelAn.Status}; darüber {labelDarueber.Status} {labelDarueber.Inhalt}");
        }

        Assert.That(ergebnisse.Where(zeile => zeile != ""), Is.Empty);
    }

    // D8: ein Füllzeichen in der Mitte trennt (PO-Entscheidung): Basis und Basis mit Füllzeichen in der Mitte bestehen nebeneinander, in jedem
    // eindeutigen Feld. Je Füllzeichen eine eigene Basis: der Index setzt U+FFA0 (halbbreit) und U+3164 gleich, die Mitte-Varianten untereinander kollidieren.
    [Test]
    public async Task D8_Wenn_ein_Fuellzeichen_in_der_Mitte_steht_dann_entstehen_beide_Eintraege_nebeneinander()
    {
        await using var fall = await GegebenAsync();
        string[] basen = ["Alpha", "Beta", "Gamma", "Delta", "Omega"];
        var abweichungen = new List<string>();

        for (var nummer = 0; nummer < Fuellzeichen.Length; nummer++)
        {
            var basis = basen[nummer];
            var mitte = basis[..2] + Fuellzeichen[nummer] + basis[2..];
            foreach (var wert in new[] { basis, mitte })
            {
                foreach (var (name, antwort) in new[]
                         {
                             ("Klasse", await fall.SendeAsync(fall.Superadmin, "POST", Klassenweg, Fuellzeichenwelt.Koerper(("schluessel", $"m{nummer}{wert.Length}"), ("bezeichnung", wert), ("farbe", "amber")))),
                             ("Signal", await fall.SendeAsync(fall.Superadmin, "POST", Signaleweg, Fuellzeichenwelt.Koerper(("schluessel", $"m{nummer}{wert.Length}"), ("bezeichnung", wert), ("farbe", "amber")))),
                             ("Anwendung", await fall.SendeAsync(fall.Superadmin, "POST", Anwendungenweg, Fuellzeichenwelt.Koerper(("kuerzel", $"m{nummer}{wert.Length}"), ("name", wert)))),
                             ("Key", await fall.SendeAsync(fall.Superadmin, "POST", Keysweg, Fuellzeichenwelt.Koerper(("name", wert))))
                         })
                {
                    if (antwort.Status != 201)
                    {
                        abweichungen.Add($"{name} {Beschreibe(wert)}: {antwort.Status} {antwort.Inhalt}");
                    }
                }
            }
        }

        Assert.That(abweichungen, Is.Empty);
    }

    // D9: Boardadresse — ein Titel, der gekürzt „Alpha“ ergibt, trifft die Adresse von „Alpha“; in der Mitte entsteht „al-pha“.
    [Test]
    public async Task D9_Wenn_ein_Boardtitel_gekuerzt_die_Adresse_eines_Boards_trifft_dann_409_adresse_vergeben_und_die_Mitte_gibt_al_pha()
    {
        await using var fall = await GegebenAsync();
        Assert.That((await fall.SendeAsync(fall.Superadmin, "POST", Boardsweg, Fuellzeichenwelt.Koerper(("titel", "Alpha")))).Status, Is.EqualTo(201));

        var rand = await fall.SendeAsync(fall.Superadmin, "POST", Boardsweg, Fuellzeichenwelt.Koerper(("titel", "Alpha\u3164")));
        var mitte = await fall.SendeAsync(fall.Superadmin, "POST", Boardsweg, Fuellzeichenwelt.Koerper(("titel", "Al\u3164pha")));

        Assert.That((rand.Status, Code(rand)), Is.EqualTo((409, "board.adresse-vergeben")), rand.Inhalt);
        Assert.That((mitte.Status, Text(mitte, "slug"), Text(mitte, "titel")), Is.EqualTo((201, "al-pha", "Al\u3164pha")));
    }

    // D10/D11: Labels — der Faltschlüssel entsteht aus dem getrimmten Wert, die Zahl zählt nach dem Trim.
    [TestCase("ui", "ui\u3164")]
    [TestCase("ui", "UI\u2800")]
    [TestCase("ui", "\uFFA0ui")]
    public async Task D10_Wenn_ein_Label_nach_dem_Kuerzen_einem_anderen_gleicht_dann_bleibt_ein_Label(string erstes, string zweites)
    {
        await using var fall = await GegebenAsync();
        var mi = await fall.MiAsync();
        var aufgabe = await fall.AufgabeEinsAsync();

        var antwort = await fall.SendeAsync(mi, "PATCH", Aufgabenweg + "/" + aufgabe, Fuellzeichenwelt.Koerper(("labels", new[] { erstes, zweites })));

        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        Assert.That(dokument.RootElement.GetProperty("labels").EnumerateArray().Select(eintrag => eintrag.GetString()), Is.EqualTo(new[] { "ui" }));
    }

    [Test]
    public async Task D11_Wenn_zwanzig_verschiedene_Labels_und_eine_Dublette_mit_Fuellzeichen_kommen_dann_200_mit_zwanzig_und_ein_einundzwanzigstes_gibt_400()
    {
        await using var fall = await GegebenAsync();
        var mi = await fall.MiAsync();
        var aufgabe = await fall.AufgabeEinsAsync();
        var zwanzig = Enumerable.Range(0, 20).Select(nummer => $"l{nummer:00}").ToArray();

        var mitDublette = await fall.SendeAsync(mi, "PATCH", Aufgabenweg + "/" + aufgabe, Fuellzeichenwelt.Koerper(("labels", zwanzig.Append("l00\u3164").ToArray())));
        var einundzwanzig = await fall.SendeAsync(mi, "PATCH", Aufgabenweg + "/" + aufgabe, Fuellzeichenwelt.Koerper(("labels", zwanzig.Append("l20").ToArray())));

        Assert.That(mitDublette.Status, Is.EqualTo(200), mitDublette.Inhalt);
        using var dokument = JsonDocument.Parse(mitDublette.Inhalt);
        Assert.That(dokument.RootElement.GetProperty("labels").EnumerateArray().Select(eintrag => eintrag.GetString()), Is.EqualTo(zwanzig));
        DannAbgewiesen(einundzwanzig, 400, "labels.ungueltig", "21 verschiedene");
    }

    // D12-Hinweis: Key-Namen gelten je Benutzer — dasselbe „Alpha“ eines anderen Benutzers ist kein Doppelgänger.
    [Test]
    public async Task D_Wenn_zwei_Benutzer_denselben_Key_Namen_mit_Fuellzeichen_waehlen_dann_kollidieren_sie_nicht()
    {
        await using var fall = await GegebenAlphaUeberallAsync();
        var mi = await fall.MiAsync();

        var antwort = await fall.SendeAsync(mi, "POST", Keysweg, Fuellzeichenwelt.Koerper(("name", "Alpha\u115F")));

        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        Assert.That(Text(antwort, "name"), Is.EqualTo("Alpha"));
    }

    private static string Beschreibe(string wert) => string.Concat(wert.Select(zeichen => zeichen is >= ' ' and <= '~' ? zeichen.ToString() : $"\\u{(int)zeichen:X4}"));
}
