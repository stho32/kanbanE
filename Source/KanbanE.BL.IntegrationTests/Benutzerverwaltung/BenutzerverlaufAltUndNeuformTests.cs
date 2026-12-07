using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anlegen;
using KanbanE.BL.Benutzerverwaltung;
using KanbanE.BL.Benutzerverwaltung.Verlauf;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Benutzer;
using KanbanE.BL.IntegrationTests.Benutzer.Anlegen;
using KanbanE.BL.IntegrationTests.Migrationen;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;

namespace KanbanE.BL.IntegrationTests.Benutzerverwaltung;

// B0509: alte Ereigniszeilen bleiben, wie sie sind, und der Verlauf liest Alt- und Neuform gleich
// (R00044 US-5, Kriterium „alte Ereigniszeilen“; Angriffsmatrix I0196 C1, C5).
[TestFixture]
public sealed class BenutzerverlaufAltUndNeuformTests
{
    private static readonly DateTimeOffset VorDemUpdate = new(2026, 11, 1, 9, 10, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset NachDemUpdate = new(2026, 12, 2, 11, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task Wenn_jb_vor_und_ab_nach_dem_Update_angelegt_wurde_dann_zeigen_beide_Verlaeufe_benutzer_angelegt_durch_sa_ohne_Zahl_und_die_alte_Zeile_bleibt()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        var verbindung = datenbank.Verbindungszeichenfolge;
        await Verweismigration.SpieleEinBisVorAsync(verbindung);
        await Datenbank.FuehreAusAsync(verbindung, $"""
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 VALUES (N'sa', N'Superadmin', 1, '{VorDemUpdate:O}'),
                        (N'jb', N'Jonas Bauer', 1, '{VorDemUpdate:O}');

            INSERT INTO dbo.Benutzer (PersonId, Anmeldename, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm)
                 SELECT p.Id,
                        CASE
                            WHEN p.Kuerzel = N'sa'
                            THEN N'superadmin'
                            ELSE p.Kuerzel
                        END,
                        'test',
                        CASE
                            WHEN p.Kuerzel = N'sa'
                            THEN 1
                            ELSE 0
                        END,
                        0, p.AngelegtAm
                   FROM dbo.Person p;

            INSERT INTO dbo.BenutzerEreignis (BetroffenerBenutzerId, Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, Art, NeuerWert)
                 SELECT jb.Id, '{VorDemUpdate:O}', '{VorDemUpdate:O}', 0, sa.Id, 'benutzer.angelegt', N'{"{"}"kuerzel":"jb"{"}"}'
                   FROM dbo.Benutzer jb
                  CROSS JOIN dbo.Benutzer sa
                  WHERE jb.Anmeldename = N'jb'
                    AND sa.IstSuperadmin = 1;
            """);
        const string ZeileVonJb = """
            SELECT CONCAT(e.Nr, '|', e.Art, '|', CONVERT(VARCHAR(40), e.Zeitpunkt, 127), '|', e.BenutzerId, '|', e.NeuerWert)
              FROM dbo.BenutzerEreignis e
              JOIN dbo.Benutzer         b ON b.Id = e.BetroffenerBenutzerId
             WHERE b.Anmeldename = N'jb';
            """;
        var zeileVorher = await Datenbank.LiesWertAsync(verbindung, ZeileVonJb);
        await new MigrationenEinspielen().EinspielenAsync(verbindung, NachDemUpdate);
        var sa = await SuperadminAsync(verbindung);
        var angelegt = await new BenutzerAnlegen(new BenutzerRepository(verbindung), new GestelltesPasswortverfahren(), new GestellteUhr(NachDemUpdate))
            .AnlegenAsync(sa, new Benutzerrohangaben("ab", "ab", "Anna Berg", "Marke-7f3a-Passwort"));
        var lesen = new BenutzerVerlaufLesen(new BenutzerverlaufRepository(verbindung));

        var verlaufJb = await lesen.LiesAsync(sa, "jb", new Abfragewert(null, false));
        var verlaufAb = await lesen.LiesAsync(sa, "ab", new Abfragewert(null, false));

        Assert.That(angelegt.Ausgang, Is.EqualTo(Anlegeausgang.BenutzerAngelegt));
        Assert.That(Beschreibe(verlaufJb), Is.EqualTo(new[] { $"{VorDemUpdate:O} benutzer.angelegt sa/Superadmin {{}}" }));
        Assert.That(Beschreibe(verlaufAb), Is.EqualTo(new[] { $"{NachDemUpdate:O} benutzer.angelegt sa/Superadmin {{}}" }));
        Assert.That(await Datenbank.LiesWertAsync(verbindung, ZeileVonJb), Is.EqualTo(zeileVorher), "die Ereigniszeile von jb Zeichen für Zeichen");
        Assert.That((string)zeileVorher!, Does.EndWith("|{\"kuerzel\":\"jb\"}"));
    }

    private static async Task<AngemeldeterBenutzer> SuperadminAsync(string verbindung)
    {
        var ids = (string)(await Datenbank.LiesWertAsync(verbindung,
            "SELECT CONCAT(b.Id, '|', b.PersonId) FROM dbo.Benutzer b WHERE b.IstSuperadmin = 1;"))!;
        var teile = ids.Split('|');
        return new AngemeldeterBenutzer(int.Parse(teile[0]), "superadmin", "sa", true, "idhash-sa", false, int.Parse(teile[1]), Zugangsart.Sitzung);
    }

    private static List<string> Beschreibe(Verlaufsergebnis ergebnis)
    {
        Assert.That(ergebnis, Is.TypeOf<Verlaufsergebnis.VerlaufGeliefert>());
        var zeilen = new List<string>();
        foreach (var eintrag in ((Verlaufsergebnis.VerlaufGeliefert)ergebnis).Eintraege)
        {
            var durch = "null";
            if (eintrag.Durch is not null)
            {
                durch = $"{eintrag.Durch.Kuerzel}/{eintrag.Durch.Name}";
            }

            var zahlen = new List<string>();
            foreach (var paar in eintrag.Zusatz)
            {
                zahlen.Add($"{paar.Key}={paar.Value}");
            }

            zeilen.Add($"{eintrag.Zeitpunkt.ToUniversalTime():O} {eintrag.Art} {durch} {{{string.Join(",", zahlen)}}}");
        }

        return zeilen;
    }
}
