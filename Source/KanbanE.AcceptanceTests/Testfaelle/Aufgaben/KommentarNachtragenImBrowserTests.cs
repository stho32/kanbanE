using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00120 (I0241), Artboard D0011 #kommentare-nachgetragen: die Marke „nachgetragen“ im Kommentarkopf, im Browser. Rechtefälle und Zeitgrenzen prüfen
// die Wege ohne Browser (KommentarNachtragenTests); hier gilt nur, was der Browser eigen leistet: Darstellung, Fokus, Senke, Sendeweg, Breite.
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class KommentarNachtragenImBrowserTests
{
    private const string FrueherText = "Aus kanbanD übernommen";

    private static async Task<(AufgabeLesen Fall, Guid Aufgabe)> GegebenEinNachtragUndEinGewoehnlicherAsync()
    {
        var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var aufgabe = await fall.GegebenEineAltlastAsync("Altlast Marke");
        var mi = await fall.MiAsync();
        AufgabeLesen.DannIstAngehaengt(await fall.WennKommentiertWirdAsync(mi, aufgabe, "Zuerst geschrieben"), "Zuerst geschrieben", "mi");
        var nachtrag = await fall.WennNachgetragenWirdAsync(fall.Superadmin, aufgabe, FrueherText, "2026-03-01T08:00:00Z");
        Assert.That(nachtrag.Status, Is.EqualTo(201), nachtrag.Inhalt);
        AufgabeLesen.DannIstAngehaengt(await fall.WennKommentiertWirdAsync(mi, aufgabe, "Zuletzt geschrieben"), "Zuletzt geschrieben", "mi");
        return (fall, aufgabe);
    }

    [Test]
    public async Task US1_Wenn_ein_Kommentar_nachgetragen_ist_dann_traegt_genau_er_die_Marke_in_Eingangsreihenfolge_und_Fokus_zeigt_die_Schreibzeit()
    {
        var (fall, aufgabe) = await GegebenEinNachtragUndEinGewoehnlicherAsync();
        await using var _ = fall;
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(aufgabe), "board");
        var kommentare = seite.Kommentare;

        await kommentare.ZeigtAnzahlAsync(3);

        Assert.That(await kommentare.TexteAsync(), Is.EqualTo(new[] { "Zuerst geschrieben", FrueherText, "Zuletzt geschrieben" }), "Eingangsreihenfolge, nicht nach Zeitpunkt");
        Assert.That(await kommentare.MarkenJeEintragAsync(), Is.EqualTo(new[] { "", "nachgetragen", "" }), "Marke nur am Nachtrag; Positivkontrolle: einer von drei");
        var koepfe = await kommentare.KoepfeAsync();
        Assert.That(koepfe[1], Does.Contain("01.03.2026, 09:00 Uhr").Or.Contain("01.03.2026, 08:00 Uhr"), "der Zeitpunkt steht vor der Marke");
        Assert.That(koepfe[1], Does.Contain("nachgetragen"));
        Assert.That(koepfe[0], Does.Not.Contain("nachgetragen"));
        Assert.That(await kommentare.ZugaenglicheGruppenAsync(), Has.Length.EqualTo(1), "Gruppe mit dem Namen „nachgetragen“, erreichbar (tabindex 0)");
        Assert.That((await kommentare.ZugaenglicheGruppenAsync())[0], Does.EndWith(":0"));
        Assert.That(await kommentare.MarkeIstSichtbarAbgesetztAsync(1), Is.True, "die Marke hat eine eigene Fläche");
        await kommentare.SchreibzeitIstVerborgenAsync(1);

        await kommentare.FokussiereDieZeitgruppeAsync(1);

        await kommentare.ZeitgruppeIstFokussiertAsync(1);
        await kommentare.SchreibzeitIstSichtbarAsync(1);
        Assert.That(await kommentare.SchreibzeitTextAsync(1), Does.Match(@"^Geschrieben am \d{2}\.\d{2}\.\d{4}, \d{2}:\d{2} Uhr$"));
        Assert.That(await kommentare.HinweisDerMarkeAsync(1), Does.Match(@"^Geschrieben am \d{2}\.\d{2}\.\d{4}, \d{2}:\d{2} Uhr$"), "Hinweistext an der Marke, auch ohne Fokus lesbar");
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task US1_Wenn_die_Administratorin_im_Browser_kommentiert_dann_sendet_die_Oberflaeche_nur_text_und_der_Kommentar_traegt_keine_Marke()
    {
        var (fall, aufgabe) = await GegebenEinNachtragUndEinGewoehnlicherAsync();
        await using var _ = fall;
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(aufgabe), "board");
        var kommentare = seite.Kommentare;
        await kommentare.ZeigtAnzahlAsync(3);
        var koerper = kommentare.ZeichneDieKommentarkoerperAuf();

        await kommentare.KlickeInsFeldAsync();
        await kommentare.SchreibeAsync("Neu aus der Oberfläche");
        await kommentare.DrueckeAsync("Control+Enter");

        await kommentare.ZeigtAnzahlAsync(4);
        Assert.That(koerper, Is.EqualTo(new[] { "{\"text\":\"Neu aus der Oberfläche\"}" }), "kein zeitpunkt, kein Fremdfeld: die Oberfläche kann nicht nachtragen");
        Assert.That(await kommentare.MarkenJeEintragAsync(), Is.EqualTo(new[] { "", "nachgetragen", "", "" }), "der neue Kommentar ist keine Nachtragung");
    }

    [Test]
    public async Task H4_Wenn_die_Antwort_feindliche_Werte_im_Datenfeld_traegt_dann_steht_die_Marke_nur_bei_true_und_nie_aus_dem_Datenfeld()
    {
        var (fall, aufgabe) = await GegebenEinNachtragUndEinGewoehnlicherAsync();
        await using var _ = fall;
        const string boese = "<img src=x onerror=\\\"window.__x=1\\\">";
        var eintraege = new[]
        {
            Eintrag(1, "Fremdwert", "\"" + boese + "\"", "\"" + boese + "\""),
            Eintrag(2, "Zeichenfolge true", "\"true\"", "\"2026-03-01T08:00:00Z\""),
            Eintrag(3, "Zahl eins", "1", "\"2026-03-01T08:00:00Z\""),
            Eintrag(4, "Objekt", "{\"toString\":\"x\"}", "{}"),
            Eintrag(5, "Wirklich nachgetragen", "true", "\"" + boese + "\"")
        };
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(aufgabe), "board");
        await seite.Kommentare.AntworteAufDasLesenMitAsync("{\"anzahl\":5,\"kommentare\":[" + string.Join(",", eintraege) + "]}");
        await seite.NeuLadenAsync();
        var kommentare = seite.Kommentare;

        await kommentare.ZeigtAnzahlAsync(5);

        Assert.That(await kommentare.MarkenJeEintragAsync(), Is.EqualTo(new[] { "", "", "", "", "nachgetragen" }), "nur strikt true setzt die feste Marke");
        Assert.That(await seite.Aufgabenfenster.SkriptLiefAsync(), Is.False, "kein Wert aus dem Datenfeld wird zu Markup");
        Assert.That(await kommentare.BilderAsync(), Is.Zero);
        Assert.That(await kommentare.SchreibzeitTextAsync(4), Does.Match(@"^Geschrieben am (\d{2}\.\d{2}\.\d{4}, \d{2}:\d{2} Uhr|Zeitpunkt unbekannt)$"),
            "die Schreibzeit ist immer die formatierte Zeit oder das feste Wort, nie der Wert aus dem Datenfeld");
        Assert.That(await kommentare.HinweisDerMarkeAsync(4), Does.Not.Contain("<img"));
    }

    private static string Eintrag(int id, string text, string nachgetragen, string geschriebenAm) =>
        "{\"id\":" + id + ",\"text\":\"" + text + "\",\"person\":{\"kuerzel\":\"mi\",\"name\":\"Mira Imhof\"},\"zeitpunkt\":\"2026-03-01T08:00:00Z\","
        + "\"geschriebenAm\":" + geschriebenAm + ",\"nachgetragen\":" + nachgetragen + "}";

    [TestCase(360, false)]
    [TestCase(360, true)]
    [TestCase(1120, false)]
    [TestCase(1120, true)]
    public async Task US1_Wenn_die_Breite_klein_ist_oder_das_Farbschema_dunkel_dann_scrollt_nichts_waagerecht_und_Marke_und_Zeit_bleiben_im_Eintrag(int breite, bool dunkel)
    {
        var (fall, aufgabe) = await GegebenEinNachtragUndEinGewoehnlicherAsync();
        await using var _ = fall;
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(aufgabe), "board");
        var kommentare = seite.Kommentare;
        await kommentare.SetzeFenstergroesseAsync(breite, 768);
        await kommentare.StelleDasFarbschemaEinAsync(dunkel);
        await kommentare.ZeigtAnzahlAsync(3);
        await kommentare.FokussiereDieZeitgruppeAsync(1);
        await kommentare.SchreibzeitIstSichtbarAsync(1);

        Assert.That(await kommentare.ScrolltDasFensterWaagerechtAsync(), Is.False);
        Assert.That(await kommentare.HatWaagerechtesScrollenAsync(), Is.False);
        Assert.That(await kommentare.ZeitgruppenAbstandAsync(), Is.All.EqualTo("true"), "die Gruppe passt in die Breite des Eintrags");
        Assert.That(await kommentare.MarkeIstSichtbarAbgesetztAsync(1), Is.True);
    }
}
