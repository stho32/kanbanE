using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anmelden;
using KanbanE.BL.Benutzer.Bremse;
using KanbanE.BL.Benutzer.Neusetzen;
using KanbanE.BL.Benutzerverwaltung.Passwortsetzen;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Benutzerverwaltung;

// Gegeben für „Passwort neu setzen“ (R00036): Superadmin sa, jb mit eigenem Passwort und zwei Sitzungen, mi mit einer Sitzung.
internal sealed class Passwortsetzfall
{
    public const string EigenesVonJb = "jb-eigenes-passwort-4711";
    public const string PasswortVonMi = "mi-passwort-0815";
    public const string PasswortVonSa = "sa-passwort-2026-x";
    public static readonly DateTimeOffset Beginn = new(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);

    private Passwortsetzfall(Testdatenbank datenbank, BenutzerRepository repository, int sa, int jb, int mi)
    {
        Datenbank = datenbank;
        Repository = repository;
        Sa = sa;
        Jb = jb;
        Mi = mi;
    }

    public Testdatenbank Datenbank { get; }

    public BenutzerRepository Repository { get; }

    public int Sa { get; }

    public int Jb { get; }

    public int Mi { get; }

    public GestellteUhr Uhr { get; } = new(Beginn);

    public Passwort Verfahren { get; } = new(new Zufall());

    public AngemeldeterBenutzer AlsSuperadmin => new(Sa, "superadmin", "sa", true, "idhash-sa", false, null, Zugangsart.Sitzung);

    public AngemeldeterBenutzer AlsMi => new(Mi, "mi", "mi", false, "idhash-mi", false, null, Zugangsart.Sitzung);

    public static async Task<Passwortsetzfall> GegebenAsync(Testdatenbank datenbank)
    {
        var repository = new BenutzerRepository(datenbank.Verbindungszeichenfolge);
        var verfahren = new Passwort(new Zufall());
        var sa = await LegeAnAsync(datenbank, "sa", "Superadmin", "superadmin", verfahren.Hashe(PasswortVonSa), istSuperadmin: true);
        var jb = await LegeAnAsync(datenbank, "jb", "Jonas Bauer", "jb", verfahren.Hashe(EigenesVonJb), istSuperadmin: false);
        var mi = await LegeAnAsync(datenbank, "mi", "Mitarbeiterin", "mi", verfahren.Hashe(PasswortVonMi), istSuperadmin: false);
        var fall = new Passwortsetzfall(datenbank, repository, sa, jb, mi);
        await fall.OeffneSitzungAsync(jb);
        await fall.OeffneSitzungAsync(jb);
        await fall.OeffneSitzungAsync(mi);
        return fall;
    }

    public PasswortSetzen PasswortSetzen(IPasswortverfahren verfahren, Fehlversuchsbremse bremse, IPasswortsetzRepository? repository = null)
    {
        var gewaehlt = repository;
        if (gewaehlt is null)
        {
            gewaehlt = Repository;
        }

        return new PasswortSetzen(gewaehlt, verfahren, bremse, Uhr);
    }

    public Anmeldung Anmeldung(Fehlversuchsbremse bremse, IBenutzerRepository? repository = null)
    {
        IBenutzerRepository gewaehlt = Repository;
        if (repository is not null)
        {
            gewaehlt = repository;
        }

        return new Anmeldung(gewaehlt, Verfahren, Verfahren.ErzeugeScheinhash(), new Zufall(), Uhr, bremse,
            new BL.Benutzer.Pruefplatz.Pruefplatz(2, Uhr));
    }

    public Task<string> HashVonAsync(int id) => LiesTextAsync($"SELECT PasswortHash FROM dbo.Benutzer WHERE Id = {id}");

    public Task<int> PflichtVonAsync(int id) =>
        Testhilfen.Datenbank.ZaehleAsync(Datenbank.Verbindungszeichenfolge, $"SELECT CAST(MussPasswortAendern AS INT) FROM dbo.Benutzer WHERE Id = {id}");

    public Task<int> SitzungenVonAsync(int id) =>
        Testhilfen.Datenbank.ZaehleAsync(Datenbank.Verbindungszeichenfolge, $"SELECT COUNT(*) FROM dbo.Sitzung WHERE BenutzerId = {id}");

    // Der Zustand „gelöscht“ ist die gesetzte Löschzeit (ADR-0043); das Ereignis des Löschens zählt hier nicht mit.
    public Task LoescheAsync(int id) =>
        Testhilfen.Datenbank.FuehreAusAsync(Datenbank.Verbindungszeichenfolge,
            $"UPDATE dbo.Benutzer SET GeloeschtAm = '2026-12-02T09:00:00+00:00' WHERE Id = {id}");

    public Task<int> EreigniszeilenAsync() =>
        Testhilfen.Datenbank.ZaehleAsync(Datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.BenutzerEreignis");

    public Task<string> AlleHashesAsync() =>
        LiesTextAsync("SELECT STRING_AGG(CONCAT(Id, ':', PasswortHash, ':', CAST(MussPasswortAendern AS INT)), ',') WITHIN GROUP (ORDER BY Id) FROM dbo.Benutzer");

    public Task<string> AlleSitzungenAsync() =>
        LiesTextAsync("SELECT ISNULL(STRING_AGG(IdHash, ',') WITHIN GROUP (ORDER BY IdHash), '') FROM dbo.Sitzung");

    private async Task OeffneSitzungAsync(int id)
    {
        var hash = new Passworthash(await HashVonAsync(id));
        var sitzung = Sitzungswert.StelleAus(new Zufall().Bytes(Sitzungswert.ZufallInByte), Beginn);
        var angelegt = await Repository.TauscheSitzungAsync(id, hash, sitzung, null, default);
        Assert.That(angelegt, Is.True);
    }

    private async Task<string> LiesTextAsync(string sql) =>
        (string)(await Testhilfen.Datenbank.LiesWertAsync(Datenbank.Verbindungszeichenfolge, sql))!;

    private static async Task<int> LegeAnAsync(Testdatenbank datenbank, string kuerzel, string name, string anmeldename, Passworthash hash,
        bool istSuperadmin)
    {
        var superadmin = 0;
        if (istSuperadmin)
        {
            superadmin = 1;
        }

        await Testhilfen.Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, $"""
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 VALUES (N'{kuerzel}', N'{name}', 1, SYSDATETIMEOFFSET());

            INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
                 VALUES (SCOPE_IDENTITY(), N'{anmeldename}', '{hash.Wert}', {superadmin}, 0, SYSDATETIMEOFFSET());
            """);
        return (int)(await Testhilfen.Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge,
            $"SELECT Id FROM dbo.Benutzer WHERE Anmeldename = N'{anmeldename}'"))!;
    }
}
