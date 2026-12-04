using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// Nacharbeit zu I0101 „Klasse im Kopf des Aufgabenfensters“ (R00083): Kopf und Felder zeigen immer nur den jüngsten Stand aus derselben Antwort.
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class KlasseImAufgabenfensterNacharbeitTests
{
    [Test]
    [CancelAfter(180_000)]
    public async Task B1_Wenn_eine_Leseantwort_nach_einer_neueren_eigenen_Antwort_eintrifft_dann_bleiben_Kopf_und_Felder_beim_neueren_Stand()
    {
        await using var fall = await AufgabeLesen.GegebenEinFensterMitKlasseAsync();
        await using var mi = await fall.WennMiDasFensterOeffnetAsync(fall.Login);
        await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync("Fehler");
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        var altesNachlesen = await mi.Aufgabenfenster.HalteDieNaechsteAntwortZurueckAsync("GET");

        await mi.Felder.WaehleAsync("klasse", "Funktion");
        await altesNachlesen.Gehalten;
        await mi.Felder.ZeigtStatusAsync("klasse", "Klasse gespeichert.");
        await mi.Felder.WaehleAsync("klasse", "Keine Klasse");
        await mi.Felder.ZeigtStatusAsync("klasse", "Klasse gespeichert.");
        await mi.Aufgabenfenster.ZeigtNeutralenKopfAsync();

        await mi.Aufgabenfenster.WarteAufDasLiveNachlesenAsync(() =>
        {
            altesNachlesen.GibFrei();
            return Task.CompletedTask;
        });
        await mi.Aufgabenfenster.ZeigtNeutralenKopfAsync();
        await mi.Felder.ZeigtAsync("In Arbeit", "Keine Klasse", [], "Keine Fälligkeit");
    }

    [Test]
    [CancelAfter(180_000)]
    public async Task B1_Wenn_die_eigene_Antwort_nach_einem_neueren_Nachlesen_eintrifft_dann_bleiben_Kopf_und_Felder_beim_neueren_Stand()
    {
        await using var fall = await AufgabeLesen.GegebenEinFensterMitKlasseAsync();
        await using var mi = await fall.WennMiDasFensterOeffnetAsync(fall.Login);
        await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync("Fehler");
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        await mi.Felder.WaehleDenTitelstiftAsync();
        await mi.Felder.SchreibeTitelAsync("Login absichern");
        var antwort = await mi.Aufgabenfenster.HalteDieNaechsteAntwortZurueckAsync("PATCH");

        await mi.Felder.DrueckeAsync("Enter");
        await antwort.Gehalten;
        await fall.WennDerSuperadminDieFelderSetztAsync(fall.Login, new { klasse = "feature" });
        await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync("Funktion");

        antwort.GibFrei();
        await mi.Felder.ZeigtTitelstatusAsync("Titel gespeichert.");
        await mi.WarteEinenZeichenschrittAsync();
        await mi.Aufgabenfenster.ZeigtKopfAsync("#1", "Login absichern");
        await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync("Funktion");
        await mi.Felder.ZeigtAsync("In Arbeit", "Funktion", [], "Keine Fälligkeit");
    }

    [Test]
    [CancelAfter(180_000)]
    public async Task B3_Wenn_nach_einer_Vorgabeaenderung_ein_ueberholter_Entwurf_verworfen_wird_dann_zeigen_Kopf_und_Felder_dieselbe_Klasse()
    {
        await using var fall = await AufgabeLesen.GegebenEinFensterMitKlasseAsync();
        await using var mi = await fall.WennMiDasFensterOeffnetAsync(fall.Login);
        await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync("Fehler");
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        await mi.Felder.WaehleDenTitelstiftAsync();
        await mi.Felder.SchreibeTitelAsync("Login absichern");
        await fall.WennDerSuperadminDieFelderSetztAsync(fall.Login, new { labels = new[] { "dringend" } });
        await mi.Felder.ZeigtAsync("In Arbeit", "Fehler", ["dringend"], "Keine Fälligkeit");

        await fall.GegebenDerSuperadminEntferntDieKlasseAsync("bug");
        await fall.GegebenDerSuperadminLegtDieKlasseWiederAnAsync("bug", "Defekt", "red");
        await mi.Felder.KlickeImKopfAsync("Verwerfen");

        await mi.Felder.ZeigtAsync("In Arbeit", "Defekt", ["dringend"], "Keine Fälligkeit");
        await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync("Defekt");
    }

    [TestCase(false)]
    [TestCase(true)]
    [CancelAfter(600_000)]
    public async Task UX_Wenn_der_Titel_bearbeitet_wird_dann_haben_Hilfetext_und_Knoepfe_auf_jedem_Klassengrund_Kontrast(bool dunkel)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await fall.GegebenMiImBrowserAsync(new Darstellung(IstTouch: false, IstDunkel: dunkel));
        var farben = (await mi.Aufgabenfenster.PalettenfarbenAsync()).Concat(["#000000", "#ffffff"]).ToArray();

        foreach (var farbe in farben)
        {
            var aufgabe = await fall.GegebenEineAufgabeMitFarbeAsync(farbe);
            await fall.WennDasFensterWechseltAsync(mi, aufgabe);
            foreach (var breite in new[] { 320, 360, 1120 })
            {
                await mi.Aufgabenfenster.SetzeBreiteAsync(breite);
                await mi.Felder.WaehleDenTitelstiftAsync();
                await mi.Felder.FokusLiegtImTitelfeldAsync();
                var kontraste = await mi.Aufgabenfenster.KontrasteImTiteleditorAsync();
                foreach (var (text, kontrast) in kontraste)
                {
                    Assert.That(kontrast, Is.GreaterThanOrEqualTo(4.5), $"{farbe} {(dunkel ? "dunkel" : "hell")} {breite} px: {text}");
                }

                await mi.Felder.DrueckeAsync("Escape");
                await mi.Felder.TiteleditorIstZuAsync();
            }
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    [CancelAfter(600_000)]
    public async Task UX_Wenn_eine_fremde_Klassenwahl_den_Kopf_umfaerbt_dann_behaelt_der_offene_Titeleditor_seinen_Kontrast(bool dunkel)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var mi = await fall.GegebenMiImBrowserAsync(new Darstellung(IstTouch: false, IstDunkel: dunkel));
        var farben = (await mi.Aufgabenfenster.PalettenfarbenAsync()).Concat(["#000000", "#ffffff"]).ToArray();
        var schluessel = new List<string>();
        foreach (var farbe in farben)
        {
            var name = $"farbe-{farbe.TrimStart('#')}";
            await fall.GegebenDerSuperadminLegtDieKlasseWiederAnAsync(name, farbe, farbe);
            schluessel.Add(name);
        }

        var aufgabe = await fall.GegebenEineAufgabeAsync("Aufgabe für den Klassenwechsel");
        await fall.WennDerSuperadminDieFelderSetztAsync(aufgabe, new { klasse = schluessel[0] });
        await fall.WennDasFensterWechseltAsync(mi, aufgabe);
        await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync(farben[0]);
        await mi.Beschreibung.WarteBisDerStromOffenIstAsync();
        await mi.Felder.WaehleDenTitelstiftAsync();
        await mi.Felder.SchreibeTitelAsync("Entwurf bleibt");

        for (var i = 1; i < farben.Length; i++)
        {
            await fall.WennDerSuperadminDieFelderSetztAsync(aufgabe, new { klasse = schluessel[i] });
            await mi.Aufgabenfenster.ZeigtBekannteKlasseAsync(farben[i]);
            Assert.That(await mi.Felder.TitelfeldwertAsync(), Is.EqualTo("Entwurf bleibt"));
            foreach (var (text, kontrast) in await mi.Aufgabenfenster.KontrasteImTiteleditorAsync())
            {
                Assert.That(kontrast, Is.GreaterThanOrEqualTo(4.5), $"{farben[i]} {(dunkel ? "dunkel" : "hell")}: {text}");
            }
        }
    }
}
