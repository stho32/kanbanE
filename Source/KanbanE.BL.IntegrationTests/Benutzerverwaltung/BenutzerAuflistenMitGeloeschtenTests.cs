using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Bremse;
using KanbanE.BL.Benutzer.Verzeichnis;
using KanbanE.BL.Benutzerverwaltung;
using KanbanE.BL.Benutzerverwaltung.Loeschen;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Rechte.Verwaltung;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;
using static KanbanE.BL.IntegrationTests.Boards.Rechte.Rechteproben;

namespace KanbanE.BL.IntegrationTests.Benutzerverwaltung;

// B0453, US-2: Gelöschte stehen unten, mit Löschzeit und den Boards, die durch das Löschen verwaist und noch ohne Administrator sind.
[TestFixture]
public sealed class BenutzerAuflistenMitGeloeschtenTests
{
    private static readonly DateTimeOffset Zehn = new(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task Wenn_jb_geloescht_ist_dann_zeigt_Seite_2_ihn_zuletzt_mit_Altsystem_bis_ab_Administrator_ist()
    {
        await using var datenbank = await BenutzerRepositoryTests.LeereDatenbankAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        var uhr = new GestellteUhr(Zehn);
        var sa = await LegeBenutzerAnAsync(verbindung, "sa", "Superadmin", true);
        var jb = await LegeBenutzerAnAsync(verbindung, "jb", "Jonas Bauer", false);
        await LegeBenutzerAnAsync(verbindung, "ab", "Nutzer 01", false);
        for (var nummer = 2; nummer <= 43; nummer++)
        {
            await LegeBenutzerAnAsync(verbindung, $"n{nummer:00}", $"Nutzer {nummer:00}", false);
        }

        await new BoardAnlegen(verbindung, uhr, new LeererEreignisverteiler()).AusfuehrenAsync(jb, "Altsystem");
        uhr.Jetzt = Zehn.AddHours(1);
        Assert.That(await new BenutzerLoeschen(verbindung, uhr, new LeererEreignisverteiler(), new Fehlversuchsbremse(uhr)).LoescheAsync(sa, "jb", default),
            Is.TypeOf<Loeschergebnis.Geloescht>());
        var auflisten = new BenutzerAuflisten(new BenutzerverzeichnisRepository(verbindung), new VerwaisteBoardsRepository(verbindung));

        var seite1 = await ListeAsync(auflisten, sa, "", "1");
        var seite2 = await ListeAsync(auflisten, sa, "", "2");
        var bauer = await ListeAsync(auflisten, sa, "bauer", "1");

        Assert.That(Namen(seite1), Is.EqualTo(Enumerable.Range(1, 40).Select(nummer => $"Nutzer {nummer:00}")));
        Assert.That(Namen(seite2), Is.EqualTo(new[] { "Nutzer 41", "Nutzer 42", "Nutzer 43", "Superadmin", "Jonas Bauer" }));
        Assert.That(seite2.Gesamt, Is.EqualTo(45));
        var geloescht = seite2[4];
        Assert.That((geloescht.Zustand, geloescht.GeloeschtAm, geloescht.VerwaisteBoards!.Anzahl, geloescht.VerwaisteBoards[0].Titel),
            Is.EqualTo(("geloescht", (DateTimeOffset?)Zehn.AddHours(1), 1, "Altsystem")));
        Assert.That((seite2[3].Zustand, seite2[3].GeloeschtAm, seite2[3].VerwaisteBoards), Is.EqualTo(("aktiv", (DateTimeOffset?)null, (VerwaisteBoards?)null)),
            "aktive tragen keine Löschfelder");
        Assert.That(Namen(bauer), Is.EqualTo(new[] { "Jonas Bauer" }), "der Suchtext findet auch den Gelöschten");

        await new RechtSetzen(verbindung, uhr, new LeererEreignisverteiler()).AusfuehrenAsync(sa, "altsystem", "ab", Koerper("administrator"), default);
        var nachher = await ListeAsync(auflisten, sa, "", "2");

        Assert.That(nachher[4].VerwaisteBoards!.Anzahl, Is.EqualTo(0), "mit Administrator verschwindet der Hinweis");
    }

    private static async Task<Benutzerliste> ListeAsync(BenutzerAuflisten auflisten, AngemeldeterBenutzer sa, string suchtext, string seite)
    {
        var ergebnis = await auflisten.AuflistenAsync(sa, Abfragewert.Aus([suchtext]), Abfragewert.Aus([seite]), Abfragewert.Aus(["40"]), default);
        return ((Auflistungsergebnis.Aufgelistet)ergebnis).Liste;
    }

    private static List<string> Namen(Benutzerliste liste)
    {
        var namen = new List<string>();
        foreach (var eintrag in liste)
        {
            namen.Add(eintrag.Name);
        }

        return namen;
    }

    private static async Task<AngemeldeterBenutzer> LegeBenutzerAnAsync(string verbindung, string kuerzel, string name, bool istSuperadmin)
    {
        await using var sql = new SqlConnection(verbindung);
        await sql.OpenAsync();
        await using var befehl = sql.CreateCommand();
        befehl.CommandText = """
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 VALUES (@Kuerzel, @Name, 1, SYSDATETIMEOFFSET());

            DECLARE @PersonId INT = SCOPE_IDENTITY();

            INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
                 VALUES (@PersonId, @Anmeldename, 'test', @IstSuperadmin, 0, SYSDATETIMEOFFSET());

            SELECT CONCAT(SCOPE_IDENTITY(), '|', @PersonId);
            """;
        befehl.Parameters.AddWithValue("@Kuerzel", kuerzel);
        befehl.Parameters.AddWithValue("@Name", name);
        befehl.Parameters.AddWithValue("@Anmeldename", "anmeldung-" + kuerzel);
        befehl.Parameters.AddWithValue("@IstSuperadmin", istSuperadmin);
        var ids = ((string)(await befehl.ExecuteScalarAsync())!).Split('|');
        return new AngemeldeterBenutzer(int.Parse(ids[0]), "anmeldung-" + kuerzel, kuerzel, istSuperadmin, "", false, int.Parse(ids[1]), Zugangsart.Sitzung);
    }
}
