using KanbanE.BL.Konfiguration;
using KanbanE.BL.Protokoll;

namespace KanbanE.BL.IntegrationTests.Protokoll;

[TestFixture]
[NonParallelizable]
public sealed class ProtokollrotationTests
{
    private const UnixFileMode BesitzerUndGruppe =
        UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
        UnixFileMode.GroupRead | UnixFileMode.GroupExecute;
    private const UnixFileMode VorhandeneOrdnerrechte =
        BesitzerUndGruppe | UnixFileMode.GroupWrite | UnixFileMode.OtherRead | UnixFileMode.OtherExecute;

    [Platform("Linux")]
    [TestCase(false, BesitzerUndGruppe)]
    [TestCase(true, VorhandeneOrdnerrechte)]
    public void Wenn_das_Protokoll_startet_dann_wird_nur_ein_neuer_Ordner_auf_750_begrenzt(
        bool ordnerBesteht, UnixFileMode erwarteteRechte)
    {
        var wurzel = Directory.CreateTempSubdirectory("kanbanE-Rotationsrechte-");
        try
        {
            var ordner = Path.Combine(wurzel.FullName, "log");
            if (ordnerBesteht)
            {
                Directory.CreateDirectory(ordner);
                File.SetUnixFileMode(ordner, VorhandeneOrdnerrechte);
            }

            var einstellungen = new Protokolleinstellungen(ordner, Protokollstufe.Information);
            using var logger = Protokollaufbau.Baue(einstellungen);
            logger.Information("rotation.rechte");

            Assert.That(File.GetUnixFileMode(ordner), Is.EqualTo(erwarteteRechte));
            Assert.That(Directory.GetFiles(ordner), Has.Length.EqualTo(1));
        }
        finally
        {
            wurzel.Delete(recursive: true);
        }
    }

    [TestCase(0)]
    [TestCase(1)]
    public void Wenn_der_Tag_wechselt_dann_beginnt_eine_neue_Datei_und_die_30_Tage_alte_verschwindet(int sekundenNachMitternacht)
    {
        var ersterTag = new DateTime(2026, 12, 1, 23, 59, 0);
        var zweiterTag = ersterTag.Date.AddDays(1).AddSeconds(sekundenNachMitternacht);
        using var uhr = Senkenuhr.Stelle(ersterTag);
        using var protokoll = new Rotationsprotokoll();
        const string heuteNochJung = "kanbanE-20261102.json";
        const string fremd = "fremd.json";
        protokoll.LegeDateienAn(heuteNochJung, "kanbanE-20261031.json", fremd);
        using var logger = protokoll.OeffneLogger();

        logger.Information("rotation.probe {Nummer}", 1);

        Assert.That(protokoll.Dateinamen(), Is.EquivalentTo(new[] { heuteNochJung, fremd, "kanbanE-20261201.json" }));

        uhr.SetzeZeitpunkt(zweiterTag);
        logger.Information("rotation.probe {Nummer}", 2);

        Assert.That(protokoll.Dateinamen(), Is.EquivalentTo(new[] { fremd, "kanbanE-20261201.json", "kanbanE-20261202.json" }));
        Assert.That(protokoll.LiesEintrag("kanbanE-20261201.json"), Is.EqualTo(1));
        Assert.That(protokoll.LiesEintrag("kanbanE-20261202.json"), Is.EqualTo(2));
    }

    [Test]
    public void Wenn_87_junge_Dateien_vorliegen_dann_bleiben_sie_alle()
    {
        var heute = new DateTime(2026, 12, 1);
        using var uhr = Senkenuhr.Stelle(heute.AddDays(1).AddTicks(-1));
        using var protokoll = new Rotationsprotokoll();
        var jungeDateien = new List<string>();
        for (var alterInTagen = 1; alterInTagen <= 29; alterInTagen++)
        {
            var tag = heute.AddDays(-alterInTagen);
            jungeDateien.AddRange(protokoll.LegeDateienAn(
                Tagesdatei(tag), Tagesdatei(tag, "_001"), Tagesdatei(tag, "_002")));
        }

        protokoll.SchreibeEineZeile();

        Assert.That(protokoll.Dateinamen(), Is.EquivalentTo(jungeDateien.Append(Tagesdatei(heute))));
    }

    [Test]
    public void Wenn_eine_Datei_geoeffnet_wird_dann_zaehlt_nur_das_Namensdatum_eigener_Dateien()
    {
        var heute = new DateTime(2026, 12, 1, 12, 0, 0);
        using var uhr = Senkenuhr.Stelle(heute);
        using var protokoll = new Rotationsprotokoll();
        var abgelaufen = heute.AddDays(-30);
        protokoll.LegeDateienAn(Tagesdatei(heute.AddDays(-31)), Tagesdatei(abgelaufen), Tagesdatei(abgelaufen, "_001"));
        var verbleibend = protokoll.LegeDateienAn(Tagesdatei(heute.AddDays(-29)), Tagesdatei(heute.AddDays(-5)),
            "fremd.json", "kanbanE-x.json", "kanbanE-20200101.json.bak", "andere-20200101.json");

        protokoll.SchreibeEineZeile();

        Assert.That(protokoll.Dateinamen(), Is.EquivalentTo(verbleibend.Append(Tagesdatei(heute))));
    }

    [TestCase(50_000_000L, "_001", 0L)]
    [TestCase(49_999_000L, "", 49_999_000L)]
    public void Wenn_die_Tagesdatei_die_50_MB_Grenze_erreicht_dann_wechselt_die_naechste_Zeile(
        long dateilaengeInByte, string erwarteterTeil, long startpositionInByte)
    {
        var heute = new DateTime(2026, 12, 1, 12, 0, 0);
        using var uhr = Senkenuhr.Stelle(heute);
        using var protokoll = new Rotationsprotokoll();
        var tagesdatei = Tagesdatei(heute);
        protokoll.BelegeDateiVor(tagesdatei, dateilaengeInByte);

        protokoll.SchreibeEineZeile();

        var zieldatei = Tagesdatei(heute, erwarteterTeil);
        var dateien = new[] { tagesdatei, zieldatei }.Distinct();
        Assert.That(protokoll.Dateinamen(), Is.EquivalentTo(dateien));
        Assert.That(protokoll.LiesEintrag(zieldatei, startpositionInByte), Is.EqualTo(1));
        var hatDateiGewechselt = zieldatei != tagesdatei;
        if (hatDateiGewechselt)
        {
            Assert.That(protokoll.Dateilaenge(tagesdatei), Is.EqualTo(dateilaengeInByte));
        }
    }

    [Test]
    public void Wenn_mehrere_Dateien_voll_werden_dann_bleiben_alle_JSON_Zeilen_in_Schreibreihenfolge()
    {
        var heute = new DateTime(2026, 12, 1, 12, 0, 0);
        using var uhr = Senkenuhr.Stelle(heute);
        using var protokoll = new Rotationsprotokoll();
        var eintraege = Enumerable.Range(1, 40).ToArray();

        protokoll.Schreibe(eintraege);

        var dateien = protokoll.Dateinamen().Order(StringComparer.Ordinal).ToArray();
        Assert.That(dateien, Has.Length.GreaterThanOrEqualTo(3));
        Assert.That(dateien.Take(3), Is.EqualTo(new[] { Tagesdatei(heute), Tagesdatei(heute, "_001"), Tagesdatei(heute, "_002") }));
        Assert.That(dateien.SelectMany(protokoll.LiesEintraege), Is.EqualTo(eintraege));
    }

    [Test]
    public void Wenn_am_selben_Tag_ein_neuer_Teil_beginnt_dann_raeumt_die_Senke_erneut_auf()
    {
        using var uhr = Senkenuhr.Stelle(new DateTime(2026, 12, 1, 12, 0, 0));
        using var protokoll = new Rotationsprotokoll();
        using var logger = protokoll.OeffneLoggerMitDateigrenze(1);
        logger.Information("rotation.probe {Nummer}", 1);
        var altDatei = "kanbanE-20261101_001.json";
        protokoll.LegeDateienAn(altDatei);
        Assert.That(protokoll.Dateinamen(), Is.EquivalentTo(new[] { altDatei, "kanbanE-20261201.json" }));

        logger.Information("rotation.probe {Nummer}", 2);

        Assert.That(protokoll.Dateinamen(), Is.EquivalentTo(new[] { "kanbanE-20261201.json", "kanbanE-20261201_001.json" }));
        Assert.That(protokoll.LiesEintrag("kanbanE-20261201_001.json"), Is.EqualTo(2));
    }

    private static string Tagesdatei(DateTime tag, string teil = "")
    {
        return FormattableString.Invariant($"kanbanE-{tag:yyyyMMdd}{teil}.json");
    }
}
