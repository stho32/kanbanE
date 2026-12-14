using KanbanE.BL.Abfragen;
using KanbanE.BL.Aufgaben.Liste;

namespace KanbanE.BL.Tests.Aufgaben.Liste;

// B1458 (R00143, ADR-0097 Entscheidung 6; Angriffsmatrix I0035 A6, D2, D9, E1–E6, M4, M5, M17): die Form aller Parameter, bevor irgendetwas nachgeschlagen wird.
// Abgetastet wird die ganze Positivliste und eine Reihe anderer Namen — nie eine Auswahl von Beispielen.
[TestFixture]
public sealed class AufgabenabfrageformTests
{
    private static readonly string[] Positivliste = ["board", "spalte", "klasse", "signal", "zustaendige", "label", "nach", "limit"];

    private static readonly Dictionary<string, string> GueltigerWert = new(StringComparer.Ordinal)
    {
        ["board"] = "entwicklung", ["spalte"] = "7", ["klasse"] = "bug", ["signal"] = "fragen", ["zustaendige"] = "mi", ["label"] = "ui",
        ["nach"] = "MS4xMjM", ["limit"] = "50"
    };

    [TestCaseSource(nameof(Positivliste))]
    public void Wenn_ein_Name_der_Positivliste_mit_gueltigem_Wert_gesendet_wird_dann_wirkt_er(string name)
    {
        var werte = Werte((name, GueltigerWert[name]));
        if (name == "spalte")
        {
            werte["board"] = new("entwicklung", false);
        }

        var ergebnis = Aufgabenabfrageform.Lies(werte);

        var abfrage = ((Aufgabenabfrageergebnis.Gelesen)ergebnis).Abfrage;
        Assert.That(abfrage.Filternamen.Concat(abfrage.Nach is null ? [] : ["nach"]).Concat(abfrage.Limit == 50 && name != "limit" ? [] : ["limit"]), Does.Contain(name));
    }

    [Test]
    public void Wenn_alle_Namen_gesetzt_sind_dann_traegt_die_Abfrage_jeden_Wert_und_das_Label_als_Faltschluessel()
    {
        var werte = Werte(("board", "entwicklung"), ("spalte", "7"), ("klasse", "bug"), ("signal", "fragen"), ("zustaendige", "mi"), ("label", "Grüße ui"),
            ("nach", new Aufgabencursor(99).AlsText()), ("limit", "120"));

        var abfrage = ((Aufgabenabfrageergebnis.Gelesen)Aufgabenabfrageform.Lies(werte)).Abfrage;

        Assert.That(abfrage.Board, Is.EqualTo("entwicklung"));
        Assert.That(abfrage.Spalte, Is.EqualTo(7));
        Assert.That(abfrage.Klasse, Is.EqualTo("bug"));
        Assert.That(abfrage.Signal, Is.EqualTo("fragen"));
        Assert.That(abfrage.Zustaendige, Is.EqualTo("mi"));
        Assert.That(abfrage.Label, Is.EqualTo("GRÜßE UI"), "invariante Großform wie beim Schreiben (ToUpperInvariant), kein ß-Sonderfall");
        Assert.That(abfrage.Nach, Is.EqualTo(new Aufgabencursor(99)));
        Assert.That(abfrage.Limit, Is.EqualTo(120));
    }

    [Test]
    public void Wenn_nichts_gesendet_wird_dann_gilt_die_Vorgabe_50_ohne_Filter()
    {
        var abfrage = ((Aufgabenabfrageergebnis.Gelesen)Aufgabenabfrageform.Lies(Werte())).Abfrage;

        Assert.That(abfrage, Is.EqualTo(new Aufgabenabfrage(null, null, null, null, null, null, null, 50)));
        Assert.That(abfrage.Filternamen, Is.Empty);
    }

    [TestCase("Board")]
    [TestCase("BOARD")]
    [TestCase("lable")]
    [TestCase("schluessel")]
    [TestCase("reserviert")]
    [TestCase("archiv")]
    [TestCase("origin")]
    [TestCase("herkunft")]
    [TestCase("q")]
    [TestCase("sort")]
    [TestCase("sortierung")]
    [TestCase("seite")]
    [TestCase("proSeite")]
    [TestCase("due")]
    [TestCase("")]
    [TestCase(" ")]
    [TestCase("board ")]
    [TestCase(" board")]
    [TestCase("board[]")]
    [TestCase("board.x")]
    [TestCase("board\0")]
    [TestCase("bóard")]
    [TestCase("ｂoard")]
    [TestCase("limit1")]
    [TestCase("Limit")]
    [TestCase("NACH")]
    public void Wenn_ein_anderer_Name_gesendet_wird_dann_ist_die_Abfrage_falsch_und_nie_die_ungefilterte_Liste(string name)
    {
        var ergebnis = Aufgabenabfrageform.Lies(Werte((name, "entwicklung")));

        Assert.That(ergebnis, Is.EqualTo(new Aufgabenabfrageergebnis.FormFalsch(Aufgabenformgrund.Filter)), $"Name »{name}«");
    }

    [TestCaseSource(nameof(Positivliste))]
    public void Wenn_ein_Name_zweimal_kommt_dann_ist_die_Abfrage_falsch_auch_bei_gleichem_Wert(string name)
    {
        var werte = Werte((name, GueltigerWert[name]));
        werte["board"] = name == "board" ? new(null, true) : new("entwicklung", false);
        werte[name] = new(null, true);

        Assert.That(Aufgabenabfrageform.Lies(werte), Is.EqualTo(new Aufgabenabfrageergebnis.FormFalsch(Aufgabenformgrund.Filter)));
    }

    [Test]
    public void Wenn_spalte_ohne_board_kommt_dann_ist_die_Abfrage_falsch()
    {
        Assert.That(Aufgabenabfrageform.Lies(Werte(("spalte", "7"))), Is.EqualTo(new Aufgabenabfrageergebnis.FormFalsch(Aufgabenformgrund.Filter)));
    }

    [TestCase("board", "")]
    [TestCase("board", "Entwicklung")]
    [TestCase("board", "entwicklung ")]
    [TestCase("board", "ｅntwicklung")]
    [TestCase("board", "a_b")]
    [TestCase("board", "%00")]
    [TestCase("board", "gibt es nicht")]
    [TestCase("board", "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    [TestCase("spalte", "")]
    [TestCase("spalte", "0")]
    [TestCase("spalte", "-1")]
    [TestCase("spalte", "01")]
    [TestCase("spalte", "1.0")]
    [TestCase("spalte", "+1")]
    [TestCase("spalte", " 1")]
    [TestCase("spalte", "2147483648")]
    [TestCase("spalte", "99999999999999999999")]
    [TestCase("spalte", "１")]
    [TestCase("klasse", "")]
    [TestCase("klasse", "Bug")]
    [TestCase("klasse", "%00")]
    [TestCase("klasse", "1bug")]
    [TestCase("klasse", "bug-")]
    [TestCase("klasse", "aaaaaaaaaaaaaaaaaaaaaaaaa")]
    [TestCase("klasse", "bug ")]
    [TestCase("signal", "")]
    [TestCase("signal", "Fragen")]
    [TestCase("signal", "fra gen")]
    [TestCase("signal", "aaaaaaaaaaaaaaaaaaaaaaaaa")]
    [TestCase("zustaendige", "")]
    [TestCase("zustaendige", " ")]
    [TestCase("zustaendige", "MI")]
    [TestCase("zustaendige", "ｍi")]
    [TestCase("zustaendige", "abcdefghi")]
    [TestCase("zustaendige", "m-i")]
    [TestCase("label", "")]
    [TestCase("label", "   ")]
    [TestCase("label", "a\nb")]
    [TestCase("label", "a\u0000b")]
    [TestCase("label", "a\tb")]
    [TestCase("label", "​")]
    public void Wenn_der_Wert_eines_Filters_nicht_die_Form_hat_dann_ist_die_Abfrage_falsch(string name, string wert)
    {
        var werte = Werte((name, wert));
        if (name == "spalte")
        {
            werte["board"] = new("entwicklung", false);
        }

        Assert.That(Aufgabenabfrageform.Lies(werte), Is.EqualTo(new Aufgabenabfrageergebnis.FormFalsch(Aufgabenformgrund.Filter)), $"{name}={wert}");
    }

    [Test]
    public void Wenn_ein_Label_100_Zeichen_hat_dann_gilt_es_und_bei_101_ist_die_Abfrage_falsch_gezaehlt_in_Codepunkten()
    {
        var hundert = new string('a', 100);
        var hundertEins = new string('a', 101);
        var hundertEmoji = string.Concat(Enumerable.Repeat("😀", 100));
        var hundertEinsEmoji = string.Concat(Enumerable.Repeat("😀", 101));

        Assert.That(Aufgabenabfrageform.Lies(Werte(("label", hundert))), Is.TypeOf<Aufgabenabfrageergebnis.Gelesen>());
        Assert.That(Aufgabenabfrageform.Lies(Werte(("label", hundertEmoji))), Is.TypeOf<Aufgabenabfrageergebnis.Gelesen>(), "100 Codepunkte, 200 UTF-16-Einheiten");
        Assert.That(Aufgabenabfrageform.Lies(Werte(("label", hundertEins))), Is.EqualTo(new Aufgabenabfrageergebnis.FormFalsch(Aufgabenformgrund.Filter)));
        Assert.That(Aufgabenabfrageform.Lies(Werte(("label", hundertEinsEmoji))), Is.EqualTo(new Aufgabenabfrageergebnis.FormFalsch(Aufgabenformgrund.Filter)));
        Assert.That(Aufgabenabfrageform.Lies(Werte(("label", new string('a', 100_000)))), Is.EqualTo(new Aufgabenabfrageergebnis.FormFalsch(Aufgabenformgrund.Filter)), "sehr lang");
    }

    [TestCase("' OR 1=1 --")]
    [TestCase("'; WAITFOR DELAY '0:0:5'--")]
    [TestCase("%' OR '%'='")]
    [TestCase("[")]
    [TestCase("^")]
    [TestCase("\\")]
    [TestCase("_")]
    [TestCase("%")]
    [TestCase("Ü ß 😀")]
    public void Wenn_ein_Label_Sonderzeichen_traegt_dann_gilt_es_als_Text_und_wird_nur_gefaltet(string label)
    {
        var abfrage = ((Aufgabenabfrageergebnis.Gelesen)Aufgabenabfrageform.Lies(Werte(("label", label)))).Abfrage;

        Assert.That(abfrage.Label, Is.EqualTo(label.ToUpperInvariant()));
    }

    [Test]
    public void Wenn_none_und_any_gesendet_werden_dann_sind_es_Sonderwerte_der_Filter()
    {
        var abfrage = ((Aufgabenabfrageergebnis.Gelesen)Aufgabenabfrageform.Lies(Werte(("klasse", "none"), ("signal", "any")))).Abfrage;

        Assert.That((abfrage.Klasse, abfrage.Signal), Is.EqualTo((Aufgabenabfrage.OhneKlasse, Aufgabenabfrage.IrgendeinSignal)));
    }

    [Test]
    public void Wenn_signal_due_gesendet_wird_dann_hat_es_die_Form_eines_Schluessels_und_die_Existenz_entscheidet_spaeter()
    {
        Assert.That(Aufgabenabfrageform.Lies(Werte(("signal", "due"))), Is.TypeOf<Aufgabenabfrageergebnis.Gelesen>());
    }

    [TestCase("0")]
    [TestCase("201")]
    [TestCase("01")]
    [TestCase("+5")]
    [TestCase("-1")]
    [TestCase(" 5")]
    [TestCase("5 ")]
    [TestCase("1e2")]
    [TestCase("0x10")]
    [TestCase("５")]
    [TestCase("99999999999999999999")]
    [TestCase("abc")]
    [TestCase("")]
    [TestCase("5.0")]
    public void Wenn_limit_nicht_1_bis_200_in_kanonischer_Schreibweise_ist_dann_ist_die_Abfrage_falsch(string limit)
    {
        Assert.That(Aufgabenabfrageform.Lies(Werte(("limit", limit))), Is.EqualTo(new Aufgabenabfrageergebnis.FormFalsch(Aufgabenformgrund.Limit)), limit);
        Assert.That(Aufgabenabfrageform.Lies(Werte(("limit", new string('1', 300)))), Is.EqualTo(new Aufgabenabfrageergebnis.FormFalsch(Aufgabenformgrund.Limit)), "300 Ziffern");
    }

    [TestCase("1", 1)]
    [TestCase("50", 50)]
    [TestCase("119", 119)]
    [TestCase("200", 200)]
    public void Wenn_limit_1_bis_200_ist_dann_gilt_es(string limit, int erwartet)
    {
        var abfrage = ((Aufgabenabfrageergebnis.Gelesen)Aufgabenabfrageform.Lies(Werte(("limit", limit)))).Abfrage;

        Assert.That(abfrage.Limit, Is.EqualTo(erwartet));
    }

    [TestCase("")]
    [TestCase("!!!")]
    [TestCase("MS4x+w")]
    [TestCase("MQ")]
    public void Wenn_nach_kein_lesbarer_Cursor_ist_dann_ist_die_Abfrage_falsch(string nach)
    {
        Assert.That(Aufgabenabfrageform.Lies(Werte(("nach", nach))), Is.EqualTo(new Aufgabenabfrageergebnis.FormFalsch(Aufgabenformgrund.Cursor)), nach);
        Assert.That(Aufgabenabfrageform.Lies(Werte(("nach", new string('A', 65)))), Is.EqualTo(new Aufgabenabfrageergebnis.FormFalsch(Aufgabenformgrund.Cursor)), "65 Zeichen");
    }

    [Test]
    public void Rangfolge_Namen_vor_Filterform_vor_Cursor_vor_limit()
    {
        var filterFalsch = ("klasse", "%00");
        var cursorFalsch = ("nach", "!!!");
        var limitFalsch = ("limit", "0");
        var namenFalsch = ("unbekannt", "1");

        Assert.That(Aufgabenabfrageform.Lies(Werte(namenFalsch, filterFalsch, cursorFalsch, limitFalsch)), Is.EqualTo(new Aufgabenabfrageergebnis.FormFalsch(Aufgabenformgrund.Filter)));
        Assert.That(Aufgabenabfrageform.Lies(Werte(filterFalsch, cursorFalsch, limitFalsch)), Is.EqualTo(new Aufgabenabfrageergebnis.FormFalsch(Aufgabenformgrund.Filter)));
        Assert.That(Aufgabenabfrageform.Lies(Werte(cursorFalsch, limitFalsch)), Is.EqualTo(new Aufgabenabfrageergebnis.FormFalsch(Aufgabenformgrund.Cursor)));
        Assert.That(Aufgabenabfrageform.Lies(Werte(limitFalsch, ("board", "personal"))), Is.EqualTo(new Aufgabenabfrageergebnis.FormFalsch(Aufgabenformgrund.Limit)),
            "ein unsichtbares Board mit falschem limit ist 400 — die Form kommt vor jeder Frage nach der Existenz (Matrix A6)");
    }

    private static Dictionary<string, Abfragewert> Werte(params (string Name, string Wert)[] paare)
    {
        var werte = new Dictionary<string, Abfragewert>(StringComparer.Ordinal);
        foreach (var (name, wert) in paare)
        {
            werte[name] = new Abfragewert(wert, false);
        }

        return werte;
    }
}
