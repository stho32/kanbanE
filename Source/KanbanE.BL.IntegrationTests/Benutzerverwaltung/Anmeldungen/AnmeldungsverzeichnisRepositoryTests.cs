using KanbanE.BL.Benutzerverwaltung;
using KanbanE.BL.Benutzerverwaltung.Anmeldungen;
using KanbanE.BL.IntegrationTests.Personen.Verzeichnis;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Benutzerverwaltung.Anmeldungen;

// B0911: die Anmeldungen der Personen einer Seite, je PersonId, in einer Abfrage unabhängig von der Seitengröße (Angriffsmatrix I0233 R4, R5, V3).
[TestFixture]
public class AnmeldungsverzeichnisRepositoryTests
{
    [Test]
    public async Task Wenn_die_personen_der_sechs_gelesen_werden_dann_tragen_nur_die_vier_mit_benutzer_ihre_anmeldung_samt_zustand()
    {
        await using var datenbank = await Personenbestand.MitDenSechsPersonenUndIhrenAnmeldungenAsync();
        var personIds = await PersonIdsAsync(datenbank.Verbindungszeichenfolge);
        var repository = new AnmeldungsverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        var gelesen = await repository.LiesAsync(personIds.Values.ToList(), CancellationToken.None);

        Assert.That(gelesen.Anzahl, Is.EqualTo(4));
        var erwartet = new Dictionary<string, (string Anmeldename, string Zustand, bool IstSuperadmin)>
        {
            ["sa"] = ("superadmin", Benutzerzustand.Aktiv, true), ["mi"] = ("mi", Benutzerzustand.Aktiv, false),
            ["jb"] = ("jbauer", Benutzerzustand.MussPasswortAendern, false), ["al"] = ("alind", Benutzerzustand.Geloescht, false)
        };
        foreach (var (kuerzel, soll) in erwartet)
        {
            var daten = gelesen.Von(personIds[kuerzel]);
            Assert.That(daten, Is.Not.Null, kuerzel);
            Assert.That((daten!.Anmeldename, daten.Zustand, daten.IstSuperadmin), Is.EqualTo(soll), kuerzel);
            Assert.That(daten.AngelegtAm, Is.GreaterThan(DateTimeOffset.UtcNow.AddHours(-1)), kuerzel);
        }

        Assert.That(gelesen.Von(personIds["pk"]), Is.Null, "Mensch ohne Benutzer");
        Assert.That(gelesen.Von(personIds["entw"]), Is.Null, "Agent");
    }

    // B0931: die Kennung des Benutzers kommt aus derselben Abfrage wie der Zustand und führt nur die Gelöschten der Seite zu ihren verwaisten Boards.
    [Test]
    public async Task Wenn_die_personen_der_sechs_gelesen_werden_dann_nennt_die_seite_nur_den_geloeschten_benutzer_von_al_mit_seiner_kennung()
    {
        await using var datenbank = await Personenbestand.MitDenSechsPersonenUndIhrenAnmeldungenAsync();
        var personIds = await PersonIdsAsync(datenbank.Verbindungszeichenfolge);
        var repository = new AnmeldungsverzeichnisRepository(datenbank.Verbindungszeichenfolge);
        var benutzerIdVonAl = await BenutzerIdAsync(datenbank.Verbindungszeichenfolge, "alind");

        var gelesen = await repository.LiesAsync(personIds.Values.ToList(), CancellationToken.None);

        Assert.That(gelesen.GeloeschteBenutzerIds, Is.EqualTo(new[] { benutzerIdVonAl }), "al ist gelöscht, sa, mi und jb nicht");
        Assert.That(gelesen.GeloeschteBenutzerIdVon(personIds["al"]), Is.EqualTo(benutzerIdVonAl));
        foreach (var kuerzel in new[] { "sa", "mi", "jb", "pk", "entw" })
        {
            Assert.That(gelesen.GeloeschteBenutzerIdVon(personIds[kuerzel]), Is.Null, kuerzel);
        }

        Assert.That(gelesen.Lesezaehlung.Abfragen, Is.EqualTo(1), "die Kennung kostet keine zweite Abfrage");
    }

    [TestCase(1)]
    [TestCase(40)]
    [TestCase(100)]
    public async Task Wenn_1_40_oder_100_personen_gelesen_werden_dann_ist_es_eine_abfrage_und_jede_nur_einmal(int anzahl)
    {
        await using var datenbank = await Personenbestand.MitSaUndMiAsync();
        await Personenbestand.LegeAnAsync(datenbank, Enumerable.Range(1, 100).Select(nummer => new Bestandsperson($"x{nummer}", $"Person {nummer}", Personenbestand.Mensch,
            $"anmeldung{nummer}")));
        var personIds = (await PersonIdsAsync(datenbank.Verbindungszeichenfolge)).Values.Take(anzahl).ToList();
        var repository = new AnmeldungsverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        var gelesen = await repository.LiesAsync(personIds, CancellationToken.None);

        Assert.That(gelesen.Anzahl, Is.EqualTo(anzahl));
        Assert.That(gelesen.Lesezaehlung.Abfragen, Is.EqualTo(1), "keine Abfrage je Zeile");
        Assert.That(gelesen.Lesezaehlung.GelieferteZeilen, Is.EqualTo(anzahl));
    }

    [Test]
    public async Task Wenn_unbekannte_oder_keine_kennungen_gelesen_werden_dann_ist_das_ergebnis_leer_und_ohne_abfrage_bei_keiner_kennung()
    {
        await using var datenbank = await Personenbestand.MitDenSechsPersonenUndIhrenAnmeldungenAsync();
        var repository = new AnmeldungsverzeichnisRepository(datenbank.Verbindungszeichenfolge);

        var unbekannte = await repository.LiesAsync([int.MaxValue, -1, 0], CancellationToken.None);
        var keine = await repository.LiesAsync([], CancellationToken.None);

        Assert.That((unbekannte.Anzahl, unbekannte.Lesezaehlung.Abfragen), Is.EqualTo((0, 1)));
        Assert.That((keine.Anzahl, keine.Lesezaehlung.Abfragen), Is.EqualTo((0, 0)), "ohne Kennung gibt es nichts zu fragen");
    }

    private static async Task<int> BenutzerIdAsync(string verbindungszeichenfolge, string anmeldename)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "SELECT Id FROM dbo.Benutzer WHERE Anmeldename = @Anmeldename;";
        befehl.Parameters.AddWithValue("@Anmeldename", anmeldename);
        return (int)(await befehl.ExecuteScalarAsync())!;
    }

    private static async Task<Dictionary<string, int>> PersonIdsAsync(string verbindungszeichenfolge)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "SELECT Kuerzel, Id FROM dbo.Person ORDER BY Id;";
        await using var leser = await befehl.ExecuteReaderAsync();
        var ids = new Dictionary<string, int>();
        while (await leser.ReadAsync())
        {
            ids[leser.GetString(0)] = leser.GetInt32(1);
        }

        return ids;
    }
}
