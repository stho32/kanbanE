using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.IntegrationTests.Nummernkreise;

// B0978 (R00100 K2, K3; Angriffsmatrix I0025 P1–P6, R5, W5): ein globaler Kreis entsteht genau einmal, mit gültigem Präfix und nur durch den Superadmin mit Sitzung.
[TestFixture]
public sealed class NummernkreisAnlegenTests
{
    [Test]
    public async Task Wenn_der_Superadmin_NUM_anlegt_dann_steht_die_Zeile_mit_Letzte_0_und_eine_Protokollzeile_mit_Praefix_und_Benutzer()
    {
        await using var welt = await Nummernkreiswelt.AnlegenAsync();

        var anlage = await new NummernkreisAnlegen(welt.Verbindung, welt.Logger).AusfuehrenAsync(welt.Sa, "NUM");

        Assert.That(anlage.Ausgang, Is.EqualTo(Nummernkreisanlageausgang.Angelegt));
        Assert.That(anlage.Kreis, Is.EqualTo(anlage.Kreis! with { Praefix = "NUM", Letzte = 0 }));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT CONCAT(Art, '|', Kennung, '|', Letzte) FROM dbo.Nummernkreis WHERE Id = " + anlage.Kreis!.Id + ";"),
            Is.EqualTo("global|NUM|0"));
        Assert.That(welt.Protokoll.Zeilen, Is.EqualTo(new[] { $"nummernkreis.angelegt praefix=\"NUM\" benutzerId={welt.Sa.Id}" }));
    }

    [TestCase("A1")]
    [TestCase("AB12CD34")]
    public async Task Wenn_das_Praefix_an_der_Grenze_der_Form_liegt_dann_gelingt_das_Anlegen(string praefix)
    {
        await using var welt = await Nummernkreiswelt.AnlegenAsync();

        var anlage = await new NummernkreisAnlegen(welt.Verbindung, welt.Logger).AusfuehrenAsync(welt.Sa, praefix);

        Assert.That(anlage.Ausgang, Is.EqualTo(Nummernkreisanlageausgang.Angelegt));
    }

    [Test]
    public async Task Wenn_NUM_ein_zweites_Mal_angelegt_wird_dann_ist_es_vergeben_ohne_Ausnahme_nach_aussen_und_es_bleibt_eine_Zeile()
    {
        await using var welt = await Nummernkreiswelt.AnlegenAsync();
        await welt.LegeKreisAnAsync("NUM");

        var zweites = await new NummernkreisAnlegen(welt.Verbindung, welt.Logger).AusfuehrenAsync(welt.Sa, "NUM");

        Assert.That(zweites, Is.EqualTo(new Nummernkreisanlage(Nummernkreisanlageausgang.PraefixVergeben, null)));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Nummernkreis WHERE Art = 'global';"), Is.EqualTo(1));
        Assert.That(welt.Protokoll.Zeilen, Has.Count.EqualTo(1), "nur das erste Anlegen steht im Protokoll");
    }

    [Test]
    public async Task Wenn_20_Clients_gleichzeitig_ABC_anlegen_dann_entsteht_genau_ein_Kreis_und_19_sind_vergeben()
    {
        await using var welt = await Nummernkreiswelt.AnlegenAsync();
        var anlegen = new NummernkreisAnlegen(welt.Verbindung, welt.Logger);
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var versuche = Enumerable.Range(0, 20).Select(_ => LegeNachStartAnAsync(start.Task, anlegen, welt)).ToArray();

        start.SetResult();
        var ergebnisse = await Task.WhenAll(versuche);

        Assert.That(ergebnisse.Count(anlage => anlage.Ausgang == Nummernkreisanlageausgang.Angelegt), Is.EqualTo(1));
        Assert.That(ergebnisse.Count(anlage => anlage.Ausgang == Nummernkreisanlageausgang.PraefixVergeben), Is.EqualTo(19));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Nummernkreis WHERE Art = 'global';"), Is.EqualTo(1));
    }

    [TestCase("num")]
    [TestCase("N")]
    [TestCase("1AB")]
    [TestCase("NUM-1")]
    [TestCase("ABCDEFGHI")]
    [TestCase("NUM ")]
    [TestCase("")]
    public async Task Wenn_das_Praefix_ungueltig_ist_dann_wird_es_abgewiesen_ohne_einen_Befehl_an_die_Datenbank(string praefix)
    {
        await using var welt = await Nummernkreiswelt.AnlegenAsync();
        using var befehle = new Befehlszaehler(welt.Verbindung);
        var vorher = befehle.Stand;

        var anlage = await new NummernkreisAnlegen(welt.Verbindung, welt.Logger).AusfuehrenAsync(welt.Sa, praefix);

        Assert.That(anlage, Is.EqualTo(new Nummernkreisanlage(Nummernkreisanlageausgang.PraefixUngueltig, null)));
        Assert.That(befehle.Stand - vorher, Is.Zero);
        Assert.That(welt.Protokoll.Zeilen, Is.Empty);
    }

    [Test]
    public async Task Wenn_mi_oder_der_Key_des_Superadmins_anlegen_will_dann_ist_es_KeinRecht_auch_bei_ungueltigem_Praefix_ohne_Befehl_und_der_Superadmin_gelingt()
    {
        await using var welt = await Nummernkreiswelt.AnlegenAsync();
        var anlegen = new NummernkreisAnlegen(welt.Verbindung, welt.Logger);
        using var befehle = new Befehlszaehler(welt.Verbindung);
        var vorher = befehle.Stand;

        var vonMi = await anlegen.AusfuehrenAsync(welt.Mi, "NUM");
        var vomKey = await anlegen.AusfuehrenAsync(welt.SaMitKey, "NUM");
        var ungueltigVonMi = await anlegen.AusfuehrenAsync(welt.Mi, "num");

        Assert.That(new[] { vonMi.Ausgang, vomKey.Ausgang, ungueltigVonMi.Ausgang }, Is.All.EqualTo(Nummernkreisanlageausgang.KeinRecht));
        Assert.That(befehle.Stand - vorher, Is.Zero);
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Nummernkreis;"), Is.Zero);
        Assert.That((await anlegen.AusfuehrenAsync(welt.Sa, "NUM")).Ausgang, Is.EqualTo(Nummernkreisanlageausgang.Angelegt), "Positivkontrolle");
    }

    private static async Task<Nummernkreisanlage> LegeNachStartAnAsync(Task start, NummernkreisAnlegen anlegen, Nummernkreiswelt welt)
    {
        await start;
        return await anlegen.AusfuehrenAsync(welt.Sa, "ABC");
    }
}
