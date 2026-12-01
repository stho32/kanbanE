using System.Security.Cryptography.X509Certificates;
using System.Text;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Zertifikate;

internal sealed class Zertifikatserneuerung : IAsyncDisposable
{
    private readonly NurHttps _lauf;
    private readonly byte[][] _dateienVorher;

    private Zertifikatserneuerung(NurHttps lauf)
    {
        _lauf = lauf;
        _dateienVorher = LiesVierDateien();
    }

    public static async Task<Zertifikatserneuerung> MitBaldAblaufendemServerAsync()
    {
        var lauf = await NurHttps.GegebenErsterStartMitLeeremZertifikatsordnerUndAdresseAlleSchnittstellen();
        try
        {
            lauf.LegeBaldAblaufendesServerzertifikatBereit(vertauscheCaSchluessel: false);
            return new Zertifikatserneuerung(lauf);
        }
        catch
        {
            await lauf.DisposeAsync();
            throw;
        }
    }

    public static Zertifikatserneuerung MitVertauschtemCASchluessel()
    {
        return new Zertifikatserneuerung(NurHttps.GegebenVertauschterCASchluessel());
    }

    public async Task<Erneuerungsstart> StarteMitKopierterCAAsync()
    {
        var kopierteCa = Path.Combine(_lauf.Zertifikatsordner, "..", "client-ca.pem");
        File.WriteAllBytes(kopierteCa, _dateienVorher[0]);
        var vorStart = DateTimeOffset.UtcNow;
        var instanz = await _lauf.WennKanbanEStartet();
        var tls = await ApiTreiber.MitStammzertifikat(kopierteCa)
            .VersucheInstanzAsync($"https://{_lauf.DerTestrechner().Hostname}:{_lauf.Port}");
        var nachStart = DateTimeOffset.UtcNow;
        var dateienNachher = LiesVierDateien();
        var protokoll = instanz.Dateiprotokoll();
        var schluesselmarken = _lauf.SchluesselzeilenAus("ca.key").Concat(_lauf.SchluesselzeilenAus("server.key")).ToArray();
        Assert.That(schluesselmarken, Is.Not.Empty);
        var ausgabe = string.Join('\n', instanz.Konsolenausgabe().Concat(protokoll.Select(zeile => zeile.Roh)));
        var schluesselImProtokoll = ausgabe.Contains("PRIVATE KEY", StringComparison.Ordinal)
            || schluesselmarken.Any(marke => ausgabe.Contains(marke, StringComparison.Ordinal));
        return new Erneuerungsstart(tls.PruefungBestanden, Ablauf(_dateienVorher[2]), Ablauf(dateienNachher[2]),
            vorStart.AddYears(1).AddSeconds(-1), nachStart.AddYears(1),
            dateienNachher[0].SequenceEqual(_dateienVorher[0]) && dateienNachher[1].SequenceEqual(_dateienVorher[1]),
            !dateienNachher[3].SequenceEqual(_dateienVorher[3]),
            protokoll.Where(zeile => zeile.Ereignis == "zertifikate.erneuert").ToArray(), schluesselImProtokoll);
    }

    public Task<Startabbruch> StarteBisZurVerweigerungAsync() => _lauf.WennKanbanEStartetUndAbbricht();

    public bool VierDateienByteGleich()
    {
        var nachher = LiesVierDateien();
        return nachher.Zip(_dateienVorher).All(paar => paar.First.SequenceEqual(paar.Second));
    }

    public ValueTask DisposeAsync() => _lauf.DisposeAsync();

    private byte[][] LiesVierDateien() =>
        [_lauf.LiesZertifikatsdatei("ca.pem"), _lauf.LiesZertifikatsdatei("ca.key"),
         _lauf.LiesZertifikatsdatei("server.pem"), _lauf.LiesZertifikatsdatei("server.key")];

    private static DateTimeOffset Ablauf(byte[] zertifikatPem)
    {
        using var zertifikat = X509Certificate2.CreateFromPem(Encoding.ASCII.GetString(zertifikatPem));
        return zertifikat.NotAfter.ToUniversalTime();
    }
}

internal sealed record Erneuerungsstart(bool TlsBestanden, DateTimeOffset AlterAblauf, DateTimeOffset NeuerAblauf,
    DateTimeOffset FruehesterErwarteterAblauf, DateTimeOffset SpaetesterErwarteterAblauf, bool CaUnveraendert,
    bool ServerschluesselGewechselt, IReadOnlyList<Protokollzeile> Erneuerungszeilen, bool EnthaeltSchluesselmaterial);
