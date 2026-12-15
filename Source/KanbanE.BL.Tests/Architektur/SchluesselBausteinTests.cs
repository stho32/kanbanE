using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

// R00146 (I0039), Angriffsmatrix I0039 C11, C12, I10, M14: nur das SchluesselRepository nennt die Tabelle, der Fang des Wettlaufs prüft Nummer und Namen des Schlüssels
// und nie den Text der Meldung; jede künftige Löschung eines Platzes muss den Schlüssel der Karte mitführen, sonst bräche der Fremdschlüssel erst zur Laufzeit.
[TestFixture]
public sealed class SchluesselBausteinTests
{
    private static readonly Regex PlatzLoeschung = new(@"DELETE\s+(FROM\s+)?dbo\.Platz\b", RegexOptions.IgnoreCase);

    private readonly Quelltext _quelle = Quelltext.Finde();

    // Kommentare dürfen die Tabelle nennen; gezählt wird der Code.
    private static bool NenntDieTabelleImCode(string text) =>
        text.Split('\n').Any(zeile => !zeile.TrimStart().StartsWith("//", StringComparison.Ordinal) && zeile.Contains("AufgabeSchluessel", StringComparison.Ordinal));

    [Test]
    public void I10_kein_Quelltext_ausserhalb_des_SchluesselRepositorys_nennt_die_Tabelle()
    {
        var nenner = _quelle.QuelldateienMit("KanbanE.BL", NenntDieTabelleImCode)
            .Where(pfad => !pfad.StartsWith("Migrationen" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            .ToList();

        Assert.That(nenner, Is.EquivalentTo(new[] { Path.Combine("Aufgaben", "Schluessel", "SchluesselRepository.cs") }),
            "geschrieben und gelesen wird allein im SchluesselRepository; Löschungen von Plätzen nennt es nicht, weil es keine gibt");
    }

    [Test]
    public void C11_der_Fang_der_Eindeutigkeitsverletzung_liest_nie_den_Text_der_Meldung_ausser_ueber_die_Namensregel()
    {
        var text = File.ReadAllText(Path.Combine(_quelle.Wurzel.FullName, "KanbanE.BL", "Aufgaben", "Schluessel", "SchluesselRepository.cs"));

        Assert.That(text, Does.Contain("SqlEindeutigkeitsverletzung.NenntSchluessel(fehler.Number, fehler.Message, Schluesselname)"));
        Assert.That(text, Does.Not.Contain("SqlEindeutigkeit.WurdeVerletzt"), "die Contains-Prüfung über den Meldungstext verwechselt Schlüsselwerte mit Namen");
        Assert.That(Regex.IsMatch(text, @"Message\s*\.\s*Contains"), Is.False);
        Assert.That(text, Does.Contain("\"UQ_AufgabeSchluessel_Schluessel\""));
    }

    [Test]
    public void C12_die_Wettlaufausnahme_traegt_keine_innere_Ausnahme_und_keinen_Schluesselwert()
    {
        var zeilen = File.ReadAllLines(Path.Combine(_quelle.Wurzel.FullName, "KanbanE.BL", "Aufgaben", "Schluessel", "SchluesselWettlaufException.cs"));
        var text = string.Join('\n', zeilen.Where(zeile => !zeile.TrimStart().StartsWith("//", StringComparison.Ordinal)));

        Assert.That(text, Does.Not.Contain("innerException"));
        Assert.That(text, Does.Not.Contain("SqlException"));
        Assert.That(text, Does.Not.Contain("schluessel"));
    }

    [Test]
    public void M14_jede_Loeschung_eines_Platzes_nennt_im_selben_Statement_die_Schluesseltabelle()
    {
        var ohneSchluessel = new List<string>();
        foreach (var datei in _quelle.QuelldateienMit("KanbanE.BL", text => PlatzLoeschung.IsMatch(text)))
        {
            var text = File.ReadAllText(Path.Combine(_quelle.Wurzel.FullName, "KanbanE.BL", datei));
            foreach (Match treffer in Regex.Matches(text, "\"\"\"(?<sql>.*?)\"\"\"", RegexOptions.Singleline))
            {
                if (PlatzLoeschung.IsMatch(treffer.Groups["sql"].Value) && !treffer.Groups["sql"].Value.Contains("AufgabeSchluessel", StringComparison.Ordinal))
                {
                    ohneSchluessel.Add(datei);
                }
            }
        }

        Assert.That(ohneSchluessel, Is.Empty);
    }

    [Test]
    public void M14_Positivkontrolle_die_Regel_erkennt_eine_Loeschung_ohne_den_Schluessel()
    {
        Assert.That(PlatzLoeschung.IsMatch("DELETE FROM dbo.Platz WHERE AufgabeId = @Id"), Is.True);
        Assert.That(PlatzLoeschung.IsMatch("DELETE dbo.Platz WHERE AufgabeId = @Id"), Is.True);
        Assert.That(PlatzLoeschung.IsMatch("DELETE FROM dbo.PlatzVerlauf WHERE AufgabeId = @Id"), Is.False);
    }
}
