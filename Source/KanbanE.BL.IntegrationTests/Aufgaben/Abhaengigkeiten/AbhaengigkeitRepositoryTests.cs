using KanbanE.BL.Aufgaben.Abhaengigkeiten;
using KanbanE.BL.Tests.Aufgaben.Abhaengigkeiten;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Abhaengigkeiten;

// B1786 (R00166 K4, K5, K9; Angriffsmatrix I0109 Z41 bis Z46, W9 bis W13, W19): der Stapel der Ablage gegen eine echte Datenbank.
[TestFixture]
public sealed class AbhaengigkeitRepositoryTests
{
    private const Abhaengigkeitsart Braucht = Abhaengigkeitsart.Braucht;
    private const Abhaengigkeitsart Verwandt = Abhaengigkeitsart.Verwandt;
    private const Abhaengigkeitsrichtung Setzen = Abhaengigkeitsrichtung.Setzen;
    private const Abhaengigkeitsrichtung Entfernen = Abhaengigkeitsrichtung.Entfernen;

    [Test]
    public async Task Wenn_braucht_gesetzt_und_wiederholt_wird_dann_gilt_es_einmal_und_die_Wiederholung_ist_unveraendert()
    {
        await using var welt = await Abhaengigkeitswelt.AnlegenAsync();
        var a = await welt.LegeAufgabenAnAsync(2);

        var erstes = await welt.SchreibeAsync(Braucht, Setzen, a[0], a[1]);
        var zweites = await welt.SchreibeAsync(Braucht, Setzen, a[0], a[1]);

        Assert.That(erstes.Ergebnis.Ausgang, Is.EqualTo(Stapelausgang.Gesetzt));
        Assert.That(zweites.Ergebnis.Ausgang, Is.EqualTo(Stapelausgang.Unveraendert));
        Assert.That(await welt.ZaehleBrauchtAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_braucht_entfernt_wird_dann_ist_die_Kante_weg_und_ein_zweites_Entfernen_unveraendert()
    {
        await using var welt = await Abhaengigkeitswelt.AnlegenAsync();
        var a = await welt.LegeAufgabenAnAsync(2);
        await welt.SchreibeAsync(Braucht, Setzen, a[0], a[1]);

        var entfernt = await welt.SchreibeAsync(Braucht, Entfernen, a[0], a[1]);
        var nochmal = await welt.SchreibeAsync(Braucht, Entfernen, a[0], a[1]);

        Assert.That(entfernt.Ergebnis.Ausgang, Is.EqualTo(Stapelausgang.Entfernt));
        Assert.That(nochmal.Ergebnis.Ausgang, Is.EqualTo(Stapelausgang.Unveraendert));
        Assert.That(await welt.ZaehleBrauchtAsync(), Is.Zero);
    }

    [Test]
    public async Task Wenn_verwandt_in_beiden_Richtungen_gesetzt_wird_dann_gilt_eine_Kante()
    {
        await using var welt = await Abhaengigkeitswelt.AnlegenAsync();
        var a = await welt.LegeAufgabenAnAsync(2);

        var hin = await welt.SchreibeAsync(Verwandt, Setzen, a[0], a[1]);
        var zurueck = await welt.SchreibeAsync(Verwandt, Setzen, a[1], a[0]);
        var entfernt = await welt.SchreibeAsync(Verwandt, Entfernen, a[1], a[0]);

        Assert.That(hin.Ergebnis.Ausgang, Is.EqualTo(Stapelausgang.Gesetzt));
        Assert.That(zurueck.Ergebnis.Ausgang, Is.EqualTo(Stapelausgang.Unveraendert), "die Gegenrichtung ist dieselbe Kante");
        Assert.That(entfernt.Ergebnis.Ausgang, Is.EqualTo(Stapelausgang.Entfernt));
        Assert.That(await welt.ZaehleVerwandtAsync(), Is.Zero);
    }

    [Test]
    public async Task Wenn_eine_Aufgabe_nicht_besteht_dann_ist_es_nicht_gefunden_und_nichts_geschrieben()
    {
        await using var welt = await Abhaengigkeitswelt.AnlegenAsync();
        var a = await welt.LegeAufgabenAnAsync(1);

        var ergebnis = await welt.SchreibeAsync(Braucht, Setzen, a[0], Guid.NewGuid());

        Assert.That(ergebnis.Ergebnis.Ausgang, Is.EqualTo(Stapelausgang.NichtGefunden));
        Assert.That(await welt.ZaehleBrauchtAsync(), Is.Zero);
    }

    [Test]
    public async Task Wenn_ein_Kreis_entstuende_dann_wird_er_abgewiesen_und_nichts_geschrieben()
    {
        await using var welt = await Abhaengigkeitswelt.AnlegenAsync();
        var a = await welt.LegeAufgabenAnAsync(3);
        await welt.LegeKantenAnAsync(Graphmuster.Kette(2), a);

        var kreis = await welt.SchreibeAsync(Braucht, Setzen, a[2], a[0]);

        Assert.That(kreis.Ergebnis.Ausgang, Is.EqualTo(Stapelausgang.Kreis));
        Assert.That(await welt.ZaehleBrauchtAsync(), Is.EqualTo(2));
        Assert.That(await welt.GraphIstKreisfreiAsync());
    }

    [Test]
    public async Task Wenn_ein_Vorgaenger_21_waere_dann_ist_es_zu_viele_und_der_20ste_gelingt()
    {
        await using var welt = await Abhaengigkeitswelt.AnlegenAsync();
        var a = await welt.LegeAufgabenAnAsync(22);
        for (var i = 1; i <= 19; i++)
        {
            await welt.SchreibeAsync(Braucht, Setzen, a[0], a[i]);
        }

        var zwanzigster = await welt.SchreibeAsync(Braucht, Setzen, a[0], a[20]);
        var einundzwanzigster = await welt.SchreibeAsync(Braucht, Setzen, a[0], a[21]);
        var wiederholung = await welt.SchreibeAsync(Braucht, Setzen, a[0], a[20]);

        Assert.That(zwanzigster.Ergebnis.Ausgang, Is.EqualTo(Stapelausgang.Gesetzt));
        Assert.That(einundzwanzigster.Ergebnis.Ausgang, Is.EqualTo(Stapelausgang.ZuViele));
        Assert.That(wiederholung.Ergebnis.Ausgang, Is.EqualTo(Stapelausgang.Unveraendert), "die Wiederholung geht vor der Grenze durch");
        Assert.That(await welt.ZaehleBrauchtAsync(), Is.EqualTo(20));
    }

    [Test]
    public async Task Wenn_ein_Vorgaenger_201_Nachfolger_haette_dann_ist_es_ziel_voll()
    {
        await using var welt = await Abhaengigkeitswelt.AnlegenAsync();
        var a = await welt.LegeAufgabenAnAsync(202);
        for (var i = 1; i <= 200; i++)
        {
            await welt.SchreibeAsync(Braucht, Setzen, a[i], a[0]);
        }

        var ueber = await welt.SchreibeAsync(Braucht, Setzen, a[201], a[0]);

        Assert.That(ueber.Ergebnis.Ausgang, Is.EqualTo(Stapelausgang.ZielVoll));
        Assert.That(await welt.ZaehleBrauchtAsync(), Is.EqualTo(200));
    }

    [Test]
    public async Task Wenn_eine_Aufgabe_51_Verwandte_haette_dann_ist_es_zu_viele_oder_ziel_voll()
    {
        await using var welt = await Abhaengigkeitswelt.AnlegenAsync();
        var a = await welt.LegeAufgabenAnAsync(53);
        for (var i = 1; i <= 50; i++)
        {
            await welt.SchreibeAsync(Verwandt, Setzen, a[0], a[i]);
        }

        var vomPfad = await welt.SchreibeAsync(Verwandt, Setzen, a[0], a[51]);
        var vomZiel = await welt.SchreibeAsync(Verwandt, Setzen, a[52], a[0]);

        Assert.That(vomPfad.Ergebnis.Ausgang, Is.EqualTo(Stapelausgang.ZuViele));
        Assert.That(vomZiel.Ergebnis.Ausgang, Is.EqualTo(Stapelausgang.ZielVoll));
        Assert.That(await welt.ZaehleVerwandtAsync(), Is.EqualTo(50));
    }

    [TestCase("Kette", 1)]
    [TestCase("Raute", 2)]
    [TestCase("Baum2000", 3)]
    [TestCase("Baum2001", 4)]
    [TestCase("Ebenen100", 5)]
    [TestCase("Ebenen101", 6)]
    public async Task Wenn_Stapel_und_Orakel_denselben_Graphen_pruefen_dann_sind_Befund_und_Zaehler_gleich(string muster, int _)
    {
        var graph = muster switch
        {
            "Kette" => Graphmuster.Kette(5),
            "Raute" => Graphmuster.Raute(30),
            "Baum2000" => Graphmuster.Baum(2000, breite: 20),
            "Baum2001" => Graphmuster.Baum(2001, breite: 20),
            "Ebenen100" => Graphmuster.Kette(100),
            _ => Graphmuster.Kette(101)
        };
        await using var welt = await Abhaengigkeitswelt.AnlegenAsync();
        var aufgaben = await welt.LegeAufgabenAnAsync(graph.Knoten + 1);
        await welt.LegeKantenAnAsync(graph, aufgaben);
        var vorgaenger = graph.Vorgaenger;
        Func<IReadOnlyList<int>, IReadOnlyList<int>> holer = ebene => [.. ebene.SelectMany(knoten => vorgaenger[knoten])];

        // Das Ziel A ist der letzte Knoten (erreichbar: Kreis oder Deckel) oder die ungebundene Zusatzaufgabe (frei oder Deckel). Die Kante „A braucht B“ mit B = Knoten 0.
        foreach (var ziel in new[] { graph.Knoten - 1, graph.Knoten })
        {
            var erwartet = Kreisorakel.Suche(holer, start: 0, ziel, Abhaengigkeitsgrenzen.HoechsteBesuchte, Abhaengigkeitsgrenzen.HoechsteEbenen);

            var tatsaechlich = await welt.SchreibeAsync(Braucht, Setzen, aufgaben[ziel], aufgaben[0]);

            var ausgang = erwartet.Befund switch
            {
                Kreisbefund.Kreis => Stapelausgang.Kreis,
                Kreisbefund.Deckel => Stapelausgang.ZuVerzweigt,
                _ => Stapelausgang.Gesetzt
            };
            Assert.That(tatsaechlich.Ergebnis.Ausgang, Is.EqualTo(ausgang), $"{muster}: Ziel {ziel}");
            Assert.That((tatsaechlich.Ergebnis.Besucht, tatsaechlich.Ergebnis.Ebenen), Is.EqualTo((erwartet.Besucht, erwartet.Ebenen)), $"{muster}: Zähler, Ziel {ziel}");
            Assert.That(await welt.GraphIstKreisfreiAsync(), $"{muster}: der Graph bleibt kreisfrei");
            if (ausgang == Stapelausgang.Gesetzt)
            {
                await welt.SchreibeAsync(Braucht, Entfernen, aufgaben[ziel], aufgaben[0]);
            }
        }
    }

    [Test]
    public async Task Wenn_der_Stapel_prueft_dann_braucht_er_hoechstens_eine_Rundreise_und_liest_die_Kanten_einmal()
    {
        await using var welt = await Abhaengigkeitswelt.AnlegenAsync();
        var graph = Graphmuster.Raute(30);
        var aufgaben = await welt.LegeAufgabenAnAsync(graph.Knoten + 1);
        await welt.LegeKantenAnAsync(graph, aufgaben);

        var ergebnis = await welt.SchreibeAsync(Braucht, Setzen, aufgaben[graph.Knoten], aufgaben[0]);

        Assert.That(ergebnis.Ergebnis.Ausgang, Is.EqualTo(Stapelausgang.Gesetzt));
        Assert.That(ergebnis.RundreisenDesStapels, Is.LessThanOrEqualTo(4), "ein Stapel, keine Rundreise je Ebene");
        Assert.That(ergebnis.Ergebnis.Kanten, Is.EqualTo(graph.Kanten.Count), "jede Kantenzeile genau einmal geholt, nicht je Pfad");
    }

    [Test]
    public async Task Wenn_ein_anderer_das_Schloss_haelt_dann_wartet_der_Stapel_und_setzt_nach_der_Freigabe_fort()
    {
        await using var welt = await Abhaengigkeitswelt.AnlegenAsync();
        var a = await welt.LegeAufgabenAnAsync(3);
        await using var halter = await Fremdhalter.HaeltAsync(welt.Verbindung);

        var warteschreiber = welt.SchreibeAsync(Braucht, Setzen, a[0], a[1]);
        await welt.WarteBisWartendeAsync(1, TimeSpan.FromSeconds(10));
        Assert.That(warteschreiber.IsCompleted, Is.False, "der Stapel wartet auf das Schloss");
        await halter.GibFreiAsync();
        var ergebnis = await warteschreiber;

        Assert.That(ergebnis.Ergebnis.Ausgang, Is.EqualTo(Stapelausgang.Gesetzt));
    }

    [Test]
    public async Task Wenn_der_Fremdhalter_eine_Kante_schreibt_dann_sieht_der_wartende_Stapel_sie_und_weist_den_Kreis_ab()
    {
        await using var welt = await Abhaengigkeitswelt.AnlegenAsync();
        var a = await welt.LegeAufgabenAnAsync(2);
        await using var halter = await Fremdhalter.HaeltAsync(welt.Verbindung);

        // Der Fremdhalter schreibt „0 braucht 1“, der wartende Stapel will „1 braucht 0“: nach der Freigabe muss er die neue Kante sehen (W9/W19: kein veralteter Stand).
        var warteschreiber = welt.SchreibeAsync(Braucht, Setzen, a[1], a[0]);
        await welt.WarteBisWartendeAsync(1, TimeSpan.FromSeconds(10));
        await halter.SchreibeBrauchtAsync(a[0], a[1]);
        await halter.GibFreiAsync();
        var ergebnis = await warteschreiber;

        Assert.That(ergebnis.Ergebnis.Ausgang, Is.EqualTo(Stapelausgang.Kreis));
        Assert.That(await welt.GraphIstKreisfreiAsync());
    }

    [Test]
    public async Task Wenn_das_Schloss_laenger_gehalten_wird_als_die_Frist_dann_ist_es_beschaeftigt_und_nichts_geschrieben()
    {
        await using var welt = await Abhaengigkeitswelt.AnlegenAsync();
        var a = await welt.LegeAufgabenAnAsync(2);
        await using var halter = await Fremdhalter.HaeltAsync(welt.Verbindung);

        var fehler = Assert.ThrowsAsync<AbhaengigkeitenBeschaeftigtException>(() => welt.SchreibeAsync(Braucht, Setzen, a[0], a[1], new AbhaengigkeitRepository(sperrfristInMillisekunden: 300)));

        Assert.That(fehler, Is.Not.Null);
        await halter.GibFreiAsync();
        Assert.That(await welt.ZaehleBrauchtAsync(), Is.Zero);
    }

    [Test]
    public async Task Wenn_eine_Aufgabe_geloescht_wird_dann_loest_die_Ablage_alle_Kanten_in_beiden_Richtungen_und_nennt_die_Gegenstuecke()
    {
        await using var welt = await Abhaengigkeitswelt.AnlegenAsync();
        var a = await welt.LegeAufgabenAnAsync(5);
        await welt.SchreibeAsync(Braucht, Setzen, a[0], a[1]);
        await welt.SchreibeAsync(Braucht, Setzen, a[2], a[0]);
        await welt.SchreibeAsync(Verwandt, Setzen, a[0], a[3]);
        await welt.SchreibeAsync(Verwandt, Setzen, a[4], a[0]);

        var gegenstuecke = await welt.LoeseAlleAsync(a[0]);

        Assert.That(gegenstuecke, Is.EquivalentTo(new[] { a[1], a[2], a[3], a[4] }));
        Assert.That(await welt.ZaehleBrauchtAsync() + await welt.ZaehleVerwandtAsync(), Is.Zero);
    }
}
