using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Abhaengigkeiten;

// B1784 (R00166, ADR-0120 Entscheidung 1 Festlegung A, Migration 0057; Angriffsmatrix I0109 Z26, W19): zwei Tabellen mit den Regeln ihrer Art im Schema,
// die Reihenfolge der ungerichteten Kante ordnet SQL Server, die Wächterzeile gibt es genau einmal.
[TestFixture]
public sealed class AbhaengigkeitMigrationTests
{
    private const string OrdneUndFuegeEin = """
        INSERT INTO dbo.AufgabeVerwandt (NiedrigId, HochId)
             SELECT CASE WHEN @A < @B THEN @A ELSE @B END,
                    CASE WHEN @A < @B THEN @B ELSE @A END;
        """;

    [Test]
    public async Task Braucht_nimmt_die_Kante_einmal_an_ein_zweites_Mal_und_die_Selbstkante_nie()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var aufgaben = await welt.Welt.PlatziereVieleAsync(welt.Entwicklung, "Zu erledigen", 2);
        var (eins, zwei) = (aufgaben[0], aufgaben[1]);

        await FuegeBrauchtEinAsync(welt.Welt.Verbindung, eins, zwei);
        var doppelt = Assert.ThrowsAsync<SqlException>(() => FuegeBrauchtEinAsync(welt.Welt.Verbindung, eins, zwei));
        var selbst = Assert.ThrowsAsync<SqlException>(() => FuegeBrauchtEinAsync(welt.Welt.Verbindung, eins, eins));

        Assert.That(doppelt!.Number, Is.EqualTo(2627), "Primärschlüssel über beide Spalten");
        Assert.That(selbst!.Number, Is.EqualTo(547), "CHECK AufgabeId <> VorgaengerId");
        Assert.That(await Datenbank.ZaehleAsync(welt.Welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeBraucht;"), Is.EqualTo(1));
        await FuegeBrauchtEinAsync(welt.Welt.Verbindung, zwei, eins);
        Assert.That(await Datenbank.ZaehleAsync(welt.Welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeBraucht;"), Is.EqualTo(2), "die Gegenkante ist eine andere Zeile (Kreisfreiheit prüft der Stapel, nicht das Schema)");
    }

    [Test]
    public async Task Verwandt_haelt_nur_Niedrig_vor_Hoch_in_der_Ordnung_von_SQL_Server_und_100_Paare_laufen_in_beiden_Richtungen_rund()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var aufgaben = await welt.Welt.PlatziereVieleAsync(welt.Entwicklung, "Zu erledigen", 30);
        var paare = ZufaelligeEinzelpaare(aufgaben, 100);

        var widersprechenDerDotNetOrdnung = 0;
        foreach (var (a, b) in paare)
        {
            var vorwaerts = await OrdneUndFuegeEinAsync(welt.Welt.Verbindung, a, b);
            Assert.That(vorwaerts, Is.EqualTo(1), $"{a} / {b}");
            var rueckwaerts = await OrdneUndFuegeEinAsync(welt.Welt.Verbindung, b, a, erwartetDoppelt: true);
            Assert.That(rueckwaerts, Is.EqualTo(2627), "dieselbe Zeile von der anderen Seite: Primärschlüssel, keine zweite Zeile und kein CHECK-Fehler");
            if (a.CompareTo(b) < 0 != (await SqlKleinerAlsAsync(welt.Welt.Verbindung, a, b)))
            {
                widersprechenDerDotNetOrdnung++;
            }
        }

        Assert.That(await Datenbank.ZaehleAsync(welt.Welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeVerwandt;"), Is.EqualTo(100));
        Assert.That(widersprechenDerDotNetOrdnung, Is.GreaterThan(0), "Positivkontrolle: SQL und .NET ordnen Guid verschieden, eine .NET-Ordnung (Mutant W19) würde den CHECK treffen");
        var falsch = await Datenbank.ZaehleAsync(welt.Welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeVerwandt WHERE NiedrigId >= HochId;");
        Assert.That(falsch, Is.Zero);
    }

    [Test]
    public async Task Verwandt_in_der_falschen_Reihenfolge_und_zu_sich_selbst_scheitert_am_CHECK()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var aufgaben = await welt.Welt.PlatziereVieleAsync(welt.Entwicklung, "Zu erledigen", 2);
        var (niedrig, hoch) = await GeordnetAsync(welt.Welt.Verbindung, aufgaben[0], aufgaben[1]);

        var verkehrt = Assert.ThrowsAsync<SqlException>(() => FuehreAusAsync(welt.Welt.Verbindung,
            "INSERT INTO dbo.AufgabeVerwandt (NiedrigId, HochId) VALUES (@A, @B);", hoch, niedrig));
        var selbst = Assert.ThrowsAsync<SqlException>(() => FuehreAusAsync(welt.Welt.Verbindung,
            "INSERT INTO dbo.AufgabeVerwandt (NiedrigId, HochId) VALUES (@A, @B);", niedrig, niedrig));

        Assert.That(verkehrt!.Number, Is.EqualTo(547));
        Assert.That(selbst!.Number, Is.EqualTo(547));
    }

    [Test]
    public async Task Eine_Aufgabe_mit_Kante_zu_loeschen_scheitert_ohne_Kaskade_mit_547_in_beiden_Tabellen_und_beiden_Richtungen()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var aufgaben = await welt.Welt.PlatziereVieleAsync(welt.Entwicklung, "Zu erledigen", 4);
        await FuegeBrauchtEinAsync(welt.Welt.Verbindung, aufgaben[0], aufgaben[1]);
        await OrdneUndFuegeEinAsync(welt.Welt.Verbindung, aufgaben[2], aufgaben[3]);
        await Datenbank.FuehreAusAsync(welt.Welt.Verbindung, "DELETE FROM dbo.Platz;");

        foreach (var aufgabe in aufgaben)
        {
            var fehler = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(welt.Welt.Verbindung, $"DELETE FROM dbo.Aufgabe WHERE Id = '{aufgabe}';"));
            Assert.That(fehler!.Number, Is.EqualTo(547), aufgabe.ToString());
        }

        Assert.That(await Datenbank.ZaehleAsync(welt.Welt.Verbindung, "SELECT COUNT(*) FROM dbo.Aufgabe;"), Is.EqualTo(4));
    }

    [Test]
    public async Task Die_Waechterzeile_steht_genau_einmal_und_ein_zweites_Einfuegen_scheitert()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();

        Assert.That(await Datenbank.ZaehleAsync(welt.Welt.Verbindung, "SELECT COUNT(*) FROM dbo.AbhaengigkeitSperre WHERE Id = 1;"), Is.EqualTo(1));
        var zweite = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(welt.Welt.Verbindung, "INSERT INTO dbo.AbhaengigkeitSperre (Id) VALUES (1);"));
        var andere = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(welt.Welt.Verbindung, "INSERT INTO dbo.AbhaengigkeitSperre (Id) VALUES (2);"));

        Assert.That(zweite!.Number, Is.EqualTo(2627));
        Assert.That(andere!.Number, Is.EqualTo(547), "nur die Zeile 1 gilt");
        Assert.That(await Datenbank.ZaehleAsync(welt.Welt.Verbindung, "SELECT COUNT(*) FROM dbo.AbhaengigkeitSperre;"), Is.EqualTo(1));
    }

    [Test]
    public async Task Ein_zweiter_Lauf_der_Migration_aendert_nichts()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var aufgaben = await welt.Welt.PlatziereVieleAsync(welt.Entwicklung, "Zu erledigen", 2);
        await FuegeBrauchtEinAsync(welt.Welt.Verbindung, aufgaben[0], aufgaben[1]);
        var migration = Migration0057();
        var vorher = await ZaehleAllesAsync(welt.Welt.Verbindung);

        await Datenbank.FuehreAusAsync(welt.Welt.Verbindung, migration.Sql);

        Assert.That(await ZaehleAllesAsync(welt.Welt.Verbindung), Is.EqualTo(vorher));
        Assert.That(vorher, Is.EqualTo("1|0|1"), "eine Kante braucht, keine verwandt, eine Wächterzeile");
    }

    private static Migration Migration0057()
    {
        foreach (var migration in new MigrationenAusRessourcen().Lesen())
        {
            if (migration.Name.StartsWith("0057_aufgabe_abhaengigkeiten", StringComparison.Ordinal))
            {
                return migration;
            }
        }

        throw new InvalidOperationException("Die Migration 0057_aufgabe_abhaengigkeiten fehlt.");
    }

    private static async Task<string> ZaehleAllesAsync(string verbindung) =>
        (string)(await Datenbank.LiesWertAsync(verbindung, """
            SELECT CONCAT((SELECT COUNT(*) FROM dbo.AufgabeBraucht), '|', (SELECT COUNT(*) FROM dbo.AufgabeVerwandt), '|', (SELECT COUNT(*) FROM dbo.AbhaengigkeitSperre));
            """))!;

    private static List<(Guid, Guid)> ZufaelligeEinzelpaare(IReadOnlyList<Guid> aufgaben, int anzahl)
    {
        var zufall = new Random(1109);
        var gesehen = new HashSet<(int, int)>();
        var paare = new List<(Guid, Guid)>();
        while (paare.Count < anzahl)
        {
            var links = zufall.Next(aufgaben.Count);
            var rechts = zufall.Next(aufgaben.Count);
            var istNeu = links != rechts && gesehen.Add((Math.Min(links, rechts), Math.Max(links, rechts)));
            if (istNeu)
            {
                paare.Add((aufgaben[links], aufgaben[rechts]));
            }
        }

        return paare;
    }

    private static Task FuegeBrauchtEinAsync(string verbindung, Guid aufgabe, Guid vorgaenger) =>
        FuehreAusAsync(verbindung, "INSERT INTO dbo.AufgabeBraucht (AufgabeId, VorgaengerId) VALUES (@A, @B);", aufgabe, vorgaenger);

    // 1 = eingefügt, sonst die SQL-Fehlernummer.
    private static async Task<int> OrdneUndFuegeEinAsync(string verbindung, Guid a, Guid b, bool erwartetDoppelt = false)
    {
        try
        {
            await FuehreAusAsync(verbindung, OrdneUndFuegeEin, a, b);
            return 1;
        }
        catch (SqlException fehler) when (erwartetDoppelt)
        {
            return fehler.Number;
        }
    }

    private static async Task<bool> SqlKleinerAlsAsync(string verbindung, Guid a, Guid b) =>
        (bool)(await Datenbank.LiesWertAsync(verbindung, $"SELECT CAST(CASE WHEN CAST('{a}' AS UNIQUEIDENTIFIER) < CAST('{b}' AS UNIQUEIDENTIFIER) THEN 1 ELSE 0 END AS BIT);"))!;

    private static async Task<(Guid Niedrig, Guid Hoch)> GeordnetAsync(string verbindung, Guid a, Guid b)
    {
        var aKleiner = await SqlKleinerAlsAsync(verbindung, a, b);
        return aKleiner ? (a, b) : (b, a);
    }

    private static async Task FuehreAusAsync(string verbindung, string sql, Guid a, Guid b)
    {
        await using var sqlVerbindung = new SqlConnection(verbindung);
        await sqlVerbindung.OpenAsync();
        await using var befehl = sqlVerbindung.CreateCommand();
        befehl.CommandText = sql;
        befehl.Parameters.AddWithValue("@A", a);
        befehl.Parameters.AddWithValue("@B", b);
        await befehl.ExecuteNonQueryAsync();
    }
}
