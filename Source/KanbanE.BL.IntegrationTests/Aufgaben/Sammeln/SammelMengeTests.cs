using System.Data.SqlTypes;
using System.Text;
using KanbanE.BL.Aufgaben.Sammeln;
using KanbanE.BL.IntegrationTests.Aufgaben.Aendern;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;
using static KanbanE.BL.IntegrationTests.Aufgaben.Sammeln.Sammelwelt;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Sammeln;

// R00144 (Angriffsmatrix I0036 D3, D5, D6, D8, D10, D11, F7, F9, G4, G8, H4, A10, M1, M9, M12, M13, M15): Form und Grenzen des Aufrufs am Interactor, Daten als Daten,
// Werte am Rand, Abbruch, Fehler im Schreiben und die Wettläufe gegen den Einzelweg.
[TestFixture]
public sealed class SammelMengeTests
{
    private const string AlleFelder = "\"labels\":[\"ui\",\"Team\"],\"beschreibung\":\"Text\",\"faellig\":\"2026-12-24\",\"klasse\":\"bug\"";

    [Test]
    public async Task D3_Wenn_das_Feld_zweimal_vorkommt_dann_ist_der_Aufruf_ungueltig_und_keine_der_beiden_Zaehlungen_gilt()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(1);
        using var zaehler = new Befehlszaehler(welt.Verbindung);
        var eins = $"[{EintragText(a[0], Titel("x"))}]";
        var zuViele = "[" + string.Join(',', Enumerable.Range(0, 5001).Select(_ => "{}")) + "]";
        var koerper = new[]
        {
            $"{{\"aenderungen\":{eins},\"aenderungen\":{zuViele}}}", $"{{\"aenderungen\":{zuViele},\"aenderungen\":{eins}}}",
            $"{{\"aenderungen\":{eins},\"Aenderungen\":{zuViele}}}", $"{{\"Aenderungen\":{zuViele},\"aenderungen\":{eins}}}"
        };

        foreach (var text in koerper)
        {
            var ergebnis = await welt.FuehreAusAsync(welt.Mi, text);
            Assert.That(ergebnis, Is.TypeOf<Sammelaenderungsergebnis.AnfrageUngueltig>(), text[..40]);
        }

        Assert.That(zaehler.Stand, Is.Zero, "die Grenze wird nie über ein anderes Feld umgangen und es wird nichts gelesen");
        Assert.That(await welt.TitelAsync(a[0]), Is.EqualTo("Auf0"));
    }

    // Jede Zeile ist ein Körper, den die Tür ablehnt: kein Absturz, nie gezählt, nie die Datenbank, nie Geändert.
    [TestCaseSource(nameof(TuerFaelle))]
    public async Task D5_Wenn_der_Koerper_die_Tuer_nicht_passiert_dann_400_ohne_Datenbank_und_ohne_Absturz(string name, byte[] koerper)
    {
        await using var welt = await AnlegenAsync();
        using var zaehler = new Befehlszaehler(welt.Verbindung);

        var ergebnis = await welt.Aendern().AusfuehrenAsync(welt.Mi, koerper);

        Assert.That(ergebnis, Is.TypeOf<Sammelaenderungsergebnis.AnfrageUngueltig>(), name);
        Assert.That(zaehler.Stand, Is.Zero, name);
    }

    [TestCaseSource(nameof(EintragsFaelle))]
    public async Task D5_Wenn_der_Eintrag_eine_Zahl_oder_ein_Zeichen_traegt_das_der_Einzelweg_nicht_annimmt_dann_400_mit_Index_und_nichts_geschrieben(string name, string felder, string code)
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(2);

        var ergebnis = await welt.FuehreAusAsync(welt.Mi, $"{{\"aenderungen\":[{EintragText(a[0], Titel("ok"))},{{\"aufgabe\":\"{a[1]}\",{felder}}}]}}");

        Assert.That(ergebnis, Is.EqualTo(new Sammelaenderungsergebnis.EintragUngueltig(1, code)), name);
        Assert.That(await welt.TitelAsync(a[0]), Is.EqualTo("Auf0"));
    }

    public static IEnumerable<TestCaseData> TuerFaelle()
    {
        const string gut = "{\"aenderungen\":[{\"aufgabe\":\"3f2a9c1e-0000-4000-8000-000000000001\",\"titel\":\"x\"}]}";
        var utf8 = Encoding.UTF8;
        yield return new TestCaseData("ungültiges UTF-8", Concat(utf8.GetBytes("{\"aenderungen\":[{\"aufgabe\":\"3f2a9c1e-0000-4000-8000-000000000001\",\"titel\":\""), [0xC3, 0x28], utf8.GetBytes("\"}]}")));
        yield return new TestCaseData("einzelnes Surrogat", utf8.GetBytes(gut.Replace("\"x\"", "\"\\ud800\"")));
        yield return new TestCaseData("Nullbyte roh", Concat(utf8.GetBytes(gut[..^6]), [0x00], utf8.GetBytes("\"}]}")));
        yield return new TestCaseData("BOM", Concat([0xEF, 0xBB, 0xBF], utf8.GetBytes(gut)));
        yield return new TestCaseData("Zeilenkommentar", utf8.GetBytes("{\"aenderungen\":[{}] // x\n}"));
        yield return new TestCaseData("Blockkommentar", utf8.GetBytes("{\"aenderungen\":[{}] /* x */}"));
        yield return new TestCaseData("abschließendes Komma im Array", utf8.GetBytes("{\"aenderungen\":[{},]}"));
        yield return new TestCaseData("abschließendes Komma im Objekt", utf8.GetBytes("{\"aenderungen\":[{}],}"));
        yield return new TestCaseData("NaN", utf8.GetBytes("{\"aenderungen\":[{\"aufgabe\":\"3f2a9c1e-0000-4000-8000-000000000001\",\"version\":NaN}]}"));
        yield return new TestCaseData("Tiefe 65", utf8.GetBytes("{\"aenderungen\":[{\"aufgabe\":\"3f2a9c1e-0000-4000-8000-000000000001\",\"labels\":" + new string('[', 64) + new string(']', 64) + "}]}"));
        yield return new TestCaseData("8 MiB eckige Klammern", utf8.GetBytes(new string('[', 8 * 1024 * 1024)));
        yield return new TestCaseData("8 MiB geöffnete Objekte", utf8.GetBytes("{\"aenderungen\":[" + string.Concat(Enumerable.Repeat("{\"a\":", 1_000_000))));
        yield return new TestCaseData("Wurzel mit weiterem Feld vor dem Array", utf8.GetBytes("{\"foo\":[1,2],\"aenderungen\":[{}]}"));
        yield return new TestCaseData("Wurzel mit Zeitpunkt in anderer Schreibweise", utf8.GetBytes("{\"ZEITPUNKT\":\"2026-12-24T10:00:00Z\",\"aenderungen\":[{}]}"));
        yield return new TestCaseData("Version auf der Wurzel", utf8.GetBytes("{\"version\":1,\"aenderungen\":[{}]}"));
        yield return new TestCaseData("Board auf der Wurzel", utf8.GetBytes("{\"board\":\"entwicklung\",\"aenderungen\":[{}]}"));
        yield return new TestCaseData("Feld nach dem Array", utf8.GetBytes("{\"aenderungen\":[{}],\"board\":\"entwicklung\"}"));
    }

    public static IEnumerable<TestCaseData> EintragsFaelle()
    {
        yield return new TestCaseData("Zahl zu groß", "\"version\":1e999", "version.ungueltig");
        yield return new TestCaseData("Tiefe 64 verschachtelt", "\"labels\":" + new string('[', 60) + new string(']', 60), "labels.ungueltig");
        yield return new TestCaseData("Steuerzeichen im Titel", "\"titel\":\"a\\u0000b\"", "titel.ungueltig");
        yield return new TestCaseData("Titel nur Leerraum", "\"titel\":\"   \"", "titel.ungueltig");
        yield return new TestCaseData("Titel als Zahl", "\"titel\":5", "titel.ungueltig");
        yield return new TestCaseData("Beschreibung Zahl", "\"beschreibung\":5", "beschreibung.ungueltig");
        yield return new TestCaseData("Fälligkeit unmöglich", "\"faellig\":\"2026-02-30\"", "faellig.ungueltig");
        yield return new TestCaseData("Fälligkeit mit Uhrzeit", "\"faellig\":\"2026-12-14T00:00\"", "faellig.ungueltig");
        yield return new TestCaseData("Labels 21", "\"labels\":[" + string.Join(',', Enumerable.Range(0, 21).Select(i => $"\"l{i}\"")) + "]", "labels.ungueltig");
        yield return new TestCaseData("Label 51 Zeichen", "\"labels\":[\"" + new string('x', 51) + "\"]", "labels.ungueltig");
        yield return new TestCaseData("Label null", "\"labels\":[null]", "labels.ungueltig");
        yield return new TestCaseData("Klasse Zahl", "\"klasse\":5", "klasse.unbekannt");
    }

    [Test]
    public async Task D5_Wenn_die_Tiefe_64_ueberschreitet_dann_400_ohne_Index_und_bei_64_ist_nur_der_Eintrag_ungueltig()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(1);
        string Tief(int ebenen) => $"{{\"aenderungen\":[{{\"aufgabe\":\"{a[0]}\",\"labels\":{new string('[', ebenen)}{new string(']', ebenen)}}}]}}";

        var genau = await welt.FuehreAusAsync(welt.Mi, Tief(61));
        var eineMehr = await welt.FuehreAusAsync(welt.Mi, Tief(62));

        Assert.That(genau, Is.EqualTo(new Sammelaenderungsergebnis.EintragUngueltig(0, "labels.ungueltig")), "Tiefe 64 ist erlaubt, der Eintrag ist nur ungültig");
        Assert.That(eineMehr, Is.TypeOf<Sammelaenderungsergebnis.AnfrageUngueltig>(), "Tiefe 65: die Tür weist den Körper ab");
    }

    [Test]
    public async Task D6_Wenn_die_Wurzel_ein_zweites_Feld_traegt_dann_400_ohne_Index_und_nichts_wird_geschrieben()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(1);
        var eintraege = $"[{EintragText(a[0], Titel("x"))}]";

        foreach (var feld in new[] { "\"zeitpunkt\":\"2026-12-24T10:00:00Z\"", "\"Zeitpunkt\":null", "\"version\":1", "\"board\":\"entwicklung\"", "\"aufgabe\":\"x\"" })
        {
            foreach (var text in new[] { $"{{{feld},\"aenderungen\":{eintraege}}}", $"{{\"aenderungen\":{eintraege},{feld}}}" })
            {
                Assert.That(await welt.FuehreAusAsync(welt.Mi, text), Is.TypeOf<Sammelaenderungsergebnis.AnfrageUngueltig>(), text);
            }
        }

        Assert.That(await welt.TitelAsync(a[0]), Is.EqualTo("Auf0"));
    }

    [Test]
    public async Task D8_Wenn_ein_Eintrag_ein_fremdes_Feld_nennt_dann_ist_es_keine_Zuweisung_und_die_Aufgabe_bleibt_in_jeder_Spalte_gleich()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(1);
        var vorher = await welt.Felder.AbtastungAsync(a[0]);
        var vorherVerlauf = await welt.VerlaufszeilenAsync();

        foreach (var feld in new[] { "board", "spalte", "nummer", "zustaendige", "eigentuemer", "benutzer", "id", "zeitpunkt", "__proto__", "Titel", "TITEL", "aufgabe" })
        {
            var ergebnis = await welt.FuehreAusAsync(welt.Mi, $"{{\"aenderungen\":[{{\"aufgabe\":\"{a[0]}\",\"titel\":\"neu\",\"{feld}\":\"x\"}}]}}");
            Assert.That(ergebnis, Is.EqualTo(new Sammelaenderungsergebnis.EintragUngueltig(0, "anfrage.ungueltig")), feld);
        }

        var doppelterTitel = await welt.FuehreAusAsync(welt.Mi, $"{{\"aenderungen\":[{{\"aufgabe\":\"{a[0]}\",\"titel\":\"a\",\"titel\":\"b\"}}]}}");
        Assert.That(doppelterTitel, Is.EqualTo(new Sammelaenderungsergebnis.EintragUngueltig(0, "anfrage.ungueltig")));
        Assert.That(await welt.Felder.AbtastungAsync(a[0]), Is.EqualTo(vorher), "Zeile, Labels, Beschreibung und Plätze unverändert");
        Assert.That(await welt.VerlaufszeilenAsync(), Is.EqualTo(vorherVerlauf));
    }

    [Test]
    public async Task D10_Wenn_Titel_Beschreibung_und_Labels_Gliederungszeichen_tragen_dann_werden_sie_wie_am_Einzelweg_wortgleich_gespeichert_und_kein_Befehlstext_enthaelt_sie()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(2);
        var texte = new List<string>();
        using var zaehler = new Befehlszaehler(welt.Verbindung, befehl => texte.Add(befehl.CommandText));
        var werte = new[] { "'", "';--", "]]", "\"}", "[{\"aufgabe\":\"x\"}]", "%", "_", "😀", "'); DROP TABLE dbo.Aufgabe;--" };

        foreach (var wert in werte)
        {
            var markiert = "M4RK" + wert;
            var sammel = await welt.FuehreAusAsync(welt.Mi, Koerper((a[0], Titel(markiert) + $",\"beschreibung\":{System.Text.Json.JsonSerializer.Serialize(markiert)},\"labels\":[{System.Text.Json.JsonSerializer.Serialize(markiert[..Math.Min(markiert.Length, 40)])}]")));
            var einzel = await welt.Felder.AendertAsync(welt.Mi, a[1], Felderwelt.Felder(titel: markiert, beschreibung: markiert, labels: [markiert[..Math.Min(markiert.Length, 40)]]));

            Assert.That(sammel, Is.TypeOf<Sammelaenderungsergebnis.Geaendert>(), $"Sammel {wert}");
            Felderwelt.Geaendert(einzel);
            Assert.That(await welt.TitelAsync(a[0]), Is.EqualTo(markiert), "wortgleich gespeichert");
            Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT Text FROM dbo.AufgabeBeschreibung WHERE AufgabeId = '{a[0]}';"),
                Is.EqualTo(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT Text FROM dbo.AufgabeBeschreibung WHERE AufgabeId = '{a[1]}';")), wert);
            Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT STRING_AGG(Label, '|') FROM dbo.AufgabeLabel WHERE AufgabeId = '{a[0]}';"),
                Is.EqualTo(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT STRING_AGG(Label, '|') FROM dbo.AufgabeLabel WHERE AufgabeId = '{a[1]}';")), wert);
        }

        Assert.That(texte.Count, Is.GreaterThan(10), "Positivkontrolle: Befehle sind beobachtet");
        Assert.That(texte.Any(text => text.Contains("M4RK", StringComparison.Ordinal)), Is.False, "nie ein Wert aus der Eingabe im Befehlstext, nur in Parametern");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM sys.tables WHERE name = 'Aufgabe';"), Is.EqualTo(1));
    }

    [Test]
    public async Task D10_Wenn_die_Zahl_der_Eintraege_waechst_dann_bleibt_die_Menge_der_verschiedenen_Befehlstexte_gleich()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(1011);
        var texte = new List<string>();
        using var zaehler = new Befehlszaehler(welt.Verbindung, befehl => texte.Add(befehl.CommandText));
        var mengen = new Dictionary<int, string[]>();
        var start = 0;

        foreach (var anzahl in new[] { 1, 10, 1000 })
        {
            texte.Clear();
            var teil = a.Skip(start).Take(anzahl).ToArray();
            start += anzahl;
            Geaendert(await welt.FuehreAusAsync(welt.Mi, Koerper(teil.Select((k, stelle) => (k, Titel($"T{anzahl}-{stelle}") + "," + AlleFelder)).ToArray())));
            mengen[anzahl] = [.. texte.Distinct().Order(StringComparer.Ordinal)];
        }

        Assert.That(mengen[10], Is.EqualTo(mengen[1]));
        Assert.That(mengen[1000], Is.EqualTo(mengen[1]));
    }

    [Test]
    public async Task D11_Wenn_5000_Eintraege_alle_Felder_mit_20_Labels_zu_50_Zeichen_tragen_dann_200_und_das_Gesendete_ist_gelesen()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(5000);
        var labels = (int stelle) => string.Join(',', Enumerable.Range(0, 20).Select(j => $"\"{$"L{stelle % 10}-{j:D2}-".PadRight(50, 'x')}\""));
        var koerper = Koerper(a.Select((k, stelle) => (k, Titel($"R{stelle}") + $",\"beschreibung\":\"B{stelle}\",\"klasse\":\"bug\",\"faellig\":\"2026-12-24\",\"labels\":[{labels(stelle)}]")).ToArray());
        Assert.That(Encoding.UTF8.GetByteCount(koerper), Is.InRange(5_000_000, 8 * 1024 * 1024 - 1), "Positivkontrolle: groß, aber unter 8 MiB");

        var ergebnis = await welt.Aendern().AusfuehrenAsync(welt.Mi, Encoding.UTF8.GetBytes(koerper));

        Assert.That(Geaendert(ergebnis).Zeilen, Has.Count.EqualTo(5000));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeLabel;"), Is.EqualTo(100_000));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeBeschreibung;"), Is.EqualTo(5000));
        Assert.That(await welt.VerlaufszeilenAsync(), Is.EqualTo(25_000));
        foreach (var stelle in new[] { 0, 1, 2499, 4999 })
        {
            Assert.That(await welt.TitelAsync(a[stelle]), Is.EqualTo($"R{stelle}"));
            Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT STRING_AGG(CAST(Label AS NVARCHAR(MAX)), ',') WITHIN GROUP (ORDER BY Position) FROM dbo.AufgabeLabel WHERE AufgabeId = '{a[stelle]}';"),
                Is.EqualTo(string.Join(',', Enumerable.Range(0, 20).Select(j => $"L{stelle % 10}-{j:D2}-".PadRight(50, 'x')))));
        }
    }

    [Test]
    public async Task D11_Wenn_400_Eintraege_eine_Beschreibung_mit_20000_Zeichen_tragen_dann_200_und_der_Text_ist_ganz_gespeichert()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(5000);
        var lang = new string('x', 20_000);
        var koerper = Koerper(a.Select((k, stelle) => (k, stelle < 400 ? $"\"beschreibung\":\"{lang}\"" : Titel($"N{stelle}"))).ToArray());
        Assert.That(Encoding.UTF8.GetByteCount(koerper), Is.LessThan(8 * 1024 * 1024), "Positivkontrolle: unter 8 MiB");

        var ergebnis = await welt.Aendern().AusfuehrenAsync(welt.Mi, Encoding.UTF8.GetBytes(koerper));

        Assert.That(Geaendert(ergebnis).Zeilen, Has.Count.EqualTo(5000));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeBeschreibung WHERE LEN(Text) = 20000;"), Is.EqualTo(400));
    }

    [Test]
    public async Task D11_M13_Wenn_alle_Felder_in_1_10_und_1000_Eintraegen_kommen_dann_ist_die_Zahl_der_Anweisungen_gleich()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(1011);
        using var zaehler = new Befehlszaehler(welt.Verbindung);
        var anweisungen = new Dictionary<int, long>();
        var start = 0;

        foreach (var anzahl in new[] { 1, 10, 1000 })
        {
            var vor = zaehler.Stand;
            var teil = a.Skip(start).Take(anzahl).ToArray();
            start += anzahl;
            Geaendert(await welt.FuehreAusAsync(welt.Mi, Koerper(teil.Select((k, stelle) => (k, Titel($"V{anzahl}-{stelle}") + "," + AlleFelder)).ToArray())));
            anweisungen[anzahl] = zaehler.Stand - vor;
        }

        Assert.That(anweisungen[10], Is.EqualTo(anweisungen[1]), "keine Anweisung je Eintrag");
        Assert.That(anweisungen[1000], Is.LessThanOrEqualTo(anweisungen[1] + 12), "nur eine Scheibe je 1000 Zeilen mehr, nie eine Anweisung je Eintrag");
    }

    [Test]
    public async Task A10_Wenn_zwei_Fehler_zugleich_kommen_dann_gewinnt_der_fruehere_der_Reihenfolge_der_Abweisungen()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(4);
        var verborgen = await welt.Felder.Lese.LegeAnAsync(welt.Felder.Lese.Personal, "verborgen", "Zu erledigen");
        using var zaehler = new Befehlszaehler(welt.Verbindung);
        var stehengeblieben = "{\"aenderungen\":[" + string.Join(',', Enumerable.Range(0, 5001).Select(_ => "{}"));
        var zuViele = "{\"aenderungen\":[" + string.Join(',', Enumerable.Range(0, 5001).Select(i => i == 3 ? EintragText(a[0], Titel(new string('x', 201))) : "{}")) + "]}";
        var formUndZustand = $"{{\"aenderungen\":[{EintragText(a[0], "\"version\":99")},{EintragText(verborgen, Titel("x"))},{EintragText(a[1], "")},{EintragText(a[2], Titel(new string('x', 201)))},{EintragText(a[2], "")}]}}";

        Assert.That(await welt.FuehreAusAsync(welt.Mi, stehengeblieben), Is.TypeOf<Sammelaenderungsergebnis.AnfrageUngueltig>(), "(c) ungültiges JSON und 5001 Einträge: 400 anfrage.ungueltig, nicht sammel.zu-gross");
        Assert.That(await welt.FuehreAusAsync(welt.Mi, zuViele), Is.TypeOf<Sammelaenderungsergebnis.ZuViele>(), "(d) 5001 Einträge und ein Formfehler: sammel.zu-gross ohne Index");
        Assert.That(await welt.FuehreAusAsync(welt.Mi, formUndZustand), Is.EqualTo(new Sammelaenderungsergebnis.EintragUngueltig(3, "titel.ungueltig")),
            "(e) Formfehler an 3, doppelt, unsichtbar und veraltet: der Formfehler gewinnt, byte-gleich ohne die späteren Fehler");
        Assert.That(zaehler.Stand, Is.Zero, "alle drei vor jeder Datenbank");
    }

    [Test]
    public async Task F7_Wenn_die_Anfrage_mitten_im_Schreiben_abgebrochen_wird_dann_ist_nichts_geschrieben_und_keine_Meldung_geht_hinaus()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(50);
        using var abbruch = new CancellationTokenSource();
        var haken = new Sammelhaken(null, (block, _) =>
        {
            if (block == 2)
            {
                abbruch.Cancel();
            }

            return Task.CompletedTask;
        }, null);

        Assert.CatchAsync<OperationCanceledException>(() => welt.Aendern(haken).AusfuehrenAsync(welt.Mi,
            Encoding.UTF8.GetBytes(Koerper(a.Select(k => (k, Titel("neu") + ",\"labels\":[\"ui\"]")).ToArray())), abbruch.Token));

        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Aufgabe WHERE Titel = N'neu';"), Is.Zero, "nie halb: ganz zurückgerollt");
        Assert.That(await welt.VerlaufszeilenAsync(), Is.Zero);
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeLabel;"), Is.Zero);
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task F7_Wenn_die_Anfrage_nach_dem_Commit_abgebrochen_wird_dann_ist_alles_geschrieben_und_die_Meldung_geht_trotzdem_hinaus()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(3);
        using var abbruch = new CancellationTokenSource();
        welt.Verteiler.Probe = () =>
        {
            abbruch.Cancel();
            return Task.FromResult(true);
        };

        var ergebnis = await welt.Aendern().AusfuehrenAsync(welt.Mi, Encoding.UTF8.GetBytes(Koerper(a.Select(k => (k, Titel("neu"))).ToArray())), abbruch.Token);

        Assert.That(Geaendert(ergebnis).Zeilen, Has.Count.EqualTo(3));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Aufgabe WHERE Titel = N'neu';"), Is.EqualTo(3));
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(1), "Commit heißt Meldung");
    }

    [Test]
    public async Task F9_Wenn_der_Koerper_gross_aber_kaputt_ist_dann_400_ohne_Datenbank_und_der_kleinste_Index_gewinnt()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(1);
        using var zaehler = new Befehlszaehler(welt.Verbindung);
        var zahlen = string.Join(',', Enumerable.Repeat("1", 4 * 1024 * 1024));
        var unfug = new string('u', 1024);

        var inEinemFeld = await welt.FuehreAusAsync(welt.Mi, $"{{\"aenderungen\":[{{\"aufgabe\":\"{a[0]}\",\"x\":[{zahlen}]}}]}}");
        var jederEintrag = await welt.FuehreAusAsync(welt.Mi, "{\"aenderungen\":[" + string.Join(',', Enumerable.Range(0, 5000).Select(i => $"{{\"aufgabe\":\"{Guid.NewGuid()}\",\"x{i}\":\"{unfug}\"}}")) + "]}");

        Assert.That(inEinemFeld, Is.EqualTo(new Sammelaenderungsergebnis.EintragUngueltig(0, "anfrage.ungueltig")));
        Assert.That(jederEintrag, Is.EqualTo(new Sammelaenderungsergebnis.EintragUngueltig(0, "anfrage.ungueltig")));
        Assert.That(zaehler.Stand, Is.Zero);
    }

    [Test]
    public async Task G4_Wenn_die_Datenbank_im_dritten_Block_einen_Fehler_wirft_dann_hinterlaesst_der_Aufruf_nichts_und_der_naechste_Aufruf_laeuft()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(3);
        await Datenbank.FuehreAusAsync(welt.Verbindung, "CREATE TRIGGER dbo.TR_Probe ON dbo.AufgabeBeschreibung AFTER INSERT AS THROW 50001, N'Fehler im dritten Block', 1;");
        var koerper = Koerper((a[0], Titel("neu") + ",\"labels\":[\"ui\"],\"beschreibung\":\"Text\""), (a[1], Titel("neu")));

        var fehler = Assert.ThrowsAsync<SqlException>(() => welt.FuehreAusAsync(welt.Mi, koerper));

        Assert.That(fehler!.Number, Is.EqualTo(50001));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Aufgabe WHERE Titel = N'neu';"), Is.Zero);
        Assert.That(await welt.VersionAsync(a[0]), Is.EqualTo(1));
        Assert.That(await welt.VerlaufszeilenAsync(), Is.Zero);
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeLabel;"), Is.Zero);
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
        await Datenbank.FuehreAusAsync(welt.Verbindung, "DROP TRIGGER dbo.TR_Probe;");
        Geaendert(await welt.FuehreAusAsync(welt.Mi, koerper));
        Assert.That(await welt.TitelAsync(a[0]), Is.EqualTo("neu"), "Verbindung und Transaktion sind freigegeben");
    }

    [Test]
    public async Task G8_Wenn_zwei_Aufrufe_ohne_Version_dieselben_Aufgaben_in_gegenlaeufiger_Folge_aendern_dann_gewinnt_einer_ganz_und_nie_gemischt()
    {
        await using var welt = await AnlegenAsync();
        var gemeinsam = await welt.LegeVieleAnAsync(200);
        var aufsteigend = gemeinsam.OrderBy(k => new SqlGuid(k)).ToArray();
        var absteigend = aufsteigend.Reverse().ToArray();
        var festhalten = new TaskCompletionSource();
        var gesperrt = new TaskCompletionSource();
        var haken = new Sammelhaken(async _ =>
        {
            gesperrt.SetResult();
            await festhalten.Task;
        }, null, null);

        var erster = welt.FuehreAusAsync(welt.Mi, Koerper(aufsteigend.Select(k => (k, Titel("A") + ",\"beschreibung\":\"vonA\"")).ToArray()), haken);
        await gesperrt.Task;
        var zweiter = welt.FuehreAusAsync(welt.Mi, Koerper(absteigend.Select(k => (k, Titel("B") + ",\"beschreibung\":\"vonB\"")).ToArray()));
        await welt.Felder.WarteBisEinSchreiberWartetAsync();
        festhalten.SetResult();
        Geaendert(await erster);
        Geaendert(await zweiter);

        var verschieden = await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT STRING_AGG(Zeile, ',')
              FROM (SELECT DISTINCT CONCAT(a.Titel, '/', b.Text, '/', a.Version) AS Zeile FROM dbo.Aufgabe a JOIN dbo.AufgabeBeschreibung b ON b.AufgabeId = a.Id) z;
            """);
        Assert.That(verschieden, Is.EqualTo("B/vonB/3"), "der zweite Aufruf kommt nach dem ersten: alle 200 Aufgaben tragen seinen Stand, Version 1 + 2, nie ein Gemisch");
    }

    [Test]
    public async Task H4_Wenn_Sammel_und_Einzelaufrufe_dieselben_Aufgaben_in_beiden_Richtungen_aendern_dann_kein_Deadlock_und_nie_500()
    {
        await using var welt = await AnlegenAsync();
        var a = await welt.LegeVieleAnAsync(200);
        var aufsteigend = a.OrderBy(k => new SqlGuid(k)).ToArray();
        var deadlocks = 0;
        var fehler = new List<string>();

        for (var lauf = 0; lauf < 20; lauf++)
        {
            var sammel = welt.FuehreAusAsync(welt.Mi, Koerper(aufsteigend.Select(k => (k, Titel($"S{lauf}"))).ToArray()));
            var hinauf = Task.Run(async () =>
            {
                foreach (var kennung in aufsteigend.Take(30))
                {
                    await welt.Felder.AendertAsync(welt.Mi, kennung, Felderwelt.Felder(titel: $"H{lauf}"));
                }
            });
            var hinunter = Task.Run(async () =>
            {
                foreach (var kennung in aufsteigend.TakeLast(30).Reverse())
                {
                    await welt.Felder.AendertAsync(welt.Mi, kennung, Felderwelt.Felder(titel: $"R{lauf}"));
                }
            });
            try
            {
                await Task.WhenAll(sammel, hinauf, hinunter);
            }
            catch (SqlException ausnahme) when (ausnahme.Number == 1205)
            {
                deadlocks++;
            }
            catch (Exception ausnahme)
            {
                fehler.Add(ausnahme.GetType().Name + ": " + ausnahme.Message);
            }
        }

        Assert.That(fehler, Is.Empty);
        Assert.That(deadlocks, Is.Zero, "0 × 1205: Aufgaben aufsteigend, Historie, Zähler zuletzt");
    }

    private static byte[] Concat(params byte[][] teile) => [.. teile.SelectMany(teil => teil)];
}
