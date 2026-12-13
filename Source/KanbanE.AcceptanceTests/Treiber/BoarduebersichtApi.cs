using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class BoarduebersichtApi(Rechtevergabe welt)
{
    public async Task PruefeArchivaktionenAsync(string wer, bool erlaubt)
    {
        foreach (var (slug, pfad) in new[] { ("altsystem", "altsystem/archivierung"), ("loeschprobe", "loeschprobe") })
        {
            Assert.That(Slugs(Seite(await LiesAsync("?zustand=archiviert"))), Does.Contain(slug));
            var antwort = await welt.SendeAsync(new Apianfrage(HttpMethod.Delete, "/api/boards/" + pfad, Cookie: welt.Cookie(wer)));
            if (erlaubt) Assert.That(antwort.Status, Is.EqualTo(200));
            else Assert.That(antwort.Status, Is.AnyOf(403, 404));
            Assert.That(Slugs(Seite(await LiesAsync("?zustand=archiviert"))).Contains(slug), Is.Not.EqualTo(erlaubt));
        }
    }

    // Die Rechtevergabe lässt heute kein schwächeres Recht für den Superadmin mehr zu.
    public async Task GegebenSuperadminMitEinladungAsync()
    {
        await using var verbindung = new Microsoft.Data.SqlClient.SqlConnection(welt.Verbindung);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            INSERT INTO dbo.BoardRecht (BoardId, BenutzerId, Stufe, StufeSeit)
            SELECT b.Id, u.Id, 1, SYSDATETIMEOFFSET()
              FROM dbo.Board b
              JOIN dbo.Benutzer u ON u.IstSuperadmin = 1
             WHERE b.Slug IN ('altsystem', 'vorlage', 'archivprobe', 'loeschprobe');
            """;
        Assert.That(await befehl.ExecuteNonQueryAsync(), Is.EqualTo(4));
    }

    public async Task PruefeVierAktionenAsync(string wer, bool erlaubt)
    {
        var cookie = welt.Cookie(wer);
        var api = new BoardApi(welt.Instanz);
        const string titel = """{"titel":"Neuer Name"}""";
        const string kopie = """{"titel":"Zweitboard"}""";
        Pruefe(await api.SetzeTitelAsync("altsystem", cookie, titel), 200);
        Pruefe(await api.SendeKopieAsync("vorlage", kopie, cookie), 201);
        Pruefe(await welt.SendeAsync(new Apianfrage(HttpMethod.Put, "/api/boards/archivprobe/archivierung", Cookie: cookie)), 200);
        Pruefe(await welt.SendeAsync(new Apianfrage(HttpMethod.Delete, "/api/boards/loeschprobe", Cookie: cookie)), 200);
        var stand = Seite(await LiesAsync("", wer)).GetProperty("boards");
        var namen = stand.EnumerateArray().Select(board => board.GetProperty("titel").GetString()).ToArray();
        Assert.That(namen, Does.Contain("Vorlage"));
        Assert.That(namen.Contains("Zweitboard"), Is.EqualTo(erlaubt));
        Assert.That(namen.Contains("Neuer Name"), Is.EqualTo(erlaubt));
        Assert.That(namen.Contains("Archivprobe"), Is.Not.EqualTo(erlaubt));
        Assert.That(namen.Contains("Loeschprobe"), Is.Not.EqualTo(erlaubt));

        void Pruefe(Apiantwort antwort, int erfolg)
        {
            if (erlaubt) Assert.That(antwort.Status, Is.EqualTo(erfolg), antwort.Inhalt);
            else Rechtevergabe.DannAbgewiesen(antwort, 403, "recht.fehlt");
        }
    }

    private const string Weg = BeschreibungApi.Boarduebersicht;

    public async Task PruefeEinstiegAsync()
    {
        var seite = Seite(await LiesAsync());
        Assert.That(seite.GetProperty("boards")[0].GetProperty("slug").GetString(), Is.EqualTo("entwicklung"));
    }

    private Task<Apiantwort> LiesAsync(string query = "", string wer = "mi") =>
        welt.SendeAsync(new Apianfrage(HttpMethod.Get, Weg + query, Cookie: welt.Cookie(wer), KoerperbytesLesen: true));

    private static JsonElement Seite(Apiantwort antwort)
    {
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt[..Math.Min(120, antwort.Inhalt.Length)]);
        Assert.That(antwort.Kopfzeilen.Single(k => k.StartsWith("content-type:")), Does.StartWith("content-type: application/json"));
        Assert.That(antwort.Kopfzeilen, Does.Contain("cache-control: no-store"));
        Assert.That(antwort.Kopfzeilen, Does.Contain("x-content-type-options: nosniff"));
        var seite = JsonSerializer.Deserialize<JsonElement>(antwort.Inhalt);
        Assert.That(seite.EnumerateObject().Select(f => f.Name), Is.EquivalentTo(new[] { "boards", "weiter", "archivierte" }));
        Assert.That(antwort.Kopfzeilen.Any(k => k.StartsWith("etag:") || k.StartsWith("last-modified:")), Is.False);
        foreach (var board in seite.GetProperty("boards").EnumerateArray())
        {
            var felder = new List<string> { "slug", "titel", "rolle", "ueberSuperadmin", "karten", "kennung", "zuletztBenutztAm" };
            if (board.TryGetProperty("archiviertAm", out var zeitpunkt))
            {
                Assert.That(zeitpunkt.TryGetDateTimeOffset(out _), Is.True);
                felder.AddRange(["archiviertAm", "archiviertVon"]);
            }
            Assert.That(board.EnumerateObject().Select(f => f.Name), Is.EquivalentTo(felder));
        }
        return seite;
    }

    public async Task PruefeSichtAsync()
    {
        await welt.GegebenHatAsync("tk", "bearbeiten");
        await welt.GegebenHatAsync("jb", "eingeladen");
        await welt.LegeBoardAnAsync("sa", "Gehaltsrunde");
        await welt.LegeBoardAnAsync("sa", "Geheim-7Q");
        await welt.LegeBoardAnAsync("mi", "Weg-Aktiv");
        await welt.LegeBoardAnAsync("mi", "Weg-Archiv");
        await new BoardarchivApi(welt.Instanz, welt.Cookie("mi")).ArchiviereAsync("weg-archiv", "Weg-Archiv");
        await AendereAsync("UPDATE dbo.Board SET GeloeschtAm = SYSDATETIMEOFFSET() WHERE Slug IN ('weg-aktiv', 'weg-archiv');");
        await welt.LegeBoardAnAsync("sa", "Fremdarchiv");
        await new BoardarchivApi(welt.Instanz, welt.Cookie("sa")).ArchiviereAsync("fremdarchiv", "Fremdarchiv");
        await welt.LegeBoardAnAsync("mi", "Altsystem");
        foreach (var (wer, rolle) in new[] { ("tk", "bearbeiten"), ("jb", "eingeladen") })
        {
            Assert.That((await welt.WennGibtAsync("mi", wer, rolle, "altsystem")).Status, Is.EqualTo(200));
        }
        await new BoardarchivApi(welt.Instanz, welt.Cookie("mi")).ArchiviereAsync("altsystem", "Altsystem");
        foreach (var (wer, anzahl) in new[] { ("mi", 1), ("tk", 0), ("jb", 0), ("ab", 0), ("sa", 2) })
        {
            var aktiv = Seite(await LiesAsync("", wer));
            Assert.That(aktiv.GetProperty("boards").EnumerateArray().Any(b => b.TryGetProperty("archiviertAm", out _)), Is.False);
            Assert.That(aktiv.GetProperty("archivierte").GetInt32(), Is.EqualTo(anzahl));
            var archiv = Seite(await LiesAsync("?zustand=archiviert", wer));
            Assert.That(archiv.GetProperty("archivierte").GetInt32(), Is.EqualTo(anzahl));
            Assert.That(archiv.GetProperty("boards").GetArrayLength(), Is.EqualTo(anzahl));
            foreach (var eintrag in archiv.GetProperty("boards").EnumerateArray())
            {
                var person = eintrag.GetProperty("archiviertVon");
                Assert.That(person.EnumerateObject().Select(f => f.Name), Is.EquivalentTo(new[] { "kuerzel", "name" }));
                if (wer == "mi")
                {
                    Assert.That(eintrag.GetProperty("slug").GetString(), Is.EqualTo("altsystem"));
                    Assert.That(person.GetProperty("kuerzel").GetString(), Is.EqualTo("mi"));
                    Assert.That(person.GetProperty("name").GetString(), Is.EqualTo("Mira Imhof"));
                }
            }
            if (wer == "sa")
            {
                Assert.That(aktiv.GetProperty("boards").GetArrayLength(), Is.EqualTo(3));
                foreach (var zustand in new[] { "aktiv", "archiviert" })
                {
                    var basis = "?zustand=" + zustand;
                    Gleich(await LiesAsync(basis + "&q=zzzz", wer), await LiesAsync(basis + "&q=weg-", wer));
                }
                continue;
            }
            foreach (var zustand in new[] { "aktiv", "archiviert" })
            {
                var basis = "?zustand=" + zustand;
                var leer = await LiesAsync(basis + "&q=zzzz", wer);
                Assert.That(Seite(leer).GetProperty("boards").GetArrayLength(), Is.Zero);
                Assert.That(Seite(leer).GetProperty("weiter").GetBoolean(), Is.False);
                foreach (var text in new[] { "Gehaltsrunde", "gehalt", "Geheim-7Q", "Fremdarchiv", "fremd", "weg-" })
                {
                    Gleich(leer, await LiesAsync(basis + "&q=" + text, wer));
                }
                if (wer == "ab" || zustand == "archiviert" && anzahl == 0)
                {
                    foreach (var zusatz in new[] { "", "&q=Altsystem", "&q=alt", "&seite=2" })
                    {
                        Gleich(leer, await LiesAsync(basis + zusatz, wer));
                    }
                }
            }
        }
        var vorher = await LiesAsync();
        Assert.That(Slugs(Seite(vorher)), Is.EqualTo(new[] { "entwicklung" }));
        Assert.That(Seite(vorher).GetProperty("boards")[0].GetProperty("kennung").GetString(), Is.EqualTo("entwicklung"));
        Gleich(vorher, await welt.SendeAsync(new Apianfrage(HttpMethod.Get,
            Weg + "?superadmin=1&rolle=administrator&benutzer=sa&nach=x&cursor=x&limit=1000000&id=1&board=altsystem&q[]=x&PROSEITE=0",
            Cookie: welt.Cookie("mi"), Zusatzkoepfe: [new("X-Superadmin", "1"), new("X-Forwarded-For", "127.0.0.1")], KoerperbytesLesen: true)));
        var tom = await welt.SendeAsync(new Apianfrage(HttpMethod.Get, Weg, Cookie: welt.Cookie("tk"),
            Zusatzkoepfe: [new("If-None-Match", "*"), new("If-Modified-Since", "Sun, 06 Nov 2095 08:49:37 GMT")]));
        Assert.That(Seite(tom).GetProperty("boards")[0].GetProperty("rolle").GetString(), Is.EqualTo("bearbeiten"));
        Assert.That(Seite(vorher).GetProperty("boards")[0].GetProperty("rolle").GetString(), Is.EqualTo("administrator"));
        var rechte = await welt.WennLiestAsync("mi");
        Assert.That(rechte.Status, Is.EqualTo(200));
        Assert.That(rechte.Inhalt, Does.Contain("\"mi\"").And.Not.Contain("\"sa\""));
        foreach (var methode in new[] { HttpMethod.Put, HttpMethod.Delete })
        {
            var pfad = "/api/boards/entwicklung" + (methode == HttpMethod.Put ? "/archivierung" : "");
            var antwort = await welt.SendeAsync(new Apianfrage(methode, pfad + "?rolle=administrator", Cookie: welt.Cookie("tk")));
            Assert.That(antwort.Status, Is.EqualTo(403));
        }
        Gleich(vorher, await LiesAsync());
    }

    public async Task PruefeZugangAsync()
    {
        var wege = (await new BeschreibungApi(welt.Instanz).WeglisteAsync()).EnumerateArray();
        var weg = wege.Single(e => e.GetProperty("pfad").GetString() == Weg && e.GetProperty("methode").GetString() == "GET");
        Assert.That(weg.GetProperty("zugangsgrenze").GetString(), Is.EqualTo("sitzung"));
        var anonym = await welt.SendeAsync(new Apianfrage(HttpMethod.Get, Weg, KoerperbytesLesen: true));
        Rechtevergabe.DannAbgewiesen(anonym, 401, "anmeldung.erforderlich");
        var mi = welt.Cookie("mi");
        foreach (var query in new[] { "", "?proSeite=1000000", "?zustand=x", "?q=Gehaltsrunde" })
        {
            foreach (var cookie in new string?[] { null, "", "__Host-kanbanE-sitzung=", "__Host-kanbanE-sitzung=erfunden" })
            {
                Gleich(anonym, await welt.SendeAsync(new Apianfrage(HttpMethod.Get, Weg + query, Cookie: cookie, KoerperbytesLesen: true)));
            }
        }
        foreach (var wer in new[] { "mi", "sa" })
        {
            var key = await welt.KeyVonAsync(wer);
            foreach (var query in new[] { "", "?proSeite=1000000", "?zustand=x", "?q=%09", "?sortierung=karten", "?seite=0", "?q=a&q=b" })
            {
                foreach (var cookie in new[] { null, mi })
                {
                    var antwort = await welt.SendeAsync(new Apianfrage(HttpMethod.Get, Weg + query, Cookie: cookie, Autorisierung: key));
                    Rechtevergabe.DannAbgewiesen(antwort, 403, "anmeldung.sitzung-erforderlich");
                    Assert.That(antwort.Kopfzeilen, Does.Contain("cache-control: no-store"));
                }
            }
            foreach (var pfad in new[] { Weg + "/", "/API/Board-Uebersicht", "/api/board%2Duebersicht" })
            {
                var antwort = await welt.SendeAsync(new Apianfrage(HttpMethod.Get, pfad, Autorisierung: key));
                Rechtevergabe.DannAbgewiesen(antwort, 403, "anmeldung.sitzung-erforderlich");
            }
        }
        foreach (var pfad in new[] { "/" + Weg, Weg + "%20", Weg + ";x=1", Weg + ".json", "/api/boards/uebersicht", Weg + "/x" })
        {
            var antwort = await welt.SendeAsync(new Apianfrage(HttpMethod.Get, pfad));
            Assert.That(antwort.Status, Is.AnyOf(401, 404), pfad);
        }
        Assert.That(Seite(await LiesAsync("", "sa")).GetProperty("boards").GetArrayLength(), Is.EqualTo(1));
        await AendereAsync("UPDATE dbo.Benutzer SET IstSuperadmin = 0 WHERE IstSuperadmin = 1;");
        Assert.That(Seite(await LiesAsync("", "sa")).GetProperty("boards").GetArrayLength(), Is.Zero);
        await AendereAsync("UPDATE dbo.Benutzer SET GeloeschtAm = SYSDATETIMEOFFSET() WHERE Anmeldename = 'tom';");
        Rechtevergabe.DannAbgewiesen(await LiesAsync("", "tk"), 401, "anmeldung.erforderlich");
        await AendereAsync("UPDATE dbo.Sitzung SET Ablauf = DATEADD(DAY, -1, Beginn) WHERE BenutzerId IN (SELECT Id FROM dbo.Benutzer WHERE Anmeldename = 'anna');");
        Rechtevergabe.DannAbgewiesen(await LiesAsync("", "ab"), 401, "anmeldung.erforderlich");
        var zweiteSitzung = await EingerichteteInstanz.MeldeAnAsync(welt.Instanz, "mira", Rechtevergabe.Passwort);
        var wechsel = PasswortaenderungApi.Aenderung(zweiteSitzung, Rechtevergabe.Passwort, "Neues-Passwort-Mira-268", null, null);
        Assert.That((await welt.SendeAsync(wechsel)).Status, Is.EqualTo(204));
        Gleich(anonym, await LiesAsync());
        Assert.That((await welt.SendeAsync(new Apianfrage(HttpMethod.Get, Weg, Cookie: zweiteSitzung))).Status, Is.EqualTo(200));
        var abmeldung = await welt.SendeAsync(new Apianfrage(HttpMethod.Delete, "/api/sitzung", Cookie: zweiteSitzung));
        Assert.That(abmeldung.Status, Is.EqualTo(204));
        Gleich(anonym, await welt.SendeAsync(new Apianfrage(HttpMethod.Get, Weg, Cookie: zweiteSitzung, KoerperbytesLesen: true)));
        Seite(await LiesAsync("", "jb"));
        await AendereAsync("DELETE FROM dbo.Sitzung;");
        Gleich(anonym, await LiesAsync("", "jb"));
    }

    private async Task AendereAsync(string sql)
    {
        await using var verbindung = new Microsoft.Data.SqlClient.SqlConnection(welt.Verbindung);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        await befehl.ExecuteNonQueryAsync();
    }

    private static void Gleich(Apiantwort erwartet, Apiantwort aktuell)
    {
        Assert.That(aktuell.Status, Is.EqualTo(erwartet.Status));
        Assert.That(aktuell.Kopfzeilen.Where(k => !k.StartsWith("date:")), Is.EqualTo(erwartet.Kopfzeilen.Where(k => !k.StartsWith("date:"))));
        Assert.That(erwartet.Koerperbytes.Length, Is.Positive);
        Assert.That(aktuell.Koerperbytes.ToArray(), Is.EqualTo(erwartet.Koerperbytes.ToArray()));
    }

    public async Task PruefeFormAsync()
    {
        var fehler = new Dictionary<string, string[]>
        {
            ["pro-seite-ungueltig"] = ["proSeite=0", "proSeite=51", "proSeite=1000000", "proSeite=5&proSeite=500", "proSeite="],
            ["seite-ungueltig"] = ["seite=0", "seite=1&seite=2", "seite=", "seite=2147483648"],
            ["zustand-ungueltig"] = ["zustand=geloescht", "zustand=aktiv&zustand=archiviert", "zustand=Aktiv", "zustand="],
            ["sortierung-ungueltig"] = ["sortierung=karten", "sortierung=titel&sortierung=zuletzt", "sortierung=titel;--"],
            ["sortierung-mit-suche"] = ["q=Bau&sortierung=titel", "q=Bau&sortierung=zuletzt"],
            ["suche-ungueltig"] = ["q=a&q=b", "q=%00", "q=%09", "q=%0A", "q=%0D", "q=" + new string('a', 101)]
        };
        foreach (var (grund, werte) in fehler)
        {
            foreach (var wert in werte)
            {
                var antwort = await LiesAsync("?" + wert);
                Rechtevergabe.DannAbgewiesen(antwort, 400, "lesen." + grund, wert);
                Gleich(antwort, await LiesAsync("?" + wert, "ab"));
            }
        }
        Gleich(await LiesAsync("?proSeite=5"), await LiesAsync("?proSeite=5&ProSeite=500"));
        foreach (var wert in new[] { "1", "50" })
        {
            Assert.That(Seite(await LiesAsync("?proSeite=" + wert)).GetProperty("boards").GetArrayLength(), Is.EqualTo(1));
        }
        Assert.That(Seite(await LiesAsync("?seite=2147483647&proSeite=50")).GetProperty("boards").GetArrayLength(), Is.Zero);
        foreach (var suchtext in new[] { "al", "Bau", "ENTW", "entwicklung", "%", "_", "[a-z]", "a%b", "\\", "ÄLTSYSTEM", "🙂", "а", "ß", "\uFFFD" }.Select(Uri.EscapeDataString))
        {
            var auswahl = await welt.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/boards?q=" + suchtext, Cookie: welt.Cookie("mi")));
            Assert.That(auswahl.Status, Is.EqualTo(200), suchtext);
            var liste = JsonSerializer.Deserialize<JsonElement>(auswahl.Inhalt);
            var seite = Seite(await LiesAsync("?q=" + suchtext));
            Assert.That(Slugs(seite), Is.EqualTo(Slugs(liste)), suchtext);
        }
        // Die Anfragezeile muss schon nach dem ersten Block scheitern, bevor der Rest des MiB gesendet wird.
        // Alles auf einmal zu schreiben misst stattdessen gelegentlich einen Verbindungsabbruch beim Client.
        var anfrage = System.Text.Encoding.ASCII.GetBytes($"GET {Weg}?q={new string('a', 1024 * 1024)} HTTP/1.1\r\n");
        var abweisung = await welt.Instanz.SendeBytesUnveraendertAsync(anfrage[..9216]);
        Assert.That(Rohantwort.Lies(abweisung).Status, Is.AnyOf(400, 414, 431));
        var kaputt = await welt.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/boards?q=%C3%28", Cookie: welt.Cookie("mi")));
        Assert.That(kaputt.Status, Is.AnyOf(200, 400));
        var vergleich = await LiesAsync("?q=%C3%28");
        Assert.That(vergleich.Status, Is.EqualTo(kaputt.Status));
        if (kaputt.Status == 200)
        {
            Assert.That(Slugs(Seite(vergleich)), Is.EqualTo(Slugs(JsonSerializer.Deserialize<JsonElement>(kaputt.Inhalt))));
        }
        Seite(await LiesAsync("?q=" + Uri.EscapeDataString(string.Concat(Enumerable.Repeat("🙂", 100)))));
    }

    private static string?[] Slugs(JsonElement seite) => seite.GetProperty("boards").EnumerateArray().Select(b => b.GetProperty("slug").GetString()).ToArray();

    public async Task PruefeProtokollAsync()
    {
        await welt.LegeBoardAnAsync("mi", "Markenwort-7Q");
        Assert.That(Slugs(Seite(await LiesAsync("?q=Markenwort"))), Is.EqualTo(new[] { "markenwort-7q" }));
        await AendereAsync("EXEC sp_rename 'dbo.Platz', 'FehlendePlaetze';");
        Rechtevergabe.DannAbgewiesen(await LiesAsync("?q=Markenwort"), 500, "server.fehler");
        await welt.Instanz.BeendeGeordnetAsync();
        var protokoll = welt.Instanz.Dateiprotokoll();
        var info = protokoll.Single(z => z.Ereignis == "boards.uebersicht");
        Assert.That(info.Zahl("benutzerid"), Is.Positive);
        Assert.That(info.Text("zustand"), Is.EqualTo("aktiv"));
        Assert.That(info.Zahl("seite"), Is.EqualTo(1));
        Assert.That(info.Zahl("proseite"), Is.EqualTo(25));
        Assert.That(info.Zahl("zeilen"), Is.EqualTo(1));
        Assert.That(info.Zahl("suche_laenge"), Is.EqualTo(10));
        Assert.That(protokoll.Single(z => z.Ereignis == "anfrage.fehlgeschlagen").Text("ausnahme"), Is.EqualTo("SqlException"));
        foreach (var text in welt.Instanz.RoheDateizeilen().Concat(welt.Instanz.Konsolenausgabe()))
        {
            Assert.That(text, Does.Not.Contain("Markenwort").IgnoreCase);
        }
    }

    public async Task PruefeGroesseAsync()
    {
        await AendereAsync("""
            DECLARE @mi INT = (SELECT Id FROM dbo.Benutzer WHERE Anmeldename = 'mira');
            INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte)
                 SELECT TOP (1000) 'eigen', CONCAT(REPLICATE('x', 36), RIGHT(CONCAT('0000', ROW_NUMBER() OVER (ORDER BY object_id)), 4)), 0
                   FROM sys.all_objects;
            INSERT INTO dbo.Board (Slug, Titel, StandardNummernkreisId, AngelegtAm, AngelegtVonBenutzerId,
                                   GeaendertAm, GeaendertVonBenutzerId)
                 SELECT Kennung, REPLICATE('<', 200), Id, SYSDATETIMEOFFSET(), @mi, SYSDATETIMEOFFSET(), @mi
                   FROM dbo.Nummernkreis WHERE Kennung LIKE 'xxx%';
            INSERT INTO dbo.BoardRecht (BoardId, BenutzerId, Stufe, StufeSeit)
                 SELECT TOP (39) Id, @mi, 2, SYSDATETIMEOFFSET() FROM dbo.Board WHERE Slug LIKE 'xxx%' ORDER BY Slug;
            UPDATE dbo.Board SET GeloeschtAm = SYSDATETIMEOFFSET() WHERE Slug LIKE '%1000';
            """);
        foreach (var (wer, anzahl) in new[] { ("mi", 40), ("sa", 1000) })
        {
            var gesehen = new HashSet<string?>();
            var groesse = wer == "sa" ? 50 : 25;
            for (var nr = 1; nr <= (anzahl - 1) / groesse + 1; nr++)
            {
                var antwort = await LiesAsync($"?seite={nr}&proSeite={groesse}", wer);
                var seite = Seite(antwort);
                Assert.That(seite.GetProperty("weiter").GetBoolean(), Is.EqualTo(nr * groesse < anzahl));
                Assert.That(Slugs(seite), Has.Length.EqualTo(Math.Min(groesse, anzahl - gesehen.Count)));
                // Maximal sechs JSON-Bytes je UTF-16-Einheit, dazu Feldnamen, Zeit, Rolle, Zahl und Rahmen.
                Assert.That(antwort.Koerperbytes.Length, Is.LessThanOrEqualTo(80 + groesse * (6 * (200 + 40 + 40) + 240)));
                gesehen.UnionWith(Slugs(seite));
            }
            Assert.That(gesehen, Has.Count.EqualTo(anzahl));
            Assert.That(gesehen, Does.Contain("entwicklung"));
            Assert.That(gesehen, Does.Not.Contain(new string('x', 36) + "1000"));
        }
        var adresse = new string('x', 36);
        Assert.That(Slugs(Seite(await LiesAsync("?q=" + adresse + "0001"))), Is.EqualTo(new[] { adresse + "0001" }));
        Gleich(await LiesAsync("?q=zzzz"), await LiesAsync("?q=" + adresse + "0040"));
    }
}
