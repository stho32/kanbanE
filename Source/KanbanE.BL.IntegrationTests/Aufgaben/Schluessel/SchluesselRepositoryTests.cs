using KanbanE.BL.Aufgaben.Schluessel;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Boards;
using Microsoft.Data.SqlClient;
using static KanbanE.BL.IntegrationTests.Aufgaben.Schluessel.SchluesselWelt;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Schluessel;

// R00146 B1497 (I0039), Angriffsmatrix I0039 B, C11: Suche und Einfügen des Repositorys gegen SQL Server; der Fang gilt allein UQ_AufgabeSchluessel_Schluessel und liest den Schlüsselwert nie als Namen.
[TestFixture]
public sealed class SchluesselRepositoryTests
{
    private static async Task<T> InTransaktionAsync<T>(Boardwelt welt, Func<SqlTransaktion, Task<T>> aktion) =>
        await new SqlZugriff().MitVerbindungAsync(welt.Verbindung, sql => sql.InTransaktionAsync(aktion, CancellationToken.None), CancellationToken.None);

    private static async Task<(Boardwelt Welt, int BoardId, Guid Erste, Guid Zweite)> ZweiKartenAsync()
    {
        var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var anlegen = Anlegen(welt);
        var erste = Angelegt(await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Erste", null))).Id;
        var zweite = Angelegt(await anlegen.AusfuehrenAsync(welt.Mi, Anfrage("Zweite", null))).Id;
        return (welt, board.Id, erste, zweite);
    }

    [Test]
    public async Task Wenn_der_Schluessel_eingefuegt_ist_dann_findet_die_Suche_die_Karte_auf_dem_Board_und_auf_keinem_anderen()
    {
        var (welt, boardId, erste, _) = await ZweiKartenAsync();
        await using var _ = welt;
        var repository = new SchluesselRepository();
        await InTransaktionAsync(welt, async tx => { await repository.FuegeEinAsync(tx, boardId, erste, "k4", CancellationToken.None); return 0; });

        var treffer = await InTransaktionAsync(welt, tx => repository.SucheAsync(tx, boardId, "k4", CancellationToken.None));
        var grossgeschrieben = await InTransaktionAsync(welt, tx => repository.SucheAsync(tx, boardId, "K4", CancellationToken.None));
        var anderesBoard = await InTransaktionAsync(welt, tx => repository.SucheAsync(tx, boardId + 1, "k4", CancellationToken.None));

        Assert.That(treffer!.Id, Is.EqualTo(erste));
        Assert.That(treffer.Schluessel, Is.EqualTo("k4"));
        Assert.That(grossgeschrieben, Is.Null, "binär verglichen");
        Assert.That(anderesBoard, Is.Null, "je Board eigen");
    }

    [Test]
    public async Task Wenn_derselbe_Schluessel_auf_demselben_Board_ein_zweites_Mal_eingefuegt_wird_dann_wirft_das_Repository_die_Wettlaufausnahme_ohne_den_Wert()
    {
        var (welt, boardId, erste, zweite) = await ZweiKartenAsync();
        await using var _ = welt;
        var repository = new SchluesselRepository();
        const string wert = "geheim-wert-7";
        await InTransaktionAsync(welt, async tx => { await repository.FuegeEinAsync(tx, boardId, erste, wert, CancellationToken.None); return 0; });

        var fehler = Assert.ThrowsAsync<SchluesselWettlaufException>(() =>
            InTransaktionAsync(welt, async tx => { await repository.FuegeEinAsync(tx, boardId, zweite, wert, CancellationToken.None); return 0; }));

        Assert.That(fehler!.InnerException, Is.Null);
        Assert.That(fehler.ToString(), Does.Not.Contain(wert));
    }

    // Matrix C11: ein anderer Eindeutigkeitsfehler (zweiter Schlüssel für dieselbe Karte, PK) bleibt eine SqlException; der Fang verwechselt ihn nicht mit dem Wettlauf,
    // auch dann nicht, wenn der Schlüsselwert wie der Name der Beschränkung des Wettlaufs lautet.
    [TestCase("k5")]
    [TestCase("UQ_AufgabeSchluessel_Schluessel")]
    public async Task Wenn_die_Karte_schon_einen_Schluessel_hat_dann_bleibt_die_Verletzung_von_PK_eine_SqlException_und_ist_kein_Wettlauf(string zweiterSchluessel)
    {
        var (welt, boardId, erste, _) = await ZweiKartenAsync();
        await using var _ = welt;
        var repository = new SchluesselRepository();
        await InTransaktionAsync(welt, async tx => { await repository.FuegeEinAsync(tx, boardId, erste, "k4", CancellationToken.None); return 0; });

        var fehler = Assert.ThrowsAsync<SqlException>(() =>
            InTransaktionAsync(welt, async tx => { await repository.FuegeEinAsync(tx, boardId, erste, zweiterSchluessel, CancellationToken.None); return 0; }));

        Assert.That(fehler!.Number, Is.EqualTo(2627));
        Assert.That(fehler.Message, Does.Contain("PK_AufgabeSchluessel"));
    }

    [Test]
    public async Task Wenn_ein_Schluessel_wie_der_Name_eines_Constraints_lautet_dann_wird_er_wie_jeder_andere_Wert_gespeichert_und_gefunden()
    {
        var (welt, boardId, erste, _) = await ZweiKartenAsync();
        await using var _ = welt;
        var repository = new SchluesselRepository();

        await InTransaktionAsync(welt, async tx => { await repository.FuegeEinAsync(tx, boardId, erste, "UQ_AufgabeSchluessel_Schluessel", CancellationToken.None); return 0; });
        var treffer = await InTransaktionAsync(welt, tx => repository.SucheAsync(tx, boardId, "UQ_AufgabeSchluessel_Schluessel", CancellationToken.None));

        Assert.That(treffer!.Id, Is.EqualTo(erste));
    }
}
