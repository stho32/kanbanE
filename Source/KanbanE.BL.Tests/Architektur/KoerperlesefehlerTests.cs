using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

// R00075 / I0221: Wo ein Lesefehler des Körpers zur Abweisung wird, und was der Server nicht selbst festlegt.
[TestFixture]
public sealed class KoerperlesefehlerTests
{
    [Test]
    public void R2_Der_Server_setzt_weder_Mindestrate_noch_Schonfrist_noch_Verbindungsgrenze()
    {
        var quelle = Quelltext.Finde();
        var muster = new Regex(@"MinRequestBodyDataRate|MinResponseDataRate|MaxConcurrent\w*Connections|MaxConcurrentUpgradedConnections|\bLimits\s*\.|\bKestrelServerLimits\b",
            RegexOptions.CultureInvariant);

        // Die eine benannte Ausnahme (ADR-0098 Entscheidung 2, Angriffsmatrix I0036 E2/F6): die Sammelwege verlangen für ihren Körper bis 8 MiB eine eigene Mindestrate — 64 KiB/s
        // nach 10 s Karenz, an der Anfrage und nur für diesen Weg —, weil Kestrels 240 B/s einen 8-MiB-Körper bis zu neun Stunden halten ließen. Eine zweite Stelle fiele auf.
        // Seit I0096 sitzt die Tür beider Sammelwege (PATCH und POST /api/aufgaben/mehrere) in der gemeinsamen Hilfe: weiter genau eine Stelle, nicht zwei.
        var sammelweg = Path.Combine("Aufgaben", "Sammelendpunktshilfen.cs");
        var erlaubteZeile = new Regex(@"^var rate = kontext\.Features\.Get<IHttpMinRequestBodyDataRateFeature>\(\);$", RegexOptions.CultureInvariant);
        var funde = quelle.Fundstellen("KanbanE.Web", muster)
            .Where(fund => !fund.Text.StartsWith("//", StringComparison.Ordinal))
            .Where(fund => !(fund.Datei == sammelweg && erlaubteZeile.IsMatch(fund.Text)))
            .Select(fund => $"{fund.Datei}:{fund.Zeile}: {fund.Text}");

        Assert.That(funde, Is.Empty, "Kestrels Vorgaben bleiben: eine eigene Grenze ist eine Betriebsentscheidung (Leitplanke 12), keine Fehlerbehebung");
    }

    [Test]
    public void P5_Nur_die_Lesestelle_uebersetzt_Lesefehler_und_nur_sie_faengt_eine_IOException()
    {
        var quelle = Quelltext.Finde();

        var uebersetzer = quelle.Fundstellen("KanbanE.Web", new Regex(@"\bnew\s+Koerperlesefehler\b", RegexOptions.CultureInvariant)).Select(fund => fund.Datei);
        var ioFaenge = quelle.Fundstellen("KanbanE.Web", new Regex(@"\bcatch\s*\(\s*(?:System\.IO\.)?IOException\b", RegexOptions.CultureInvariant)).Select(fund => fund.Datei);

        Assert.That(uebersetzer.Distinct(), Is.EqualTo(new[] { "Jsonanfrage.cs" }), "Positivkontrolle und Ort: nur die Lesestelle erzeugt den Lesefehler");
        Assert.That(ioFaenge.Order(StringComparer.Ordinal), Is.EqualTo(new[] { "Jsonanfrage.cs", Path.Combine("Start", "Webanwendung.cs") }),
            "eine IOException der Fachlogik bleibt ein Programmfehler (500 mit Fehlerzeile); außer der Lesestelle fängt nur der Start „Port belegt“ ab");
    }
}
