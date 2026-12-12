using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Klassenvorgabe;
using static KanbanE.BL.IntegrationTests.Klassenvorgabe.KlassenRepositoryTests;

namespace KanbanE.BL.IntegrationTests.Klassenvorgabe.Boardklassen;

// B1259 und B1267 (ADR-0082 N2, PO #77 (3), (5)): die Grenzen am einen Schreibort von dbo.Klasse — 1000 Schlüssel, 100 je Benutzer, 900 über Boards, die letzten 100 der Pflege der
// Vorgabe. Gezählt wird tabellenweit unter der Sperre, vor dem Einfügen; ein bekannter Schlüssel kostet nichts.
[TestFixture]
public sealed class SchluesselgrenzenTests
{
    [Test]
    public async Task Wenn_999_Schluessel_da_sind_dann_gelingt_ein_neuer_und_bei_1000_nicht_aber_ein_bekannter_immer()
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        await welt.FuehreSchluesselDirektEinAsync("k", 997, null);
        Assert.That(await welt.SchluesselAsync(), Is.EqualTo(999));

        var neu = await FuehreEinAsync(welt, "neu-eins", null);
        var tausendster = await FuehreEinAsync(welt, "neu-zwei", null);
        var bekannt = await FuehreEinAsync(welt, "bug", null);

        Assert.That(neu, Is.Not.Null, "der 1000. gelingt");
        Assert.That(tausendster, Is.Null, "der 1001. nicht");
        Assert.That(bekannt, Is.Not.Null, "ein bekannter Schlüssel bei 1000 kostet nichts");
        Assert.That(await welt.SchluesselAsync(), Is.EqualTo(1000));
    }

    [TestCase(1)]
    [TestCase(10)]
    [TestCase(30)]
    public async Task Wenn_bei_1000_Schluesseln_k_Versuche_abgewiesen_werden_dann_bleiben_es_hoechstens_1000_Zeilen(int versuche)
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        await welt.FuehreSchluesselDirektEinAsync("k", 998, null);

        for (var nr = 0; nr < versuche; nr++)
        {
            await FuehreEinAsync(welt, $"ueber{nr}", null);
        }

        Assert.That(await welt.SchluesselAsync(), Is.LessThanOrEqualTo(1000));
    }

    [Test]
    public async Task Wenn_die_Vorgabe_gepflegt_wird_dann_gilt_dieselbe_Grenze_von_1000_Schluesseln()
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        await welt.FuehreSchluesselDirektEinAsync("k", 997, null);

        var tausendster = await welt.Repository.AnlegenAsync(Klassenwelt.Risiko, welt.Welt.Superadmin.Id, Boardwelt.Zehn);
        var darueber = await welt.Repository.AnlegenAsync(new Klasse("darueber", "Darüber", "green"), welt.Welt.Superadmin.Id, Boardwelt.Zehn);

        Assert.That((tausendster, darueber), Is.EqualTo((Klassenausgang.Erfolg, Klassenausgang.Erschoepft)));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Wenn_zwei_neue_Schluessel_gleichzeitig_bei_999_ankommen_dann_gelingt_genau_einer(bool alsBoardWeg)
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        await welt.FuehreSchluesselDirektEinAsync("k", 997, null);
        var imHaken = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var weiter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var erster = new KlassenRepository(welt.Verbindung, null, async _ =>
        {
            imHaken.SetResult();
            await weiter.Task;
        });
        var zweiter = new KlassenRepository(welt.Verbindung);
        int? einfuehrer = alsBoardWeg ? welt.Mi.Id : null;

        var ersterLauf = FuehreEinAsync(erster, welt, "wettlauf-eins", einfuehrer);
        await imHaken.Task.WaitAsync(TimeSpan.FromSeconds(20));
        var zweiterLauf = FuehreEinAsync(zweiter, welt, "wettlauf-zwei", einfuehrer);
        var wartet = await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, zweiterLauf);
        weiter.SetResult();
        var ergebnisse = new[] { await ersterLauf, await zweiterLauf };

        Assert.That(wartet, Is.True, "die Messung des zweiten wartet auf die Sperre des ersten, bis dessen Einfügen committet ist");
        Assert.That(ergebnisse.Count(id => id is not null), Is.EqualTo(1), "genau einer gelingt");
        Assert.That(await welt.SchluesselAsync(), Is.EqualTo(1000));
    }

    [Test]
    public async Task Wenn_ein_Benutzer_99_Schluessel_eingefuehrt_hat_dann_gelingt_der_100_nicht_der_101_und_ein_bekannter_bleibt_kostenlos()
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        await welt.FuehreSchluesselDirektEinAsync("e", 99, welt.Mi.Id);

        var hundertster = await FuehreEinAsync(welt, "mi-neu-eins", welt.Mi.Id);
        var bekannt = await FuehreEinAsync(welt, "bug", welt.Mi.Id);
        var einhunderterster = await FuehreEinAsync(welt, "mi-neu-zwei", welt.Mi.Id);
        var andererBenutzer = await FuehreEinAsync(welt, "jb-neu", welt.Welt.Jb.Id);

        Assert.That((hundertster is not null, bekannt is not null, einhunderterster is not null, andererBenutzer is not null), Is.EqualTo((true, true, false, true)),
            "99 + bekannt = 99, + neu = 100, + neu = abgewiesen; ein anderer Benutzer ist nicht betroffen");
        Assert.That(await welt.EingefuehrtVonAsync(welt.Mi.Id), Is.EqualTo(99 + 1));
    }

    [Test]
    public async Task Wenn_die_Boards_zusammen_899_Schluessel_eingefuehrt_haben_dann_gelingt_ein_neuer_und_bei_900_auch_ein_Benutzer_unter_100_nicht()
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        await welt.FuehreSchluesselDirektEinAsync("j", 450, welt.Welt.Jb.Id);
        await welt.FuehreSchluesselDirektEinAsync("s", 449, welt.Welt.Superadmin.Id);

        var neunhundertster = await FuehreEinAsync(welt, "mi-neun", welt.Mi.Id);
        var darueber = await FuehreEinAsync(welt, "mi-zehn", welt.Mi.Id);

        Assert.That((neunhundertster is not null, darueber is not null), Is.EqualTo((true, false)));
        Assert.That(await welt.EingefuehrtVonAsync(welt.Mi.Id), Is.EqualTo(1), "der Benutzer lag weit unter seinen 100");
    }

    [Test]
    public async Task Wenn_900_Schluessel_ueber_Boards_und_99_ueber_die_Vorgabe_da_sind_dann_fuehrt_die_Vorgabe_den_1000_ein_und_danach_auch_sie_nicht_mehr()
    {
        await using var welt = await Klassenwelt.MitVorgabeAsync();
        await welt.FuehreSchluesselDirektEinAsync("j", 450, welt.Welt.Jb.Id);
        await welt.FuehreSchluesselDirektEinAsync("s", 450, welt.Welt.Superadmin.Id);
        await welt.FuehreSchluesselDirektEinAsync("v", 99, null);

        var boardWeg = await FuehreEinAsync(welt, "board-weg", welt.Mi.Id);
        var tausendster = await FuehreEinAsync(welt, "vorgabe-tausend", null);
        var darueber = await FuehreEinAsync(welt, "vorgabe-darueber", null);

        Assert.That((boardWeg is not null, tausendster is not null, darueber is not null), Is.EqualTo((false, true, false)),
            "bei 900 über Boards ist der Board-Weg zu, die Reserve gehört der Vorgabe, bei 1000 ist alles zu");
        Assert.That(await welt.SchluesselAsync(), Is.EqualTo(1000));
    }

    [Test]
    public async Task Wenn_ein_Superadmin_100_Schluessel_ueber_Boards_eingefuehrt_hat_dann_fuehrt_er_ueber_die_Vorgabe_weiter_ein_und_die_Vorgabe_setzt_keinen_Einfuehrenden()
    {
        await using var welt = await Klassenwelt.MitVorgabeAsync();
        var sa = welt.Welt.Superadmin.Id;
        await welt.FuehreSchluesselDirektEinAsync("s", 100, sa);

        var ueberBoard = await FuehreEinAsync(welt, "sa-board", sa);
        var ueberVorgabe = await welt.Repository.AnlegenAsync(Klassenwelt.Risiko, sa, Boardwelt.Zehn);

        Assert.That((ueberBoard is not null, ueberVorgabe), Is.EqualTo((false, Klassenausgang.Erfolg)));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Klasse WHERE Schluessel = N'risiko' AND ErstmalsVonBenutzerId IS NULL;"), Is.EqualTo(1),
            "die Pflege der Vorgabe lässt ErstmalsVonBenutzerId NULL, sie zählt nie auf einen Benutzer");
        Assert.That(await welt.EingefuehrtVonAsync(sa), Is.EqualTo(100));
    }

    [Test]
    public async Task Wenn_zwei_Boards_desselben_Benutzers_bei_99_gleichzeitig_einfuehren_dann_gelingt_genau_eines_und_der_Zaehler_steht_bei_100()
    {
        await using var welt = await Klassenwelt.MitBugUndFeatureAsync();
        await welt.FuehreSchluesselDirektEinAsync("e", 99, welt.Mi.Id);
        var imHaken = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var weiter = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var erster = new KlassenRepository(welt.Verbindung, null, async _ =>
        {
            imHaken.SetResult();
            await weiter.Task;
        });
        var zweiter = new KlassenRepository(welt.Verbindung);

        var ersterLauf = FuehreEinAsync(erster, welt, "board-a", welt.Mi.Id);
        await imHaken.Task.WaitAsync(TimeSpan.FromSeconds(20));
        var zweiterLauf = FuehreEinAsync(zweiter, welt, "board-b", welt.Mi.Id);
        await Warteschlange.WarteBisBlockiertAsync(welt.Verbindung, zweiterLauf);
        weiter.SetResult();
        var ergebnisse = new[] { await ersterLauf, await zweiterLauf };

        Assert.That(ergebnisse.Count(id => id is not null), Is.EqualTo(1));
        Assert.That(await welt.EingefuehrtVonAsync(welt.Mi.Id), Is.EqualTo(100), "gezählt tabellenweit, nicht je Board: nie 101");
    }

    private static Task<int?> FuehreEinAsync(Klassenwelt welt, string schluessel, int? einfuehrer) => FuehreEinAsync(welt.Repository, welt, schluessel, einfuehrer);

    private static Task<int?> FuehreEinAsync(KlassenRepository repository, Klassenwelt welt, string schluessel, int? einfuehrer) =>
        new SqlZugriff().MitVerbindungAsync(welt.Verbindung, sql => sql.InTransaktionAsync(tx => repository.FuehreSchluesselEinAsync(tx, schluessel, einfuehrer, default), default));
}
