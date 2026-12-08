using System.Collections.Immutable;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Api;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Testsprache.Api.Fuellzeichenwelt;

namespace KanbanE.AcceptanceTests.Testfaelle.Api;

// R00081 K2, K3, K5, K6, K8 (B0800), Angriffsmatrix F0020 E, F, H: Füllzeichen in jedem einzeiligen Feld über die echte Instanz mit rohem Körper.
// Beispielzeichen stehen nur als Escape.
[TestFixture]
[Category("Akzeptanz")]
public sealed class FuellzeichenFelderTests
{
    private static readonly ImmutableArray<string> NurFuellzeichen = ["\u3164", "\u2800", "\uFFA0", "\u115F\u1160", "\u1160", "\u3164\u3164"];

    private static readonly ImmutableArray<string> KeyWege =
        ["E1 Person", "E4 Boardtitel", "E5 Aufgabentitel neu", "E5 Aufgabentitel ändern", "E6 Label"];

    private sealed record Weg(string Name, string Akteur, string Methode, Func<Guid, string> Pfad, Func<string, string> Koerper, string Code);

    private static Weg[] Wege() =>
    [
        new("E1 Person", "SA", "POST", _ => Personenweg, w => Fuellzeichenwelt.Koerper(("kuerzel", "pz"), ("name", w), ("art", "agent")), "name.ungueltig"),
        new("E1 Person", "N1", "POST", _ => Personenweg, w => Fuellzeichenwelt.Koerper(("kuerzel", "pz"), ("name", w), ("art", "agent")), "name.ungueltig"),
        new("E2 Benutzer", "SA", "POST", _ => Benutzerweg,
            w => Fuellzeichenwelt.Koerper(("anmeldename", "bz"), ("kuerzel", "bz"), ("name", w), ("passwort", "probe-passwort-42")), "name.ungueltig"),
        new("E3 Key", "SA", "POST", _ => Keysweg, w => Fuellzeichenwelt.Koerper(("name", w)), "name.ungueltig"),
        new("E3 Key", "N1", "POST", _ => Keysweg, w => Fuellzeichenwelt.Koerper(("name", w)), "name.ungueltig"),
        new("E4 Boardtitel", "SA", "POST", _ => Boardsweg, w => Fuellzeichenwelt.Koerper(("titel", w)), "board.titel-ungueltig"),
        new("E4 Boardtitel", "N1", "POST", _ => Boardsweg, w => Fuellzeichenwelt.Koerper(("titel", w)), "board.titel-ungueltig"),
        new("E5 Aufgabentitel neu", "N1", "POST", _ => Aufgabenweg, w => Fuellzeichenwelt.Koerper(("titel", w), ("board", "entwicklung")), "titel.ungueltig"),
        new("E5 Aufgabentitel ändern", "N1", "PATCH", id => Aufgabenweg + "/" + id, w => Fuellzeichenwelt.Koerper(("titel", w)), "titel.ungueltig"),
        new("E6 Label", "N1", "PATCH", id => Aufgabenweg + "/" + id, w => Fuellzeichenwelt.Koerper(("labels", new[] { w })), "labels.ungueltig"),
        new("E7 Klasse neu", "SA", "POST", _ => Klassenweg, w => Fuellzeichenwelt.Koerper(("schluessel", "pz"), ("bezeichnung", w), ("farbe", "amber")), "klasse.bezeichnung-ungueltig"),
        new("E7 Klasse ändern", "SA", "PUT", _ => Klassenweg + "/probe", w => Fuellzeichenwelt.Koerper(("bezeichnung", w), ("farbe", "blue")), "klasse.bezeichnung-ungueltig"),
        new("E8 Signal neu", "SA", "POST", _ => Signaleweg, w => Fuellzeichenwelt.Koerper(("schluessel", "pz"), ("bezeichnung", w), ("farbe", "amber")), "signal.bezeichnung-ungueltig"),
        new("E8 Signal ändern", "SA", "PUT", _ => Signaleweg + "/probe", w => Fuellzeichenwelt.Koerper(("bezeichnung", w), ("farbe", "blue")), "signal.bezeichnung-ungueltig"),
        new("E9 Anwendung neu", "SA", "POST", _ => Anwendungenweg, w => Fuellzeichenwelt.Koerper(("kuerzel", "pz"), ("name", w)), "anwendung.name-ungueltig"),
        new("E9 Anwendung ändern", "SA", "PUT", _ => Anwendungenweg + "/probe", w => Fuellzeichenwelt.Koerper(("name", w)), "anwendung.name-ungueltig")
    ];

    private static async Task<Fuellzeichenwelt> GegebenMitProbeeintraegenAsync(string bezeichnung = "Probe")
    {
        var fall = await GegebenAsync();
        try
        {
            Assert.That((await fall.SendeAsync(fall.Superadmin, "POST", Klassenweg, Fuellzeichenwelt.Koerper(("schluessel", "probe"), ("bezeichnung", bezeichnung), ("farbe", "amber")))).Status, Is.EqualTo(201));
            Assert.That((await fall.SendeAsync(fall.Superadmin, "POST", Signaleweg, Fuellzeichenwelt.Koerper(("schluessel", "probe"), ("bezeichnung", bezeichnung), ("farbe", "amber")))).Status, Is.EqualTo(201));
            Assert.That((await fall.SendeAsync(fall.Superadmin, "POST", Anwendungenweg, Fuellzeichenwelt.Koerper(("kuerzel", "probe"), ("name", bezeichnung)))).Status, Is.EqualTo(201));
            return fall;
        }
        catch
        {
            await fall.DisposeAsync();
            throw;
        }
    }

    private static async Task<long> ZaehleAllesAsync(Fuellzeichenwelt fall) =>
        await fall.ZaehleAsync("""
            SELECT (SELECT COUNT(*) FROM dbo.Person) + (SELECT COUNT(*) FROM dbo.Benutzer) + (SELECT COUNT(*) FROM dbo.ApiKey)
                 + (SELECT COUNT(*) FROM dbo.Board) + (SELECT COUNT(*) FROM dbo.Aufgabe) + (SELECT COUNT(*) FROM dbo.AufgabeLabel)
                 + (SELECT COUNT(*) FROM dbo.Klassenvorgabe) + (SELECT COUNT(*) FROM dbo.Signaleinrichtung) + (SELECT COUNT(*) FROM dbo.Anwendung);
            """);

    // E1–E9 (K2, K3): je Weg und Feld nur Füllzeichen → 400 mit dem Code des Felds, Körper nur {"fehler":"<code>"} (H3), nichts entsteht, nichts ändert sich.
    [Test]
    public async Task E_Wenn_in_ein_einzeiliges_Feld_nur_Fuellzeichen_gesendet_werden_dann_400_mit_dem_Code_des_Felds_und_nichts_aendert_sich()
    {
        await using var fall = await GegebenMitProbeeintraegenAsync();
        var mi = await fall.MiAsync();
        var aufgabe = await fall.AufgabeEinsAsync();
        var vorher = (Sichten: await fall.AllesSichtbareAsync(), Zahl: await ZaehleAllesAsync(fall), Aufgabe: await fall.SichtAsync(mi, Aufgabenweg + "/" + aufgabe));
        var falsch = new List<string>();

        foreach (var weg in Wege())
        {
            var cookie = weg.Akteur == "SA" ? fall.Superadmin : mi;
            foreach (var wert in NurFuellzeichen)
            {
                var antwort = await fall.SendeAsync(cookie, weg.Methode, weg.Pfad(aufgabe), weg.Koerper(wert));
                var erwartet = $$"""{"fehler":"{{weg.Code}}"}""";
                if (antwort.Status != 400 || antwort.Inhalt != erwartet)
                {
                    falsch.Add($"{weg.Name} {weg.Akteur} {Escape(wert)}: {antwort.Status} {antwort.Inhalt}");
                }
            }
        }

        Assert.That(falsch, Is.Empty);
        Assert.That(await fall.AllesSichtbareAsync(), Is.EqualTo(vorher.Sichten), "alle Lesesichten bleiben");
        Assert.That(await ZaehleAllesAsync(fall), Is.EqualTo(vorher.Zahl), "gleich viele Personen, Benutzer, Keys, Boards, Aufgaben, Labels, Klassen, Signale, Anwendungen");
        Assert.That(await fall.SichtAsync(mi, Aufgabenweg + "/" + aufgabe), Is.EqualTo(vorher.Aufgabe), "entwicklung#1 heißt weiter „Login reparieren“, Version gleich");
        Assert.That(fall.Instanz.Konsolenprotokoll().Count(zeile => zeile.Ereignis == "anfrage.fehlgeschlagen"), Is.Zero, "kein 5xx");
    }

    public static IEnumerable<TestCaseData> Kontrollwege() =>
        Wege().Select((weg, index) => new TestCaseData(index).SetName($"E_Kontrolle_{weg.Name.Replace(' ', '_')}_{weg.Akteur}"));

    // E1–E9 Kontrollpaar (K2): derselbe Akteur, derselbe Weg, aber der gültige Wert „Probe“ in frischen Testdaten → 2xx und der Wert steht gespeichert,
    // aus einer eigenen Lesesicht gelesen. Ohne das Paar bewiese die Abweisung oben nur, dass der Weg immer abweist.
    [TestCaseSource(nameof(Kontrollwege))]
    public async Task E_Kontrolle_Wenn_der_gleiche_Akteur_am_gleichen_Weg_den_gueltigen_Wert_Probe_sendet_dann_2xx_und_der_Wert_steht_gespeichert(int index)
    {
        var weg = Wege()[index];
        await using var fall = await GegebenMitProbeeintraegenAsync("Vorher");
        var cookie = weg.Akteur == "SA" ? fall.Superadmin : await fall.MiAsync();
        var aufgabe = await fall.AufgabeEinsAsync();

        var antwort = await fall.SendeAsync(cookie, weg.Methode, weg.Pfad(aufgabe), weg.Koerper("Probe"));

        Assert.That(antwort.Status, Is.EqualTo(weg.Methode == "POST" ? 201 : 200), $"{weg.Name} {weg.Akteur}: {antwort.Inhalt}");
        var gespeichert = await LiesGespeichertAsync(fall, weg, cookie, antwort, aufgabe);
        Assert.That(gespeichert, Does.Contain("Probe"), $"{weg.Name} {weg.Akteur}: gespeichert ist {string.Join("|", gespeichert)}");
        if (weg.Methode != "POST")
        {
            Assert.That(gespeichert, Does.Not.Contain("Vorher").And.Not.Contain("Login reparieren"), $"{weg.Name} {weg.Akteur}: der Altwert ist ersetzt");
        }
    }

    // Die Lesesicht je Weg, getrennt von der Schreibantwort: Liste oder Einzelsicht des Eintrags, der vom Weg betroffen ist.
    private static Task<string[]> LiesGespeichertAsync(Fuellzeichenwelt fall, Weg weg, string cookie, Apiantwort antwort, Guid aufgabe) => weg.Name switch
    {
        "E1 Person" => fall.WerteAsync(cookie, Personenweg + "?q=pz", "name"),
        "E2 Benutzer" => fall.WerteAsync(fall.Superadmin, Benutzerweg, "name"),
        "E3 Key" => fall.WerteAsync(cookie, Keysweg, "name"),
        "E4 Boardtitel" => fall.WerteAsync(cookie, Boardsweg + "/" + Text(antwort, "slug"), "titel"),
        "E5 Aufgabentitel neu" => fall.WurzelwertAsync(cookie, Aufgabenweg + "/" + Text(antwort, "id"), "titel"),
        "E5 Aufgabentitel ändern" => fall.WurzelwertAsync(cookie, Aufgabenweg + "/" + aufgabe, "titel"),
        "E6 Label" => LiesLabelsAsync(fall, cookie, aufgabe),
        "E7 Klasse neu" or "E7 Klasse ändern" => fall.WerteAsync(cookie, Klassenweg, "bezeichnung"),
        "E8 Signal neu" or "E8 Signal ändern" => fall.WerteAsync(cookie, Signaleweg, "bezeichnung"),
        "E9 Anwendung neu" or "E9 Anwendung ändern" => fall.WerteAsync(cookie, Anwendungenweg, "name"),
        _ => throw new InvalidOperationException($"Weg ohne Lesesicht: {weg.Name}")
    };

    private static async Task<string[]> LiesLabelsAsync(Fuellzeichenwelt fall, string cookie, Guid aufgabe) =>
        (await fall.LeseAsync(cookie, Aufgabenweg + "/" + aufgabe)).GetProperty("labels").EnumerateArray().Select(eintrag => eintrag.GetString()!).ToArray();

    // E10 (K3, PO Zeile 168): „repository“ ist ein Verweis ohne Anzeige und die benannte Ausnahme: Füllzeichen bleiben stehen, nichts wird gekürzt.
    [Test]
    public async Task E10_Wenn_ein_Repository_nur_Fuellzeichen_traegt_dann_wird_es_wie_gesendet_gespeichert_und_Steuerzeichen_bleiben_abgewiesen()
    {
        await using var fall = await GegebenMitProbeeintraegenAsync();
        var gelesen = new List<string>();

        foreach (var wert in new[] { "\u3164", "\u2800", "\uFFA0", "\u115F\u1160", "x\u3164" })
        {
            var gesetzt = await fall.SendeAsync(fall.Superadmin, "PUT", Anwendungenweg + "/probe", Fuellzeichenwelt.Koerper(("name", "Probe"), ("repository", wert)));
            Assert.That(gesetzt.Status, Is.EqualTo(200), $"{Escape(wert)}: {gesetzt.Inhalt}");
            gelesen.Add(Text(gesetzt, "repository"));
        }

        Assert.That(gelesen, Is.EqualTo(new[] { "\u3164", "\u2800", "\uFFA0", "\u115F\u1160", "x\u3164" }));
        var neu = await fall.SendeAsync(fall.Superadmin, "POST", Anwendungenweg, Fuellzeichenwelt.Koerper(("kuerzel", "nr"), ("name", "Neu"), ("repository", "\u3164")));
        Assert.That((neu.Status, Text(neu, "repository")), Is.EqualTo((201, "\u3164")));
        DannAbgewiesen(await fall.SendeAsync(fall.Superadmin, "PUT", Anwendungenweg + "/probe", Fuellzeichenwelt.Koerper(("name", "Probe"), ("repository", "git@x:\u202Ey"))),
            400, "anwendung.repository-ungueltig", "Steuerzeichen im Repository");
    }

    // K5: Rand wird gekürzt gelesen (5 Codepunkte, 16, ein Label).
    [Test]
    public async Task K5_Wenn_Person_Titel_und_Labels_Fuellzeichen_am_Rand_tragen_dann_werden_sie_gekuerzt_gelesen()
    {
        await using var fall = await GegebenAsync();
        var mi = await fall.MiAsync();
        var aufgabe = await fall.AufgabeEinsAsync();

        var person = await fall.SendeAsync(fall.Superadmin, "POST", Personenweg, Fuellzeichenwelt.Koerper(("kuerzel", "pa"), ("name", "Alpha\u2800"), ("art", "agent")));
        var personMi = await fall.SendeAsync(mi, "POST", Personenweg, Fuellzeichenwelt.Koerper(("kuerzel", "pb"), ("name", "\u3164Beta\u115F"), ("art", "agent")));
        var titel = await fall.SendeAsync(mi, "POST", Aufgabenweg, Fuellzeichenwelt.Koerper(("titel", " \u3164Login reparieren\u3164 "), ("board", "entwicklung")));
        var geaendert = await fall.SendeAsync(mi, "PATCH", Aufgabenweg + "/" + aufgabe, Fuellzeichenwelt.Koerper(("titel", " \u3164Login reparieren\u3164 ")));
        var labels = await fall.SendeAsync(mi, "PATCH", Aufgabenweg + "/" + aufgabe, Fuellzeichenwelt.Koerper(("labels", new[] { "ui", "ui\u3164" })));

        Assert.That((person.Status, Text(person, "name")), Is.EqualTo((201, "Alpha")));
        Assert.That((personMi.Status, Text(personMi, "name")), Is.EqualTo((201, "Beta")));
        Assert.That((titel.Status, Text(titel, "titel")), Is.EqualTo((201, "Login reparieren")));
        Assert.That(Text(titel, "titel"), Has.Length.EqualTo(16));
        Assert.That((geaendert.Status, Text(geaendert, "titel")), Is.EqualTo((200, "Login reparieren")));
        Assert.That(labels.Status, Is.EqualTo(200), labels.Inhalt);
        using var dokument = JsonDocument.Parse(labels.Inhalt);
        Assert.That(dokument.RootElement.GetProperty("labels").EnumerateArray().Select(eintrag => eintrag.GetString()), Is.EqualTo(new[] { "ui" }));

        // Rücklesen aus eigener Lesesicht: die Schreibantwort allein bewiese nicht, was gespeichert ist.
        Assert.That(await fall.WerteAsync(fall.Superadmin, Personenweg + "?q=pa", "name"), Is.EqualTo(new[] { "Alpha" }), "Person Alpha gespeichert");
        Assert.That(await fall.WerteAsync(mi, Personenweg + "?q=pb", "name"), Is.EqualTo(new[] { "Beta" }), "Person Beta gespeichert");
        Assert.That(await fall.WurzelwertAsync(mi, Aufgabenweg + "/" + Text(titel, "id"), "titel"), Is.EqualTo(new[] { "Login reparieren" }), "neu angelegter Titel gespeichert");
        Assert.That(await fall.WurzelwertAsync(mi, Aufgabenweg + "/" + aufgabe, "titel"), Is.EqualTo(new[] { "Login reparieren" }), "geänderter Titel gespeichert");
        Assert.That(await LiesLabelsAsync(fall, mi, aufgabe), Is.EqualTo(new[] { "ui" }), "genau ein Label „ui“ gespeichert");
    }

    // K6 und Kontrollpaar: die Mitte bleibt, sichtbare Zeichen anderer Schriften gehen durch.
    [Test]
    public async Task K6_Wenn_ein_Fuellzeichen_in_der_Mitte_steht_dann_bleibt_der_Wert_unveraendert_und_die_Klasse_Alpha_besteht_daneben()
    {
        await using var fall = await GegebenAsync();
        var mi = await fall.MiAsync();
        var alpha = await fall.SendeAsync(fall.Superadmin, "POST", Klassenweg, Fuellzeichenwelt.Koerper(("schluessel", "alpha"), ("bezeichnung", "Alpha"), ("farbe", "amber")));
        var mitte = await fall.SendeAsync(fall.Superadmin, "POST", Klassenweg, Fuellzeichenwelt.Koerper(("schluessel", "mitte"), ("bezeichnung", "Al\u3164pha"), ("farbe", "amber")));
        var blinden = await fall.SendeAsync(mi, "POST", Aufgabenweg, Fuellzeichenwelt.Koerper(("titel", "\u2801\u2800\u2803 Blindenschrift"), ("board", "entwicklung")));
        var koreanisch = await fall.SendeAsync(fall.Superadmin, "POST", Klassenweg, Fuellzeichenwelt.Koerper(("schluessel", "ko"), ("bezeichnung", "\uAC00\uB098"), ("farbe", "amber")));
        var braille = await fall.SendeAsync(fall.Superadmin, "POST", Klassenweg, Fuellzeichenwelt.Koerper(("schluessel", "br"), ("bezeichnung", "\u2801\u2803"), ("farbe", "amber")));
        var kontrolle = await fall.SendeAsync(mi, "POST", Aufgabenweg, Fuellzeichenwelt.Koerper(("titel", "Login reparieren"), ("board", "entwicklung")));

        Assert.That((alpha.Status, mitte.Status, blinden.Status, koreanisch.Status, braille.Status, kontrolle.Status), Is.EqualTo((201, 201, 201, 201, 201, 201)));
        Assert.That(Text(mitte, "bezeichnung"), Is.EqualTo("Al\u3164pha"));
        Assert.That(Text(blinden, "titel"), Is.EqualTo("\u2801\u2800\u2803 Blindenschrift"));
        Assert.That((Text(koreanisch, "bezeichnung"), Text(braille, "bezeichnung")), Is.EqualTo(("\uAC00\uB098", "\u2801\u2803")));
        var klassen = KlassenApi.LiesZeilen(await fall.SendeAsync(fall.Superadmin, "GET", Klassenweg)).Select(zeile => zeile.Bezeichnung).ToArray();
        Assert.That(klassen, Does.Contain("Alpha").And.Contain("Al\u3164pha"), "beide Klassen stehen in der Lesesicht");
        Assert.That(await fall.WurzelwertAsync(mi, Aufgabenweg + "/" + Text(blinden, "id"), "titel"), Is.EqualTo(new[] { "\u2801\u2800\u2803 Blindenschrift" }), "Titel mit Braille-Leerzeichen in der Mitte gespeichert");
        Assert.That(await fall.ZaehleAsync("SELECT COUNT(*) FROM dbo.Klassenvorgabe WHERE Bezeichnung IN (N'Alpha', N'Al' + NCHAR(0x3164) + N'pha');"), Is.EqualTo(2));
    }

    // K8 über die API: ein Kombinationszeichen ohne Träger macht den Wert ungültig, statt einen zweiten Eintrag zu erzeugen.
    [TestCase("Zeta\u3164\u034F")]
    [TestCase("\u034F\u3164Zeta")]
    [TestCase("Zeta\u3164\uFE0F")]
    [TestCase("\u17B4\u3164Zeta")]
    [TestCase("Zeta\u034F\u034F")]
    [TestCase("Zeta \u034F")]
    public async Task K8_Wenn_ein_Kombinationszeichen_ohne_Traeger_gesendet_wird_dann_400_und_die_Zahl_der_Klassen_bleibt(string bezeichnung)
    {
        await using var fall = await GegebenAsync();
        Assert.That((await fall.SendeAsync(fall.Superadmin, "POST", Klassenweg, Fuellzeichenwelt.Koerper(("schluessel", "zeta"), ("bezeichnung", "Zeta"), ("farbe", "amber")))).Status, Is.EqualTo(201));
        var vorher = await fall.SichtAsync(fall.Superadmin, Klassenweg);

        var antwort = await fall.SendeAsync(fall.Superadmin, "POST", Klassenweg, Fuellzeichenwelt.Koerper(("schluessel", "z2"), ("bezeichnung", bezeichnung), ("farbe", "amber")));

        DannAbgewiesen(antwort, 400, "klasse.bezeichnung-ungueltig", Escape(bezeichnung));
        Assert.That(await fall.SichtAsync(fall.Superadmin, Klassenweg), Is.EqualTo(vorher));
    }

    // C2/C4 über die API: ein Zeichen der Liste hinter einem tragenden Zeichen bleibt (bewusst außerhalb).
    [Test]
    public async Task K8_Wenn_ein_Kombinationszeichen_hinter_einem_tragenden_Zeichen_steht_dann_wird_der_Wert_angenommen()
    {
        await using var fall = await GegebenAsync();
        var herz = await fall.SendeAsync(fall.Superadmin, "POST", Klassenweg, Fuellzeichenwelt.Koerper(("schluessel", "herz"), ("bezeichnung", "\u2764\uFE0F"), ("farbe", "amber")));
        var mongolisch = await fall.SendeAsync(fall.Superadmin, "POST", Klassenweg, Fuellzeichenwelt.Koerper(("schluessel", "mon"), ("bezeichnung", "\u1820\u180B"), ("farbe", "amber")));
        var hinter = await fall.SendeAsync(fall.Superadmin, "POST", Klassenweg, Fuellzeichenwelt.Koerper(("schluessel", "hin"), ("bezeichnung", "Alpha\u034F"), ("farbe", "amber")));
        var akzent = await fall.SendeAsync(fall.Superadmin, "POST", Klassenweg, Fuellzeichenwelt.Koerper(("schluessel", "akz"), ("bezeichnung", "Alpha\u3164\u0301"), ("farbe", "amber")));

        Assert.That((herz.Status, mongolisch.Status, hinter.Status, akzent.Status), Is.EqualTo((201, 201, 201, 201)));
        Assert.That((Text(herz, "bezeichnung"), Text(mongolisch, "bezeichnung"), Text(hinter, "bezeichnung"), Text(akzent, "bezeichnung")),
            Is.EqualTo(("\u2764\uFE0F", "\u1820\u180B", "Alpha\u034F", "Alpha\u3164\u0301")));
    }

    // F1–F6: Eingänge, Rechte, Reihenfolge — Recht vor Regel, kein Urteil über den Wert an Unberechtigte, kein Orakel über Board und Wert.
    [Test]
    public async Task F1_Wenn_mi_ohne_Recht_Klasse_Signal_Anwendung_oder_Benutzer_mit_Fuellzeichen_sendet_dann_403_recht_fehlt()
    {
        await using var fall = await GegebenAsync();
        var mi = await fall.MiAsync();
        var vorher = await ZaehleAllesAsync(fall);

        DannAbgewiesen(await fall.SendeAsync(mi, "POST", Klassenweg, Fuellzeichenwelt.Koerper(("schluessel", "pz"), ("bezeichnung", "\u3164"), ("farbe", "amber"))), 403, "recht.fehlt", "Klasse");
        DannAbgewiesen(await fall.SendeAsync(mi, "POST", Signaleweg, Fuellzeichenwelt.Koerper(("schluessel", "pz"), ("bezeichnung", "\u3164"), ("farbe", "amber"))), 403, "recht.fehlt", "Signal");
        DannAbgewiesen(await fall.SendeAsync(mi, "POST", Anwendungenweg, Fuellzeichenwelt.Koerper(("kuerzel", "pz"), ("name", "\u3164"))), 403, "recht.fehlt", "Anwendung");
        DannAbgewiesen(await fall.SendeAsync(mi, "POST", Benutzerweg, Fuellzeichenwelt.Koerper(("anmeldename", "bz"), ("kuerzel", "bz"), ("name", "\u3164"), ("passwort", "probe-passwort-42"))), 403, "recht.fehlt", "Benutzer");
        Assert.That(await ZaehleAllesAsync(fall), Is.EqualTo(vorher));
    }

    [Test]
    public async Task F2_Wenn_ohne_Sitzung_Klasse_oder_Aufgabe_mit_Fuellzeichen_gesendet_wird_dann_401_anmeldung_erforderlich()
    {
        await using var fall = await GegebenAsync();

        DannAbgewiesen(await fall.SendeAsync(null, "POST", Klassenweg, Fuellzeichenwelt.Koerper(("schluessel", "pz"), ("bezeichnung", "\u3164"), ("farbe", "amber"))), 401, "anmeldung.erforderlich", "Klasse");
        DannAbgewiesen(await fall.SendeAsync(null, "POST", Aufgabenweg, Fuellzeichenwelt.Koerper(("titel", "\u3164"), ("board", "entwicklung"))), 401, "anmeldung.erforderlich", "Aufgabe");
    }

    [Test]
    public async Task F3_Wenn_mi_fuer_ein_fremdes_oder_fehlendes_Board_einen_Fuelltitel_sendet_dann_ist_die_404_Antwort_byte_gleich_zu_der_mit_gueltigem_Titel()
    {
        await using var fall = await GegebenAsync();
        var mi = await fall.MiAsync();
        Assert.That((await fall.SendeAsync(fall.Superadmin, "POST", Boardsweg, Fuellzeichenwelt.Koerper(("titel", "Fremd")))).Status, Is.EqualTo(201));

        var antworten = new List<Apiantwort>
        {
            await fall.SendeAsync(mi, "POST", Aufgabenweg, Fuellzeichenwelt.Koerper(("titel", "\u3164"), ("board", "fremd"))),
            await fall.SendeAsync(mi, "POST", Aufgabenweg, Fuellzeichenwelt.Koerper(("titel", "\u3164"), ("board", "gibt-es-nicht"))),
            await fall.SendeAsync(mi, "POST", Aufgabenweg, Fuellzeichenwelt.Koerper(("titel", "Gueltig"), ("board", "fremd"))),
            await fall.SendeAsync(mi, "POST", Aufgabenweg, Fuellzeichenwelt.Koerper(("titel", "\u2800Gueltig"), ("board", "gibt-es-nicht")))
        };

        Assert.That(antworten.Select(antwort => (antwort.Status, antwort.Inhalt)), Is.All.EqualTo((404, """{"fehler":"board.nicht-gefunden"}""")));
    }

    [Test]
    public async Task F4_Wenn_mi_unter_Passwortpflicht_Fuellzeichen_sendet_dann_403_passwort_wechsel_erforderlich_vor_jeder_Zeichenpruefung()
    {
        await using var fall = await GegebenAsync();
        var mi = await fall.MiAsync();
        await Passwortpflichtsetzer.SetzeBeiBestehenderSitzungAsync(fall.Verbindung, "mi");
        var vorher = await ZaehleAllesAsync(fall);

        foreach (var weg in Wege().Where(weg => weg.Akteur == "N1"))
        {
            var antwort = await fall.SendeAsync(mi, weg.Methode, weg.Pfad(await fall.AufgabeEinsAsync()), weg.Koerper("\u3164"));
            DannAbgewiesen(antwort, 403, "passwort.wechsel-erforderlich", weg.Name);
        }

        Assert.That(await ZaehleAllesAsync(fall), Is.EqualTo(vorher));
    }

    [Test]
    public async Task F5_Wenn_ein_Key_an_einem_Schreibweg_mit_einzeiligem_Feld_Fuellzeichen_sendet_dann_gilt_der_Code_des_Felds_an_Key_Wegen_und_403_an_Sitzungswegen()
    {
        await using var fall = await GegebenMitProbeeintraegenAsync();
        var aufgabe = await fall.AufgabeEinsAsync();
        var vorher = await ZaehleAllesAsync(fall);
        var keyAntwort = await fall.SendeAsync(fall.Superadmin, "POST", Keysweg, Fuellzeichenwelt.Koerper(("name", "matrixprobe")));
        var bearer = "Bearer " + Text(keyAntwort, "schluessel");
        var vorKey = await ZaehleAllesAsync(fall);

        foreach (var weg in Wege())
        {
            var antwort = await fall.SendeAsync(null, weg.Methode, weg.Pfad(aufgabe), weg.Koerper("\u3164"), bearer);
            if (KeyWege.Contains(weg.Name))
            {
                // I0031: Person, Board und Aufgabe nehmen den Key an; die Füllzeichen weist die Feldregel ab wie mit der Sitzung.
                DannAbgewiesen(antwort, 400, weg.Code, $"{weg.Name} mit Key");
                continue;
            }

            DannAbgewiesen(antwort, 403, "anmeldung.sitzung-erforderlich", $"{weg.Name} mit Key");
        }

        Assert.That(vorKey, Is.EqualTo(vorher + 1), "nur der Key selbst kam dazu");
        Assert.That(await ZaehleAllesAsync(fall), Is.EqualTo(vorKey));
    }

    [Test]
    public async Task F6_Wenn_mi_Person_Key_und_Board_mit_Fuellzeichen_anlegt_dann_gelten_Trim_Eindeutigkeit_und_Feldcode()
    {
        await using var fall = await GegebenAsync();
        var mi = await fall.MiAsync();

        var person = await fall.SendeAsync(mi, "POST", Personenweg, Fuellzeichenwelt.Koerper(("kuerzel", "pa"), ("name", "Alpha\u2800"), ("art", "agent")));
        var erster = await fall.SendeAsync(mi, "POST", Keysweg, Fuellzeichenwelt.Koerper(("name", "Alpha")));
        var zweiter = await fall.SendeAsync(mi, "POST", Keysweg, Fuellzeichenwelt.Koerper(("name", "Alpha\u2800")));
        var board = await fall.SendeAsync(mi, "POST", Boardsweg, Fuellzeichenwelt.Koerper(("titel", "\u3164")));

        Assert.That((person.Status, Text(person, "name")), Is.EqualTo((201, "Alpha")));
        Assert.That(erster.Status, Is.EqualTo(201));
        DannAbgewiesen(zweiter, 409, "key.name-vergeben", "zweiter Key");
        DannAbgewiesen(board, 400, "board.titel-ungueltig", "Boardtitel");
    }

    // H1/H3: die Abweisung nennt Status und Grund, nie den Wert; ein Füllzeichen im Protokoll wäre unsichtbar.
    [Test]
    public async Task H1_Wenn_Fuellzeichen_abgewiesen_werden_dann_steht_im_Protokoll_Status_und_Grund_aber_nie_der_Wert()
    {
        await using var fall = await GegebenAsync();
        var mi = await fall.MiAsync();
        var aufgabe = await fall.AufgabeEinsAsync();
        Assert.That((await fall.SendeAsync(fall.Superadmin, "POST", Klassenweg, Fuellzeichenwelt.Koerper(("schluessel", "zk"), ("bezeichnung", "Zwiebelkuchen"), ("farbe", "amber")))).Status, Is.EqualTo(201));

        var titel = await fall.SendeAsync(mi, "PATCH", Aufgabenweg + "/" + aufgabe, Fuellzeichenwelt.Koerper(("titel", "\u3164"), ("beschreibung", "Zwiebelkuchen")));
        var doppelt = await fall.SendeAsync(fall.Superadmin, "POST", Klassenweg, Fuellzeichenwelt.Koerper(("schluessel", "zk2"), ("bezeichnung", "Zwiebelkuchen\u3164"), ("farbe", "amber")));
        var person = await fall.SendeAsync(mi, "POST", Personenweg, Fuellzeichenwelt.Koerper(("kuerzel", "pz"), ("name", "Zwiebelkuchen\u3164"), ("art", "agent")));

        DannAbgewiesen(titel, 400, "titel.ungueltig", "Titel");
        DannAbgewiesen(doppelt, 409, "klasse.bezeichnung-vergeben", "Klasse");
        Assert.That(person.Status, Is.EqualTo(201), "die erfolgreiche Person mit Rand wird gekürzt");
        Assert.That(await fall.Welt.ProtokollEnthaeltAsync(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Zahl("status") == 409
            && zeile.Text("grund") == "klasse.bezeichnung-vergeben"), Is.True, "Positivkontrolle: die Abweisung steht im Mitschnitt");
        var abweisungen = fall.Instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "anfrage.abgewiesen").Select(zeile => (zeile.Zahl("status"), zeile.Text("grund"))).ToArray();
        Assert.That(abweisungen, Does.Contain((400, "titel.ungueltig")).And.Contain((409, "klasse.bezeichnung-vergeben")));
        var alles = fall.Instanz.Konsolenausgabe().Concat(fall.Welt.Dateiprotokoll().Select(zeile => zeile.Roh)).ToArray();
        Assert.That(alles.Where(zeile => zeile.Contains("Zwiebelkuchen", StringComparison.Ordinal)), Is.Empty, "weder Wert noch Markenwort im Mitschnitt");
        Assert.That(alles.Where(zeile => zeile.Any(zeichen => FuellzeichenImText(zeichen))), Is.Empty, "kein Füllzeichen im Mitschnitt");
    }

    // H4: ein Durchlauf je Rand — sehr viele Füllzeichen werden über die ganze Tür gekürzt angenommen; die Körpergrenze (16 KiB) bleibt.
    [TestCase(1000)]
    [TestCase(4000)]
    public async Task H4_Wenn_der_Rand_aus_sehr_vielen_Fuellzeichen_besteht_dann_wird_der_Wert_gekuerzt_angenommen(int anzahl)
    {
        await using var fall = await GegebenAsync();
        var mi = await fall.MiAsync();
        var fueller = new string('\u3164', anzahl);

        var titelVorn = await fall.SendeAsync(mi, "POST", Aufgabenweg, $$"""{"titel":"{{fueller}}x","board":"entwicklung"}""");
        var titelHinten = await fall.SendeAsync(mi, "POST", Aufgabenweg, $$"""{"titel":"x{{fueller}}","board":"entwicklung"}""");
        var personVorn = await fall.SendeAsync(mi, "POST", Personenweg, $$"""{"kuerzel":"pv","name":"{{fueller}}x","art":"agent"}""");
        var personHinten = await fall.SendeAsync(mi, "POST", Personenweg, $$"""{"kuerzel":"ph","name":"x{{fueller}}","art":"agent"}""");
        var haelfte = new string('\u3164', anzahl / 2);
        var mitRest = await fall.SendeAsync(mi, "POST", Aufgabenweg, $$"""{"titel":"{{haelfte}}abc{{haelfte}}","board":"entwicklung"}""");

        Assert.That((titelVorn.Status, Text(titelVorn, "titel")), Is.EqualTo((201, "x")));
        Assert.That((titelHinten.Status, Text(titelHinten, "titel")), Is.EqualTo((201, "x")));
        Assert.That((personVorn.Status, Text(personVorn, "name")), Is.EqualTo((201, "x")));
        Assert.That((personHinten.Status, Text(personHinten, "name")), Is.EqualTo((201, "x")));
        Assert.That((mitRest.Status, Text(mitRest, "titel")), Is.EqualTo((201, "abc")), "nach dem Trim wird gezählt (Q6)");
    }

    private static bool FuellzeichenImText(char zeichen) => zeichen is '\u115F' or '\u1160' or '\u3164' or '\uFFA0' or '\u2800';

    private static string Escape(string text) => string.Concat(text.Select(zeichen => zeichen is >= ' ' and <= '~' ? zeichen.ToString() : $"\\u{(int)zeichen:X4}"));
}
