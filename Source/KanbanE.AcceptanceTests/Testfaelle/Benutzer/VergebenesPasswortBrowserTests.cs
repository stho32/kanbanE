using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzer;

// R00039 im Browser: Pflichtseite, Fehlerpfade, Eintritt und Austritt. Hot Path: die Erstanmeldung jedes neuen Benutzers.
[TestFixture]
[Category("Akzeptanz")]
public sealed class VergebenesPasswortBrowserTests
{
    [Test]
    public async Task Wenn_jb_sich_mit_dem_vergebenen_Passwort_anmeldet_dann_ersetzt_er_es_auf_der_Pflichtseite_und_sieht_die_gewaehlte_Adresse()
    {
        await using var welt = await VergebenesPasswort.GegebenEingerichtetMitMiUndBoardAsync();
        await welt.DerSuperadminLegtJbMitDemVergebenenPasswortAnAsync();
        var w2 = await welt.JbMeldetSichMitDemVergebenenPasswortAnAsync();
        await using var seite = await welt.OeffneDieOberflaecheAsync();

        await VergebenesPasswort.JbMeldetSichImBrowserAnAsync(seite, "#/board/entwicklung");
        await seite.PruefePflichtseiteAsync(VergebenesPasswort.Jb);
        await seite.PruefeFokusAufAsync("#pflicht-bisheriges");
        await welt.DannSiehtJbJedeAdresseAlsPflichtseiteAsync(seite);
        await seite.TippePflichtAsync(VergebenesPasswort.Vergebenes, VergebenesPasswort.EigenesVonJb, VergebenesPasswort.EigenesVonJb);
        await seite.SendePflichtAsync();

        await welt.DannErscheintNachDemWechselDieGewaehlteAdresseAsync(seite);
        Assert.That((await welt.Api.WerAsync(w2)).Status, Is.EqualTo(401), "Die zweite Sitzung von jb ist beendet.");
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task Wenn_jb_sich_auf_der_Pflichtseite_vertippt_dann_bleiben_Seite_und_Eingaben_bis_zur_Korrektur()
    {
        await using var welt = await VergebenesPasswort.GegebenEingerichtetMitMiUndBoardAsync();
        await welt.DerSuperadminLegtJbMitDemVergebenenPasswortAnAsync();
        await using var seite = await welt.OeffneDieOberflaecheAsync();
        await VergebenesPasswort.JbMeldetSichImBrowserAnAsync(seite, "#/board/entwicklung");
        await seite.PruefePflichtseiteAsync(VergebenesPasswort.Jb);

        await welt.DannFuehrtJederFehlerZuEinerMeldungAmFeldAsync(seite);
        await welt.DannZeigenAusfaelleNichtGeklapptAsync(seite);
        VergebenesPasswort.DannGingKeineAnfrageAnEinenGesperrtenWeg(seite);
        await welt.DannSendetDoppeltesSendenGenauEinmalAsync(seite);
    }

    [Test]
    public async Task Wenn_jb_auf_der_Pflichtseite_abmeldet_dann_zeigt_die_naechste_Anmeldung_wieder_die_Pflichtseite()
    {
        await using var welt = await VergebenesPasswort.GegebenEingerichtetMitMiUndBoardAsync();
        await welt.DerSuperadminLegtJbMitDemVergebenenPasswortAnAsync();
        await using var seite = await welt.OeffneDieOberflaecheAsync();
        await VergebenesPasswort.JbMeldetSichImBrowserAnAsync(seite, "#/");

        await welt.DannFuehrtAbmeldenAufDerPflichtseiteZurAnmeldungAsync(seite);
    }

    [Test]
    public async Task Wenn_die_Oberflaeche_die_Pflicht_nicht_kennt_dann_zeigt_der_zentrale_Haken_die_Pflichtseite()
    {
        await using var welt = await VergebenesPasswort.GegebenEingerichtetMitMiUndBoardAsync();
        await welt.DerSuperadminLegtJbMitDemVergebenenPasswortAnAsync();
        await using var seite = await welt.OeffneDieOberflaecheAsync();
        await VergebenesPasswort.JbMeldetSichImBrowserAnAsync(seite, "#/");
        await seite.PruefePflichtseiteAsync(VergebenesPasswort.Jb);

        await welt.DannZeigtDerZentraleHakenDiePflichtseiteAsync(seite);
    }

    [Test]
    public async Task Wenn_die_gewaehlte_Adresse_die_Passwortseite_ist_dann_zeigt_sie_nach_dem_Wechsel_ihren_Erfolg()
    {
        await using var welt = await VergebenesPasswort.GegebenEingerichtetMitMiUndBoardAsync();
        await welt.DerSuperadminLegtJbMitDemVergebenenPasswortAnAsync();
        await using var seite = await welt.OeffneDieOberflaecheAsync();
        await VergebenesPasswort.JbMeldetSichImBrowserAnAsync(seite, "#/konto/passwort");
        await seite.PruefePflichtseiteAsync(VergebenesPasswort.Jb);

        await seite.TippePflichtAsync(VergebenesPasswort.Vergebenes, VergebenesPasswort.EigenesVonJb, VergebenesPasswort.EigenesVonJb);
        await seite.SendePflichtAsync();
        await seite.PruefeErfolgDerPasswortseiteAsync();
    }

    [Test]
    public async Task Wenn_mi_ohne_Pflicht_sich_anmeldet_dann_ruft_die_Oberflaeche_ihre_Wege_und_zeigt_keinen_Pflichthinweis()
    {
        await using var welt = await VergebenesPasswort.GegebenEingerichtetMitMiUndBoardAsync();
        await using var seite = await welt.OeffneDieOberflaecheAsync();
        await seite.OeffneAsync("/#/");
        await seite.MeldeAnAsync(VergebenesPasswort.Mi, VergebenesPasswort.EigenesVonMi);

        await seite.PruefeKeinHinweisAufVergebenesPasswortAsync();
        await seite.OeffnePasswortaenderungAsync();
        await seite.PruefeKeinHinweisAufVergebenesPasswortAsync();
        VergebenesPasswort.DannRiefDieOberflaecheGesperrteWege(seite);
    }

    [TestCaseSource(nameof(Darstellungen))]
    public async Task Wenn_die_Pflichtseite_hell_dunkel_oder_schmal_erscheint_dann_sind_Hinweis_Felder_und_Fehler_bedienbar(Darstellung darstellung)
    {
        await using var welt = await VergebenesPasswort.GegebenEingerichtetMitMiUndBoardAsync();
        await welt.DerSuperadminLegtJbMitDemVergebenenPasswortAnAsync();
        await using var seite = await welt.OeffneDieOberflaecheAsync(darstellung);
        await VergebenesPasswort.JbMeldetSichImBrowserAnAsync(seite, "#/");

        await seite.PruefePflichtseiteAsync(VergebenesPasswort.Jb);
        await seite.TippePflichtAsync(VergebenesPasswort.Vergebenes, VergebenesPasswort.Vergebenes, VergebenesPasswort.Vergebenes);
        await seite.SendePflichtAsync();
        await seite.PruefePflichtfehlerAsync("neues", "Wähle ein anderes Passwort als das vergebene.");
        var breiten = await seite.MissBreitenAsync(360);
        Assert.That(breiten.All(messung => messung.OhneWaagrechtesScrollen), Is.True);
    }

    private static IEnumerable<Darstellung> Darstellungen() => [new Darstellung(false, false), new Darstellung(false, true), new Darstellung(true, false)];
}
