using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// F0126 (R00150, Artboard D0010): das Fenster „Neue Aufgabe“ zeigt die Deutung des Titels und legt mit Strg+Enter sofort an.
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class SchnelleingabeImBrowserTests
{
    [Test]
    public async Task Wenn_mi_einen_Titel_mit_Kuerzel_und_Klasse_tippt_dann_zeigt_das_Fenster_die_Deutung_und_Strg_Enter_legt_die_Karte_an()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var klasse = await new KlassenApi(fall.Instanz).LegeAnAsync(fall.Superadmin, new Klassenzeile("bug", "Fehler", "red"));
        Assert.That(klasse.Status, Is.EqualTo(201), klasse.Inhalt);
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;

        await dialog.OeffneMitNAsync();
        await dialog.VorschauHatDieRolleStatusAsync();
        await dialog.ZeigtKeineVorschauAsync();
        await dialog.TippeTitelAsync("Login reparieren @jb class:bug label:ui");
        await dialog.ZeigtVorschauAsync("Wird angelegt als", "Login reparieren", "Zuständig: ", "@jb", "Klasse: Fehler", "bug", "Label: ui");
        await dialog.LegeAnAsync();
        await dialog.IstZuAsync();

        await seite.Boardsicht.ZeigtKartenAsync(0, "Login reparieren");
    }

    [Test]
    public async Task Wenn_der_Titel_leer_wird_dann_verschwindet_die_Vorschau_und_ein_Wort_ohne_Treffer_bleibt_Text()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;

        await dialog.OeffneMitNAsync();
        await dialog.TippeTitelAsync("Mail an hans@firma.de @nobody");
        await dialog.ZeigtVorschauAsync("Bleibt Text: ", "@nobody");
        await dialog.TippeTitelAsync("");
        await dialog.ZeigtKeineVorschauAsync();
    }

    [Test]
    public async Task Wenn_die_Vorschau_ausfaellt_dann_nennt_das_Fenster_den_Ausfall_und_das_Anlegen_geht_trotzdem()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;
        await dialog.LasseDieVorschauAusfallenAsync();

        await dialog.OeffneMitNAsync();
        await dialog.TippeTitelAsync("Login reparieren");
        await dialog.ZeigtVorschauAsync("Vorschau nicht verfügbar", "Du kannst die Aufgabe trotzdem anlegen.");
        await dialog.LegeAnAsync();
        await dialog.IstZuAsync();

        await seite.Boardsicht.ZeigtKartenAsync(0, "Login reparieren");
    }

    [Test]
    public async Task Wenn_ein_Label_mit_Enter_uebernommen_wird_dann_steht_es_als_Plakette_da_und_das_Fenster_bleibt_offen()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;

        await dialog.OeffneMitNAsync();
        await dialog.UebernimmLabelAsync("ui");
        await dialog.LabelPlakettenSindAsync("ui");
        await dialog.TippeTitelAsync("Mit Label");
        await dialog.LegeAnAsync();
        await dialog.IstZuAsync();

        await seite.Boardsicht.ZeigtKartenAsync(0, "Mit Label");
    }
}
