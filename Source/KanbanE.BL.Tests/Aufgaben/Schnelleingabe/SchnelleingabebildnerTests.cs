using KanbanE.BL.Aufgaben.Schnelleingabe;

namespace KanbanE.BL.Tests.Aufgaben.Schnelleingabe;

[TestFixture]
public sealed class SchnelleingabebildnerTests
{
    [Test]
    public void Wenn_der_Titel_des_Fertig_Kriteriums_gedeutet_wird_dann_stehen_Resttitel_und_alle_fuenf_Felder_im_Bild()
    {
        var bild = Fallbuch.Bild("Login reparieren @jb class:bug label:ui due:morgen kd:I0007");

        Assert.That(bild.Resttitel, Is.EqualTo("Login reparieren"));
        Assert.That(bild.Zustaendige.Select(person => person.Kuerzel), Is.EqualTo(new[] { "jb" }));
        Assert.That(bild.Klasse!.Schluessel, Is.EqualTo("bug"));
        Assert.That(bild.Labels, Is.EqualTo(new[] { "ui" }));
        Assert.That(bild.Faellig, Is.EqualTo(new DateOnly(2026, 12, 16)));
        Assert.That(bild.Herkunft.Select(herkunft => $"{herkunft.Anwendung}:{herkunft.Verweis}"), Is.EqualTo(new[] { "kd:I0007" }));
        Assert.That(bild.Text, Is.Empty);
        Assert.That(bild.Fehler, Is.Empty);
    }

    [Test]
    public void Wenn_Person_Klasse_und_Datum_nicht_bestehen_dann_bleiben_die_Woerter_Text_und_der_Titel_unveraendert()
    {
        var bild = Fallbuch.Bild("Mail an hans@firma.de @jbb class:xyz due:29.02. Fehler:Login");

        Assert.That(bild.Resttitel, Is.EqualTo("Mail an hans@firma.de @jbb class:xyz due:29.02. Fehler:Login"));
        Assert.That(bild.Text, Is.EqualTo(new[] { "@jbb", "class:xyz", "due:29.02." }));
        Assert.That(bild.Zustaendige, Is.Empty);
        Assert.That(bild.Klasse, Is.Null);
        Assert.That(bild.Faellig, Is.Null);
    }

    [TestCase("a@b.de", "a@b.de")]
    [TestCase("Fehler:Login", "Fehler:Login")]
    [TestCase("Review due:Freitag", "Review due:Freitag")]
    [TestCase("x:y", "x:y")]
    [TestCase("http://x", "http://x")]
    [TestCase("12:30", "12:30")]
    [TestCase("C:\\x", "C:\\x")]
    [TestCase("Pfad C:\\temp", "Pfad C:\\temp")]
    public void Wenn_ein_Wort_wie_ein_Kuerzel_aussieht_aber_nichts_besteht_dann_bleibt_der_Titel_wie_er_ist(string roh, string titel)
    {
        Assert.That(Fallbuch.Bild(roh).Resttitel, Is.EqualTo(titel));
    }

    [TestCase("\\@jb erklären", "@jb erklären")]
    [TestCase("\\class:bug erklären", "class:bug erklären")]
    [TestCase("\\\\@jb x", "\\@jb x")]
    [TestCase("\\x bleibt", "\\x bleibt")]
    [TestCase("\\due:morgen und \\kd:I1", "due:morgen und kd:I1")]
    public void Wenn_ein_Rueckstrich_vor_einem_Wort_steht_das_sonst_Token_waere_dann_ist_es_Text_und_der_Rueckstrich_entfaellt(string roh, string titel)
    {
        var bild = Fallbuch.Bild(roh);

        Assert.That(bild.Resttitel, Is.EqualTo(titel));
        Assert.That(bild.Zustaendige, Is.Empty);
        Assert.That(bild.Klasse, Is.Null);
        Assert.That(bild.Text, Is.Empty, "ein ausdrücklich zu Text gemachtes Zerlegungswort steht nicht unter „Bleibt Text“ (PO #95 (4))");
    }

    [Test]
    public void Wenn_class_und_due_doppelt_vorkommen_dann_gilt_das_erste_und_das_zweite_bleibt_im_Titel()
    {
        var bild = Fallbuch.Bild("Login class:bug class:ops due:morgen due:heute");

        Assert.That(bild.Klasse!.Schluessel, Is.EqualTo("bug"));
        Assert.That(bild.Faellig, Is.EqualTo(new DateOnly(2026, 12, 16)));
        Assert.That(bild.Resttitel, Is.EqualTo("Login class:ops due:heute"));
    }

    [Test]
    public void Wenn_das_erste_class_unbekannt_ist_dann_gilt_das_erste_erkannte()
    {
        var bild = Fallbuch.Bild("Login class:xyz class:bug");

        Assert.That(bild.Klasse!.Schluessel, Is.EqualTo("bug"));
        Assert.That(bild.Resttitel, Is.EqualTo("Login class:xyz"));
    }

    [Test]
    public void Wenn_Schluesselwoerter_gross_geschrieben_sind_dann_gelten_sie_und_Kuerzel_bleiben_binaer()
    {
        var bild = Fallbuch.Bild("Login Class:bug DUE:Morgen @JB LABEL:UI");

        Assert.That(bild.Klasse!.Schluessel, Is.EqualTo("bug"));
        Assert.That(bild.Faellig, Is.EqualTo(new DateOnly(2026, 12, 16)));
        Assert.That(bild.Labels, Is.EqualTo(new[] { "UI" }), "der Wert des Labels bleibt, wie er geschrieben ist");
        Assert.That(bild.Zustaendige, Is.Empty);
        Assert.That(bild.Resttitel, Is.EqualTo("Login @JB"));
        Assert.That(bild.Text, Is.EqualTo(new[] { "@JB" }));
    }

    [Test]
    public void Wenn_eine_Anwendung_due_heisst_dann_ist_due_morgen_eine_Faelligkeit_und_keine_Herkunft()
    {
        var bild = Fallbuch.Bild("Login due:morgen");

        Assert.That(bild.Faellig, Is.EqualTo(new DateOnly(2026, 12, 16)));
        Assert.That(bild.Herkunft, Is.Empty);
    }

    [Test]
    public void Wenn_class_x_vorkommt_dann_faellt_es_nie_auf_die_Herkunft_einer_Anwendung_class_zurueck()
    {
        var welt = new Nachschlag(Fallbuch.Welt.Personen, Fallbuch.Welt.Klassen, new Dictionary<string, int> { ["class"] = 9 });

        var bild = Fallbuch.Bild("Login class:x", welt);

        Assert.That(bild.Herkunft, Is.Empty);
        Assert.That(bild.Text, Is.EqualTo(new[] { "class:x" }));
    }

    [Test]
    public void Wenn_nur_Token_im_Text_stehen_dann_ist_der_Resttitel_leer()
    {
        Assert.That(Fallbuch.Bild("@jb class:bug").Resttitel, Is.Empty);
    }

    [TestCase("label:\"zwei Worte\" Login", "zwei Worte", "Login")]
    [TestCase("Login label:\"a  b\"", "a  b", "Login")]
    public void Wenn_ein_Label_in_Anfuehrungszeichen_steht_dann_ist_es_ein_Wort_mit_Leerzeichen(string roh, string label, string titel)
    {
        var bild = Fallbuch.Bild(roh);

        Assert.That(bild.Labels, Is.EqualTo(new[] { label }));
        Assert.That(bild.Resttitel, Is.EqualTo(titel));
    }

    [TestCase("label:")]
    [TestCase("label:\"")]
    [TestCase("label:\"offen")]
    [TestCase("label:\"a\"b\"")]
    [TestCase("label:ui,due:morgen")]
    public void Wenn_ein_Label_leer_offen_oder_mit_Zeichensetzung_ist_dann_bleibt_es_Text(string wort)
    {
        var bild = Fallbuch.Bild("Login " + wort);

        Assert.That(bild.Labels, Is.Empty);
        Assert.That(bild.Resttitel, Is.EqualTo("Login " + wort));
    }

    [Test]
    public void Wenn_Labels_doppelt_oder_in_anderer_Schreibweise_vorkommen_dann_zaehlt_ein_Label_einmal()
    {
        var bild = Fallbuch.Bild("Login label:ui label:UI label:ui");

        Assert.That(bild.Labels, Is.EqualTo(new[] { "ui" }));
    }

    [TestCase("Login   @jb   Fehler", "Login Fehler")]
    [TestCase("a  b", "a  b")]
    [TestCase("@jb Login", "Login")]
    [TestCase("Login @jb", "Login")]
    [TestCase("a @jb  @mi b", "a b")]
    [TestCase("a\u00a0@jb\u3000b", "a b")]
    public void Wenn_Woerter_entfernt_werden_dann_wird_der_Leerraum_um_sie_ein_Leerzeichen_und_sonst_bleibt_er(string roh, string titel)
    {
        Assert.That(Fallbuch.Bild(roh).Resttitel, Is.EqualTo(titel));
    }

    [Test]
    public void Wenn_ein_Zustaendiger_stillgelegt_ist_dann_steht_ein_Fehler_mit_seinem_Kuerzel_im_Bild()
    {
        var bild = Fallbuch.Bild("Login @pk @jb");

        Assert.That(bild.Fehler.Single(), Is.EqualTo(new Bildfehler("zustaendige", "zustaendige.stillgelegt", ["pk"])).Using<Bildfehler>(GleicherFehler));
        Assert.That(bild.Zustaendige.Select(person => person.Kuerzel), Is.EqualTo(new[] { "jb" }));
        Assert.That(bild.Resttitel, Is.EqualTo("Login"));
    }

    [Test]
    public void Wenn_die_Anwendung_besteht_der_Verweis_aber_nicht_taugt_dann_ist_es_ein_Fehler_und_bei_unbekannter_Anwendung_Text()
    {
        var zuLang = "kd:" + new string('x', 101);

        var bild = Fallbuch.Bild("Login " + zuLang);
        var unbekannt = Fallbuch.Bild("Login zz:" + new string('x', 101));

        Assert.That(bild.Fehler.Select(fehler => fehler.Code), Is.EqualTo(new[] { "herkunft.ungueltig" }));
        Assert.That(unbekannt.Fehler, Is.Empty);
        Assert.That(unbekannt.Text, Has.Count.EqualTo(1), "eine unbekannte Anwendung bleibt Text, auch mit zu langem Verweis");
    }

    [Test]
    public void Wenn_ein_Label_laenger_als_50_Codepunkte_ist_dann_ist_es_ein_Fehler_labels_ungueltig()
    {
        var bild = Fallbuch.Bild("Login label:" + new string('x', 51));

        Assert.That(bild.Fehler.Select(fehler => fehler.Code), Is.EqualTo(new[] { "labels.ungueltig" }));
    }

    [TestCase(20, 0)]
    [TestCase(21, 1)]
    public void Wenn_die_Kandidaten_einer_Art_20_oder_21_verschiedene_sind_dann_ist_21_ein_Fehler_vor_jeder_Abfrage(int anzahl, int fehler)
    {
        var personen = string.Join(' ', Enumerable.Range(1, anzahl).Select(zahl => $"@a{zahl:000}"));
        var herkuenfte = string.Join(' ', Enumerable.Range(1, anzahl).Select(zahl => $"zz:{zahl}"));

        var zerlegungPersonen = Schnelleingabezerlegung.Zerlege("Login " + personen);
        var zerlegungHerkuenfte = Schnelleingabezerlegung.Zerlege("Login " + herkuenfte);

        Assert.That(zerlegungPersonen.Kandidatenfehler, Has.Count.EqualTo(fehler));
        Assert.That(zerlegungHerkuenfte.Kandidatenfehler, Has.Count.EqualTo(fehler));
        if (fehler == 1)
        {
            Assert.That(zerlegungPersonen.Kandidatenfehler[0].Code, Is.EqualTo("zustaendige.ungueltig"));
            Assert.That(zerlegungHerkuenfte.Kandidatenfehler[0].Code, Is.EqualTo("herkunft.zu-viele"));
        }
    }

    [Test]
    public void Wenn_dasselbe_Kuerzel_25_mal_vorkommt_dann_zaehlt_es_einmal()
    {
        var zerlegung = Schnelleingabezerlegung.Zerlege("Login " + string.Join(' ', Enumerable.Repeat("@jb", 25)));

        Assert.That(zerlegung.Kandidatenfehler, Is.Empty);
        Assert.That(zerlegung.Personen, Is.EqualTo(new[] { "jb" }));
        Assert.That(Schnelleingabebildner.Bilde(zerlegung, Fallbuch.Welt, Fallbuch.Heute).Zustaendige, Has.Count.EqualTo(1));
    }

    // Matrix U: fremde Schreibweisen sind nie ein Schlüsselwort, ein Kürzel oder ein Datumswort.
    [TestCase("＠jb")]
    [TestCase("ｃｌａｓｓ:bug")]
    [TestCase("ｄｕｅ:morgen")]
    [TestCase("ｋｄ:I0007")]
    [TestCase("ｌａｂｅｌ:ui")]
    [TestCase("claſſ:bug")]
    [TestCase("d\u0131e:morgen")]
    [TestCase("D\u0130E:morgen")]
    [TestCase("сlass:bug")]
    [TestCase("@јb")]
    [TestCase("dսe:morgen")]
    [TestCase("class:ｂｕｇ")]
    [TestCase("class:BUG")]
    [TestCase("class:none")]
    [TestCase("@j\u200Db")]
    public void Wenn_ein_Wort_fremde_Schreibweisen_traegt_dann_ist_es_Text_und_nichts_wird_gedeutet(string wort)
    {
        var bild = Fallbuch.Bild("Login " + wort);

        Assert.That(bild.Resttitel, Is.EqualTo("Login " + wort));
        Assert.That(bild.Zustaendige, Is.Empty);
        Assert.That(bild.Klasse, Is.Null);
        Assert.That(bild.Labels, Is.Empty);
        Assert.That(bild.Faellig, Is.Null);
        Assert.That(bild.Herkunft, Is.Empty);
    }

    [TestCase("@")]
    [TestCase("@@jb")]
    [TestCase("@jb,")]
    [TestCase("(@jb)")]
    [TestCase("@jb:")]
    [TestCase("class:")]
    [TestCase("class:bug,")]
    [TestCase("due:morgen.")]
    [TestCase("kd:")]
    [TestCase(":x")]
    public void Wenn_Zeichensetzung_am_Wort_haengt_dann_ist_es_kein_Token(string wort)
    {
        var bild = Fallbuch.Bild("Login " + wort);

        Assert.That(bild.Resttitel, Is.EqualTo("Login " + wort));
        Assert.That(bild.Zustaendige, Is.Empty);
        Assert.That(bild.Klasse, Is.Null);
        Assert.That(bild.Faellig, Is.Null);
        Assert.That(bild.Herkunft, Is.Empty);
    }

    [Test]
    public void Wenn_der_Verweis_Markup_ist_dann_wird_er_wie_jeder_zulaessige_Verweis_gelesen()
    {
        var bild = Fallbuch.Bild("Login kd:<script> kd:javascript:alert(1)");

        Assert.That(bild.Herkunft.Select(herkunft => herkunft.Verweis), Is.EqualTo(new[] { "<script>", "javascript:alert(1)" }));
    }

    [Test]
    public void Wenn_zwei_Zerlegungen_aufgeloest_werden_dann_gilt_dieselbe_Welt_fuer_beide()
    {
        var erste = Fallbuch.Bild("Eins @jb");
        var zweite = Fallbuch.Bild("Zwei @mi class:bug");

        Assert.That(erste.Zustaendige.Single().Kuerzel, Is.EqualTo("jb"));
        Assert.That(zweite.Zustaendige.Single().Kuerzel, Is.EqualTo("mi"));
        Assert.That(zweite.Klasse, Is.Not.Null);
    }

    private static bool GleicherFehler(Bildfehler links, Bildfehler rechts) =>
        links.Feld == rechts.Feld && links.Code == rechts.Code && (links.Kuerzel ?? []).SequenceEqual(rechts.Kuerzel ?? []);
}
