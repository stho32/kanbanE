using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Testsprache.Aufgaben.Kommentarnachtrag;
using static KanbanE.AcceptanceTests.Testsprache.Aufgaben.Nachtragen;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00120 (I0241; ADR-0080; Angriffsmatrix I0241): Kommentar mit früherem Zeitpunkt nachtragen über die API gegen das echte Programm, ohne Browser.
// Die Uhr des Programms lässt sich nicht stellen: die Aufgabe wird mit einem Zeitpunkt im Februar 2026 angelegt, Nachträge liegen im März 2026,
// Zukunft und „vor 2000“ haben Abstand zur Echtzeit; die genauen Grenzen (Toleranz, Gleichheit, Tick) prüft der Integrationstest mit gestellter Uhr.
[TestFixture]
[Category("Akzeptanz")]
public sealed class KommentarNachtragenTests
{
    private const string Februar1 = "2026-02-01T09:00:00+01:00";
    private const string Maerz1 = "2026-03-01T09:00:00+01:00";
    private static readonly DateTimeOffset Februar1Utc = new(2026, 2, 1, 8, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Maerz1Utc = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);

    private static async Task<Guid> LegeAltlastAnAsync(AufgabeAnlegen welt) =>
        IdAus(await welt.WennEinClientDenRumpfSendetAsync(await welt.MiAsync(), Rumpf("Altlast", Text(Februar1))));

    [Test]
    public async Task US1_Wenn_die_Administratorin_nachtraegt_dann_tragen_Antwort_und_Zeile_Zeitpunkt_Schreibzeit_und_Marke_und_der_Kommentar_steht_nach_den_fruehen_ohne_den_Stand_zu_aendern()
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await welt.MiAsync();
        var aufgabe = await LegeAltlastAnAsync(welt);
        var stand = await StandAsync(welt.Testdatenbank, aufgabe);
        var erster = await welt.WennEinClientKommentiertAsync(mi, aufgabe, Koerper("Erster", null));

        var nachtrag = await welt.WennEinClientKommentiertAsync(mi, aufgabe, Koerper("Aus kanbanD übernommen", Text(Maerz1)));

        Assert.That(erster.Status, Is.EqualTo(201), erster.Inhalt);
        using var ersterJson = JsonDocument.Parse(erster.Inhalt);
        Assert.That(ersterJson.RootElement.GetProperty("nachgetragen").GetBoolean(), Is.False);
        Assert.That(ersterJson.RootElement.GetProperty("geschriebenAm").GetDateTimeOffset(), Is.EqualTo(ersterJson.RootElement.GetProperty("zeitpunkt").GetDateTimeOffset()));
        DannIstNachgetragen(nachtrag, Maerz1Utc, "Aus kanbanD übernommen");
        var zeilen = await ZeilenAsync(welt.Testdatenbank, aufgabe);
        Assert.That(zeilen.Select(zeile => zeile.Text), Is.EqualTo(new[] { "Erster", "Aus kanbanD übernommen" }));
        Assert.That(zeilen[1], Is.EqualTo(zeilen[1] with { Zeitpunkt = Maerz1Utc, Nachgetragen = true }));
        Assert.That(zeilen[1].GeschriebenAm, Is.GreaterThan(zeilen[0].GeschriebenAm.AddTicks(-1)), "geschrieben nach dem ersten");
        Assert.That((zeilen[0].Nachgetragen, zeilen[0].Zeitpunkt == zeilen[0].GeschriebenAm), Is.EqualTo((false, true)));
        Assert.That(await StandAsync(welt.Testdatenbank, aufgabe), Is.EqualTo(stand), "Stand und Änderungszeit der Aufgabe bleiben");
        var seite = await welt.WennEinClientKommentareLiestAsync(mi, aufgabe);
        using var gelesen = JsonDocument.Parse(seite.Inhalt);
        var kommentare = gelesen.RootElement.GetProperty("kommentare").EnumerateArray().ToArray();
        Assert.That(kommentare.Select(kommentar => kommentar.GetProperty("text").GetString()), Is.EqualTo(new[] { "Erster", "Aus kanbanD übernommen" }), "Eingangsreihenfolge");
        Assert.That(kommentare.Select(kommentar => kommentar.GetProperty("nachgetragen").GetBoolean()), Is.EqualTo(new[] { false, true }));
        Assert.That(kommentare[1].GetProperty("zeitpunkt").GetDateTimeOffset(), Is.EqualTo(Maerz1Utc));
    }

    [Test]
    public async Task US2_A_Wenn_Superadmin_Bearbeiter_Eingeladener_und_Anonymer_nachtragen_dann_gilt_die_Rechtematrix_vor_Zeit_und_Grenze()
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await welt.MiAsync();
        await welt.GegebenTkMitBearbeitungsrechtAsync();
        var tk = await welt.TkAsync();
        var jb = await welt.JbAsync();
        var aufgabe = await LegeAltlastAnAsync(welt);
        var jetzt = Text(Iso(DateTimeOffset.UtcNow));
        var vorAnlage = Text("2026-01-01T00:00:00Z");
        var vorher = await ZeilenAsync(welt.Testdatenbank, aufgabe);
        var ohneFeld = await welt.WennEinClientKommentiertAsync(tk, aufgabe, Koerper("Bearbeiter ohne Feld", null));

        var bearbeiterMitJetzt = await welt.WennEinClientKommentiertAsync(tk, aufgabe, Koerper("x", jetzt));
        var bearbeiterVorAnlage = await welt.WennEinClientKommentiertAsync(tk, aufgabe, Koerper("x", vorAnlage));
        var bearbeiterZukunft = await welt.WennEinClientKommentiertAsync(tk, aufgabe, Koerper("x", Text(Iso(DateTimeOffset.UtcNow.AddDays(1)))));
        var bearbeiterFormfehler = await welt.WennEinClientKommentiertAsync(tk, aufgabe, Koerper("x", Text("2026-03-01T09:00:00")));
        var anonym = await welt.WennEinClientKommentiertAsync(null, aufgabe, Koerper("x", Text(Maerz1)));
        var superadmin = await welt.WennEinClientKommentiertAsync(welt.Superadmin, aufgabe, Koerper("Superadmin", Text(Maerz1)));

        Assert.That(ohneFeld.Status, Is.EqualTo(201), "Positivkontrolle: der Bearbeiter darf kommentieren");
        foreach (var antwort in new[] { bearbeiterMitJetzt, bearbeiterVorAnlage, bearbeiterZukunft })
        {
            DannWurdeAbgewiesen(antwort, 403, RechtFehlt);
        }

        DannWurdeAbgewiesen(bearbeiterFormfehler, 400, Ungueltig);
        AufgabeAnlegen.DannWurdeAbgewiesen(anonym, 401, "anmeldung.erforderlich");
        DannIstNachgetragen(superadmin, Maerz1Utc, "Superadmin");
        var unsichtbarMitWert = await welt.WennEinClientKommentiertAsync(jb, aufgabe, Koerper("x", Text(Maerz1)));
        var unsichtbarOhneFeld = await welt.WennEinClientKommentiertAsync(jb, aufgabe, Koerper("x", null));
        var unsichtbarFormfehler = await welt.WennEinClientKommentiertAsync(jb, aufgabe, Koerper("x", Text("2026-03-01T09:00:00")));
        var unbekanntFormfehler = await welt.WennEinClientKommentiertAsync(jb, Guid.NewGuid(), Koerper("x", Text("2026-03-01T09:00:00")));
        Assert.That(unsichtbarMitWert.Status, Is.EqualTo(404), unsichtbarMitWert.Inhalt);
        Assert.That(unsichtbarMitWert.Inhalt, Is.EqualTo(unsichtbarOhneFeld.Inhalt), "unsichtbar: mit Zeitpunkt wie ohne");
        DannWurdeAbgewiesen(unsichtbarFormfehler, 400, Ungueltig);
        Assert.That(unsichtbarFormfehler.Inhalt, Is.EqualTo(unbekanntFormfehler.Inhalt), "die Form hängt nie an der Aufgabe: byte-gleich zu einer nicht vorhandenen");
        await welt.GegebenJbHatAufEntwicklungDieStufeAsync(1);
        var eingeladen = await welt.WennEinClientKommentiertAsync(jb, aufgabe, Koerper("x", Text(Maerz1)));
        var eingeladenOhneFeld = await welt.WennEinClientKommentiertAsync(jb, aufgabe, Koerper("x", null));
        AufgabeAnlegen.DannWurdeAbgewiesen(eingeladen, 403, "recht.fehlt");
        Assert.That(eingeladen.Inhalt, Is.EqualTo(eingeladenOhneFeld.Inhalt), "das Bearbeitungsrecht kommt vor dem Nachtragsrecht");
        var nachher = await ZeilenAsync(welt.Testdatenbank, aufgabe);
        Assert.That(nachher.Select(zeile => zeile.Text), Is.EqualTo(vorher.Select(zeile => zeile.Text).Concat(new[] { "Bearbeiter ohne Feld", "Superadmin" })), "sonst nichts geschrieben");
        var mitMi = await welt.WennEinClientKommentiertAsync(mi, aufgabe, Koerper("Administratorin", Text(Maerz1)));
        DannIstNachgetragen(mitMi, Maerz1Utc, "Administratorin");
    }

    [Test]
    public async Task D_Wenn_der_Zeitpunkt_vor_der_Anlage_in_der_Zukunft_oder_vor_2000_liegt_dann_409_oder_400_ohne_Wirkung_und_ohne_den_Wert_in_Antwort_und_Protokoll()
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await welt.MiAsync();
        var aufgabe = await LegeAltlastAnAsync(welt);
        var stand = await StandAsync(welt.Testdatenbank, aufgabe);
        var vorAnlage = await welt.WennEinClientKommentiertAsync(mi, aufgabe, Koerper("x", Text("2026-01-31T09:59:59+01:00")));
        var zukunft = await welt.WennEinClientKommentiertAsync(mi, aufgabe, Koerper("x", Text("2031-07-08T09:10:11Z")));
        var zuFrueh = await welt.WennEinClientKommentiertAsync(mi, aufgabe, Koerper("x", Text("1999-12-31T23:59:59Z")));
        var gleich = await welt.WennEinClientKommentiertAsync(mi, aufgabe, Koerper("gleich", Text("2026-02-01T09:00:00+01:00")));
        var frueherKommentar = await welt.WennEinClientKommentiertAsync(mi, aufgabe, Koerper("Juni", Text("2026-06-01T00:00:00Z")));
        var danachMaerz = await welt.WennEinClientKommentiertAsync(mi, aufgabe, Koerper("März", Text(Maerz1)));

        DannWurdeAbgewiesen(vorAnlage, 409, VorVerlauf);
        DannWurdeAbgewiesen(zukunft, 400, Zukunft);
        DannWurdeAbgewiesen(zuFrueh, 400, ZuFrueh);
        DannIstNachgetragen(gleich, Februar1Utc, "gleich");
        DannIstNachgetragen(frueherKommentar, new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero), "Juni");
        DannIstNachgetragen(danachMaerz, Maerz1Utc, "März");
        var zeilen = await ZeilenAsync(welt.Testdatenbank, aufgabe);
        Assert.That(zeilen.Select(zeile => zeile.Text), Is.EqualTo(new[] { "gleich", "Juni", "März" }), "keine Monotonie gegen frühere Kommentare, nur gegen die Anlage");
        Assert.That(await StandAsync(welt.Testdatenbank, aufgabe), Is.EqualTo(stand));
        Assert.That(await welt.ProtokollEnthaeltAsync(zeile => zeile.Roh.Contains(VorVerlauf, StringComparison.Ordinal)), Is.True, "Positivkontrolle: die Abweisung steht im Protokoll");
        Assert.That(welt.Konsolenprotokoll().Select(zeile => zeile.Roh), Has.None.Contain("2031-07-08").And.None.Contain("2026-01-31"));
        Assert.That(welt.Dateiprotokoll().Select(zeile => zeile.Roh), Has.None.Contain("2031-07-08"));
        Assert.That(welt.Konsolenausgabe(), Has.None.Contain("2031-07-08"));
    }

    [TestCase("\"2026-03-01T09:00:00\"")]
    [TestCase("\"2026-03-01\"")]
    [TestCase("\" 2026-03-01T08:00:00Z\"")]
    [TestCase("\"2026-03-01T08:59:60Z\"")]
    [TestCase("\"2026-03-01T08:00:00.12345678Z\"")]
    [TestCase("\"2026-03-01t08:00:00z\"")]
    [TestCase("\"2026-03-01 08:00:00Z\"")]
    [TestCase("5")]
    [TestCase("true")]
    [TestCase("{}")]
    [TestCase("[]")]
    [TestCase("\"\"")]
    public async Task C_Wenn_der_Zeitpunkt_formal_ungueltig_ist_dann_400_zeitpunkt_ungueltig_ohne_Wirkung_und_ohne_den_Wert_im_Protokoll(string wert)
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await welt.MiAsync();
        var aufgabe = await LegeAltlastAnAsync(welt);
        var markiert = wert.Replace("2026", "markenwort-269", StringComparison.Ordinal);

        var antwort = await welt.WennEinClientKommentiertAsync(mi, aufgabe, Koerper("x", markiert));

        DannWurdeAbgewiesen(antwort, 400, Ungueltig);
        Assert.That(await ZeilenAsync(welt.Testdatenbank, aufgabe), Is.Empty);
        Assert.That(await welt.ProtokollEnthaeltAsync(zeile => zeile.Roh.Contains(Ungueltig, StringComparison.Ordinal)), Is.True, "Positivkontrolle: die Abweisung steht im Protokoll");
        Assert.That(welt.Konsolenprotokoll().Select(zeile => zeile.Roh), Has.None.Contain("markenwort-269"));
        Assert.That(welt.Dateiprotokoll().Select(zeile => zeile.Roh), Has.None.Contain("markenwort-269"));
    }

    [Test]
    public async Task C_Wenn_Schluessel_doppelt_Name_anders_geschrieben_oder_fremde_Felder_kommen_dann_400_mit_der_Reihenfolge_Feldmenge_Zeitpunkt_Text()
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await welt.MiAsync();
        var aufgabe = await LegeAltlastAnAsync(welt);
        var gut = Text(Maerz1);
        (string Koerper, string Code)[] faelle =
        [
            ($$"""{"text":"x","zeitpunkt":{{gut}},"zeitpunkt":null}""", Ungueltig),
            ($$"""{"text":"x","zeitpunkt":null,"zeitpunkt":{{gut}}}""", Ungueltig),
            ($$"""{"text":"x","Zeitpunkt":{{gut}}}""", Ungueltig),
            ($$"""{"text":"x","ZEITPUNKT":null}""", Ungueltig),
            ($$"""{"text":"x","zeitPunkt":null}""", Ungueltig),
            ($$"""{"text":"x","zeitpunkt":{{gut}},"geschriebenAm":"2020-01-01T00:00:00Z"}""", "anfrage.ungueltig"),
            ($$"""{"text":"x","zeitpunkt":{{gut}},"nachgetragen":false}""", "anfrage.ungueltig"),
            ($$"""{"text":"x","zeitpunkt":{{gut}},"person":"sa"}""", "anfrage.ungueltig"),
            ($$"""{"text":"x","zeitpunkt":{{gut}},"benutzerId":1}""", "anfrage.ungueltig"),
            ($$"""{"text":"x","zeitpunkt":{{gut}},"zeit":1}""", "anfrage.ungueltig"),
            ($$"""{"text":"x","zeitpunkt":"unlesbar","geschriebenAm":1}""", "anfrage.ungueltig"),
            ($$"""{"text":"","zeitpunkt":"unlesbar"}""", Ungueltig),
            ($$"""{"text":"","zeitpunkt":{{gut}}}""", "kommentar.leer"),
            ($$"""{"zeitpunkt":{{gut}}}""", "kommentar.leer"),
            ($$"""{"text":5,"zeitpunkt":{{gut}}}""", "kommentar.ungueltig"),
            ($$"""{"text":"x","text":"y","zeitpunkt":{{gut}}}""", "anfrage.ungueltig"),
            ($$"""{"Text":"x","zeitpunkt":{{gut}}}""", "anfrage.ungueltig")
        ];

        foreach (var (koerper, code) in faelle)
        {
            var antwort = await welt.WennEinClientKommentiertAsync(mi, aufgabe, koerper);
            Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((400, $"{{\"fehler\":\"{code}\"}}")), koerper);
        }

        Assert.That(await ZeilenAsync(welt.Testdatenbank, aufgabe), Is.Empty, "nichts geschrieben");
        var escaped = await welt.WennEinClientKommentiertAsync(mi, aufgabe, $$"""{"text":"x","zeitpunkt":{{gut}}}""");
        DannIstNachgetragen(escaped, Maerz1Utc, "x");
        var ohneZusatz = await welt.WennEinClientKommentiertAsync(mi, aufgabe, $$"""{"text":"y","zeitpunkt":null}""");
        Assert.That(ohneZusatz.Status, Is.EqualTo(201), "null gilt wie fehlend");
    }

    [Test]
    public async Task US2_Wenn_ein_Key_fuer_eine_Person_handelt_dann_gilt_das_Recht_des_Eigentuemers_und_nie_das_der_Person()
    {
        await using var fall = await Testsprache.Agenten.AlsAgent.GegebenAsync();
        await fall.Keys.SetzeStufeVonMiAufEntwicklungAsync(2);
        var karte = fall.Keys.Entwicklung;
        var weg = $"/api/aufgaben/{karte.Aufgabe}/kommentare";

        var bearbeiterKey = await fall.RufeAsync("POST", weg, Koerper("x", Text(Maerz1)), "entw");
        var ohneWer = await fall.Keys.RufeAsync("POST", weg, fall.Factory, inhalt: Koerper("x", Text(Maerz1)));
        await fall.Keys.SetzeStufeVonMiAufEntwicklungAsync(3);
        var administratorKey = await fall.RufeAsync("POST", weg, Koerper("x", Text(Maerz1)), "entw");

        Testsprache.Agenten.AlsAgent.PruefeAbgewiesen(bearbeiterKey, 403, RechtFehlt, "Key des Bearbeiters mit Wer-Person");
        Testsprache.Agenten.AlsAgent.PruefeAbgewiesen(ohneWer, 403, RechtFehlt, "Key des Bearbeiters ohne Wer-Person");
        Assert.That(administratorKey.Status, Is.AnyOf(201, 409), "der Key des Administrators darf nachtragen; die Anlage der Karte kann später liegen: " + administratorKey.Inhalt);
    }

    [Test]
    public async Task L_Wenn_nachgetragen_wird_dann_steht_eine_Protokollzeile_mit_nachgetragen_1_ohne_Zeitwert_und_Text_und_der_Strom_traegt_die_Schreibzeit()
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await welt.MiAsync();
        var aufgabe = await LegeAltlastAnAsync(welt);
        var rahmen = new List<Stromrahmen?>();
        var beginn = DateTimeOffset.UtcNow;

        await welt.WennDerStromGelesenWirdAsync(mi, async lies =>
        {
            await welt.WennEinClientKommentiertAsync(mi, aufgabe, Koerper("Heute Marke-L-269", null));
            await welt.WennEinClientKommentiertAsync(mi, aufgabe, Koerper("Nachtrag Marke-L-269", Text("2026-04-05T06:07:08Z")));
            var gesehen = new List<Stromrahmen?>();
            for (var nummer = 0; nummer < 4 && gesehen.Count(r => r?.Art == "aufgabe.kommentiert") < 2; nummer++)
            {
                gesehen.Add(await lies());
            }

            rahmen.AddRange(gesehen);
        });

        var zeilen = welt.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "kommentar.angehaengt").ToList();
        Assert.That(zeilen.Select(zeile => zeile.Text("nachgetragen") ?? zeile.Zahl("nachgetragen")?.ToString()), Is.EqualTo(new[] { "0", "1" }));
        Assert.That(zeilen.Select(zeile => zeile.Roh), Has.All.Not.Contain("Marke-L-269").And.All.Not.Contain("2026-04-05").And.All.Not.Contain("06:07:08"));
        var kommentiert = rahmen.Where(r => r?.Art == "aufgabe.kommentiert").ToList();
        Assert.That(kommentiert, Has.Count.EqualTo(2));
        foreach (var einzel in kommentiert)
        {
            using var daten = JsonDocument.Parse(einzel!.Daten);
            Assert.That(daten.RootElement.EnumerateObject().Select(feld => feld.Name).Order(), Is.EqualTo(new[] { "art", "aufgabe", "board", "id", "zeit" }), "kein Zeitfeld des Nachtrags");
            Assert.That(einzel.Daten, Does.Not.Contain("2026-04-05").And.Not.Contain("Marke-L-269"));
            Assert.That(daten.RootElement.GetProperty("zeit").GetDateTimeOffset(), Is.InRange(beginn, DateTimeOffset.UtcNow.AddMinutes(1)), "zeit = Schreibzeit");
        }
    }
}
