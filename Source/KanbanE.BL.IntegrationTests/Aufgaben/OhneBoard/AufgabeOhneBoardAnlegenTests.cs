using KanbanE.BL.Aufgaben;
using KanbanE.BL.Aufgaben.OhneBoard;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Aufgaben.OhneBoard;

// B1598 (R00154 K4, K6, K14; Angriffsmatrix I0098 K1, V3, E1, E2, P2, P3, L3): der Interactor der Aufgabe ohne Board gegen SQL Server.
[TestFixture]
public sealed class AufgabeOhneBoardAnlegenTests
{
    private const string Titel = "Login reparieren";

    [Test]
    public async Task Wenn_mi_Login_reparieren_mit_Zustaendiger_mi_ohne_Board_anlegt_dann_entsteht_die_Aufgabe_mit_fester_GUID_ohne_Platz_Nummer_Zaehlerschritt_und_Meldung()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await welt.MiLegtAnAsync("Entwicklung");
        await LegeZaehlerprobeAnAsync(welt);
        var feste = Guid.NewGuid();

        var ergebnis = await Anlegen(welt, feste).AusfuehrenAsync(welt.Mi, new OhneBoardAnfrage("  " + Titel + "  ", ["mi"]));

        var angelegt = (OhneBoardAnlageergebnis.Angelegt)ergebnis;
        Assert.That(angelegt.Id, Is.EqualTo(feste));
        Assert.That(angelegt.Titel, Is.EqualTo(Titel), "der Titel ist getrimmt wie am Weg mit Board");
        Assert.That(Liste(angelegt.Zustaendige), Is.EqualTo(new[] { "mi" }));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"""
            SELECT CONCAT(a.Titel, '|', ISNULL(CAST(a.NummernkreisId AS VARCHAR(10)), 'ohne'), '|', ISNULL(CAST(a.Nummer AS VARCHAR(10)), 'ohne'), '|', p.Kuerzel)
              FROM dbo.Aufgabe           a
              JOIN dbo.AufgabeZustaendige z ON z.AufgabeId = a.Id
              JOIN dbo.Person            p ON p.Id = z.PersonId
             WHERE a.Id = '{feste}';
            """), Is.EqualTo("Login reparieren|ohne|ohne|mi"));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Platz;"), Is.EqualTo(0), "kein Platz");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Spaltenwechsel;"), Is.EqualTo(0), "kein Zugang");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.ZaehlerProbe;"), Is.EqualTo(0), "kein Zählerschritt, Zähler weiter 0");
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"""
            SELECT CONCAT(COUNT(*), '|', MAX(Art), '|', MAX(ISNULL(CAST(BoardId AS VARCHAR(10)), 'ohne')), '|', MAX(BenutzerId))
              FROM dbo.AufgabeEreignis
             WHERE AufgabeId = '{feste}';
            """), Is.EqualTo($"1|aufgabe.angelegt|ohne|{welt.Mi.Id}"));
    }

    [Test]
    public async Task Wenn_fuenf_Aufgaben_ohne_Board_angelegt_werden_dann_traegt_die_naechste_Anlage_auf_Entwicklung_die_Nummer_1()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await welt.MiLegtAnAsync("Entwicklung");
        var summeVorher = await LetzteSummeAsync(welt);

        for (var index = 0; index < 5; index++)
        {
            await Anlegen(welt, Guid.NewGuid()).AusfuehrenAsync(welt.Mi, new OhneBoardAnfrage($"Einfall {index}", null));
        }

        Assert.That(await LetzteSummeAsync(welt), Is.EqualTo(summeVorher), "Letzte jedes Kreises vor und nach den fünf gleich");
        var angelegt = await new AufgabeAnlegen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler(), Guid.NewGuid)
            .AusfuehrenAsync(welt.Mi, new Aufgabenanfrage(Titel, "entwicklung", ["mi"], null));
        Assert.That(((Aufgabenanlageergebnis.AufgabeAngelegt)angelegt).Aufgabe.Nummer, Is.EqualTo(1), "Positivkontrolle: die Anlage auf dem Board zählt genau einen Schritt");
        Assert.That(await LetzteSummeAsync(welt), Is.EqualTo(summeVorher + 1));
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase("a\0b")]
    [TestCase("a\nb")]
    [TestCase("a\r\nb")]
    [TestCase("a\tb")]
    [TestCase("a‮b")]
    public async Task Wenn_der_Titel_ungueltig_ist_dann_wird_er_abgelehnt_und_nichts_geschrieben(string titel)
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var vorher = await BestandAsync(welt);

        var ergebnis = await Anlegen(welt, Guid.NewGuid()).AusfuehrenAsync(welt.Mi, new OhneBoardAnfrage(titel, ["mi"]));

        Assert.That(ergebnis, Is.TypeOf<OhneBoardAnlageergebnis.TitelAbgelehnt>());
        Assert.That(await BestandAsync(welt), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_der_Titel_201_Codepunkte_lang_ist_dann_wird_er_abgelehnt_und_200_Codepunkte_auch_als_Emoji_gehen_durch()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var vorher = await BestandAsync(welt);

        var zuLang = await Anlegen(welt, Guid.NewGuid()).AusfuehrenAsync(welt.Mi, new OhneBoardAnfrage(new string('a', 201), null));
        var vorBestand = await BestandAsync(welt);
        var zweihundert = await Anlegen(welt, Guid.NewGuid()).AusfuehrenAsync(welt.Mi, new OhneBoardAnfrage(new string('a', 200), null));
        var emoji = await Anlegen(welt, Guid.NewGuid()).AusfuehrenAsync(welt.Mi, new OhneBoardAnfrage(string.Concat(Enumerable.Repeat("😀", 200)), null));

        Assert.That(zuLang, Is.TypeOf<OhneBoardAnlageergebnis.TitelAbgelehnt>());
        Assert.That(vorBestand, Is.EqualTo(vorher));
        Assert.That(zweihundert, Is.TypeOf<OhneBoardAnlageergebnis.Angelegt>(), "Kontrolle: 200 Codepunkte");
        Assert.That(emoji, Is.TypeOf<OhneBoardAnlageergebnis.Angelegt>(), "Kontrolle: 200 Emoji sind 200 Codepunkte, aber 400 UTF-16-Einheiten");
    }

    [Test]
    public async Task Wenn_die_Zustaendigen_ungueltig_unbekannt_oder_stillgelegt_sind_dann_wird_abgewiesen_und_nichts_geschrieben()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await Datenbank.FuehreAusAsync(welt.Verbindung, """
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm, StillgelegtAm)
                 VALUES (N'alt', N'Alt', 2, SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET()),
                        (N'entw', N'Entw', 2, SYSDATETIMEOFFSET(), NULL);
            """);
        var vorher = await BestandAsync(welt);
        var einundzwanzig = Enumerable.Range(1, 21).Select(nummer => $"k{nummer}").ToArray();

        var zuViele = await Anlegen(welt, Guid.NewGuid()).AusfuehrenAsync(welt.Mi, new OhneBoardAnfrage(Titel, einundzwanzig));
        var unbekannt = await Anlegen(welt, Guid.NewGuid()).AusfuehrenAsync(welt.Mi, new OhneBoardAnfrage(Titel, ["mi", "nix"]));
        var gross = await Anlegen(welt, Guid.NewGuid()).AusfuehrenAsync(welt.Mi, new OhneBoardAnfrage(Titel, ["MI"]));
        var stillgelegt = await Anlegen(welt, Guid.NewGuid()).AusfuehrenAsync(welt.Mi, new OhneBoardAnfrage(Titel, ["mi", "alt"]));
        var beides = await Anlegen(welt, Guid.NewGuid()).AusfuehrenAsync(welt.Mi, new OhneBoardAnfrage(Titel, ["alt", "nix"]));

        Assert.That(zuViele, Is.TypeOf<OhneBoardAnlageergebnis.ZustaendigeAbgelehnt>());
        Assert.That(Liste(((OhneBoardAnlageergebnis.UnbekannteZustaendige)unbekannt).Kuerzel), Is.EqualTo(new[] { "nix" }));
        Assert.That(Liste(((OhneBoardAnlageergebnis.UnbekannteZustaendige)gross).Kuerzel), Is.EqualTo(new[] { "MI" }), "Binärvergleich: MI ist nicht mi");
        Assert.That(Liste(((OhneBoardAnlageergebnis.StillgelegteZustaendige)stillgelegt).Kuerzel), Is.EqualTo(new[] { "alt" }));
        Assert.That(beides, Is.TypeOf<OhneBoardAnlageergebnis.UnbekannteZustaendige>(), "unbekannt vor stillgelegt");
        Assert.That(await BestandAsync(welt), Is.EqualTo(vorher), "in keinem Fall entsteht etwas");
        var doppelt = await Anlegen(welt, Guid.NewGuid()).AusfuehrenAsync(welt.Mi, new OhneBoardAnfrage(Titel, ["mi", "mi", "entw"]));
        var angelegt = (OhneBoardAnlageergebnis.Angelegt)doppelt;
        Assert.That(Liste(angelegt.Zustaendige), Is.EqualTo(new[] { "mi", "entw" }), "Doppel zählen einmal, Agenten dürfen zuständig sein");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.AufgabeZustaendige WHERE AufgabeId = '{angelegt.Id}';"), Is.EqualTo(2));
    }

    [Test]
    public async Task Wenn_die_Datenbank_beim_Schreiben_scheitert_dann_steht_nichts_in_Aufgabe_Zustaendigen_und_Ereignis()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await Datenbank.FuehreAusAsync(welt.Verbindung, """
            CREATE TRIGGER dbo.TR_Haken ON dbo.AufgabeEreignis AFTER INSERT
            AS
            BEGIN
                THROW 50098, N'Haken', 1;
            END;
            """);
        var vorher = await BestandAsync(welt);

        var fehler = Assert.ThrowsAsync<SqlException>(() => Anlegen(welt, Guid.NewGuid()).AusfuehrenAsync(welt.Mi, new OhneBoardAnfrage(Titel, ["mi"])));

        Assert.That(fehler!.Number, Is.EqualTo(50098));
        Assert.That(await BestandAsync(welt), Is.EqualTo(vorher), "eine Transaktion: Aufgabe, Zuständige und Ereignis sind zurückgerollt");
        await Datenbank.FuehreAusAsync(welt.Verbindung, "DROP TRIGGER dbo.TR_Haken;");
        Assert.That(await Anlegen(welt, Guid.NewGuid()).AusfuehrenAsync(welt.Mi, new OhneBoardAnfrage(Titel, ["mi"])), Is.TypeOf<OhneBoardAnlageergebnis.Angelegt>(),
            "Positivkontrolle: ohne den Haken gelingt derselbe Aufruf");
    }

    [Test]
    public async Task Wenn_20_Zustaendige_genannt_werden_dann_entstehen_20_Zeilen_in_einer_Transaktion()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var kuerzel = Enumerable.Range(1, 20).Select(nummer => $"k{nummer}").ToArray();
        await Datenbank.FuehreAusAsync(welt.Verbindung, "INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm) VALUES " +
            string.Join(", ", kuerzel.Select(eintrag => $"(N'{eintrag}', N'{eintrag}', 1, SYSDATETIMEOFFSET())")) + ";");

        var ergebnis = await Anlegen(welt, Guid.NewGuid()).AusfuehrenAsync(welt.Mi, new OhneBoardAnfrage(Titel, kuerzel));

        var angelegt = (OhneBoardAnlageergebnis.Angelegt)ergebnis;
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.AufgabeZustaendige WHERE AufgabeId = '{angelegt.Id}';"), Is.EqualTo(20));
    }

    private static AufgabeOhneBoardAnlegen Anlegen(Boardwelt welt, Guid kennung) => new(welt.Verbindung, welt.Uhr, () => kennung);

    private static async Task<string> BestandAsync(Boardwelt welt) => (string)(await Datenbank.LiesWertAsync(welt.Verbindung, """
        SELECT CONCAT((SELECT COUNT_BIG(*) FROM dbo.Aufgabe), '|', (SELECT COUNT_BIG(*) FROM dbo.AufgabeZustaendige), '|', (SELECT COUNT_BIG(*) FROM dbo.AufgabeEreignis), '|',
                      (SELECT COUNT_BIG(*) FROM dbo.Platz), '|', (SELECT SUM(Letzte) FROM dbo.Nummernkreis));
        """))!;

    private static async Task<long> LetzteSummeAsync(Boardwelt welt) =>
        (long)(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT CAST(ISNULL(SUM(Letzte), 0) AS BIGINT) FROM dbo.Nummernkreis;"))!;

    private static async Task LegeZaehlerprobeAnAsync(Boardwelt welt)
    {
        await Datenbank.FuehreAusAsync(welt.Verbindung, "CREATE TABLE dbo.ZaehlerProbe (Nr INT IDENTITY(1, 1) NOT NULL PRIMARY KEY);");
        await Datenbank.FuehreAusAsync(welt.Verbindung, """
            CREATE TRIGGER dbo.TR_ZaehlerProbe ON dbo.Nummernkreis AFTER UPDATE
            AS
            BEGIN
                SET NOCOUNT ON;
                INSERT INTO dbo.ZaehlerProbe DEFAULT VALUES;
            END;
            """);
    }

    private static string[] Liste(Kuerzelliste kuerzel)
    {
        var liste = new List<string>();
        foreach (var eintrag in kuerzel)
        {
            liste.Add(eintrag);
        }

        return liste.ToArray();
    }
}
