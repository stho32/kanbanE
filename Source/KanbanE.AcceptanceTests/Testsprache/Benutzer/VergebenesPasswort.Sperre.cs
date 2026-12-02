using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Benutzer;

// Sperre unter der Passwortpflicht: Abtastung der Routentabelle (Angriffsmatrix I0017, A1, A5, A7, K3, K4, D6).
internal sealed partial class VergebenesPasswort
{
    private static string[] FreieWege => ["GET /api/wer", "PUT /api/wer/passwort"];

    private static string[] Gruppen =>
    [
        "/api/boards", "/aufgaben", "/api/benutzer", "/api/wer/keys", "/api/signale", "/api/einrichtung/ablage", "/api/klassen",
        "/api/anwendungen", "/api/ereignisse", "/api/personen"
    ];

    public async Task DannSindMitSitzungGenauWerUndWechselFreiAsync(string cookieVonJb)
    {
        var wege = RegistrierteWege();
        var geschuetzt = wege.Where(weg => weg.Anonym != "immer").ToArray();
        Assert.That(geschuetzt, Has.Length.GreaterThanOrEqualTo(20), "Positivkontrolle: Abtastung über mindestens 20 Wege");
        foreach (var gruppe in Gruppen)
        {
            Assert.That(geschuetzt.Any(weg => weg.Pfad.Contains(gruppe, StringComparison.Ordinal)), Is.True, $"Gruppe {gruppe} fehlt in der Abtastung");
        }

        var vorher = await LiesSchutzbestandAsync();
        var frei = new List<string>();
        var ruempfe = new HashSet<string>();
        var abgetastet = 0;
        var gesperrteAufrufe = new List<string>();
        foreach (var weg in geschuetzt)
        {
            foreach (var methode in MethodenFuer(weg))
            {
                var antwort = await _api.RufeAsync(methode, AbrufpfadVon(weg.Pfad), cookieVonJb);
                abgetastet++;
                if (!PasswortpflichtApi.IstPflichtsperre(antwort))
                {
                    frei.Add(weg.Name);
                    continue;
                }

                PasswortpflichtApi.PruefeGesperrt(antwort, $"{methode} {weg.Pfad}");
                gesperrteAufrufe.Add($"{methode} {weg.Pfad}");
                ruempfe.Add(antwort.Inhalt);
            }
        }

        Assert.That(frei, Is.EquivalentTo(FreieWege), "Unter der Pflicht frei sind genau Wer und Passwortwechsel.");
        Assert.That(ruempfe, Has.Count.EqualTo(1), "Die gesperrte Antwort ist an jedem Weg byte-gleich.");
        Assert.That(abgetastet, Is.GreaterThanOrEqualTo(20));
        Assert.That(gesperrteAufrufe, Does.Contain("GET /api/wer/keys").And.Contain("POST /api/wer/keys"),
            "Die Eigenen API-Keys (I0028) sind ein gesperrter Weg: beide Methoden liegen in der Abtastung.");
        Assert.That(await LiesSchutzbestandAsync(), Is.EqualTo(vorher), "Unter der Pflicht entsteht und ändert sich nichts.");
        TestContext.Out.WriteLine($"Pflichtabtastung: {abgetastet} Aufrufe über {geschuetzt.Length} Wege, frei: {string.Join(", ", frei)}");
    }

    public void DannNenntDasWegprotokollDieFreigabeJeWeg()
    {
        var wege = RegistrierteWege();
        Assert.That(wege.Where(weg => weg.Passwortpflicht == "frei").Select(weg => weg.Name), Is.EquivalentTo(FreieWege));
        Assert.That(wege.Where(weg => weg.Anonym == "immer").All(weg => weg.Passwortpflicht == "anonym"), Is.True);
        Assert.That(wege.Where(weg => weg.Anonym != "immer" && !FreieWege.Contains(weg.Name)).All(weg => weg.Passwortpflicht == "gesperrt"), Is.True);
    }

    public async Task DannAntwortenDieAnonymenWegeWieOhnePflichtAsync(string cookieVonJb)
    {
        foreach (var pfad in new[] { "/api/instanz", "/api", "/api/endpunkte", "/api/openapi.json", "/api/zertifikat" })
        {
            var antwort = await _api.RufeAsync("GET", pfad, cookieVonJb);
            Assert.That(antwort.Status, Is.EqualTo(200), pfad);
        }
    }

    public async Task DannErhaeltMiAnDenselbenWegenKeineSperreAsync(string? cookie, string? autorisierung)
    {
        foreach (var weg in RegistrierteWege().Where(weg => weg.Anonym != "immer"))
        {
            foreach (var methode in MethodenFuer(weg))
            {
                var antwort = await _api.RufeAsync(methode, AbrufpfadVon(weg.Pfad), cookie, autorisierung);
                Assert.That(PasswortpflichtApi.Fehler(antwort), Is.Not.EqualTo(PasswortpflichtApi.Fehlercode), $"{methode} {weg.Pfad}");
            }
        }
    }

    public async Task DannIstDerUnbekannteWegGesperrtStattUnbekanntAsync(string cookieVonJb)
    {
        foreach (var pfad in new[] { "/api/gibt-es-nicht", "/api/wer/gibt-es-nicht", "/api/wer/passwort/x", "/api/x.js", "/api/.js" })
        {
            foreach (var methode in new[] { "GET", "POST", "PUT", "DELETE" })
            {
                PasswortpflichtApi.PruefeGesperrt(await _api.RufeAsync(methode, pfad, cookieVonJb), $"{methode} {pfad}");
                var ohnePflicht = await _api.RufeAsync(methode, pfad, _cookieVonMi);
                Assert.That(ohnePflicht.Status, Is.EqualTo(404), $"mi {methode} {pfad}");
            }
        }
    }

    public async Task DannSindGesperrteWegeOhneSitzungNichtAngemeldetAsync()
    {
        foreach (var pfad in new[] { "/api/boards", "/api/wer/keys", "/api/benutzer-suche?q=j" })
        {
            var antwort = await _api.RufeAsync("GET", pfad, null);
            Assert.That(antwort.Status, Is.EqualTo(401), pfad);
            Assert.That(PasswortpflichtApi.Fehler(antwort), Is.EqualTo("anmeldung.erforderlich"), pfad);
        }
    }

    public async Task DannKannSichJbAufDerPflichtseiteAbmeldenAsync(string cookieVonJb)
    {
        var abgemeldet = await _api.RufeAsync("DELETE", "/api/sitzung", cookieVonJb);
        Assert.That(abgemeldet.Status, Is.EqualTo(204), abgemeldet.Inhalt);
        Assert.That((await _api.WerAsync(cookieVonJb)).Status, Is.EqualTo(401));
        var wieder = await JbMeldetSichMitDemVergebenenPasswortAnAsync();
        await DannNenntWerDiePflichtAsync(wieder, true);
    }

    public async Task DannNenntDieBeschreibungDieSperreAnJedemGesperrtenWegAsync()
    {
        var antwort = await instanz.RufeAsync("/api/openapi.json");
        Assert.That(antwort.Status, Is.EqualTo(200));
        using var dokument = System.Text.Json.JsonDocument.Parse(antwort.Inhalt);
        var gesperrt = 0;
        foreach (var pfad in dokument.RootElement.GetProperty("paths").EnumerateObject())
        {
            foreach (var operation in pfad.Value.EnumerateObject())
            {
                var name = $"{operation.Name.ToUpperInvariant()} {pfad.Name}";
                var anonym = operation.Value.GetProperty("x-anonym").GetString();
                var nenntSperre = operation.Value.GetProperty("responses").TryGetProperty("403", out var verboten)
                    && verboten.GetProperty("description").GetString()!.Split(" | ").Contains(PasswortpflichtApi.Fehlercode);
                var istGesperrt = anonym != "immer" && !FreieWege.Contains(name);
                Assert.That(nenntSperre, Is.EqualTo(istGesperrt), name);
                gesperrt += istGesperrt ? 1 : 0;
            }
        }

        Assert.That(gesperrt, Is.GreaterThanOrEqualTo(20), "Positivkontrolle: die Beschreibung nennt viele gesperrte Wege");
    }
}
