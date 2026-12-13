using KanbanE.BL.Boards.Spalten;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards.Spalten;

// Schemawächter des Registers „Spaltenverweise“ (ADR-0078 Entscheidung 5, R00117 F0080): jede Tabelle mit einem Fremdschlüssel auf dbo.Spalte oder einer Spalte
// „…SpalteId“ steht im Register (Zählanweisung beim Entfernen) oder als „anhängend“ mit Grund. Wer I0076, I0080 oder I0081 baut, trägt seinen Verweis ein.
[TestFixture]
public sealed class SpaltenverweiseTests
{
    [Test]
    public async Task Wenn_die_Datenbank_migriert_ist_dann_ist_jeder_Spaltenverweis_im_Register_oder_als_anhaengend_begruendet()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();

        var befunde = await BefundeAsync(datenbank.Verbindungszeichenfolge);

        Assert.That(befunde, Is.Empty, string.Join(Environment.NewLine, befunde));
        Assert.That(Spaltenverweise.Bestand.Select(eintrag => eintrag.Tabelle), Is.EquivalentTo(new[] { "dbo.Platz", "dbo.BoardBerichtsbasis" }),
            "Positivkontrolle: heute zeigen dbo.Platz (Karten) und dbo.BoardBerichtsbasis (Einstellung „Erledigt heißt“) auf die Spalte");
        Assert.That(Spaltenverweise.Anhaengend.Keys, Is.EquivalentTo(new[] { "dbo.Spaltenwechsel" }));
    }

    [Test]
    public async Task Wenn_eine_Tabelle_auf_die_Spalte_zeigt_ohne_Eintrag_dann_ist_der_Waechter_rot()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await Datenbank.FuehreAusAsync(verbindung, """
            CREATE TABLE dbo.EinstellungProbe (Id INT PRIMARY KEY, Ziel INT NOT NULL REFERENCES dbo.Spalte (Id));
            CREATE TABLE dbo.OhneFremdschluesselProbe (ErledigtSpalteId INT NULL);
            CREATE TABLE dbo.NichtsProbe (Id INT PRIMARY KEY);
            """);

        var befunde = await BefundeAsync(verbindung);

        Assert.That(befunde, Is.EquivalentTo(new[]
        {
            "dbo.EinstellungProbe: Eintrag in Spaltenverweise fehlt — Verweis eintragen oder als anhängend begründen",
            "dbo.OhneFremdschluesselProbe: Eintrag in Spaltenverweise fehlt — Verweis eintragen oder als anhängend begründen"
        }));
    }

    [Test]
    public async Task Wenn_ein_Eintrag_des_Registers_auf_keine_Tabelle_mit_Spaltenverweis_zeigt_dann_ist_der_Waechter_rot()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var verweise = Spaltenverweise.Bestand.Append(new Spaltenverweis("dbo.GibtEsNicht", "SELECT 0;", Verweisart.Einstellung)).ToList();
        var befunde = await BefundeAsync(datenbank.Verbindungszeichenfolge, verweise);

        Assert.That(befunde, Is.EqualTo(new[] { "dbo.GibtEsNicht: steht im Register, hat aber keinen Spaltenverweis im Schema" }));
    }

    private static Task<string[]> BefundeAsync(string verbindung) => BefundeAsync(verbindung, Spaltenverweise.Bestand);

    private static async Task<string[]> BefundeAsync(string verbindung, IReadOnlyList<Spaltenverweis> register)
    {
        var tabellenMitVerweis = await TabellenMitSpaltenverweisAsync(verbindung);
        var eingetragen = register.Select(eintrag => eintrag.Tabelle).Concat(Spaltenverweise.Anhaengend.Keys).ToHashSet(StringComparer.Ordinal);
        var befunde = tabellenMitVerweis.Where(tabelle => !eingetragen.Contains(tabelle))
            .Select(tabelle => $"{tabelle}: Eintrag in Spaltenverweise fehlt — Verweis eintragen oder als anhängend begründen").ToList();
        befunde.AddRange(register.Select(eintrag => eintrag.Tabelle).Where(tabelle => !tabellenMitVerweis.Contains(tabelle))
            .Select(tabelle => $"{tabelle}: steht im Register, hat aber keinen Spaltenverweis im Schema"));
        return [.. befunde];
    }

    private static async Task<HashSet<string>> TabellenMitSpaltenverweisAsync(string verbindung)
    {
        var text = (string?)await Datenbank.LiesWertAsync(verbindung, """
            SELECT STRING_AGG(CAST(tabelle AS NVARCHAR(MAX)), N'|')
              FROM (SELECT DISTINCT CONCAT(N'dbo.', t.name) AS tabelle
                      FROM sys.tables t
                      LEFT JOIN sys.foreign_keys f ON f.parent_object_id = t.object_id
                                                  AND f.referenced_object_id = OBJECT_ID(N'dbo.Spalte')
                      LEFT JOIN sys.columns c ON c.object_id = t.object_id
                                             AND c.name LIKE N'%SpalteId'
                     WHERE t.name <> N'Spalte'
                       AND (f.object_id IS NOT NULL OR c.column_id IS NOT NULL)) verweise;
            """);
        return text is null ? [] : [.. text.Split('|')];
    }
}
