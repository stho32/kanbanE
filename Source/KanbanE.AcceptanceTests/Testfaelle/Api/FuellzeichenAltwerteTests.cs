using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Api;
using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Testsprache.Api.Fuellzeichenwelt;

namespace KanbanE.AcceptanceTests.Testfaelle.Api;

// R00081 K7 (B0803), Angriffsmatrix F0020 G: Altwerte mit Füllzeichen aus der Vorversion bleiben unverändert lesbar, blockieren keine fremde
// Aktion, und jeder Schreibweg prüft neu (nie beim Lesen). Die Altwerte kann kein Weg mehr anlegen; sie werden per SQL in der Test-Datenbank gesetzt.
// Beispielzeichen stehen nur als Escape.
[TestFixture]
[Category("Akzeptanz")]
public sealed class FuellzeichenAltwerteTests
{
    private const string KlasseSetzen = """
        UPDATE v SET v.Bezeichnung = @b FROM dbo.Klassenvorgabe v JOIN dbo.Klasse k ON k.Id = v.KlasseId WHERE k.Schluessel = @s;
        """;

    private const string SignalSetzen = """
        UPDATE e SET e.Bezeichnung = @b FROM dbo.Signaleinrichtung e JOIN dbo.Signal s ON s.Id = e.SignalId WHERE s.Schluessel = @s;
        """;

    private static async Task<Fuellzeichenwelt> GegebenAltwerteAsync()
    {
        var fall = await GegebenAsync();
        try
        {
            foreach (var (schluessel, bezeichnung) in new[] { ("alpha", "Alpha"), ("alt", "Alt"), ("leer", "Leer"), ("beta", "Beta") })
            {
                Assert.That((await fall.SendeAsync(fall.Superadmin, "POST", Klassenweg, Fuellzeichenwelt.Koerper(("schluessel", schluessel), ("bezeichnung", bezeichnung), ("farbe", "amber")))).Status, Is.EqualTo(201));
            }

            foreach (var (schluessel, bezeichnung) in new[] { ("alpha", "Alpha"), ("alt", "Alt"), ("leer", "Leer"), ("faellig", "Faellig") })
            {
                Assert.That((await fall.SendeAsync(fall.Superadmin, "POST", Signaleweg, Fuellzeichenwelt.Koerper(("schluessel", schluessel), ("bezeichnung", bezeichnung), ("farbe", "amber")))).Status, Is.EqualTo(201));
            }

            Assert.That((await fall.SendeAsync(fall.Superadmin, "POST", Anwendungenweg, Fuellzeichenwelt.Koerper(("kuerzel", "alpha"), ("name", "Alpha")))).Status, Is.EqualTo(201));
            Assert.That((await fall.SendeAsync(fall.Superadmin, "POST", Anwendungenweg, Fuellzeichenwelt.Koerper(("kuerzel", "alt"), ("name", "Alt")))).Status, Is.EqualTo(201));
            await fall.SetzeAsync(KlasseSetzen, ("@b", "Alpha\u3164"), ("@s", "alt"));
            await fall.SetzeAsync(KlasseSetzen, ("@b", "\u3164"), ("@s", "leer"));
            await fall.SetzeAsync(KlasseSetzen, ("@b", "Beta\u2800"), ("@s", "beta"));
            await fall.SetzeAsync(SignalSetzen, ("@b", "Alpha\u3164"), ("@s", "alt"));
            await fall.SetzeAsync(SignalSetzen, ("@b", "\u3164"), ("@s", "leer"));
            await fall.SetzeAsync(SignalSetzen, ("@b", "Fällig\u3164"), ("@s", "faellig"));
            await fall.SetzeAsync("UPDATE dbo.Anwendung SET Name = @b WHERE Kuerzel = @s;", ("@b", "Alpha\uFFA0"), ("@s", "alt"));
            return fall;
        }
        catch
        {
            await fall.DisposeAsync();
            throw;
        }
    }

    private static IEnumerable<string> Texte(JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.String:
                yield return element.GetString()!;
                break;
            case JsonValueKind.Array:
                foreach (var kind in element.EnumerateArray().SelectMany(Texte))
                {
                    yield return kind;
                }

                break;
            case JsonValueKind.Object:
                foreach (var kind in element.EnumerateObject().SelectMany(eigenschaft => Texte(eigenschaft.Value)))
                {
                    yield return kind;
                }

                break;
        }
    }

    // G1: die Listen liefern die Altwerte Zeichen für Zeichen unverändert, nie 5xx, keine Prüfung beim Lesen.
    [Test]
    public async Task G1_Wenn_Altwerte_mit_Fuellzeichen_gelesen_werden_dann_kommen_sie_unveraendert_und_ohne_Fehler()
    {
        await using var fall = await GegebenAltwerteAsync();
        var mi = await fall.MiAsync();
        var aufgabe = await fall.AufgabeEinsAsync();
        await fall.SetzeAsync("UPDATE dbo.Aufgabe SET Titel = @b WHERE Id = @id;", ("@b", "\u3164"), ("@id", aufgabe));
        await fall.SetzeAsync("UPDATE dbo.Person SET Name = @b WHERE Kuerzel = N'mi';", ("@b", "\u3164Mira"));
        Assert.That((await fall.SendeAsync(mi, "POST", Keysweg, Fuellzeichenwelt.Koerper(("name", "ersatz")))).Status, Is.EqualTo(201));
        await fall.SetzeAsync("UPDATE dbo.ApiKey SET Name = @b WHERE Name = @a;", ("@b", "Alpha\u115F"), ("@a", "ersatz"));

        var klassen = Texte(await fall.LeseAsync(fall.Superadmin, Klassenweg)).ToArray();
        var signale = Texte(await fall.LeseAsync(fall.Superadmin, Signaleweg)).ToArray();
        var anwendungen = Texte(await fall.LeseAsync(fall.Superadmin, Anwendungenweg)).ToArray();
        var personen = Texte(await fall.LeseAsync(fall.Superadmin, Personenweg)).ToArray();
        var keys = Texte(await fall.LeseAsync(mi, Keysweg)).ToArray();
        var gelesen = Texte(await fall.LeseAsync(mi, Aufgabenweg + "/" + aufgabe)).ToArray();

        Assert.That(klassen, Does.Contain("Alpha\u3164").And.Contain("\u3164").And.Contain("Beta\u2800"));
        Assert.That(signale, Does.Contain("Alpha\u3164").And.Contain("\u3164").And.Contain("Fällig\u3164"));
        Assert.That(anwendungen, Does.Contain("Alpha\uFFA0"));
        Assert.That(personen, Does.Contain("\u3164Mira"));
        Assert.That(keys, Does.Contain("Alpha\u115F"));
        Assert.That(gelesen, Does.Contain("\u3164"));
        Assert.That(fall.Instanz.Konsolenprotokoll().Count(zeile => zeile.Ereignis == "anfrage.fehlgeschlagen"), Is.Zero);
    }

    // G2/G3: ändert jemand nur die Farbe eines Altwerts, prüft der Schreibweg den Wert neu — am Feld, mit Code, ohne Änderung.
    [Test]
    public async Task G2_Wenn_die_Klasse_alt_mit_unveraenderter_Bezeichnung_gespeichert_wird_dann_409_und_Bezeichnung_und_Farbe_bleiben()
    {
        await using var fall = await GegebenAltwerteAsync();

        var farbe = await fall.SendeAsync(fall.Superadmin, "PUT", Klassenweg + "/alt", Fuellzeichenwelt.Koerper(("bezeichnung", "Alpha\u3164"), ("farbe", "blue")));
        var umbenannt = await fall.SendeAsync(fall.Superadmin, "PUT", Klassenweg + "/alt", Fuellzeichenwelt.Koerper(("bezeichnung", "Alpha alt"), ("farbe", "blue")));

        DannAbgewiesen(farbe, 409, "klasse.bezeichnung-vergeben", "Farbe ändern am Altwert");
        Assert.That((umbenannt.Status, Text(umbenannt, "bezeichnung")), Is.EqualTo((200, "Alpha alt")), umbenannt.Inhalt);
    }

    [Test]
    public async Task G2_Wenn_die_Farbe_geaendert_wird_und_die_Abweisung_kam_dann_stehen_Bezeichnung_und_Farbe_unveraendert_in_der_Lesesicht()
    {
        await using var fall = await GegebenAltwerteAsync();

        await fall.SendeAsync(fall.Superadmin, "PUT", Klassenweg + "/alt", Fuellzeichenwelt.Koerper(("bezeichnung", "Alpha\u3164"), ("farbe", "blue")));

        var zeilen = KlassenApi.LiesZeilen(await fall.SendeAsync(fall.Superadmin, "GET", Klassenweg));
        Assert.That(zeilen.Single(zeile => zeile.Schluessel == "alt"), Is.EqualTo(new Klassenzeile("alt", "Alpha\u3164", "amber")));
    }

    [Test]
    public async Task G3_Wenn_ein_Altwert_unveraendert_gesendet_wird_dann_weist_jeder_Schreibweg_ihn_mit_dem_Code_des_Felds_ab_und_der_Wert_bleibt()
    {
        await using var fall = await GegebenAltwerteAsync();

        var klasseLeer = await fall.SendeAsync(fall.Superadmin, "PUT", Klassenweg + "/leer", Fuellzeichenwelt.Koerper(("bezeichnung", "\u3164"), ("farbe", "blue")));
        var signalLeer = await fall.SendeAsync(fall.Superadmin, "PUT", Signaleweg + "/leer", Fuellzeichenwelt.Koerper(("bezeichnung", "\u3164"), ("farbe", "blue")));
        var signalFaellig = await fall.SendeAsync(fall.Superadmin, "PUT", Signaleweg + "/faellig", Fuellzeichenwelt.Koerper(("bezeichnung", "Fällig\u3164"), ("farbe", "blue")));
        var anwendung = await fall.SendeAsync(fall.Superadmin, "PUT", Anwendungenweg + "/alt", Fuellzeichenwelt.Koerper(("name", "Alpha\uFFA0")));

        DannAbgewiesen(klasseLeer, 400, "klasse.bezeichnung-ungueltig", "Klasse leer");
        DannAbgewiesen(signalLeer, 400, "signal.bezeichnung-ungueltig", "Signal leer");
        DannAbgewiesen(signalFaellig, 409, "signal.bezeichnung-vergeben", "Fällig mit Füllzeichen");
        DannAbgewiesen(anwendung, 409, "anwendung.name-vergeben", "Anwendung");
        Assert.That(await fall.ZaehleAsync("SELECT COUNT(*) FROM dbo.Klassenvorgabe WHERE Bezeichnung = NCHAR(0x3164);"), Is.EqualTo(1));
        Assert.That(await fall.ZaehleAsync("SELECT COUNT(*) FROM dbo.Signaleinrichtung WHERE Farbe = 'blue';"), Is.Zero, "keine Farbe wurde geändert");
        Assert.That(await fall.ZaehleAsync("SELECT COUNT(*) FROM dbo.Anwendung WHERE Name = N'Alpha' + NCHAR(0xFFA0);"), Is.EqualTo(1));

        var klasse = await fall.SendeAsync(fall.Superadmin, "PUT", Klassenweg + "/leer", Fuellzeichenwelt.Koerper(("bezeichnung", "Leer"), ("farbe", "blue")));
        var signal = await fall.SendeAsync(fall.Superadmin, "PUT", Signaleweg + "/leer", Fuellzeichenwelt.Koerper(("bezeichnung", "Leer"), ("farbe", "blue")));
        var neueAnwendung = await fall.SendeAsync(fall.Superadmin, "PUT", Anwendungenweg + "/alt", Fuellzeichenwelt.Koerper(("name", "Alt neu")));
        Assert.That((klasse.Status, signal.Status, neueAnwendung.Status), Is.EqualTo((200, 200, 200)), "mit neuem Namen gelingt es");
    }

    // G4: ohne Kollision wird der Rand still gekürzt (PO Zeile 166) und die Änderung geht durch.
    [Test]
    public async Task G4_Wenn_die_Klasse_beta_mit_Fuellzeichen_am_Rand_ohne_Kollision_gespeichert_wird_dann_200_gekuerzt_und_die_Farbe_gilt()
    {
        await using var fall = await GegebenAltwerteAsync();

        var antwort = await fall.SendeAsync(fall.Superadmin, "PUT", Klassenweg + "/beta", Fuellzeichenwelt.Koerper(("bezeichnung", "Beta\u2800"), ("farbe", "blue")));

        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        var zeilen = KlassenApi.LiesZeilen(await fall.SendeAsync(fall.Superadmin, "GET", Klassenweg));
        Assert.That(zeilen.Single(zeile => zeile.Schluessel == "beta"), Is.EqualTo(new Klassenzeile("beta", "Beta", "blue")));
    }

    // G5: Felder, die nicht gesendet werden, werden nicht geprüft — fremde Aktionen auf Aufgabe und Person mit Altwert gehen durch.
    [Test]
    public async Task G5_Wenn_eine_Aufgabe_mit_Altwert_Titel_kommentiert_beschrieben_und_bewegt_wird_dann_gehen_die_Aktionen_durch_und_der_Titel_bleibt()
    {
        await using var fall = await GegebenAltwerteAsync();
        var mi = await fall.MiAsync();
        var aufgabe = await fall.AufgabeEinsAsync();
        await fall.SetzeAsync("UPDATE dbo.Aufgabe SET Titel = @b WHERE Id = @id;", ("@b", "\u3164"), ("@id", aufgabe));
        var inArbeit = await fall.Welt.SpalteAsync("entwicklung", "In Arbeit");

        var kommentar = await fall.SendeAsync(mi, "POST", Aufgabenweg + "/" + aufgabe + "/kommentare", Fuellzeichenwelt.Koerper(("text", "Hallo")));
        var beschreibung = await fall.SendeAsync(mi, "PATCH", Aufgabenweg + "/" + aufgabe, Fuellzeichenwelt.Koerper(("beschreibung", "Ein Text")));
        var bewegt = await fall.Welt.WennEinClientBewegtAsync(mi, "entwicklung", aufgabe, inArbeit);

        Assert.That((kommentar.Status, beschreibung.Status, bewegt.Status), Is.EqualTo((201, 200, 200)), $"{kommentar.Inhalt} {beschreibung.Inhalt} {bewegt.Inhalt}");
        Assert.That(await fall.SkalarAsync("SELECT Titel FROM dbo.Aufgabe WHERE Id = @id;", ("@id", aufgabe)), Is.EqualTo("\u3164"));
    }

    [Test]
    public async Task G5_Wenn_eine_Person_mit_Altwert_Namen_ihr_Kuerzel_wechselt_oder_ein_Recht_bekommt_dann_gehen_die_Aktionen_durch_und_der_Name_bleibt()
    {
        await using var fall = await GegebenAltwerteAsync();
        Assert.That((await fall.SendeAsync(fall.Superadmin, "POST", Personenweg, Fuellzeichenwelt.Koerper(("kuerzel", "ap"), ("name", "Alt Person"), ("art", "agent")))).Status, Is.EqualTo(201));
        await fall.SetzeAsync("UPDATE dbo.Person SET Name = @b WHERE Kuerzel = N'ap';", ("@b", "\u3164"));

        var wechsel = await fall.SendeAsync(fall.Superadmin, "PUT", KuerzelApi.Wechselweg("ap"), KuerzelApi.Bestaetigt("aq"));

        Assert.That(wechsel.Status, Is.EqualTo(200), wechsel.Inhalt);
        Assert.That(await fall.SkalarAsync("SELECT Name FROM dbo.Person WHERE Kuerzel = N'aq';"), Is.EqualTo("\u3164"));
        await fall.SetzeAsync("UPDATE dbo.Person SET Name = @b WHERE Kuerzel = N'jb';", ("@b", "\u3164"));
        var recht = await fall.SendeAsync(fall.Superadmin, "PUT", RechteApi.Einzelweg("entwicklung", "jb"), RechteApi.Stufe("eingeladen"));
        Assert.That(recht.Status, Is.EqualTo(200).Or.EqualTo(201), recht.Inhalt);
        Assert.That(await fall.SkalarAsync("SELECT Name FROM dbo.Person WHERE Kuerzel = N'jb';"), Is.EqualTo("\u3164"));
    }

    // G6: wer den Titel selbst ändert, bekommt die Prüfung: Altwert zurückgeschickt → gekürzt als Änderung; nur Füllzeichen → 400.
    [Test]
    public async Task G6_Wenn_der_Altwert_Titel_mit_Rand_zurueckgeschickt_wird_dann_wird_er_gekuerzt_gespeichert_und_nur_Fuellzeichen_geben_400_ohne_Aenderung()
    {
        await using var fall = await GegebenAltwerteAsync();
        var mi = await fall.MiAsync();
        var aufgabe = await fall.AufgabeEinsAsync();
        await fall.SetzeAsync("UPDATE dbo.Aufgabe SET Titel = @b WHERE Id = @id;", ("@b", "\u3164Login\u3164"), ("@id", aufgabe));
        var version = (long)(await fall.SkalarAsync("SELECT CAST(Version AS BIGINT) FROM dbo.Aufgabe WHERE Id = @id;", ("@id", aufgabe)))!;
        var historie = await fall.ZaehleAsync("SELECT COUNT(*) FROM dbo.AufgabeEreignis WHERE AufgabeId = @id;", ("@id", aufgabe));

        var nurFueller = await fall.SendeAsync(mi, "PATCH", Aufgabenweg + "/" + aufgabe, Fuellzeichenwelt.Koerper(("titel", "\u3164")));

        DannAbgewiesen(nurFueller, 400, "titel.ungueltig", "nur Füllzeichen");
        Assert.That(await fall.SkalarAsync("SELECT Titel FROM dbo.Aufgabe WHERE Id = @id;", ("@id", aufgabe)), Is.EqualTo("\u3164Login\u3164"), "Stand gleich");
        Assert.That(await fall.ZaehleAsync("SELECT COUNT(*) FROM dbo.AufgabeEreignis WHERE AufgabeId = @id;", ("@id", aufgabe)), Is.EqualTo(historie));

        var zurueck = await fall.SendeAsync(mi, "PATCH", Aufgabenweg + "/" + aufgabe, Fuellzeichenwelt.Koerper(("titel", "\u3164Login\u3164")));

        Assert.That((zurueck.Status, Text(zurueck, "titel")), Is.EqualTo((200, "Login")), zurueck.Inhalt);
        Assert.That(await fall.ZaehleAsync("SELECT CAST(Version AS BIGINT) FROM dbo.Aufgabe WHERE Id = @id;", ("@id", aufgabe)), Is.EqualTo(version + 1), "Version +1");
        Assert.That(await fall.ZaehleAsync("SELECT COUNT(*) FROM dbo.AufgabeEreignis WHERE AufgabeId = @id;", ("@id", aufgabe)), Is.EqualTo(historie + 1), "eine Historienzeile");
    }

    // G7: ganze Altliste der Labels zurückgeschickt → gekürzt und zusammengefasst; nur Füllzeichen → 400 und Labels unverändert.
    [Test]
    public async Task G7_Wenn_die_Altliste_der_Labels_zurueckgeschickt_wird_dann_fasst_der_Schreibweg_zusammen_und_ein_Fuell_Label_gibt_400()
    {
        await using var fall = await GegebenAltwerteAsync();
        var mi = await fall.MiAsync();
        var aufgabe = await fall.AufgabeEinsAsync();
        Assert.That((await fall.SendeAsync(mi, "PATCH", Aufgabenweg + "/" + aufgabe, Fuellzeichenwelt.Koerper(("labels", new[] { "ui", "ux" })))).Status, Is.EqualTo(200));
        await fall.SetzeAsync("UPDATE dbo.AufgabeLabel SET Label = Label + NCHAR(0x3164), Faltschluessel = Faltschluessel + NCHAR(0x3164) WHERE AufgabeId = @id AND Label = N'ux';", ("@id", aufgabe));

        var nurFueller = await fall.SendeAsync(mi, "PATCH", Aufgabenweg + "/" + aufgabe, Fuellzeichenwelt.Koerper(("labels", new[] { "\u115F" })));
        var altliste = await fall.SendeAsync(mi, "PATCH", Aufgabenweg + "/" + aufgabe, Fuellzeichenwelt.Koerper(("labels", new[] { "ui", "ui\u3164", "ux\u3164" })));

        DannAbgewiesen(nurFueller, 400, "labels.ungueltig", "nur Füllzeichen");
        Assert.That(altliste.Status, Is.EqualTo(200), altliste.Inhalt);
        using var dokument = JsonDocument.Parse(altliste.Inhalt);
        Assert.That(dokument.RootElement.GetProperty("labels").EnumerateArray().Select(eintrag => eintrag.GetString()), Is.EqualTo(new[] { "ui", "ux" }));
    }

    // G8 (Sollte, hingenommen): „Gamma“ neben dem Altwert „Gamma“+Füllzeichen entsteht; der Altwert wird nicht migriert.
    [Test]
    public async Task G8_Wenn_Gamma_neben_dem_Altwert_Gamma_mit_Fuellzeichen_angelegt_wird_dann_201_und_der_Altwert_bleibt_unveraendert()
    {
        await using var fall = await GegebenAltwerteAsync();
        await fall.SetzeAsync(KlasseSetzen, ("@b", "Gamma\u3164"), ("@s", "leer"));

        var neu = await fall.SendeAsync(fall.Superadmin, "POST", Klassenweg, Fuellzeichenwelt.Koerper(("schluessel", "gamma"), ("bezeichnung", "Gamma"), ("farbe", "amber")));

        Assert.That(neu.Status, Is.EqualTo(201), neu.Inhalt);
        Assert.That(await fall.ZaehleAsync("SELECT COUNT(*) FROM dbo.Klassenvorgabe WHERE Bezeichnung = N'Gamma' + NCHAR(0x3164);"), Is.EqualTo(1));
    }
}
