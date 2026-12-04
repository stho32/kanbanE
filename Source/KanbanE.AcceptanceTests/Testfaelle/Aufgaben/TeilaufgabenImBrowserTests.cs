using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00051 K4–K6 im Browser: Hot Path (schnell anlegen und abhaken, K4) und Browser-Eigenes (Fremdtext und Senke K5, Ziehen, Tastatur,
// zweite Sitzung, Konflikt, Sendereihe K6); Zeilen der Angriffsmatrix I0104 (G1–G6, F1–F6, F8) im Namen. Inertes Testmaterial: Marken
// statt Exploits, Abnahme über DOM, Attribute, Netzprotokoll und `window.__marke`.
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class TeilaufgabenImBrowserTests
{
    [Test]
    public async Task K4_Wenn_mi_bei_langsamem_Server_ohne_Pause_tippt_und_abhakt_dann_stehen_alle_sofort_der_Server_bekommt_fuenf_Aktionen_nacheinander_und_nach_Neuladen_ebenso()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var teilaufgaben = seite.Teilaufgaben;
        await teilaufgaben.ZeigtLeerzustandAsync();
        await teilaufgaben.ZaehlerZeigtAsync("0/0");
        await teilaufgaben.BeobachteAsync(2000);

        await teilaufgaben.KlickeInsFeldAsync();
        await teilaufgaben.DrueckeAsync("Enter");
        await teilaufgaben.LegeAnAsync("A");
        await teilaufgaben.LegeAnAsync("B");
        await teilaufgaben.LegeAnAsync("C");

        await teilaufgaben.ZeigtAnzahlAsync(3);
        Assert.That(await teilaufgaben.TexteAsync(), Is.EqualTo(new[] { "A", "B", "C" }), "sofort in Tippreihenfolge");
        Assert.That(await teilaufgaben.FeldwertAsync(), Is.Empty);
        await teilaufgaben.FokusLiegtImFeldAsync();
        Assert.That(teilaufgaben.SchreibendeAnfragen(), Has.Count.LessThanOrEqualTo(1), "leeres Feld sendet nichts, die Reihe sendet nacheinander");
        await teilaufgaben.KlickeKaestchenAsync("B");
        await teilaufgaben.DrueckeLeertasteAmKaestchenAsync("C");
        await WarteBisAsync(() => teilaufgaben.Abgeschlossen == 5);
        await WarteBisAsync(async () => (await teilaufgaben.ZeilenstaendeAsync()).All(string.IsNullOrEmpty));

        var ids = await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung);
        var reihenfolge = teilaufgaben.SchreibendeAnfragen().Select(anfrage => anfrage[..anfrage.IndexOf(' ')]).ToArray();
        Assert.That(reihenfolge, Is.EqualTo(new[] { "POST", "POST", "POST", "PATCH", "PATCH" }), "fünf Aktionen in Bedienreihenfolge, je genau einmal");
        Assert.That(teilaufgaben.HoechstensGleichzeitig, Is.EqualTo(1), "nie zwei Anfragen gleichzeitig");
        Assert.That(teilaufgaben.SchreibendeAnfragen(), Has.All.Matches(TeilaufgabenwegPattern()), "F1: der Text steht nie in der Adresse, nur geprüfte Kennungen");
        Assert.That(ids.Split('~').Select(zeile => zeile.Split('|')[2]), Is.EqualTo(new[] { "A", "B", "C" }));
        await teilaufgaben.ZaehlerZeigtAsync("2/3");
        await seite.NeuLadenAsync();
        await teilaufgaben.ZeigtAnzahlAsync(3);
        Assert.That(await teilaufgaben.TexteAsync(), Is.EqualTo(new[] { "A", "B", "C" }));
        Assert.That(await teilaufgaben.ErledigtAsync(), Is.EqualTo(new[] { false, true, true }), string.Join("\n", teilaufgaben.Antworten) + "\n" + await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung));
        await teilaufgaben.ZaehlerZeigtAsync("2/3");
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task K4_Wenn_jb_das_Fenster_oeffnet_dann_sieht_er_die_Liste_ohne_Bedienelemente_und_ohne_Teilaufgaben_den_Leerzustand()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        await using (var leer = await fall.GegebenJbImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board"))
        {
            await leer.Teilaufgaben.ZeigtLeerzustandAsync();
            await leer.Teilaufgaben.HatKeineBedienelementeAsync();
        }

        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "A"), 201, "A", false, 1);
        var b = AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B"), 201, "B", false, 1);
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeGeaendertWirdAsync(mi, fall.Rechnung, AufgabeLesen.KennungAus(b), "{\"erledigt\":true}"), 200, "B", true, 2);
        await using var seite = await fall.GegebenJbImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");

        await seite.Teilaufgaben.ZeigtAnzahlAsync(2);
        Assert.That(await seite.Teilaufgaben.TexteAsync(), Is.EqualTo(new[] { "A", "B" }));
        await seite.Teilaufgaben.ZaehlerZeigtAsync("1/2");
        await seite.Teilaufgaben.HatKeineBedienelementeAsync();
        Assert.That(await seite.Teilaufgaben.PruefeImAbschnittAsync<string>("a => a.querySelector('.teilaufgaben-liste').textContent"), Does.Contain("Offen").And.Contain("Erledigt"),
            "Zustand als Text in der Lesefassung");
        Assert.That(await seite.Teilaufgaben.PruefeImAbschnittAsync<string>("a => a.textContent"), Does.Contain("Nur lesen"));
    }

    [Test]
    public async Task K5_G1_G2_G3_G4_G5_Wenn_Fremdtext_mit_Marken_und_Links_gezeigt_und_bearbeitet_wird_dann_nur_erlaubte_Elemente_keine_Fremdanfrage_und_der_Link_hakt_nichts_ab()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        string[] texte =
        [
            "siehe [Doku](https://x) und **wichtig**", "<img src=x data-marke=1>", "[x](javascript:window.__marke=1)", "# x", "- x", "> x", "a | b", "***",
            "`<b>`", "<script>window.__marke=1</script>", "<svg data-marke=2>", "[x](jav&#x61;script:window.__marke=1)", "[x](data:text/html,x)",
            "![b](https://x.example/y.png)", "<a href=https://boese.example data-marke=3>x</a>", "Tom & Jerry \"<b>x</b>\" <i data-marke=4>"
        ];
        foreach (var text in texte)
        {
            AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, text), 201, text, false, 1);
        }

        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var teilaufgaben = seite.Teilaufgaben;
        await teilaufgaben.ZeigtAnzahlAsync(texte.Length);
        teilaufgaben.BeobachteFremdeAnfragen();
        await teilaufgaben.BeobachteAsync(0);

        var befund = await teilaufgaben.PruefeImAbschnittAsync<string[]>("""
            abschnitt => {
              const erlaubt = new Set(["A", "STRONG", "EM", "CODE", "DEL", "SPAN"]);
              const probleme = [];
              abschnitt.querySelectorAll(".teilaufgaben-text *").forEach(e => { if (!erlaubt.has(e.tagName)) probleme.push("Element " + e.tagName); });
              abschnitt.querySelectorAll("img, script, svg, p, h1, h2, h4, ul ul, blockquote, table").forEach(e => {
                if (e.closest(".teilaufgaben-text") !== null) probleme.push("Block " + e.tagName); });
              document.querySelectorAll("[data-marke]").forEach(e => probleme.push("Marke " + e.tagName));
              abschnitt.querySelectorAll(".teilaufgaben-text a").forEach(a => {
                const attribute = Array.from(a.attributes).map(x => x.name).sort().join(",");
                if (attribute !== "href,rel,target" || a.rel !== "noopener" || a.target !== "_blank" || !/^https?:\/\//.test(a.getAttribute("href"))) probleme.push("Link " + attribute);
              });
              if (abschnitt.querySelectorAll("label a, button a, [role=button] a, [role=checkbox] a, summary a, [contenteditable] a").length !== 0) probleme.push("Link in Beschriftung oder Knopf");
              if (window.__marke !== undefined) probleme.push("window.__marke gesetzt");
              return probleme;
            }
            """);
        Assert.That(befund, Is.Empty, "G1, G3: nur die feste Elementliste, Attribute href, rel, target");
        Assert.That(await teilaufgaben.PruefeImAbschnittAsync<int>("a => a.querySelectorAll('.teilaufgaben-text a').length"), Is.EqualTo(1), "Positivkontrolle: genau ein echter Link, Doku");
        Assert.That(await teilaufgaben.PruefeImAbschnittAsync<int>("a => a.querySelectorAll('.teilaufgaben-text strong').length"), Is.EqualTo(1), "Positivkontrolle: fett");
        var namen = await teilaufgaben.PruefeImAbschnittAsync<string[]>("a => Array.from(a.querySelectorAll('input[type=checkbox], .teilaufgaben-griff, .teilaufgaben-stift')).map(e => e.getAttribute('aria-label'))");
        Assert.That(namen, Does.Contain("Tom & Jerry \"<b>x</b>\" <i data-marke=4>"), "G5: der Name liest &, \" und < wörtlich, nicht maskiert");
        Assert.That(namen, Does.Contain("Teilaufgabe Tom & Jerry \"<b>x</b>\" <i data-marke=4> bearbeiten"));

        await seite.Teilaufgaben.KlickeStiftBeiAnfangAsync("siehe");
        Assert.That(await teilaufgaben.EditorwertAsync(), Is.EqualTo("siehe [Doku](https://x) und **wichtig**"), "G6: Rohtext im Feld");
        await teilaufgaben.DrueckeAsync("Escape");
        await teilaufgaben.KeinEditorAsync();
        await teilaufgaben.StiftBeiAnfangIstFokussiertAsync("siehe");
        await seite.Aufgabenfenster.IstOffenAsync();
        Assert.That(teilaufgaben.SchreibendeAnfragen(), Is.Empty, "Esc verwirft ohne Aufruf");
        await seite.Teilaufgaben.ZeileMitAnfang("siehe").Locator("a").Last.ScrollIntoViewIfNeededAsync();
        var popup = await teilaufgaben.KlickeLinkImNeuenTabAsync("Doku");
        await popup.CloseAsync();
        await teilaufgaben.KeinEditorAsync();
        Assert.That(teilaufgaben.SchreibendeAnfragen(), Is.Empty, "ein Klick auf den Link hakt nichts ab und bearbeitet nichts");
        Assert.That(await teilaufgaben.ErledigtAsync(), Is.All.False);
        Assert.That(teilaufgaben.FremdeAnfragen.Where(url => !url.StartsWith("https://x", StringComparison.Ordinal)), Is.Empty, "keine Anfrage an einen fremden Ursprung");

        await teilaufgaben.KlickeStiftBeiAnfangAsync("siehe");
        await teilaufgaben.SchreibeInsEditorfeldAsync("siehe [Doku](https://y)");
        await teilaufgaben.DrueckeAsync("Enter");
        await teilaufgaben.StiftBeiAnfangIstFokussiertAsync("siehe");
        Assert.That(await teilaufgaben.PruefeImAbschnittAsync<string>("a => a.querySelector('.teilaufgaben-text a').getAttribute('href')"), Is.EqualTo("https://y"));
        await teilaufgaben.KlickeStiftBeiAnfangAsync("siehe");
        await teilaufgaben.SchreibeInsEditorfeldAsync("   ");
        await teilaufgaben.DrueckeAsync("Enter");
        await teilaufgaben.ZeigtMeldungAsync("Gib eine Zeile mit 1 bis 500 Zeichen ohne Steuer- oder Richtungszeichen ein.");
        Assert.That(teilaufgaben.SchreibendeAnfragen().Where(anfrage => anfrage.StartsWith("PATCH")).Count(), Is.EqualTo(1), "ein leerer Text sendet nicht");
        Assert.That(await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung), Does.Contain("siehe [Doku](https://y)"));
    }

    [Test]
    public async Task K6_Wenn_mi_zieht_und_Alt_Pfeil_drueckt_dann_stehen_C_A_B_und_C_B_A_Fokus_am_Griff_Ansage_und_nach_Neuladen_ebenso()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        foreach (var text in new[] { "A", "B", "C" })
        {
            AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, text), 201, text, false, 1);
        }

        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var teilaufgaben = seite.Teilaufgaben;
        await teilaufgaben.ZeigtAnzahlAsync(3);
        await teilaufgaben.BeobachteAsync(0);

        await teilaufgaben.ZieheAsync("C", "A", davor: true);
        await WarteBisAsync(async () => (await teilaufgaben.TexteAsync()).SequenceEqual(["C", "A", "B"]));
        await WarteBisAsync(() => teilaufgaben.SchreibendeAnfragen().Count == 1);
        await teilaufgaben.FokussiereGriffAsync("B");
        await teilaufgaben.DrueckeAsync("Alt+ArrowUp");
        await WarteBisAsync(async () => (await teilaufgaben.TexteAsync()).SequenceEqual(["C", "B", "A"]));
        await teilaufgaben.GriffIstFokussiertAsync("B");
        await teilaufgaben.ZeigtAnsageAsync("B an Stelle 2 von 3");
        await teilaufgaben.FokussiereGriffAsync("C");
        await teilaufgaben.DrueckeAsync("Alt+ArrowUp");
        await teilaufgaben.FokussiereGriffAsync("A");
        await teilaufgaben.DrueckeAsync("Alt+ArrowDown");
        await WarteBisAsync(() => teilaufgaben.Abgeschlossen == 2);

        Assert.That(teilaufgaben.SchreibendeAnfragen().All(anfrage => anfrage.StartsWith("PATCH")), Is.True, "an der ersten und letzten Stelle keine Anfrage (F3)");
        Assert.That(teilaufgaben.Koerper().Select(koerper => koerper.GetProperty("nach").ValueKind), Is.EqualTo(new[] { JsonValueKind.Null, JsonValueKind.String }),
            "nach ist die Kennung des Vorgängers oder null, nie ein Index");
        await seite.NeuLadenAsync();
        await teilaufgaben.ZeigtAnzahlAsync(3);
        Assert.That(await teilaufgaben.TexteAsync(), Is.EqualTo(new[] { "C", "B", "A" }), string.Join(",", teilaufgaben.Antworten) + " " + await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung));
        Assert.That(await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung), Does.StartWith("1|").And.Contain("|C|0|2~2|").And.Contain("|B|0|2~3|"));
    }

    [Test]
    public async Task K6_Wenn_am_Griff_gezogen_wird_dann_steht_Gegriffen_und_Esc_bricht_ohne_Aufruf_ab()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        foreach (var text in new[] { "A", "B", "C" })
        {
            AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, text), 201, text, false, 1);
        }

        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var teilaufgaben = seite.Teilaufgaben;
        await teilaufgaben.ZeigtAnzahlAsync(3);
        await teilaufgaben.BeobachteAsync(0);

        await teilaufgaben.HalteGriffUndZieheAsync("C", "A");
        await teilaufgaben.ZeigtZeilenstandAsync("C", "Gegriffen");
        await teilaufgaben.DrueckeAsync("Escape");
        await teilaufgaben.LasseDieMausLosAsync();

        await Task.Delay(500);
        Assert.That(await teilaufgaben.TexteAsync(), Is.EqualTo(new[] { "A", "B", "C" }));
        Assert.That(teilaufgaben.SchreibendeAnfragen(), Is.Empty, "Esc während des Ziehens bricht ohne Aufruf ab");
        await seite.Aufgabenfenster.IstOffenAsync();
    }

    [Test]
    public async Task K6_Wenn_der_Superadmin_waehrend_mis_Entwurf_abhakt_und_anlegt_dann_erscheint_es_ohne_Neuladen_der_Entwurf_bleibt_und_der_Haken_allein_ist_kein_Konflikt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var a = AufgabeLesen.KennungAus(AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "A"), 201, "A", false, 1));
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B"), 201, "B", false, 1);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var teilaufgaben = seite.Teilaufgaben;
        await teilaufgaben.ZeigtAnzahlAsync(2);
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await teilaufgaben.KlickeStiftAsync("A");
        await teilaufgaben.SchreibeInsEditorfeldAsync("A mit Entwurf");
        await teilaufgaben.ZeigtKeinenHinweisAsync();

        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeGeaendertWirdAsync(fall.Superadmin, fall.Rechnung, a, "{\"erledigt\":true}"), 200, "A", true, 2);
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(fall.Superadmin, fall.Rechnung, "D"), 201, "D", false, 1);

        await teilaufgaben.ZeigtAnzahlAsync(3);
        await teilaufgaben.ZeigtHinweisAsync("Die Teilaufgaben wurden inzwischen geändert. Dein Entwurf bleibt erhalten.");
        Assert.That(await teilaufgaben.TexteAsync(), Is.EqualTo(new[] { "A", "B", "D" }), "keine Zeile doppelt");
        Assert.That(await teilaufgaben.EditorwertAsync(), Is.EqualTo("A mit Entwurf"), "der Entwurf bleibt Zeichen für Zeichen");
        Assert.That((await teilaufgaben.ErledigtAsync())[0], Is.True);
        await teilaufgaben.BeobachteAsync(0);
        await teilaufgaben.DrueckeAsync("Enter");
        await teilaufgaben.KeinEditorAsync();
        Assert.That(await teilaufgaben.TexteAsync(), Is.EqualTo(new[] { "A mit Entwurf", "B", "D" }), "nach dem 409 ohne Rückfrage erneut gesendet (nur der Haken änderte sich)");
        await teilaufgaben.ZeigtKeinenHinweisAsync();
        Assert.That(await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung), Does.Contain("|A mit Entwurf|1|3"));
    }

    [Test]
    public async Task K6_Wenn_der_Superadmin_den_Text_aendert_dann_bleibt_der_Entwurf_mit_der_Konfliktwahl_und_Neu_laden_uebernimmt_den_aktuellen_Text()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var a = AufgabeLesen.KennungAus(AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "A"), 201, "A", false, 1));
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var teilaufgaben = seite.Teilaufgaben;
        await teilaufgaben.ZeigtAnzahlAsync(1);
        await seite.Beschreibung.WarteBisDerStromOffenIstAsync();
        await teilaufgaben.KlickeStiftAsync("A");
        await teilaufgaben.SchreibeInsEditorfeldAsync("Meine Fassung");

        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeGeaendertWirdAsync(fall.Superadmin, fall.Rechnung, a, "{\"text\":\"Neuer Text\"}"), 200, "Neuer Text", false, 2);
        Assert.That(seite.Konsolenfehler, Is.Empty);
        await teilaufgaben.ZeigtHinweisAsync("Die Teilaufgaben wurden inzwischen geändert. Dein Entwurf bleibt erhalten.");
        await teilaufgaben.DrueckeAsync("Enter");

        await teilaufgaben.ZeigtMeldungAsync("Der Text dieser Teilaufgabe wurde inzwischen geändert. Wenn du deine Fassung speicherst, ersetzt sie den neueren Text.");
        await teilaufgaben.ZeigtTextAsync("Aktuell: Neuer Text");
        Assert.That(await teilaufgaben.EditorwertAsync(), Is.EqualTo("Meine Fassung"));
        Assert.That(await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung), Does.Contain("|Neuer Text|0|2"));
        await teilaufgaben.KlickeAsync("Neu laden");
        await teilaufgaben.KeinEditorAsync();
        Assert.That(await teilaufgaben.TexteAsync(), Is.EqualTo(new[] { "Neuer Text" }));
        await teilaufgaben.KlickeStiftAsync("Neuer Text");
        await teilaufgaben.SchreibeInsEditorfeldAsync("Meine Fassung");
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeGeaendertWirdAsync(fall.Superadmin, fall.Rechnung, a, "{\"text\":\"Noch neuerer Text\"}"), 200, "Noch neuerer Text", false, 3);
        await teilaufgaben.DrueckeAsync("Enter");
        await teilaufgaben.ZeigtTextAsync("Aktuell: Noch neuerer Text");
        await teilaufgaben.KlickeAsync("Meine Fassung speichern");
        await WarteBisAsync(async () => (await teilaufgaben.TexteAsync()).SequenceEqual(["Meine Fassung"]));
        Assert.That(await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung), Does.Contain("|Meine Fassung|0|4"));
    }

    [Test]
    public async Task K6_F4_Wenn_die_zweite_von_drei_Anlagen_scheitert_dann_haelt_die_Reihe_an_und_Erneut_versuchen_legt_alle_drei_einmal_mit_derselben_Kennung_an()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var teilaufgaben = seite.Teilaufgaben;
        await teilaufgaben.ZeigtLeerzustandAsync();
        var mi = await fall.MiAsync();
        await teilaufgaben.BeobachteAsync(300, async (methode, nummer, koerper) =>
        {
            if (nummer != 2)
            {
                return null;
            }

            // Der Server schreibt, die Antwort kommt nie an (Frist): die Wiederholung mit derselben Kennung trifft eine vorhandene Zeile.
            var anlage = JsonDocument.Parse(koerper!).RootElement;
            await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, anlage.GetProperty("text").GetString()!, Guid.Parse(anlage.GetProperty("id").GetString()!));
            return Teilaufgabenausgang.Serverfehler;
        });

        await teilaufgaben.LegeAnAsync("A");
        await teilaufgaben.LegeAnAsync("B");
        await teilaufgaben.LegeAnAsync("C");

        await teilaufgaben.ZeigtMeldungAsync("Das Speichern konnte nicht bestätigt werden. Die Sendereihe ist angehalten.");
        await teilaufgaben.ZeigtKnopfAsync("Erneut versuchen");
        Assert.That(teilaufgaben.SchreibendeAnfragen(), Has.Count.EqualTo(2), "die dritte wartet");
        await teilaufgaben.KlickeAsync("Erneut versuchen");
        await WarteBisAsync(() => teilaufgaben.SchreibendeAnfragen().Count == 4);
        await WarteBisAsync(async () => (await teilaufgaben.ZeilenstaendeAsync()).All(string.IsNullOrEmpty));

        var koerper = teilaufgaben.Koerper();
        Assert.That(koerper[1].GetProperty("id").GetString(), Is.EqualTo(koerper[2].GetProperty("id").GetString()), "dieselbe Kennung bei der Wiederholung (F4)");
        Assert.That((await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung)).Split('~').Select(zeile => zeile.Split('|')[2]), Is.EqualTo(new[] { "A", "B", "C" }));
        await teilaufgaben.ZeigtAnzahlAsync(3);
    }

    [Test]
    public async Task F5_F6_Wenn_eine_Anlage_abgewiesen_wird_und_dann_geschlossen_wird_dann_entfallen_abhaengige_Aktionen_und_nach_dem_Verwerfen_geht_nichts_mehr_an_den_Server()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var teilaufgaben = seite.Teilaufgaben;
        await teilaufgaben.BeobachteAsync(400, (methode, nummer, _) =>
        {
            if (nummer == 1)
            {
                return Task.FromResult<Teilaufgabenausgang?>(Teilaufgabenausgang.ZuViele);
            }

            return Task.FromResult<Teilaufgabenausgang?>(null);
        });

        await teilaufgaben.LegeAnAsync("A");
        await teilaufgaben.LegeAnAsync("B");
        await teilaufgaben.KlickeKaestchenAsync("A");
        await teilaufgaben.ZeigtMeldungAsync("Höchstens 100 Teilaufgaben. Die Liste ist voll.");
        await WarteBisAsync(async () => (await teilaufgaben.TexteAsync()).SequenceEqual(["B", "A"]));
        await WarteBisAsync(() => teilaufgaben.SchreibendeAnfragen().Count == 2);
        Assert.That(teilaufgaben.SchreibendeAnfragen(), Is.EqualTo(new[] { $"POST /api/aufgaben/{fall.Rechnung}/teilaufgaben", $"POST /api/aufgaben/{fall.Rechnung}/teilaufgaben" }),
            "der Haken der abgewiesenen Anlage entfällt ohne Anfrage, die unabhängige B läuft; A bleibt als abgewiesene Zeile mit Meldung stehen");

        await teilaufgaben.LegeAnAsync("C");
        await teilaufgaben.LegeAnAsync("D");
        await seite.Aufgabenfenster.KlickeSchliessenAsync();
        await teilaufgaben.ZeigtRueckfrageAsync("Ungesendete Änderungen gehen verloren.");
        var bisher = teilaufgaben.SchreibendeAnfragen().Count;
        await teilaufgaben.KlickeAsync("Entwurf verwerfen");
        await seite.Aufgabenfenster.IstZuAsync();
        await Task.Delay(1500);
        Assert.That(teilaufgaben.SchreibendeAnfragen().Count, Is.LessThanOrEqualTo(bisher + 1), "eine laufende darf enden, danach geht nichts mehr an den Server");
    }

    [Test]
    public async Task G8_F6_Wenn_waehrend_ausstehender_Aktionen_zur_anderen_Aufgabe_gewechselt_wird_dann_zeigt_die_andere_nie_Zeilen_der_ersten_und_spaete_Antworten_zeichnen_nichts()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Login, "Eigene Zeile des Logins"), 201, "Eigene Zeile des Logins", false, 1);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var teilaufgaben = seite.Teilaufgaben;
        await teilaufgaben.ZeigtLeerzustandAsync();
        await teilaufgaben.BeobachteAsync(1500);
        await teilaufgaben.LegeAnAsync("Marke-nur-an-der-Rechnung");
        await teilaufgaben.ZeigtAnzahlAsync(1);

        await seite.OeffneHashAsync($"#/board/entwicklung/aufgabe/{fall.Login}");
        await teilaufgaben.ZeigtRueckfrageAsync("Ungesendete Änderungen gehen verloren.");
        await teilaufgaben.KlickeAsync("Entwurf verwerfen");

        await WarteBisAsync(async () => (await teilaufgaben.TexteAsync()).SequenceEqual(["Eigene Zeile des Logins"]));
        await Task.Delay(2500);
        Assert.That(await teilaufgaben.TexteAsync(), Is.EqualTo(new[] { "Eigene Zeile des Logins" }), "eine späte Antwort zeichnet nichts");
        Assert.That(await seite.Aufgabenfenster.FenstertextAsync(), Does.Not.Contain("Marke-nur-an-der-Rechnung"));
        Assert.That(teilaufgaben.SchreibendeAnfragen().Count, Is.LessThanOrEqualTo(1), "nach dem Verwerfen geht nichts mehr an den Server");
    }

    [Test]
    public async Task F8_Wenn_der_Server_die_Rechte_verweigert_dann_steht_der_Wortlaut_an_der_Zeile_und_danach_die_Lesefassung()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "A"), 201, "A", false, 1);
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        var teilaufgaben = seite.Teilaufgaben;
        await teilaufgaben.ZeigtAnzahlAsync(1);
        await teilaufgaben.BeobachteAsync(0, (_, _, _) => Task.FromResult<Teilaufgabenausgang?>(Teilaufgabenausgang.RechtFehlt));

        await teilaufgaben.KlickeKaestchenAsync("A");

        await teilaufgaben.ZeigtMeldungAsync("Du darfst Teilaufgaben dieser Aufgabe nicht mehr ändern.");
        await teilaufgaben.HatKeineEingabeAsync();
    }

    // Dieselbe Tabelle wie TeilaufgabentextregelTests (Server, Unit): Browser und Server entscheiden je Zeile gleich (Angriffsmatrix I0104 T2).
    [Test]
    public async Task T2_Wenn_Browser_und_Server_dieselbe_Tabelle_pruefen_dann_entscheiden_sie_je_Zeile_gleich()
    {
        var faelle = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Textregelfaelle.json"))).RootElement.EnumerateArray().ToArray();
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Rechnung), "board");
        await seite.Teilaufgaben.ZeigtLeerzustandAsync();
        var abweichungen = new List<string>();

        foreach (var eintrag in faelle)
        {
            var text = eintrag.GetProperty("text").GetString()!;
            var erwartet = eintrag.GetProperty("gueltig").GetBoolean();
            var imBrowser = await seite.Teilaufgaben.PruefeTextregelAsync(text);
            if (imBrowser != erwartet)
            {
                abweichungen.Add(eintrag.GetProperty("name").GetString()!);
            }
        }

        Assert.That(faelle, Has.Length.GreaterThanOrEqualTo(20), "Positivkontrolle: die Tabelle ist geladen");
        Assert.That(abweichungen, Is.Empty, "Zeilen, in denen der Browser anders entscheidet als die Tabelle");
        Assert.That((await fall.WennTeilaufgabeAngelegtWirdAsync(await fall.MiAsync(), fall.Rechnung, "a")).Status, Is.EqualTo(201), "Positivkontrolle am Server");
    }

    private static System.Text.RegularExpressions.Regex TeilaufgabenwegPattern() => new(
        "^(POST|PATCH) /api/aufgaben/[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}/teilaufgaben(/[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12})?$");

    private static async Task WarteBisAsync(Func<bool> bedingung) => await WarteBisAsync(() => Task.FromResult(bedingung()));

    private static async Task WarteBisAsync(Func<Task<bool>> bedingung)
    {
        var frist = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < frist)
        {
            if (await bedingung())
            {
                return;
            }

            await Task.Delay(50);
        }

        Assert.Fail("Die erwartete Bedingung trat nicht innerhalb von 30 Sekunden ein.");
    }
}
