using KanbanE.AcceptanceTests.Testsprache.Anwendungsregister;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testsprache.Oberflaeche;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Oberflaeche;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class FeldrandKontrastTests
{
    private const double Mindestkontrast = 3;
    private const int BreiteDesktop = 1280;

    [Test]
    public async Task Wenn_Einrichtung_und_Anmeldung_offen_sind_dann_halten_Feldrand_und_Ausnahmen()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        await using var start = await einrichtung.WennEinMenschDieStartseiteOeffnetAsync(Seitenbreite.Breit);
        await start.OeffneAsync();
        var kontrolle = await start.Feldkontrast.MesseBekannteKontrasteAsync();
        Assert.That(kontrolle, Is.EqualTo(new[] { 4.54, 2.11, 21.0, 4.48 }).Within(0.02), "Positivkontrolle: sRGB, OKLCH und transparenter Vorfahr");

        var befunde = new List<string>();
        await TasteAnsichtAbAsync("Einrichtung: Superadmin", start.Feldkontrast, befunde);
        Assert.That((await start.Feldkontrast.MissSichtbareFelderAsync()).Where(feld => feld.IstDeaktiviert).Select(feld => feld.Rand),
            Is.EqualTo(new[] { await start.Feldkontrast.LoeseStileAufAsync("var(--kd-line)") }), "Der noch gesperrte Ablageordner behält den gedämpften Rand");
        await start.KlickeSuperadminAnlegenAsync();
        Assert.That(await start.FeldmeldungAsync("Passwort"), Is.Not.Empty);
        var fehlerfarbe = await start.Feldkontrast.LoeseStileAufAsync("var(--kd-status-error)");
        Assert.That((await start.Feldkontrast.MissSichtbareFelderAsync()).Select(feld => feld.Rand),
            Does.Contain(fehlerfarbe), "Fehlerrand nach echter Formularvalidierung");
        await start.GibPasswoerterEinAsync(SuperadminFestlegen.Beispielpasswort, SuperadminFestlegen.Beispielpasswort);
        await start.KlickeSuperadminAnlegenAsync();
        await start.WarteAufZustandAsync("ablage");
        await TasteAnsichtAbAsync("Einrichtung: Ablageordner", start.Feldkontrast, befunde);

        await using var welt = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        await using var anmeldung = await welt.WennEinMenschDieOberflaecheOeffnetAsync("/");
        await TasteAnsichtAbAsync("Anmeldung", anmeldung.Feldkontrast, befunde);
        foreach (var thema in Enum.GetValues<Feldthema>())
        {
            await anmeldung.Feldkontrast.StelleDarstellungEinAsync(thema, 360);
            var ring = await anmeldung.MissPasswortringNachTabAsync();
            Assert.That(IstErkennbar(ring) && ring.Abstand == 2, Is.True, $"Anmeldung: Tab zum Passwort, Ring außen, {thema}");
        }

        Assert.That(befunde, Is.Empty, string.Join(Environment.NewLine, befunde));
    }

    [Test]
    public async Task Wenn_die_Ansichten_offen_sind_dann_halten_Feldrand_und_Fokusring_drei_zu_eins()
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        await welt.GegebenDieAnwendungAsync("kd", "kanbanD");
        await welt.GegebenDieTeilaufgabenAsync(welt.Login, AnmeldenUndAbmelden.Mi, "Prüfen", 1);
        await RichteKlassengruendeEinAsync(welt);
        var befunde = new List<string>();
        await using (var superadmin = await welt.GegebenDerSuperadminImBrowserAsync(AufgabeLesen.Brett))
        {
            await PruefeUnveraenderteBoardlinienAsync(superadmin.Feldkontrast);
            await RichteGitRemoteEinAsync(superadmin);
            await TasteWegeAbAsync(superadmin, FeldrandAbtastung.AlsSuperadmin(), befunde);
        }

        await using var mi = await welt.GegebenMiImBrowserAsync();
        await TasteWegeAbAsync(mi, FeldrandAbtastung.AlsMitarbeiterin(welt.Login, welt.Rechnung), befunde);
        await welt.GegebenMiStehtUnterPasswortpflichtAsync();
        await mi.NeuLadenAsync();
        await mi.PruefePflichtseiteAsync(AnmeldenUndAbmelden.Mi);
        await TasteAnsichtAbAsync("Passwortpflicht", mi.Feldkontrast, befunde);
        Assert.That(befunde, Is.Empty, string.Join(Environment.NewLine, befunde));
    }

    private static async Task RichteGitRemoteEinAsync(Anmeldeseite superadmin)
    {
        var remotes = superadmin.GitRemotes;
        await remotes.OeffneUeberKontoAsync();
        await remotes.LegeAnAsync(Remotepflege.Gitnas);
        await remotes.ErwarteZeilenAsync(Remotepflege.Gitnas);
    }

    private static async Task RichteKlassengruendeEinAsync(AufgabeLesen welt)
    {
        await welt.GegebenDerSuperadminLegtDieKlasseWiederAnAsync("schwarz", "Schwarz", "#000000");
        await welt.GegebenDerSuperadminLegtDieKlasseWiederAnAsync("weiss", "Weiß", "#ffffff");
        await welt.WennDerSuperadminDieFelderSetztAsync(welt.Login, new { klasse = "schwarz" });
        await welt.WennDerSuperadminDieFelderSetztAsync(welt.Rechnung, new { klasse = "weiss" });
    }

    private static async Task TasteWegeAbAsync(Anmeldeseite seite, IEnumerable<Feldansicht> ansichten, List<string> befunde)
    {
        foreach (var ansicht in ansichten)
        {
            try
            {
                await seite.ZeigeFeldansichtAsync(ansicht);
                await TasteAnsichtAbAsync(ansicht.Name, seite.Feldkontrast, befunde, ansicht.NurSchmal, ansicht.NurWahlfelder);
            }
            catch (Exception fehler) when (fehler is TimeoutException or Microsoft.Playwright.PlaywrightException)
            {
                befunde.Add($"{ansicht.Name}: {fehler.Message}");
            }
        }
    }

    private static async Task TasteAnsichtAbAsync(string ansicht, FeldkontrastImBrowser browser, List<string> befunde, bool nurSchmal = false, bool nurWahlfelder = false)
    {
        await TasteBreiteAbAsync(ansicht, Feldansicht.SchmaleBreite, browser, befunde, nurWahlfelder);
        if (!nurSchmal)
        {
            await TasteBreiteAbAsync(ansicht, BreiteDesktop, browser, befunde, nurWahlfelder);
        }
    }

    private static async Task TasteBreiteAbAsync(string ansicht, int breite, FeldkontrastImBrowser browser, List<string> befunde, bool nurWahlfelder = false)
    {
        if (nurWahlfelder)
        {
            await TasteWahlfelderAbAsync(ansicht, breite, browser, befunde);
            return;
        }

        Feldmessung[] systemdunkel = [];
        foreach (var thema in Enum.GetValues<Feldthema>())
        {
            await browser.StelleDarstellungEinAsync(thema, breite);
            var ort = $"{ansicht} · {thema} · {breite}px";
            var felder = (await browser.MissSichtbareFelderAsync()).Where(feld => !feld.IstDeaktiviert).ToArray();
            var ringe = await browser.MissFokusringeAsync();
            SammleBefunde(ort, felder, ringe, befunde);
            if (thema == Feldthema.Systemdunkel)
            {
                systemdunkel = felder;
            }

            var dunklerRandWeichtAb = thema == Feldthema.Erzwungendunkel && !felder.SequenceEqual(systemdunkel);
            if (dunklerRandWeichtAb)
            {
                befunde.Add($"{ort}: Der erzwungene Feldrand weicht vom Systemthema ab.");
            }
        }
    }

    // Ansicht ohne Textfelder: mindestens ein sichtbares Wahlfeld, und jeder Fokusring hält die Ringregel (3:1, 2 px breit, 2 px Abstand, sichtbar, unterscheidbar).
    private static async Task TasteWahlfelderAbAsync(string ansicht, int breite, FeldkontrastImBrowser browser, List<string> befunde)
    {
        foreach (var thema in Enum.GetValues<Feldthema>())
        {
            await browser.StelleDarstellungEinAsync(thema, breite);
            var ort = $"{ansicht} · {thema} · {breite}px";
            var ringe = await browser.MissFokusringeDerWahlfelderAsync();
            if (ringe.Length == 0)
            {
                befunde.Add($"{ort}: keine Wahlfelder gemessen");
            }

            befunde.AddRange(ringe.Where(ring => !IstErkennbar(ring))
                .Select(ring => $"{ort} · {ring.Name}: Fokus {ring.Kontrast:F2}:1, {ring.Breite}px, Abstand {ring.Abstand}px, sichtbar={ring.IstSichtbar}, unterscheidbar={ring.Unterscheidbar}"));
        }
    }

    private static void SammleBefunde(string ort, Feldmessung[] felder, Ringmessung[] ringe, List<string> befunde)
    {
        if (felder.Length == 0 || ringe.Length != felder.Length)
        {
            befunde.Add($"{ort}: keine Felder oder fehlende Fokusmessung ({felder.Length} Felder, {ringe.Length} Ringe)");
        }

        befunde.AddRange(felder.Where(feld => feld.IstFokussiert)
            .Select(feld => $"{ort} · {feld.Name}: bei der Randmessung noch fokussiert"));
        befunde.AddRange(felder.Where(UnzureichenderRand)
            .Select(feld => $"{ort} · {feld.Name}: Rand {feld.Aussen:F2}:1 außen / {feld.Innen:F2}:1 innen"));
        befunde.AddRange(ringe.Where(ring => !IstErkennbar(ring))
            .Select(ring => $"{ort} · {ring.Name}: Fokus {ring.Kontrast:F2}:1, {ring.Breite}px, Abstand {ring.Abstand}px, sichtbar={ring.IstSichtbar}, unterscheidbar={ring.Unterscheidbar}"));
        if (felder.Length > 0 && ringe.Length > 0)
        {
            TestContext.Progress.WriteLine($"{ort}: {felder.Length} Felder; min. {felder.Min(feld => feld.Aussen):F2}:1 außen / {felder.Min(feld => feld.Innen):F2}:1 innen / {ringe.Min(ring => ring.Kontrast):F2}:1 Fokus");
        }
    }

    private static bool UnzureichenderRand(Feldmessung feld) => feld.Aussen < Mindestkontrast || feld.Innen < Mindestkontrast;

    private static bool IstErkennbar(Ringmessung ring) =>
        ring.Kontrast >= Mindestkontrast && ring.Breite == 2 && Math.Abs(ring.Abstand) == 2 && ring.IstSichtbar && ring.Unterscheidbar;

    private static async Task PruefeUnveraenderteBoardlinienAsync(FeldkontrastImBrowser browser)
    {
        foreach (var thema in Enum.GetValues<Feldthema>())
        {
            await browser.StelleDarstellungEinAsync(thema, BreiteDesktop);
            var alteLinienfarbe = "oklch(0.42 0.018 255)";
            if (thema == Feldthema.Hell)
            {
                alteLinienfarbe = "oklch(0.76 0.014 250)";
            }

            var bestandsfarbe = await browser.LoeseStileAufAsync(alteLinienfarbe);
            Assert.That(await browser.BoardlinienAsync(), Is.EqualTo(new[] { bestandsfarbe, bestandsfarbe }), thema.ToString());
        }
    }
}
