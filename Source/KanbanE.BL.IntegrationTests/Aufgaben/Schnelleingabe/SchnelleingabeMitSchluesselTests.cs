using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Aufgaben;
using KanbanE.BL.Aufgaben.Schnelleingabe;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Klassenvorgabe;
using Serilog.Core;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Schnelleingabe;

// Angriffsmatrix I0095 S1 bis S5 (ADR-0104 Entscheidung 10, ADR-0100): Schnelleingabe und `key` am selben Anlegeweg. Ein Treffer des Schlüssels ist ein Lesen: der Rohtext der
// Wiederholung wird weder gedeutet noch nachgeschlagen, keine zweite Nummer, kein Ereignis; ein abgewiesener Erstaufruf hinterlässt keinen Schlüssel.
[TestFixture]
public sealed class SchnelleingabeMitSchluesselTests
{
    private const string Erstaufruf = "Login @jb class:bug";

    // S1: erster Aufruf 201, Wiederholung mit anderem Rohtext, anderen Feldern und anderem Flag-Wert antwortet mit dem gespeicherten Stand.
    [Test]
    public async Task Wenn_der_Schluessel_mit_Schnelleingabe_wiederholt_wird_dann_gilt_der_gespeicherte_Stand_auch_bei_anderem_Rohtext_Feldern_und_Flag()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        var erste = Schnelleingabewelt.Angelegt(await welt.SchnellAsync(Erstaufruf, schluessel: "k4"));
        var vorher = await WeltstandAsync(welt);
        var meldungen = welt.Verteiler.Meldungen.Count;

        var anderesFlag = await welt.LegeAnAsync("Etwas ganz anderes @pk", new Anlagefelder("feature", ["a"], "2030-01-01", ["kd:I0009"], Schnelleingabe: false), ["mi"], schluessel: "k4");
        var anderesWort = await welt.SchnellAsync("Anderes @mi class:feature label:x due:morgen kd:I0008", ["mi"], schluessel: " k4 ");

        foreach (var wiederholung in new[] { anderesFlag, anderesWort })
        {
            var treffer = (Aufgabenanlageergebnis.SchluesselGetroffen)wiederholung;
            Assert.That(treffer.Aufgabe.Id, Is.EqualTo(erste.Id));
            Assert.That(treffer.Aufgabe.Titel, Is.EqualTo("Login"), "der gespeicherte Resttitel");
            Assert.That(treffer.Aufgabe.Zustaendige.AlsListe(), Is.EqualTo(new[] { "jb" }));
            Assert.That(treffer.Aufgabe.Nummer, Is.EqualTo(erste.Nummer), "keine zweite Nummer");
        }

        Assert.That(await WeltstandAsync(welt), Is.EqualTo(vorher), "keine Aufgabe, Nummer, Zeile, Ereignis mehr");
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(meldungen), "kein Ereignis an den Strom");
        Assert.That(await welt.ZeileAsync(erste.Id), Is.EqualTo("Login|1|bug|-|jb|-|-"), "die Karte blieb, wie sie war");
        Assert.That(vorher, Does.StartWith("1|"), "Positivkontrolle: der Erstaufruf hat eine Aufgabe geschrieben");
    }

    [Test]
    public async Task Wenn_derselbe_Rohtext_mit_demselben_Schluessel_wiederholt_wird_dann_ist_es_ein_Treffer_ohne_zweite_Aufgabe()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        var erste = Schnelleingabewelt.Angelegt(await welt.SchnellAsync(Erstaufruf, schluessel: "k4"));
        var vorher = await WeltstandAsync(welt);

        var zweite = await welt.SchnellAsync(Erstaufruf, schluessel: "k4");

        Assert.That(((Aufgabenanlageergebnis.SchluesselGetroffen)zweite).Aufgabe.Id, Is.EqualTo(erste.Id));
        Assert.That(await WeltstandAsync(welt), Is.EqualTo(vorher));
    }

    // S2: die Wiederholung liest nur. Stilllegung, entfernte Klasse und entfernte Anwendung machen sie nicht zu einem 400; es läuft kein Nachschlag und keine Auflösung.
    [Test]
    public async Task Wenn_Person_Klasse_und_Anwendung_vor_der_Wiederholung_wegfallen_dann_bleibt_es_ein_Treffer_ohne_Nachschlag_und_ohne_Aufloesung()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        var erste = Schnelleingabewelt.Angelegt(await welt.SchnellAsync(Erstaufruf, schluessel: "k4"));
        await welt.LegeStillAsync("jb");
        await new KlassenvorgabePflegen(new KlassenRepository(welt.Verbindung), welt.Lese.Welt.Uhr, Logger.None).EntfernenAsync(welt.Superadmin, "bug");
        await new AnwendungsregisterPflegen(new AnwendungRepository(welt.Verbindung), welt.Lese.Welt.Uhr, Logger.None).EntfernenAsync(welt.Superadmin, "kd");
        var vorher = await WeltstandAsync(welt);
        var nachschlaege = 0;

        var ergebnis = await welt.SchnellAsync("Login @jb class:bug kd:I0007", schluessel: "k4", nachDemNachschlag: () =>
        {
            nachschlaege++;
            return Task.CompletedTask;
        });

        Assert.That(((Aufgabenanlageergebnis.SchluesselGetroffen)ergebnis).Aufgabe.Id, Is.EqualTo(erste.Id), "200, nicht 400");
        Assert.That(nachschlaege, Is.Zero, "der Haken nach dem Nachschlagen läuft nie");
        Assert.That(await WeltstandAsync(welt), Is.EqualTo(vorher));
    }

    // Dasselbe als Zähler: eine Wiederholung mit Schnelleingabe sendet genau die Befehle einer Wiederholung ohne Wörter, also keine Abfrage zur Auflösung.
    [Test]
    public async Task Wenn_die_Wiederholung_viele_Woerter_traegt_dann_sendet_sie_genau_die_Befehle_einer_Wiederholung_ohne_Woerter()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        await welt.SchnellAsync(Erstaufruf, schluessel: "k4");
        using var zaehler = new Befehlszaehler(welt.Verbindung);

        var ohneWoerter = await ZaehleAsync(welt, zaehler, () => welt.SchnellAsync("Login", schluessel: "k4"));
        var mitWoertern = await ZaehleAsync(welt, zaehler, () => welt.SchnellAsync("Login @jb @mi class:bug label:ui due:morgen kd:I0007 kd:I0008", schluessel: "k4"));

        Assert.That(mitWoertern, Is.EqualTo(ohneWoerter), "kein Befehl mehr für Personen, Klasse oder Anwendung");
        Assert.That(ohneWoerter, Is.GreaterThan(0), "Positivkontrolle: die Wiederholung liest den gespeicherten Stand");
    }

    // S3: ein abgewiesener Erstaufruf hinterlässt keinen Schlüssel; der korrigierte Aufruf mit demselben Schlüssel legt an (201), er trifft nichts.
    [TestCase("Login @pk")]
    [TestCase("Login label:l1 label:l2 label:l3 label:l4 label:l5 label:l6 label:l7 label:l8 label:l9 label:l10 label:l11 label:l12 label:l13 label:l14 label:l15 label:l16 label:l17 label:l18 label:l19 label:l20 label:l21")]
    public async Task Wenn_der_Erstaufruf_mit_Schluessel_abgewiesen_wird_dann_bleibt_kein_Schluessel_und_der_korrigierte_Aufruf_legt_an(string fehlerhaft)
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        var ohneStand = await WeltstandAsync(welt);

        var abgewiesen = await welt.SchnellAsync(fehlerhaft, schluessel: "k4");
        var klasseUnbekannt = await welt.LegeAnAsync("Login", new Anlagefelder("gibtsnicht"), schluessel: "k4");

        Assert.That(abgewiesen, Is.Not.TypeOf<Aufgabenanlageergebnis.AufgabeAngelegt>().And.Not.TypeOf<Aufgabenanlageergebnis.SchluesselGetroffen>());
        Assert.That(klasseUnbekannt, Is.EqualTo(new Aufgabenanlageergebnis.FeldAbgelehnt(welt.Entwicklung.Id, "klasse.unbekannt")));
        Assert.That(await WeltstandAsync(welt), Is.EqualTo(ohneStand), "nichts, auch kein Schlüssel");

        var korrigiert = await welt.SchnellAsync(Erstaufruf, schluessel: "k4");

        Assert.That(korrigiert, Is.TypeOf<Aufgabenanlageergebnis.AufgabeAngelegt>(), "201, nicht 200");
        Assert.That(Schnelleingabewelt.Angelegt(korrigiert).Schluessel, Is.EqualTo("k4"));
    }

    // S4 (Form gilt auch für die Wiederholung): ein Lesefehler der Felder ist ein Formurteil und kein Treffer, auch bei bekanntem Schlüssel; kein Recht, kein Wert.
    [Test]
    public async Task Wenn_ein_Feld_den_falschen_Typ_hat_dann_ist_es_ein_Formfehler_auch_bei_bekanntem_Schluessel_und_nur_mit_Recht()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        await welt.SchnellAsync(Erstaufruf, schluessel: "k4");
        var vorher = await WeltstandAsync(welt);

        var mitRecht = await welt.LegeAnAsync(Erstaufruf, new Anlagefelder(Schnelleingabe: true, Lesefehler: "anfrage.ungueltig"), schluessel: "k4");
        var ohneRecht = await welt.LegeAnAsync(Erstaufruf, new Anlagefelder(Schnelleingabe: true, Lesefehler: "anfrage.ungueltig"), wer: welt.Jb, schluessel: "k4");

        Assert.That(mitRecht, Is.EqualTo(new Aufgabenanlageergebnis.FeldAbgelehnt(welt.Entwicklung.Id, "anfrage.ungueltig")));
        Assert.That(ohneRecht, Is.TypeOf<Aufgabenanlageergebnis.OhneSichtbaresBoard>(), "Recht vor Wert");
        Assert.That(await WeltstandAsync(welt), Is.EqualTo(vorher));
    }

    // S5: zwanzig gleichzeitige Aufrufe mit einem Schlüssel und Flag: genau eine Anlage, neunzehn Treffer derselben Karte, eine Nummer, kein Absturz.
    [Test]
    public async Task Wenn_zwanzig_Aufrufe_gleichzeitig_mit_einem_Schluessel_und_Flag_kommen_dann_entsteht_genau_eine_Karte_mit_einer_Nummer()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        var vorher = await WeltstandAsync(welt);

        var ergebnisse = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Task.Run(() => welt.SchnellAsync(Erstaufruf, schluessel: "k4"))));

        var angelegt = ergebnisse.OfType<Aufgabenanlageergebnis.AufgabeAngelegt>().ToList();
        var getroffen = ergebnisse.OfType<Aufgabenanlageergebnis.SchluesselGetroffen>().ToList();
        Assert.That(angelegt, Has.Count.EqualTo(1), "genau eine 201");
        Assert.That(getroffen, Has.Count.EqualTo(19), "neunzehn 200");
        Assert.That(getroffen.Select(treffer => treffer.Aufgabe.Id).Distinct(), Is.EqualTo(new[] { angelegt[0].Aufgabe.Id }));
        Assert.That(getroffen.Select(treffer => treffer.Aufgabe.Nummer).Distinct(), Is.EqualTo(new[] { angelegt[0].Aufgabe.Nummer }));
        Assert.That(await WeltstandAsync(welt), Is.Not.EqualTo(vorher), "Positivkontrolle");
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Aufgabe;"), Is.EqualTo(1));
    }

    // Die Vorschau trägt kein `key`: sie liest und schreibt keinen Schlüssel; der erste Anlageaufruf danach ist eine Anlage (201).
    [Test]
    public async Task Wenn_die_Vorschau_vor_dem_Anlegen_laeuft_dann_verbraucht_sie_keinen_Schluessel()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        var vorher = await WeltstandAsync(welt);

        var vorschau = await welt.VorschauAsync(Erstaufruf);
        var nachVorschau = await WeltstandAsync(welt);
        var angelegt = await welt.SchnellAsync(Erstaufruf, schluessel: "k4");

        Assert.That(vorschau, Is.TypeOf<Vorschauergebnis.Bild>());
        Assert.That(nachVorschau, Is.EqualTo(vorher), "Aufgabe, Nummer, Ereignis, Schlüssel unverändert");
        Assert.That(angelegt, Is.TypeOf<Aufgabenanlageergebnis.AufgabeAngelegt>(), "201, kein Treffer");
    }

    // Aufgaben, Nummern, Ereignisse, Plätze, Labels, Herkunft (wie die Welt) und die Schlüsselzeilen.
    private static async Task<string> WeltstandAsync(Schnelleingabewelt welt) =>
        await welt.StandAsync() + "|" + await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeSchluessel;");

    private static async Task<long> ZaehleAsync(Schnelleingabewelt welt, Befehlszaehler zaehler, Func<Task<Aufgabenanlageergebnis>> aufruf)
    {
        var vorher = zaehler.Stand;
        var ergebnis = await aufruf();
        Assert.That(ergebnis, Is.TypeOf<Aufgabenanlageergebnis.SchluesselGetroffen>());
        return zaehler.Stand - vorher;
    }
}
