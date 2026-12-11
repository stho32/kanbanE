using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Teilaufgaben;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Teilaufgaben;

// B0936 und B0859 (R00088 K8; Angriffsmatrix I0229 H1, W1–W7, M4, M5, M14, M21): `neueAufgabeId` im Wert von `teilaufgabe.entfernt` ohne `position`, und die
// Weigerung beim Wiederherstellen. Die Verlaufszeile mit der Kennung der neuen Aufgabe stellt hier der Entfernen-Schritt her; der Weg über das Ausgliedern
// selbst steht in TeilaufgabeAusgliedernTests.
[TestFixture]
public sealed class TeilaufgabenAusgegliedertTests
{
    [Test]
    public async Task B0936_Wenn_der_Entfernen_Schritt_eine_Kennung_der_neuen_Aufgabe_bekommt_dann_nennt_der_Wert_sie_ohne_position_und_ohne_sie_bleibt_er_wie_heute()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var a = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        var c = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "C");
        var neu = Guid.NewGuid();

        await EntferneImSchrittAsync(welt, welt.Login, b, neu);
        await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(c, 1)]);

        var entfernt = (await welt.HistorieAsync(welt.Login)).Where(zeile => zeile.StartsWith("teilaufgabe.entfernt|", StringComparison.Ordinal)).ToArray();
        Assert.That(entfernt, Is.EqualTo(new[]
        {
            $"teilaufgabe.entfernt|{{\"teilaufgabeId\":\"{b}\",\"text\":\"B\",\"erledigt\":false,\"version\":1,\"nach\":\"{a}\",\"neueAufgabeId\":\"{neu}\"}}|-|{welt.Mi.Id}|{welt.Mi.EigenePersonId}",
            $"teilaufgabe.entfernt|{{\"teilaufgabeId\":\"{c}\",\"text\":\"C\",\"erledigt\":false,\"version\":1,\"nach\":\"{a}\"}}|-|{welt.Mi.Id}|{welt.Mi.EigenePersonId}"
        }), "mit Kennung der neuen Aufgabe zusätzlich das Feld, ohne sie byte-gleich zu heute");
        Assert.That(string.Concat(entfernt), Does.Not.Contain("position").IgnoreCase.And.Not.Contain("index").And.Not.Contain("kuerzel"));
    }

    [Test]
    public async Task B0859_K8_W1_Wenn_B_ausgegliedert_ist_dann_ist_das_Wiederherstellen_ein_Konflikt_und_schreibt_nichts_waehrend_eine_nur_entfernte_Kennung_zurueckkommt()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var a = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        var c = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "C");
        await EntferneImSchrittAsync(welt, welt.Login, b, Guid.NewGuid());
        await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(c, 1)]);
        welt.Verteiler.Meldungen.Clear();
        var vorher = await welt.GesamtstandAsync();

        var ausgegliedert = await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [b]);

        Assert.That(ausgegliedert, Is.EqualTo(new Teilaufgabenergebnis.Ausgegliedert(new Aufgabenkennung(welt.Login))));
        Assert.That(await welt.GesamtstandAsync(), Is.EqualTo(vorher), "keine Zeile, kein Ereignis");
        Assert.That(welt.Meldungen(), Is.Empty);
        Assert.That(await welt.ReihenfolgeAsync(welt.Login), Is.EqualTo(new[] { "A" }), "keine Duplikat-Teilaufgabe");
        Assert.That(await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [c]), Is.TypeOf<Teilaufgabenergebnis.Wiederhergestellt>(), "Positivkontrolle: die nur entfernte kommt zurück");
        _ = a;
    }

    [TestCase("bc")]
    [TestCase("cb")]
    public async Task B0859_W2_Wenn_eine_Mischung_aus_ausgegliedert_und_nur_entfernt_kommt_dann_gilt_die_ganze_Anfrage_nicht_in_jeder_Reihenfolge(string reihenfolge)
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        var c = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "C");
        await EntferneImSchrittAsync(welt, welt.Login, b, Guid.NewGuid());
        await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(c, 1)]);
        var vorher = await welt.GesamtstandAsync();
        var kennungen = reihenfolge.Select(zeichen => zeichen == 'b' ? b : c).ToArray();

        var ergebnis = await welt.StelleWiederHerAsync(welt.Mi, welt.Login, kennungen);

        Assert.That(ergebnis, Is.TypeOf<Teilaufgabenergebnis.Ausgegliedert>());
        Assert.That(await welt.GesamtstandAsync(), Is.EqualTo(vorher), "auch c bleibt entfernt");
    }

    [Test]
    public async Task B0859_W2_W3_Wenn_eine_unbekannte_oder_fremde_Kennung_dabei_ist_dann_kommt_404_vor_dem_409_und_fremd_gleicht_unbekannt()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        var e = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Zweite, "E");
        await EntferneImSchrittAsync(welt, welt.Login, b, Guid.NewGuid());
        var vorher = await welt.GesamtstandAsync();
        var erwartet = new Teilaufgabenergebnis.TeilaufgabeNichtGefunden(new Aufgabenkennung(welt.Login));

        var mitUnbekannter = await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [b, Guid.NewGuid()]);
        var mitFremder = await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [b, e]);
        var anAndererAufgabe = await welt.StelleWiederHerAsync(welt.Mi, welt.Zweite, [b]);
        var unbekanntAnAndererAufgabe = await welt.StelleWiederHerAsync(welt.Mi, welt.Zweite, [Guid.NewGuid()]);

        Assert.That(mitUnbekannter, Is.EqualTo(erwartet));
        Assert.That(mitFremder, Is.EqualTo(erwartet), "404 vor 409: alle Kennungen vor jedem Zustand");
        var erwartetAnZweite = new Teilaufgabenergebnis.TeilaufgabeNichtGefunden(new Aufgabenkennung(welt.Zweite));
        Assert.That(anAndererAufgabe, Is.EqualTo(erwartetAnZweite), "der Grund erscheint nur an dieser Aufgabe");
        Assert.That(unbekanntAnAndererAufgabe, Is.EqualTo(erwartetAnZweite), "fremd gleicht unbekannt");
        Assert.That(await welt.GesamtstandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task B0859_W4_Wenn_B_nach_dem_Ausgliedern_weitere_Entfernungen_folgen_dann_entscheidet_die_juengste_Zeile_je_Kennung()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var x = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "X");
        var y = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "Y");
        var z = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "Z");
        await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(x, 1)]);
        await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [x]);
        await EntferneImSchrittAsync(welt, welt.Login, x, Guid.NewGuid());
        await EntferneImSchrittAsync(welt, welt.Login, y, Guid.NewGuid());
        await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(z, 1)]);

        Assert.That(await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [x]), Is.TypeOf<Teilaufgabenergebnis.Ausgegliedert>(), "x: die jüngste Zeile trägt die Kennung");
        Assert.That(await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [y]), Is.TypeOf<Teilaufgabenergebnis.Ausgegliedert>(), "y: weitere Entfernungen danach ändern nichts");
        Assert.That(await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [z]), Is.TypeOf<Teilaufgabenergebnis.Wiederhergestellt>());
    }

    [Test]
    public async Task B0859_W4_Wenn_die_juengste_Zeile_keine_Kennung_traegt_obwohl_eine_aeltere_sie_trug_dann_ist_die_Teilaufgabe_wiederherstellbar()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var a = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");
        var b = Guid.NewGuid();
        await welt.SchreibeEreignisAsync(welt.Login, "teilaufgabe.entfernt", new { teilaufgabeId = b, text = "B", erledigt = false, version = 1, nach = a, neueAufgabeId = Guid.NewGuid() });
        await welt.SchreibeEreignisAsync(welt.Login, "teilaufgabe.entfernt", new { teilaufgabeId = b, text = "B", erledigt = false, version = 2, nach = a });

        var ergebnis = await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [b]);

        Assert.That(ergebnis, Is.TypeOf<Teilaufgabenergebnis.Wiederhergestellt>(), "M21: die jüngste Zeile entscheidet, nicht die erste");
    }

    [Test]
    public async Task B0859_W5_Wenn_der_Text_die_Zeichenfolge_neueAufgabeId_traegt_dann_kann_er_die_Erkennung_weder_ausloesen_noch_umgehen()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var fremdeNeue = Guid.NewGuid();
        var einschleusung = $"x\",\"neueAufgabeId\":\"{fremdeNeue}\",\"y\":\"";
        var normal = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, einschleusung);
        var ausgegliedert = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "neueAufgabeId " + einschleusung);
        await welt.EntferneAsync(welt.Mi, welt.Login, [Teilaufgabenwelt.Wunsch(normal, 1)]);
        await EntferneImSchrittAsync(welt, welt.Login, ausgegliedert, Guid.NewGuid());

        var nachNormal = await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [normal]);
        var nachAusgegliedert = await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [ausgegliedert]);

        Assert.That(nachNormal, Is.TypeOf<Teilaufgabenergebnis.Wiederhergestellt>(), "ein Text im Verlauf löst die Weigerung nicht aus");
        Assert.That(await welt.ReihenfolgeAsync(welt.Login), Is.EqualTo(new[] { einschleusung }), "byte-gleich");
        Assert.That(nachAusgegliedert, Is.TypeOf<Teilaufgabenergebnis.Ausgegliedert>(), "und umgeht sie nicht");
    }

    [TestCase("\"x\"")]
    [TestCase("5")]
    [TestCase("{\"a\":1}")]
    [TestCase("null")]
    [TestCase("\"{00000000-0000-0000-0000-000000000001}\"")]
    public async Task B0859_W7_Wenn_der_Wert_neueAufgabeId_keine_Kennung_ist_dann_gilt_die_Teilaufgabe_nicht_als_ausgegliedert(string wert)
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var a = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "A");
        var b = Guid.NewGuid();
        await welt.SchreibeEreignisAsync(welt.Login, "teilaufgabe.entfernt",
            System.Text.Json.JsonDocument.Parse($"{{\"teilaufgabeId\":\"{b}\",\"text\":\"B\",\"erledigt\":false,\"version\":1,\"nach\":\"{a}\",\"neueAufgabeId\":{wert}}}").RootElement);

        var ergebnis = await welt.StelleWiederHerAsync(welt.Mi, welt.Login, [b]);

        Assert.That(ergebnis, Is.TypeOf<Teilaufgabenergebnis.Wiederhergestellt>(), "der Verlauf ist Quelle, nie Befehl");
    }

    [Test]
    public async Task B0859_W6_Wenn_B_ausgegliedert_ist_dann_bleibt_die_Kennung_fuer_die_Anlage_vergeben()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        await EntferneImSchrittAsync(welt, welt.Login, b, Guid.NewGuid());
        var vorher = await welt.GesamtstandAsync();

        var ergebnis = await welt.LegeAnAsync(welt.Mi, welt.Login, "B", b);

        Assert.That(ergebnis, Is.EqualTo(new Teilaufgabenergebnis.KennungVergeben(new Aufgabenkennung(welt.Login))));
        Assert.That(await welt.GesamtstandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task B0859_H1_Wenn_ein_Wert_mit_neueAufgabeId_gelesen_wird_dann_traegt_die_Spur_die_Kennung()
    {
        await using var welt = await Teilaufgabenwelt.AnlegenAsync();
        var b = await welt.LegeAnUndLiesAsync(welt.Mi, welt.Login, "B");
        var neu = Guid.NewGuid();
        await EntferneImSchrittAsync(welt, welt.Login, b, neu);

        var spuren = await new SqlZugriff().MitVerbindungAsync(welt.Verbindung, sql => sql.InTransaktionAsync(tx =>
            new TeilaufgabenRepository().LiesJuengsteEntfernungenAsync(tx, welt.Login, [b], CancellationToken.None), CancellationToken.None), CancellationToken.None);

        Assert.That(spuren[b].NeueAufgabeId, Is.EqualTo(neu));
    }

    // Der Entfernen-Schritt in einer eigenen Transaktion, wie das Ausgliedern ihn nach Sperre und Prüfung ruft.
    private static Task EntferneImSchrittAsync(Teilaufgabenwelt welt, Guid aufgabe, Guid teilaufgabe, Guid neueAufgabe) =>
        new SqlZugriff().MitVerbindungAsync(welt.Verbindung, sql => sql.InTransaktionAsync(async tx =>
        {
            var zeilen = await new TeilaufgabenRepository().LiesAlleDerAufgabeAsync(tx, aufgabe, CancellationToken.None);
            var plan = Entfernungsplan.Plane(zeilen, [Teilaufgabenwelt.Wunsch(teilaufgabe)], neueAufgabe);
            Assert.That(plan.Abweisung, Is.Null);
            await new Teilaufgabentransaktion(welt.Verbindung, Teilaufgabenhaken.Keine)
                .EntferneSchrittAsync(tx, welt.Mi, new Aufgabenkennung(aufgabe), plan, Teilaufgabenwelt.Zehn, CancellationToken.None);
            return 0;
        }, CancellationToken.None), CancellationToken.None);
}
