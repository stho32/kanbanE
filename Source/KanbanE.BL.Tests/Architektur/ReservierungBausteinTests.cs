using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

// R00145 (I0037), Angriffsmatrix I0037 E13, H9–H11, M8–M10: der Baustein Reservierung hat genau eine Uhr (TimeProvider, im SQL der Parameter @Jetzt),
// einen Schreiber der Tabelle und kein SQL aus zusammengesetzten Zeichenketten; die Kennung der Instanz kommt nie über einen Zeichenkettenbau ins SQL.
[TestFixture]
public sealed class ReservierungBausteinTests
{
    private static readonly string[] Uhrzugriffe =
        ["SYSDATETIME", "GETDATE", "GETUTCDATE", "SYSDATETIMEOFFSET", "CURRENT_TIMESTAMP", "UtcNow", "DateTime.Now", "DateTimeOffset.Now", "TimeProvider.System"];

    private readonly Quelltext _quelle = Quelltext.Finde();

    [Test]
    public void E13_kein_Quelltext_des_Bausteins_liest_eine_eigene_Uhr()
    {
        foreach (var datei in Dateien())
        {
            var text = File.ReadAllText(datei);
            foreach (var zugriff in Uhrzugriffe)
            {
                var nenntZugriff = Regex.IsMatch(text, "(?<!Get)" + Regex.Escape(zugriff));
                Assert.That(nenntZugriff, Is.False, $"{Path.GetFileName(datei)} nennt {zugriff}; die Uhr kommt aus dem TimeProvider des Aufrufers");
            }
        }
    }

    [Test]
    public void E13_jedes_SQL_das_den_Beginn_vergleicht_oder_setzt_traegt_den_Parameter_Jetzt()
    {
        var repository = File.ReadAllText(Path.Combine(_quelle.Wurzel.FullName, "KanbanE.BL", "Aufgaben", "Reservierung", "ReservierungRepository.cs"));
        var sqlTexte = Regex.Matches(repository, "\"\"\"(?<sql>.*?)\"\"\"", RegexOptions.Singleline).Select(treffer => treffer.Groups["sql"].Value).ToList();
        var beginnVergleiche = new Regex(@"\bBeginn\s*(=|>|<)");

        var ohneJetzt = sqlTexte.Where(sql => beginnVergleiche.IsMatch(sql) && !sql.Contains("@Jetzt", StringComparison.Ordinal)).ToList();

        Assert.That(sqlTexte, Is.Not.Empty);
        Assert.That(ohneJetzt, Is.Empty);
        var sicht = File.ReadAllText(Path.Combine(_quelle.Wurzel.FullName, "KanbanE.BL", "Reservierungen", "Reservierungssicht.cs"));
        Assert.That(sicht, Does.Contain("@Jetzt"));
    }

    [Test]
    public void H11_in_den_SQL_Texten_des_Bausteins_steht_nur_die_Sicht_der_Frist_als_Einsatz_nie_eine_Eingabe()
    {
        var erlaubt = new[]
        {
            "Reservierungssicht.Lebend", "Reservierungssicht.GeloeschteLebend",
            // I0074: die Liste der Reservierungen zeigt die Nummer wie die Karte nur dem, der den Kreis sehen darf (A8); die Ausdrücke sind feste Spaltennamen, nie eine Eingabe.
            "Kreissichtbarkeit.Spalte(\"n\", \"n.Kennung\")", "Kreissichtbarkeit.Spalte(\"n\", \"a.Nummer\")", "Kreissichtbarkeit.Spalte(\"n\", \"n.Art\")"
        };
        var einsaetze = new Regex(@"\{(?<ausdruck>[^{}]+)\}");

        foreach (var datei in Dateien())
        {
            var text = File.ReadAllText(datei);
            var istSqlDatei = text.Contains("dbo.AufgabeReservierung", StringComparison.Ordinal);
            if (!istSqlDatei)
            {
                continue;
            }

            var sqlTexte = Regex.Matches(text, "\"\"\"(?<sql>.*?)\"\"\"", RegexOptions.Singleline).Select(treffer => treffer.Groups["sql"].Value);
            var eingesetzt = sqlTexte.SelectMany(sql => einsaetze.Matches(sql).Select(treffer => treffer.Groups["ausdruck"].Value)).ToList();
            Assert.That(eingesetzt.Distinct(), Is.SubsetOf(erlaubt), Path.GetFileName(datei));
            Assert.That(text, Does.Not.Match(@"""\s*\+\s*\w"), "kein Zeichenkettenbau mit +");
        }
    }

    [Test]
    public void H10_kein_Quelltext_ausserhalb_des_Repositorys_nennt_die_Tabelle()
    {
        var nennerAusserhalb = _quelle.QuelldateienMit("KanbanE.BL", text => text.Contains("AufgabeReservierung", StringComparison.Ordinal))
            .Where(pfad => !pfad.StartsWith("Migrationen" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            .ToList();

        Assert.That(nennerAusserhalb, Is.EquivalentTo(new[]
        {
            Path.Combine("Aufgaben", "Reservierung", "ReservierungRepository.cs"),
            Path.Combine("Aufgaben", "Reservierung", "BoardReservierungenRepository.cs"),
            Path.Combine("Boards", "Ansicht", "BoardleseRepository.cs"),
            Path.Combine("Aufgaben", "Lesen", "AufgabenleseRepository.cs"),
            Path.Combine("Aufgaben", "Ziehen", "Zugkandidaten.cs")
        }), "das Lesen (und der Vorfilter des Ziehens, nur lesend, I0038; die Boardsicht und die Liste der Reservierungen eines Boards, nur lesend, I0074) darf die Tabelle nur über den Verbund im Kopf-Lesen nennen; geschrieben wird allein im ReservierungRepository");
    }

    private IEnumerable<string> Dateien()
    {
        var bl = Path.Combine(_quelle.Wurzel.FullName, "KanbanE.BL");
        var ordner = Directory.GetFiles(Path.Combine(bl, "Aufgaben", "Reservierung"), "*.cs");
        string[] ausLesen = ["Reservierungsfrist.cs", "Reservierungssicht.cs", "Reservierungsbild.cs"];
        return ordner.Concat(ausLesen.Select(name => Path.Combine(bl, "Reservierungen", name)));
    }
}
