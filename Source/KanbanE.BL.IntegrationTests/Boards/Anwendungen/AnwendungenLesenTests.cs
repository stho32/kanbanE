using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards.Anwendungen;

// B1285 (ADR-0083 Entscheidung 4; Angriffsmatrix I0078 B, C): die eine Lesestelle der Anwendungen eines Boards — Folge, Form, Sicht, eine Anweisung.
[TestFixture]
public sealed class AnwendungenLesenTests
{
    [Test]
    public async Task Wenn_ein_Board_keine_Anwendung_gebunden_hat_dann_ist_die_Liste_leer_und_nie_null()
    {
        await using var welt = await Bindungswelt.WeltAsync();

        Assert.That((await welt.Lesen.LiesAsync(welt.Board.Id)).Anzahl, Is.Zero);
        Assert.That(await welt.Lesen.LiesFuerAsync(welt.Mi, "entwicklung"), Is.Not.Null.And.Property("Anzahl").Zero);
    }

    [Test]
    public async Task Wenn_Anwendungen_gebunden_sind_dann_gilt_die_Folge_Kuerzel_binaer_und_jeder_Eintrag_traegt_Kuerzel_und_Name()
    {
        await using var welt = await Bindungswelt.WeltAsync();
        var ae = await welt.RegistriereAsync("ae", "Äpfel");
        var zz = await welt.RegistriereAsync("zz", "Zebra");
        var gross = await welt.RegistriereAsync("ab", "Abakus");
        foreach (var id in new[] { zz, welt.Kd, ae, welt.Gw, gross })
        {
            await welt.BindeVonHandAsync(id);
        }

        var liste = (await welt.Lesen.LiesAsync(welt.Board.Id)).ToArray();

        Assert.That(liste.Select(eintrag => eintrag.Kuerzel), Is.EqualTo(new[] { "ab", "ae", "gw", "kd", "zz" }));
        Assert.That(liste[1].Name, Is.EqualTo("Äpfel"));
        Assert.That(liste[3], Is.EqualTo(new KanbanE.BL.Boards.Anwendungen.GebundeneAnwendung("kd", "kanbanD")));
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(3)]
    public async Task Wenn_ein_Board_n_Anwendungen_hat_dann_liest_die_Lesestelle_in_genau_einer_Anweisung(int anzahl)
    {
        await using var welt = await Bindungswelt.WeltAsync();
        foreach (var id in new[] { welt.Gw, welt.Kd, welt.Tr }.Take(anzahl))
        {
            await welt.BindeVonHandAsync(id);
        }

        using var zaehler = new Abfragezaehler(welt.Verbindung);
        var vorher = zaehler.Messe();

        var liste = await welt.Lesen.LiesAsync(welt.Board.Id);

        Assert.That(liste.Anzahl, Is.EqualTo(anzahl));
        Assert.That(Abfragezaehler.Unterschied(vorher, zaehler.Messe())[Abfragezaehler.Boardanwendungen], Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_ein_Benutzer_das_Board_nicht_sieht_oder_es_nicht_gibt_dann_ist_die_Antwort_dieselbe_null()
    {
        await using var welt = await Bindungswelt.WeltAsync();
        await welt.BindeVonHandAsync(welt.Kd);
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"DELETE FROM dbo.BoardRecht WHERE BoardId = {welt.Board.Id} AND BenutzerId = {welt.Jb.Id};");

        Assert.That(await welt.Lesen.LiesFuerAsync(welt.Jb, "entwicklung"), Is.Null, "kein Recht, das Board zu sehen");
        Assert.That(await welt.Lesen.LiesFuerAsync(welt.Jb, "gibt-es-nicht"), Is.Null, "kein solches Board");
        Assert.That(await welt.Lesen.LiesFuerAsync(welt.Mi, "entwicklung"), Is.Not.Null);
    }

    [Test]
    public async Task Wenn_das_Board_archiviert_ist_dann_bleibt_die_Liste_lesbar_und_die_Bindungen_stehen()
    {
        await using var welt = await Bindungswelt.WeltAsync();
        await welt.BindeVonHandAsync(welt.Kd);
        await welt.ArchiviereVonHandAsync(welt.Board.Id);

        Assert.That((await welt.Lesen.LiesAsync(welt.Board.Id)).Select(eintrag => eintrag.Kuerzel), Is.EqualTo(new[] { "kd" }));
    }
}
