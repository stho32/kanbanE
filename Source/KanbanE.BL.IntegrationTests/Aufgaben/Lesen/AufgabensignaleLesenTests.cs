using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Signale;
using Serilog.Core;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Lesen;

// B0588 (R00050 K1, K3; Angriffsmatrix I0110 W1, M3): die Leseantwort nennt die Signale der Aufgabe — eingerichtete in Anlegereihenfolge
// mit Bezeichnung und Farbe von heute, entfernte danach binär nach Schlüssel ohne beides, nie „Fällig“ — mit fester Abfragezahl.
[TestFixture]
public sealed class AufgabensignaleLesenTests
{
    [Test]
    public async Task Wenn_die_Aufgabe_eingerichtete_und_entfernte_Signale_traegt_dann_stehen_die_eingerichteten_vorn_und_die_entfernten_ohne_Farbe()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var pflege = new SignalePflegen(new SignalRepository(welt.Welt.Verbindung), welt.Welt.Uhr, Logger.None);
        foreach (var (schluessel, bezeichnung, farbe) in new[] { ("zeta", "Z", "red"), ("wartet", "Wartet", "grey"), ("fragen", "Ich habe Fragen", "violet"),
                     ("alt", "Alt", "rose"), ("b-weg", "B weg", "teal") })
        {
            Assert.That((await pflege.AnlegenAsync(welt.Welt.Superadmin, schluessel, bezeichnung, farbe)).Fehlercode, Is.Null);
        }

        var aufgabe = await welt.LegeAnAsync(welt.Entwicklung, "Login reparieren", "In Arbeit");
        var ohne = await welt.LegeAnAsync(welt.Entwicklung, "Ohne", "In Arbeit");
        await GibSignaleAsync(welt, aufgabe, "fragen", "b-weg", "zeta", "alt", "wartet");
        await pflege.EntfernenAsync(welt.Welt.Superadmin, "alt");
        await pflege.EntfernenAsync(welt.Welt.Superadmin, "b-weg");
        await pflege.AendernAsync(welt.Welt.Superadmin, "fragen", "Fragen offen", "blue");

        var bild = Aufgabenlesewelt.Gelesen(await welt.LiestAsync(welt.Welt.Mi, aufgabe.ToString()));
        var leer = Aufgabenlesewelt.Gelesen(await welt.LiestAsync(welt.Welt.Mi, ohne.ToString()));

        Assert.That(Signale(bild), Is.EqualTo(new[] { "zeta|Z|red", "wartet|Wartet|grey", "fragen|Fragen offen|blue", "alt|-|-", "b-weg|-|-" }));
        Assert.That(bild.Kopf.Version, Is.EqualTo(1), "Bezeichnung und Farbe von heute, ohne dass die Aufgabe geändert wurde");
        Assert.That(Signale(leer), Is.Empty);
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(50)]
    public async Task W1_Wenn_die_Aufgabe_0_1_oder_50_Signale_traegt_dann_kostet_das_Lesen_sechs_Abfragen(int anzahl)
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var aufgabe = await welt.LegeAnAsync(welt.Entwicklung, "Signale", "In Arbeit");
        var schluessel = Enumerable.Range(1, anzahl).Select(nummer => $"s{nummer:00}").ToArray();
        await Datenbank.FuehreAusAsync(welt.Welt.Verbindung, string.Concat(schluessel.Select(s => $"INSERT INTO dbo.Signal (Schluessel) VALUES ('{s}');")) + "SELECT 1;");
        await GibSignaleAsync(welt, aufgabe, schluessel);

        var ergebnis = await welt.LiestAsync(welt.Welt.Mi, aufgabe.ToString());

        Assert.That(Signale(Aufgabenlesewelt.Gelesen(ergebnis)), Has.Length.EqualTo(anzahl));
        Assert.That(Aufgabenlesewelt.Mass(ergebnis).Abfragen, Is.EqualTo(9), "Sichtbarkeit, Kopf, Zuständige, Felder, Herkunft, Commits, Signale, Teilaufgaben (R00051), Abhängigkeiten (I0109)");
    }

    private static async Task GibSignaleAsync(Aufgabenlesewelt welt, Guid aufgabe, params string[] schluessel)
    {
        foreach (var eintrag in schluessel)
        {
            await Datenbank.FuehreAusAsync(welt.Welt.Verbindung, $"""
                INSERT INTO dbo.AufgabeSignal (AufgabeId, SignalId)
                     SELECT '{aufgabe}', Id
                       FROM dbo.Signal
                      WHERE Schluessel = '{eintrag}';
                """);
        }
    }

    private static string[] Signale(Aufgabenbild bild)
    {
        var signale = new List<string>();
        foreach (var signal in bild.Signale)
        {
            var istEingerichtet = signal.Bezeichnung is not null;
            if (istEingerichtet)
            {
                signale.Add($"{signal.Schluessel}|{signal.Bezeichnung}|{signal.Farbe}");
            }
            else
            {
                signale.Add($"{signal.Schluessel}|-|{signal.Farbe}-");
            }
        }

        return signale.ToArray();
    }
}
