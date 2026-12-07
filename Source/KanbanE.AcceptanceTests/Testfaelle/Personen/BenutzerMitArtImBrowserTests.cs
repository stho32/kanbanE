using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

[TestFixture]
[Category("Akzeptanz")]
public class BenutzerMitArtImBrowserTests
{
    private const string Erstpasswort = "Erstes-Passwort-4711";

    [TestCase(true, 3)]
    [TestCase(false, 2)]
    public async Task Wenn_die_Maske_oeffnet_dann_sind_die_Arten_nach_Recht_sichtbar(bool istSuperadmin, int arten)
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(istSuperadmin, true, 320);
        var maske = browser.Personen;
        await maske.OeffneAdresseAsync(Personenmaske.Route);
        await Expect(maske.Zeilen).ToHaveCountAsync(6);
        await maske.OeffneAnlegenAsync();
        await Expect(maske.Dialog.GetByRole(AriaRole.Radio)).ToHaveCountAsync(arten);
        await Expect(maske.Art("Mensch ohne Anmeldung")).ToBeCheckedAsync();
        await Expect(maske.Art("Mensch ohne Anmeldung")).ToBeFocusedAsync();
        await Expect(maske.Feld("anmeldename")).ToBeHiddenAsync();
        var agentenhinweis = maske.Dialog.GetByText("Agenten handeln mit dem Key eines Benutzers.", new() { Exact = true });
        await Expect(agentenhinweis).ToBeHiddenAsync();
        await maske.Art("Agent").CheckAsync();
        await Expect(agentenhinweis).ToBeVisibleAsync();
        Assert.That(await maske.ScrolltWaagerechtAsync(), Is.False);
        if (istSuperadmin)
        {
            await maske.FuelleAusAsync("lw", "Lea Wolf", "human");
            await maske.Art("Mensch mit Anmeldung").CheckAsync();
            await Expect(maske.Feld("anmeldename")).ToBeVisibleAsync();
            await Expect(maske.Feld("passwort")).ToBeVisibleAsync();
            await maske.Dialog.GetByRole(AriaRole.Button, new() { Name = "Vorschlag erzeugen" }).ClickAsync();
            await Expect(maske.Feld("passwort")).ToHaveValueAsync(new System.Text.RegularExpressions.Regex("^.{20}$"));
            await maske.Art("Agent").CheckAsync();
            await Expect(maske.Feld("passwort")).ToBeHiddenAsync();
            await Expect(maske.Feld("passwort")).ToHaveValueAsync("");
            await maske.Art("Mensch mit Anmeldung").CheckAsync();
            await Expect(agentenhinweis).ToBeHiddenAsync();
            await Expect(maske.Dialog.GetByRole(AriaRole.Button, new() { Name = "Kopieren" })).ToBeHiddenAsync();
            await Expect(maske.Feld("kuerzel")).ToHaveValueAsync("lw");
            await Expect(maske.Feld("name")).ToHaveValueAsync("Lea Wolf");
        }

        await maske.DrueckeAsync("Escape");
        await Expect(maske.NeuKnopf).ToBeFocusedAsync();
    }

    [TestCase("Mensch mit Anmeldung", "lw", "Lea Wolf", "mit", "/api/benutzer")]
    [TestCase("Mensch ohne Anmeldung", "ub", "Udo Berg", "ohne", "/api/personen")]
    [TestCase("Agent", "pruef", "Prüfagent", "Agent", "/api/personen")]
    public async Task Wenn_der_Superadmin_eine_Art_anlegt_dann_geht_genau_eine_Anfrage_an_den_passenden_Weg(
        string art, string kuerzel, string name, string merkmal, string weg)
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true);
        var maske = browser.Personen;
        await maske.OeffneAdresseAsync(Personenmaske.Route);
        await Expect(maske.Zeilen).ToHaveCountAsync(6);
        await maske.VerzoegereBeideAnlegewegeAsync(2000);

        var wege = await maske.SammleAnlegewegeAsync(async () =>
        {
            await maske.OeffneAnlegenAsync();
            await maske.FuelleAusAsync(kuerzel, name, "human");
            await maske.Art("Agent").CheckAsync();
            await maske.Art(art).CheckAsync();
            if (weg == "/api/benutzer")
            {
                await FuelltAnmeldungAsync(maske, "lwolf");
            }

            await maske.AnlegenKnopf.DblClickAsync();
            await Expect(maske.AnlegenKnopf).ToHaveAttributeAsync("aria-disabled", "true");
            await maske.DrueckeAsync("Tab");
            await maske.DrueckeAsync("Shift+Tab");
            await Expect(maske.AnlegenKnopf).ToBeFocusedAsync();
            await maske.DrueckeAsync("Enter");
            await Expect(maske.Dialog).ToBeHiddenAsync();
            await Expect(maske.ZeileMitName(name)).ToHaveCountAsync(1);
        });

        Assert.That(wege.Select(anfrage => anfrage.Pfad), Is.EqualTo(new[] { weg }));
        await Expect(maske.NeuKnopf).ToBeFocusedAsync();
        await Expect(maske.Status).ToContainTextAsync($"„{name}“ ({kuerzel})");
        if (merkmal == "Agent")
        {
            await Expect(maske.ArtDerZeile(kuerzel)).ToHaveTextAsync(merkmal);
        }
        else
        {
            await Expect(maske.AnmeldungDerZeile(kuerzel)).ToContainTextAsync(merkmal);
        }

        if (weg == "/api/benutzer")
        {
            Assert.That(wege.Single().Felder, Is.EquivalentTo(new[] { "kuerzel", "name", "anmeldename", "passwort" }));
            var api = new PasswortpflichtApi(verzeichnis.Instanz);
            await api.PruefeAnmeldungMitWechselpflichtAsync("lwolf", Erstpasswort);
        }
        else
        {
            Assert.That(wege.Single().Felder, Is.EquivalentTo(new[] { "kuerzel", "name", "art" }));
        }
    }

    [TestCase("pk", "pkurz", "kuerzel", "Dieses Kürzel ist bereits vergeben. Auch frühere Kürzel bleiben vergeben. Gehört das Kürzel einem Menschen ohne Anmeldung, richte die Anmeldung in seiner Zeile mit „Anmeldung einrichten“ ein.")]
    [TestCase("frei", "jbauer", "anmeldename", "Dieser Anmeldename ist bereits vergeben. Auch gelöschte Anmeldenamen bleiben vergeben.")]
    public async Task Wenn_eine_Kennung_vergeben_ist_dann_bleibt_der_Stand_und_der_Fokus_liegt_am_Feld(
        string kuerzel, string anmeldename, string feld, string meldung)
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true);
        var maske = browser.Personen;
        await maske.OeffneAdresseAsync(Personenmaske.Route);
        await Expect(maske.Zeilen).ToHaveCountAsync(6);
        var vorher = await verzeichnis.ZaehleBestandAsync();
        await maske.OeffneAnlegenAsync();
        await maske.FuelleAusAsync(kuerzel, "Paul Kurz", "human");
        await maske.Art("Mensch mit Anmeldung").CheckAsync();
        await FuelltAnmeldungAsync(maske, anmeldename);
        await maske.KlickeAnlegenAsync();

        await Expect(maske.Feldfehler(feld)).ToHaveTextAsync(meldung);
        await Expect(maske.Feld(feld)).ToBeFocusedAsync();
        await Expect(maske.Feld(feld)).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(maske.Feld("name")).ToHaveValueAsync("Paul Kurz");
        await Expect(maske.Feld("anmeldename")).ToHaveValueAsync(anmeldename);
        await Expect(maske.Feld("passwort")).ToHaveValueAsync("");
        Assert.That(await verzeichnis.ZaehleBestandAsync(), Is.EqualTo(vorher));
        Assert.That(await maske.SpeicherUndVerlaufAsync(), Does.Not.Contain(Erstpasswort));
    }

    [Test]
    public async Task Wenn_der_Anmeldeweg_abweist_dann_steht_jeder_beschriebene_Fehler_am_richtigen_Ort()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true);
        var maske = browser.Personen;
        await maske.OeffneAdresseAsync(Personenmaske.Route);
        await Expect(maske.Zeilen).ToHaveCountAsync(2);
        var feldfehler = new Dictionary<string, string>
        {
            ["anmeldename.ungueltig"] = "anmeldename",
            ["kuerzel.ungueltig"] = "kuerzel",
            ["name.ungueltig"] = "name",
            ["passwort.zu-kurz"] = "passwort",
            ["passwort.zu-lang"] = "passwort",
            ["benutzer.kuerzel-vergeben"] = "kuerzel",
            ["benutzer.anmeldename-vergeben"] = "anmeldename"
        };
        var antworten = await verzeichnis.FehlercodesDesAnlegensAsync(mitAnmeldung: true);
        Assert.That(antworten.Select(antwort => antwort.Code), Is.SupersetOf(feldfehler.Keys));
        Assert.That(antworten, Does.Contain((408, "anfrage.zu-langsam")));
        var ohneEigeneAnsicht = new[] { "passwort.wechsel-erforderlich", "anmeldung.erforderlich" };
        foreach (var (status, code) in antworten.Where(antwort => !ohneEigeneAnsicht.Contains(antwort.Code)))
        {
            await maske.BeantworteAnlegenMitAnmeldungAsync(status, code);
            await maske.OeffneAnlegenAsync();
            await maske.FuelleAusAsync("lw", "Lea Wolf", "human");
            await maske.Art("Mensch mit Anmeldung").CheckAsync();
            await FuelltAnmeldungAsync(maske, "lwolf");
            await maske.KlickeAnlegenAsync();
            var meldung = maske.Dialogmeldung;
            var fokussiertesElement = meldung;
            var istFeldfehler = feldfehler.TryGetValue(code, out var feld);
            if (istFeldfehler)
            {
                meldung = maske.Feldfehler(feld!);
                fokussiertesElement = maske.Feld(feld!);
                await Expect(fokussiertesElement).ToHaveAttributeAsync("aria-invalid", "true");
                await Expect(fokussiertesElement).ToHaveAttributeAsync("aria-describedby", new System.Text.RegularExpressions.Regex($"personen-{feld}-fehler"));
            }

            await Expect(meldung).ToBeVisibleAsync();
            await Expect(meldung).ToHaveAttributeAsync("role", "alert");
            await Expect(meldung).Not.ToHaveTextAsync("");
            await Expect(meldung).Not.ToContainTextAsync(code);
            await Expect(fokussiertesElement).ToBeFocusedAsync();
            var istUebertragungZuLangsam = status == 408;
            if (istUebertragungZuLangsam)
            {
                await Expect(meldung).ToHaveTextAsync("Die Übertragung hat zu lange gedauert. Sende die Angaben erneut.");
                await Expect(maske.AnlegenKnopf).ToBeEnabledAsync();
            }

            await Expect(maske.Feld("kuerzel")).ToHaveValueAsync("lw");
            await Expect(maske.Feld("name")).ToHaveValueAsync("Lea Wolf");
            await Expect(maske.Art("Mensch mit Anmeldung")).ToBeCheckedAsync();
            await Expect(maske.Feld("anmeldename")).ToHaveValueAsync("lwolf");
            var passwort = "";
            var behaeltEingabe = status is 400 or 408;
            if (behaeltEingabe)
            {
                passwort = Erstpasswort;
            }

            await Expect(maske.Feld("passwort")).ToHaveValueAsync(passwort);
            await maske.DrueckeAsync("Escape");
            await Expect(maske.NeuKnopf).ToBeFocusedAsync();
            await maske.HebeAbfangenAufAsync();
        }

        await Expect(maske.Zeilen).ToHaveCountAsync(2);
    }

    [Test]
    public async Task Wenn_eine_alte_Anlegeantwort_nach_dem_Weggehen_kommt_dann_bleibt_der_neue_Dialog_unberuehrt()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true);
        var maske = browser.Personen;
        await maske.OeffneAdresseAsync(Personenmaske.Route);
        await Expect(maske.Zeilen).ToHaveCountAsync(2);
        var angekommen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var freigabe = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await maske.HalteAnlegeantwortBisAsync(freigabe.Task, () => angekommen.TrySetResult());
        try
        {
            await maske.OeffneAnlegenAsync();
            await maske.FuelleAusAsync("alt", "Alter Versuch", "human");
            await maske.Art("Mensch mit Anmeldung").CheckAsync();
            await FuelltAnmeldungAsync(maske, "alt");
            await maske.KlickeAnlegenAsync();
            await angekommen.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await maske.VerlasseDokumentAsync();
            await Expect(maske.Dialog).ToBeHiddenAsync();
            await Expect(maske.Feld("passwort")).ToHaveValueAsync("");
            await maske.OeffneAnlegenAsync();
            await maske.FuelleAusAsync("neu", "Neuer Versuch", "agent");
            await maske.NachAnlegeantwortAsync(() =>
            {
                freigabe.TrySetResult();
                return Task.CompletedTask;
            });
            await Expect(maske.Feld("name")).ToHaveValueAsync("Neuer Versuch");
            await Expect(maske.Dialog).ToBeVisibleAsync();
            await Expect(maske.Status).ToHaveTextAsync("");
        }
        finally
        {
            freigabe.TrySetResult();
        }
    }

    private static async Task FuelltAnmeldungAsync(Personenmaske maske, string anmeldename)
    {
        await maske.Feld("anmeldename").FillAsync(anmeldename);
        await maske.Feld("passwort").FillAsync(Erstpasswort);
    }
}
