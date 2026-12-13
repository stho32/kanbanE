using KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
public sealed class BoarduebersichtImBrowserTests
{
    [TestCase(0)]
    [TestCase(500)]
    public async Task ArchivReiter_ignoriert_alte_Antworten(int verzoegerung)
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await using var seite = await welt.MeldeImBrowserAnAsync("mi", pfad: "/#/boards");
        await seite.Uebersicht.PruefeReiterwechselAsync(verzoegerung);
    }

    [Test]
    public async Task ArchivReiter_blaettert_und_sucht_ohne_den_Zaehler_zu_filtern()
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        var api = new BoardarchivApi(welt.Instanz, welt.Cookie("mi"));
        foreach (var titel in Enumerable.Range(1, 26).Select(n => $"Akte{n}").Append("Altsystem"))
        {
            await welt.LegeBoardAnAsync("mi", titel);
            await api.ArchiviereAsync(titel.ToLowerInvariant(), titel);
        }
        await using var seite = await welt.MeldeImBrowserAnAsync("mi", pfad: "/#/archiv");
        await seite.Uebersicht.PruefeArchivsucheAsync();
    }

    [Test]
    public async Task ArchivReiter_loescht_die_mittlere_Zeile()
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        var api = new BoardarchivApi(welt.Instanz, welt.Cookie("mi"));
        foreach (var titel in new[] { "Archiv 2019", "Altakte", "Altsystem" })
        {
            await welt.LegeBoardAnAsync("mi", titel);
            var slug = titel.ToLowerInvariant().Replace(' ', '-');
            await api.MerkeBenutzungAsync(slug);
            await api.ArchiviereAsync(slug, titel);
        }
        await using var seite = await welt.MeldeImBrowserAnAsync("mi", pfad: "/#/archiv");
        await seite.Uebersicht.PruefeArchivmitteAsync();
    }

    [Test]
    public async Task ArchivReiter_zeigt_beide_Boards_und_ihre_Aktionen()
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await welt.LegeBoardAnAsync("mi", "Altsystem");
        await welt.LegeBoardAnAsync("mi", "Altakte");
        Assert.That((await welt.WennGibtAsync("mi", "tk", "bearbeiten", "altsystem")).Status, Is.EqualTo(200));
        var api = new BoardarchivApi(welt.Instanz, welt.Cookie("mi"));
        await api.LegeDreiKartenAnAsync("altsystem", "entwicklung", welt.Verbindung);
        await api.ArchiviereAsync("altsystem", "Altsystem");
        await api.ArchiviereAsync("altakte", "Altakte");
        await using var tom = await welt.MeldeImBrowserAnAsync("tk", pfad: "/#/archiv");
        await tom.Uebersicht.PruefeArchivangebotAsync(false);
        await using var mira = await welt.MeldeImBrowserAnAsync("mi", pfad: "/#/archiv");
        await mira.Uebersicht.PruefeArchivReiterAsync();
        Assert.That(mira.ApiAnfragen, Has.Some.StartWith("GET /api/board-uebersicht"));
        Assert.That(mira.ApiAnfragen, Has.None.StartWith("GET /api/archivierte-boards"));
    }

    [TestCase("jb", "eingeladen", false)]
    [TestCase("tk", "bearbeiten", false)]
    [TestCase("mi", "administrator", true)]
    [TestCase("sa", "ohne", true)]
    [TestCase("sa", "eingeladen", true)]
    public async Task ArchivReiter_Angebot_entspricht_Server(string wer, string rolle, bool erlaubt)
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        foreach (var titel in new[] { "Altsystem", "Loeschprobe", "Vorlage", "Archivprobe" })
        {
            await welt.LegeBoardAnAsync("mi", titel);
            if (wer is "jb" or "tk")
                Assert.That((await welt.WennGibtAsync("mi", wer, rolle, titel.ToLowerInvariant())).Status, Is.EqualTo(200));
        }
        var api = new BoarduebersichtApi(welt);
        if (wer == "sa" && rolle == "eingeladen") await api.GegebenSuperadminMitEinladungAsync();
        var archiv = new BoardarchivApi(welt.Instanz, welt.Cookie("mi"));
        await archiv.ArchiviereAsync("altsystem", "Altsystem");
        await archiv.ArchiviereAsync("loeschprobe", "Loeschprobe");
        await using var seite = await welt.MeldeImBrowserAnAsync(wer == "sa" ? "superadmin" : wer, pfad: "/#/archiv");
        await seite.Uebersicht.PruefeArchivangebotAsync(erlaubt);
        await api.PruefeArchivaktionenAsync(wer, erlaubt);
    }

    [Test]
    public async Task Archivieren_fuehrt_zur_vorigen_Zeile_und_zuletzt_zur_Ueberschrift()
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await welt.LegeBoardAnAsync("mi", "Altsystem");
        await using var seite = await welt.MeldeImBrowserAnAsync("mi", pfad: "/#/boards?sortierung=titel");
        await seite.Uebersicht.PruefeLetzteZeilenBeimArchivierenAsync();
    }

    [Test]
    public async Task Loeschen_in_der_Mitte_fuehrt_zur_folgenden_Zeile()
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        var api = new BoardarchivApi(welt.Instanz, welt.Cookie("mi"));
        foreach (var titel in new[] { "Planung", "Altsystem", "Bau" })
        {
            await welt.LegeBoardAnAsync("mi", titel);
            await api.MerkeBenutzungAsync(titel.ToLowerInvariant());
        }
        await using var seite = await welt.MeldeImBrowserAnAsync("mi", pfad: "/#/boards");
        await seite.Uebersicht.PruefeMitteAsync();
    }

    [TestCase("jb", "eingeladen", false)]
    [TestCase("tk", "bearbeiten", false)]
    [TestCase("mi", "administrator", true)]
    [TestCase("sa", "ohne", true)]
    [TestCase("sa", "eingeladen", true)]
    public async Task Angebot_und_Server_stimmen_fuer_alle_vier_Aktionen_ueberein(string wer, string rolle, bool erlaubt)
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        string[] titel = ["Altsystem", "Vorlage", "Archivprobe", "Loeschprobe"];
        foreach (var name in titel)
        {
            await welt.LegeBoardAnAsync("mi", name);
            if (wer is "jb" or "tk")
            {
                var antwort = await welt.WennGibtAsync("mi", wer, rolle, name.ToLowerInvariant());
                Assert.That(antwort.Status, Is.EqualTo(200));
            }
        }
        var api = new BoarduebersichtApi(welt);
        if (wer == "sa" && rolle == "eingeladen") await api.GegebenSuperadminMitEinladungAsync();
        var anmeldung = wer == "sa" ? "superadmin" : wer;
        await using var seite = await welt.MeldeImBrowserAnAsync(anmeldung, pfad: "/#/boards");
        foreach (var name in titel) await seite.Uebersicht.PruefeAngebotAsync(name, erlaubt);
        await api.PruefeVierAktionenAsync(wer, erlaubt);
    }

    [Test]
    public async Task Mira_verwaltet_Altsystem_nicht_Bau_und_legt_Planung_an()
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await welt.LegeBoardAnAsync("mi", "Altsystem");
        await welt.LegeBoardAnAsync("tk", "Bau");
        Assert.That((await welt.WennGibtAsync("tk", "mi", "bearbeiten", "bau")).Status, Is.EqualTo(200));
        Assert.That((await welt.WennGibtAsync("mi", "tk", "bearbeiten", "altsystem")).Status, Is.EqualTo(200));
        await using var seite = await welt.MeldeImBrowserAnAsync("mi", pfad: "/#/boards");
        await seite.Uebersicht.PruefeAngebotAsync("Bau", false);
        await seite.Uebersicht.PruefeAngebotAsync("Altsystem", true);
        await seite.Uebersicht.PruefeArchivierungAsync();
        await seite.Uebersicht.LegePlanungAnAsync(true);
        await seite.Boardsicht.ZeigtTitelAsync("Planung 2027");
    }

    [Test]
    public async Task Neues_Board_auch_ohne_Zeilen()
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await using var seite = await welt.MeldeImBrowserAnAsync("ab", pfad: "/#/boards");
        await seite.Uebersicht.PruefeLeerAsync();
        await seite.Uebersicht.LegePlanungAnAsync(false);
        await seite.Boardsicht.ZeigtTitelAsync("Planung 2027");
    }

    [TestCase("Öffnen")]
    [TestCase("Einrichten")]
    [TestCase("Duplizieren …")]
    [TestCase("Löschen …")]
    public async Task Zeilenaktion_am_Telefon(string aktion)
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await welt.LegeBoardAnAsync("mi", "Altsystem");
        await using var seite = await welt.MeldeImBrowserAnAsync("mi", breite: 360, pfad: "/#/boards?sortierung=titel");
        await seite.Uebersicht.PruefeAktionAsync(aktion);
    }

    [TestCase("Duplizieren …")]
    [TestCase("Löschen …")]
    public async Task Kein_Board_mehr_bei_der_Zeilenaktion(string aktion)
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await welt.LegeBoardAnAsync("mi", "Altsystem");
        await using var seite = await welt.MeldeImBrowserAnAsync("mi", pfad: "/#/boards");
        await seite.Uebersicht.PruefeAngebotAsync("Altsystem", true);
        var antwort = await welt.SendeAsync(new Apianfrage(HttpMethod.Delete, "/api/boards/altsystem", Cookie: welt.Cookie("sa")));
        Assert.That(antwort.Status, Is.EqualTo(200));
        await seite.Uebersicht.PruefeEntfallAsync(aktion);
    }

    [TestCase(403)]
    [TestCase(404)]
    [TestCase(401)]
    public async Task Verlorener_Zugriff_beim_Archivieren(int status)
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await welt.LegeBoardAnAsync("mi", "Altsystem");
        await using var seite = await welt.MeldeImBrowserAnAsync("mi", pfad: "/#/boards");
        await seite.Uebersicht.BeginneArchivierungAsync();
        if (status == 403)
        {
            Assert.That((await welt.WennGibtAsync("mi", "tk", "administrator", "altsystem")).Status, Is.EqualTo(200));
            Assert.That((await welt.WennGibtAsync("sa", "mi", "bearbeiten", "altsystem")).Status, Is.EqualTo(200));
        }
        if (status == 404)
        {
            var antwort = await welt.SendeAsync(new Apianfrage(HttpMethod.Delete, "/api/boards/altsystem", Cookie: welt.Cookie("sa")));
            Assert.That(antwort.Status, Is.EqualTo(200));
        }
        await seite.Uebersicht.PruefeVerlustAsync(status);
    }

    [Test]
    public async Task Mira_blaettert_durch_ihre_27_Boards_sucht_und_oeffnet_das_Archiv()
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await GegebenMirasBoardsAsync(welt);
        await using var seite = await welt.MeldeImBrowserAnAsync("mi", pfad: "/#/board/bau");
        await seite.Boardsicht.ZeigtTitelAsync("Bau");
        await seite.Boardwechsel.OeffneAsync();
        seite.VergissApiAnfragen();
        await seite.Uebersicht.OeffneAlleAsync(1);
        await seite.Uebersicht.PruefeListeUndSucheAsync();
        Assert.That(seite.SchreibendeApiAnfragen(), Is.Empty);
        await seite.Uebersicht.PruefeArchivUndVerlaufAsync();
    }

    private static async Task GegebenMirasBoardsAsync(Rechtevergabe welt)
    {
        await welt.LegeBoardAnAsync("tk", "Geheim");
        await welt.LegeBoardAnAsync("tk", "Bau");
        await welt.LegeBoardAnAsync("tk", "Planung");
        Assert.That((await welt.WennGibtAsync("tk", "mi", "bearbeiten", "bau")).Status, Is.EqualTo(200));
        Assert.That((await welt.WennGibtAsync("tk", "mi", "eingeladen", "planung")).Status, Is.EqualTo(200));
        for (var nummer = 1; nummer <= 23; nummer++)
        {
            await welt.LegeBoardAnAsync("mi", $"Zusatz {nummer}");
        }
        await welt.LegeBoardAnAsync("mi", "Altsystem");
        await welt.LegeBoardAnAsync("mi", "Akte");
        var boards = new BoardarchivApi(welt.Instanz, welt.Cookie("mi"));
        await boards.LegeDreiKartenAnAsync("altsystem", "akte", welt.Verbindung);
        await boards.ArchiviereAsync("akte", "Akte");
        await boards.MerkeBenutzungAsync("altsystem");
        await boards.MerkeBenutzungAsync("bau");
    }

    [Test]
    public async Task Ohne_Boards_ist_Alle_auch_ohne_Treffer_per_Pfeil_erreichbar()
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await using var seite = await welt.MeldeImBrowserAnAsync("ab");
        await seite.Boardwechsel.OeffneAsync();
        seite.VergissApiAnfragen();
        await seite.Boardwechsel.SucheAsync("xyz");
        await seite.Boardwechsel.ZeigtHinweisAsync("Keine Treffer");
        await seite.Uebersicht.OeffneAlleAsync(0);
        await seite.Uebersicht.PruefeLeerAsync();
    }

    [Test]
    public async Task Direkte_Adresse_zeigt_die_Reiter_und_erlaubt_den_Rueckweg()
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await using var seite = await welt.MeldeImBrowserAnAsync("mi", pfad: "/#/boards");
        await seite.Uebersicht.PruefeEinstiegAsync();
        await seite.Uebersicht.PruefeArchivUndVerlaufAsync(0);
    }

    [TestCase(0)]
    [TestCase(500)]
    public async Task Nachladen_wiederholt_nur_die_fehlende_Seite_und_beachtet_die_Sitzung(int verzoegerung)
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await using var seite = await welt.MeldeImBrowserAnAsync("mi", dunkel: true, breite: 360);
        await seite.Uebersicht.PruefeLadezustaendeAsync(verzoegerung);
    }

    [Test]
    public async Task Spaete_Treffer_ersetzen_die_neuere_Suche_nicht()
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await using var seite = await welt.MeldeImBrowserAnAsync("mi", pfad: "/#/boards");
        await seite.Uebersicht.PruefeSuchwechselAsync();
    }
}
