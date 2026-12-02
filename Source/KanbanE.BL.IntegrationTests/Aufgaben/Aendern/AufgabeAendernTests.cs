using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Aendern;

// B0495–B0497 (R00043 K8, K10; Angriffsmatrix I0102 B1–B3, C10, E1–E5, F1–F3) gegen SQL Server mit aufzeichnendem Verteiler.
[TestFixture]
public sealed class AufgabeAendernTests
{
    [Test]
    public async Task K8_Wenn_mi_mit_Stand_1_speichert_dann_Stand_2_eine_Historienzeile_per_Primaerschluessel_und_je_Board_eine_Meldung_nach_dem_Commit()
    {
        await using var welt = await Aenderungswelt.AnlegenAsync();

        var ergebnis = await welt.AendertAsync(welt.Mi, welt.Rechnung, "## Plan", 1);

        var bild = Aenderungswelt.Geaendert(ergebnis);
        Assert.That((bild.Kopf.Beschreibung, bild.Kopf.Version, bild.DarfBearbeiten), Is.EqualTo(("## Plan", 2, true)));
        Assert.That(await welt.HistorieAsync(welt.Rechnung), Is.EqualTo(new[] { $"aufgabe.beschreibung|## Plan|<null>|{welt.Mi.Id}|{welt.Mi.PersonId}|<null>" }));
        Assert.That(await welt.GeaendertAsync(welt.Rechnung), Is.EqualTo($"2|{Aenderungswelt.Jetzt:O}|{welt.Mi.Id}"));
        Assert.That(welt.Meldungen(), Is.EquivalentTo(new[] { $"{welt.Lese.Entwicklung.Id}|aufgabe.geaendert|{welt.Rechnung}|sichtbar", $"{welt.Lese.Personal.Id}|aufgabe.geaendert|{welt.Rechnung}|sichtbar" }));
    }

    [Test]
    public async Task K8_E1_E3_E4_Wenn_der_Stand_verbraucht_ist_der_Text_gleich_bleibt_der_Stand_fehlt_oder_leer_gespeichert_wird_dann_rechnet_das_Rechenbeispiel()
    {
        await using var welt = await Aenderungswelt.AnlegenAsync();
        Aenderungswelt.Geaendert(await welt.AendertAsync(welt.Mi, welt.Rechnung, "## Plan", 1));

        var nochmalMitStand1 = await welt.AendertAsync(welt.Mi, welt.Rechnung, "## Plan", 1);
        var gleicherTextMitStand2 = await welt.AendertAsync(welt.Mi, welt.Rechnung, "## Plan", 2);
        var stand99 = await welt.AendertAsync(welt.Mi, welt.Rechnung, "## Anders", 99);
        var nurStand = await welt.AendertAsync(welt.Mi, welt.Rechnung, null, 2);
        var nurVeralteterStand = await welt.AendertAsync(welt.Mi, welt.Rechnung, null, 1);
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(2), "keine Meldung ohne Änderung");
        Assert.That(await welt.HistorieAsync(welt.Rechnung), Has.Length.EqualTo(1));
        var ohneStand = Aenderungswelt.Geaendert(await welt.AendertAsync(welt.Superadmin, welt.Rechnung, "Neu von sa", null));
        var leer = Aenderungswelt.Geaendert(await welt.AendertAsync(welt.Mi, welt.Rechnung, "", null));

        Assert.That(nochmalMitStand1, Is.TypeOf<Aenderungsergebnis.StandVeraltet>());
        Assert.That(stand99, Is.TypeOf<Aenderungsergebnis.StandVeraltet>());
        Assert.That(nurVeralteterStand, Is.TypeOf<Aenderungsergebnis.StandVeraltet>());
        Assert.That(Aenderungswelt.Unveraendert(gleicherTextMitStand2).Kopf.Version, Is.EqualTo(2));
        Assert.That(Aenderungswelt.Unveraendert(nurStand).Kopf.Version, Is.EqualTo(2));
        Assert.That((ohneStand.Kopf.Beschreibung, ohneStand.Kopf.Version), Is.EqualTo(("Neu von sa", 3)));
        Assert.That((leer.Kopf.Beschreibung, leer.Kopf.Version), Is.EqualTo(("", 4)));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.AufgabeBeschreibung WHERE AufgabeId = '{welt.Rechnung}';"), Is.Zero,
            "leer entfernt die Zeile");
        Assert.That(await welt.HistorieAsync(welt.Rechnung), Has.Length.EqualTo(3));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(6));
    }

    [Test]
    public async Task K10_B1_B2_B3_Wenn_jb_ohne_Recht_mi_an_fremder_unbekannter_oder_nur_geloeschter_Aufgabe_aendert_dann_wird_nichts_geschrieben_und_nichts_gemeldet()
    {
        await using var welt = await Aenderungswelt.AnlegenAsync();
        var gehalt = await welt.Lese.LegeAnAsync(welt.Lese.Personal, "Gehalt prüfen", "Zu erledigen");
        var archiv = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Lese.Welt, "Archiv");
        await welt.Lese.Welt.GewaehreAsync(archiv, welt.Mi, 2);
        var imArchiv = await welt.Lese.LegeAnAsync(archiv, "Archiviert", "Zu erledigen");
        await welt.Lese.LegeAuchAufAsync(welt.Lese.Personal, "Erledigt", imArchiv);
        await welt.Lese.Welt.LoescheBoardAsync(archiv);
        var unbekannt = Guid.NewGuid();

        var jb = new[]
        {
            await welt.AendertAsync(welt.Jb, welt.Rechnung, "x", 1), await welt.AendertAsync(welt.Jb, welt.Rechnung, "x", 99),
            await welt.AendertAsync(welt.Jb, welt.Rechnung, "", null), await welt.AendertAsync(welt.Jb, welt.Rechnung, null, null)
        };
        var unsichtbar = new List<Aenderungsergebnis>();
        foreach (var aufgabe in new[] { gehalt, unbekannt, imArchiv })
        {
            unsichtbar.Add(await welt.AendertAsync(welt.Mi, aufgabe, "x", 1));
            unsichtbar.Add(await welt.AendertAsync(welt.Mi, aufgabe, "x", 99));
            unsichtbar.Add(await welt.AendertAsync(welt.Mi, aufgabe, "", null));
        }

        Assert.That(jb, Is.All.TypeOf<Aenderungsergebnis.OhneBearbeitungsrecht>(), "Recht vor Stand vor Gleichheit");
        Assert.That(unsichtbar, Is.All.TypeOf<Aenderungsergebnis.AenderungOhneSichtbareAufgabe>());
        Assert.That(welt.Meldungen(), Is.Empty);
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeEreignis WHERE Art = 'aufgabe.beschreibung';"), Is.Zero);
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Aufgabe WHERE Version <> 1;"), Is.Zero);
        Aenderungswelt.Geaendert(await welt.AendertAsync(welt.Mi, welt.Rechnung, "x", 1));
        Assert.That(welt.Meldungen(), Has.Length.EqualTo(2), "Positivkontrolle: der gelungene Fall meldet");
    }

    [Test]
    public async Task K4_Wenn_der_Superadmin_eine_Aufgabe_ohne_Board_aendert_dann_gelingt_es_ohne_Meldung_und_ein_geloeschtes_Board_bekommt_keine()
    {
        await using var welt = await Aenderungswelt.AnlegenAsync();
        var ohnePlatz = await welt.Lese.LegeOhnePlatzAnAsync("Ohne Platz");
        var archiv = await Aufgabenlesewelt.LegeBoardAnAsync(welt.Lese.Welt, "Archiv");
        await welt.Lese.LegeAuchAufAsync(archiv, "Zu erledigen", welt.Rechnung);
        await welt.Lese.Welt.LoescheBoardAsync(archiv);

        Aenderungswelt.Geaendert(await welt.AendertAsync(welt.Superadmin, ohnePlatz, "x", 1));
        Assert.That(welt.Meldungen(), Is.Empty);
        Aenderungswelt.Geaendert(await welt.AendertAsync(welt.Mi, welt.Rechnung, "y", 1));

        Assert.That(welt.Meldungen().Select(meldung => meldung.Split('|')[0]),
            Is.EquivalentTo(new[] { welt.Lese.Entwicklung.Id.ToString(), welt.Lese.Personal.Id.ToString() }), "keine Meldung an Archiv (E9)");
    }

    [Test]
    public async Task B4_Wenn_mi_das_Recht_zwischen_zwei_Aufrufen_verliert_dann_gilt_es_sofort()
    {
        await using var welt = await Aenderungswelt.AnlegenAsync();
        Aenderungswelt.Geaendert(await welt.AendertAsync(welt.Mi, welt.Rechnung, "a", null));
        await welt.Lese.Welt.EntziehAsync(welt.Lese.Entwicklung, welt.Mi);
        await welt.Lese.Welt.GewaehreAsync(welt.Lese.Entwicklung, welt.Mi, 1);
        var eingeladen = await welt.AendertAsync(welt.Mi, welt.Rechnung, "b", null);
        await welt.Lese.Welt.EntziehAsync(welt.Lese.Entwicklung, welt.Mi);
        var ohne = await welt.AendertAsync(welt.Mi, welt.Rechnung, "b", null);

        Assert.That(eingeladen, Is.TypeOf<Aenderungsergebnis.OhneBearbeitungsrecht>());
        Assert.That(ohne, Is.TypeOf<Aenderungsergebnis.AenderungOhneSichtbareAufgabe>());
    }

    [Test]
    public async Task Wenn_die_Beschreibung_ungueltig_ist_dann_wird_vor_der_Datenbank_abgewiesen()
    {
        await using var welt = await Aenderungswelt.AnlegenAsync();

        var zuLang = await welt.AendertAsync(welt.Mi, welt.Rechnung, new string('a', 20_001), 1);
        var nul = await welt.AendertAsync(welt.Mi, welt.Rechnung, "a\0", 1);
        var unsichtbarZuLang = await welt.AendertAsync(welt.Mi, Guid.NewGuid(), new string('a', 20_001), 1);

        Assert.That(zuLang, Is.EqualTo(new Aenderungsergebnis.AenderungUngueltig(Beschreibungsgrund.ZuLang)));
        Assert.That(nul, Is.EqualTo(new Aenderungsergebnis.AenderungUngueltig(Beschreibungsgrund.UngueltigesZeichen)));
        Assert.That(unsichtbarZuLang, Is.EqualTo(zuLang), "Formfehler hängen nicht von der Aufgabe ab (E1)");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Aufgabe WHERE Version <> 1;"), Is.Zero);
    }

    [Test]
    public async Task E5_Wenn_nach_der_Historienzeile_ein_Fehler_auftritt_dann_bleiben_Text_Stand_und_Historie_und_es_gibt_keine_Meldung()
    {
        await using var welt = await Aenderungswelt.AnlegenAsync();
        await Datenbank.FuehreAusAsync(welt.Verbindung, """
            CREATE TRIGGER dbo.Haken_NachHistorie ON dbo.AufgabeEreignis AFTER INSERT AS
            BEGIN
                THROW 50099, N'Haken nach der Historienzeile', 1;
            END;
            """);

        var fehler = Assert.ThrowsAsync<SqlException>(() => welt.AendertAsync(welt.Mi, welt.Rechnung, "Marke", 1));

        Assert.That(fehler!.Number, Is.EqualTo(50099));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeBeschreibung;"), Is.Zero);
        Assert.That(await welt.GeaendertAsync(welt.Rechnung), Does.StartWith("1|"));
        Assert.That(welt.Meldungen(), Is.Empty);
    }

    [Test]
    public async Task E2_Wenn_ein_zweiter_Schreiber_zwischen_Lesen_und_Schreiben_mit_demselben_Stand_gewinnt_dann_ist_der_erste_veraltet()
    {
        await using var welt = await Aenderungswelt.AnlegenAsync();
        await using var zweiter = new SqlConnection(welt.Verbindung);
        await zweiter.OpenAsync();
        await using var tx = (SqlTransaction)await zweiter.BeginTransactionAsync();
        await using (var sperre = zweiter.CreateCommand())
        {
            sperre.Transaction = tx;
            sperre.CommandText = $"UPDATE dbo.Aufgabe SET Version = 2 WHERE Id = '{welt.Rechnung}' AND Version = 1;";
            Assert.That(await sperre.ExecuteNonQueryAsync(), Is.EqualTo(1), "der zweite Schreiber hält Stand 1 → 2");
        }

        var erster = welt.AendertAsync(welt.Mi, welt.Rechnung, "Verlierer", 1);
        await welt.WarteBisBlockiertAsync(zweiter);
        await tx.CommitAsync();
        var ergebnis = await erster;

        Assert.That(ergebnis, Is.TypeOf<Aenderungsergebnis.StandVeraltet>());
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeBeschreibung;"), Is.Zero, "nie der Text des Verlierers");
        Assert.That(await welt.HistorieAsync(welt.Rechnung), Is.Empty);
        Assert.That(welt.Meldungen(), Is.Empty);
    }

    private sealed class Aenderungswelt : IAsyncDisposable
    {
        public static readonly DateTimeOffset Jetzt = new(2026, 12, 2, 9, 30, 0, TimeSpan.Zero);

        private readonly AufzeichnenderVerteiler _verteiler;

        private Aenderungswelt(Aufgabenlesewelt lese, Guid rechnung)
        {
            Lese = lese;
            Rechnung = rechnung;
            _verteiler = new AufzeichnenderVerteiler(lese.Welt.Verbindung);
        }

        public Aufgabenlesewelt Lese { get; }

        public Guid Rechnung { get; }

        public string Verbindung => Lese.Welt.Verbindung;

        public AngemeldeterBenutzer Mi => Lese.Welt.Mi;

        public AngemeldeterBenutzer Jb => Lese.Welt.Jb;

        public AngemeldeterBenutzer Superadmin => Lese.Welt.Superadmin;

        // mi bearbeitet „Entwicklung“, jb ist dort eingeladen; „Rechnung prüfen“ liegt auf „Entwicklung“ und „Personal“.
        public static async Task<Aenderungswelt> AnlegenAsync()
        {
            var lese = await Aufgabenlesewelt.AnlegenAsync();
            try
            {
                await lese.Welt.EntziehAsync(lese.Entwicklung, lese.Welt.Mi);
                await lese.Welt.GewaehreAsync(lese.Entwicklung, lese.Welt.Mi, 2);
                await lese.Welt.GewaehreAsync(lese.Entwicklung, lese.Welt.Jb, 1);
                var rechnung = await lese.LegeAnAsync(lese.Entwicklung, "Rechnung prüfen", "Zu erledigen");
                await lese.LegeAuchAufAsync(lese.Personal, "In Arbeit", rechnung);
                lese.Welt.Uhr.Jetzt = Jetzt;
                return new Aenderungswelt(lese, rechnung);
            }
            catch
            {
                await lese.DisposeAsync();
                throw;
            }
        }

        public Task<Aenderungsergebnis> AendertAsync(AngemeldeterBenutzer benutzer, Guid aufgabe, string? beschreibung, int? version) =>
            new AufgabeAendern(Verbindung, Lese.Welt.Uhr, _verteiler).AusfuehrenAsync(benutzer, new Aufgabenkennung(aufgabe),
                new Aenderungsanfrage(beschreibung, version));

        public string[] Meldungen() =>
            _verteiler.Meldungen.Select(meldung =>
                $"{meldung.Ereignis.BoardId}|{meldung.Ereignis.Art}|{meldung.Ereignis.AufgabeId}|{(meldung.WarSichtbar ? "sichtbar" : "unbestätigt")}").ToArray();

        public async Task<string[]> HistorieAsync(Guid aufgabe)
        {
            var zeilen = await Datenbank.LiesWertAsync(Verbindung, $"""
                SELECT STRING_AGG(CONCAT(Art, '|', NeuerWert, '|', ISNULL(AlterWert, '<null>'), '|', BenutzerId, '|', PersonId, '|',
                                         ISNULL(CAST(BoardId AS VARCHAR(12)), '<null>')), '~')
                       WITHIN GROUP (ORDER BY Nr)
                  FROM dbo.AufgabeEreignis
                 WHERE AufgabeId = '{aufgabe}'
                   AND Art = 'aufgabe.beschreibung';
                """);
            if (zeilen is not string text)
            {
                return [];
            }

            return text.Split('~');
        }

        public async Task<string> GeaendertAsync(Guid aufgabe) =>
            (string)(await Datenbank.LiesWertAsync(Verbindung, $"""
                SELECT CONCAT(Version, '|', FORMAT(GeaendertAm, 'yyyy-MM-ddTHH:mm:ss.fffffffzzz'), '|', GeaendertVonBenutzerId)
                  FROM dbo.Aufgabe
                 WHERE Id = '{aufgabe}';
                """))!;

        // Wartet auf ein beobachtbares Merkmal statt auf Zeit: eine Sitzung wartet auf die Sperre des zweiten Schreibers.
        public async Task WarteBisBlockiertAsync(SqlConnection sperrende)
        {
            var bis = DateTime.UtcNow.AddSeconds(30);
            while (DateTime.UtcNow < bis)
            {
                var wartende = await Datenbank.ZaehleAsync(Verbindung, $"""
                    SELECT COUNT(*)
                      FROM sys.dm_exec_requests
                     WHERE blocking_session_id = {sperrende.ServerProcessId};
                    """);
                if (wartende > 0)
                {
                    return;
                }

                await Task.Delay(20);
            }

            Assert.Fail("Der erste Schreiber wartete nie auf die Sperre des zweiten.");
        }

        public static Aufgabenbild Geaendert(Aenderungsergebnis ergebnis)
        {
            Assert.That(ergebnis, Is.TypeOf<Aenderungsergebnis.BeschreibungGeaendert>());
            return ((Aenderungsergebnis.BeschreibungGeaendert)ergebnis).Aufgabe;
        }

        public static Aufgabenbild Unveraendert(Aenderungsergebnis ergebnis)
        {
            Assert.That(ergebnis, Is.TypeOf<Aenderungsergebnis.AufgabeUnveraendert>());
            return ((Aenderungsergebnis.AufgabeUnveraendert)ergebnis).Aufgabe;
        }

        public ValueTask DisposeAsync() => Lese.DisposeAsync();
    }
}
