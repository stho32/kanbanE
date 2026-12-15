using System.Collections.Immutable;
using System.Data.SqlTypes;
using KanbanE.BL.Aufgaben.Sammeln;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;
using static KanbanE.BL.IntegrationTests.Aufgaben.Sammeln.Sammelwelt;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Sammeln;

// R00144 (Nacharbeit 1, Härtung 1 des Security-Reviews, Angriffsmatrix I0036 H3): ein Sammelaufruf endet nie als Ausnahme der Verklemmung (SQL-Fehler 1205, beim Client 500).
// Ist der Aufruf Opfer, wiederholt der Interactor ihn genau einmal; scheitert auch das, ist das Ergebnis Konflikt (409 sammel.konflikt) und nichts ist geschrieben.
[TestFixture]
public sealed class SammelVerklemmungTests
{
    private const int Wiederholungen = 100;
    private static readonly ImmutableArray<string> Labelvorrat = ["ui", "team", "bug", "ops", "doku"];

    [Test]
    public async Task H3_Wenn_drei_Clients_aufsteigend_absteigend_und_zufaellig_dieselben_Aufgaben_mit_Labels_und_Beschreibung_aendern_dann_nie_eine_Ausnahme()
    {
        await using var welt = await AnlegenAsync();
        var gemeinsam = (await welt.LegeVieleAnAsync(200)).OrderBy(kennung => new SqlGuid(kennung)).ToArray();
        var fehler = new List<string>();
        var konflikte = 0;

        async Task ClientAsync(string name, Func<Guid[], int, Guid[]> ordne)
        {
            for (var lauf = 0; lauf < Wiederholungen; lauf++)
            {
                var zufall = new Random(lauf * 31 + name.Length);
                var reihenfolge = ordne(gemeinsam, lauf);
                var eintraege = reihenfolge.Select(kennung => (kennung, Titel($"{name}{lauf}") + "," + Labels(zufall) + $",\"beschreibung\":\"{name}{lauf}\"")).ToArray();
                try
                {
                    var ergebnis = await welt.FuehreAusAsync(welt.Mi, Koerper(eintraege));
                    if (ergebnis is Sammelaenderungsergebnis.Konflikt)
                    {
                        Interlocked.Increment(ref konflikte);
                    }
                    else if (ergebnis is not Sammelaenderungsergebnis.Geaendert)
                    {
                        lock (fehler)
                        {
                            fehler.Add($"{name}{lauf}: {ergebnis.GetType().Name}");
                        }
                    }
                }
                catch (Exception ausnahme)
                {
                    lock (fehler)
                    {
                        fehler.Add($"{name}{lauf}: {ausnahme.GetType().Name} {(ausnahme as SqlException)?.Number}");
                    }
                }
            }
        }

        await Task.WhenAll(
            ClientAsync("A", (ids, _) => ids),
            ClientAsync("B", (ids, _) => ids.Reverse().ToArray()),
            ClientAsync("C", (ids, lauf) => ids.OrderBy(_ => new Random(lauf + 7).Next()).ToArray()));

        TestContext.Out.WriteLine($"MASS H3 drei Clients je {Wiederholungen} Aufrufe mit 200 gemeinsamen Ids: {fehler.Count} Ausnahmen, {konflikte} Konflikte");
        Assert.That(fehler, Is.Empty);
    }

    [Test]
    public async Task H3_Wenn_der_erste_Versuch_Opfer_einer_Verklemmung_wird_dann_wird_genau_einmal_wiederholt_und_der_Aufruf_gelingt()
    {
        await using var welt = await AnlegenAsync();
        var aufgabe = await GegebenEineAufgabeMitLabelAsync(welt);
        var gegner = new Verklemmungsgegner(welt.Verbindung, aufgabe, erzwungeneVersuche: 1);

        var ergebnis = await welt.FuehreAusAsync(welt.Mi, Koerper((aufgabe, Titel("Nach der Wiederholung") + ",\"labels\":[\"team\"]")), gegner.Haken);
        await gegner.BeendeAsync();

        Assert.That(gegner.Versuche, Is.EqualTo(2), "ein Versuch als Opfer, genau eine Wiederholung");
        Assert.That(Geaendert(ergebnis).Zeilen.Single().Version, Is.EqualTo(3));
        Assert.That(await welt.TitelAsync(aufgabe), Is.EqualTo("Nach der Wiederholung"));
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(2), "je erfolgreichem Aufruf eine Meldung, keine vom abgebrochenen Versuch");
    }

    [Test]
    public async Task H3_Wenn_auch_die_Wiederholung_Opfer_wird_dann_Konflikt_nach_genau_zwei_Versuchen_und_nichts_geschrieben()
    {
        await using var welt = await AnlegenAsync();
        var aufgabe = await GegebenEineAufgabeMitLabelAsync(welt);
        var gegner = new Verklemmungsgegner(welt.Verbindung, aufgabe, erzwungeneVersuche: 5);
        var meldungenVorher = welt.Verteiler.Meldungen.Count;

        var ergebnis = await welt.FuehreAusAsync(welt.Mi, Koerper((aufgabe, Titel("Nie geschrieben") + ",\"labels\":[\"team\"]")), gegner.Haken);
        await gegner.BeendeAsync();

        Assert.That(ergebnis, Is.TypeOf<Sammelaenderungsergebnis.Konflikt>());
        Assert.That(gegner.Versuche, Is.EqualTo(2), "höchstens eine Wiederholung");
        Assert.That(await welt.TitelAsync(aufgabe), Is.EqualTo("Auf0"));
        Assert.That(await welt.VersionAsync(aufgabe), Is.EqualTo(2), "nur der Stand der Vorbereitung");
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(meldungenVorher), "keine Meldung ohne Commit");
    }

    private static async Task<Guid> GegebenEineAufgabeMitLabelAsync(Sammelwelt welt)
    {
        var aufgabe = (await welt.LegeVieleAnAsync(1))[0];
        Geaendert(await welt.FuehreAusAsync(welt.Mi, Koerper((aufgabe, "\"labels\":[\"ui\"]"))));
        return aufgabe;
    }

    private static string Labels(Random zufall)
    {
        var anzahl = zufall.Next(1, 4);
        var gewaehlt = Labelvorrat.OrderBy(_ => zufall.Next()).Take(anzahl);
        return "\"labels\":[" + string.Join(',', gewaehlt.Select(label => $"\"{label}\"")) + "]";
    }

    // Erzwingt eine echte Verklemmung (kein erfundener Fehler): in jedem der ersten `erzwungeneVersuche` Versuche hält eine zweite Verbindung mit höchster Verklemmungspriorität
    // die Sperre auf der Labelzeile der Aufgabe und wartet auf die Aufgabenzeile, die der Aufruf nach dem Sperren hält — der Aufruf ist das Opfer. Nach dem Opfer löst die
    // Gegenseite ihre Sperren sofort wieder, damit die Wiederholung (oder der nächste Versuch) nicht auf sie wartet.
    private sealed class Verklemmungsgegner(string verbindung, Guid aufgabe, int erzwungeneVersuche)
    {
        private readonly List<Task> _gegenseiten = [];
        private int _versuche;

        public int Versuche => _versuche;

        public Sammelhaken Haken => new(NachDemSperrenAsync, null, null);

        public async Task BeendeAsync()
        {
            await Task.WhenAll(_gegenseiten);
        }

        private async Task NachDemSperrenAsync(CancellationToken ct)
        {
            var versuch = Interlocked.Increment(ref _versuche);
            if (versuch > erzwungeneVersuche)
            {
                return;
            }

            var gegenseite = new SqlConnection(verbindung);
            await gegenseite.OpenAsync(ct);
            var tx = (SqlTransaction)await gegenseite.BeginTransactionAsync(ct);
            await FuehreAusAsync(gegenseite, tx, "SET DEADLOCK_PRIORITY HIGH;", ct);
            await FuehreAusAsync(gegenseite, tx, $"UPDATE dbo.AufgabeLabel SET Label = Label WHERE AufgabeId = '{aufgabe}';", ct);
            _gegenseiten.Add(Task.Run(async () =>
            {
                try
                {
                    await FuehreAusAsync(gegenseite, tx, $"UPDATE dbo.Aufgabe SET Titel = Titel WHERE Id = '{aufgabe}';", CancellationToken.None);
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
