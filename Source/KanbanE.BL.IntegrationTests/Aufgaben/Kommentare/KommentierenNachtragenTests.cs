using System.Collections.Immutable;
using KanbanE.BL.Aufgaben.Kommentare;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Ereignisse.Nachtragen;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Ereignisse.Nachtragen;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Kommentare;

// B1227–B1229 (R00120, ADR-0080; Angriffsmatrix I0241 A, B, D, E1, E4, E6, H1) gegen SQL Server mit aufzeichnendem Verteiler und gestellter Uhr
// T = 2026-12-02T10:00:00Z. Die übernommene Aufgabe „Altlast“ wurde zum Zeitpunkt 2026-02-01T08:00:00Z angelegt, Aufgabe.AngelegtAm steht auf T.
[TestFixture]
public sealed class KommentierenNachtragenTests
{
    private static readonly DateTimeOffset T = Kommentarwelt.Zehn;
    private static readonly DateTimeOffset Anlage = new(2026, 2, 1, 8, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Maerz = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);

    private static Zeitangabe Nachgetragen(DateTimeOffset zeitpunkt) => new(zeitpunkt, T, true);

    [Test]
    public async Task US1_Wenn_mi_nachtraegt_dann_traegt_die_Zeile_Zeitpunkt_Schreibzeit_Marke_und_Person_und_steht_nach_den_frueheren()
    {
        await using var welt = await Kommentarwelt.AnlegenAsync();
        await welt.SetzeStufeAsync(welt.Lese.Entwicklung, welt.Mi, 3);
        var aufgabe = await welt.LegeUebernommeneAufgabeAnAsync("Altlast", Anlage);
        Kommentarwelt.Angehaengt(await welt.KommentiertAsync(welt.Mi, aufgabe, "Erster"));
        Kommentarwelt.Angehaengt(await welt.KommentiertAsync(welt.Mi, aufgabe, "Zweiter"));
        var vorherigeMeldungen = welt.Meldungen().Length;

        var nachtrag = Kommentarwelt.Angehaengt(await welt.NachtragAsync(welt.Mi, aufgabe, "Aus kanbanD übernommen",
            new DateTimeOffset(2026, 3, 1, 9, 0, 0, TimeSpan.FromHours(1))));

        Assert.That(nachtrag, Is.EqualTo(new Kommentar(nachtrag.Id, "Aus kanbanD übernommen", new Kommentarperson("mi", "Mira Imhof"), Nachgetragen(Maerz))));
        var seite = await welt.SeiteAsync(welt.Mi, aufgabe);
        var gelesen = Kommentarwelt.Alle(seite);
        Assert.That(gelesen.Select(kommentar => kommentar.Text), Is.EqualTo(new[] { "Erster", "Zweiter", "Aus kanbanD übernommen" }), "Eingangsreihenfolge, nicht nach Zeitpunkt");
        Assert.That(gelesen.Select(kommentar => kommentar.Zeit), Is.EqualTo(new[] { Zeitangabe.Jetzt(T), Zeitangabe.Jetzt(T), Nachgetragen(Maerz) }),
            "die beiden anderen: nicht nachgetragen, Schreibzeit = Zeitpunkt");
        Assert.That(gelesen[2].Person, Is.EqualTo(new Kommentarperson("mi", "Mira Imhof")));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT DATEPART(TZOFFSET, Zeitpunkt) FROM dbo.AufgabeKommentar WHERE Id = {nachtrag.Id};"), Is.EqualTo(0),
            "gespeichert mit dem Versatz +00:00 (E6)");
        Assert.That(await welt.GespeicherteAsync(aufgabe), Has.Length.EqualTo(3));
        Assert.That(await welt.StandAsync(aufgabe), Does.StartWith("1|"), "Stand der Aufgabe unverändert (ADR-0048 Festlegung 4)");
        var meldungen = welt.Verteiler.Meldungen.Skip(vorherigeMeldungen).Select(eintrag => eintrag.Ereignis).ToArray();
        Assert.That(meldungen, Has.Length.EqualTo(1), "ein Board der Aufgabe, eine Meldung");
        Assert.That(meldungen[0].Nr, Is.EqualTo(nachtrag.Id), "der Weckruf trägt die Kommentar-Id");
        Assert.That((meldungen[0].Zeitpunkt, meldungen[0].Schreibzeit), Is.EqualTo((T, T)), "zeit = Schreibzeit, nie der nachgetragene Zeitpunkt (H1)");
    }

    [Test]
    public async Task E1_Wenn_der_letzte_Kommentar_den_fruehesten_Zeitpunkt_traegt_dann_blaettert_die_Eingangsreihenfolge_nach_Id()
    {
        await using var welt = await Kommentarwelt.AnlegenAsync();
        await welt.SetzeStufeAsync(welt.Lese.Entwicklung, welt.Mi, 3);
        var aufgabe = await welt.LegeUebernommeneAufgabeAnAsync("Altlast", Anlage);
        var erster = Kommentarwelt.Angehaengt(await welt.KommentiertAsync(welt.Mi, aufgabe, "Erster"));
        var zweiter = Kommentarwelt.Angehaengt(await welt.KommentiertAsync(welt.Mi, aufgabe, "Zweiter"));
        var nachtrag = Kommentarwelt.Angehaengt(await welt.NachtragAsync(welt.Mi, aufgabe, "Nachtrag", Anlage));

        var neueste = await welt.SeiteAsync(welt.Mi, aufgabe, limit: 2);
        var davor = await welt.SeiteAsync(welt.Mi, aufgabe, limit: 2, frueher: neueste.Frueher);

        Assert.That(Kommentarwelt.Alle(neueste).Select(kommentar => kommentar.Text), Is.EqualTo(new[] { "Zweiter", "Nachtrag" }));
        Assert.That(neueste.Frueher, Is.EqualTo(zweiter.Id), "der Cursor ist die Id, nicht der Zeitpunkt");
        Assert.That(Kommentarwelt.Alle(davor).Select(kommentar => kommentar.Text), Is.EqualTo(new[] { "Erster" }));
        Assert.That(davor.Frueher, Is.Null);
        Assert.That(new[] { erster.Id, zweiter.Id, nachtrag.Id }, Is.Ordered.Ascending);
        Assert.That(neueste.Anzahl, Is.EqualTo(3));
    }

    private sealed record Rechtefall(string Name, Func<Kommentarwelt, Task<(Benutzerwahl Wer, Guid Aufgabe)>> Aufbau, Func<Guid, Kommentarergebnis> Erwartet);

    private enum Benutzerwahl
    {
        Mi,
        Jb,
        Superadmin
    }

    private static Kommentarergebnis Unsichtbar(Guid _) => new Kommentarergebnis.KommentarOhneSichtbareAufgabe();

    private static Kommentarergebnis OhneNachtragsrecht(Guid aufgabe) => new Kommentarergebnis.OhneNachtragsrecht(new Aufgabenkennung(aufgabe));

    private static Kommentarergebnis OhneBearbeitungsrecht(Guid aufgabe) => new Kommentarergebnis.OhneBearbeitungsrecht(new Aufgabenkennung(aufgabe));

    private static readonly ImmutableArray<Rechtefall> Rechtefaelle =
    [
        new("A1 mi Administrator auf Entwicklung", async welt =>
        {
            await welt.SetzeStufeAsync(welt.Lese.Entwicklung, welt.Mi, 3);
            return (Benutzerwahl.Mi, await welt.LegeUebernommeneAufgabeAnAsync("A1", Anlage));
        }, null!),
        new("A2 Administrator nur auf einem von zwei Boards, Bearbeiter auf dem anderen", async welt =>
        {
            await welt.SetzeStufeAsync(welt.Lese.Entwicklung, welt.Mi, 2);
            await welt.SetzeStufeAsync(welt.Lese.Personal, welt.Mi, 3);
            var aufgabe = await welt.LegeUebernommeneAufgabeAnAsync("A2", Anlage);
            await welt.Lese.LegeAuchAufAsync(welt.Lese.Personal, "Zu erledigen", aufgabe);
            return (Benutzerwahl.Mi, aufgabe);
        }, null!),
        new("A3 Bearbeiter", async welt =>
        {
            await welt.SetzeStufeAsync(welt.Lese.Entwicklung, welt.Mi, 2);
            return (Benutzerwahl.Mi, await welt.LegeUebernommeneAufgabeAnAsync("A3", Anlage));
        }, OhneNachtragsrecht),
        new("A7 Administrator eines anderen Boards als der der Aufgabe", async welt =>
        {
            await welt.SetzeStufeAsync(welt.Lese.Entwicklung, welt.Mi, 3);
            await welt.SetzeStufeAsync(welt.Lese.Personal, welt.Mi, 2);
            return (Benutzerwahl.Mi, await welt.LegeUebernommeneAufgabeAnAsync("A7 nur auf Personal", Anlage, welt.Lese.Personal));
        }, OhneNachtragsrecht),
        new("A8 Administrator nur auf archiviertem Board der Aufgabe", async welt =>
        {
            var archiv = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Lese.Welt, "Archiv");
            await welt.SetzeStufeAsync(welt.Lese.Entwicklung, welt.Mi, 2);
            await welt.SetzeStufeAsync(archiv, welt.Mi, 3);
            var aufgabe = await welt.LegeUebernommeneAufgabeAnAsync("A8", Anlage);
            await welt.Lese.LegeAuchAufAsync(archiv, "Zu erledigen", aufgabe);
            await welt.ArchiviereAsync(archiv);
            return (Benutzerwahl.Mi, aufgabe);
        }, OhneNachtragsrecht),
        new("A8 Administrator nur auf gelöschtem Board, auf dem sichtbaren nichts", async welt =>
        {
            var geloescht = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Lese.Welt, "Geloescht");
            await welt.SetzeStufeAsync(welt.Lese.Personal, welt.Mi, 0);
            await welt.SetzeStufeAsync(geloescht, welt.Mi, 3);
            var aufgabe = await welt.LegeUebernommeneAufgabeAnAsync("A8 gelöscht", Anlage, welt.Lese.Personal);
            await welt.Lese.LegeAuchAufAsync(geloescht, "Zu erledigen", aufgabe);
            await welt.Lese.Welt.LoescheBoardAsync(geloescht);
            return (Benutzerwahl.Mi, aufgabe);
        }, Unsichtbar),
        new("A9 eingeladen", async welt =>
        {
            await welt.SetzeStufeAsync(welt.Lese.Entwicklung, welt.Jb, 1);
            return (Benutzerwahl.Jb, await welt.LegeUebernommeneAufgabeAnAsync("A9", Anlage));
        }, OhneBearbeitungsrecht),
        new("A10 ohne Recht, Aufgabe unsichtbar", async welt =>
        {
            await welt.SetzeStufeAsync(welt.Lese.Entwicklung, welt.Jb, 0);
            return (Benutzerwahl.Jb, await welt.LegeUebernommeneAufgabeAnAsync("A10", Anlage));
        }, Unsichtbar),
        new("A12 Superadmin auf einer Aufgabe mit Platz", async welt =>
            (Benutzerwahl.Superadmin, await welt.LegeUebernommeneAufgabeAnAsync("A12", Anlage)), null!),
        new("A12 Superadmin auf einer Aufgabe ohne Platz", async welt =>
            (Benutzerwahl.Superadmin, await welt.Lese.LegeOhnePlatzAnAsync("A12 ohne Platz")), null!)
    ];

    private static IEnumerable<TestCaseData> Rechtefallnamen() =>
        Rechtefaelle.Select((fall, index) => new TestCaseData(index).SetName($"A_{fall.Name}"));

    // Je Fall gilt dieselbe Antwort für jeden Wert des Wunsches — auch für „jetzt“ (T), die Toleranzgrenze, Zukunft, zu früh und vor der Anlage:
    // das Recht kommt vor dem Zeitinhalt und vor der Grenze (Angriffsmatrix I0241 A4, B4, B5), ein Nichtadministrator erfährt nichts über Uhr oder Verlauf.
    private static readonly ImmutableArray<DateTimeOffset> Werte =
    [
        T, T.AddSeconds(30), T.AddSeconds(60), T.AddTicks(-1), T.AddSeconds(61), Maerz, new(1999, 12, 31, 23, 59, 59, TimeSpan.Zero),
        Anlage.AddSeconds(-1), T.AddHours(1)
    ];

    [TestCaseSource(nameof(Rechtefallnamen))]
    public async Task A_Wenn_der_Wunsch_je_Recht_kommt_dann_gilt_die_Rechtematrix_fuer_jeden_Wert_und_vor_der_Zeitpruefung(int index)
    {
        var fall = Rechtefaelle[index];
        await using var welt = await Kommentarwelt.AnlegenAsync();
        var (wer, aufgabe) = await fall.Aufbau(welt);
        var benutzer = wer switch
        {
            Benutzerwahl.Mi => welt.Mi,
            Benutzerwahl.Jb => welt.Jb,
            _ => welt.Superadmin
        };
        var istAngenommen = fall.Erwartet is null;

        var ohneFeld = await welt.KommentiertAsync(benutzer, aufgabe, "ohne Feld");

        if (istAngenommen)
        {
            Kommentarwelt.Angehaengt(ohneFeld);
            var bestand = await welt.AnzahlAsync();
            foreach (var wert in new[] { Maerz, T.AddSeconds(-1), Anlage })
            {
                var angenommen = Kommentarwelt.Angehaengt(await welt.NachtragAsync(benutzer, aufgabe, "Nachtrag", wert));
                Assert.That(angenommen.Zeit, Is.EqualTo(Nachgetragen(wert)), fall.Name);
            }

            Assert.That(await welt.AnzahlAsync(), Is.EqualTo(bestand + 3));
            return;
        }

        var erwartet = fall.Erwartet!(aufgabe);
        if (erwartet is Kommentarergebnis.OhneNachtragsrecht)
        {
            Kommentarwelt.Angehaengt(ohneFeld);
        }
        else
        {
            Assert.That(ohneFeld, Is.EqualTo(erwartet), $"{fall.Name}: ohne Feld genau dieselbe Antwort");
        }

        var bestandVorher = await welt.AnzahlAsync();
        var meldungenVorher = welt.Meldungen().Length;
        foreach (var wert in Werte)
        {
            Assert.That(await welt.NachtragAsync(benutzer, aufgabe, "Nachtrag", wert), Is.EqualTo(erwartet), $"{fall.Name}: {wert:O}");
        }

        Assert.That(await welt.AnzahlAsync(), Is.EqualTo(bestandVorher), "kein Kommentar");
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(meldungenVorher), "kein Weckruf");
    }

    [Test]
    public async Task A11_Wenn_ein_Bearbeiter_an_Aufgaben_auf_einem_zwei_und_drei_Boards_nachtraegt_dann_ist_die_Antwort_gleich_und_verraet_keine_weiteren_Boards()
    {
        await using var welt = await Kommentarwelt.AnlegenAsync();
        var archiv = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Lese.Welt, "Archiv");
        await welt.SetzeStufeAsync(welt.Lese.Entwicklung, welt.Mi, 2);
        var nurEntwicklung = await welt.LegeUebernommeneAufgabeAnAsync("Eins", Anlage);
        var zweiBoards = await welt.LegeUebernommeneAufgabeAnAsync("Zwei", Anlage);
        await welt.Lese.Welt.PlatziereAsync(welt.Lese.Personal, "Zu erledigen", 8192, zweiBoards);
        var dreiBoards = await welt.LegeUebernommeneAufgabeAnAsync("Drei", Anlage);
        await welt.Lese.Welt.PlatziereAsync(welt.Lese.Personal, "Zu erledigen", 12288, dreiBoards);
        await welt.Lese.Welt.PlatziereAsync(archiv, "Zu erledigen", 4096, dreiBoards);

        var antworten = new List<Kommentarergebnis>();
        foreach (var aufgabe in new[] { nurEntwicklung, zweiBoards, dreiBoards })
        {
            antworten.Add(await welt.NachtragAsync(welt.Mi, aufgabe, "x", Maerz));
        }

        Assert.That(antworten.Select(antwort => antwort.GetType()), Is.All.EqualTo(typeof(Kommentarergebnis.OhneNachtragsrecht)));
        Assert.That(await welt.AnzahlAsync(), Is.Zero);
    }

    [Test]
    public async Task A13_Wenn_das_Recht_zwischen_den_Aufrufen_wechselt_dann_gilt_es_frisch_je_Aufruf()
    {
        await using var welt = await Kommentarwelt.AnlegenAsync();
        await welt.SetzeStufeAsync(welt.Lese.Entwicklung, welt.Mi, 3);
        var aufgabe = await welt.LegeUebernommeneAufgabeAnAsync("Altlast", Anlage);

        var vorher = await welt.NachtragAsync(welt.Mi, aufgabe, "a", Maerz);
        await welt.SetzeStufeAsync(welt.Lese.Entwicklung, welt.Mi, 2);
        var herabgesetzt = await welt.NachtragAsync(welt.Mi, aufgabe, "b", Maerz);
        await welt.SetzeStufeAsync(welt.Lese.Entwicklung, welt.Mi, 0);
        var entzogen = await welt.NachtragAsync(welt.Mi, aufgabe, "c", Maerz);

        Assert.That(vorher, Is.TypeOf<Kommentarergebnis.KommentarAngehaengt>());
        Assert.That(herabgesetzt, Is.EqualTo(new Kommentarergebnis.OhneNachtragsrecht(new Aufgabenkennung(aufgabe))));
        Assert.That(entzogen, Is.EqualTo(new Kommentarergebnis.KommentarOhneSichtbareAufgabe()));
        Assert.That(await welt.AnzahlAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task B1_B3_Wenn_der_Text_ungueltig_ist_dann_gewinnt_er_vor_Sicht_und_Recht_auch_mit_Wunsch()
    {
        await using var welt = await Kommentarwelt.AnlegenAsync();
        var aufgabe = await welt.LegeUebernommeneAufgabeAnAsync("Altlast", Anlage);
        await welt.SetzeStufeAsync(welt.Lese.Entwicklung, welt.Jb, 0);

        foreach (var (benutzer, unbekannt) in new[] { (welt.Jb, false), (welt.Mi, false), (welt.Jb, true) })
        {
            var ziel = aufgabe;
            if (unbekannt)
            {
                ziel = Guid.NewGuid();
            }

            Assert.That(await welt.NachtragAsync(benutzer, ziel, "", Maerz), Is.EqualTo(new Kommentarergebnis.KommentarAbgewiesen(Kommentargrund.Leer)));
            Assert.That(await welt.NachtragAsync(benutzer, ziel, new string('a', 20_001), Maerz),
                Is.EqualTo(new Kommentarergebnis.KommentarAbgewiesen(Kommentargrund.ZuLang)));
        }

        Assert.That(await welt.AnzahlAsync(), Is.Zero);
    }

    [Test]
    public async Task B6_D1_D2_D3_Wenn_der_Zeitpunkt_an_der_Grenze_zur_Zukunft_oder_Untergrenze_liegt_dann_gilt_die_Tabelle_nach_UTC()
    {
        await using var welt = await Kommentarwelt.AnlegenAsync();
        var ohneAnlage = await welt.Lese.LegeOhnePlatzAnAsync("Ohne Anlage");
        var kennung = new Aufgabenkennung(ohneAnlage);
        var abgewiesen = new (DateTimeOffset Wert, string Grund)[]
        {
            (T.AddSeconds(61), Nachtragscodes.Zukunft), (T.AddSeconds(60).AddTicks(1), Nachtragscodes.Zukunft), (T.AddHours(1), Nachtragscodes.Zukunft),
            (new DateTimeOffset(2026, 12, 2, 11, 1, 1, TimeSpan.FromHours(1)), Nachtragscodes.Zukunft),
            (new DateTimeOffset(2026, 12, 2, 9, 1, 1, TimeSpan.FromHours(-1)), Nachtragscodes.Zukunft),
            (new DateTimeOffset(1999, 12, 31, 23, 59, 59, TimeSpan.Zero), Nachtragscodes.ZuFrueh),
            (new DateTimeOffset(1999, 12, 31, 23, 59, 59, TimeSpan.Zero).AddTicks(9_999_999), Nachtragscodes.ZuFrueh),
            (new DateTimeOffset(2000, 1, 1, 0, 30, 0, TimeSpan.FromHours(1)), Nachtragscodes.ZuFrueh)
        };

        foreach (var (wert, grund) in abgewiesen)
        {
            Assert.That(await welt.NachtragAsync(welt.Superadmin, ohneAnlage, "x", wert), Is.EqualTo(new Kommentarergebnis.ZeitpunktAbgewiesen(grund, kennung)), $"{wert:O}");
        }

        Assert.That(await welt.AnzahlAsync(), Is.Zero);
        Assert.That(welt.Meldungen(), Is.Empty);
        var sechzig = Kommentarwelt.Angehaengt(await welt.NachtragAsync(welt.Superadmin, ohneAnlage, "T+60", T.AddSeconds(60)));
        var dreissig = Kommentarwelt.Angehaengt(await welt.NachtragAsync(welt.Superadmin, ohneAnlage, "T+30", T.AddSeconds(30)));
        var eineSekunde = Kommentarwelt.Angehaengt(await welt.NachtragAsync(welt.Superadmin, ohneAnlage, "T-1", T.AddSeconds(-1)));
        var ein = Kommentarwelt.Angehaengt(await welt.NachtragAsync(welt.Superadmin, ohneAnlage, "T-1 Tick", T.AddTicks(-1)));
        var grenze = Kommentarwelt.Angehaengt(await welt.NachtragAsync(welt.Superadmin, ohneAnlage, "2000", new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero)));
        Assert.That(new[] { sechzig.Zeit, dreissig.Zeit }, Is.All.EqualTo(Zeitangabe.Jetzt(T)), "bis 60 s vor der Uhr gilt die Schreibzeit, nicht nachgetragen");
        Assert.That(eineSekunde.Zeit, Is.EqualTo(Nachgetragen(T.AddSeconds(-1))));
        Assert.That(ein.Zeit, Is.EqualTo(Nachgetragen(T.AddTicks(-1))), "Nachgetragen lässt sich nicht abschalten (D4)");
        Assert.That(grenze.Zeit, Is.EqualTo(Nachgetragen(new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero))));
    }

    [Test]
    public async Task D5_D6_D7_Wenn_die_Grenze_aus_der_Zeile_aufgabe_angelegt_kommt_dann_gilt_Gleichheit_der_kleinste_Wert_und_keine_Monotonie()
    {
        await using var welt = await Kommentarwelt.AnlegenAsync();
        await welt.SetzeStufeAsync(welt.Lese.Entwicklung, welt.Mi, 3);
        var aufgabe = await welt.LegeUebernommeneAufgabeAnAsync("Altlast", Anlage);
        var kennung = new Aufgabenkennung(aufgabe);
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT FORMAT(AngelegtAm, 'yyyy-MM-ddTHH:mm:ss') FROM dbo.Aufgabe WHERE Id = '{aufgabe}';"),
            Is.EqualTo("2026-12-02T10:00:00"), "Aufgabe.AngelegtAm ist die Schreibzeit T und taugt nicht als Grenze (D5)");

        var davor = new[] { Anlage.AddSeconds(-1), Anlage.AddTicks(-1), new DateTimeOffset(2026, 2, 1, 8, 59, 59, TimeSpan.FromHours(1)) };
        foreach (var wert in davor)
        {
            Assert.That(await welt.NachtragAsync(welt.Mi, aufgabe, "x", wert), Is.EqualTo(new Kommentarergebnis.ZeitpunktVorDerAnlage(kennung)), $"{wert:O}");
        }

        Assert.That(await welt.AnzahlAsync(), Is.Zero);
        Assert.That(welt.Meldungen(), Is.Empty, "kein Weckruf bei Abweisung");
        var gleich = Kommentarwelt.Angehaengt(await welt.NachtragAsync(welt.Mi, aufgabe, "gleich", Anlage));
        var gleichMitVersatz = Kommentarwelt.Angehaengt(await welt.NachtragAsync(welt.Mi, aufgabe, "gleich +01:00", new DateTimeOffset(2026, 2, 1, 9, 0, 0, TimeSpan.FromHours(1))));
        var juni = Kommentarwelt.Angehaengt(await welt.NachtragAsync(welt.Mi, aufgabe, "Juni", new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero)));
        var maerzDanach = Kommentarwelt.Angehaengt(await welt.NachtragAsync(welt.Mi, aufgabe, "März danach", Maerz));
        Assert.That(new[] { gleich.Zeit.Zeitpunkt, gleichMitVersatz.Zeit.Zeitpunkt, juni.Zeit.Zeitpunkt, maerzDanach.Zeit.Zeitpunkt },
            Is.EqualTo(new[] { Anlage, Anlage, new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero), Maerz }), "keine Zeitfolge gegen frühere Kommentare");

        // D6: mehrere aufgabe.angelegt-Zeilen — der kleinste Zeitpunkt zählt.
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            INSERT INTO dbo.AufgabeEreignis (Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, Art, AufgabeId)
                 VALUES ('2026-01-01T00:00:00+00:00', '2026-12-02T10:00:00+00:00', 1, {welt.Superadmin.Id}, 'aufgabe.angelegt', '{aufgabe}'),
                        ('2026-04-01T00:00:00+00:00', '2026-12-02T10:00:00+00:00', 1, {welt.Superadmin.Id}, 'aufgabe.angelegt', '{aufgabe}');
            """);
        Kommentarwelt.Angehaengt(await welt.NachtragAsync(welt.Mi, aufgabe, "Januar", new DateTimeOffset(2026, 1, 15, 0, 0, 0, TimeSpan.Zero)));
        Assert.That(await welt.NachtragAsync(welt.Mi, aufgabe, "Dezember davor", new DateTimeOffset(2025, 12, 31, 23, 59, 59, TimeSpan.Zero)),
            Is.EqualTo(new Kommentarergebnis.ZeitpunktVorDerAnlage(kennung)));

        // D7: ohne Anlegezeile gibt es keine Grenze.
        var ohneAnlage = await welt.Lese.LegeOhnePlatzAnAsync("Ohne Anlage");
        Kommentarwelt.Angehaengt(await welt.NachtragAsync(welt.Superadmin, ohneAnlage, "frei", new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero)));
    }

    [Test]
    public async Task D9_Wenn_ein_Kommentar_ankommt_dann_fragt_die_Aktion_die_Uhr_genau_einmal_auch_bei_Abweisung()
    {
        await using var welt = await Kommentarwelt.AnlegenAsync();
        await welt.SetzeStufeAsync(welt.Lese.Entwicklung, welt.Mi, 3);
        var aufgabe = await welt.LegeUebernommeneAufgabeAnAsync("Altlast", Anlage);
        var uhr = new ZaehlendeUhr(T);

        Kommentarwelt.Angehaengt(await welt.NachtragAsync(welt.Mi, aufgabe, "ok", Maerz, uhr: uhr));
        Assert.That(uhr.Aufrufe, Is.EqualTo(1), "Nachtrag");
        Assert.That(await welt.NachtragAsync(welt.Mi, aufgabe, "zukunft", T.AddHours(1), uhr: uhr), Is.TypeOf<Kommentarergebnis.ZeitpunktAbgewiesen>());
        Assert.That(uhr.Aufrufe, Is.EqualTo(2), "Abweisung");
        Assert.That(await welt.NachtragAsync(welt.Mi, aufgabe, "vor Anlage", Anlage.AddSeconds(-1), uhr: uhr), Is.TypeOf<Kommentarergebnis.ZeitpunktVorDerAnlage>());
        Assert.That(uhr.Aufrufe, Is.EqualTo(3));
    }

    [Test]
    public async Task E4_Wenn_nach_dem_Einfuegen_eines_Nachtrags_etwas_wirft_dann_bleibt_keine_Zeile_und_keine_Meldung()
    {
        await using var welt = await Kommentarwelt.AnlegenAsync();
        await welt.SetzeStufeAsync(welt.Lese.Entwicklung, welt.Mi, 3);
        var aufgabe = await welt.LegeUebernommeneAufgabeAnAsync("Altlast", Anlage);
        var haken = new Kommentarhaken(NachDemEinfuegen: _ => throw new InvalidOperationException("Abbruch nach dem Einfügen"));

        Assert.ThrowsAsync<InvalidOperationException>(() => welt.NachtragAsync(welt.Mi, aufgabe, "halb", Maerz, haken));

        Assert.That(await welt.AnzahlAsync(), Is.Zero, "kein halber Nachtrag");
        Assert.That(welt.Meldungen(), Is.Empty);
        Kommentarwelt.Angehaengt(await welt.NachtragAsync(welt.Mi, aufgabe, "ganz", Maerz));
        Assert.That(await welt.AnzahlAsync(), Is.EqualTo(1), "Positivkontrolle");
    }
}
