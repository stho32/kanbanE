namespace KanbanE.BL.IntegrationTests.Protokoll;

[TestFixture]
[NonParallelizable]
public sealed class ProtokollrotationTests
{
    [Test]
    public void Wenn_87_junge_Dateien_vorliegen_dann_bleiben_sie_alle()
    {
        using var protokoll = new Rotationsprotokoll();
        var heute = DateTime.Today;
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
        using var protokoll = new Rotationsprotokoll();
        var heute = DateTime.Today;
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
        using var protokoll = new Rotationsprotokoll();
        var heute = DateTime.Today;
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
        using var protokoll = new Rotationsprotokoll();
        var heute = DateTime.Today;
        var eintraege = Enumerable.Range(1, 40).ToArray();

        protokoll.Schreibe(eintraege);

        var dateien = protokoll.Dateinamen().Order(StringComparer.Ordinal).ToArray();
        Assert.That(dateien, Has.Length.GreaterThanOrEqualTo(3));
        Assert.That(dateien.Take(3), Is.EqualTo(new[] { Tagesdatei(heute), Tagesdatei(heute, "_001"), Tagesdatei(heute, "_002") }));
        Assert.That(dateien.SelectMany(protokoll.LiesEintraege), Is.EqualTo(eintraege));
    }

    private static string Tagesdatei(DateTime tag, string teil = "")
    {
        return FormattableString.Invariant($"kanbanE-{tag:yyyyMMdd}{teil}.json");
    }
}
