namespace KanbanE.BL.Tests.Architektur;

// R00074 K1/K2: als Typnamen einer Komponente zählen nur Typen auf oberster Ebene; Klammern in Kommentaren und Literalen verschieben die Tiefe nicht (ADR-0054, 2A).
[TestFixture]
public sealed class QuelltextTests
{
    [Test]
    public void P4_Wenn_Klammern_in_Literalen_und_Kommentaren_vor_dem_Typ_stehen_dann_ist_nur_der_aeussere_Typ_auf_oberster_Ebene()
    {
        const string quelltext =
            "namespace T;\n" +
            "var a = '{';\n" +
            "var b = \"}\";\n" +
            "var c = @\"{\";\n" +
            "var d = \"\"\"\n    {\n    \"\"\";\n" +
            "// {\n" +
            "/* { */\n" +
            "public sealed record Oben\n" +
            "{\n" +
            "    public sealed record Innen;\n" +
            "}\n";

        var typen = Quelltext.TypenAufObersterEbene(quelltext);

        Assert.That(typen, Is.EquivalentTo(new[] { "Oben" }));
    }

    private static IEnumerable<TestCaseData> Literalarten()
    {
        yield return new TestCaseData("'{'").SetArgDisplayNames("Zeichen auf");
        yield return new TestCaseData("'}'").SetArgDisplayNames("Zeichen zu");
        yield return new TestCaseData("'\\'' + '{'").SetArgDisplayNames("Zeichen mit maskiertem Apostroph");
        yield return new TestCaseData("'\"' + '{'").SetArgDisplayNames("Zeichen Anführungszeichen");
        yield return new TestCaseData("\"{\" + \"}\"").SetArgDisplayNames("String");
        yield return new TestCaseData("\"\\\"{\"").SetArgDisplayNames("String mit maskiertem Anführungszeichen");
        yield return new TestCaseData("\"\" + \"{\"").SetArgDisplayNames("leerer String");
        yield return new TestCaseData("\"//\" + '{'").SetArgDisplayNames("String mit Zeilenkommentarzeichen");
        yield return new TestCaseData("\"/*\" + \"}\"").SetArgDisplayNames("String mit Blockkommentarzeichen");
        yield return new TestCaseData("@\"{\"").SetArgDisplayNames("wörtlich");
        yield return new TestCaseData("@\"\"\"{\"").SetArgDisplayNames("wörtlich mit verdoppeltem Anführungszeichen");
        yield return new TestCaseData("@\"\\\" + \"{\"").SetArgDisplayNames("wörtlich mit Backslash am Ende");
        yield return new TestCaseData("\"\"\"\n{\n\"\"\"").SetArgDisplayNames("roh mehrzeilig");
        yield return new TestCaseData("\"\"\"{\"\"\"").SetArgDisplayNames("roh einzeilig");
        yield return new TestCaseData("\"\"\"\"\n\"\"\"}\n\"\"\"\"").SetArgDisplayNames("roh mit vier Anführungszeichen");
        yield return new TestCaseData("$\"{x}{{\"").SetArgDisplayNames("interpoliert mit maskierter Klammer");
        yield return new TestCaseData("$\"{(a ? \"}\" : \"{\")}\"").SetArgDisplayNames("interpoliert mit Strings im Loch");
        yield return new TestCaseData("$\"{x:N2}}}\"").SetArgDisplayNames("interpoliert mit Formatangabe");
        yield return new TestCaseData("$\"{d:dd//MM}\" + '{'").SetArgDisplayNames("interpoliert mit Schrägstrichen in der Formatangabe");
        yield return new TestCaseData("$@\"{x}\"\"{{\"").SetArgDisplayNames("interpoliert wörtlich");
        yield return new TestCaseData("@$\"\\\" + \"{\"").SetArgDisplayNames("wörtlich interpoliert mit Backslash am Ende");
        yield return new TestCaseData("$\"\"\"{x}\"\"\" + '{'").SetArgDisplayNames("roh interpoliert");
        yield return new TestCaseData("$$\"\"\"{{x}} { \"\"\"").SetArgDisplayNames("roh interpoliert mit zwei Dollarzeichen");
        yield return new TestCaseData("$\"\"\"{\"}\"}\"\"\"").SetArgDisplayNames("roh interpoliert mit String im Loch");
        yield return new TestCaseData("$\"\"\"{ \"\"\"{\"\"\" }\"\"\"").SetArgDisplayNames("roh interpoliert mit rohem String im Loch");
        yield return new TestCaseData("// {\n").SetArgDisplayNames("Zeilenkommentar");
        yield return new TestCaseData("/* { */").SetArgDisplayNames("Blockkommentar auf");
        yield return new TestCaseData("/* } \" */").SetArgDisplayNames("Blockkommentar zu mit Anführungszeichen");
    }

    [TestCaseSource(nameof(Literalarten))]
    public void Wenn_ein_Literal_oder_Kommentar_Klammern_enthaelt_dann_verschiebt_es_die_Tiefe_nicht(string literal)
    {
        var quelltext = $"namespace T;\n{literal};\npublic sealed record Oben\n{{\n    {literal};\n    public sealed record Innen;\n}}\n";

        var typen = Quelltext.TypenAufObersterEbene(quelltext);

        Assert.That(typen, Is.EquivalentTo(new[] { "Oben" }));
    }

    [Test]
    public void Wenn_ein_Block_Namensraum_den_Typ_umschliesst_dann_zaehlt_der_Typ_darin_als_oberste_Ebene()
    {
        const string quelltext = "namespace T.A\n{\n    public sealed class Oben\n    {\n        private sealed class Innen { }\n    }\n}\n";

        var typen = Quelltext.TypenAufObersterEbene(quelltext);

        Assert.That(typen, Is.EquivalentTo(new[] { "Oben" }));
    }

    [Test]
    public void Wenn_eine_Datei_ohne_Namensraum_mehrere_Typen_deklariert_dann_zaehlen_alle_aeusseren()
    {
        const string quelltext = "internal enum Art { Eins, Zwei }\ninternal readonly record struct Wert(int Zahl);\ninterface IDing { void Tu(); }\n";

        var typen = Quelltext.TypenAufObersterEbene(quelltext);

        Assert.That(typen, Is.EquivalentTo(new[] { "Art", "Wert", "IDing" }));
    }

    [Test]
    public void P5_Wenn_jede_Quelldatei_der_BL_gelesen_wird_dann_liefert_jede_mindestens_einen_Typ_auf_oberster_Ebene()
    {
        var quelle = Quelltext.Finde();

        var alleDateien = quelle.QuelldateienMit("KanbanE.BL", _ => true);
        var ohneTyp = quelle.QuelldateienMit("KanbanE.BL", text => Quelltext.TypenAufObersterEbene(text).Count == 0);

        Assert.That(alleDateien, Has.Some.EndsWith("Herkunftsliste.cs"), "Positivkontrolle: die BL wird abgetastet");
        Assert.That(ohneTyp, Is.Empty);
    }

    [Test]
    public void P5_Wenn_jede_Quelldatei_der_BL_gelesen_wird_dann_ist_ihr_Klammerstand_am_Ende_null()
    {
        var quelle = Quelltext.Finde();

        var unausgewogen = quelle.QuelldateienMit("KanbanE.BL", text => Quelltext.Klammerstand(text) != 0);

        Assert.That(unausgewogen, Is.Empty);
    }

    [TestCase("#region Peter's Sachen")]
    [TestCase("#pragma warning disable CS0618 // Peter's")]
    [TestCase("  #if DEBUG // it's")]
    public void Wenn_eine_Praeprozessorzeile_einen_Apostroph_enthaelt_dann_wird_er_nicht_als_Zeichenliteral_gelesen(string zeile)
    {
        var quelltext = $"namespace T;\n{zeile}\npublic sealed record Oben\n{{\n    public sealed record Innen;\n}}\n";

        var typen = Quelltext.TypenAufObersterEbene(quelltext);

        Assert.Multiple(() =>
        {
            Assert.That(typen, Is.EquivalentTo(new[] { "Oben" }));
            Assert.That(Quelltext.Klammerstand(quelltext), Is.Zero);
        });
    }

    [Test]
    public void Wenn_eine_Zeile_nach_der_Praeprozessorzeile_Code_hat_dann_bleibt_er_erhalten()
    {
        const string quelltext = "#region Peter's\npublic sealed record Oben;\n#endregion\n";

        var typen = Quelltext.TypenAufObersterEbene(quelltext);

        Assert.That(typen, Is.EquivalentTo(new[] { "Oben" }));
    }

    [Test]
    public void P1_Wenn_zwei_Ergebnisse_gleich_benannte_geschachtelte_Faelle_haben_dann_gibt_es_keine_Kante()
    {
        using var baum = Testbaum.Anlegen();
        baum.Schreibe("T/A/AErgebnis.cs", "namespace T.A; public abstract record AErgebnis { public sealed record Unbekannt : AErgebnis; }");
        baum.Schreibe("T/B/BErgebnis.cs", "namespace T.B; public abstract record BErgebnis { public sealed record Unbekannt : BErgebnis; }");

        var verweise = baum.Quelle.Komponentenverweise(Testbaum.Projekt, "T");

        Assert.That(verweise.Keys, Is.EquivalentTo(new[] { "A", "B" }), "Positivkontrolle: beide Komponenten gelesen");
        Assert.That(verweise["A"], Is.Empty);
        Assert.That(verweise["B"], Is.Empty);
    }
}
