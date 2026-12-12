using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

// R00120 (I0241; ADR-0080 „Durchsetzung“; Angriffsmatrix I0241 C1, E5, F2, F3): drei Wege lesen und entscheiden den Nachtrag mit einer Regelklasse, und jede
// Schreibstelle der Historie bindet „nachgetragen“ aus einer Zeitangabe — nie ein Literal, das einen alten Zeitpunkt als „jetzt“ ausgäbe.
[TestFixture]
public sealed partial class NachtragsstellenTests
{
    private static readonly string[] DreiLeser = [Path.Combine("Aufgaben", "Kommentare", "Kommentarkoerperleser.cs"), Path.Combine("Boards", "Bewegen", "Bewegungsform.cs")];

    [Test]
    public void F3_Wunsch_lesen_nur_die_drei_Leser_und_entscheiden_nur_die_drei_Interactors_mit_dem_Recht_aus_dem_Platz()
    {
        var quelle = Quelltext.Finde();

        var leserBl = quelle.Fundstellen("KanbanE.BL", LiesAufruf()).Select(fund => fund.Datei).Distinct().Order().ToList();
        var leserWeb = quelle.Fundstellen("KanbanE.Web", LiesAufruf()).Select(fund => fund.Datei).Distinct().Order().ToList();
        var entscheider = quelle.Fundstellen("KanbanE.BL", TreffeAufruf()).Select(fund => fund.Datei).Distinct().Order().ToList();

        Assert.That(leserBl, Is.EqualTo(DreiLeser.Order().ToList()), "Nachtragswunsch.Lies im BL: Kommentar- und Bewegungsleser");
        Assert.That(leserWeb, Is.EqualTo(new[] { Path.Combine("Aufgaben", "Aufgabenendpunkt.cs") }), "Nachtragswunsch.Lies im Web: der Leser des Anlegens");
        Assert.That(entscheider, Is.EqualTo(new[]
        {
            Path.Combine("Aufgaben", "AufgabeAnlegen.cs"), Path.Combine("Aufgaben", "Kommentare", "KommentarTransaktion.cs"),
            Path.Combine("Boards", "Bewegen", "KarteBewegen.cs")
        }), "Nachtragsentscheidung.Treffe nur in den drei Interactors");
        var transaktion = File.ReadAllText(Path.Combine(quelle.Wurzel.FullName, "KanbanE.BL", "Aufgaben", "Kommentare", "KommentarTransaktion.cs"));
        var bearbeitungsrecht = transaktion.IndexOf("Aenderungsentscheidung.Entscheide(", StringComparison.Ordinal);
        var nachtragsrecht = transaktion.IndexOf("var darfAdministrieren = Nachtragsrecht.Gilt(benutzer, plaetze);", StringComparison.Ordinal);
        var entscheidung = transaktion.IndexOf("Nachtragsentscheidung.Treffe(wunsch, jetzt, darfAdministrieren)", StringComparison.Ordinal);
        Assert.That(new[] { bearbeitungsrecht, nachtragsrecht, entscheidung }, Is.Ordered.Ascending.And.All.GreaterThanOrEqualTo(0),
            "das Nachtragsrecht kommt aus den sichtbaren Plätzen und nach dem Bearbeitungsrecht, nie als Literal");
    }

    [Test]
    public void F3_Die_Abbildung_Nachtragsergebnis_nach_Abweisung_steht_einmal()
    {
        var quelle = Quelltext.Finde();

        var abbildungen = quelle.Fundstellen("KanbanE.BL", AbgebildeterCode()).Select(fund => fund.Datei).Distinct().Order().ToList();

        Assert.That(abbildungen, Is.EqualTo(new[] { Path.Combine("Ereignisse", "Nachtragen", "Nachtragsabweisung.cs") }),
            "Zukunft und ZuFrueh werden nur in Nachtragsabweisung auf ihren Code abgebildet");
        Assert.That(quelle.Fundstellen("KanbanE.Web", AbgebildeterCode()), Is.Empty);
    }

    [Test]
    public void F2_Die_Tuer_mit_Nachtrag_lesen_nur_die_drei_Wege_und_der_Kommentarleser_hat_keine_eigene_Formtabelle()
    {
        var quelle = Quelltext.Finde();

        var tueren = quelle.Fundstellen("KanbanE.Web", TuerMitNachtrag()).Select(fund => fund.Datei).Distinct().Order().ToList();

        Assert.That(tueren, Is.EqualTo(new[]
        {
            Path.Combine("Aufgaben", "Aufgabenendpunkt.cs"), Path.Combine("Aufgaben", "Kommentaranfrageleser.cs"), Path.Combine("Boards", "Bewegungsendpunkt.cs")
        }), "genau die drei Wege der Ausnahmeliste öffnen die Tür für `zeitpunkt`");
        var kommentarleser = File.ReadAllText(Path.Combine(quelle.Wurzel.FullName, "KanbanE.BL", "Aufgaben", "Kommentare", "Kommentarkoerperleser.cs"));
        foreach (var eigeneLesart in new[] { "TryParse", "ParseExact", "DateTimeOffset.", "AllowWhiteSpaces", "CurrentCulture", "new Regex" })
        {
            Assert.That(kommentarleser, Does.Not.Contain(eigeneLesart), "die Lesart des Zeitpunkts steht allein in Nachtragswunsch");
        }

        Assert.That(File.ReadAllText(Path.Combine(quelle.Wurzel.FullName, "KanbanE.Web", "Aufgaben", "Kommentaranfrageleser.cs")), Does.Not.Contain("Jsonanfrage.LiesObjekt("));
    }

    // Alle Schreibstellen der Historie: je INSERT mit GeschriebenAm.
    [Test]
    public void E5_Jede_Schreibstelle_der_Historie_bindet_Nachgetragen_aus_der_Zeitangabe_oder_schreibt_Zeitpunkt_gleich_Schreibzeit()
    {
        var quelle = Quelltext.Finde();
        var dateien = quelle.QuelldateienMit("KanbanE.BL", text => HistorienInsert().IsMatch(text));

        var verstoesse = dateien.SelectMany(datei => Verstoesse(File.ReadAllText(Path.Combine(quelle.Wurzel.FullName, "KanbanE.BL", datei)), datei)).ToList();

        Assert.That(dateien, Is.EqualTo(new[]
        {
            Path.Combine("Aufgaben", "Kommentare", "KommentarRepository.cs"), Path.Combine("Ereignisse", "BenutzerEreignisRepository.cs"),
            Path.Combine("Ereignisse", "EreignisRepository.cs")
        }), "nur diese drei Repositories schreiben Historienzeilen mit GeschriebenAm (ADR-0080 nannte zwei; BenutzerEreignisRepository besteht seit R00008)");
        Assert.That(verstoesse, Is.Empty);
        Assert.That(Verstoesse(File.ReadAllText(Path.Combine(quelle.Wurzel.FullName, "KanbanE.BL", "Aufgaben", "Kommentare", "KommentarRepository.cs")), "KommentarRepository.cs"), Is.Empty,
            "Positivkontrolle: der Kommentar bindet @Nachgetragen");
    }

    [Test]
    public void E5_Die_Pruefung_erkennt_ein_Literal_bei_ungleichen_Zeiten_und_laesst_die_beiden_gueltigen_Formen_zu()
    {
        const string literalMitAltemZeitpunkt = "INSERT INTO dbo.AufgabeKommentar (AufgabeId, Text, Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId) SELECT @AufgabeId, @Text, @Zeitpunkt, @GeschriebenAm, 0, b.Id, @PersonId FROM dbo.Benutzer b;";
        const string literalEins = "INSERT INTO dbo.BoardEreignis (BoardId, Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, Art) VALUES (@BoardId, @Jetzt, @Jetzt, 1, @BenutzerId, @Art);";
        const string gebunden = "INSERT INTO dbo.AufgabeKommentar (AufgabeId, Text, Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, PersonId) SELECT @AufgabeId, @Text, @Zeitpunkt, @GeschriebenAm, @Nachgetragen, b.Id, @PersonId FROM dbo.Benutzer b;";
        const string jetzt = "INSERT INTO dbo.BoardEreignis (BoardId, Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, Art) VALUES (@BoardId, @Jetzt, @Jetzt, 0, @BenutzerId, @Art);";
        const string gleichesLiteralBeiVertauschtenZeiten = "INSERT INTO dbo.BoardEreignis (BoardId, Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, Art) VALUES (@BoardId, @Zeitpunkt, @Jetzt, 0, @BenutzerId, @Art);";

        Assert.That(Verstoesse(literalMitAltemZeitpunkt, "x"), Has.Count.EqualTo(1));
        Assert.That(Verstoesse(literalEins, "x"), Has.Count.EqualTo(1));
        Assert.That(Verstoesse(gleichesLiteralBeiVertauschtenZeiten, "x"), Has.Count.EqualTo(1));
        Assert.That(Verstoesse(gebunden, "x"), Is.Empty);
        Assert.That(Verstoesse(jetzt, "x"), Is.Empty);
    }

    private static List<string> Verstoesse(string text, string datei)
    {
        var verstoesse = new List<string>();
        foreach (Match insert in HistorienInsert().Matches(text))
        {
            var spalten = insert.Groups["spalten"].Value.Split(',').Select(spalte => spalte.Trim()).ToList();
            var werte = insert.Groups["werte"].Value.Split(',').Select(wert => wert.Trim()).ToList();
            var zeit = werte[spalten.IndexOf("Zeitpunkt")];
            var schreibzeit = werte[spalten.IndexOf("GeschriebenAm")];
            var nachgetragen = werte[spalten.IndexOf("Nachgetragen")];
            var istGebunden = nachgetragen == "@Nachgetragen" && zeit == "@Zeitpunkt" && schreibzeit == "@GeschriebenAm";
            var istJetzt = nachgetragen == "0" && zeit == schreibzeit;
            if (!istGebunden && !istJetzt)
            {
                verstoesse.Add($"{datei}: {insert.Groups["tabelle"].Value} Zeitpunkt={zeit} GeschriebenAm={schreibzeit} Nachgetragen={nachgetragen}");
            }
        }

        return verstoesse;
    }

    [GeneratedRegex(@"INSERT\s+INTO\s+dbo\.(?<tabelle>AufgabeEreignis|Spaltenwechsel|BoardEreignis|BenutzerEreignis|AufgabeKommentar)\s*\((?<spalten>[^)]*\bGeschriebenAm\b[^)]*)\)\s*(?:OUTPUT[^;(]*?)?\s*(?:VALUES\s*\((?<werte>[^;]*?)\)\s*;|SELECT\s+(?<werte>[^;]*?)\s+FROM\b)",
        RegexOptions.Singleline | RegexOptions.CultureInvariant)]
    private static partial Regex HistorienInsert();

    [GeneratedRegex(@"\bNachtragswunsch\.Lies\(")]
    private static partial Regex LiesAufruf();

    [GeneratedRegex(@"\bNachtragsentscheidung\.Treffe\(")]
    private static partial Regex TreffeAufruf();

    [GeneratedRegex(@"\bNachtragscodes\.(?:Zukunft|ZuFrueh)\b")]
    private static partial Regex AbgebildeterCode();

    [GeneratedRegex(@"\bJsonanfrage\.LiesObjektMitNachtrag\(")]
    private static partial Regex TuerMitNachtrag();
}
