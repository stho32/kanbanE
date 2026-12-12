using KanbanE.AcceptanceTests.Testsprache.Oberflaeche;
using KanbanE.AcceptanceTests.Treiber;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Oberflaeche;

// Browser-E2E ohne Interactor (R00046, Abschnitt Tests): Sichtbarkeit, Stelle, Tastatur, Fokus und Breite sind Browser-Eigenes;
// das Ziel „zuletzt benutztes Board“ prüfen BoardAnsehenTests über die API.
[TestFixture]
[Category("Akzeptanz")]
public sealed class RueckwegImBrowserTests
{
    private const string NeuesPasswort = "neues-passwort-2026";

    [TestCase(Rueckwegwahl.Klick, 1280)]
    [TestCase(Rueckwegwahl.UmschaltTabVomSeitentitel, 1280)]
    [TestCase(Rueckwegwahl.TabAusDerKopfzeile, 1280)]
    [TestCase(Rueckwegwahl.Tippen, 360)]
    public async Task Wenn_mi_von_einer_kontoseite_zurueck_zum_board_waehlt_dann_zeigt_kanbanE_entwicklung_mit_fokus_auf_dem_board(Rueckwegwahl wahl, int breite)
    {
        await using var fall = await Rueckweg.GegebenEingerichteteInstanzAsync();
        await using var mi = await fall.MeldeImBrowserAnAsync(Rueckweg.Mi, breite);
        await fall.GegebenHatZuletztAngesehenAsync(mi, Rueckweg.Mi, Rueckweg.Entwicklung, "Entwicklung");

        foreach (var kontoseite in new[] { Rueckweg.Keys, Rueckweg.Personen, Rueckweg.Passwort })
        {
            await mi.Rueckweg.OeffneUeberKontomenueAsync(kontoseite);
            await Expect(mi.Rueckweg.Seitentitel).ToHaveTextAsync(kontoseite);
            var adresseDerKontoseite = mi.Adresse;
            await PruefeLageAufDemTelefonAsync(mi, breite, kontoseite);
            var istPasswortseite = kontoseite == Rueckweg.Passwort;
            if (istPasswortseite)
            {
                await mi.TippePasswoerterAsync("einmalwert-bisher", "einmalwert-neu", "einmalwert-neu");
                await mi.Rueckweg.Seitentitel.FocusAsync();
            }

            await mi.Rueckweg.WaehleZumBoardAsync(wahl);
            await Rueckweg.DannZeigtDasBoardMitFokusAsync(mi, Rueckweg.Entwicklung, "Entwicklung");

            await mi.ZurueckAsync();
            await Expect(mi.Rueckweg.Seitentitel).ToHaveTextAsync(kontoseite);
            Assert.That(mi.Adresse, Is.EqualTo(adresseDerKontoseite), "Browser-Zurück führt auf die verlassene Seite");
            if (istPasswortseite)
            {
                await mi.PruefePassworteingabenAsync("", "", "");
            }

            await mi.Rueckweg.WechsleZurAdresseAsync("#/board/" + Rueckweg.Entwicklung);
            await Rueckweg.DannZeigtDasBoardMitFokusAsync(mi, Rueckweg.Entwicklung, "Entwicklung");
        }

        Assert.That(mi.Konsolenfehler, Is.Empty);
    }

    private static async Task PruefeLageAufDemTelefonAsync(Anmeldeseite seite, int breite, string kontoseite)
    {
        var istTelefon = breite < 600;
        if (!istTelefon)
        {
            return;
        }

        var lage = await seite.Rueckweg.LageAsync();
        Assert.Multiple(() =>
        {
            Assert.That(lage.Hoehe, Is.GreaterThanOrEqualTo(48), kontoseite + ": Zielhöhe bei Touch");
            Assert.That(lage.ScrolltWaagerecht, Is.False, kontoseite + ": kein waagrechtes Scrollen");
            Assert.That(lage.Rechts, Is.LessThanOrEqualTo(lage.Fensterbreite), kontoseite + ": ganz im Sichtbereich");
        });
    }

    [TestCase(1280)]
    [TestCase(360)]
    public async Task Wenn_sa_jede_seite_aus_kontomenue_und_instanznavigation_oeffnet_dann_traegt_jede_genau_einen_rueckweg_an_derselben_stelle_der_auf_entwicklung_fuehrt(int breite)
    {
        await using var fall = await Rueckweg.GegebenEingerichteteInstanzAsync();
        await using var sa = await fall.MeldeImBrowserAnAsync(Rueckweg.Sa, breite);
        await fall.GegebenHatZuletztAngesehenAsync(sa, Rueckweg.Sa, Rueckweg.Entwicklung, "Entwicklung");
        var adressen = await sa.Rueckweg.AdressenAusKontomenueUndInstanznavigationAsync();
        Assert.That(adressen, Is.SupersetOf(new[] { "#/konto/passwort", "#/konto/keys", "#/benutzer",
            "#/instanz/ablage", "#/instanz/klassen", "#/instanz/signale", "#/instanz/anwendungen", "#/instanz/transkripte" }));

        // Unter 600 px wechseln die beiden Boardlinks ins Kontomenü (R00116), nicht in die Instanznavigation (R00046).
        var boardseiten = new Dictionary<string, string>
        {
            ["#/board/entwicklung/allgemein"] = "Allgemein",
            ["#/board/entwicklung/rechte"] = "Rechte"
        };
        var istTelefon = breite < 600;
        if (istTelefon)
        {
            Assert.That(adressen, Is.SupersetOf(boardseiten.Keys));
        }

        var befunde = new List<string>();
        Rueckweglage? ersteLage = null;
        foreach (var adresse in adressen)
        {
            await sa.Rueckweg.WechsleZurAdresseAsync(adresse);
            await sa.Rueckweg.WarteBisEineSeiteOhneBoardStehtAsync();
            await Expect(sa.Rueckweg.Seitentitel.First).ToBeVisibleAsync();
            var istBoardseite = boardseiten.TryGetValue(adresse, out var titel);
            if (istBoardseite)
            {
                await Expect(sa.Rueckweg.Seitentitel).ToContainTextAsync(titel!);
                await Rueckweg.DannTraegtDieSeiteKeinenRueckwegAsync(sa, adresse);
                await sa.Rueckweg.WechsleZurAdresseAsync("#/board/" + Rueckweg.Entwicklung);
                await Rueckweg.DannZeigtDasBoardMitFokusAsync(sa, Rueckweg.Entwicklung, "Entwicklung");
                continue;
            }

            var anzahl = await sa.Rueckweg.ZumBoard.CountAsync();
            if (anzahl != 1)
            {
                befunde.Add($"{adresse}: {anzahl} Rückwege");
                continue;
            }

            var lage = await sa.Rueckweg.LageAsync();
            if (ersteLage is null)
            {
                ersteLage = lage;
            }

            befunde.AddRange(BefundeZurLage(adresse, lage, ersteLage, breite));
            var istKontoseite = !adresse.StartsWith("#/instanz/", StringComparison.Ordinal);
            var zeigtDenInstanzweg = await sa.Rueckweg.ZurInstanz.IsVisibleAsync();
            if (zeigtDenInstanzweg != istKontoseite)
            {
                befunde.Add($"{adresse}: Einstellungen der Instanz sichtbar = {zeigtDenInstanzweg}");
            }

            TestContext.Out.WriteLine("Rückweg von " + adresse);
            await sa.Rueckweg.WaehleZumBoardAsync(Wahl(breite));
            await Rueckweg.DannZeigtDasBoardMitFokusAsync(sa, Rueckweg.Entwicklung, "Entwicklung");
        }

        Assert.That(befunde, Is.Empty);
        await Rueckweg.DannTraegtDieSeiteKeinenRueckwegAsync(sa, "das Board");
        Assert.That(sa.Konsolenfehler, Is.Empty);
    }

    private static List<string> BefundeZurLage(string adresse, Rueckweglage lage, Rueckweglage ersteLage, int breite)
    {
        var befunde = BefundeZurStelle(adresse, lage, ersteLage);
        befunde.AddRange(BefundeZurGroesse(adresse, lage, breite));
        return befunde;
    }

    private static List<string> BefundeZurStelle(string adresse, Rueckweglage lage, Rueckweglage ersteLage)
    {
        var befunde = new List<string>();
        var stehtAnDerselbenStelle = Math.Abs(lage.Links - ersteLage.Links) < 0.5 && Math.Abs(lage.Oben - ersteLage.Oben) < 0.5;
        if (!stehtAnDerselbenStelle)
        {
            befunde.Add($"{adresse}: Stelle {lage.Links}/{lage.Oben} statt {ersteLage.Links}/{ersteLage.Oben}");
        }

        var stehtDirektUnterDerKopfzeile = Math.Abs(lage.Oben - lage.KopfUnten) < 0.5;
        if (!stehtDirektUnterDerKopfzeile)
        {
            befunde.Add($"{adresse}: Leiste bei {lage.Oben}, Kopfzeile endet bei {lage.KopfUnten}");
        }

        return befunde;
    }

    private static List<string> BefundeZurGroesse(string adresse, Rueckweglage lage, int breite)
    {
        var befunde = new List<string>();
        var mindesthoehe = 24;
        if (breite < 600)
        {
            mindesthoehe = 48;
        }

        if (lage.Hoehe < mindesthoehe)
        {
            befunde.Add($"{adresse}: Höhe {lage.Hoehe} unter {mindesthoehe}");
        }

        var istGanzSichtbar = !lage.ScrolltWaagerecht && lage.Rechts <= lage.Fensterbreite;
        if (!istGanzSichtbar)
        {
            befunde.Add($"{adresse}: waagrechtes Scrollen oder rechts abgeschnitten");
        }

        return befunde;
    }

    private static Rueckwegwahl Wahl(int breite)
    {
        if (breite < 600)
        {
            return Rueckwegwahl.Tippen;
        }

        return Rueckwegwahl.Klick;
    }

    [Test]
    public async Task Wenn_mi_ihr_passwort_geaendert_hat_dann_fuehrt_genau_ein_link_zum_board_und_keiner_heisst_zur_startseite()
    {
        await using var fall = await Rueckweg.GegebenEingerichteteInstanzAsync();
        await using var mi = await fall.MeldeImBrowserAnAsync(Rueckweg.Mi);
        await fall.GegebenHatZuletztAngesehenAsync(mi, Rueckweg.Mi, Rueckweg.Entwicklung, "Entwicklung");

        await mi.OeffnePasswortaenderungAsync();
        await mi.TippePasswoerterAsync(Testsprache.Benutzer.AnmeldenUndAbmelden.PasswortVonMi, NeuesPasswort, NeuesPasswort);
        await mi.SendePasswortaenderungAsync();
        await mi.PruefePassworterfolgAsync();

        await Expect(mi.Rueckweg.LinksZumBoard).ToHaveCountAsync(1);
        await Expect(mi.Rueckweg.ZumBoard).ToHaveCountAsync(1);
        await Expect(mi.Rueckweg.Startseitenlinks).ToHaveCountAsync(0);
        await mi.Rueckweg.WaehleZumBoardAsync(Rueckwegwahl.Klick);
        await Rueckweg.DannZeigtDasBoardMitFokusAsync(mi, Rueckweg.Entwicklung, "Entwicklung");
    }

    [Test]
    public async Task Wenn_sa_auf_einer_kontoseite_einstellungen_der_instanz_waehlt_dann_zeigen_sich_die_einstellungen_im_bereich_signale()
    {
        await using var fall = await Rueckweg.GegebenEingerichteteInstanzAsync();
        await using var sa = await fall.MeldeImBrowserAnAsync(Rueckweg.Sa);

        foreach (var kontoseite in Rueckweg.Kontoseiten)
        {
            await sa.Rueckweg.OeffneUeberKontomenueAsync(kontoseite);
            await Expect(sa.Rueckweg.ZurInstanz).ToBeVisibleAsync();
            var instanzweg = await sa.Rueckweg.ZurInstanz.BoundingBoxAsync();
            var rueckweg = await sa.Rueckweg.ZumBoard.BoundingBoxAsync();
            Assert.That(instanzweg!.X, Is.GreaterThan(rueckweg!.X + rueckweg.Width - 1), kontoseite + ": Einstellungen der Instanz rechts neben dem Rückweg");

            await sa.Rueckweg.WaehleZurInstanzAsync();
            await sa.Rueckweg.AdresseEndetAufAsync("#/instanz/signale");
            await Expect(sa.Rueckweg.Seitentitel).ToHaveTextAsync("Signale");
            await Expect(sa.Rueckweg.Seitentitel).ToBeFocusedAsync();
            await Expect(sa.Rueckweg.ZurInstanz).ToHaveCountAsync(0);
            await Expect(sa.Rueckweg.ZumBoard).ToHaveCountAsync(1);
        }
    }

    [Test]
    public async Task Wenn_mi_ohne_instanzrecht_eine_kontoseite_oeffnet_dann_steht_dort_nur_zurueck_zum_board()
    {
        await using var fall = await Rueckweg.GegebenEingerichteteInstanzAsync();
        await using var mi = await fall.MeldeImBrowserAnAsync(Rueckweg.Mi);

        foreach (var kontoseite in Rueckweg.Kontoseiten)
        {
            await mi.Rueckweg.OeffneUeberKontomenueAsync(kontoseite);
            await Expect(mi.Rueckweg.ZumBoard).ToHaveCountAsync(1);
            await Expect(mi.Rueckweg.ZurInstanz).ToHaveCountAsync(0);
            Assert.That(await mi.Rueckweg.ZurInstanz.CountAsync(), Is.Zero, kontoseite);
        }
    }

    [Test]
    public async Task Wenn_jb_ohne_board_zurueck_zum_board_waehlt_dann_steht_noch_kein_board_ohne_fehlermeldung()
    {
        await using var fall = await Rueckweg.GegebenEingerichteteInstanzAsync();
        await using var jb = await fall.MeldeImBrowserAnAsync(Rueckweg.Jb);

        await jb.Rueckweg.OeffneUeberKontomenueAsync(Rueckweg.Passwort);
        await jb.Rueckweg.WaehleZumBoardAsync(Rueckwegwahl.Klick);

        await jb.Boardsicht.ZeigtHinweisAsync("kein-board", "Noch kein Board", "Über den Board-Umschalter oben legst du ein Board an.", false);
        await jb.Boardsicht.KeineSichtbareMeldungAsync();
        await jb.Rueckweg.FokusLiegtImBoardAsync();
        Assert.That(await jb.Rueckweg.SichtbarkeitDesFokusImBoardAsync(), Is.EqualTo("ok"));
    }

    [Test]
    public async Task Wenn_das_zuletzt_benutzte_board_nicht_mehr_sichtbar_ist_dann_fuehrt_der_rueckweg_auf_das_davor_benutzte()
    {
        await using var fall = await Rueckweg.GegebenEingerichteteInstanzAsync();
        await using var mi = await fall.MeldeImBrowserAnAsync(Rueckweg.Mi);
        await fall.GegebenHatZuletztAngesehenAsync(mi, Rueckweg.Mi, Rueckweg.Entwicklung, "Entwicklung");
        await fall.GegebenHatZuletztAngesehenAsync(mi, Rueckweg.Mi, Rueckweg.Personal, "Personal");
        await fall.GegebenMiVerliertDasRechtAufAsync(Rueckweg.Personal);

        await mi.Rueckweg.OeffneUeberKontomenueAsync(Rueckweg.Keys);
        await mi.Rueckweg.WaehleZumBoardAsync(Rueckwegwahl.Klick);

        await Rueckweg.DannZeigtDasBoardMitFokusAsync(mi, Rueckweg.Entwicklung, "Entwicklung");
    }

    [Test]
    public async Task Wenn_board_rechte_anmeldung_einrichtung_und_passwortpflicht_angezeigt_werden_dann_traegt_keine_einen_rueckweg()
    {
        await using var fall = await Rueckweg.GegebenEingerichteteInstanzAsync();
        await using var sa = await fall.MeldeImBrowserAnAsync(Rueckweg.Sa);
        await fall.GegebenHatZuletztAngesehenAsync(sa, Rueckweg.Sa, Rueckweg.Entwicklung, "Entwicklung");
        await Rueckweg.DannTraegtDieSeiteKeinenRueckwegAsync(sa, "das Board");

        await sa.Rueckweg.OeffneUeberKontomenueAsync(Rueckweg.Keys);
        await Expect(sa.Rueckweg.ZumBoard).ToHaveCountAsync(1);

        await sa.Rueckweg.WechsleZurAdresseAsync("#/board/" + Rueckweg.Entwicklung + "/rechte");
        await Expect(sa.Rueckweg.Seitentitel).ToContainTextAsync("Rechte");
        await Rueckweg.DannTraegtDieSeiteKeinenRueckwegAsync(sa, "die Rechte von Entwicklung");

        await sa.Rueckweg.OeffneUeberKontomenueAsync(Rueckweg.Keys);
        await Expect(sa.Rueckweg.ZumBoard).ToHaveCountAsync(1);
        await sa.MeldeAbAsync();
        await Rueckweg.DannTraegtDieSeiteKeinenRueckwegAsync(sa, "die Anmeldung nach dem Abmelden von Eigene API-Keys");

        await fall.GegebenJbMussSeinPasswortAendernAsync();
        await sa.MeldeAnAsync(Rueckweg.Jb, Rueckweg.PasswortVonJb);
        Assert.That(await sa.ZustandAsync(), Is.EqualTo("passwortpflicht-eingabe"));
        await Rueckweg.DannTraegtDieSeiteKeinenRueckwegAsync(sa, "die Passwortpflicht");

        await Rueckweg.DannZeigtDieEinrichtungKeinenRueckwegAsync();
    }
}
