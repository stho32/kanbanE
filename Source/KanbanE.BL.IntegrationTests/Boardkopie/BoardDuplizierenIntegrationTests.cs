using System.Text.Json;
using KanbanE.BL.Boardkopie;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Boards;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Boardkopie;

[TestFixture]
public sealed class BoardDuplizierenIntegrationTests
{
    [Test]
    public async Task Wenn_die_Vorlage_Inhalt_und_Arbeitsstand_hat_dann_kopiert_Mira_nur_aktive_Struktur_und_Einstellungen()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var vorlage = await welt.MiLegtAnAsync("Vorlage Projekt");
        await welt.GewaehreAsync(vorlage, welt.Jb, 2);
        await welt.PlatziereVieleAsync(vorlage, "Zu erledigen", 5);
        await welt.EntferneSpalteAsync(vorlage, "In Arbeit");
        await SetzeEinstellungenAsync(welt, vorlage);
        await welt.MerkeVonHandAsync(welt.Mi, vorlage, Boardwelt.Zehn);
        var vorher = await VorlagenstandAsync(welt.Verbindung, vorlage.Id);
        var verteiler = new AufzeichnenderVerteiler(welt.Verbindung);
        var duplizieren = new BoardDuplizieren(welt.Verbindung, welt.Uhr, verteiler);

        var ausgang = await duplizieren.AusfuehrenAsync(welt.Mi, vorlage.Slug, " Projekt Alpha ");

        Assert.That(ausgang, Is.TypeOf<Kopierergebnis.Dupliziert>());
        var kopie = ((Kopierergebnis.Dupliziert)ausgang).Board;
        Assert.That(kopie.Titel, Is.EqualTo("Projekt Alpha"));
        Assert.That(kopie.Nummernkreis.Kennung, Is.EqualTo("projekt-alpha"));
        Assert.That(kopie.Nummernkreis.Naechste, Is.EqualTo(1));
        await PruefeKopierteWerteAsync(welt.Verbindung, vorlage.Id, kopie.Id, welt.Mi.Id);
        var stand = await VorlagenstandAsync(welt.Verbindung, vorlage.Id);
        Assert.That(stand, Is.EqualTo(vorher));
        var kopierrecht = await Datenbank.LiesWertAsync(welt.Verbindung,
            $"SELECT STRING_AGG(CONCAT(BenutzerId, ':', Stufe), ',') FROM dbo.BoardRecht WHERE BoardId = {kopie.Id};");
        Assert.That(kopierrecht, Is.EqualTo($"{welt.Mi.Id}:3"));
        var neuAngelegt = new[] { "dbo.Board", "dbo.BoardRecht", "dbo.BoardEreignis" };
        var ungefuellt = Boardteile.Alle().OfType<NichtKopiert>().Select(teil => teil.Tabelle).Except(neuAngelegt);
        foreach (var tabelle in ungefuellt)
        {
            var zeilen = await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM {tabelle} WHERE BoardId = {kopie.Id};");
            Assert.That(zeilen, Is.Zero, tabelle);
        }

        var (ereignis, bereitsSichtbar) = verteiler.Meldung!.Value;
        Assert.That(bereitsSichtbar, Is.True);
        Assert.That(ereignis.BoardId, Is.EqualTo(kopie.Id));
        Assert.That(ereignis.Zeitpunkt, Is.EqualTo(Boardwelt.Zehn));
        Assert.That(ereignis.Art, Is.EqualTo("board.dupliziert"));
        var anzahlEreignisse = await Datenbank.ZaehleAsync(welt.Verbindung,
            $"SELECT COUNT(*) FROM dbo.BoardEreignis WHERE BoardId = {kopie.Id};");
        Assert.That(anzahlEreignisse, Is.EqualTo(1));
        var audit = await Datenbank.LiesWertAsync(welt.Verbindung, $"""
            SELECT BenutzerId FROM dbo.BoardEreignis WHERE Nr = {ereignis.Nr} AND AlterWert IS NULL;
            """);
        Assert.That(audit, Is.EqualTo(welt.Mi.Id));
        var daten = await Datenbank.LiesWertAsync(welt.Verbindung, $"SELECT NeuerWert FROM dbo.BoardEreignis WHERE Nr = {ereignis.Nr};");
        using var wert = JsonDocument.Parse((string)daten!);
        Assert.That(wert.RootElement.GetProperty("vorlageBoardId").GetInt32(), Is.EqualTo(vorlage.Id));
        Assert.That(wert.RootElement.GetProperty("titel").GetString(), Is.EqualTo("Projekt Alpha"));
        Assert.That(Strommeldung.Felder(ereignis.Art), Is.EqualTo(new[] { "id", "art", "board", "zeit" }));
    }

    [Test]
    public async Task Wenn_die_Vorlage_keine_eigenen_Einstellungen_hat_dann_erbt_die_Kopie_weiterhin_die_Vorgabe()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var vorlage = await welt.MiLegtAnAsync("Vorlage Projekt");
        var duplizieren = new BoardDuplizieren(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());

        var ausgang = await duplizieren.AusfuehrenAsync(welt.Superadmin, vorlage.Slug, "Projekt Alpha");

        Assert.That(ausgang, Is.TypeOf<Kopierergebnis.Dupliziert>());
        var kopie = ((Kopierergebnis.Dupliziert)ausgang).Board;
        var info = await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.BoardInfo WHERE BoardId = {kopie.Id};");
        var eigenerWert = await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.BoardTranskriptwert WHERE BoardId = {kopie.Id};");
        var berechtigungen = await Datenbank.ZaehleAsync(welt.Verbindung,
            $"SELECT COUNT(*) FROM dbo.BoardRecht WHERE BoardId = {kopie.Id};");
        var rechte = new RechteRepository(welt.Verbindung);
        var darfVerwalten = await rechte.DarfAsync(welt.Superadmin, kopie.Id, Boardstufe.Administrator);
        Assert.That(info, Is.Zero);
        Assert.That(eigenerWert, Is.Zero);
        Assert.That(berechtigungen, Is.Zero, "Beim Superadmin gilt das Administratorrecht wie beim Anlegen ohne Rechtezeile.");
        Assert.That(darfVerwalten, Is.True);
    }

    [TestCase(0)]
    [TestCase(2)]
    public async Task Wenn_Spalten_kopiert_werden_dann_zeigt_die_Abbildung_nur_von_aktiven_Ids_auf_die_neuen_Ids(int aktiv)
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var vorlage = await welt.MiLegtAnAsync("Vorlage Projekt");
        var ziel = await welt.MiLegtAnAsync("Ziel");
        await SetzeSpaltenzahlAsync(welt, ziel.Id, 0);
        await welt.EntferneSpalteAsync(vorlage, "In Arbeit");
        var alleEntfernt = aktiv == 0;
        if (alleEntfernt)
        {
            await welt.EntferneSpalteAsync(vorlage, "Zu erledigen");
            await welt.EntferneSpalteAsync(vorlage, "Erledigt");
        }

        var repository = new BoardRepository();
        var verbindung = welt.Verbindung;
        var quelle = new SqlZugriff();

        var kopie = await quelle.MitVerbindungAsync(verbindung, db => db.InTransaktionAsync(
            tx => repository.SpaltenKopierenAsync(tx, vorlage.Id, ziel.Id, welt.Mi.Id, Boardwelt.Zehn, default), default));

        Assert.That(kopie.Abbildung.Anzahl, Is.EqualTo(aktiv));
        foreach (var spalte in kopie.Spalten)
        {
            var alteSpalte = Boardwelt.Spalte(vorlage, spalte.Name);
            Assert.That(kopie.Abbildung[alteSpalte.Id], Is.EqualTo(spalte.Id).And.Not.EqualTo(alteSpalte.Id));
        }

        var entfernt = Boardwelt.Spalte(vorlage, "In Arbeit");
        Assert.Throws<KeyNotFoundException>(() => _ = kopie.Abbildung[entfernt.Id]);
    }

    [Test]
    public async Task Wenn_der_Ereigniswert_Anfuehrung_Backslash_und_Zeilentrenner_enthaelt_dann_bleibt_er_unveraendert()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var vorlage = await welt.MiLegtAnAsync("Vorlage Projekt");
        var kopie = await welt.MiLegtAnAsync("Ziel");
        const string titel = "A\"\\</script>\u2028B";
        var ereignisse = new EreignisRepository();
        var verbindung = welt.Verbindung;
        var quelle = new SqlZugriff();

        var ereignis = await quelle.MitVerbindungAsync(verbindung, db => db.InTransaktionAsync(
            tx => ereignisse.BoardDupliziertAnhaengenAsync(tx, kopie.Id, vorlage.Id, welt.Mi, titel, Boardwelt.Zehn, default), default));

        var json = await Datenbank.LiesWertAsync(verbindung, $"SELECT NeuerWert FROM dbo.BoardEreignis WHERE Nr = {ereignis.Nr};");
        using var wert = JsonDocument.Parse((string)json!);
        Assert.That(wert.RootElement.GetProperty("titel").GetString(), Is.EqualTo(titel));
        Assert.That(wert.RootElement.GetProperty("vorlageBoardId").GetInt32(), Is.EqualTo(vorlage.Id));
    }

    [Test]
    public async Task Wenn_die_Person_nach_der_Anmeldung_stillgelegt_wurde_dann_entsteht_keine_Kopie()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var vorlage = await welt.MiLegtAnAsync("Vorlage Projekt");
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            UPDATE dbo.Benutzer
               SET GeloeschtAm = SYSDATETIMEOFFSET()
             WHERE Id = {welt.Mi.Id};
            """);
        var verteiler = new AufzeichnenderVerteiler(welt.Verbindung);
        var duplizieren = new BoardDuplizieren(welt.Verbindung, welt.Uhr, verteiler);

        var ausgang = await duplizieren.AusfuehrenAsync(welt.Mi, vorlage.Slug, "Projekt Alpha");

        Assert.That(ausgang, Is.EqualTo(new Kopierergebnis.OhneZugang(SitzungErforderlich: false)));
        var kreise = await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Nummernkreis;");
        Assert.That(kreise, Is.EqualTo(1));
        Assert.That(verteiler.Meldung, Is.Null);
    }

    [Test]
    public async Task Wenn_der_Info_Schritt_scheitert_dann_bleibt_keine_Kopie_und_der_Titel_ist_wieder_frei()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var vorlage = await welt.MiLegtAnAsync("Vorlage Projekt");
        await SetzeEinstellungenAsync(welt, vorlage);
        var verteiler = new AufzeichnenderVerteiler(welt.Verbindung);
        var duplizieren = new BoardDuplizieren(welt.Verbindung, welt.Uhr, verteiler);
        await Datenbank.FuehreAusAsync(welt.Verbindung, """
            ALTER TABLE dbo.BoardInfo ADD CONSTRAINT CK_Probe_Infoversion CHECK (Version > 1);
            """);

        var fehler = Assert.ThrowsAsync<SqlException>(() => duplizieren.AusfuehrenAsync(welt.Mi, vorlage.Slug, "Projekt Alpha"));

        Assert.That(fehler!.Number, Is.EqualTo(547));
        Assert.That(fehler.Message, Does.Contain("CK_Probe_Infoversion"));
        Assert.That(verteiler.Meldung, Is.Null);
        foreach (var (tabelle, anzahl) in new (string, int)[]
        {
            ("Board", 1), ("Nummernkreis", 1), ("Spalte", 3), ("BoardRecht", 1), ("BoardEreignis", 1), ("BoardInfo", 1)
        })
        {
            var zeilen = await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.{tabelle};");
            Assert.That(zeilen, Is.EqualTo(anzahl), tabelle);
        }

        await Datenbank.FuehreAusAsync(welt.Verbindung, "ALTER TABLE dbo.BoardInfo DROP CONSTRAINT CK_Probe_Infoversion;");
        Assert.That(await duplizieren.AusfuehrenAsync(welt.Mi, vorlage.Slug, "Projekt Alpha"), Is.TypeOf<Kopierergebnis.Dupliziert>());
    }

    [Test]
    public async Task Wenn_eine_Vorlage_1_oder_100_Spalten_hat_dann_bleibt_die_Zahl_der_SQL_Befehle_gleich()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var klein = await welt.MiLegtAnAsync("Kleine Vorlage");
        var gross = await welt.MiLegtAnAsync("Große Vorlage");
        await SetzeSpaltenzahlAsync(welt, klein.Id, 1);
        await SetzeSpaltenzahlAsync(welt, gross.Id, 100);
        await SetzeEinstellungenAsync(welt, klein);
        await SetzeEinstellungenAsync(welt, gross);
        using var zaehler = new Befehlszaehler(welt.Verbindung);
        var start = zaehler.Stand;
        await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT 1 OPTION (RECOMPILE);");
        Assert.That(zaehler.Stand - start, Is.EqualTo(1), "Der Zähler muss einen tatsächlich gesendeten Befehl sehen.");
        var duplizieren = new BoardDuplizieren(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());

        var kleineBefehle = await ZaehleKopierbefehleAsync(duplizieren, zaehler, welt, klein, 1);
        var grosseBefehle = await ZaehleKopierbefehleAsync(duplizieren, zaehler, welt, gross, 100);

        Assert.That(kleineBefehle, Is.Positive);
        Assert.That(grosseBefehle, Is.EqualTo(kleineBefehle));
        TestContext.Out.WriteLine($"SQL-Befehle, 1 Spalte: {kleineBefehle}; 100 Spalten: {grosseBefehle}.");
    }

    private static async Task<long> ZaehleKopierbefehleAsync(BoardDuplizieren duplizieren, Befehlszaehler zaehler,
        Boardwelt welt, Board vorlage, int spaltenzahl)
    {
        var vorher = zaehler.Stand;
        var ausgang = await duplizieren.AusfuehrenAsync(welt.Mi, vorlage.Slug, $"Kopie mit {spaltenzahl} Spalten");
        var befehle = zaehler.Stand - vorher;
        Assert.That(ausgang, Is.TypeOf<Kopierergebnis.Dupliziert>());
        var kopie = ((Kopierergebnis.Dupliziert)ausgang).Board;
        var spalten = await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Spalte WHERE BoardId = {kopie.Id};");
        Assert.That(spalten, Is.EqualTo(spaltenzahl));
        return befehle;
    }

    private static Task SetzeSpaltenzahlAsync(Boardwelt welt, int boardId, int anzahl) =>
        Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            DELETE FROM dbo.Spalte WHERE BoardId = {boardId};
            INSERT INTO dbo.Spalte (BoardId, Name, Position, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT {boardId}, CONCAT(N'Spalte ', value), value, SYSDATETIMEOFFSET(), {welt.Mi.Id}, SYSDATETIMEOFFSET(), {welt.Mi.Id}
                   FROM GENERATE_SERIES(1, {anzahl}, 1);
            """);

    private static Task SetzeEinstellungenAsync(Boardwelt welt, Board board) =>
        Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            INSERT INTO dbo.BoardInfo (BoardId, Text, Version, GeaendertAm, GeaendertVonBenutzerId)
                 VALUES ({board.Id}, N'Regeln', 5, SYSDATETIMEOFFSET(), {welt.Jb.Id});
            INSERT INTO dbo.BoardTranskriptwert (BoardId, Erfassen, GesetztAm, GesetztVonBenutzerId)
                 VALUES ({board.Id}, 0, SYSDATETIMEOFFSET(), {welt.Jb.Id});
            INSERT INTO dbo.BoardKlassenwahl (BoardId, Quelle, GesetztAm, GesetztVonBenutzerId)
                 VALUES ({board.Id}, 'eigene', SYSDATETIMEOFFSET(), {welt.Jb.Id});
            INSERT INTO dbo.Klasse (Schluessel)
                 VALUES ('kopie-{board.Id}');
            INSERT INTO dbo.BoardKlasse (BoardId, KlasseId, Bezeichnung, Farbe, Position, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT {board.Id}, Id, N'Kopierklasse', 'red', 1, SYSDATETIMEOFFSET(), {welt.Jb.Id}, SYSDATETIMEOFFSET(), {welt.Jb.Id}
                   FROM dbo.Klasse WHERE Schluessel = 'kopie-{board.Id}';
            INSERT INTO dbo.BoardTermin (BoardId, Name, Datum, Farbe, Linie, Staerke, Version, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 VALUES ({board.Id}, N'Release', '2026-12-15', 'red', 'gestrichelt', 'dick', 1, SYSDATETIMEOFFSET(), {welt.Jb.Id}, SYSDATETIMEOFFSET(), {welt.Jb.Id});
            INSERT INTO dbo.Anwendung (Kuerzel, Name, GeaendertAm, GeaendertVonBenutzerId)
                 VALUES ('k{board.Id}', N'Kopieranwendung {board.Id}', SYSDATETIMEOFFSET(), {welt.Jb.Id});
            INSERT INTO dbo.BoardAnwendung (BoardId, AnwendungId, GebundenAm, GebundenVonBenutzerId)
                 SELECT {board.Id}, Id, SYSDATETIMEOFFSET(), {welt.Jb.Id}
                   FROM dbo.Anwendung WHERE Kuerzel = 'k{board.Id}';
            INSERT INTO dbo.BoardBerichtsbasis (BoardId, RechnenAb, ErledigtSpalteId, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 VALUES ({board.Id}, '2026-11-01', NULL, SYSDATETIMEOFFSET(), {welt.Jb.Id}, SYSDATETIMEOFFSET(), {welt.Jb.Id});
            INSERT INTO dbo.BoardFever (BoardId, Puffer, Perzentil, Wochentage, GelbVon, GelbBis, RotVon, RotBis, Aufloesung, Zieltermin, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 VALUES ({board.Id}, 10, 85, 7, 20, 60, 60, 100, 7, '2026-12-31', SYSDATETIMEOFFSET(), {welt.Jb.Id}, SYSDATETIMEOFFSET(), {welt.Jb.Id});
            """);

    private static async Task PruefeKopierteWerteAsync(string verbindung, int vorlageId, int kopieId, int kopiererId)
    {
        foreach (var teil in Boardteile.Alle().OfType<KopierterBoardteil>())
        {
            var spalten = string.Join(", ", teil.KopierteSpalten());
            var filter = "";
            var istSpaltentabelle = teil.Tabelle == "dbo.Spalte";
            if (istSpaltentabelle)
            {
                filter = " AND EntferntAm IS NULL";
            }
            var von = await Datenbank.LiesWertAsync(verbindung, $"""
                SELECT {spalten} FROM {teil.Tabelle} WHERE BoardId = {vorlageId}{filter} ORDER BY {spalten} FOR JSON PATH;
                """);
            var nach = await Datenbank.LiesWertAsync(verbindung, $"""
                SELECT {spalten} FROM {teil.Tabelle} WHERE BoardId = {kopieId} ORDER BY {spalten} FOR JSON PATH;
                """);
            Assert.That(von, Is.Not.Null.And.Not.EqualTo("[]"), teil.Tabelle);
            Assert.That(nach, Is.EqualTo(von), teil.Tabelle);
        }

        var alteIdsInKopie = await Datenbank.ZaehleAsync(verbindung, $"""
            SELECT COUNT(*) FROM dbo.Spalte s
             WHERE s.BoardId = {kopieId}
               AND (s.EntferntAm IS NOT NULL OR s.Id IN (SELECT Id FROM dbo.Spalte WHERE BoardId = {vorlageId}));
            """);
        Assert.That(alteIdsInKopie, Is.Zero);
        var infoAudit = await Datenbank.LiesWertAsync(verbindung,
            $"SELECT CONCAT(Version, ':', GeaendertVonBenutzerId) FROM dbo.BoardInfo WHERE BoardId = {kopieId};");
        Assert.That(infoAudit, Is.EqualTo($"1:{kopiererId}"));
        var transkriptAudit = await Datenbank.LiesWertAsync(verbindung, $"""
            SELECT GesetztVonBenutzerId FROM dbo.BoardTranskriptwert WHERE BoardId = {kopieId};
            """);
        Assert.That(transkriptAudit, Is.EqualTo(kopiererId));
    }

    private static async Task<string[]> VorlagenstandAsync(string verbindung, int vorlageId)
    {
        var stand = new List<string>();
        var zugriff = new SqlZugriff();
        foreach (var teil in Boardteile.Alle())
        {
            var schluessel = "BoardId";
            var istDasBoardSelbst = teil.Tabelle == "dbo.Board";
            if (istDasBoardSelbst)
            {
                schluessel = "Id";
            }

            var spalten = await zugriff.MitVerbindungAsync(verbindung, db => db.LiesAsync("""
                SELECT QUOTENAME(name)
                  FROM sys.columns
                 WHERE object_id = OBJECT_ID(@Tabelle)
                 ORDER BY column_id;
                """, [new("@Tabelle", teil.Tabelle)], leser => leser.GetString(0), default));
            var auswahl = string.Join(", ", spalten);
            var json = await Datenbank.LiesWertAsync(verbindung,
                $"SELECT {auswahl} FROM {teil.Tabelle} WHERE {schluessel} = {vorlageId} ORDER BY {auswahl} FOR JSON PATH, INCLUDE_NULL_VALUES;");
            stand.Add(Convert.ToString(json, System.Globalization.CultureInfo.InvariantCulture)!);
        }

        return stand.ToArray();
    }

    private sealed class AufzeichnenderVerteiler(string verbindung) : IEreignisverteiler
    {
        public (GeschriebenesEreignis, bool)? Meldung { get; private set; }

        public async Task MeldenAsync(GeschriebenesEreignis ereignis)
        {
            Assert.That(Meldung, Is.Null);
            var zeilen = await Datenbank.ZaehleAsync(verbindung, $"SELECT COUNT(*) FROM dbo.BoardEreignis WHERE Nr = {ereignis.Nr};");
            Meldung = (ereignis, zeilen == 1);
        }
    }
}
