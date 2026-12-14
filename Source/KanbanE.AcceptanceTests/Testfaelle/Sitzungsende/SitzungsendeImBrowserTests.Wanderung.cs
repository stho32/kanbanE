using KanbanE.AcceptanceTests.Testsprache.Sitzungsende;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Sitzungsende;

// Nacharbeit zu #301 (Code-Review B1, Security-Review M1/M2): die Abtastung wandert über ALLE Routen der Oberfläche — die Pflichtliste entsteht aus dem Quelltext (`routenmuster`,
// `route`, `istRoute()`), nicht aus einer Auswahl der Probe —, mit Positivkontrolle je Seite. Ein Verwerfer, der nur versteckt, fällt dort auf, wohin der Test gewandert ist.
public sealed partial class SitzungsendeImBrowserTests
{
    private static IReadOnlyList<string> BekannteRouten() =>
    [
        "#/boards", "#/archiv", "#/konto/keys", "#/konto/passwort", "#/benutzer",
        "#/instanz/anwendungen", "#/instanz/ablage", "#/instanz/signale", "#/instanz/git-remotes", "#/instanz/transkripte", "#/instanz/klassen", "#/instanz/nummernkreise",
        "#/board/{slug}/allgemein", "#/board/{slug}/spalten", "#/board/{slug}/klassen", "#/board/{slug}/berichte", "#/board/{slug}/transkripte", "#/board/{slug}/termine",
        "#/board/{slug}/anwendungen", "#/board/{slug}/rechte"
    ];

    [Test]
    public void Die_Pflichtliste_der_Routen_aus_dem_Quelltext_enthaelt_jede_bekannte_Route_und_findet_neue()
    {
        var routen = Routenquelle.AlleRouten();

        Assert.That(routen, Is.SupersetOf(BekannteRouten()));
        Assert.That(Routenquelle.RoutenAus("const route = \"#/instanz/neu\";\nconst routenmuster = /^#\\/board\\/([^/]+)\\/neu$/;"),
            Is.EquivalentTo(new[] { "#/instanz/neu", "#/board/{slug}/neu" }));
    }

    public static IEnumerable<TestCaseData> Wanderungen()
    {
        foreach (var vorgaenger in Enum.GetValues<Vorgaenger>())
        {
            foreach (var ausloeser in new[] { Sitzungsausloeser.AbmeldenVomBoard, Sitzungsausloeser.Ablauf401MitteImBoard })
            {
                yield return new TestCaseData(vorgaenger, ausloeser).SetName($"Wanderung_{vorgaenger}_{ausloeser}_findet_nach_dem_Ende_nichts");
            }
        }
    }

    [TestCaseSource(nameof(Wanderungen))]
    public async Task Wenn_der_Vorgaenger_jede_Route_der_Oberflaeche_besucht_hat_dann_findet_der_Scan_nach_dem_Ende_nichts_von_ihm(Vorgaenger vorgaenger, Sitzungsausloeser ausloeser)
    {
        await using var probe = await Sitzungsendeprobe.GegebenAsync();
        await probe.DurchlaufeAlleSeitenAlsMiAsync(infoOffen: false);
        await probe.SchliesseDasAufgabenfensterMitDemEntwurfAsync();
        if (vorgaenger == Vorgaenger.Superadmin)
        {
            await probe.MeldeAlsSuperadminAnAsync();
        }

        // Der Erfolgszustand des Duplizierens (B1, Nacharbeit 2) steht vor der Wanderung: sie endet auf einer Route, nicht auf „Alle Boards“.
        if (vorgaenger == Vorgaenger.Mi)
        {
            await probe.DupliziereAlsMiErfolgreichAsync();
        }

        await probe.WandereUeberAlleRoutenAsync(Routenquelle.AlleRouten());

        Assert.That(probe.BesuchteSeiten.Count, Is.GreaterThanOrEqualTo(BekannteRouten().Count), "Positivkontrolle: jede Route der Pflichtliste wurde besucht");
        Assert.That(probe.GefuellteFelder, Is.GreaterThan(10), "Positivkontrolle: die Wanderung hat Felder gefüllt");
        var befunde = await probe.FinalerAblaufAsync(ausloeser);
        Assert.That(string.Join(Environment.NewLine, befunde), Is.Empty);
    }

    // Code-Review #301, B1 (Nacharbeit 2): der Ergebnislink einer Boardkopie trägt die Adresse im Attribut; ein Attribut ohne Textknoten fiel der Abtastung nie auf, weil
    // kein Testfall diesen Erfolgszustand erzeugte.
    [Test]
    public async Task Wenn_mi_ein_Board_erfolgreich_dupliziert_hat_dann_traegt_nach_dem_Ende_kein_Attribut_Titel_oder_Adresse_der_Kopie()
    {
        await using var probe = await Sitzungsendeprobe.GegebenAsync();
        await probe.DupliziereAlsMiErfolgreichAsync();

        var befunde = await probe.FinalerAblaufAsync(Sitzungsausloeser.AbmeldenVomBoard);

        Assert.That(string.Join(Environment.NewLine, befunde), Is.Empty);
    }

    private const string AblaufAntwort = """{"fehler":"anmeldung.erforderlich"}""";

    // Nacharbeit zu #301 (Code-Review B3, Variante A): eine laufende Merk-Anfrage (`/benutzt`) gehört der alten Sitzung; kehrt sie nie zurück, darf die Merkkette
    // das Abmelden des Folgekontos nicht festhalten.
    [Test]
    public async Task Wenn_eine_Merk_Anfrage_beim_Sitzungsende_noch_laeuft_dann_kann_das_Folgekonto_abmelden()
    {
        await using var probe = await Sitzungsendeprobe.GegebenAsync();
        await probe.DurchlaufeAlleSeitenAlsMiAsync(infoOffen: false);
        await probe.SchliesseDasAufgabenfensterMitDemEntwurfAsync();
        var frei = new TaskCompletionSource();
        var gehalten = 0;
        await probe.Seite.Context.RouteAsync("**/api/boards/*/benutzt", async route =>
        {
            Interlocked.Increment(ref gehalten);
            try
            {
                await frei.Task;
                await route.ContinueAsync();
            }
            catch (PlaywrightException)
            {
                // Die Seite hat die Anfrage mit dem Sitzungsende abgebrochen.
            }
        });
        await probe.Seite.EvaluateAsync("() => { location.hash = '#/boards'; }");
        await probe.Seite.EvaluateAsync("h => { location.hash = h; }", "#/board/zqx7personal");
        for (var versuch = 0; versuch < 50 && Volatile.Read(ref gehalten) == 0; versuch++)
        {
            await Task.Delay(100);
        }

        Assert.That(Volatile.Read(ref gehalten), Is.GreaterThan(0), "Positivkontrolle: die Merk-Anfrage ist unterwegs");
        await LasseDieSitzungDurchEin401EndenAsync(probe);
        frei.TrySetResult();
        await Task.Delay(500);
        await probe.HebeAbfangenAufAsync();

        await MeldeJbAnUndMeldeWiederAbAsync(probe);
    }

    // Variante B: das Abmelden von mi ist unterwegs, da endet die Sitzung durch ein 401 anderswo; die Sperre „Abmelden läuft“ gehört der alten Sitzung.
    [Test]
    public async Task Wenn_das_Abmelden_noch_laeuft_und_die_Sitzung_anderswo_endet_dann_ist_Abmelden_fuer_das_Folgekonto_bedienbar()
    {
        await using var probe = await Sitzungsendeprobe.GegebenAsync();
        await probe.DurchlaufeAlleSeitenAlsMiAsync(infoOffen: false);
        await probe.SchliesseDasAufgabenfensterMitDemEntwurfAsync();
        var frei = new TaskCompletionSource();
        var gehalten = 0;
        await probe.Seite.Context.RouteAsync("**/api/sitzung", async route =>
        {
            if (route.Request.Method != "DELETE")
            {
                await route.ContinueAsync();
                return;
            }

            Interlocked.Increment(ref gehalten);
            try
            {
                await frei.Task;
                await route.ContinueAsync();
            }
            catch (PlaywrightException)
            {
                // Die Seite hat die Anfrage mit dem Sitzungsende abgebrochen.
            }
        });
        await probe.Mi.KlickeAbmeldenAsync();
        for (var versuch = 0; versuch < 50 && Volatile.Read(ref gehalten) == 0; versuch++)
        {
            await Task.Delay(100);
        }

        Assert.That(Volatile.Read(ref gehalten), Is.GreaterThan(0), "Positivkontrolle: das Abmelden ist unterwegs");
        await LasseDieSitzungDurchEin401EndenAsync(probe);
        frei.TrySetResult();
        await Task.Delay(500);
        await probe.HebeAbfangenAufAsync();

        await MeldeJbAnUndMeldeWiederAbAsync(probe);
    }

    private static async Task LasseDieSitzungDurchEin401EndenAsync(Sitzungsendeprobe probe)
    {
        await probe.Seite.Context.RouteAsync(new System.Text.RegularExpressions.Regex("/api/board-uebersicht"),
            route => route.FulfillAsync(new() { Status = 401, ContentType = "application/json", Body = AblaufAntwort }));
        await probe.Seite.EvaluateAsync("() => { location.hash = '#/boards'; }");
        await probe.WarteAufDieAnmeldeseiteAsync();
    }

    // Das Folgekonto meldet sich im selben Tab an, Abmelden ist bedienbar, ein Klick sendet genau ein DELETE und erreicht das Anmeldeformular.
    private static async Task MeldeJbAnUndMeldeWiederAbAsync(Sitzungsendeprobe probe)
    {
        var geloescht = 0;
        probe.Seite.Request += (_, anfrage) =>
        {
            if (anfrage.Method == "DELETE" && anfrage.Url.EndsWith("/api/sitzung", StringComparison.Ordinal))
            {
                Interlocked.Increment(ref geloescht);
            }
        };
        await probe.MeldeJbAnAsync();
        await probe.ErreicheEntwicklungAsync();
        Assert.That(await probe.Mi.IstAbmeldenBedienbarAsync(), Is.True, "Abmelden des Folgekontos ist bedienbar");

        await probe.Mi.KlickeAbmeldenAsync();
        await probe.WarteAufDieAnmeldeseiteAsync();
        Assert.That(Volatile.Read(ref geloescht), Is.EqualTo(1), "ein Klick sendet genau ein DELETE");
        await Expect(probe.Seite.Locator("#anmelden")).ToBeVisibleAsync();
    }
}
