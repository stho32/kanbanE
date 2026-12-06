using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

namespace KanbanE.AcceptanceTests.Testumgebung;

[NonParallelizable] // Die festen Ports 25000/25001 und die 1000 gehaltenen Ports kommen aus dem Pool aller parallelen Tests.
public sealed class FreierPortTests
{
    private static (int, int) KurzlebigePorts => (32768, 60999);

    [Test]
    public void Wenn_ein_Test_einen_Port_anfordert_dann_liegt_er_im_eigenen_Bereich()
    {
        using var port = FreierPort.Ermittle();

        Assert.That(port.Nummer, Is.InRange(20000, 29999));
    }

    [Test]
    public void Wenn_16_Threads_1000_Ports_halten_dann_ist_jeder_Port_eindeutig()
    {
        var reservierungen = new FreierPort.Portreservierung?[1000];
        var optionen = new ParallelOptions { MaxDegreeOfParallelism = 16 };
        var kandidaten = Enumerable.Range(20000, 10000).ToArray();
        try
        {
            Parallel.For(0, reservierungen.Length, optionen, index =>
                reservierungen[index] = FreierPort.Reserviere(KurzlebigePorts, kandidaten));
            var nummern = reservierungen.Select(port => port!.Nummer).ToArray();

            Assert.That(nummern.Distinct(), Has.Exactly(1000).Items);
            Assert.That(nummern, Is.All.InRange(20000, 29999));
        }
        finally
        {
            foreach (var reservierung in reservierungen)
            {
                reservierung?.Dispose();
            }
        }
    }

    [Test]
    public void Wenn_ein_fremder_Listener_den_ersten_Port_belegt_dann_wird_der_zweite_vergeben()
    {
        using var horcher = new TcpListener(IPAddress.Loopback, 25000);
        horcher.Start();

        using var port = FreierPort.Reserviere(KurzlebigePorts, [25000, 25001]);

        Assert.That(port.Nummer, Is.EqualTo(25001));
    }

    [Test]
    public async Task Wenn_ein_zweiter_Prozess_den_ersten_Port_reserviert_dann_wird_bis_zu_seinem_Ende_der_zweite_Port_vergeben()
    {
        // Eigenes Sperrverzeichnis: parallele Läufe halten im gemeinsamen Verzeichnis beliebige Ports und stören die Vergabe hier nicht.
        // Die beiden Ports kommen aus dem gemeinsamen Pool und bleiben dort für die Testdauer reserviert.
        using var ersterPort = FreierPort.Ermittle();
        using var zweiterPort = FreierPort.Ermittle();
        var erster = ersterPort.Nummer;
        var zweiter = zweiterPort.Nummer;
        var ordner = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"kanbanE-testports-{Guid.NewGuid():N}"));
        var sperrdatei = Path.Combine(ordner.FullName, $"{erster}.lock");
        using var halter = HalteSperreInZweitemProzess(sperrdatei);
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        try
        {
            var meldung = await halter.StandardOutput.ReadLineAsync(frist.Token);
            Assert.That(meldung, Is.EqualTo("gesperrt"), "Der zweite Prozess hält die Sperre vor der Vergabe");

            using var waehrenddessen = FreierPort.Reserviere(KurzlebigePorts, [erster, zweiter], ordner.FullName);
            Assert.That(waehrenddessen.Nummer, Is.EqualTo(zweiter));
        }
        finally
        {
            halter.StandardInput.Close();
            await halter.WaitForExitAsync(frist.Token);
        }

        try
        {
            Assert.That(halter.ExitCode, Is.Zero);
            using var nachProzessende = FreierPort.Reserviere(KurzlebigePorts, [erster], ordner.FullName);
            Assert.That(nachProzessende.Nummer, Is.EqualTo(erster));
        }
        finally
        {
            ordner.Delete(recursive: true);
        }
    }

    private static Process HalteSperreInZweitemProzess(string sperrdatei)
    {
        var start = new ProcessStartInfo("flock") { RedirectStandardOutput = true, RedirectStandardInput = true, UseShellExecute = false };
        foreach (var argument in new[] { "--nonblock", "--no-fork", sperrdatei, "sh", "-c", "printf 'gesperrt\\n'; read -r ende || true" })
        {
            start.ArgumentList.Add(argument);
        }

        var prozess = Process.Start(start);
        if (prozess is null)
        {
            throw new InvalidOperationException("Der Sperrprozess ließ sich nicht starten.");
        }

        return prozess;
    }

    [Test]
    public void Wenn_eine_Reservierung_endet_dann_wird_der_Port_wieder_vergeben()
    {
        using var erster = FreierPort.Reserviere(KurzlebigePorts, [25000, 25001]);
        using (var zweiter = FreierPort.Reserviere(KurzlebigePorts, [25000, 25001]))
        {
            Assert.That(zweiter.Nummer, Is.Not.EqualTo(erster.Nummer));
        }

        erster.Dispose();
        using var wiedervergeben = FreierPort.Reserviere(KurzlebigePorts, [erster.Nummer]);

        Assert.That(wiedervergeben.Nummer, Is.EqualTo(erster.Nummer));
    }

    [TestCase(46767, 46780)]
    [TestCase(46780, 46767)]
    public void Wenn_Board_und_Demo_Port_unter_den_Kandidaten_sind_dann_bindet_nur_der_freie_Testport(int erster, int zweiter)
    {
        var versuche = new List<int>();

        using var port = FreierPort.Reserviere(KurzlebigePorts, [erster, zweiter, 25002], sperrordner: null, kannBinden: kandidat =>
        {
            versuche.Add(kandidat);
            return true;
        });

        Assert.That(port.Nummer, Is.EqualTo(25002));
        Assert.That(versuche, Is.EqualTo(new[] { 25002 }), "Bindeversuche");
    }

    [Test]
    public void Wenn_ein_Kandidat_weder_gesperrt_noch_im_Testbereich_liegt_dann_wird_er_abgewiesen()
    {
        var versuche = new List<int>();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            FreierPort.Reserviere(KurzlebigePorts, [46790], sperrordner: null, kannBinden: kandidat =>
            {
                versuche.Add(kandidat);
                return true;
            }));

        Assert.That(versuche, Is.Empty, "Bindeversuche");
    }

    [Test]
    public void Wenn_ein_Testport_gebunden_wird_dann_kommt_er_aus_dem_Testbereich_und_bleibt_gesperrt()
    {
        using var belegung = Testport.Binde();

        Assert.That(belegung.Nummer, Is.InRange(20000, 29999));
        Assert.Throws<InvalidOperationException>(() => FreierPort.Reserviere(KurzlebigePorts, [belegung.Nummer]));
    }

    [Test]
    public void Wenn_der_kurzlebige_Bereich_ueberlappt_dann_nennt_die_Absage_beide_Bereiche()
    {
        var fehler = Assert.Throws<InvalidOperationException>(() =>
            FreierPort.Reserviere((10000, 60999), [25000]));

        Assert.That(fehler!.Message, Does.Contain("20000–29999").And.Contain("10000–60999"));
    }

    [Test]
    public async Task Wenn_die_Testkonfiguration_entsorgt_wird_dann_gibt_sie_ihren_Port_frei()
    {
        var konfiguration = Testkonfiguration.SchreibeMitFreiemPort("Test", "127.0.0.1", out var port);
        await using (konfiguration)
        {
            Assert.Throws<InvalidOperationException>(() => FreierPort.Reserviere(KurzlebigePorts, [port]));
        }

        using var wiedervergeben = FreierPort.Reserviere(KurzlebigePorts, [port]);
        Assert.That(wiedervergeben.Nummer, Is.EqualTo(port));
    }
}
