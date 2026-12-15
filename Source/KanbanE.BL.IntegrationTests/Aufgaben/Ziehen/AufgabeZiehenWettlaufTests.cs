using KanbanE.BL.Aufgaben.Ziehen;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Ziehen;

// R00156 B1618, B1619, B1626, A00166 „Erster Test“ Schritte 3, 6 und 7; Angriffsmatrix I0038 B2, B8, B12, G1, G4: Wettlauf, Sperrfolge und Zähler, deterministisch über Haken.
[TestFixture]
public sealed class AufgabeZiehenWettlaufTests
{
    [Test]
    public async Task Wenn_zwei_gleichzeitig_um_eine_einzige_Karte_ziehen_dann_gewinnt_einer_und_der_Verlierer_schreibt_und_meldet_nichts()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        await Datenbank.FuehreAusAsync(welt.Welt.Verbindung, $"DELETE FROM dbo.Platz WHERE AufgabeId IN ('{welt.B}', '{welt.C}');");

        var ergebnisse = await Task.WhenAll(
            welt.ZiehtAsync(welt.Welt.Entw, "Zu erledigen", null, "lauf-7"),
            welt.ZiehtAsync(welt.Welt.Rev, "Zu erledigen", null, "lauf-8"));

        Assert.That(ergebnisse.OfType<Ziehergebnis.Gezogen>().Count(), Is.EqualTo(1));
        Assert.That(ergebnisse.OfType<Ziehergebnis.NichtsFrei>().Count(), Is.EqualTo(1));
        Assert.That(await welt.Welt.ZeilenAsync(), Is.EqualTo(1));
        Assert.That(await welt.Welt.HistorieAsync("aufgabe.reserviert"), Is.EqualTo(1));
        Assert.That(welt.Welt.Verteiler.Meldungen.Count, Is.EqualTo(2), "bewegt und geaendert, nur vom Gewinner");
    }

    [Test]
    public async Task B12_Recht_und_Sicht_werden_nach_der_Boardsperre_gelesen_ein_zwischen_Anfrage_und_Sperre_entzogenes_Recht_gilt()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        var haken = new Zughaken(VorDerBoardsperre: async _ => await welt.Welt.Lese.Welt.EntziehAsync(welt.Welt.Lese.Entwicklung, welt.Welt.St));

        var ergebnis = await welt.ZiehtAsync(welt.Welt.Entw, "Zu erledigen", null, "lauf-7", haken: haken);

        Assert.That(ergebnis, Is.TypeOf<Ziehergebnis.OhneSichtbaresBoard>());
        Assert.That(await welt.Welt.ZeilenAsync(), Is.EqualTo(0));
    }

    [Test]
    public async Task B8_Die_zweite_Aufgabensperre_wartet_nicht_eine_gehaltene_Karte_wird_uebersprungen_und_es_gibt_keinen_Zyklus()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        await using var fremd = new SqlConnection(welt.Welt.Verbindung);
        await fremd.OpenAsync();
        await using var fremdeTransaktion = fremd.BeginTransaction();
        await using (var sperre = fremd.CreateCommand())
        {
            sperre.Transaction = fremdeTransaktion;
            sperre.CommandText = $"SELECT Version FROM dbo.Aufgabe WITH (UPDLOCK, ROWLOCK) WHERE Id = '{welt.B}';";
            await sperre.ExecuteScalarAsync();
        }

        // Zwischen Vorfilter und Sperre wird A unziehbar (20 Zuständige): A wird nach der ersten Sperre verworfen, B (gehalten) übersprungen, C genommen.
        var haken = new Zughaken(NachDemVorfilter: Aufgabensperrmacher(welt));
        var zeit = System.Diagnostics.Stopwatch.StartNew();

        var ergebnis = await welt.ZiehtAsync(welt.Welt.Entw, "Zu erledigen", null, "lauf-7", haken: haken);

        Assert.That(zeit.Elapsed, Is.LessThan(TimeSpan.FromSeconds(5)), "kein Warten auf die gehaltene Zeile");
        Assert.That(((Ziehergebnis.Gezogen)ergebnis).Aufgabe, Is.EqualTo(welt.C));
        await fremdeTransaktion.RollbackAsync();
    }

    [Test]
    public async Task G4_Eine_Karte_mit_20_Zustaendigen_ohne_den_Aufrufer_wird_vom_Vorfilter_uebersprungen_ohne_Aufgabensperre_und_ohne_Schloss()
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        await welt.Welt.Lese.GibZustaendigeAsync(welt.A, 20);
        var gesperrt = new List<int>();
        var haken = new Zughaken(NachDerAufgabensperre: (nummer, _) =>
        {
            gesperrt.Add(nummer);
            return Task.CompletedTask;
        });

        var ergebnis = (Ziehergebnis.Gezogen)await welt.ZiehtAsync(welt.Welt.Entw, "Zu erledigen", null, "lauf-7", haken: haken);

        Assert.That(ergebnis.Aufgabe, Is.EqualTo(welt.B));
        Assert.That(gesperrt, Is.EqualTo(new[] { 1 }), "nur B wurde gesperrt");
        Assert.That(ergebnis.Kandidaten, Is.EqualTo(1));
        Assert.That(await welt.ZustaendigeAsync(welt.A), Is.EqualTo(20));
    }

    [Test]
    public async Task G1_Die_Zahl_der_Befehle_haengt_nicht_von_der_Zahl_unziehbarer_Karten_vorn_ab()
    {
        var mit0 = await BefehleMitUnziehbarenAsync(0);
        var mit10 = await BefehleMitUnziehbarenAsync(10);
        var mit40 = await BefehleMitUnziehbarenAsync(40);

        Assert.That(mit10, Is.EqualTo(mit0));
        Assert.That(mit40, Is.EqualTo(mit0));
    }

    private static async Task<long> BefehleMitUnziehbarenAsync(int unziehbar)
    {
        await using var welt = await Ziehwelt.AnlegenAsync();
        var karten = new List<Guid>();
        for (var i = 0; i < unziehbar; i++)
        {
            karten.Add(await welt.Welt.Lese.LegeAnAsync(welt.Welt.Lese.Entwicklung, "U" + i, "Erledigt"));
        }

        foreach (var karte in karten)
        {
            await welt.Welt.Lese.GibZustaendigeAsync(karte, 20);
        }

        await welt.OrdneAsync([.. karten, welt.A, welt.B, welt.C]);
        using var befehle = new Befehlszaehler(welt.Welt.Verbindung);
        var vorher = befehle.Stand;

        var ergebnis = (Ziehergebnis.Gezogen)await welt.ZiehtAsync(welt.Welt.Entw, "Zu erledigen", null, "lauf-7");

        Assert.That(ergebnis.Aufgabe, Is.EqualTo(welt.A));
        return befehle.Stand - vorher;
    }

    // Macht Karte A (die erste) nach dem Vorfilter unziehbar: 20 Zuständige, ohne dass die Boardsperre berührt wird.
    private static Func<CancellationToken, Task> Aufgabensperrmacher(Ziehwelt welt)
    {
        var einmal = false;
        return async _ =>
        {
            if (einmal)
            {
                return;
            }

            einmal = true;
            await welt.Welt.Lese.GibZustaendigeAsync(welt.A, 20);
        };
    }
}
