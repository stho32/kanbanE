using KanbanE.AcceptanceTests.Testsprache.Aufgaben;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
public sealed class KarteBewegenTests
{
    [Test]
    public async Task Wenn_Recht_Form_oder_Ziel_fehlen_dann_bleibt_jede_Karte_und_nur_der_Superadmin_darf_ohne_Rechtezeile_bewegen()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await board.MiAsync();
        var jb = await board.JbAsync();
        var karte = await board.GegebenKarteInSpalteAsync("Login reparieren", "Zu erledigen");
        var spalte = await board.SpalteAsync(AufgabeAnlegen.Board, "In Arbeit");
        await board.GegebenMiHatPlanungAngelegtAsync();
        var fremdeKarte = await board.GegebenKarteInSpalteAsync("Fremde Karte", "Zu erledigen", "planung");
        var bestand = await board.BestandAsync();

        var unsichtbar = await board.WennEinClientBewegtAsync(jb, AufgabeAnlegen.Board, karte, spalte);
        var fehlend = await board.WennEinClientBewegtAsync(jb, "gibtsnicht", karte, spalte);
        AufgabeAnlegen.DannWurdeAbgewiesen(unsichtbar, 404, "board.nicht-gefunden");
        Assert.That(fehlend.Status, Is.EqualTo(404));
        Assert.That(fehlend.Inhalt, Is.EqualTo(unsichtbar.Inhalt));

        await board.GegebenJbHatAufEntwicklungDieStufeAsync(1);
        AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennEinClientBewegtAsync(jb, AufgabeAnlegen.Board, karte, spalte), 403, "recht.fehlt");
        AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennEinClientBewegtAsync(null, AufgabeAnlegen.Board, karte, spalte), 401, "anmeldung.erforderlich");
        var unbekannteKarte = await board.WennEinClientBewegtAsync(mi, AufgabeAnlegen.Board, Guid.NewGuid(), spalte);
        AufgabeAnlegen.DannWurdeAbgewiesen(unbekannteKarte, 404, "aufgabe.nicht-gefunden");
        var liegtNichtHier = await board.WennEinClientBewegtAsync(mi, AufgabeAnlegen.Board, fremdeKarte, spalte);
        Assert.That(liegtNichtHier.Status, Is.EqualTo(404));
        Assert.That(liegtNichtHier.Inhalt, Is.EqualTo(unbekannteKarte.Inhalt));
        var fremdeSpalte = await board.SpalteAsync("planung", "In Arbeit");
        AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennEinClientBewegtAsync(mi, AufgabeAnlegen.Board, karte, fremdeSpalte), 400, "spalte.ungueltig");

        var rumpf = $$"""{"aufgabe":"{{karte}}","spalte":{{spalte}}}""";
        AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennEinClientDenZugSendetAsync(mi, rumpf,
            herkunft: "https://fremd.example"), 403, "herkunft.unzulaessig");
        AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennEinClientDenZugSendetAsync(mi, rumpf, "text/plain"), 415, "anfrage.kein-json");
        AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennEinClientDenZugSendetAsync(mi, "{"), 400, "anfrage.ungueltig");
        AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennEinClientDenZugSendetAsync(mi, "{\"aufgabe\":\"keine GUID\"}"), 400, "aufgabe.ungueltig");
        foreach (var index in new[] { "-1", "1.5", "\"1\"", "2147483648" })
        {
            var ungueltig = rumpf[..^1] + ",\"index\":" + index + "}";
            AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennEinClientDenZugSendetAsync(mi, ungueltig), 400, "index.ungueltig");
        }

        AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennEinClientDenZugSendetAsync(mi, rumpf.PadRight(16385)), 413, "anfrage.zu-gross");
        var einMebibyte = rumpf.PadRight(1024 * 1024);
        AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennEinClientDenZugSendetAsync(mi, einMebibyte, gestueckelt: true), 413, "anfrage.zu-gross");
        await board.DannWirdEinGrosserZugSchonNachSeinemAnfangAbgewiesenAsync(mi, rumpf.PadRight(16385));
        Assert.That(await board.BestandAsync(), Is.EqualTo(bestand));
        Assert.That((await board.KartenAsync("Zu erledigen")).Select(eintrag => eintrag.Titel), Is.EqualTo(new[] { "Login reparieren" }));
        Assert.That(await board.KartenAsync("In Arbeit"), Is.Empty, "auch die Zielspalte bleibt nach jeder Abweisung unberührt");

        var bewegt = await board.WennEinClientDenZugSendetAsync(board.Superadmin, rumpf.PadRight(16000));
        Assert.That(bewegt.Status, Is.EqualTo(200), bewegt.Inhalt);
        Assert.That((await board.KartenAsync("In Arbeit")).Select(eintrag => eintrag.Titel), Is.EqualTo(new[] { "Login reparieren" }));
        Assert.That((await board.BestandAsync())[4], Is.EqualTo(bestand[4] + 1));

        var log = await board.ProtokollEnthaeltAsync(zeile => zeile.Ereignis == "aufgabe.bewegen");
        Assert.That(log, Is.True);
        var zeilen = board.Konsolenprotokoll();
        var erfolg = zeilen.Single(zeile => zeile.Ereignis == "aufgabe.bewegen");
        Assert.That(erfolg.Zahl("boardid"), Is.EqualTo(await board.BoardIdAsync(AufgabeAnlegen.Board)));
        Assert.That(erfolg.Text("aufgabeid"), Is.EqualTo(karte.ToString()));
        Assert.That(erfolg.Zahl("vonspalteid"), Is.EqualTo(await board.SpalteAsync(AufgabeAnlegen.Board, "Zu erledigen")));
        Assert.That(erfolg.Zahl("nachspalteid"), Is.EqualTo(spalte));
        Assert.That(erfolg.Text("bewegt"), Is.EqualTo("true"));
        var abweisungen = zeilen.Where(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Text("pfad")?.EndsWith("/bewegen", StringComparison.Ordinal) == true).ToList();
        Assert.That(abweisungen, Is.Not.Empty);
        Assert.That(abweisungen.Select(zeile => zeile.Text("pfad")), Is.All.EqualTo("/api/boards/{slug}/bewegen"));
        Assert.That(zeilen.Where(zeile => zeile.Ereignis.StartsWith("aufgabe.bewegen", StringComparison.Ordinal)).Select(zeile => zeile.Roh),
            Is.All.Not.Contain("Login reparieren").And.All.Not.Contain("entwicklung"));
    }

    [Test]
    public async Task Wenn_ein_Client_in_derselben_Spalte_umsortiert_und_wiederholt_dann_zaehlt_die_Stelle_ohne_die_Karte()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        const string spaltenname = "In Arbeit";
        var c = await board.GegebenKarteInSpalteAsync("Server warten", spaltenname);
        var b = await board.GegebenKarteInSpalteAsync("Bericht schreiben", spaltenname);
        await board.GegebenKarteInSpalteAsync("Anmeldung prüfen", spaltenname);
        var spalte = await board.SpalteAsync(AufgabeAnlegen.Board, spaltenname);
        var mi = await board.MiAsync();
        var vorher = await board.BestandAsync();

        await EmpfangeZugAsync(b, 2, false, "Anmeldung prüfen", "Bericht schreiben", "Server warten");
        await EmpfangeZugAsync(b, 3, true, "Anmeldung prüfen", "Server warten", "Bericht schreiben");
        await EmpfangeZugAsync(b, 4, false, "Anmeldung prüfen", "Server warten", "Bericht schreiben");
        await EmpfangeZugAsync(b, 100, false, "Anmeldung prüfen", "Server warten", "Bericht schreiben");
        await EmpfangeZugAsync(c, 1, true, "Server warten", "Anmeldung prüfen", "Bericht schreiben");
        Assert.That(await board.BestandAsync(), Is.EqualTo(vorher));

        async Task EmpfangeZugAsync(Guid karte, int platz, bool bewegt, params string[] reihenfolge)
        {
            var antwort = await board.WennEinClientBewegtAsync(mi, AufgabeAnlegen.Board, karte, spalte, platz);
            Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
            using var dokument = System.Text.Json.JsonDocument.Parse(antwort.Inhalt);
            Assert.That(dokument.RootElement.GetProperty("bewegt").GetBoolean(), Is.EqualTo(bewegt));
            Assert.That(antwort.Inhalt, Does.Not.Contain("position").IgnoreCase);
            Assert.That((await board.KartenAsync(spaltenname)).Select(eintrag => eintrag.Titel), Is.EqualTo(reihenfolge));
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_die_Ziehschwelle_erreicht_ist_dann_hebt_sich_die_Karte_bis_zum_Abbruch(bool mitTouch)
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await board.GegebenKarteInSpalteAsync("Login reparieren", "Zu erledigen");
        var vorher = await board.BestandAsync();
        await using var seite = await board.GegebenMiImBrowserAufEntwicklungAsync(new(mitTouch, false));

        await seite.Boardsicht.PruefeZiehschwelleAsync(mitTouch);

        Assert.That(await board.BestandAsync(), Is.EqualTo(vorher));
        Assert.That((await board.KartenAsync("Zu erledigen")).Select(karte => karte.Titel), Is.EqualTo(new[] { "Login reparieren" }));
    }

    [TestCase(2, true)]
    [TestCase(2, false)]
    [TestCase(null, false)]
    public async Task Wenn_mi_eine_Karte_in_eine_andere_Spalte_legt_dann_bleibt_sie_dort_und_die_Historie_waechst_einmal(int? platz, bool imBrowser)
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        const string titel = "Login reparieren";
        const string ziel = "In Arbeit";
        string[] anfang = ["Anmeldung prüfen", "Bericht schreiben", "Server warten"];
        foreach (var andereKarte in anfang.Reverse())
        {
            await board.GegebenKarteInSpalteAsync(andereKarte, ziel);
        }

        var karte = await board.GegebenKarteInSpalteAsync(titel, "Zu erledigen");
        Assert.That((await board.KartenAsync(ziel)).Select(eintrag => eintrag.Titel), Is.EqualTo(anfang));
        var bestandVorher = await board.BestandAsync();
        var beginn = DateTimeOffset.UtcNow;

        await board.WennMiKarteAnPlatzLegtAsync(karte, titel, platz, imBrowser);

        var erwartet = anfang.ToList();
        erwartet.Insert(platz.GetValueOrDefault(1) - 1, titel);
        Assert.That((await board.KartenAsync(ziel)).Select(eintrag => eintrag.Titel), Is.EqualTo(erwartet));
        Assert.That(await board.KartenAsync("Zu erledigen"), Is.Empty);
        var bestandNachher = await board.BestandAsync();
        Assert.That(bestandNachher[4], Is.EqualTo(bestandVorher[4] + 1), "genau ein Spaltenwechsel");
        Assert.That(bestandNachher[3], Is.EqualTo(bestandVorher[3]), "kein zweites Aufgabenereignis");
        await board.DannStehtEinWechselMitPersonUndZeitInDerHistorieAsync(karte, beginn);
    }
}
