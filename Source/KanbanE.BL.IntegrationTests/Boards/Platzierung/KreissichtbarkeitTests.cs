using KanbanE.BL.Aufgaben;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards.Platzierung;

// B1637 (R00158, ADR-0112, Angriffsmatrix I0260 D1–D5, W7–W9, W11): die SQL-Bedingung „der Leser darf den Kreis sehen“ je Leser und Kreisart gegen die echte Datenbank.
// jb ist auf „Entwicklung“ eingeladen und auf „Personal“ ohne Recht, mi ist Administratorin von „Entwicklung“, der Superadmin hat nirgends eine Rechtezeile.
[TestFixture]
public sealed class KreissichtbarkeitTests
{
    private const string Eigen = "eigen";
    private const string Global = "global";

    [Test]
    public async Task Wenn_der_Kreis_global_ist_dann_ist_er_fuer_jeden_Leser_sichtbar_auch_neben_einem_unsichtbaren_Board_mit_gleichem_Slug()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        await welt.Welt.GewaehreAsync(welt.Entwicklung, welt.Welt.Jb, 1);
        await Datenbank.FuehreAusAsync(welt.Welt.Verbindung, "INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte) VALUES ('global', 'NUM', 0);");
        await Aufgabenlesewelt.LegeBoardAnAsync(welt.Welt, "Num");
        var slugEinesUnsichtbarenBoards = await Datenbank.ZaehleAsync(welt.Welt.Verbindung, "SELECT COUNT(*) FROM dbo.Board WHERE Slug = N'num';");

        Assert.That(slugEinesUnsichtbarenBoards, Is.EqualTo(1), "Positivkontrolle: ein Board mit dem Slug num, das jb nicht sieht, ist da");
        Assert.That(await SichtbarAsync(welt, welt.Welt.Jb, Global, "NUM"), Is.True, "jb, globaler Kreis NUM neben dem Board num");
        Assert.That(await SichtbarAsync(welt, welt.Welt.Mi, Global, "NUM"), Is.True, "mi");
        Assert.That(await SichtbarAsync(welt, welt.Welt.Superadmin, Global, "NUM"), Is.True, "Superadmin");
    }

    [Test]
    public async Task Wenn_der_Kreis_ein_Board_ist_dann_sieht_ihn_nur_wer_das_Board_ab_eingeladen_sieht()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        await welt.Welt.GewaehreAsync(welt.Entwicklung, welt.Welt.Jb, 1);

        Assert.That(await SichtbarAsync(welt, welt.Welt.Jb, Eigen, "entwicklung"), Is.True, "jb, eingeladen auf Entwicklung");
        Assert.That(await SichtbarAsync(welt, welt.Welt.Mi, Eigen, "entwicklung"), Is.True, "mi, Administratorin von Entwicklung");
        Assert.That(await SichtbarAsync(welt, welt.Welt.Jb, Eigen, "personal"), Is.False, "jb ohne Recht auf Personal");
        Assert.That(await SichtbarAsync(welt, welt.Welt.Mi, Eigen, "personal"), Is.False, "mi ohne Recht auf Personal");

        await welt.Welt.GewaehreAsync(welt.Personal, welt.Welt.Jb, 1);
        Assert.That(await SichtbarAsync(welt, welt.Welt.Jb, Eigen, "personal"), Is.True, "jb, eingeladen auf Personal: die Stufe ‚eingeladen‘ reicht");

        await welt.Welt.EntziehAsync(welt.Personal, welt.Welt.Jb);
        Assert.That(await SichtbarAsync(welt, welt.Welt.Jb, Eigen, "personal"), Is.False, "jb, Recht wieder entzogen: dieselbe Frage antwortet neu");
    }

    [Test]
    public async Task Wenn_das_Board_des_Kreises_archiviert_oder_geloescht_ist_dann_sieht_den_Kreis_nur_der_Superadmin_und_die_Administratorin_nach_dem_Zurueckholen_wieder()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        await welt.Welt.GewaehreAsync(welt.Personal, welt.Welt.Mi, 3);
        await welt.Welt.GewaehreAsync(welt.Personal, welt.Welt.Jb, 1);
        Assert.That(await SichtbarAsync(welt, welt.Welt.Mi, Eigen, "personal"), Is.True, "Positivkontrolle: mi sieht Personal, solange es aktiv ist");

        await Datenbank.FuehreAusAsync(welt.Welt.Verbindung, "UPDATE dbo.Board SET ArchiviertAm = SYSDATETIMEOFFSET(), ArchiviertVonBenutzerId = (SELECT Id FROM dbo.Benutzer WHERE Anmeldename = N'mi') WHERE Slug = N'personal';");
        Assert.That(await SichtbarAsync(welt, welt.Welt.Mi, Eigen, "personal"), Is.False, "mi, Administratorin eines archivierten Boards");
        Assert.That(await SichtbarAsync(welt, welt.Welt.Jb, Eigen, "personal"), Is.False, "jb, eingeladen auf einem archivierten Board");
        Assert.That(await SichtbarAsync(welt, welt.Welt.Superadmin, Eigen, "personal"), Is.True, "Superadmin ohne Rechtezeile, archiviertes Board");

        await Datenbank.FuehreAusAsync(welt.Welt.Verbindung, "UPDATE dbo.Board SET ArchiviertAm = NULL, ArchiviertVonBenutzerId = NULL WHERE Slug = N'personal';");
        Assert.That(await SichtbarAsync(welt, welt.Welt.Mi, Eigen, "personal"), Is.True, "mi nach dem Zurückholen");

        await welt.Welt.LoescheBoardAsync(welt.Personal);
        Assert.That(await SichtbarAsync(welt, welt.Welt.Mi, Eigen, "personal"), Is.False, "mi, Administratorin eines gelöschten Boards");
        Assert.That(await SichtbarAsync(welt, welt.Welt.Jb, Eigen, "personal"), Is.False, "jb, eingeladen auf einem gelöschten Board");
        Assert.That(await SichtbarAsync(welt, welt.Welt.Superadmin, Eigen, "personal"), Is.True, "Superadmin ohne Rechtezeile, gelöschtes Board");
    }

    private static async Task<bool> SichtbarAsync(Aufgabenlesewelt welt, AngemeldeterBenutzer benutzer, string art, string kennung)
    {
        var sql = $"""
            SELECT CASE
                       WHEN {Kreissichtbarkeit.IstSichtbar("n")}
                       THEN 1
                       ELSE 0
                   END
              FROM dbo.Nummernkreis n
             WHERE n.Art = @Art
               AND n.Kennung = @Kennung;
            """;
        Abfrageparameter[] parameter = [.. Sichtbarkeitsfilter.Parameter(benutzer), new("@Art", art), new("@Kennung", kennung)];
        var zeilen = await new SqlZugriff().MitVerbindungAsync(welt.Welt.Verbindung, sql2 => sql2.LiesAsync(sql, parameter, leser => leser.GetInt32(0), default));
        Assert.That(zeilen, Has.Count.EqualTo(1), $"Nummernkreis {art} {kennung} existiert genau einmal");
        return zeilen[0] == 1;
    }
}
