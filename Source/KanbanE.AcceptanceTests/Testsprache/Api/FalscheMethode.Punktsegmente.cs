using System.Collections.Immutable;
using System.Text;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

// R00118 / I0244 (ADR-0079, Angriffsmatrix-I0244): ein Rohziel mit Punktsegment trifft nie einen anderen Weg. Alle Aufrufe gehen als Rohanfrage
// auf den Socket, denn HttpClient und Uri lösen `..` vor dem Senden selbst auf und die Probe mäße den Client.
internal sealed partial class FalscheMethode
{
    public const string PfadUngueltig = "{\"fehler\":\"pfad.ungueltig\"}";
    private const string Spaltenweg = "/api/boards/entwicklung/spalten/";
    private const string Rumpf = "{\"titel\":\"Probe 274\"}";

    // Formenmenge F der Matrix: Punkt als `.`, `%2e` oder `%2E`, einzeln oder doppelt in jeder Mischung.
    public static readonly ImmutableArray<string> Punktformen =
        [".", "%2e", "%2E", "..", ".%2e", ".%2E", "%2e.", "%2e%2e", "%2e%2E", "%2E.", "%2E%2e", "%2E%2E"];

    private static readonly ImmutableArray<string> Abtastformen = [".", "..", "%2e", "%2E%2e", ".%2E", "%2e."];

    private static readonly ImmutableArray<string> Abtastmethoden = ["GET", "POST", "PUT", "PATCH", "DELETE"];

    public async Task DannWeistJedePunktformAnDerSpalteMit400AbOhneDenZustandZuAendernAsync()
    {
        var mi = await MiAsync();
        var vorher = await ZustandAsync();
        var befunde = new List<string>();
        foreach (var form in Punktformen)
        {
            foreach (var (cookie, autorisierung) in new (string?, string?)[] { (mi, null), (null, Bearer) })
            {
                var ziel = Spaltenweg + form;
                befunde.AddRange(PfadUngueltigBefunde(await RufeRohAsync("DELETE", ziel, cookie, autorisierung), "DELETE", ziel));
            }
        }

        Assert.That(befunde, Is.Empty, string.Join('\n', befunde));
        Assert.That(await ZustandAsync(), Is.EqualTo(vorher), "das Board besteht unverändert weiter");
        Assert.That(vorher, Does.Contain("Zu erledigen"), "Positivkontrolle: der Zustand enthält die Spalten");
    }

    public async Task DannWeistJedeMethodeEinPunktzielAbAsync()
    {
        var mi = await MiAsync();
        var vorher = await ZustandAsync();
        var befunde = new List<string>();
        var methoden = new[] { "GET", "HEAD", "POST", "PUT", "PATCH", "OPTIONS", "FOO", "DELETE" };
        foreach (var form in Punktformen)
        {
            foreach (var methode in methoden)
            {
                var ziel = Spaltenweg + form;
                befunde.AddRange(PfadUngueltigBefunde(await RufeRohAsync(methode, ziel, mi), methode, ziel));
            }
        }

        foreach (var ziel in new[] { Spaltenweg + "%2e%2e/", Spaltenweg + "%2e%2e/%2E%2E", "/api/./boards/./entwicklung/spalten/%2e%2e/." })
        {
            befunde.AddRange(PfadUngueltigBefunde(await RufeRohAsync("DELETE", ziel, mi), "DELETE", ziel));
        }

        Assert.That(befunde, Is.Empty, string.Join('\n', befunde));
        Assert.That(await ZustandAsync(), Is.EqualTo(vorher));
    }

    public async Task DannWeistJedeStelleImZielEinPunktsegmentAbAsync()
    {
        var mi = await MiAsync();
        var vorher = await ZustandAsync();
        var befunde = new List<string>();
        var ziele = new List<(string Methode, string Ziel, string? Ausweis)>
        {
            ("GET", "/..", null), ("GET", "/.", null), ("GET", "/./", null), ("GET", "/%2e%2e/%2e%2e/api/x", null),
            ("GET", "/..?", null), ("GET", "/api/zz274zz-1/..", null),
            ("GET", "/index.html/%2e%2e/%2e%2e/appsettings.json", null), ("GET", "/static/%2e%2e/%2e%2e/etc/passwd", null),
            ("GET", $"https://{new Uri(Instanz.Adresse).Authority}/api/%2e%2e/x", null),
            ("GET", "/api/%0d%0a/%2e%2e", null), ("GET", "/api/zz274zz/%2e%2e/%1b[31m", null)
        };
        foreach (var form in Punktformen)
        {
            ziele.Add(("DELETE", $"/{form}/api/boards/entwicklung", Bearer));
            ziele.Add(("DELETE", $"/x/{form}/api/boards/entwicklung", Bearer));
            ziele.Add(("DELETE", $"/%2e%2e/%2e%2e/api/boards/entwicklung", Bearer));
            ziele.Add(("DELETE", $"/api/{form}/boards/entwicklung", Bearer));
            ziele.Add(("GET", $"/api/{form}", Bearer));
            ziele.Add(("GET", $"/api/boards/{form}", Bearer));
            ziele.Add(("GET", $"/api/boards/entwicklung/{form}", Bearer));
            ziele.Add(("DELETE", $"/api/boards/entwicklung/spalten/2/{form}", Bearer));
        }

        foreach (var (methode, ziel, ausweis) in ziele.OrderBy(eintrag => eintrag.Methode == "DELETE"))
        {
            befunde.AddRange(PfadUngueltigBefunde(await RufeRohAsync(methode, ziel, mi, ausweis), methode, ziel));
        }

        Assert.That(befunde, Is.Empty, string.Join('\n', befunde));
        Assert.That(await ZustandAsync(), Is.EqualTo(vorher));
    }

    public async Task DannHatDerPfadVorDerAbfrageDasLetzteWortAsync()
    {
        var mi = await MiAsync();
        var vorher = await ZustandAsync();
        var befunde = new List<string>();
        foreach (var ziel in new[] { Spaltenweg + "%2e%2e?x=1", Spaltenweg + "..?", Spaltenweg + "%2E%2E?%2e%2e" })
        {
            befunde.AddRange(PfadUngueltigBefunde(await RufeRohAsync("DELETE", ziel, mi), "DELETE", ziel));
        }

        var plain = await RufeRohAsync("GET", "/api/boards/entwicklung", mi);
        foreach (var ziel in new[] { "/api/boards/entwicklung?y=..", "/api/boards/entwicklung?%2e%2e", "/api/boards/entwicklung?x=%2e%2e/y", "/api/boards/entwicklung?y=/../" })
        {
            var antwort = await RufeRohAsync("GET", ziel, mi);
            var istUnveraendert = antwort.Status == 200 && antwort.Koerper.SequenceEqual(plain.Koerper);
            if (!istUnveraendert)
            {
                befunde.Add($"GET {ziel}: die Abfrage bleibt außen, erwartet 200 wie ohne Abfrage, war {antwort.Status} {Encoding.UTF8.GetString(antwort.Koerper)}");
            }
        }

        Assert.That(plain.Status, Is.EqualTo(200), "Positivkontrolle");
        Assert.That(befunde, Is.Empty, string.Join('\n', befunde));
        Assert.That(await ZustandAsync(), Is.EqualTo(vorher));
    }

    // Allquantor über die Zeilen api.endpunkt (ohne Fangweg): jeder Weg × jede Stelle × Formen × Methoden, mit der Sitzung von mi, denn ein Key darf
    // viele schreibende Wege nicht: erst die Sitzung lässt einen Treffer am Elternweg wirklich schreiben. Löschende Methoden zuletzt, denn ein
    // Treffer am Elternweg löschte sonst die Gegenstände der folgenden Proben.
    public async Task DannWeistJederWegAnJederStelleMitJederFormUndMethodeEinPunktsegmentAbAsync()
    {
        var mi = await MiAsync();
        var vorher = await ZustandAsync();
        var ziele = Abtastungsziele();
        var anzahlWege = Routentabelle().Count;
        Assert.That(anzahlWege, Is.GreaterThanOrEqualTo(20), "Positivkontrolle: die Routentabelle wurde gelesen");
        var befunde = new List<string>();
        var proben = 0;
        foreach (var methode in Abtastmethoden.OrderBy(methode => methode == "DELETE"))
        {
            foreach (var ziel in ziele)
            {
                var kopfzeilen = new List<string> { $"Cookie: {mi}" };
                string? rumpf = null;
                var hatRumpf = methode != "GET";
                if (hatRumpf)
                {
                    kopfzeilen.Add("Content-Type: application/json");
                    rumpf = Rumpf;
                }

                var antwort = await Instanz.SendeRohMitMethodeAsync(methode, ziel, kopfzeilen, rumpf);
                proben++;
                befunde.AddRange(PfadUngueltigBefunde(antwort, methode, ziel));
            }
        }

        Assert.That(proben, Is.EqualTo(ziele.Count * Abtastmethoden.Length), "Positivkontrolle: die Zahl der Proben ist das Produkt der Mengen");
        Assert.That(ziele, Has.Count.GreaterThanOrEqualTo(anzahlWege * Abtastformen.Length * 2), "jeder Weg hat mindestens zwei Stellen");
        Assert.That(befunde, Is.Empty, string.Join('\n', befunde.Take(40)) + $"\n({befunde.Count} Befunde bei {proben} Proben)");
        Assert.That(await ZustandAsync(), Is.EqualTo(vorher));
        TestContext.Out.WriteLine($"{proben} Rohanfragen mit Punktsegment, alle 400 pfad.ungueltig ({anzahlWege} Wege, {ziele.Count} Ziele, {Abtastmethoden.Length} Methoden).");
    }

    // Je Weg: jedes `{…}` durch die Form ersetzt, ein angehängtes Segment, ein vorangestelltes `/x/<form>/…`.
    private IReadOnlyList<string> Abtastungsziele()
    {
        var ziele = new List<string>();
        foreach (var eintrag in Routentabelle())
        {
            var beispiel = Beispielpfad(eintrag.Muster).Split('/');
            var muster = eintrag.Muster.Split('/');
            foreach (var form in Abtastformen)
            {
                for (var stelle = 0; stelle < muster.Length; stelle++)
                {
                    var istPlatzhalter = muster[stelle].StartsWith('{');
                    if (istPlatzhalter)
                    {
                        var ersetzt = beispiel.ToArray();
                        ersetzt[stelle] = form;
                        ziele.Add(string.Join('/', ersetzt));
                    }
                }

                ziele.Add(string.Join('/', beispiel) + "/" + form);
                ziele.Add("/x/" + form + string.Join('/', beispiel));
            }
        }

        return ziele;
    }

    // Kein Orakel: die Antwort hängt nur an der Anforderungszeile.
    public async Task DannAntwortetEinPunktzielJedemAufruferByteGleichAsync()
    {
        var mi = await MiAsync();
        var jb = await _welt.JbAsync();
        var vorher = await ZustandAsync();
        var befunde = new List<string>();
        var ziele = new[]
        {
            ("DELETE", Spaltenweg + "%2e%2e"), ("GET", "/x/%2e%2e/api/instanz"), ("DELETE", "/api/boards/gibt-es-nicht/spalten/%2e%2e"),
            ("DELETE", "/api/boards/personal/spalten/%2e%2e"), ("GET", "/api/ereignisse/%2e%2e"), ("GET", "/api/x/../ereignisse")
        };
        foreach (var (methode, ziel) in ziele)
        {
            var massstab = await RufeRohAsync(methode, ziel, mi);
            befunde.AddRange(PfadUngueltigBefunde(massstab, methode, ziel));
            var aufrufer = new (string Name, string? Cookie, string? Autorisierung, string[] Koepfe)[]
            {
                ("ohne Anmeldung", null, null, []),
                ("mit Key", null, Bearer, []),
                ("mit ungültigem Key", null, "Bearer kbe_" + new string('x', 43), []),
                ("Sitzung ohne Recht", jb, null, []),
                ("Superadmin", Superadmin, null, []),
                ("falsche Herkunft ohne Anmeldung", null, null, ["Origin: " + FremdeHerkunft, "Sec-Fetch-Site: cross-site"]),
                ("falsche Herkunft mit Sitzung", mi, null, ["Origin: " + FremdeHerkunft]),
                ("passende Herkunft", mi, null, ["Origin: " + Instanz.Adresse])
            };
            foreach (var (name, cookie, autorisierung, koepfe) in aufrufer)
            {
                var antwort = await RufeRohAsync(methode, ziel, cookie, autorisierung, null, koepfe);
                var istGleich = antwort.Status == massstab.Status && antwort.Koerper.SequenceEqual(massstab.Koerper)
                    && antwort.VergleichbareKopfzeilen.SequenceEqual(massstab.VergleichbareKopfzeilen);
                if (!istGleich)
                {
                    befunde.Add($"{methode} {ziel} {name}: {antwort.Status} {Encoding.UTF8.GetString(antwort.Koerper)}, erwartet byte-gleich zur Sitzung von mi");
                }
            }
        }

        Assert.That(befunde, Is.Empty, string.Join('\n', befunde));
        Assert.That(await ZustandAsync(), Is.EqualTo(vorher));
        var keys = await RufeAsync("GET", "/api/wer/keys", mi);
        Assert.That(keys.Status, Is.EqualTo(200), "Positivkontrolle: die Keys sind lesbar");
    }

    public static async Task DannAntwortetDieNichtEingerichteteInstanzMit400StattMit409Async(Testinstanz instanz)
    {
        var befunde = new List<string>();
        foreach (var (methode, ziel) in new[] { ("DELETE", Spaltenweg + "%2e%2e"), ("GET", "/x/%2e%2e/api/instanz"), ("GET", "/api/boards/%2e%2e") })
        {
            var antwort = await instanz.SendeRohMitMethodeAsync(methode, ziel, [], null);
            befunde.AddRange(PfadUngueltigBefunde(antwort, methode, ziel));
        }

        var kontrolle = await instanz.SendeRohMitMethodeAsync("DELETE", "/api/boards/entwicklung", [], null);
        Assert.That(kontrolle.Status, Is.EqualTo(409), "Positivkontrolle: ohne Punktsegment gilt die Einrichtungssperre");
        Assert.That(befunde, Is.Empty, string.Join('\n', befunde));
    }

    public async Task DannAntwortetEinPunktzielAuchAufEinenGrossenKoerperMit400Async()
    {
        var mi = await MiAsync();
        var gross = new string('a', 16 * 1024 + 1);
        var befunde = new List<string>();
        foreach (var ziel in new[] { Spaltenweg + "%2e%2e" })
        {
            var antwort = await Instanz.SendeRohMitMethodeAsync("POST", ziel, [$"Cookie: {mi}", "Content-Type: application/json"], gross);
            befunde.AddRange(PfadUngueltigBefunde(antwort, "POST", ziel));
        }

        Assert.That(befunde, Is.Empty, string.Join('\n', befunde));
    }

    // K6 (Schutzziel 4): je Abweisung genau eine Zeile mit der Länge des Rohziels; weder die Marke noch der normalisierte Pfad steht irgendwo.
    public async Task DannSchreibtJedesPunktzielGenauEineZeileNurMitDerLaengeAsync()
    {
        var mi = await MiAsync();
        var gewoehnlich = "/api/zz274zz-0";
        await RufeRohAsync("GET", gewoehnlich, mi);
        var ziele = new[]
        {
            "/api/zz274zz-1/%2e%2e/x", "/api/zz274zz-2/..", "/x/zz274zz-3/%2E/", "/zz274zz-4/%2e%2e?y=zz274zz-5", "/.",
            "/api/" + new string('z', 7000) + "/%2e%2e"
        };
        foreach (var ziel in ziele)
        {
            await RufeRohAsync("GET", ziel, mi);
        }

        await Instanz.BeendeGeordnetAsync();
        var abgewiesen = Instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Text("grund") == "pfad.ungueltig").ToList();
        var alleZeilen = Instanz.Konsolenausgabe().Concat(Instanz.RoheDateizeilen()).ToList();
        Assert.That(alleZeilen.Count(zeile => zeile.Contains("zz274zz-0", StringComparison.Ordinal)), Is.GreaterThan(0), "Positivkontrolle: die Suche findet eine Marke, die der Server schreibt");
        Assert.That(abgewiesen.Select(zeile => zeile.Zahl("pfad_laenge")), Is.EqualTo(ziele.Select(ziel => (int?)ziel.Length)), "genau eine Zeile je Abweisung, pfad_laenge ist die Länge des Rohziels");
        Assert.That(abgewiesen.Select(zeile => zeile.Zahl("status")), Has.All.EqualTo(400));
        Assert.That(abgewiesen.Select(zeile => zeile.Text("pfad")), Has.All.Null, "kein Pfad in der Zeile, weder Rohziel noch normalisiert");
        foreach (var marke in new[] { "zz274zz-1", "zz274zz-2", "zz274zz-3", "zz274zz-4", "zz274zz-5", "zzzzzzzzzz" })
        {
            Assert.That(alleZeilen.Where(zeile => zeile.Contains(marke, StringComparison.Ordinal)), Is.Empty, marke);
        }

        var zeilenZuDenPunktzielen = Instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis is "herkunft.abgewiesen" or "anfrage.fehlgeschlagen" or "api.weg.unbekannt").ToList();
        Assert.That(zeilenZuDenPunktzielen, Is.Empty, "keine zweite Zeile zur selben Anfrage");
    }

    private async Task<string> ZustandAsync()
    {
        var mi = await MiAsync();
        var auszug = new StringBuilder();
        foreach (var ziel in new[] { "/api/boards?q=e&proSeite=100", "/api/boards/entwicklung", "/api/boards/entwicklung/rechte", "/api/wer/keys", "/api/benutzer-suche?q=m" })
        {
            var antwort = await RufeRohAsync("GET", ziel, mi);
            Assert.That(antwort.Status, Is.EqualTo(200), $"Zustand lesen {ziel}: {Encoding.UTF8.GetString(antwort.Koerper)}");
            auszug.Append(ziel).Append(' ').Append(Encoding.UTF8.GetString(antwort.Koerper)).Append('\n');
        }

        return auszug.ToString();
    }

    private static IEnumerable<string> PfadUngueltigBefunde(Rohantwort antwort, string methode, string ziel)
    {
        var wofuer = $"{methode} {ziel}";
        var koerper = Encoding.UTF8.GetString(antwort.Koerper);
        var istZuLang = koerper.Length > 120;
        if (istZuLang)
        {
            koerper = koerper[..120];
        }

        var istHead = methode == "HEAD";
        if (antwort.Status != 400)
        {
            yield return $"{wofuer}: erwartet 400, war {antwort.Status} {koerper}";
            yield break;
        }

        var erwarteterKoerper = PfadUngueltig;
        if (istHead)
        {
            erwarteterKoerper = "";
        }

        if (koerper != erwarteterKoerper)
        {
            yield return $"{wofuer}: Körper {koerper}";
        }

        var hatJsonKopf = antwort.Kopfzeilen.Contains("content-type: application/json; charset=utf-8");
        if (!hatJsonKopf)
        {
            yield return $"{wofuer}: Content-Type fehlt oder falsch: {string.Join(" | ", antwort.Kopfzeilen)}";
        }

        if (antwort.SetztCookie)
        {
            yield return $"{wofuer}: setzt ein Cookie";
        }
    }
}
