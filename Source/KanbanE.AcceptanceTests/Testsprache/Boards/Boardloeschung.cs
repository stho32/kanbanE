using KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Boards;

internal sealed class Boardloeschung(Rechtevergabe welt, BoardLoeschApi api, Guid[] karten, string[] historie)
    : IAsyncDisposable
{
    private const string Adresse = "altsystem";
    private const string Titel = "Altsystem";

    public static async Task<Boardloeschung> GegebenAltsystemMitDreiAufgabenAsync()
    {
        var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync(umgebung: new Dictionary<string, string>
        {
            ["KANBANE_HERZSCHLAG"] = "60"
        });
        try
        {
            await welt.LegeBoardAnAsync("mi", Titel);
            await welt.LegeBoardAnAsync("mi", "Bau");
            foreach (var (wer, board, stufe) in new[] { ("tk", Adresse, "bearbeiten"), ("jb", Adresse, "eingeladen"), ("tk", "bau", "bearbeiten") })
            {
                var vergabe = await welt.WennGibtAsync("mi", wer, stufe, board);
                Assert.That(vergabe.Status, Is.EqualTo(200), vergabe.Inhalt);
            }

            var archiv = new BoardarchivApi(welt.Instanz, welt.Cookie("mi"));
            var karten = await archiv.LegeDreiKartenAnAsync(Adresse, "bau", welt.Verbindung);
            await archiv.MerkeBenutzungAsync(Adresse);
            var historie = await Loeschbestand.HistorieAsync(welt.Verbindung);
            return new Boardloeschung(welt, new BoardLoeschApi(welt.Instanz, Adresse, Titel), karten, historie);
        }
        catch
        {
            await welt.DisposeAsync();
            throw;
        }
    }

    public Task DannIstDasBoardNochDaAsync() =>
        new BoardarchivApi(welt.Instanz, welt.Cookie("mi")).PruefeAktivesBoardAsync(Adresse, Titel, 3);

    public Task GegebenMiraHatAltsystemArchiviertAsync() =>
        new BoardarchivApi(welt.Instanz, welt.Cookie("mi")).ArchiviereAsync(Adresse, Titel);

    public async Task WennMiraDieLoeschfolgenLiestUndLoeschtAsync()
    {
        var mira = welt.Cookie("mi");
        var bestand = await Loeschbestand.BestandOhneLoeschauditAsync(welt.Verbindung);
        await api.PruefeFolgenAsync(mira);
        Assert.That(await Loeschbestand.HistorieAsync(welt.Verbindung), Is.EqualTo(historie));
        Assert.That(await Loeschbestand.BestandOhneLoeschauditAsync(welt.Verbindung), Is.EqualTo(bestand));
        await api.LoescheAsync(mira);
        Assert.That(await Loeschbestand.BestandOhneLoeschauditAsync(welt.Verbindung), Is.EqualTo(bestand));
    }

    public async Task DannIstDasBoardWegAsync()
    {
        foreach (var wer in new[] { "mi", "tk", "jb", "ab", "sa" })
        {
            var cookie = welt.Cookie(wer);
            await api.PruefeVerborgenAsync(cookie, null);
            await api.PruefeBeschriebeneBoardwegeAsync(cookie, null, wer == "sa");
            await api.PruefeStromUndAnlegenWieUnbekanntAsync(cookie, null);
            // ADR-0123 Nachtrag (PO #128, löst PO #93 Zeile 517 ab): eine Aufgabe nur auf einem gelöschten Board ist „ohne Board“ — mi (Anleger, Rechtezeile bleibt) und `sa` lesen sie
            // über die GUID, den Kreis des gelöschten Boards nur `sa`; für tk, jb und ab (Dritte, auch mit verbliebenem Recht) ist sie verborgen.
            if (wer is "mi" or "sa")
            {
                await api.PruefeAufgabeOhneBoardLesbarAsync(karten[0], "altsystem#1", nummernwegOffen: wer == "sa", cookie, null);
            }
            else
            {
                await api.PruefeNurHierAufgabeVerborgenAsync(karten[0], "altsystem#1", cookie, null);
            }
        }

        var key = await welt.KeyVonAsync("mi");
        await api.PruefeVerborgenAsync(null, key);
        await api.PruefeBeschriebeneBoardwegeAsync(null, key, false);
        await api.PruefeStromUndAnlegenWieUnbekanntAsync(null, key);
        await api.PruefeAufgabeOhneBoardLesbarAsync(karten[0], "altsystem#1", nummernwegOffen: false, null, key);
        await api.PruefeBeschriebeneBoardwegeAsync(null, await welt.KeyVonAsync("sa"), true);
        await api.PruefeZweitesLoeschenAsync(welt.Cookie("mi"));
    }

    public async Task DannBestehenAlleAufgabenWeiterAsync()
    {
        // Die Aufgaben bleiben: die Zeilen stehen weiter in der Datenbank, die auf dem zweiten Board liegende bleibt lesbar; die nur auf dem gelöschten Board liegenden sind „ohne Board“
        // (ADR-0123 Nachtrag, PO #128): `sa` liest sie, auch über den Kreis des gelöschten Boards, Dritte nicht.
        foreach (var karte in karten)
        {
            var zeilen = await Datenbankleser.LiesIntAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Aufgabe WHERE Id = '{karte}';");
            Assert.That(zeilen, Is.EqualTo(1), $"Die Aufgabe {karte} besteht weiter.");
        }

        await api.PruefeAufgabeOhneKreisAsync(welt.Cookie("tk"), welt.Cookie("sa"), karten[1], "altsystem#2", ["bau"]);
        await api.PruefeAufgabeOhneBoardLesbarAsync(karten[0], "altsystem#1", nummernwegOffen: true, welt.Cookie("sa"), null);
        await api.PruefeAufgabeOhneBoardLesbarAsync(karten[2], "altsystem#3", nummernwegOffen: true, welt.Cookie("sa"), null);
        await api.PruefeNurHierAufgabeVerborgenAsync(karten[0], "altsystem#1", welt.Cookie("jb"), null);
    }

    public async Task DannHiesseDieNaechsteAufgabeImKreisAltsystemNummerVierAsync()
    {
        var kreis = await Loeschbestand.LiesKreisAsync(welt.Verbindung, Adresse);
        Assert.That(kreis, Is.EqualTo("eigen|3"), "Der Kreis besteht weiter, drei Nummern sind vergeben; die nächste ist altsystem#4.");
    }

    public async Task DannNenntKeineVerwaltungslisteNachLoeschenDerAdministratorinDasGeloeschteBoardAsync()
    {
        var superadmin = welt.Cookie("sa");
        var rechteVorher = await Loeschbestand.BoardrechteAsync(welt.Verbindung, Adresse);
        var geloescht = await welt.SendeAsync(BenutzerverwaltungApi.Loeschen("mi", superadmin));
        Assert.That(geloescht.Status, Is.EqualTo(200), geloescht.Inhalt);

        var personen = await welt.SendeAsync(PersonenApi.Liste("?filter=alle", superadmin));
        Assert.That(personen.Status, Is.EqualTo(200), personen.Inhalt);
        var verwaiste = Anmeldeangaben.Eintrag(personen, "mi")["anmeldung"].GetProperty("verwaisteBoards").EnumerateArray()
            .Select(board => board.GetProperty("titel").GetString()).ToArray();
        Assert.That(verwaiste, Is.EqualTo(new[] { "Bau", "Entwicklung" }), "aktive Boards ohne Administrator bleiben verwaist gelistet, Altsystem ist gelöscht");
        Assert.That(personen.Inhalt, Does.Not.Contain(Titel));

        var kreise = await new NummernkreiseApi(welt.Instanz).LiesAsync(superadmin);
        Assert.That(kreise.Status, Is.EqualTo(200), kreise.Inhalt);
        Assert.That(kreise.Inhalt, Does.Not.Contain(Titel));
        Assert.That(rechteVorher, Does.Contain("\"Stufe\":3"), "Mira war Administratorin von Altsystem");
        Assert.That(await Loeschbestand.BoardrechteAsync(welt.Verbindung, Adresse), Is.EqualTo(rechteVorher));
    }

    public async Task DannBleibenDieEreignisseNachvollziehbarAsync()
    {
        var nachher = await Loeschbestand.HistorieAsync(welt.Verbindung);
        Assert.That(nachher, Is.SupersetOf(historie));
        var neueEreignisse = nachher.Except(historie).ToArray();
        Assert.That(neueEreignisse, Has.Length.EqualTo(4));
        Assert.That(neueEreignisse.Count(zeile => zeile.Contains("board.geloescht")), Is.EqualTo(1));
        var verbleibend = new[] { 0, 1, 0 };
        for (var index = 0; index < karten.Length; index++)
        {
            var aufgabe = karten[index].ToString();
            Assert.That(neueEreignisse.Count(zeile => zeile.Contains(aufgabe, StringComparison.OrdinalIgnoreCase)
                && zeile.Contains("aufgabe.board-entfernt")
                && zeile.Contains($"{{\"verbleibend\":{verbleibend[index]}}}")), Is.EqualTo(1), aufgabe);
        }
    }

    public async Task DannWerdenNurSitzungenMitVerwaltungsrechtZugelassenAsync(bool archiviert)
    {
        var vorher = await Loeschbestand.HistorieAsync(welt.Verbindung);
        var bestand = await Loeschbestand.BestandOhneLoeschauditAsync(welt.Verbindung);
        var mira = welt.Cookie("mi");
        await api.PruefeAbweisungAsync(null, null, 401, "anmeldung.erforderlich");
        await api.PruefeSitzungFehltAsync("__Host-kanbanE-sitzung=erfunden");
        var abgemeldet = await welt.SendeAsync(new Apianfrage(HttpMethod.Delete, "/api/sitzung", Cookie: welt.Cookie("ab")));
        Assert.That(abgemeldet.Status, Is.EqualTo(204), abgemeldet.Inhalt);
        await api.PruefeSitzungFehltAsync(welt.Cookie("ab"));
        await welt.GegebenBenutzerAsync("probe", "Probe");
        await Loeschbestand.LassSitzungenAblaufenAsync(welt.Verbindung, "probe");
        await api.PruefeSitzungFehltAsync(welt.Cookie("probe"));
        var key = await welt.KeyVonAsync("mi");
        await api.PruefeAbweisungAsync(null, key, 403, "anmeldung.sitzung-erforderlich");
        await api.PruefeAbweisungAsync(mira, key, 403, "anmeldung.sitzung-erforderlich");
        await api.PruefeAbweisungAsync(null, await welt.KeyVonAsync("sa"), 403, "anmeldung.sitzung-erforderlich");
        var annaNeu = await EingerichteteInstanz.MeldeAnAsync(welt.Instanz, "anna", Rechtevergabe.Passwort);
        await api.PruefeAbweisungAsync(annaNeu, null, 404, "board.nicht-gefunden");
        foreach (var wer in new[] { "tk", "jb" })
        {
            if (archiviert)
            {
                await api.PruefeAbweisungAsync(welt.Cookie(wer), null, 404, "board.nicht-gefunden");
            }
            else
            {
                await api.PruefeAbweisungAsync(welt.Cookie(wer), null, 403, "recht.fehlt");
            }
        }

        Assert.That(await Loeschbestand.HistorieAsync(welt.Verbindung), Is.EqualTo(vorher));
        Assert.That(await Loeschbestand.BestandOhneLoeschauditAsync(welt.Verbindung), Is.EqualTo(bestand));
        await api.PruefeFolgenAsync(mira);
        await api.LoescheAsync(welt.Cookie("sa"));
    }

    public ValueTask DisposeAsync() => welt.DisposeAsync();

    public async Task DannEndenDieOffenenStroemeUndBauWirdGewecktAsync()
    {
        await welt.LegeBoardAnAsync("mi", "Leer");
        var key = await welt.KeyVonAsync("mi");
        await api.PruefeStroemeAsync(welt.Cookie("mi"), welt.Cookie("tk"), welt.Cookie("sa"), key);
    }

    public async Task PruefeLoeschenMitRumpfAsync(string typ, bool gestueckelt)
    {
        var mira = welt.Cookie("mi");
        await api.PruefeLoeschenMitRumpfAsync(welt.Cookie("tk"), typ, gestueckelt, 403);
        Assert.That(await Loeschbestand.HistorieAsync(welt.Verbindung), Is.EqualTo(historie));
        await api.PruefeLoeschenMitRumpfAsync(mira, typ, gestueckelt, 200);
        await api.PruefeZweitesLoeschenAsync(mira);
        await DannBleibenDieEreignisseNachvollziehbarAsync();
    }

    public Task PruefeAdresseBleibtBelegtAsync() => api.PruefeAdresseBleibtBelegtAsync(welt.Cookie("mi"));

    public async Task PruefeSchreibwegeNachLoeschungAsync()
    {
        var mira = welt.Cookie("mi");
        var signal = await new SignalApi(welt.Instanz).AnlegenAsync(welt.Cookie("sa"), "probe", "Löschprobe", "red");
        Assert.That(signal.Status, Is.EqualTo(201), signal.Inhalt);
        var teilaufgabe = Guid.NewGuid();
        var version = await api.LegeTeilaufgabeAsync(karten[1], teilaufgabe, mira);
        await api.LoescheAsync(mira);
        var bevorGeschriebenWird = await Loeschbestand.BestandOhneLoeschauditAsync(welt.Verbindung);
        var historienstand = await Loeschbestand.HistorieAsync(welt.Verbindung);
        var tom = welt.Cookie("tk");
        var key = await welt.KeyVonAsync("mi");
        await api.PruefeSchreibenOhneBoardAsync(karten[0], tom, null);
        await api.PruefeBewegenAufGeloeschtesBoardAsync(karten[1], tom, null);
        await api.PruefeBewegenAufGeloeschtesBoardAsync(karten[1], null, key);
        await api.PruefeAusgliedernAufGeloeschtesBoardAsync(karten[1], teilaufgabe, version, tom, null);
        await api.PruefeAusgliedernAufGeloeschtesBoardAsync(karten[1], teilaufgabe, version, null, key);
        Assert.That(await Loeschbestand.BestandOhneLoeschauditAsync(welt.Verbindung), Is.EqualTo(bevorGeschriebenWird));
        Assert.That(await Loeschbestand.HistorieAsync(welt.Verbindung), Is.EqualTo(historienstand));

        // Der Anleger (Key von mi, seine Rechtezeile bleibt) ändert die Aufgabe ohne Board — nach den Proben der Dritten, die nichts ändern durften.
        await api.PruefeAnlegerSchreibtAufgabeOhneBoardAsync(karten[0], null, key);
    }

    public async Task PruefeHerkunftsgrenzeAsync()
    {
        var mira = welt.Cookie("mi");
        await api.PruefeFremdeHerkunftAsync(mira);
        Assert.That(await Loeschbestand.HistorieAsync(welt.Verbindung), Is.EqualTo(historie));
        await DannIstDasBoardNochDaAsync();
        await api.LoescheAsync(mira);
        await DannBleibenDieEreignisseNachvollziehbarAsync();
    }

    public static async Task PruefeProtokollAsync()
    {
        const string titel = "Markenwort-7Q";
        const string slug = "markenwort-7q";
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync("Debug");
        await welt.LegeBoardAnAsync("mi", titel);
        var recht = await welt.WennGibtAsync("mi", "tk", "bearbeiten", slug);
        Assert.That(recht.Status, Is.EqualTo(200), recht.Inhalt);
        var api = new BoardLoeschApi(welt.Instanz, slug, titel);

        await api.PruefeAbweisungAsync(welt.Cookie("tk"), null, 403, "recht.fehlt");
        await api.PruefeLeeresBoardLoeschenAsync(welt.Cookie("mi"));
        await api.PruefeZweitesLoeschenAsync(welt.Cookie("mi"));

        await welt.Instanz.BeendeGeordnetAsync();
        foreach (var protokoll in new[] { welt.Instanz.Dateiprotokoll(), welt.Instanz.Konsolenprotokoll() })
        {
            var erfolg = protokoll.Single(zeile => zeile.Ereignis == "board.geloescht");
            Assert.That(erfolg.Zahl("boardid"), Is.Positive);
            Assert.That(erfolg.Zahl("karten"), Is.Zero);
            Assert.That(erfolg.Zahl("nurhier"), Is.Zero);
            var gruende = protokoll.Where(zeile => zeile.Ereignis == "board.loeschen-abgewiesen").Select(zeile => zeile.Text("grund"));
            Assert.That(gruende, Does.Contain("recht.fehlt").And.Contain("board.nicht-gefunden"));
        }

        Assert.That(welt.Instanz.RoheDateizeilen(), Has.None.Contains(titel));
        Assert.That(welt.Instanz.Konsolenausgabe(), Has.None.Contains(titel));
    }

    public async Task PruefeLoeschenImBrowserAsync(bool ausArchiv, bool mitNachfolgezeile)
    {
        if (ausArchiv)
        {
            string? folgezeile = null;
            var archivanzahl = 1;
            if (mitNachfolgezeile)
            {
                folgezeile = "Bau";
                archivanzahl = 2;
                var archiv = new BoardarchivApi(welt.Instanz, welt.Cookie("mi"));
                await archiv.ArchiviereAsync("bau", folgezeile);
            }

            await GegebenMiraHatAltsystemArchiviertAsync();
            await using var mira = await welt.MeldeImBrowserAnAsync("mi", dunkel: true, breite: 360);
            await mira.OeffneArchivUeberDenBoardumschalterAsync(Titel, archivanzahl);
            await mira.LoescheBoardMitBestaetigungAsync(Titel, Adresse, ausArchiv, folgezeile);
            return;
        }

        await using var administratorin = await welt.MeldeImBrowserAnAsync("mi", breite: 360);
        await administratorin.OeffneHashAsync($"#/board/{Adresse}/allgemein");
        await administratorin.LoescheBoardMitBestaetigungAsync(Titel, Adresse, ausArchiv);
    }

    public async Task PruefeLoeschwiederholungImBrowserAsync(int status)
    {
        await using var mira = await welt.MeldeImBrowserAnAsync("mi", breite: 360);
        await mira.OeffneHashAsync($"#/board/{Adresse}/allgemein");
        await mira.PruefeLoeschwiederholungAsync(Adresse, status);
        await DannIstDasBoardNochDaAsync();
    }

    public async Task PruefeOffeneSichtenAsync()
    {
        await using var tom = await welt.MeldeImBrowserAnAsync("tk");
        await tom.OeffneHashAsync($"#/board/{Adresse}");
        await tom.Boardsicht.ZeigtTitelAsync(Titel);
        await tom.Beschreibung.WarteBisDerStromOffenIstAsync();
        await using var bau = await welt.MeldeImBrowserAnAsync("tk");
        await bau.OeffneHashAsync("#/board/bau");
        await bau.Boardsicht.ZeigtTitelAsync("Bau");
        await bau.Beschreibung.WarteBisDerStromOffenIstAsync();
        await bau.OeffneGemeinsameKarteFuerLoeschprobeAsync(karten[1], Titel);

        await api.LoescheAsync(welt.Cookie("mi"));

        await tom.PruefeBoardNichtGefundenAsync();
        await tom.NeuLadenAsync();
        await tom.PruefeBoardNichtGefundenAsync();
        await bau.PruefeBoardFehltBeiDerOffenenKarteAsync(Titel);
    }

    public async Task PruefeLoeschzoneNurFuerVerwalterAsync()
    {
        foreach (var wer in new[] { "tk", "jb" })
        {
            await using var browser = await welt.MeldeImBrowserAnAsync(wer);
            await browser.PruefeLoeschzoneFehltAsync(Adresse);
            await api.PruefeAbweisungAsync(welt.Cookie(wer), null, 403, "recht.fehlt");
        }

        Assert.That(await Loeschbestand.HistorieAsync(welt.Verbindung), Is.EqualTo(historie));
        await GegebenMiraHatAltsystemArchiviertAsync();
        foreach (var wer in new[] { "tk", "jb" })
        {
            await using var browser = await welt.MeldeImBrowserAnAsync(wer);
            await browser.PruefeKeineLoeschaktionImArchivAsync();
        }
    }

    public async Task PruefeLoeschfehlerImBrowserAsync(bool folgen, int status, string code, string meldung)
    {
        await using var mira = await welt.MeldeImBrowserAnAsync("mi");
        await mira.OeffneHashAsync($"#/board/{Adresse}/allgemein");
        await mira.PruefeLoeschfehlerAsync(Adresse, folgen, status, code, meldung);
        await DannIstDasBoardNochDaAsync();
    }

    public static async Task PruefeTitelImBrowserAsync()
    {
        const string titel = "<img src=x onerror=\"window.__x=1\">";
        await using var aufgaben = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var slug = await aufgaben.GegebenMiHatBoardAngelegtAsync(titel);
        await using var mira = await aufgaben.GegebenMiImBrowserAufBoardAsync(slug);
        await mira.OeffneAllgemeinUeberEinrichtenAsync();
        await mira.PruefeLoeschtitelBleibtTextAsync(titel, slug);
    }
}
