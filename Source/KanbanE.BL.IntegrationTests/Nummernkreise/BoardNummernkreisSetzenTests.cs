using KanbanE.BL.Boards.Nummernkreiszuordnung;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.IntegrationTests.Nummernkreise;

// B0980 (R00100 K1, K3; Angriffsmatrix I0025 R5, R6, P7–P11, W4, W6): ein Board wechselt den Kreis in einer Transaktion mit Ereignis; Auflösung ordinal und nur unter global.
[TestFixture]
public sealed class BoardNummernkreisSetzenTests
{
    [Test]
    public async Task Wenn_einkauf_auf_NUM_gestellt_wird_dann_setzt_es_Spalte_Aenderer_und_genau_ein_Ereignis_mit_alter_und_neuer_Kreis_Id()
    {
        await using var welt = await Nummernkreiswelt.AnlegenAsync();
        await welt.LegeBoardAnAsync("Einkauf");
        var num = await welt.LegeKreisAnAsync("NUM");
        var eigenerKreis = await KreisIdAsync(welt, "eigen", "einkauf");
        welt.Uhr.Jetzt = welt.Uhr.Jetzt.AddHours(1);

        var ergebnis = await welt.StelleUmAsync("einkauf", "NUM");

        Assert.That(ergebnis, Is.EqualTo(new Nummernkreiszuordnung(Kreiszuordnungsausgang.Gesetzt, new Nummernkreissicht(Nummernkreisart.Global, "NUM", 1))));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT CONCAT(StandardNummernkreisId, '|', GeaendertVonBenutzerId, '|', IIF(GeaendertAm = AngelegtAm, 'gleich', 'neu')) FROM dbo.Board;"),
            Is.EqualTo($"{num.Id}|{welt.Sa.Id}|neu"));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT STRING_AGG(CONCAT(Art, '|', AlterWert, '|', NeuerWert, '|', BenutzerId), ';')
              FROM dbo.BoardEreignis
             WHERE Art = 'board.nummernkreis-gesetzt';
            """), Is.EqualTo($"board.nummernkreis-gesetzt|{{\"nummernkreisId\":{eigenerKreis}}}|{{\"nummernkreisId\":{num.Id}}}|{welt.Sa.Id}"));
    }

    [Test]
    public async Task Wenn_der_Haken_nach_dem_Ereignis_wirft_dann_ist_nichts_geaendert_und_die_Positivkontrolle_ohne_Haken_gelingt()
    {
        await using var welt = await Nummernkreiswelt.AnlegenAsync();
        await welt.LegeBoardAnAsync("Einkauf");
        await welt.LegeKreisAnAsync("NUM");
        var vorher = await ZustandAsync(welt);
        var mitHaken = new BoardNummernkreisSetzen(welt.Verbindung, welt.Uhr, _ => throw new InvalidOperationException("Haken"));

        Assert.ThrowsAsync<InvalidOperationException>(() => mitHaken.AusfuehrenAsync(welt.Sa, "einkauf", "NUM"));

        Assert.That(await ZustandAsync(welt), Is.EqualTo(vorher), "Spalte, Änderer und Ereignis zusammen zurückgerollt");
        Assert.That((await welt.StelleUmAsync("einkauf", "NUM")).Ausgang, Is.EqualTo(Kreiszuordnungsausgang.Gesetzt));
        Assert.That(await ZustandAsync(welt), Is.Not.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_auf_eigen_zurueckgestellt_wird_dann_zeigt_das_Board_wieder_auf_seinen_eigenen_Kreis_dessen_Zaehler_weiterlaeuft()
    {
        await using var welt = await Nummernkreiswelt.AnlegenAsync();
        await welt.LegeBoardAnAsync("Einkauf");
        await welt.LegeKreisAnAsync("NUM");
        await welt.LegeAufgabeAnAsync("einkauf");
        await welt.LegeAufgabeAnAsync("einkauf");
        await welt.StelleUmAsync("einkauf", "NUM");
        await welt.LegeAufgabeAnAsync("einkauf");

        var zurueck = await welt.StelleUmAsync("einkauf", "eigen");
        var danach = await welt.LegeAufgabeAnAsync("einkauf");

        Assert.That(zurueck, Is.EqualTo(new Nummernkreiszuordnung(Kreiszuordnungsausgang.Gesetzt, new Nummernkreissicht(Nummernkreisart.Eigen, "einkauf", 3))));
        Assert.That(danach.Aufgabennummer.Anzeige, Is.EqualTo("einkauf#3"));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Nummernkreis WHERE Art = 'eigen';"), Is.EqualTo(1), "kein zweiter eigener Kreis");
    }

    [Test]
    public async Task Wenn_das_Board_schon_auf_dem_Kreis_steht_dann_ist_es_unveraendert_ohne_zweites_Ereignis()
    {
        await using var welt = await Nummernkreiswelt.AnlegenAsync();
        await welt.LegeBoardAnAsync("Einkauf");
        await welt.LegeKreisAnAsync("NUM");
        await welt.StelleUmAsync("einkauf", "NUM");
        var vorher = await ZustandAsync(welt);

        var nochmal = await welt.StelleUmAsync("einkauf", "NUM");

        Assert.That(nochmal.Ausgang, Is.EqualTo(Kreiszuordnungsausgang.Unveraendert));
        Assert.That(await ZustandAsync(welt), Is.EqualTo(vorher));
    }

    [TestCase("xy", "NUM", Kreiszuordnungsausgang.BoardUnbekannt)]
    [TestCase("EINKAUF", "NUM", Kreiszuordnungsausgang.BoardUnbekannt)]
    [TestCase("einkauf ", "NUM", Kreiszuordnungsausgang.BoardUnbekannt)]
    [TestCase("einkauf", "ZZ", Kreiszuordnungsausgang.KreisUnbekannt)]
    [TestCase("einkauf", "num", Kreiszuordnungsausgang.KreisUnbekannt)]
    [TestCase("einkauf", "NUM ", Kreiszuordnungsausgang.KreisUnbekannt)]
    [TestCase("einkauf", "Num", Kreiszuordnungsausgang.KreisUnbekannt)]
    [TestCase("einkauf", "Eigen", Kreiszuordnungsausgang.KreisUnbekannt)]
    [TestCase("einkauf", " eigen", Kreiszuordnungsausgang.KreisUnbekannt)]
    [TestCase("einkauf", "vertrieb", Kreiszuordnungsausgang.KreisUnbekannt)]
    [TestCase("einkauf", "einkauf", Kreiszuordnungsausgang.KreisUnbekannt)]
    [TestCase("einkauf", "ＮＵＭ", Kreiszuordnungsausgang.KreisUnbekannt)]
    public async Task Wenn_Board_oder_Kreis_nicht_so_vorhanden_sind_dann_ist_es_unbekannt_und_nichts_aendert_sich(string slug, string kreis, Kreiszuordnungsausgang erwartet)
    {
        await using var welt = await Nummernkreiswelt.AnlegenAsync();
        await welt.LegeBoardAnAsync("Einkauf");
        await welt.LegeBoardAnAsync("Vertrieb");
        await welt.LegeKreisAnAsync("NUM");
        var vorher = await ZustandAsync(welt);

        var ergebnis = await welt.StelleUmAsync(slug, kreis);

        Assert.That(ergebnis, Is.EqualTo(new Nummernkreiszuordnung(erwartet, null)));
        Assert.That(await ZustandAsync(welt), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_das_Board_im_Papierkorb_liegt_dann_ist_es_unbekannt()
    {
        await using var welt = await Nummernkreiswelt.AnlegenAsync();
        await welt.LegeBoardAnAsync("Einkauf");
        await welt.LegeKreisAnAsync("NUM");
        await Datenbank.FuehreAusAsync(welt.Verbindung, "UPDATE dbo.Board SET GeloeschtAm = SYSDATETIMEOFFSET() WHERE Slug = 'einkauf';");

        var ergebnis = await welt.StelleUmAsync("einkauf", "NUM");

        Assert.That(ergebnis.Ausgang, Is.EqualTo(Kreiszuordnungsausgang.BoardUnbekannt));
    }

    [Test]
    public async Task Wenn_ein_Kreis_EIGEN_heisst_dann_ist_eigen_der_eigene_Kreis_und_EIGEN_der_globale()
    {
        await using var welt = await Nummernkreiswelt.AnlegenAsync();
        await welt.LegeBoardAnAsync("Einkauf");
        var eigenGlobal = await welt.LegeKreisAnAsync("EIGEN");

        var aufGlobal = await welt.StelleUmAsync("einkauf", "EIGEN");
        var zurueck = await welt.StelleUmAsync("einkauf", "eigen");

        Assert.That(aufGlobal.Kreis, Is.EqualTo(new Nummernkreissicht(Nummernkreisart.Global, "EIGEN", 1)));
        Assert.That(zurueck.Kreis, Is.EqualTo(new Nummernkreissicht(Nummernkreisart.Eigen, "einkauf", 1)));
        Assert.That(eigenGlobal.Praefix, Is.EqualTo("EIGEN"));
    }

    [Test]
    public async Task Wenn_mi_oder_der_Key_des_Superadmins_umstellen_will_dann_ist_es_KeinRecht_fuer_Unbekanntes_und_Vorhandenes_gleich_ohne_Befehl()
    {
        await using var welt = await Nummernkreiswelt.AnlegenAsync();
        await welt.LegeBoardAnAsync("Einkauf");
        await welt.LegeKreisAnAsync("NUM");
        var vorher = await ZustandAsync(welt);
        using var befehle = new Befehlszaehler(welt.Verbindung);
        var stand = befehle.Stand;
        var setzen = new BoardNummernkreisSetzen(welt.Verbindung, welt.Uhr);

        var ergebnisse = new[]
        {
            await setzen.AusfuehrenAsync(welt.Mi, "einkauf", "NUM"),
            await setzen.AusfuehrenAsync(welt.Mi, "xy", "ZZ"),
            await setzen.AusfuehrenAsync(welt.Mi, "einkauf", "num"),
            await setzen.AusfuehrenAsync(welt.SaMitKey, "einkauf", "NUM")
        };

        Assert.That(ergebnisse, Is.All.EqualTo(new Nummernkreiszuordnung(Kreiszuordnungsausgang.KeinRecht, null)));
        Assert.That(befehle.Stand - stand, Is.Zero);
        Assert.That(await ZustandAsync(welt), Is.EqualTo(vorher));
        Assert.That((await setzen.AusfuehrenAsync(welt.Sa, "einkauf", "NUM")).Ausgang, Is.EqualTo(Kreiszuordnungsausgang.Gesetzt), "Positivkontrolle");
    }

    [Test]
    public async Task Wenn_zwei_Superadmins_dasselbe_Board_gleichzeitig_umstellen_dann_gibt_es_einen_Endzustand_und_die_Ereignisse_bilden_eine_Kette()
    {
        await using var welt = await Nummernkreiswelt.AnlegenAsync();
        await welt.LegeBoardAnAsync("Einkauf");
        await welt.LegeKreisAnAsync("NUM");
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var versuche = Enumerable.Range(0, 10).Select(index => StelleNachStartUmAsync(start.Task, welt, index % 2 == 0 ? "NUM" : "eigen")).ToArray();

        start.SetResult();
        var ergebnisse = await Task.WhenAll(versuche);

        Assert.That(ergebnisse.Select(e => e.Ausgang), Is.All.AnyOf(Kreiszuordnungsausgang.Gesetzt, Kreiszuordnungsausgang.Unveraendert));
        var ereignisse = (string)(await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT STRING_AGG(CONCAT(JSON_VALUE(AlterWert, '$.nummernkreisId'), '>', JSON_VALUE(NeuerWert, '$.nummernkreisId')), ',') WITHIN GROUP (ORDER BY Nr)
              FROM dbo.BoardEreignis
             WHERE Art = 'board.nummernkreis-gesetzt';
            """))!;
        var schritte = ereignisse.Split(',').Select(schritt => schritt.Split('>')).ToArray();
        for (var index = 1; index < schritte.Length; index++)
        {
            Assert.That(schritte[index][0], Is.EqualTo(schritte[index - 1][1]), "das jüngere nennt als alt das neu des älteren");
        }

        var endzustand = (int)(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT StandardNummernkreisId FROM dbo.Board;"))!;
        Assert.That(endzustand.ToString(), Is.EqualTo(schritte[^1][1]));
    }

    private static async Task<Nummernkreiszuordnung> StelleNachStartUmAsync(Task start, Nummernkreiswelt welt, string kreis)
    {
        await start;
        return await welt.StelleUmAsync("einkauf", kreis);
    }

    private static async Task<int> KreisIdAsync(Nummernkreiswelt welt, string art, string kennung) =>
        (int)(await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT Id FROM dbo.Nummernkreis WHERE Art = '{art}' AND Kennung = '{kennung}';"))!;

    private static async Task<string?> ZustandAsync(Nummernkreiswelt welt) => (string?)await Datenbank.LiesWertAsync(welt.Verbindung, """
        SELECT CONCAT((SELECT STRING_AGG(CONCAT(Slug, ':', StandardNummernkreisId, ':', GeaendertAm), ',') WITHIN GROUP (ORDER BY Id) FROM dbo.Board), '|',
                      (SELECT COUNT(*) FROM dbo.BoardEreignis WHERE Art = 'board.nummernkreis-gesetzt'));
        """);
}
