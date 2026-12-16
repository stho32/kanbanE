using KanbanE.BL.Aufgaben.Sammeln;
using Microsoft.Data.SqlClient;
using static KanbanE.BL.IntegrationTests.Aufgaben.Sammeln.Listenwelt;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Sammeln;

// A00182 (Angriffsmatrix I0096 B1827): wird der Aufruf Opfer einer Verklemmung der Datenbank (1205), wiederholt der Interactor ihn genau einmal; wird auch die Wiederholung Opfer,
// ist das Ergebnis Konflikt (409 sammel.konflikt) und nichts ist geschrieben. Die Verklemmung ist echt: eine zweite Verbindung mit höchster Priorität hält den Zähler des Kreises
// (den die Liste erst nach dem dritten Schreibblock zieht) und wartet auf die frisch eingefügte Aufgabenzeile der Liste.
[TestFixture]
public sealed class ListeVerklemmungTests
{
    [Test]
    public async Task H3_Wenn_der_erste_Versuch_Opfer_einer_Verklemmung_wird_dann_wird_genau_einmal_wiederholt_und_die_Liste_gelingt()
    {
        await using var welt = await AnlegenAsync();
        var gegner = new Verklemmungsgegner(welt.Verbindung, erzwungeneVersuche: 1);
        var meldungenVorher = welt.Verteiler.Meldungen.Count;
        var vorher = await welt.AufgabenAsync();

        var ergebnis = Angelegt(await welt.FuehreAusAsync(welt.Mi, welt.Koerper(Zeilen(3, "V")), gegner.Haken));
        await gegner.BeendeAsync();

        Assert.That(gegner.Versuche, Is.EqualTo(2), "ein Versuch als Opfer, genau eine Wiederholung");
        Assert.That(ergebnis.Zeilen, Has.Count.EqualTo(3));
        Assert.That(await welt.AufgabenAsync(), Is.EqualTo(vorher + 3), "die Liste steht genau einmal da");
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(meldungenVorher + 1), "eine Meldung für den erfolgreichen Versuch, keine vom abgebrochenen");
    }

    [Test]
    public async Task H3_Wenn_auch_die_Wiederholung_Opfer_wird_dann_Konflikt_nach_genau_zwei_Versuchen_und_nichts_geschrieben()
    {
        await using var welt = await AnlegenAsync();
        var gegner = new Verklemmungsgegner(welt.Verbindung, erzwungeneVersuche: 5);
        var meldungenVorher = welt.Verteiler.Meldungen.Count;
        var vorher = await welt.AufgabenAsync();
        var letzteVorher = await welt.LetzteNummerAsync();

        var ergebnis = await welt.FuehreAusAsync(welt.Mi, welt.Koerper(Zeilen(3, "V")), gegner.Haken);
        await gegner.BeendeAsync();

        Assert.That(ergebnis, Is.TypeOf<Listenanlageergebnis.Konflikt>());
        Assert.That(gegner.Versuche, Is.EqualTo(2), "höchstens eine Wiederholung");
        Assert.That(await welt.AufgabenAsync(), Is.EqualTo(vorher), "keine Aufgabe von der Liste");
        Assert.That(await welt.LetzteNummerAsync(), Is.EqualTo(letzteVorher), "der Zähler ist zurückgerollt");
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(meldungenVorher), "keine Meldung ohne Commit");
    }

    private sealed class Verklemmungsgegner(string verbindung, int erzwungeneVersuche)
    {
        private readonly List<Task> _gegenseiten = [];
        private int _versuche;

        public int Versuche => _versuche;

        public Sammelhaken Haken => new(null, NachBlockAsync, null);

        public async Task BeendeAsync() => await Task.WhenAll(_gegenseiten);

        private async Task NachBlockAsync(int block, CancellationToken ct)
        {
            if (block != 3)
            {
                return;
            }

            var versuch = Interlocked.Increment(ref _versuche);
            if (versuch > erzwungeneVersuche)
            {
                return;
            }

            var gegenseite = new SqlConnection(verbindung);
            await gegenseite.OpenAsync(ct);
            var tx = (SqlTransaction)await gegenseite.BeginTransactionAsync(ct);
            await FuehreAusAsync(gegenseite, tx, "SET DEADLOCK_PRIORITY HIGH;", ct);
            await FuehreAusAsync(gegenseite, tx, "UPDATE dbo.Nummernkreis SET Letzte = Letzte;", ct);
            _gegenseiten.Add(Task.Run(async () =>
            {
                try
                {
                    await FuehreAusAsync(gegenseite, tx, "UPDATE dbo.Aufgabe SET Titel = Titel WHERE Titel LIKE N'V%';", CancellationToken.None);
                }
                finally
                {
                    await tx.RollbackAsync(CancellationToken.None);
                    await gegenseite.DisposeAsync();
                }
            }, CancellationToken.None));
        }

        private static async Task FuehreAusAsync(SqlConnection verbindung, SqlTransaction tx, string sql, CancellationToken ct)
        {
            await using var befehl = new SqlCommand(sql, verbindung, tx) { CommandTimeout = 120 };
            await befehl.ExecuteNonQueryAsync(ct);
        }
    }
}
