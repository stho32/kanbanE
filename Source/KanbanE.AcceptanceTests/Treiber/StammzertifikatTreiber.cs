using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class StammzertifikatTreiber(Testkonfiguration konfiguration)
{
    private const string Schalter = "--stammzertifikat";
    internal const string Abrufpfad = "/api/zertifikat";
    private const string AbrufAbgewiesen = "zertifikat.nicht-verfuegbar";

    private string Ziel => Path.Combine(konfiguration.Ordner, "kanbanE-ca.pem");

    public async Task<byte[]> HoleDateiDesBefehlsAsync()
    {
        await using var befehl = StarteBefehl();
        var exitCode = await befehl.WarteAufEndeAsync();
        Assert.That(exitCode, Is.Zero, string.Join(" | ", befehl.Fehlerausgabe()));
        return await File.ReadAllBytesAsync(Ziel);
    }

    public async Task PruefeAnonymenAbrufAsync(Testinstanz instanz, byte[] erwartet, bool mitAnderemDateinamen = false)
    {
        var pfad = Abrufpfad;
        if (mitAnderemDateinamen)
        {
            var andereDatei = Path.Combine(konfiguration.Zertifikatsordner, "server.pem");
            Assert.That(File.ReadAllBytes(andereDatei), Is.Not.EqualTo(erwartet));
            pfad += "?pfad=" + Uri.EscapeDataString(andereDatei);
        }

        var antwort = await instanz.SendeAsync(new Apianfrage(HttpMethod.Get, pfad, KoerperbytesLesen: true));

        Assert.That(antwort.Status, Is.EqualTo(200));
        Assert.That(antwort.Kopfzeilen, Is.SupersetOf(new[]
        {
            "content-type: application/x-pem-file",
            "content-disposition: attachment; filename=\"kanbanE-ca.pem\"",
            "cache-control: no-store",
            "x-content-type-options: nosniff"
        }));
        Assert.That(antwort.Inhalt.Contains("PRIVATE KEY", StringComparison.Ordinal), Is.False, "PRIVATE KEY darf nicht ausgeliefert werden.");
        Assert.That(antwort.Inhalt.Split("-----BEGIN CERTIFICATE-----", StringSplitOptions.None), Has.Length.EqualTo(2));
        Assert.That(antwort.Koerperbytes.Span.SequenceEqual(erwartet), Is.True, "Die Antwort ist nicht byte-gleich der CLI-Datei.");
    }

    public async Task PruefeProtokolliertenErfolgAsync(Testinstanz instanz, byte[] erwartet, bool debug)
    {
        await instanz.BeendeGeordnetAsync();
        var zeilen = instanz.Dateiprotokoll().Where(zeile => zeile.Ereignis == "zertifikat.heruntergeladen").ToArray();
        if (!debug)
        {
            Assert.That(zeilen, Is.Empty);
            return;
        }

        Assert.That(zeilen, Has.Length.EqualTo(1));
        using var zertifikat = X509Certificate2.CreateFromPem(System.Text.Encoding.ASCII.GetString(erwartet));
        var fingerabdruck = BitConverter.ToString(SHA256.HashData(zertifikat.RawData)).Replace('-', ':');
        Assert.That(zeilen[0].Stufe, Is.EqualTo("Debug"));
        Assert.That(zeilen[0].Text("fingerabdruck"), Is.EqualTo(fingerabdruck));
        PruefeKeineInterna(zeilen[0].Roh);
    }

    public async Task PruefeAblehnungAsync(Testinstanz instanz)
    {
        var antwort = await ApiTreiber.MitStammzertifikat(Ziel).RufeAsync(instanz.Adresse, Abrufpfad);

        Assert.That(antwort.Status, Is.EqualTo(404));
        PruefeKeineInterna(antwort.Inhalt);
        using var fehler = System.Text.Json.JsonDocument.Parse(antwort.Inhalt);
        var feld = fehler.RootElement.EnumerateObject().Single();
        Assert.That((feld.Name, feld.Value.GetString()), Is.EqualTo(("fehler", AbrufAbgewiesen)));

        await instanz.BeendeGeordnetAsync();
        var protokoll = instanz.Dateiprotokoll();
        var warnung = protokoll.Single(zeile => zeile.Ereignis == AbrufAbgewiesen);
        Assert.That(warnung.Stufe, Is.EqualTo("Warning"));
        PruefeKeineInterna(warnung.Roh);
        var abweisung = protokoll.Single(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Text("pfad") == Abrufpfad);
        Assert.That(abweisung.Text("grund"), Is.EqualTo(AbrufAbgewiesen));
        PruefeKeineInterna(abweisung.Roh);
    }

    public async Task PruefeNurLesemethodeAsync(Testinstanz instanz)
    {
        foreach (var methode in new[] { HttpMethod.Post, HttpMethod.Put, HttpMethod.Delete })
        {
            var antwort = await instanz.SendeAsync(new Apianfrage(methode, Abrufpfad));
            Assert.That(antwort.Status, Is.Not.EqualTo(200), methode.Method);
        }
    }

    public async Task PruefeAnonymeBeschreibungAsync(Testinstanz instanz)
    {
        var antwort = await instanz.RufeAsync("/api/endpunkte");
        Assert.That(antwort.Status, Is.EqualTo(200));
        using var liste = System.Text.Json.JsonDocument.Parse(antwort.Inhalt);
        var download = liste.RootElement.GetProperty("endpunkte").EnumerateArray()
            .Single(eintrag => eintrag.GetProperty("pfad").GetString() == Abrufpfad);
        Assert.That(download.GetProperty("methode").GetString(), Is.EqualTo("GET"));
        Assert.That(download.GetProperty("anonym").GetString(), Is.EqualTo("immer"));
    }

    public async Task WarteAufProtokollierteAbweisungAsync(Testinstanz instanz)
    {
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var takt = new PeriodicTimer(TimeSpan.FromMilliseconds(50));
        try
        {
            while (await takt.WaitForNextTickAsync(frist.Token))
            {
                var abrufe = instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "anfrage.abgewiesen"
                    && zeile.Text("pfad") == Abrufpfad).ToArray();
                if (abrufe.Length > 0)
                {
                    Assert.That(abrufe.Select(zeile => (zeile.Zahl("status"), zeile.Text("grund"))),
                        Is.EqualTo(new[] { ((int?)404, AbrufAbgewiesen) }));
                    return;
                }
            }
        }
        catch (OperationCanceledException) when (frist.IsCancellationRequested)
        {
            Assert.Fail("Im Protokoll fehlt der abgewiesene Abruf des Browsers.");
        }
    }

    private void PruefeKeineInterna(string text)
    {
        Assert.That(text, Does.Not.Contain(konfiguration.Zertifikatsordner)
            .And.Not.Contain("ca.pem").And.Not.Contain("BEGIN CERTIFICATE").And.Not.Contain("PRIVATE KEY"));
    }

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
            var rechte = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead;
            Assert.That(File.GetUnixFileMode(Ziel), Is.EqualTo(rechte));
        }
        PruefeKeineZertifikatsdaten(befehl);
    }

    public async Task PruefeVertrauenAsync(string adresse)
    {
        var client = ApiTreiber.MitStammzertifikat(Ziel);
        var antwort = await client.RufeAsync(adresse, "/api/instanz");
        Assert.That(antwort.Status, Is.EqualTo((int)HttpStatusCode.OK));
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

    public async Task PruefeUngueltigenBefehlAsync(bool doppelt)
    {
        string[] argumente = [Schalter];
        if (doppelt)
        {
            argumente = [Schalter, Ziel, Schalter, "zweites-ziel.pem"];
        }
        var dateienVorher = Directory.GetFileSystemEntries(konfiguration.Ordner, "*", SearchOption.AllDirectories);
        await using var befehl = Programmprozess.Starte(konfiguration, null, argumente);
        var exitCode = await befehl.WarteAufEndeAsync();

        Assert.That(exitCode, Is.EqualTo(2));
        Assert.That(befehl.Fehlerausgabe(), Has.Count.EqualTo(1));
        Assert.That(befehl.Fehlerausgabe()[0], Does.StartWith("kanbanE: Start verweigert (2):").And.Contain(Schalter));
        Assert.That(Directory.GetFileSystemEntries(konfiguration.Ordner, "*", SearchOption.AllDirectories), Is.EquivalentTo(dateienVorher));
        PruefeKeineZertifikatsdaten(befehl, schluesselErwartet: true);
    }

    private Programmprozess StarteBefehl() => Programmprozess.Starte(konfiguration, null, [Schalter, Ziel]);

    private void PruefeKeineZertifikatsdaten(Programmprozess befehl, bool schluesselErwartet = false)
    {
        var text = string.Join('\n', befehl.Ausgabe().Concat(befehl.Fehlerausgabe()));
        Assert.That(text, Does.Not.Contain("BEGIN").And.Not.Contain("migration.eingespielt").And.Not.Contain("start.bereit"));
        var caSchluessel = Path.Combine(konfiguration.Zertifikatsordner, "ca.key");
        var schluesselBesteht = File.Exists(caSchluessel);
        if (schluesselErwartet)
        {
            Assert.That(schluesselBesteht, Is.True);
        }
        if (schluesselBesteht)
        {
            var schluesselzeilen = File.ReadAllLines(caSchluessel);
            Assert.That(schluesselzeilen.Length, Is.GreaterThan(2));
            Assert.That(schluesselzeilen[0], Does.Contain("BEGIN PRIVATE KEY"));
            foreach (var zeile in schluesselzeilen.Where(zeile => zeile.Length > 0))
            {
                Assert.That(text.Contains(zeile, StringComparison.Ordinal), Is.False, "Eine Schlüsselzeile wurde ausgegeben.");
            }
        }
    }
}
