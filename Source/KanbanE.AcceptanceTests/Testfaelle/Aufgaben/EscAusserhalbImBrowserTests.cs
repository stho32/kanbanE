using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class EscAusserhalbImBrowserTests
{
    private const string Beschreibung = "Entwurf-X";
    private const string Titel = "Login reparieren!";

    [Test]
    public async Task Wenn_Esc_auf_Schliessen_dann_bleibt_Entwurf_X_mit_sichtbarer_Rueckfrage_K1_P5()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieBeschreibungAsync(fall.Login, "## Plan");
        await using var mi = await OeffneAufgabenfensterAsync(fall);
        await SchreibeBeschreibungsentwurfAsync(mi);
        var fenster = mi.Aufgabenfenster;
        await fenster.TabbeZumSchliessenAsync();

        await fenster.DrueckeEscapeAsync();

        await fenster.IstOffenAsync();
        await fenster.ZeigtGenauEineRueckfrageAsync();
        await fenster.FokusIstSichtbarAufWeiterBearbeitenAsync();
        Assert.That(await mi.Beschreibung.FeldwertAsync(), Is.EqualTo(Beschreibung));
        KeineAenderungGesendet(mi);
    }

    public enum Entwurfsart
    {
        Titel,
        Labels,
        Faelligkeit,
        Herkunft
    }

    [TestCaseSource(nameof(Entwurfsarten))]
    public async Task Wenn_Esc_auf_Schliessen_dann_fragt_der_Abschnitt_und_der_Entwurf_bleibt_K2(Entwurfsart art)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieAnwendungAsync("kd", "kanbanD");
        await using var mi = await OeffneAufgabenfensterAsync(fall);
        var entwurf = await SchreibeEntwurfAsync(mi, art);
        var fenster = mi.Aufgabenfenster;
        await fenster.TabbeZumSchliessenAsync();

        await fenster.DrueckeEscapeAsync();

        await fenster.IstOffenAsync();
        await fenster.ZeigtGenauEineRueckfrageAsync();
        Assert.That(await fenster.AbschnittDerRueckfrageAsync(), Is.EqualTo(entwurf.Abschnitt));
        Assert.That(await entwurf.LiesFeldwert(), Is.EqualTo(entwurf.Text));
        KeineAenderungGesendet(mi);
    }

    [Test]
    public async Task Wenn_Esc_an_jeder_Stelle_ausserhalb_der_Abschnitte_dann_bleibt_Entwurf_X_mit_Rueckfrage_K3()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var zuerst = await OeffneAufgabenfensterAsync(fall);
        await SchreibeBeschreibungsentwurfAsync(zuerst);
        var tabziele = await zuerst.Aufgabenfenster.TabzieleAusserhalbDerAbschnitteAsync();
        Assert.That(tabziele, Is.Not.Empty);
        var fehlendeRueckfragen = new List<string>();
        await zuerst.Aufgabenfenster.KlickeAufFlaecheOhneBedienelementAsync();
        await PruefeEscAmAktivenZielAsync(zuerst, "Klick auf Kopffläche", fehlendeRueckfragen);

        for (var position = 0; position < tabziele.Length; position++)
        {
            await using var mi = await OeffneAufgabenfensterAsync(fall);
            await SchreibeBeschreibungsentwurfAsync(mi);
            var name = tabziele[position];
            await mi.Aufgabenfenster.TabbeZumZielAusserhalbDerAbschnitteAsync(position, name);
            await PruefeEscAmAktivenZielAsync(mi, name, fehlendeRueckfragen);
        }

        Assert.That(fehlendeRueckfragen, Is.Empty, $"Keine einzelne Rückfrage an: {string.Join(", ", fehlendeRueckfragen)}");
        TestContext.Out.WriteLine($"Geprüfte Fokusziele: Kopffläche und {string.Join(", ", tabziele)}");
    }

    [Test]
    public async Task Wenn_zwei_Entwuerfe_und_Esc_auf_Schliessen_dann_fragt_das_Fenster_zweimal_und_schliesst_erst_danach_K4()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await OeffneAufgabenfensterAsync(fall);
        await SchreibeBeschreibungsentwurfAsync(mi);
        await SchreibeEntwurfAsync(mi, Entwurfsart.Titel);
        var fenster = mi.Aufgabenfenster;
        await fenster.TabbeZumSchliessenAsync();

        await fenster.DrueckeEscapeAsync();

        await fenster.ZeigtGenauEineRueckfrageAsync();
        var ersterAbschnitt = await fenster.AbschnittDerRueckfrageAsync();
        await fenster.VerwirfBestaetigtenEntwurfAsync();
        await fenster.IstOffenAsync();
        await fenster.ZeigtGenauEineRueckfrageAsync();
        var zweiterAbschnitt = await fenster.AbschnittDerRueckfrageAsync();
        Assert.That(new[] { ersterAbschnitt, zweiterAbschnitt }, Is.EquivalentTo(new[] { "beschreibung", "felder" }));

        await fenster.VerwirfBestaetigtenEntwurfAsync();

        await fenster.IstZuAsync();
        Assert.That(await fenster.SichtbareRueckfragenAsync(), Is.Zero);
        KeineAenderungGesendet(mi);
    }

    [Test]
    public async Task Wenn_die_Rueckfrage_schon_steht_dann_fokussiert_Esc_auf_Schliessen_wieder_Weiter_bearbeiten_K5()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await OeffneAufgabenfensterAsync(fall);
        await SchreibeBeschreibungsentwurfAsync(mi);
        var fenster = mi.Aufgabenfenster;
        await fenster.KlickeSchliessenAsync();
        await fenster.ZeigtGenauEineRueckfrageAsync();
        await fenster.TabbeZumSchliessenAsync();

        await fenster.DrueckeEscapeAsync();

        await fenster.ZeigtGenauEineRueckfrageAsync();
        await fenster.FokusIstSichtbarAufWeiterBearbeitenAsync();
        Assert.That(await mi.Beschreibung.FeldwertAsync(), Is.EqualTo(Beschreibung));
        await fenster.BearbeiteEntwurfWeiterAsync();
        await mi.Beschreibung.KeineRueckfrageAsync();
        await mi.Beschreibung.FokusLiegtImFeldAsync();
        Assert.That(await mi.Beschreibung.FeldwertAsync(), Is.EqualTo(Beschreibung));
        KeineAenderungGesendet(mi);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Wenn_nichts_geaendert_wurde_dann_schliesst_Esc_auf_Schliessen_ohne_Rueckfrage_K6(bool editorOffen)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieBeschreibungAsync(fall.Login, "## Plan");
        await using var mi = await OeffneAufgabenfensterAsync(fall);
        if (editorOffen)
        {
            await mi.Beschreibung.WaehleDenStiftAsync();
            Assert.That(await mi.Beschreibung.FeldwertAsync(), Is.EqualTo("## Plan"));
        }

        var fenster = mi.Aufgabenfenster;
        await fenster.TabbeZumSchliessenAsync();

        await fenster.DrueckeEscapeAsync();

        await fenster.IstZuAsync();
        Assert.That(await fenster.SichtbareRueckfragenAsync(), Is.Zero);
        KeineAenderungGesendet(mi);
    }

    [Test]
    public async Task Wenn_die_Beschreibung_schon_sendet_dann_schliesst_Esc_auf_Schliessen_ohne_weitere_Aenderung_K6()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await OeffneAufgabenfensterAsync(fall);
        await SchreibeBeschreibungsentwurfAsync(mi);
        var fenster = mi.Aufgabenfenster;
        var antwort = await fenster.HalteAntwortAufSpeichernZurueckAsync();

        try
        {
            await mi.Beschreibung.DrueckeAsync("Control+Enter");
            await antwort.Gehalten;
            await fenster.TabbeZumSchliessenAsync();
            await fenster.DrueckeEscapeAsync();

            await fenster.IstZuAsync();
            Assert.That(await fenster.SichtbareRueckfragenAsync(), Is.Zero);
            Assert.That(mi.SchreibendeApiAnfragen(), Has.Length.EqualTo(1));
            Assert.That(await fall.BestandVonAsync(fall.Login), Is.EqualTo($"2|{Beschreibung}|1"));
        }
        finally
        {
            antwort.GibFrei();
        }
    }

    public enum Kopffokus { Schliessen, Aktionen, Inhalt }

    [TestCaseSource(nameof(Kopffokusziele))]
    public async Task Wenn_Esc_am_Kopf_gehalten_wird_dann_bleibt_die_Rueckfrage_bis_zum_Neudruck(Kopffokus fokus)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieBeschreibungAsync(fall.Login, "## Plan");
        await using var mi = await OeffneAufgabenfensterAsync(fall);
        await SchreibeBeschreibungsentwurfAsync(mi);
        var fenster = mi.Aufgabenfenster;
        await TabbeZumKopffokusAsync(fenster, fokus);

        await fenster.HalteTasteMitDreiWiederholungenAsync("Escape");

        Assert.That(await fenster.SichtbareRueckfragenAsync(), Is.EqualTo(1), "Nach drei Esc-Wiederholungen muss die Rückfrage noch stehen.");
        await fenster.FokusIstSichtbarAufWeiterBearbeitenAsync();
        Assert.That(await mi.Beschreibung.FeldwertAsync(), Is.EqualTo(Beschreibung));
        await fenster.DrueckeEscapeAsync();
        await mi.Beschreibung.KeineRueckfrageAsync();
        await mi.Beschreibung.FokusLiegtImFeldAsync();
        Assert.That(await mi.Beschreibung.FeldwertAsync(), Is.EqualTo(Beschreibung));
        KeineAenderungGesendet(mi);
    }

    [Test]
    public async Task Wenn_Enter_auf_Weiter_bearbeiten_gehalten_wird_dann_bleibt_der_Feldwert_bis_zum_Neudruck()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await OeffneAufgabenfensterAsync(fall);
        await SchreibeBeschreibungsentwurfAsync(mi);
        var fenster = mi.Aufgabenfenster;
        await fenster.TabbeZumSchliessenAsync();
        await fenster.DrueckeEscapeAsync();
        await fenster.FokusIstSichtbarAufWeiterBearbeitenAsync();

        await fenster.HalteTasteMitDreiWiederholungenAsync("Enter");

        await mi.Beschreibung.KeineRueckfrageAsync();
        await mi.Beschreibung.FokusLiegtImFeldAsync();
        Assert.That(await mi.Beschreibung.FeldwertAsync(), Is.EqualTo(Beschreibung));
        await fenster.HalteTasteMitDreiWiederholungenAsync("Enter");
        Assert.That(await mi.Beschreibung.FeldwertAsync(), Is.EqualTo(Beschreibung + "\n\n\n\n"));
        KeineAenderungGesendet(mi);
    }

    [Test]
    public async Task Wenn_Enter_auf_Entwurf_verwerfen_gehalten_wird_dann_bleibt_die_zweite_Rueckfrage_bis_zum_Neudruck()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await OeffneAufgabenfensterAsync(fall);
        await SchreibeBeschreibungsentwurfAsync(mi);
        var titel = await SchreibeEntwurfAsync(mi, Entwurfsart.Titel);
        var beschreibung = new Entwurfsprobe(Beschreibung, "beschreibung", mi.Beschreibung.FeldwertAsync);
        var fenster = mi.Aufgabenfenster;
        await fenster.TabbeZumSchliessenAsync();
        await fenster.DrueckeEscapeAsync();
        var ersterAbschnitt = await fenster.AbschnittDerRueckfrageAsync();
        var verbleibenderEntwurf = new[] { beschreibung, titel }.Single(entwurf => entwurf.Abschnitt != ersterAbschnitt);
        await fenster.TabbeZumEntwurfVerwerfenAsync();

        await fenster.HalteTasteMitDreiWiederholungenAsync("Enter");

        Assert.That(await fenster.SichtbareRueckfragenAsync(), Is.EqualTo(1), "Nur der erste Entwurf darf verworfen werden.");
        Assert.That(await fenster.AbschnittDerRueckfrageAsync(), Is.EqualTo(verbleibenderEntwurf.Abschnitt));
        await fenster.FokusIstSichtbarAufWeiterBearbeitenAsync();
        Assert.That(await verbleibenderEntwurf.LiesFeldwert(), Is.EqualTo(verbleibenderEntwurf.Text));
        await fenster.DrueckeEnterAsync();
        Assert.That(await fenster.SichtbareRueckfragenAsync(), Is.Zero);
        Assert.That(await verbleibenderEntwurf.LiesFeldwert(), Is.EqualTo(verbleibenderEntwurf.Text));
        KeineAenderungGesendet(mi);
    }

    private static IEnumerable<Kopffokus> Kopffokusziele() => Enum.GetValues<Kopffokus>();

    private static Task TabbeZumKopffokusAsync(Aufgabenfenster fenster, Kopffokus fokus) => fokus switch
    {
        Kopffokus.Schliessen => fenster.TabbeZumSchliessenAsync(),
        Kopffokus.Aktionen => fenster.TabbeZuAktionenAsync(),
        Kopffokus.Inhalt => fenster.TabbeZumInhaltsreiterAsync(),
        _ => throw new ArgumentOutOfRangeException(nameof(fokus), fokus, "Unbekanntes Fokusziel.")
    };

    private static async Task<Anmeldeseite> OeffneAufgabenfensterAsync(AufgabeLesen fall)
    {
        var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login));
        seite.VergissApiAnfragen();
        return seite;
    }

    private static async Task SchreibeBeschreibungsentwurfAsync(Anmeldeseite mi)
    {
        await mi.Beschreibung.WaehleDenStiftAsync();
        await mi.Beschreibung.FuegeEinAsync(Beschreibung);
    }

    private static async Task PruefeEscAmAktivenZielAsync(Anmeldeseite mi, string ziel, List<string> fehlendeRueckfragen)
    {
        await mi.Aufgabenfenster.DrueckeEscapeAsync();
        var anzahl = await mi.Aufgabenfenster.SichtbareRueckfragenAsync();
        var hatGenauEineRueckfrage = anzahl == 1;
        if (hatGenauEineRueckfrage)
        {
            await mi.Aufgabenfenster.IstOffenAsync();
            Assert.That(await mi.Beschreibung.FeldwertAsync(), Is.EqualTo(Beschreibung), ziel);
        }
        else
        {
            fehlendeRueckfragen.Add($"{ziel} ({anzahl})");
        }

        KeineAenderungGesendet(mi);
    }

    private static IEnumerable<Entwurfsart> Entwurfsarten() => Enum.GetValues<Entwurfsart>();

    private static async Task<Entwurfsprobe> SchreibeEntwurfAsync(Anmeldeseite mi, Entwurfsart art)
    {
        switch (art)
        {
            case Entwurfsart.Titel:
                await mi.Felder.WaehleDenTitelstiftAsync();
                await mi.Felder.SchreibeTitelAsync(Titel);
                return new(Titel, "felder", mi.Felder.TitelfeldwertAsync);
            case Entwurfsart.Labels:
                const string labels = "dringend";
                await mi.Felder.SchreibeLabelsAsync(labels);
                return new(labels, "felder", mi.Felder.LabelfeldwertAsync);
            case Entwurfsart.Faelligkeit:
                const string datum = "31.12.2026";
                await mi.Felder.SchreibeDatumAsync(datum);
                return new(datum, "felder", mi.Felder.DatumsfeldwertAsync);
            case Entwurfsart.Herkunft:
                const string verweis = "I0007";
                await mi.Herkunft.WaehleHinzufuegenAsync();
                await mi.Herkunft.WaehleAnwendungAsync("kd");
                await mi.Herkunft.TippeAsync(verweis);
                return new(verweis, "herkunft", mi.Herkunft.VerweisAsync);
            default:
                throw new ArgumentOutOfRangeException(nameof(art), art, "Unbekannte Entwurfsart.");
        }
    }

    private static void KeineAenderungGesendet(Anmeldeseite mi)
    {
        Assert.That(mi.SchreibendeApiAnfragen(), Is.Empty);
        Assert.That(mi.Konsolenfehler, Is.Empty);
    }

    private sealed record Entwurfsprobe(string Text, string Abschnitt, Func<Task<string>> LiesFeldwert);
}
