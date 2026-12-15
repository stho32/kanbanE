using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

// R00156 (I0038), ADR-0110 Festlegungen 3, 10 und 11, Angriffsmatrix I0038 B12, H, M9: der Baustein Ziehen schreibt keine fremde Tabelle mit eigenem SQL, hat genau eine Uhr (TimeProvider),
// setzt kein LOCK_TIMEOUT, liest Sicht und Recht erst unter der Sperre des Boards und wartet nur auf die erste Aufgabensperre.
[TestFixture]
public sealed class ZiehenBausteinTests
{
    private static readonly string[] Uhrzugriffe =
        ["SYSDATETIME", "GETDATE", "GETUTCDATE", "SYSDATETIMEOFFSET", "CURRENT_TIMESTAMP", "UtcNow", "DateTime.Now", "DateTimeOffset.Now", "TimeProvider.System"];

    private readonly Quelltext _quelle = Quelltext.Finde();

    [Test]
    public void Der_Baustein_besteht_aus_seinen_Dateien_und_keine_nennt_eine_eigene_Uhr()
    {
        var dateien = Dateien().ToList();
        Assert.That(dateien.Select(Path.GetFileName), Does.Contain("AufgabeZiehen.cs").And.Contain("Zugkandidaten.cs").And.Contain("Zug.cs"), "Positivkontrolle");
        foreach (var datei in dateien)
        {
            var text = File.ReadAllText(datei);
            foreach (var zugriff in Uhrzugriffe)
            {
                Assert.That(Regex.IsMatch(text, "(?<!Get)" + Regex.Escape(zugriff)), Is.False, $"{Path.GetFileName(datei)} nennt {zugriff}");
            }
        }
    }

    [Test]
    public void Kein_Quelltext_des_Bausteins_schreibt_mit_eigenem_SQL_und_der_Vorfilter_liest_ohne_Sperre_und_ohne_OFFSET()
    {
        var schreibend = new Regex(@"(?i)\b(?:INSERT\s+INTO|UPDATE|DELETE\s+FROM|MERGE)\s+dbo\.");
        foreach (var datei in Dateien())
        {
            Assert.That(schreibend.IsMatch(File.ReadAllText(datei)), Is.False, $"{Path.GetFileName(datei)} schreibt nicht selbst (Besitzer der Tabellen sind ihre Repositories)");
        }

        var vorfilter = File.ReadAllText(Path.Combine(Ordner(), "Zugkandidaten.cs"));
        Assert.That(vorfilter, Does.Contain("Reservierungssicht.Lebend").And.Contain("HoechstZustaendige"), "Positivkontrolle: Reservierung und Zuständige im Vorfilter");
        Assert.That(vorfilter, Does.Not.Contain("OFFSET").And.Not.Contain("UPDLOCK").And.Not.Contain("HOLDLOCK").And.Not.Contain("NOLOCK"), "lock-frei, Schlüsselfolge statt OFFSET");
    }

    [Test]
    public void Kein_Weg_der_Aufgaben_setzt_ein_LOCK_TIMEOUT_und_nur_die_zweite_Aufgabensperre_ist_NOWAIT()
    {
        foreach (var datei in Dateien().Append(Path.Combine(_quelle.Wurzel.FullName, "KanbanE.BL", "Aufgaben", "AufgabenRepository.cs")))
        {
            Assert.That(File.ReadAllText(datei), Does.Not.Contain("LOCK_TIMEOUT"), Path.GetFileName(datei));
        }

        var repository = File.ReadAllText(Path.Combine(_quelle.Wurzel.FullName, "KanbanE.BL", "Aufgaben", "AufgabenRepository.cs"));
        Assert.That(repository, Does.Contain("WITH (UPDLOCK, ROWLOCK, NOWAIT)"), "Positivkontrolle");
        var auswahl = File.ReadAllText(Path.Combine(Ordner(), "Zugauswahl.cs"));
        Assert.That(auswahl, Does.Contain("darfWarten: gesperrt == 0"), "nur die erste Sperre eines Zuges wartet");
    }

    [Test]
    public void Der_Interactor_sperrt_das_Board_vor_Sicht_und_Recht_und_vor_der_Auswahl()
    {
        var text = File.ReadAllText(Path.Combine(Ordner(), "AufgabeZiehen.cs"));
        var sperre = text.IndexOf("SperreBoardAsync(tx, slug", StringComparison.Ordinal);
        var sicht = text.IndexOf("FindeSichtbaresAsync(tx", StringComparison.Ordinal);
        var recht = text.IndexOf("RechteRepository.Darf(", StringComparison.Ordinal);
        var spalten = text.IndexOf("LiesSpaltenDesBoardsAsync(", StringComparison.Ordinal);
        var regeln = text.IndexOf("_regeln.PruefeAsync(", StringComparison.Ordinal);
        var auswahl = text.IndexOf("_auswahl.WaehleAsync(", StringComparison.Ordinal);

        Assert.That(new[] { sperre, sicht, recht, spalten, regeln, auswahl }, Is.Ordered.Ascending.And.All.GreaterThan(0));
        Assert.That(text, Does.Not.Contain("Bearbeitungsrecht.Gilt"), "das Recht gilt am Board des Slugs (Befund H4)");
    }

    private string Ordner() => Path.Combine(_quelle.Wurzel.FullName, "KanbanE.BL", "Aufgaben", "Ziehen");

    private IEnumerable<string> Dateien() => Directory.GetFiles(Ordner(), "*.cs");
}
