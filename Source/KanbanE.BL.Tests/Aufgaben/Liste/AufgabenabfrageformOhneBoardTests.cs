using KanbanE.BL.Abfragen;
using KanbanE.BL.Aufgaben.Liste;

namespace KanbanE.BL.Tests.Aufgaben.Liste;

// B1847 (R00172 Kriterien 1, 2, 4; ADR-0123 Entscheidung 1 und 4; Angriffsmatrix I0128 A1–A5, Q2, Q3): `ohneboard` und `gesamt` stehen in der Positivliste, beide nur mit dem Wert `ja`;
// Widersprüche sind 400 (Filter), nie eine leere Seite, und die Form kommt vor jeder Auflösung. Jede 400-Zelle trägt ihre Positivkontrolle im selben Testfall, sonst ginge sie
// auch grün, wenn die Namen noch unbekannt wären.
[TestFixture]
public sealed class AufgabenabfrageformOhneBoardTests
{
    private static readonly Aufgabenabfrageergebnis FilterFalsch = new Aufgabenabfrageergebnis.FormFalsch(Aufgabenformgrund.Filter);

    [TestCase("ohneboard")]
    [TestCase("gesamt")]
    public void Wenn_ein_neuer_Name_mit_ja_gesendet_wird_dann_wirkt_er_und_heisst_in_der_Protokollliste_nur_als_Name(string name)
    {
        var abfrage = Gelesen(Werte((name, "ja")));

        Assert.That(abfrage.OhneBoard, Is.EqualTo(name == "ohneboard"));
        Assert.That(abfrage.Gesamt, Is.EqualTo(name == "gesamt"));
        Assert.That(abfrage.Filternamen, Is.EqualTo(new[] { name }));
    }

    [Test]
    public void Wenn_beide_neuen_Namen_zusammen_gesendet_werden_dann_gelten_beide()
    {
        var abfrage = Gelesen(Werte(("ohneboard", "ja"), ("gesamt", "ja")));

        Assert.That(abfrage.OhneBoard && abfrage.Gesamt, Is.True);
    }

    [Test]
    public void Wenn_nichts_gesendet_wird_dann_gelten_weder_ohneboard_noch_gesamt()
    {
        var abfrage = Gelesen(Werte());

        Assert.That(abfrage.OhneBoard || abfrage.Gesamt, Is.False);
    }

    // A2, A3, Q3: nur der Wert `ja`, Namen genau und je einmal; mit der Positivkontrolle je Name.
    [TestCase("ohneboard")]
    [TestCase("gesamt")]
    public void Wenn_der_Wert_nicht_genau_ja_ist_dann_ist_die_Form_falsch(string name)
    {
        Assert.That(Aufgabenabfrageform.Lies(Werte((name, "ja"))), Is.TypeOf<Aufgabenabfrageergebnis.Gelesen>(), "Positivkontrolle");
        foreach (var wert in new[] { "JA", "Ja", "ja ", " ja", "true", "1", "nein", "", "ja,ja", "%6Aa", "ja\0", "já" })
        {
            Assert.That(Aufgabenabfrageform.Lies(Werte((name, wert))), Is.EqualTo(FilterFalsch), $"{name}={wert}");
        }
    }

    [TestCase("ohneboard")]
    [TestCase("gesamt")]
    public void Wenn_ein_neuer_Name_doppelt_oder_anders_geschrieben_kommt_dann_ist_die_Form_falsch(string name)
    {
        var doppelt = Werte();
        doppelt[name] = new Abfragewert(null, true);

        Assert.That(Aufgabenabfrageform.Lies(doppelt), Is.EqualTo(FilterFalsch), "doppelt");
        Assert.That(Aufgabenabfrageform.Lies(Werte((name.ToUpperInvariant(), "ja"))), Is.EqualTo(FilterFalsch), "Großschreibung");
        Assert.That(Aufgabenabfrageform.Lies(Werte((name + "[]", "ja"))), Is.EqualTo(FilterFalsch), "Feldschreibweise");
        Assert.That(Aufgabenabfrageform.Lies(Werte((name, "ja"))), Is.TypeOf<Aufgabenabfrageergebnis.Gelesen>(), "Positivkontrolle");
    }

    // A4 (Muss, Q2): die Form kommt vor der Auflösung — für jedes Board dieselbe Antwort, sichtbar, unsichtbar, gelöscht, unbekannt oder leer; nie eine leere Seite.
    [Test]
    public void Wenn_ohneboard_mit_board_oder_spalte_kommt_dann_ist_die_Form_falsch_fuer_jeden_Boardwert()
    {
        Assert.That(Aufgabenabfrageform.Lies(Werte(("ohneboard", "ja"))), Is.TypeOf<Aufgabenabfrageergebnis.Gelesen>(), "Positivkontrolle");
        foreach (var board in new[] { "entwicklung", "personal", "altakte-4", "gibtesnicht", "", "GROSS", "mit leerzeichen" })
        {
            Assert.That(Aufgabenabfrageform.Lies(Werte(("ohneboard", "ja"), ("board", board))), Is.EqualTo(FilterFalsch), $"board={board}");
            Assert.That(Aufgabenabfrageform.Lies(Werte(("ohneboard", "ja"), ("board", board), ("spalte", "1"))), Is.EqualTo(FilterFalsch), $"board={board}&spalte");
        }

        Assert.That(Aufgabenabfrageform.Lies(Werte(("ohneboard", "ja"), ("spalte", "1"))), Is.EqualTo(FilterFalsch), "spalte allein");
        Assert.That(Aufgabenabfrageform.Lies(Werte(("ohneboard", "ja"), ("board", "entwicklung"), ("limit", "0"))), Is.EqualTo(FilterFalsch), "Filter vor limit");
    }

    // A5 (Muss, Q3): die Zahl hängt nicht von der Seite ab; die Antwort ist für einen gültigen und jeden ungültigen Cursor dieselbe — kein Orakel über die Gültigkeit.
    [Test]
    public void Wenn_gesamt_mit_nach_kommt_dann_ist_die_Form_falsch_fuer_gueltigen_und_ungueltigen_Cursor()
    {
        Assert.That(Aufgabenabfrageform.Lies(Werte(("gesamt", "ja"))), Is.TypeOf<Aufgabenabfrageergebnis.Gelesen>(), "Positivkontrolle");
        foreach (var nach in new[] { new Aufgabencursor(99).AlsText(), "MS4z", "müll", "", "!!!", new string('A', 65) })
        {
            Assert.That(Aufgabenabfrageform.Lies(Werte(("gesamt", "ja"), ("nach", nach))), Is.EqualTo(FilterFalsch), $"nach={nach}");
        }
    }

    [Test]
    public void Wenn_ohneboard_und_gesamt_zusammen_ohne_Widerspruch_kommen_dann_gelten_auch_die_alten_Filter_daneben()
    {
        var abfrage = Gelesen(Werte(("ohneboard", "ja"), ("gesamt", "ja"), ("klasse", "bug"), ("label", "ui"), ("limit", "10")));

        Assert.That(abfrage.Klasse, Is.EqualTo("bug"));
        Assert.That(abfrage.Label, Is.EqualTo("UI"));
        Assert.That(abfrage.Limit, Is.EqualTo(10));
        Assert.That(abfrage.Filternamen, Is.EqualTo(new[] { "klasse", "label", "ohneboard", "gesamt" }));
    }

    private static Aufgabenabfrage Gelesen(Dictionary<string, Abfragewert> werte)
    {
        var ergebnis = Aufgabenabfrageform.Lies(werte);
        Assert.That(ergebnis, Is.TypeOf<Aufgabenabfrageergebnis.Gelesen>(), "Ergebnis " + ergebnis);
        return ((Aufgabenabfrageergebnis.Gelesen)ergebnis).Abfrage;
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
