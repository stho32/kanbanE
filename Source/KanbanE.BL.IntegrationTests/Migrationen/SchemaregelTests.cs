using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;

namespace KanbanE.BL.IntegrationTests.Migrationen;

// B0504: Schemaregel als Architekturtest (R00044 Kriterium Schema, Angriffsmatrix I0196 D1–D6).
[TestFixture]
public sealed class SchemaregelTests
{
    [Test]
    public async Task Wenn_alle_Migrationen_eingespielt_sind_dann_meldet_die_Schemaregel_nur_die_befristeten_Ausnahmen()
    {
        await using var datenbank = await EingespielteDatenbankAsync();

        var befunde = await Schemaregel.BefundeAsync(datenbank.Verbindungszeichenfolge);
        var verstoesse = await Schemaregel.VerstoesseAsync(datenbank.Verbindungszeichenfolge);

        Assert.That(verstoesse, Is.Empty);
        Assert.That(befunde, Is.EqualTo(new[] { "pk-fachlich:Klassenvorgabe.Schluessel", "pk-fachlich:Signal.Schluessel" }));
    }

    [Test]
    public async Task Wenn_die_Datenbank_vor_der_Verweismigration_steht_dann_meldet_die_Regel_genau_vier_Befunde_ausserhalb_der_Ausnahmen()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        await Verweismigration.SpieleEinBisVorAsync(datenbank.Verbindungszeichenfolge);

        var verstoesse = await Schemaregel.VerstoesseAsync(datenbank.Verbindungszeichenfolge);

        Assert.That(verstoesse, Is.EqualTo(new[]
        {
            "fk-nicht-auf-pk:FK_AufgabeZustaendige_Person",
            "fk-spalte-fachlich:AufgabeZustaendige.Kuerzel",
            "pk-fachlich:Anwendung.Kuerzel",
            "pk-fachlich:AufgabeZustaendige.Kuerzel"
        }));
    }

    [TestCase("""
        CREATE TABLE dbo.ProbeWer (Id INT NOT NULL PRIMARY KEY, Wer NVARCHAR(8) NOT NULL);
        ALTER TABLE dbo.ProbeWer ADD CONSTRAINT FK_ProbeWer_Person FOREIGN KEY (Wer) REFERENCES dbo.Person (Kuerzel);
        """, "fk-nicht-auf-pk:FK_ProbeWer_Person")]
    [TestCase("""
        CREATE TABLE dbo.ProbeVerweis (Id INT NOT NULL PRIMARY KEY, PersonKuerzel INT NOT NULL);
        ALTER TABLE dbo.ProbeVerweis ADD CONSTRAINT FK_ProbeVerweis_Person FOREIGN KEY (PersonKuerzel) REFERENCES dbo.Person (Id);
        """, "fk-spalte-fachlich:ProbeVerweis.PersonKuerzel")]
    [TestCase("""
        CREATE TABLE dbo.ProbeKlein (Id INT NOT NULL PRIMARY KEY, personkuerzel INT NOT NULL);
        ALTER TABLE dbo.ProbeKlein ADD CONSTRAINT FK_ProbeKlein_Person FOREIGN KEY (personkuerzel) REFERENCES dbo.Person (Id);
        """, "fk-spalte-fachlich:ProbeKlein.personkuerzel")]
    [TestCase("""
        DECLARE @Loesche NVARCHAR(MAX) = N'';
         SELECT @Loesche += CONCAT(N'ALTER TABLE dbo.', QUOTENAME(OBJECT_NAME(parent_object_id)), N' DROP CONSTRAINT ', QUOTENAME(name), N';')
           FROM sys.foreign_keys
          WHERE referenced_object_id = OBJECT_ID(N'dbo.Board');
         SELECT @Loesche += CONCAT(N'ALTER TABLE dbo.Board DROP CONSTRAINT ', QUOTENAME(name), N';')
           FROM sys.key_constraints
          WHERE parent_object_id = OBJECT_ID(N'dbo.Board')
            AND type = 'PK';
           EXEC (@Loesche);
           EXEC (N'ALTER TABLE dbo.Board ADD CONSTRAINT PK_ProbeBoard PRIMARY KEY (Slug);');
        """, "pk-fachlich:Board.Slug")]
    [TestCase("""
        CREATE TABLE dbo.ProbeFoo (Schluessel VARCHAR(24) NOT NULL PRIMARY KEY);
        """, "pk-fachlich:ProbeFoo.Schluessel")]
    [TestCase("""
        ALTER TABLE dbo.Signal ADD Kuerzel VARCHAR(8) NOT NULL CONSTRAINT DF_ProbeSignal DEFAULT 'x';
        ALTER TABLE dbo.Signal DROP CONSTRAINT PK_Signal;
        ALTER TABLE dbo.Signal ADD CONSTRAINT PK_Signal PRIMARY KEY (Schluessel, Kuerzel);
        """, "pk-fachlich:Signal.Kuerzel")]
    [TestCase("""
        CREATE TABLE dbo.ProbeZiel (Code NVARCHAR(8) NOT NULL PRIMARY KEY);
        CREATE TABLE dbo.ProbeQuelle (Id INT NOT NULL PRIMARY KEY, Wer NVARCHAR(8) NOT NULL);
        ALTER TABLE dbo.ProbeQuelle ADD CONSTRAINT FK_ProbeQuelle_Ziel FOREIGN KEY (Wer) REFERENCES dbo.ProbeZiel (Code);
        """, "fk-ziel-fachlich:FK_ProbeQuelle_Ziel")]
    [TestCase("""
        EXEC sp_rename N'dbo.Signal.Schluessel', N'Code', N'COLUMN';
        """, "ausnahme-ohne-befund:pk-fachlich:Signal.Schluessel")]
    [TestCase("""
        ALTER TABLE dbo.Klassenvorgabe DROP CONSTRAINT PK_Klassenvorgabe;
        """, "ausnahme-ohne-befund:pk-fachlich:Klassenvorgabe.Schluessel")]
    public async Task Wenn_ein_Verweis_auf_einen_fachlichen_Schluessel_entsteht_oder_eine_Ausnahme_wegfaellt_dann_wird_die_Regel_rot(
        string aenderung, string erwarteterVerstoss)
    {
        await using var datenbank = await EingespielteDatenbankAsync();
        Assert.That(await Schemaregel.VerstoesseAsync(datenbank.Verbindungszeichenfolge), Is.Empty, "Positivkontrolle vor der Änderung");

        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, aenderung);

        var verstoesse = await Schemaregel.VerstoesseAsync(datenbank.Verbindungszeichenfolge);
        Assert.That(verstoesse, Is.EqualTo(new[] { erwarteterVerstoss }));
    }

    private static async Task<Testdatenbank> EingespielteDatenbankAsync()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        await new MigrationenEinspielen().EinspielenAsync(datenbank.Verbindungszeichenfolge, DateTimeOffset.UnixEpoch);
        return datenbank;
    }
}
