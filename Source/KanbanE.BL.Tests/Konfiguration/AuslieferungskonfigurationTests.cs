using System.Runtime.CompilerServices;
using System.Text.Json;
using KanbanE.BL.Konfiguration;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace KanbanE.BL.Tests.Konfiguration;

[TestFixture]
public class AuslieferungskonfigurationTests
{
    [Test]
    public void Wenn_die_Beispielkonfiguration_gelesen_wird_dann_sind_alle_Schluessel_und_nur_ein_Passwortplatzhalter_vorhanden()
    {
        var ordner = Auslieferungsordner();
        var datei = Path.Combine(ordner, "kanbanE.beispiel.json");
        using var dokument = JsonDocument.Parse(File.ReadAllText(datei));
        var eintraege = dokument.RootElement.EnumerateObject().Select(eintrag => KeyValuePair.Create(eintrag.Name, (string?)eintrag.Value.ToString()));
        var quelle = new ConfigurationBuilder().AddInMemoryCollection(eintraege).Build();

        var konfiguration = new KonfigurationLeser().Lies(quelle, datei);

        var schluessel = quelle.GetChildren().Select(eintrag => eintrag.Key);
        Assert.That(schluessel, Is.EquivalentTo(new[] { "datenbank", "adresse", "port", "log-ordner", "log-stufe" }));
        var datenbank = new SqlConnectionStringBuilder(konfiguration.Datenbank);
        Assert.That(datenbank.Password, Is.EqualTo("<passwort>"));
    }

    [Test]
    public void Wenn_die_Anleitung_gelesen_wird_dann_nennt_sie_Start_und_Voraussetzungen()
    {
        var datei = Path.Combine(Auslieferungsordner(), "LIESMICH.md");

        var anleitung = File.ReadAllText(datei);

        Assert.That(anleitung, Does.Contain("libicu").And.Contain("OpenSSL").And.Contain("SQL Server")
            .And.Contain("kein Dienst").And.Contain("von Hand").And.Contain("Stammzertifikat")
            .And.Contain("SmartScreen").And.Contain("DOTNET_BUNDLE_EXTRACT_BASE_DIR"));
    }

    [Test]
    public void Wenn_die_Anleitung_gelesen_wird_dann_sind_Plattform_und_SmartScreen_richtig_geschrieben()
    {
        var anleitung = File.ReadAllText(Path.Combine(Auslieferungsordner(), "LIESMICH.md"));

        Assert.That(anleitung, Does.Contain("für genau eine Plattform").And.Contain("Windows-SmartScreen"));
        Assert.That(anleitung, Does.Not.Contain("Windows SmartScreen"));
    }

    private static string Auslieferungsordner([CallerFilePath] string quelldatei = "")
    {
        var ausgang = Path.GetDirectoryName(quelldatei)!;
        return Path.GetFullPath(Path.Combine(ausgang, "../../../Auslieferung"));
    }
}
