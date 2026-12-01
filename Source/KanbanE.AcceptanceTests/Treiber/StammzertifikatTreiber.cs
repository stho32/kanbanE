using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using KanbanE.AcceptanceTests.Testumgebung;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class StammzertifikatTreiber(Testkonfiguration konfiguration)
{
    private string Ziel => Path.Combine(konfiguration.Ordner, "kanbanE-ca.pem");

    public async Task PruefeAusgabeAsync()
    {
        await using var befehl = StarteBefehl();
        var exitCode = await befehl.WarteAufEndeAsync();
        Assert.That(exitCode, Is.Zero, string.Join(" | ", befehl.Fehlerausgabe()));

        Assert.That(File.ReadAllBytes(Ziel), Is.EqualTo(File.ReadAllBytes(konfiguration.Stammzertifikat)));
        var pem = File.ReadAllText(Ziel);
        Assert.That(pem, Does.Not.Contain("PRIVATE KEY"));
        using var zertifikat = X509Certificate2.CreateFromPem(pem);
        var fingerabdruck = BitConverter.ToString(SHA256.HashData(zertifikat.RawData)).Replace('-', ':');
        var ablauf = zertifikat.NotAfter.ToUniversalTime();
        Assert.That(befehl.Ausgabe(), Is.EqualTo(new[]
        {
            FormattableString.Invariant($"Stammzertifikat: {Ziel} · SHA-256: {fingerabdruck} · Ablauf: {ablauf:yyyy-MM-ddTHH:mm:ssZ}")
        }));
        Assert.That(befehl.Fehlerausgabe(), Is.Empty);
        if (OperatingSystem.IsLinux())
        {
            Assert.That((int)File.GetUnixFileMode(Ziel), Is.EqualTo(420)); // 0644
        }
        PruefeKeineZertifikatsdaten(befehl);
    }

    public async Task PruefeVertrauenAsync(string adresse)
    {
        var client = ApiTreiber.MitStammzertifikat(Ziel);
        var antwort = await client.RufeAsync(adresse, "/api/instanz");
        Assert.That(antwort.Status, Is.EqualTo(200));
    }

    public async Task PruefeFehlendenBestandAsync()
    {
        await using var befehl = StarteBefehl();
        var exitCode = await befehl.WarteAufEndeAsync();
        Assert.That(exitCode, Is.EqualTo(2));
        Assert.That(befehl.Fehlerausgabe(), Has.Count.EqualTo(1));
        Assert.That(befehl.Fehlerausgabe()[0], Does.StartWith("kanbanE: Start verweigert (2):")
            .And.Contain(konfiguration.Zertifikatsordner).And.Contain("Instanz zuerst einmal starten"));
        Assert.That(File.Exists(Ziel), Is.False);
        Assert.That(Directory.EnumerateFileSystemEntries(konfiguration.Zertifikatsordner), Is.Empty);
        PruefeKeineZertifikatsdaten(befehl);
    }

    private Programmprozess StarteBefehl() => Programmprozess.Starte(konfiguration, null, ["--stammzertifikat", Ziel]);

    private void PruefeKeineZertifikatsdaten(Programmprozess befehl)
    {
        var text = string.Join('\n', befehl.Ausgabe().Concat(befehl.Fehlerausgabe()));
        Assert.That(text, Does.Not.Contain("BEGIN").And.Not.Contain("migration.eingespielt").And.Not.Contain("start.bereit"));
        var caSchluessel = Path.Combine(konfiguration.Zertifikatsordner, "ca.key");
        var schluesselBesteht = File.Exists(caSchluessel);
        if (schluesselBesteht)
        {
            var zeile = File.ReadLines(caSchluessel).ElementAt(1);
            Assert.That(zeile, Is.Not.Empty);
            Assert.That(text.Contains(zeile, StringComparison.Ordinal), Is.False, "Eine Schlüsselzeile wurde ausgegeben.");
        }
    }
}
