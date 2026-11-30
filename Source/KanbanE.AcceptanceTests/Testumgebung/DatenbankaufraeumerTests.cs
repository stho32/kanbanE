using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

[TestFixture]
[Category("Akzeptanz")]
// stil-check: C05 Der Aufräumer löscht alle Datenbanken des Laufs; keine andere Fixture darf dabei Datenbanken halten.
[NonParallelizable]
public sealed class DatenbankaufraeumerTests
{
    private static readonly Guid FremderLauf = Guid.Parse("1a2b3c4d-0000-0000-0000-000000000000");

    [Test]
    public async Task Wenn_der_lauf_endet_dann_loescht_der_aufraeumer_nur_die_eigene_datenbank()
    {
        await using var fremd = await Testdatenbank.AnlegenFuerLaufAsync(FremderLauf);
        await using var eigen = await Testdatenbank.AnlegenAsync();

        var fehler = Assert.ThrowsAsync<InvalidOperationException>(Datenbankaufraeumer.PruefeAufEigeneResteAsync);

        Assert.That(fehler.Message, Does.Contain(eigen.Name).And.Not.Contain(fremd.Name));
        var (_, datenbanken) = await Datenbankkatalog.LesenAsync();
        var namen = datenbanken.Select(eintrag => eintrag.Name).ToArray();
        Assert.That(namen, Does.Contain(fremd.Name).And.Not.Contain(eigen.Name));
    }

    [Test]
    public async Task Wenn_ein_anderer_aufraeumer_den_rest_gerade_loescht_dann_gilt_der_rest_als_aufgeraeumt()
    {
        await using var rest = await Testdatenbank.AnlegenFuerLaufAsync(FremderLauf);
        Func<string, Task> loeschenImWettlauf = async name =>
        {
            await Testdatenbank.LoeschenAsync(name);
            await ServerfehlerAusloesenAsync();
        };

        await Datenbankaufraeumer.LoescheResteAsync(
            [Eintrag(rest)], loeschenImWettlauf, Datenbankaufraeumer.StehtImKatalogAsync, TimeSpan.Zero);

        Assert.That(await Datenbankaufraeumer.StehtImKatalogAsync(rest.Name), Is.False);
    }

    [Test]
    public async Task Wenn_der_erste_versuch_fehlschlaegt_und_der_rest_bleibt_dann_loescht_der_zweite_versuch()
    {
        var versuche = 0;
        Func<string, Task> loeschenBeimZweitenMal = async name =>
        {
            versuche++;
            if (versuche == 1)
            {
                await ServerfehlerAusloesenAsync();
            }

            await Testdatenbank.LoeschenAsync(name);
        };
        await using var rest = await Testdatenbank.AnlegenFuerLaufAsync(FremderLauf);

        await Datenbankaufraeumer.LoescheResteAsync(
            [Eintrag(rest)], loeschenBeimZweitenMal, Datenbankaufraeumer.StehtImKatalogAsync, TimeSpan.Zero);

        Assert.That(versuche, Is.EqualTo(2));
        Assert.That(await Datenbankaufraeumer.StehtImKatalogAsync(rest.Name), Is.False);
    }

    [Test]
    public async Task Wenn_das_loeschen_dauerhaft_fehlschlaegt_dann_kommt_der_fehler_nach_fuenf_versuchen_an()
    {
        var versuche = 0;
        Func<string, Task> loeschenScheitertImmer = async _ =>
        {
            versuche++;
            await ServerfehlerAusloesenAsync();
        };
        await using var rest = await Testdatenbank.AnlegenFuerLaufAsync(FremderLauf);

        Assert.ThrowsAsync<SqlException>(() => Datenbankaufraeumer.LoescheResteAsync(
            [Eintrag(rest)], loeschenScheitertImmer, Datenbankaufraeumer.StehtImKatalogAsync, TimeSpan.Zero));

        Assert.That(versuche, Is.EqualTo(5));
        Assert.That(await Datenbankaufraeumer.StehtImKatalogAsync(rest.Name), Is.True);
    }

    private static TestdatenbankEintrag Eintrag(Testdatenbank datenbank) => new(datenbank.Name, DateTime.MinValue);

    private static async Task ServerfehlerAusloesenAsync()
    {
        await using var verbindung = new SqlConnection(SqlServerZugang.VerbindungszeichenfolgeOhneDatenbank());
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "RAISERROR('Löschen im Wettlauf gescheitert.', 16, 1);";
        await befehl.ExecuteNonQueryAsync();
    }
}
