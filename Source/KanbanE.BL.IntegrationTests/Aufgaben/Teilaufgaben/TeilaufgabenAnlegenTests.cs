using System.Text;
using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Teilaufgaben;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Teilaufgaben;

// B0599, B0601 (R00051 K1–K3; Angriffsmatrix I0104 K2, K3, I1–I4, I8, B1, B3, S1, S2, S6, T1, T3, H3, L1) gegen SQL Server mit aufzeichnendem
// Verteiler und gestellter Uhr; Wettläufe über parallele Aufrufe, Prüfen-dann-Handeln über Haken.
[TestFixture]
public sealed class TeilaufgabenAnlegenTests
{
    [Test]
    public async Task K2_Wenn_mi_zwei_Teilaufgaben_anlegt_dann_stehen_sie_in_Reihenfolge_mit_Stand_1_und_je_Board_eine_Meldung_der_Stand_der_Aufgabe_bleibt()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var standVorher = await welt.StandAsync(welt.Login);

        var a = Teilaufgabenwelt.Eintrag(await welt.LegeAnAsync(welt.Mi, welt.Login, "  A "));
        var b = Teilaufgabenwelt.Eintrag(await welt.LegeAnAsync(welt.Superadmin, welt.Login, "B"));

        Assert.That(a, Is.EqualTo(new Teilaufgabeneintrag(a.Id, "A", false, 1)), "getrimmt, offen, Stand 1");
        Assert.That(await welt.ZeilenAsync(welt.Login), Is.EqualTo(new[] { $"1|{a.Id}|A|0|1", $"2|{b.Id}|B|0|1" }));
        Assert.That(await welt.StandAsync(welt.Login), Is.EqualTo(standVorher), "Version, GeaendertAm, GeaendertVonBenutzerId bleiben (S5)");
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(4), "zwei Anlagen × zwei Boards");
        Assert.That(welt.Meldungen(), Is.All.EndsWith($"|aufgabe.geaendert|{welt.Login}|sichtbar"), "erst nach dem Commit, nur mit der Aufgabe");
        var audit = await Testhilfen.Datenbank.LiesWertAsync(welt.Verbindung,
            $"SELECT CONCAT(AngelegtVonBenutzerId, '|', AngelegtVonPersonId, '|', GeaendertVonBenutzerId) FROM dbo.AufgabeTeilaufgabe WHERE Id = '{a.Id}';");
        Assert.That(audit, Is.EqualTo($"{welt.Mi.Id}|{welt.Mi.EigenePersonId}|{welt.Mi.Id}"), "Person und Benutzer per Primärschlüssel");
    }

    [Test]
    public async Task I1_I2_I3_I8_Wenn_eine_Kennung_wiederholt_wird_dann_gilt_nur_der_gleiche_Text_an_der_eigenen_Aufgabe_als_Wiederholung()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var n = Guid.NewGuid();
        var erste = await welt.LegeAnAsync(welt.Mi, welt.Login, "A", n);
        var wiederholt = await welt.LegeAnAsync(welt.Mi, welt.Login, "A", n);
        var gehakt = await welt.HakeAbAsync(welt.Mi, welt.Login, n);
        var heute = await welt.LegeAnAsync(welt.Mi, welt.Login, " A ", n);

        Assert.That(erste, Is.TypeOf<Teilaufgabenergebnis.Angelegt>());
        Assert.That(wiederholt, Is.EqualTo(new Teilaufgabenergebnis.Unveraendert(new Teilaufgabeneintrag(n, "A", false, 1))));
        Assert.That(gehakt, Is.TypeOf<Teilaufgabenergebnis.Geaendert>());
        Assert.That(heute, Is.EqualTo(new Teilaufgabenergebnis.Unveraendert(new Teilaufgabeneintrag(n, "A", true, 2))), "I8: der heutige Zustand, nichts zurückgesetzt");
        Assert.That(await welt.AnzahlAsync(), Is.EqualTo(1));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(4), "Anlage und Haken × zwei Boards, die Wiederholungen schweigen");
        var anders = await welt.LegeAnAsync(welt.Mi, welt.Login, "a", n);
        var weit = await welt.LegeAnAsync(welt.Mi, welt.Login, "Ａ", n);
        Assert.That(new[] { anders, weit }, Is.All.EqualTo(new Teilaufgabenergebnis.KennungVergeben(new Aufgabenkennung(welt.Login))),
            "I3: ordinal verglichen, nicht in der Spaltenkollation");
        Assert.That(await welt.ReihenfolgeAsync(welt.Login), Is.EqualTo(new[] { "A" }));
    }

    [Test]
    public async Task I3_Wenn_derselbe_Text_in_NFD_und_NFC_kommt_dann_gilt_er_nach_der_Regel_als_gleich()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var n = Guid.NewGuid();
        await welt.LegeAnAsync(welt.Mi, welt.Login, "é", n);

        var zerlegt = await welt.LegeAnAsync(welt.Mi, welt.Login, "é", n);

        Assert.That(zerlegt, Is.TypeOf<Teilaufgabenergebnis.Unveraendert>());
        Assert.That(await welt.AnzahlAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task I1_I2_Wenn_die_Kennung_einer_fremden_Aufgabe_kommt_dann_ist_die_Antwort_unabhaengig_vom_Text_und_die_fremde_Zeile_bleibt()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var g = await welt.LegeAnUndLiesAsync(welt.Superadmin, welt.Gehalt, "G");
        var e = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Zweite, "E");
        var vorherG = await welt.ZeilenAsync(welt.Gehalt);
        var vorherE = await welt.ZeilenAsync(welt.Zweite);
        welt.Verteiler.Meldungen.Clear();

        var antworten = new[]
        {
            await welt.LegeAnAsync(welt.Mi, welt.Login, "G", g), await welt.LegeAnAsync(welt.Mi, welt.Login, "anders", g),
            await welt.LegeAnAsync(welt.Mi, welt.Login, "g", g), await welt.LegeAnAsync(welt.Mi, welt.Login, "E", e)
        };

        Assert.That(antworten, Is.All.EqualTo(new Teilaufgabenergebnis.KennungVergeben(new Aufgabenkennung(welt.Login))), "nie 200 unverändert, nie 500");
        Assert.That(await welt.ZeilenAsync(welt.Gehalt), Is.EqualTo(vorherG));
        Assert.That(await welt.ZeilenAsync(welt.Zweite), Is.EqualTo(vorherE));
        Assert.That(await welt.ZeilenAsync(welt.Login), Is.Empty);
        Assert.That(welt.Meldungen(), Is.Empty);
        Assert.That(await welt.HistorieAsync(welt.Login), Is.Empty);
    }

    [Test]
    public async Task I4_S2_Wenn_zwanzig_gleichzeitig_anlegen_dann_stehen_zwanzig_ohne_Luecke_und_dieselbe_Kennung_gleichzeitig_steht_einmal()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var erste = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "Erste");

        var gleichzeitig = await Task.WhenAll(Enumerable.Range(0, 20).Select(i => welt.LegeAnAsync(welt.Mi, welt.Login, $"P{i}")));
        var n = Guid.NewGuid();
        var doppelt = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => welt.LegeAnAsync(welt.Mi, welt.Login, "D", n)));

        Assert.That(gleichzeitig, Is.All.TypeOf<Teilaufgabenergebnis.Angelegt>());
        var zeilen = await welt.ZeilenAsync(welt.Login);
        Assert.That(zeilen.Select(zeile => zeile.Split('|')[0]), Is.EqualTo(Enumerable.Range(1, 22).Select(zahl => zahl.ToString())), "Positionen 1 bis 22");
        Assert.That(doppelt.Count(ergebnis => ergebnis is Teilaufgabenergebnis.Angelegt), Is.EqualTo(1));
        Assert.That(doppelt.Count(ergebnis => ergebnis is Teilaufgabenergebnis.Unveraendert), Is.EqualTo(7), "nie 2627, nie ein Fehler");
        Assert.That(zeilen.Count(zeile => zeile.EndsWith("|D|0|1", StringComparison.Ordinal)), Is.EqualTo(1));
        Assert.That(zeilen[0], Does.StartWith($"1|{erste}|Erste"));
    }

    [Test]
    public async Task S1_Wenn_die_Aufgabe_100_Teilaufgaben_hat_dann_weist_die_101_ab_und_im_Wettlauf_um_den_letzten_Platz_gewinnt_genau_einer()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        await welt.FuelleAsync(welt.Login, 99);
        await welt.FuelleAsync(welt.Zweite, 100);

        var wettlauf = await Task.WhenAll(Enumerable.Range(0, 6).Select(i => welt.LegeAnAsync(welt.Mi, welt.Login, $"W{i}")));
        var einhunderteins = await welt.LegeAnAsync(welt.Mi, welt.Zweite, "x");

        Assert.That(wettlauf.Count(ergebnis => ergebnis is Teilaufgabenergebnis.Angelegt), Is.EqualTo(1));
        Assert.That(wettlauf.Count(ergebnis => ergebnis is Teilaufgabenergebnis.ZuVieleTeilaufgaben), Is.EqualTo(5));
        Assert.That((await welt.ZeilenAsync(welt.Login)).Length, Is.EqualTo(100));
        Assert.That(einhunderteins, Is.EqualTo(new Teilaufgabenergebnis.ZuVieleTeilaufgaben(new Aufgabenkennung(welt.Zweite))));
        Assert.That((await welt.ZeilenAsync(welt.Zweite)).Length, Is.EqualTo(100));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(2), "nur die eine Anlage meldet, an beiden Boards von Login");
    }

    [Test]
    public async Task S1_Wenn_die_zweite_Anlage_die_Sperre_betritt_dann_haengt_sie_belegt_an_ihr_bis_die_erste_committet_und_zaehlt_neu()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        await welt.FuelleAsync(welt.Login, 99);
        var zweite = Task.FromResult<Teilaufgabenergebnis?>(null);
        var haken = new Teilaufgabenhaken(NachDemSperren: async _ =>
        {
            zweite = Task.Run<Teilaufgabenergebnis?>(async () => await welt.LegeAnAsync(welt.Mi, welt.Login, "zweite"));
            await welt.WarteBisEinZugriffAnDerSperreHaengtAsync();
            Assert.That(zweite.IsCompleted, Is.False, "die zweite hängt belegt an der Sperre der Aufgabe, bis die erste committet");
        });

        var erste = await welt.LegeAnAsync(welt.Mi, welt.Login, "erste", haken: haken);

        Assert.That(erste, Is.TypeOf<Teilaufgabenergebnis.Angelegt>());
        Assert.That(await zweite, Is.TypeOf<Teilaufgabenergebnis.ZuVieleTeilaufgaben>(), "nach der ersten zählt die zweite neu: 100 sind voll");
        Assert.That((await welt.ZeilenAsync(welt.Login)).Length, Is.EqualTo(100));
    }

    // H3, Gegenprobe: die Aufgabe stand auch auf einem inzwischen gelöschten Board; gemeldet wird nur an den beiden bestehenden.
    [Test]
    public async Task H3_Wenn_die_Aufgabe_auch_auf_einem_geloeschten_Board_stand_dann_meldet_die_Anlage_nur_an_Entwicklung_und_Personal()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var archiv = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Lese.Welt, "Archiv");
        await welt.Lese.Welt.GewaehreAsync(archiv, welt.Mi, 2);
        await welt.Lese.LegeAuchAufAsync(archiv, "Erledigt", welt.Login);
        await welt.Lese.Welt.LoescheBoardAsync(archiv);
        welt.Verteiler.Meldungen.Clear();

        var ergebnis = await welt.LegeAnAsync(welt.Mi, welt.Login, "A");

        Assert.That(ergebnis, Is.TypeOf<Teilaufgabenergebnis.Angelegt>());
        var boards = welt.Verteiler.Meldungen.Select(meldung => meldung.Ereignis.BoardId).Order().ToArray();
        Assert.That(boards, Is.EqualTo(new[] { welt.Lese.Entwicklung.Id, welt.Lese.Personal.Id }.Order().ToArray()), "genau eine Meldung je bestehendem Board, keine an Archiv");
        Assert.That(boards, Does.Not.Contain(archiv.Id));
        Assert.That(welt.Meldungen(), Is.All.EndsWith("|sichtbar"));
    }

    [Test]
    public async Task K3_B1_Wenn_mi_an_unsichtbarer_oder_unbekannter_Aufgabe_anlegt_dann_ist_jede_Antwort_gleich_und_nichts_geschieht()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var g = await welt.LegeAnUndLiesAsync(welt.Superadmin, welt.Gehalt, "G");
        await welt.FuelleAsync(welt.Gehalt, 0);
        var archiv = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Lese.Welt, "Archiv");
        await welt.Lese.Welt.GewaehreAsync(archiv, welt.Mi, 2);
        var imArchiv = await welt.Lese.LegeAnAsync(archiv, "Archiviert", "Zu erledigen");
        await welt.Lese.LegeAuchAufAsync(welt.Lese.Personal, "Erledigt", imArchiv);
        await welt.Lese.Welt.LoescheBoardAsync(archiv);
        var ohnePlatz = await welt.Lese.LegeOhnePlatzAnAsync("Ohne Platz");
        welt.Verteiler.Meldungen.Clear();
        var vorher = await welt.ZeilenAsync(welt.Gehalt);

        var antworten = new List<Teilaufgabenergebnis>();
        foreach (var aufgabe in new[] { welt.Gehalt, Guid.NewGuid(), imArchiv, ohnePlatz })
        {
            antworten.Add(await welt.LegeAnAsync(welt.Mi, aufgabe, "x"));
            antworten.Add(await welt.LegeAnAsync(welt.Mi, aufgabe, "G", g));
            antworten.Add(await welt.LegeAnAsync(welt.Mi, aufgabe, "x", Guid.NewGuid()));
        }

        Assert.That(antworten, Is.All.EqualTo(new Teilaufgabenergebnis.AufgabeNichtGefunden()), "nie Recht fehlt, nie 200 unverändert, nie vergeben");
        Assert.That(await welt.ZeilenAsync(welt.Gehalt), Is.EqualTo(vorher));
        Assert.That(await welt.AnzahlAsync(), Is.EqualTo(1));
        Assert.That(welt.Meldungen(), Is.Empty);
        Assert.That(await welt.LegeAnAsync(welt.Superadmin, ohnePlatz, "ohne Board"), Is.TypeOf<Teilaufgabenergebnis.Angelegt>(), "Positivkontrolle: sa darf");
        Assert.That(welt.Meldungen(), Is.Empty, "ohne Board keine Meldung");
    }

    [Test]
    public async Task B3_Wenn_jb_ohne_Recht_anlegt_dann_kommt_Recht_fehlt_vor_jeder_anderen_Abweisung_und_nichts_geschieht()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var a = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");
        await welt.FuelleAsync(welt.Zweite, 100);
        welt.Verteiler.Meldungen.Clear();

        var antworten = new[]
        {
            await welt.LegeAnAsync(welt.Jb, welt.Login, "x"), await welt.LegeAnAsync(welt.Jb, welt.Login, "A", a), await welt.LegeAnAsync(welt.Jb, welt.Login, "x", a),
            await welt.LegeAnAsync(welt.Jb, welt.Zweite, "x"), await welt.HakeAbAsync(welt.Jb, welt.Login, a), await welt.HakeAbAsync(welt.Jb, welt.Login, Guid.NewGuid())
        };

        Assert.That(antworten, Is.All.TypeOf<Teilaufgabenergebnis.OhneBearbeitungsrecht>());
        Assert.That(antworten[0], Is.EqualTo(new Teilaufgabenergebnis.OhneBearbeitungsrecht(new Aufgabenkennung(welt.Login))));
        Assert.That(antworten[3], Is.EqualTo(new Teilaufgabenergebnis.OhneBearbeitungsrecht(new Aufgabenkennung(welt.Zweite))), "vor „zu viele“");
        Assert.That(await welt.ReihenfolgeAsync(welt.Login), Is.EqualTo(new[] { "A" }));
        Assert.That(welt.Meldungen(), Is.Empty);
        Assert.That(await welt.LegeAnAsync(welt.Jb, welt.Login, ""), Is.TypeOf<Teilaufgabenergebnis.TextUngueltig>(), "E1: jb sieht die Aufgabe, ein ungültiger Text ist 400");
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase("\u200b")]
    [TestCase("a\nb")]
    [TestCase("a\u2028b")]
    [TestCase("a\u0000b")]
    [TestCase("a\u202eb")]
    [TestCase("a\u2066b")]
    [TestCase("hohes-Surrogat")]
    [TestCase("tiefes-Surrogat")]
    [TestCase(null)]
    public async Task T1_Wenn_der_Text_ungueltig_ist_dann_wird_abgewiesen_und_nichts_geschrieben(string? text)
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();

        var ergebnis = await welt.LegeAnAsync(welt.Mi, welt.Login, Ungueltigertext(text));

        Assert.That(ergebnis, Is.EqualTo(new Teilaufgabenergebnis.TextUngueltig()));
        Assert.That(await welt.AnzahlAsync(), Is.Zero);
        Assert.That(welt.Meldungen(), Is.Empty);
        Assert.That(await welt.LegeAnAsync(welt.Mi, welt.Login, "a"), Is.TypeOf<Teilaufgabenergebnis.Angelegt>(), "Positivkontrolle");
    }

    [Test]
    public async Task T3_K5_Wenn_der_Text_500_Codepunkte_ausserhalb_der_Grundebene_hat_dann_wird_er_unabgeschnitten_gespeichert_und_501_abgewiesen()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var fuenfhundert = string.Concat(Enumerable.Repeat("😀", 500));

        var gespeichert = Teilaufgabenwelt.Eintrag(await welt.LegeAnAsync(welt.Mi, welt.Login, fuenfhundert));
        var zuLang = await welt.LegeAnAsync(welt.Mi, welt.Login, fuenfhundert + "😀");
        var spitzen = Teilaufgabenwelt.Eintrag(await welt.LegeAnAsync(welt.Mi, welt.Login, new string('<', 500)));
        var anfuehrung = Teilaufgabenwelt.Eintrag(await welt.LegeAnAsync(welt.Mi, welt.Login, new string('"', 500)));

        Assert.That(gespeichert.Text, Is.EqualTo(fuenfhundert));
        Assert.That((await welt.ReihenfolgeAsync(welt.Login))[0], Is.EqualTo(fuenfhundert));
        Assert.That(zuLang, Is.TypeOf<Teilaufgabenergebnis.TextUngueltig>());
        Assert.That(spitzen.Text, Has.Length.EqualTo(500));
        Assert.That(anfuehrung.Text, Has.Length.EqualTo(500));
        var historie = await welt.HistorieAsync(welt.Login);
        Assert.That(historie, Has.Length.EqualTo(3));
        Assert.That(historie.Select(zeile => System.Text.Json.JsonDocument.Parse(zeile.Split('|')[2])), Is.All.Not.Null, "gültiges JSON");
    }

    [Test]
    public async Task S6_Wenn_ein_Haken_nach_dem_Einfuegen_wirft_dann_bleibt_nichts_stehen_und_nichts_wird_gemeldet()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var haken = new Teilaufgabenhaken(NachDemSchreiben: _ => throw new InvalidOperationException("Haken"));

        Assert.ThrowsAsync<InvalidOperationException>(() => welt.LegeAnAsync(welt.Mi, welt.Login, "A", haken: haken));

        Assert.That(await welt.AnzahlAsync(), Is.Zero);
        Assert.That(await welt.HistorieAsync(welt.Login), Is.Empty);
        Assert.That(welt.Meldungen(), Is.Empty);
        Assert.That(await welt.LegeAnAsync(welt.Mi, welt.Login, "A"), Is.TypeOf<Teilaufgabenergebnis.Angelegt>(), "Positivkontrolle");
    }

    [Test]
    public async Task L1_Wenn_die_Aufgabe_0_1_oder_100_Teilaufgaben_traegt_dann_kostet_das_Lesen_gleich_viele_Abfragen_und_die_Liste_hat_Reihenfolge_und_Felder()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var leer = await welt.LiesAsync(welt.Jb, welt.Login);
        var a = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        await welt.HakeAbAsync(welt.Mi, welt.Login, b);
        var zwei = await welt.LiesAsync(welt.Jb, welt.Login);
        await welt.FuelleAsync(welt.Zweite, 100);
        var hundert = await welt.LiesAsync(welt.Mi, welt.Zweite);

        var abfragen = new[] { leer, zwei, hundert }.Select(ergebnis => Aufgabenlesewelt.Mass(ergebnis).Abfragen).ToArray();
        Assert.That(abfragen, Is.All.EqualTo(abfragen[0]), "eine feste Zahl von Abfragen");
        Assert.That(abfragen[0], Is.EqualTo(9), "Sichtbarkeit, Kopf, Zuständige, Felder, Herkunft, Commits, Signale, Teilaufgaben, Abhängigkeiten (I0109, eine gemeinsame Abfrage für alle drei Sichten)");
        Assert.That(Aufgabenlesewelt.Gelesen(leer).Teilaufgaben.Teilaufgabenanzahl, Is.Zero);
        Assert.That(Eintraege(Aufgabenlesewelt.Gelesen(zwei).Teilaufgaben),
            Is.EqualTo(new[] { new Teilaufgabeneintrag(a, "A", false, 1), new Teilaufgabeneintrag(b, "B", true, 2) }));
        Assert.That(Aufgabenlesewelt.Gelesen(hundert).Teilaufgaben.Teilaufgabenanzahl, Is.EqualTo(100));
    }

    // Einzelne Ersatzzeichen überleben die Übergabe der Testfälle an den Testlauf nicht (sie würden zu U+FFFD): darum stehen sie als Name.
    private static string? Ungueltigertext(string? name) => name switch
    {
        "hohes-Surrogat" => new string((char)0xD83D, 1),
        "tiefes-Surrogat" => "a" + new string((char)0xDE00, 1),
        _ => name
    };

    private static List<Teilaufgabeneintrag> Eintraege(Teilaufgabenliste liste)
    {
        var eintraege = new List<Teilaufgabeneintrag>();
        foreach (var eintrag in liste)
        {
            eintraege.Add(eintrag);
        }

        return eintraege;
    }
}
