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
        var erneuerungszeile = EinzigeProtokollzeile(protokoll, "zertifikate.erneuert");
        var bereitzeile = EinzigeProtokollzeile(protokoll, "zertifikate.bereit");
        var schluesselImProtokoll = EnthaeltSchluesselmaterial(instanz);
        return new Erneuerungsstart(tls.PruefungBestanden, Ablauf(_dateienVorher[2]), Ablauf(dateienNachher[2]),
            Ablauf(_dateienVorher[0]), SanAnzahl(dateienNachher[2]),
            vorStart.AddYears(1).AddSeconds(-1), nachStart.AddYears(1),
            dateienNachher[0].SequenceEqual(_dateienVorher[0]) && dateienNachher[1].SequenceEqual(_dateienVorher[1]),
            !dateienNachher[3].SequenceEqual(_dateienVorher[3]),
            erneuerungszeile, bereitzeile, schluesselImProtokoll);
    }

    public Task<Startabbruch> StarteBisZurVerweigerungAsync() => _lauf.WennKanbanEStartetUndAbbricht();

    public bool VierDateienByteGleich()
    {
        var nachher = LiesVierDateien();
        return nachher.Zip(_dateienVorher).All(paar => paar.First.SequenceEqual(paar.Second));
    }

    public ValueTask DisposeAsync() => _lauf.DisposeAsync();

    private static Protokollzeile EinzigeProtokollzeile(IReadOnlyList<Protokollzeile> protokoll, string ereignis)
    {
        var zeilen = protokoll.Where(zeile => zeile.Ereignis == ereignis).ToArray();
        Assert.That(zeilen, Has.Length.EqualTo(1), ereignis);
        return zeilen[0];
    }

    private bool EnthaeltSchluesselmaterial(Testinstanz instanz)
    {
        var caMarken = _lauf.SchluesselzeilenAus("ca.key");
        var serverMarken = _lauf.SchluesselzeilenAus("server.key");
        Assert.That(caMarken, Is.Not.Empty);
        Assert.That(serverMarken, Is.Not.Empty);
        var ausgabe = string.Join('\n', instanz.Konsolenausgabe().Concat(instanz.RoheDateizeilen()));
        var marken = caMarken.Concat(serverMarken).Append("PRIVATE KEY");
        return marken.Any(MarkeStehtInAusgabe);

        bool MarkeStehtInAusgabe(string marke) => ausgabe.Contains(marke, StringComparison.Ordinal);
    }

    private byte[][] LiesVierDateien() =>
        [_lauf.LiesZertifikatsdatei("ca.pem"), _lauf.LiesZertifikatsdatei("ca.key"),
         _lauf.LiesZertifikatsdatei("server.pem"), _lauf.LiesZertifikatsdatei("server.key")];

    private static DateTimeOffset Ablauf(byte[] zertifikatPem)
    {
        using var zertifikat = X509Certificate2.CreateFromPem(Encoding.ASCII.GetString(zertifikatPem));
        return zertifikat.NotAfter.ToUniversalTime();
    }

    private static int SanAnzahl(byte[] zertifikatPem)
    {
        using var zertifikat = X509Certificate2.CreateFromPem(Encoding.ASCII.GetString(zertifikatPem));
        var san = zertifikat.Extensions.OfType<X509SubjectAlternativeNameExtension>().Single();
        return san.EnumerateDnsNames().Count() + san.EnumerateIPAddresses().Count();
    }
}

internal sealed record Erneuerungsstart(bool TlsBestanden, DateTimeOffset AlterAblauf, DateTimeOffset NeuerAblauf,
    DateTimeOffset CaAblauf, int SanAnzahl,
    DateTimeOffset FruehesterErwarteterAblauf, DateTimeOffset SpaetesterErwarteterAblauf, bool CaUnveraendert,
    bool ServerschluesselGewechselt, Protokollzeile Erneuerungszeile, Protokollzeile Bereitzeile, bool EnthaeltSchluesselmaterial);
