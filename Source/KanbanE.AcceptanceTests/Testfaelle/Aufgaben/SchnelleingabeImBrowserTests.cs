using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Api;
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

    [Test]
    public async Task Wenn_die_Vorschau_nie_antwortet_und_mi_sofort_Strg_Enter_drueckt_dann_entsteht_genau_eine_Aufgabe_mit_dem_Flag()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;
        await dialog.ZaehleAnlegeanfragenAsync();
        await dialog.HalteDieVorschauFestAsync();

        await dialog.OeffneMitNAsync();
        await dialog.TippeTitelAsync("Login reparieren @jb");
        await dialog.LegeAnAsync();
        await dialog.IstZuAsync();

        await seite.Boardsicht.ZeigtKartenAsync(0, "Login reparieren");
        Assert.That(dialog.Anlegeanfragen, Is.EqualTo(1));
        Assert.That(dialog.Anlegerumpfe.Single(), Does.Contain("\"schnelleingabe\":true"));
    }

    [Test]
    public async Task Wenn_eine_Faelligkeit_erkannt_ist_dann_steht_sie_ausgeschrieben_mit_Wochentag_und_Jahr_da()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;

        await dialog.OeffneMitNAsync();
        await dialog.TippeTitelAsync("Login reparieren due:2030-01-02");

        await dialog.ZeigtVorschauAsync("Fällig Mittwoch, 02.01.2030");
    }

    [Test]
    public async Task Wenn_die_Anlage_den_Titel_ablehnt_dann_steht_die_Meldung_am_Titel_und_das_Fenster_bleibt_mit_der_Eingabe_offen()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;

        await dialog.OeffneMitNAsync();
        await dialog.TippeTitelAsync("@jb");
        await dialog.LegeAnAsync();

        await dialog.ZeigtTitelfehlerAsync("@jb");
        await seite.Boardsicht.ZeigtKartenAsync(0);
    }

    [Test]
    public async Task Wenn_mi_Klasse_Label_und_Faelligkeit_ueber_die_eigenen_Felder_setzt_dann_gehen_sie_mit_der_Anlage_hinaus_und_stehen_in_der_Aufgabe()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var klasse = await new KlassenApi(fall.Instanz).LegeAnAsync(fall.Superadmin, new Klassenzeile("bug", "Fehler", "red"));
        Assert.That(klasse.Status, Is.EqualTo(201), klasse.Inhalt);
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;
        await dialog.ZaehleAnlegeanfragenAsync();

        await dialog.OeffneMitNAsync();
        await dialog.TippeTitelAsync("Eigene Felder");
        await dialog.WaehleKlasseAsync("bug");
        await dialog.UebernimmLabelAsync("ui");
        await dialog.SetzeFaelligAsync("2030-01-02");
        await dialog.LegeAnAsync();
        await dialog.IstZuAsync();

        await seite.Boardsicht.ZeigtKartenAsync(0, "Eigene Felder");
        var rumpf = dialog.Anlegerumpfe.Single();
        Assert.That(rumpf, Does.Contain("\"klasse\":\"bug\"").And.Contain("\"labels\":[\"ui\"]").And.Contain("\"faellig\":\"2030-01-02\""));
    }

    private const int Hoechstens = 20;

    private static string MengenText(Plakettenliste liste) => liste == Plakettenliste.Labels
        ? "Höchstens 20 Labels sind möglich. Entferne mindestens ein Label."
        : "Höchstens 20 Herkünfte sind möglich. Entferne mindestens eine Herkunft.";

    private static string[] Werte(Plakettenliste liste, int von, int bis) =>
        Enumerable.Range(von, bis - von + 1).Select(nummer => Aufgabendialog.WertNr(liste, nummer)).ToArray();

    private static async Task<AufgabeAnlegen> GegebenAnwendungKdAsync()
    {
        var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var anwendung = await new AnwendungsregisterApi(fall.Instanz).LegeAnAsync(fall.Superadmin, new Anwendungszeile("kd", "kanbanD", null));
        Assert.That(anwendung.Status, Is.EqualTo(201), anwendung.Inhalt);
        return fall;
    }

    private static async Task UebernimmAlleAsync(Aufgabendialog dialog, Plakettenliste liste, int von, int bis)
    {
        foreach (var wert in Werte(liste, von, bis))
        {
            await dialog.UebernimmAsync(liste, wert);
        }
    }

    [Test]
    public async Task Wenn_der_21_Wert_mit_Enter_kommt_dann_bleibt_er_im_Feld_und_die_Grenze_steht_am_Feld([Values] Plakettenliste liste)
    {
        await using var fall = await GegebenAnwendungKdAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;
        await dialog.OeffneMitNAsync();
        await UebernimmAlleAsync(dialog, liste, 1, Hoechstens);

        await dialog.UebernimmAsync(liste, Aufgabendialog.WertNr(liste, 21));

        await dialog.FeldHatWertAsync(liste, Aufgabendialog.WertNr(liste, 21));
        await dialog.PlakettenSindAsync(liste, Werte(liste, 1, Hoechstens));
        await dialog.ZeigtFeldmeldungAsync(liste, MengenText(liste));
    }

    [Test]
    public async Task Wenn_20_Werte_stehen_und_ein_21_im_Feld_dann_entsteht_auf_keinem_Absendeweg_eine_Aufgabe([Values] Plakettenliste liste, [Values] Absendeweg weg)
    {
        await using var fall = await GegebenAnwendungKdAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;
        await dialog.ZaehleAnlegeanfragenAsync();
        await dialog.OeffneMitNAsync();
        await dialog.TippeTitelAsync("Grenze");
        await UebernimmAlleAsync(dialog, liste, 1, Hoechstens);
        await dialog.TippeOhneEnterAsync(liste, Aufgabendialog.WertNr(liste, 21));

        await dialog.SendeAsync(weg);

        await dialog.ZeigtFeldmeldungAsync(liste, MengenText(liste));
        await dialog.TitelIstAsync("Grenze");
        await dialog.FeldHatWertAsync(liste, Aufgabendialog.WertNr(liste, 21));
        await dialog.PlakettenSindAsync(liste, Werte(liste, 1, Hoechstens));
        await seite.Boardsicht.ZeigtKartenAsync(0);
        Assert.That(dialog.Anlegeanfragen, Is.EqualTo(0), "es geht keine Anlegeanfrage hinaus");
    }

    [Test]
    public async Task Wenn_nach_der_Grenzmeldung_ein_Wert_entfernt_wird_dann_gelten_der_neue_Wert_und_die_Auswahl_vollstaendig([Values] Plakettenliste liste)
    {
        await using var fall = await GegebenAnwendungKdAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;
        await dialog.ZaehleAnlegeanfragenAsync();
        await dialog.OeffneMitNAsync();
        await dialog.TippeTitelAsync("Korrigiert");
        await UebernimmAlleAsync(dialog, liste, 1, Hoechstens);
        await dialog.UebernimmAsync(liste, Aufgabendialog.WertNr(liste, 21));
        await dialog.ZeigtFeldmeldungAsync(liste, MengenText(liste));

        await dialog.EntfernePlakettAsync(liste, Aufgabendialog.WertNr(liste, 5));
        await dialog.ZeigtKeineFeldmeldungAsync(liste);
        await dialog.UebernimmAsync(liste, Aufgabendialog.WertNr(liste, 21));
        await dialog.LegeAnAsync();
        await dialog.IstZuAsync();

        await seite.Boardsicht.ZeigtKartenAsync(0, "Korrigiert");
        var erwartet = Werte(liste, 1, Hoechstens + 1).Where(wert => wert != Aufgabendialog.WertNr(liste, 5)).ToArray();
        using var rumpf = JsonDocument.Parse(dialog.Anlegerumpfe.Single());
        var feld = liste == Plakettenliste.Labels ? "labels" : "herkunft";
        Assert.That(rumpf.RootElement.GetProperty(feld).EnumerateArray().Select(wert => wert.GetString()), Is.EqualTo(erwartet));
    }

    [Test]
    public async Task Wenn_19_Werte_stehen_und_ein_Duplikat_kommt_dann_belegt_es_keinen_Platz_und_der_20_passt_noch([Values] Plakettenliste liste)
    {
        await using var fall = await GegebenAnwendungKdAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;
        await dialog.ZaehleAnlegeanfragenAsync();
        await dialog.OeffneMitNAsync();
        await dialog.TippeTitelAsync("Duplikat");
        await UebernimmAlleAsync(dialog, liste, 1, Hoechstens - 1);

        await dialog.UebernimmAsync(liste, Aufgabendialog.WertNr(liste, 1));
        await dialog.PlakettenSindAsync(liste, Werte(liste, 1, Hoechstens - 1));
        await dialog.FeldHatWertAsync(liste, "");
        await dialog.ZeigtKeineFeldmeldungAsync(liste);
        await dialog.UebernimmAsync(liste, Aufgabendialog.WertNr(liste, Hoechstens));
        await dialog.PlakettenSindAsync(liste, Werte(liste, 1, Hoechstens));
        await dialog.LegeAnAsync();
        await dialog.IstZuAsync();

        await seite.Boardsicht.ZeigtKartenAsync(0, "Duplikat");
        using var rumpf = JsonDocument.Parse(dialog.Anlegerumpfe.Single());
        var feld = liste == Plakettenliste.Labels ? "labels" : "herkunft";
        Assert.That(rumpf.RootElement.GetProperty(feld).GetArrayLength(), Is.EqualTo(Hoechstens));
    }

    [Test]
    public async Task Wenn_die_Faelligkeit_sichtbar_ungueltig_ausgefuellt_ist_dann_entsteht_keine_Aufgabe_und_die_Meldung_steht_am_Feld([Values] UngueltigesDatum datum, [Values] Absendeweg weg)
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;
        await dialog.ZaehleAnlegeanfragenAsync();
        await dialog.OeffneMitNAsync();
        await dialog.TippeTitelAsync("Mit Datum");
        await dialog.TippeUngueltigesDatumAsync(datum);

        await dialog.SendeAsync(weg);

        await dialog.ZeigtFaelligkeitsfehlerAsync("Gib ein gültiges Datum ein.");
        await dialog.TitelIstAsync("Mit Datum");
        await seite.Boardsicht.ZeigtKartenAsync(0);
        Assert.That(dialog.Anlegeanfragen, Is.EqualTo(0), "es geht keine Anlegeanfrage hinaus");

        await dialog.SetzeFaelligAsync("2027-02-28");
        await dialog.ZeigtKeinenFaelligkeitsfehlerAsync();
        await dialog.LegeAnAsync();
        await dialog.IstZuAsync();
        await seite.Boardsicht.ZeigtKartenAsync(0, "Mit Datum");
        Assert.That(dialog.Anlegerumpfe.Single(), Does.Contain("\"faellig\":\"2027-02-28\""));
    }

    [Test]
    public async Task Wenn_die_Faelligkeit_bewusst_leer_bleibt_dann_geht_die_Anlage_ohne_Meldung_hinaus()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var seite = await fall.GegebenMiImBrowserAufEntwicklungAsync();
        var dialog = seite.Aufgabendialog;
        await dialog.ZaehleAnlegeanfragenAsync();
        await dialog.OeffneMitNAsync();
        await dialog.TippeTitelAsync("Ohne Datum");

        await dialog.LegeAnAsync();
        await dialog.IstZuAsync();

        await seite.Boardsicht.ZeigtKartenAsync(0, "Ohne Datum");
        Assert.That(dialog.Anlegerumpfe.Single(), Does.Not.Contain("faellig"));
    }
}
