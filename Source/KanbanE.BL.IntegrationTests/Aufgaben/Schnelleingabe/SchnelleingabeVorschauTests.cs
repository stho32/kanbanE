using KanbanE.BL.Aufgaben;
using KanbanE.BL.Aufgaben.Schnelleingabe;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Schnelleingabe;

// F0125 (R00150 US-3): die Vorschau ist der Trockenlauf derselben Rohtextzerlegung und Auflösung; sie prüft Recht vor Wert, schreibt nichts und kostet höchstens vier Abfragen.
[TestFixture]
public sealed class SchnelleingabeVorschauTests
{
    [Test]
    public async Task Wenn_mi_den_Titel_des_Fertig_Kriteriums_anfragt_dann_nennt_die_Vorschau_alle_Felder_und_es_entsteht_nichts()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        var vorher = await welt.StandAsync();

        var bild = Schnelleingabewelt.Bild(await welt.VorschauAsync("Login reparieren @jb class:bug label:ui due:morgen kd:I0007"));

        Assert.That(bild.Titel, Is.EqualTo("Login reparieren"));
        Assert.That(bild.Zustaendige, Is.EqualTo(new[] { new Vorschauperson("jb", "Jonas Bauer") }));
        Assert.That(bild.Klasse, Is.EqualTo(new Vorschauklasse("bug", "Fehler", "red")));
        Assert.That(bild.Labels, Is.EqualTo(new[] { "ui" }));
        Assert.That(bild.Faellig, Is.EqualTo("2026-12-16"));
        Assert.That(bild.Herkunft, Is.EqualTo(new[] { new Vorschauherkunft("kd", "I0007") }));
        Assert.That(bild.Text, Is.Empty);
        Assert.That(bild.Fehler, Is.Empty);
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_Woerter_unbekannt_sind_dann_nennt_die_Vorschau_sie_als_Text_und_den_ganzen_Titel()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();

        var bild = Schnelleingabewelt.Bild(await welt.VorschauAsync("Mail an hans@firma.de @jbb class:xyz due:29.02."));

        Assert.That(bild.Titel, Is.EqualTo("Mail an hans@firma.de @jbb class:xyz due:29.02."));
        Assert.That(bild.Text, Is.EqualTo(new[] { "@jbb", "class:xyz", "due:29.02." }));
        Assert.That(bild.Zustaendige, Is.Empty);
    }

    [Test]
    public async Task Wenn_eine_stillgelegte_Person_oder_21_Labels_genannt_werden_dann_steht_der_Fehler_im_Bild_und_nicht_im_Status()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();

        var stillgelegt = Schnelleingabewelt.Bild(await welt.VorschauAsync("Login @pk @jb"));
        var labels = Schnelleingabewelt.Bild(await welt.VorschauAsync("Login " + string.Join(' ', Enumerable.Range(1, 21).Select(zahl => $"label:l{zahl}"))));
        var leer = Schnelleingabewelt.Bild(await welt.VorschauAsync("@jb class:bug"));

        Assert.That(stillgelegt.Fehler, Is.EqualTo(new[] { new Vorschaufehler("zustaendige", "zustaendige.stillgelegt", ["pk"]) }).Using<Vorschaufehler>(GleicherFehler));
        Assert.That(stillgelegt.Zustaendige.Select(person => person.Kuerzel), Is.EqualTo(new[] { "jb" }));
        Assert.That(labels.Fehler.Select(fehler => fehler.Code), Is.EqualTo(new[] { "labels.ungueltig" }));
        Assert.That(leer.Fehler.Select(fehler => fehler.Code), Is.EqualTo(new[] { "titel.ungueltig" }));
    }

    [Test]
    public async Task Wenn_jb_das_Board_nicht_sieht_oder_nur_liest_dann_antwortet_die_Vorschau_wie_die_Anlage_ohne_die_Zerlegung_zu_rufen_und_ohne_weitere_Abfrage()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        var zerlegungen = 0;
        var vorschau = new SchnelleingabeVorschau(welt.Verbindung, welt.Lese.Welt.Uhr) { VorDerZerlegung = () => zerlegungen++ };
        using var zaehler = new Befehlszaehler(welt.Verbindung);
        var texte = new[] { "x", "@jb class:bug due:morgen kd:I0007", "@pk", "", new string('a', 2001), "class:ops", "\\@jb" };

        var ohneSicht = new List<(Vorschauergebnis Ergebnis, long Befehle)>();
        foreach (var text in texte)
        {
            var vorher = zaehler.Stand;
            ohneSicht.Add((await vorschau.AusfuehrenAsync(welt.Jb, new Vorschauanfrage(text, welt.Entwicklung.Slug)), zaehler.Stand - vorher));
        }

        await welt.Lese.Welt.GewaehreAsync(welt.Entwicklung, welt.Jb, 1);
        var nurLeser = new List<(Vorschauergebnis Ergebnis, long Befehle)>();
        foreach (var text in texte)
        {
            var vorher = zaehler.Stand;
            nurLeser.Add((await vorschau.AusfuehrenAsync(welt.Jb, new Vorschauanfrage(text, welt.Entwicklung.Slug)), zaehler.Stand - vorher));
        }

        Assert.That(ohneSicht.Select(e => e.Ergebnis).Distinct().Count(), Is.EqualTo(1), "eine Antwort für alle Texte");
        Assert.That(ohneSicht[0].Ergebnis, Is.TypeOf<Vorschauergebnis.OhneSichtbaresBoard>());
        Assert.That(nurLeser.Select(e => e.Ergebnis).Distinct().Count(), Is.EqualTo(1));
        Assert.That(nurLeser[0].Ergebnis, Is.EqualTo(new Vorschauergebnis.OhneBearbeitungsrecht(welt.Entwicklung.Id)));
        Assert.That(ohneSicht.Select(e => e.Befehle).Concat(nurLeser.Select(e => e.Befehle)).Distinct().Count(), Is.EqualTo(1), "nach dem Recht keine weitere Abfrage, unabhängig vom Text");
        Assert.That(zerlegungen, Is.Zero, "die Rohtextzerlegung wurde nie gerufen");
        var angelegt = await welt.Anleger().AusfuehrenAsync(welt.Jb, welt.Anfrage("x"));
        Assert.That(angelegt, Is.TypeOf<Aufgabenanlageergebnis.OhneBearbeitungsrecht>(), "dieselbe Antwort wie die Anlage");
        Assert.That(await vorschau.AusfuehrenAsync(welt.Mi, new Vorschauanfrage("Login", welt.Entwicklung.Slug)), Is.TypeOf<Vorschauergebnis.Bild>());
        Assert.That(zerlegungen, Is.EqualTo(1), "Positivkontrolle: mit Recht wird zerlegt");
    }

    [Test]
    public async Task Wenn_das_Board_fehlt_unbekannt_ist_oder_der_Text_kein_Text_ist_dann_gilt_die_Reihenfolge_Tuer_Recht_Wert()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        var vorschau = welt.Vorschau();

        Assert.That(await vorschau.AusfuehrenAsync(welt.Mi, new Vorschauanfrage("x", null)), Is.TypeOf<Vorschauergebnis.OhneBoard>());
        Assert.That(await vorschau.AusfuehrenAsync(welt.Mi, new Vorschauanfrage("x", "gibtsnicht")), Is.TypeOf<Vorschauergebnis.OhneSichtbaresBoard>());
        Assert.That(await vorschau.AusfuehrenAsync(welt.Jb, new Vorschauanfrage(null, welt.Entwicklung.Slug)), Is.TypeOf<Vorschauergebnis.OhneSichtbaresBoard>(), "Recht vor Wert");
        Assert.That(await vorschau.AusfuehrenAsync(welt.Mi, new Vorschauanfrage(null, welt.Entwicklung.Slug)), Is.EqualTo(new Vorschauergebnis.TextUngueltig(welt.Entwicklung.Id)));
        Assert.That(Schnelleingabewelt.Bild(await vorschau.AusfuehrenAsync(welt.Mi, new Vorschauanfrage("", welt.Entwicklung.Slug))).Fehler.Select(fehler => fehler.Code),
            Is.EqualTo(new[] { "titel.ungueltig" }));
        Assert.That(await vorschau.AusfuehrenAsync(welt.Mi, new Vorschauanfrage(new string('a', 2001), welt.Entwicklung.Slug)),
            Is.EqualTo(new Vorschauergebnis.ZuLang(welt.Entwicklung.Id)));
    }

    // Matrix L3: 5, 10 und 30 Wörter kosten gleich viele Abfragen, und es sind höchstens vier (Recht, Personen, Klasse, Anwendungen).
    [Test]
    public async Task Wenn_5_10_und_30_Woerter_gedeutet_werden_dann_kostet_die_Vorschau_hoechstens_vier_Abfragen_und_immer_gleich_viele()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        using var zaehler = new Befehlszaehler(welt.Verbindung);
        var kosten = new List<long>();
        foreach (var gruppen in new[] { 1, 2, 6 })
        {
            var text = "Login" + string.Concat(Enumerable.Repeat(" @jb class:bug label:ui due:morgen kd:I0007", gruppen));
            var vorher = zaehler.Stand;
            await welt.VorschauAsync(text);
            kosten.Add(zaehler.Stand - vorher);
        }

        Assert.That(kosten, Has.All.LessThanOrEqualTo(4));
        Assert.That(kosten.Distinct().Count(), Is.EqualTo(1), $"{string.Join(',', kosten)}");
    }

    // Matrix L1: 2 000 Codepunkte aus lauter Wörtern jeder Art: Fehler vor der Abfrage, die Mengenabfragen tragen höchstens 20 Kandidaten je Art.
    [Test]
    public async Task Wenn_2000_Codepunkte_aus_lauter_Woertern_kommen_dann_ist_es_ein_Fehler_ohne_Abfrage_mit_mehr_als_20_Kandidaten()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        var texte = new List<string>();
        var rohtext = "Login " + string.Join(' ', Enumerable.Range(1, 120).Select(zahl => $"@a{zahl:000}")) + " " + string.Join(' ', Enumerable.Range(1, 60).Select(zahl => $"kd:{zahl}"));
        using var zaehler = new Befehlszaehler(welt.Verbindung, befehl => texte.Add(befehl.CommandText + "|" + string.Join(',', befehl.Parameters.Cast<Microsoft.Data.SqlClient.SqlParameter>().Select(p => (p.Value as string)?.Length))));

        var bild = Schnelleingabewelt.Bild(await welt.VorschauAsync(rohtext));

        Assert.That(bild.Fehler.Select(fehler => fehler.Code), Is.EqualTo(new[] { "zustaendige.ungueltig", "herkunft.zu-viele" }));
        Assert.That(rohtext.Length, Is.LessThan(2000));
        Assert.That(texte.Count, Is.LessThanOrEqualTo(2), "Recht und höchstens die Abfragen ohne Kandidaten: keine Personen- und keine Anwendungsabfrage");
        Assert.That(texte.Where(text => text.Contains("dbo.Person", StringComparison.Ordinal) || text.Contains("dbo.Anwendung", StringComparison.Ordinal)), Is.Empty);
    }

    [Test]
    public async Task Wenn_50_Vorschauen_laufen_dann_aendert_sich_kein_Bestand_und_die_Anlage_danach_zeigt_dass_gezaehlt_wird()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        var vorher = await welt.StandAsync();

        for (var lauf = 0; lauf < 50; lauf++)
        {
            await welt.VorschauAsync(lauf % 2 == 0 ? "Login @jb class:bug label:ui due:morgen kd:I0007" : "Login @pk label:" + new string('x', 51));
        }

        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
        await welt.SchnellAsync("Login @jb class:bug");
        Assert.That(await welt.StandAsync(), Is.Not.EqualTo(vorher), "Positivkontrolle");
    }

    [Test]
    public async Task Wenn_die_Klasse_nur_ein_anderes_Board_fuehrt_dann_ist_sie_Text_und_die_Bezeichnung_ist_die_des_Anlageboards()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();

        var ops = Schnelleingabewelt.Bild(await welt.VorschauAsync("Login class:ops", welt.Superadmin));
        var gibtsnicht = Schnelleingabewelt.Bild(await welt.VorschauAsync("Login class:gibtsnicht", welt.Superadmin));
        var bug = Schnelleingabewelt.Bild(await welt.VorschauAsync("Login class:bug", welt.Superadmin));
        var personal = Schnelleingabewelt.Bild(await welt.VorschauAsync("Login class:bug", welt.Superadmin, welt.Lese.Personal.Slug));

        Assert.That(ops.Klasse, Is.Null);
        Assert.That(ops.Text, Is.EqualTo(new[] { "class:ops" }));
        Assert.That(ops with { Text = ["x"], Titel = "t" }, Is.EqualTo(gibtsnicht with { Text = ["x"], Titel = "t" }).Using<Vorschaubild>(GleichesBild), "kein Unterschied außer dem Zerlegungswort selbst");
        Assert.That(bug.Klasse!.Bezeichnung, Is.EqualTo("Fehler"));
        Assert.That(personal.Klasse!.Bezeichnung, Is.EqualTo("Fehler (Personal)"), "die Klassen des Anlageboards, nicht die Summe der sichtbaren Boards");
    }

    // Matrix Z1: Vorschau gleich Anlage — dasselbe Fallbuch durch beide, Titel und Felder gleich, der erste Fehler gleich dem Code der Anlage.
    [Test]
    public async Task Wenn_jeder_Fall_des_Fallbuchs_als_Vorschau_und_als_Anlage_laeuft_dann_sind_Titel_Felder_und_Fehler_gleich()
    {
        await using var welt = await Schnelleingabewelt.AnlegenAsync();
        var faelle = Fallbuch();

        foreach (var fall in faelle)
        {
            var vorschau = await welt.VorschauAsync(fall);
            var anlage = await welt.SchnellAsync(fall);
            await Vergleiche(welt, fall, vorschau, anlage);
        }

        Assert.That(faelle.Count, Is.GreaterThan(30));
    }

    private static List<string> Fallbuch() =>
    [
        "Login reparieren @jb class:bug label:ui due:morgen kd:I0007",
        "Mail an hans@firma.de @jbb class:xyz due:29.02. Fehler:Login",
        "\\class:bug erklären", "\\@jb erklären", "\\\\@jb x", "Login class:bug class:ops due:morgen due:heute", "Login Class:bug DUE:Morgen @JB LABEL:UI",
        "Login due:morgen", "a@b.de", "Review due:Freitag", "x:y", "http://x", "12:30", "C:\\x", "Pfad C:\\temp", "@jb class:bug", "Login @pk", "Login @pk @jb",
        "Login label:\"zwei Worte\" label:UI label:ui", "Login label:\"offen", "Login label:" + new string('x', 51), "Login kd:" + new string('x', 101), "Login zz:" + new string('x', 101),
        "Login ＠jb", "Login claſſ:bug", "Login due:+3650", "Login due:+0", "Login due:+3651", "Login due:20.12.", "Login due:10.12.", "Login due:31.02.", "Login due:2026-12-31",
        "Login @jb @jb @mi", "Login   @jb   Fehler", "a  b", "Login kd:<script> kd:a:b", "Login @jb\u00a0class:bug", "Login class:none", "Login class:BUG", "Login @m",
        string.Concat(Enumerable.Repeat("@jb ", 30)) + "Login", "Login " + string.Join(' ', Enumerable.Range(1, 21).Select(zahl => $"label:l{zahl}")),
        "Login " + string.Join(' ', Enumerable.Range(1, 21).Select(zahl => $"@a{zahl:000}")), "Login " + string.Join(' ', Enumerable.Range(1, 21).Select(zahl => $"kd:{zahl}")),
        "Login\u202e", " ", new string('a', 201), "Login due:morgen,", "Login @jb:", "Login (@jb)"
    ];

    private static async Task Vergleiche(Schnelleingabewelt welt, string fall, Vorschauergebnis vorschau, Aufgabenanlageergebnis anlage)
    {
        var meldung = $"Fall: {fall}";
        if (vorschau is Vorschauergebnis.ZuLang)
        {
            Assert.That(anlage, Is.TypeOf<Aufgabenanlageergebnis.FeldAbgelehnt>(), meldung);
            return;
        }

        var bild = Schnelleingabewelt.Bild(vorschau);
        if (anlage is Aufgabenanlageergebnis.AufgabeAngelegt angelegt)
        {
            Assert.That(bild.Fehler, Is.Empty, meldung);
            var personen = bild.Zustaendige.Count == 0 ? "mi" : string.Join(',', bild.Zustaendige.Select(person => person.Kuerzel).Order(StringComparer.Ordinal));
            var erwartet = string.Join('|', bild.Titel, "1", bild.Klasse?.Schluessel ?? "-", bild.Faellig ?? "-", personen, bild.Labels.Count == 0 ? "-" : string.Join(',', bild.Labels),
                bild.Herkunft.Count == 0 ? "-" : string.Join(',', bild.Herkunft.Select(herkunft => $"{herkunft.Anwendung}:{herkunft.Verweis}").Order(StringComparer.Ordinal)));
            Assert.That(await welt.ZeileAsync(angelegt.Aufgabe.Id), Is.EqualTo(erwartet), meldung);
            return;
        }

        var code = anlage switch
        {
            Aufgabenanlageergebnis.TitelAbgelehnt => "titel.ungueltig",
            Aufgabenanlageergebnis.StillgelegteZustaendige => "zustaendige.stillgelegt",
            Aufgabenanlageergebnis.FeldAbgelehnt abgelehnt => abgelehnt.Code,
            _ => anlage.GetType().Name
        };
        Assert.That(bild.Fehler, Is.Not.Empty, meldung);
        Assert.That(bild.Fehler[0].Code, Is.EqualTo(code), meldung);
    }

    private static bool GleicherFehler(Vorschaufehler links, Vorschaufehler rechts) =>
        links.Feld == rechts.Feld && links.Code == rechts.Code && (links.Kuerzel ?? []).SequenceEqual(rechts.Kuerzel ?? []);

    private static bool GleichesBild(Vorschaubild links, Vorschaubild rechts) =>
        links.Titel == rechts.Titel && links.Faellig == rechts.Faellig && Equals(links.Klasse, rechts.Klasse) && links.Labels.SequenceEqual(rechts.Labels)
        && links.Text.SequenceEqual(rechts.Text) && links.Zustaendige.SequenceEqual(rechts.Zustaendige) && links.Herkunft.SequenceEqual(rechts.Herkunft)
        && links.Fehler.Count == rechts.Fehler.Count;
}
