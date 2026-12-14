using System.Text.Json;
using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

// R00134 B1380: die Kurzform ist vollständig, knapp und ohne Freitext; die Vollform ist die bisherige Liste plus nichts (T1, T2, T3, T8).
internal sealed partial class Beschreibungspruefung
{
    public async Task PruefeKurzformAsync()
    {
        var standard = await _api.ListeAsync();
        Assert.That(standard.Status, Is.EqualTo(200), standard.Inhalt);
        BeschreibungApi.PruefeInhaltstyp(standard, BeschreibungApi.Json);
        var wurzel = BeschreibungApi.LiesJson(standard);
        Assert.That(wurzel.EnumerateObject().Select(feld => feld.Name), Is.EqualTo(new[] { "ausweis", "mehr", "endpunkte" }));
        PruefeHinweisMehr(wurzel.GetProperty("mehr"));

        var voll = await _api.VollformWurzelAsync();
        Assert.That(wurzel.GetProperty("ausweis").GetRawText(), Is.EqualTo(voll.GetProperty("ausweis").GetRawText()), "ausweis wie in der Vollform");

        var eintraege = wurzel.GetProperty("endpunkte").EnumerateArray().ToArray();
        var dokument = OperationenAus(await _api.DokumentAsync());
        var wege = ProtokollierteWege();
        Assert.That(eintraege.Select(WegAus), Is.EquivalentTo(wege.Keys), "Kurzform gleich M");
        Assert.That(dokument.Keys, Is.EquivalentTo(eintraege.Select(WegAus)), "Kurzform gleich Dokument");
        var sortiert = eintraege.Select(WegAus).OrderBy(weg => weg.Pfad, StringComparer.Ordinal).ThenBy(weg => weg.Methode, StringComparer.Ordinal);
        Assert.That(eintraege.Select(WegAus), Is.EqualTo(sortiert), "ordinal nach Pfad, dann Methode");
        var zugangsgrenzen = ProtokollierteZugangsgrenzen();
        foreach (var eintrag in eintraege)
        {
            PruefeKurzeintrag(eintrag, dokument[WegAus(eintrag)], zugangsgrenzen[WegAus(eintrag)]);
        }

        Assert.That(standard.Inhalt, Does.Not.Contain("zusammenfassung"), "kein Freitext in der Kurzform");
        Assert.That(standard.Inhalt, Does.Contain(
            """{"methode":"GET","pfad":"/api/boards","anonym":"nein","zugangsgrenze":"auch-key","wirkung":"sichtbare"}"""));
        Assert.That(voll.GetProperty("endpunkte").EnumerateArray().Any(eintrag => Text(eintrag, "zusammenfassung").Length > 100), Is.True,
            "Positivkontrolle: es gibt Freitext, den die Kurzform weglässt");

        var ausdruecklich = await _api.ListeAsync(Endpunktgrenzen.Kurz);
        Assert.That(BeschreibungApi.Fingerabdruck(ausdruecklich), Is.EqualTo(BeschreibungApi.Fingerabdruck(standard)), "?format=kurz gleich Standard");
    }

    public async Task PruefeVollformAsync()
    {
        var standard = await _api.ListeAsync();
        var antwort = await _api.ListeAsync(Endpunktgrenzen.Voll);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        BeschreibungApi.PruefeInhaltstyp(antwort, BeschreibungApi.Json);
        const string eintragsform = """\{"methode":"[^"]*","pfad":"[^"]*","anonym":"[^"]*","zugangsgrenze":"[^"]*","zusammenfassung":"(?:[^"\\]|\\.)*"(?:,"wirkung":"[^"]*")?(?:,"mindeststufe":"[^"]*")?(?:,"nachtragsstufe":"[^"]*")?\}""";
        var bisherigeForm = $"^\\{{\"ausweis\":\\{{.*?\\}},\"endpunkte\":\\[{eintragsform}(?:,{eintragsform})*\\]\\}}$";
        Assert.That(antwort.Inhalt, Does.Match(bisherigeForm), "Wurzel, Reihenfolge und Felder wie die Liste vor R00134");

        var kurz = BeschreibungApi.LiesJson(standard).GetProperty("endpunkte").EnumerateArray().ToArray();
        var vollEintraege = BeschreibungApi.LiesJson(antwort).GetProperty("endpunkte").EnumerateArray().ToArray();
        Assert.That(vollEintraege.Select(WegAus), Is.EqualTo(kurz.Select(WegAus)));
        var dokument = OperationenAus(await _api.DokumentAsync());
        for (var index = 0; index < kurz.Length; index++)
        {
            var felderDerKurzform = kurz[index].EnumerateObject().Select(feld => $"{feld.Name}={feld.Value.GetRawText()}");
            var felderDerVollform = vollEintraege[index].EnumerateObject().Where(feld => feld.Name != "zusammenfassung")
                .Select(feld => $"{feld.Name}={feld.Value.GetRawText()}");
            Assert.That(felderDerVollform, Is.EqualTo(felderDerKurzform), WegAus(kurz[index]).ToString());
            Assert.That(Text(vollEintraege[index], "zusammenfassung"), Is.EqualTo(Text(dokument[WegAus(vollEintraege[index])], "summary")));
        }
    }

    public async Task PruefeGroessenAsync()
    {
        var kurz = await _api.ListeAsync();
        var voll = await _api.ListeAsync(Endpunktgrenzen.Voll);
        var kurzlaenge = kurz.Koerperbytes.Length;
        var vollaenge = voll.Koerperbytes.Length;
        TestContext.Out.WriteLine($"Messung Kurzform {kurzlaenge} Byte (Grenze {Endpunktgrenzen.Kurzform}, Schwelle {Endpunktgrenzen.Kurzformschwelle}), " +
            $"Vollform {vollaenge} Byte (Grenze {Endpunktgrenzen.Vollform}).");
        Assert.That(Endpunktgrenzen.Kurzformschwelle, Is.EqualTo(22_118), "90 % von 24 576, abgerundet");
        Assert.That(vollaenge, Is.GreaterThan(kurzlaenge), "Positivkontrolle");
        Assert.That(kurzlaenge, Is.InRange(1, Endpunktgrenzen.Kurzform));
        Assert.That(vollaenge, Is.InRange(1, Endpunktgrenzen.Vollform));
        Assert.That(2 * kurzlaenge, Is.LessThanOrEqualTo(vollaenge), "Kurzform höchstens halb so groß wie die Vollform");
    }

    private static void PruefeHinweisMehr(JsonElement mehr)
    {
        Assert.That(mehr.EnumerateObject().Select(feld => feld.Name), Is.EqualTo(new[] { "weg", "voll", "dokument" }));
        foreach (var satz in mehr.EnumerateObject())
        {
            var text = satz.Value.GetString() ?? "";
            Assert.That(text, Is.Not.Empty, satz.Name);
            Assert.That(text.Length, Is.LessThanOrEqualTo(200), satz.Name);
            Assert.That(text, Does.Not.Contain("://").And.Not.Contain("localhost").And.Not.Contain(BeschreibungApi.FremderHost), satz.Name);
        }

        Assert.That(Text(mehr, "weg"), Does.Contain("?weg="));
        Assert.That(Text(mehr, "voll"), Does.Contain("?format=voll"));
        Assert.That(Text(mehr, "dokument"), Does.Contain("/api/openapi.json"));
    }

    private static void PruefeKurzeintrag(JsonElement eintrag, JsonElement dokumentoperation, string zugangsgrenzeAusProtokoll)
    {
        var weg = WegAus(eintrag).ToString();
        var felder = eintrag.EnumerateObject().ToArray();
        var erlaubt = Kurzformfelder.Pflicht.AddRange(Kurzformfelder.RechtNachI0089);
        Assert.That(felder.Select(feld => feld.Name), Is.SubsetOf(erlaubt), $"{weg}: nur Felder der Positivliste");
        Assert.That(felder.Select(feld => feld.Name), Is.SupersetOf(Kurzformfelder.Pflicht), weg);
        foreach (var feld in felder)
        {
            Assert.That(feld.Value.ValueKind, Is.EqualTo(JsonValueKind.String), $"{weg} {feld.Name}: kein null, keine Zahl");
            var wert = feld.Value.GetString() ?? "";
            Assert.That(wert, Is.Not.Empty, $"{weg} {feld.Name}");
            Assert.That(wert.Any(zeichen => zeichen < ' '), Is.False, $"{weg} {feld.Name}: kein Steuerzeichen");
            if (feld.Name == "pfad")
            {
                Assert.That(wert, Does.StartWith("/api"), weg);
                continue;
            }

            Assert.That(wert.Length, Is.LessThanOrEqualTo(Kurzformfelder.LaengeEinesWerts), $"{weg} {feld.Name}");
            Assert.That(Kurzformfelder.Vorrat(feld.Name), Does.Contain(wert), $"{weg} {feld.Name}: Wert nicht im Wertevorrat der Positivliste");
        }

        Assert.That(Text(eintrag, "anonym"), Is.EqualTo(Text(dokumentoperation, "x-anonym")), weg);
        Assert.That(Text(eintrag, "zugangsgrenze"), Is.EqualTo(Text(dokumentoperation, "x-zugangsgrenze")), weg);
        Assert.That(Text(eintrag, "zugangsgrenze"), Is.EqualTo(zugangsgrenzeAusProtokoll), $"{weg}: gleich der Zeile api.endpunkt");
        PruefeWirkungsfelder(eintrag, dokumentoperation, weg);
    }
}
