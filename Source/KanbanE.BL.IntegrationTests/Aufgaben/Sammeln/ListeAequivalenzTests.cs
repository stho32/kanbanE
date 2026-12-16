using System.Text.Json;
using KanbanE.BL.Aufgaben;
using KanbanE.BL.Aufgaben.Sammeln;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Handelnde;
using KanbanE.BL.Personen;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;
using static KanbanE.BL.IntegrationTests.Aufgaben.Sammeln.Listenwelt;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Sammeln;

// R00171 (Angriffsmatrix I0096 E5, B7, B1830): eine Liste mit einem Eintrag ist der Einzelweg — dasselbe Urteil (Code) und, wo angelegt wird, derselbe Zustand und dieselben Zeilen
// im Verlauf mit Benutzer und Person. Die Abtastung geht über die Felder von `Aufgabenanfrage` und `Anlagefelder`, über Zuständige, Eingeladene und den Superadmin.
[TestFixture]
public sealed class ListeAequivalenzTests
{
    private const string Felder = "\"klasse\":\"bug\",\"labels\":[\"UI\",\"Team\"],\"faellig\":\"2026-12-24\",\"herkunft\":[\"kd:K4\"]";

    private static readonly (string Name, string Eintragsfelder, string[] Zustaendige, string Klasse, string[] Labels, string Faellig, string[] Herkunft)[] Faelle =
    [
        ("nur der Titel", "", [], null!, null!, null!, null!),
        ("alle Felder", Felder, [], "bug", ["UI", "Team"], "2026-12-24", ["kd:K4"]),
        ("Klasse allein", "\"klasse\":\"feature\"", [], "feature", null!, null!, null!),
        ("Klasse unbekannt", "\"klasse\":\"nie\"", [], "nie", null!, null!, null!),
        ("Klasse mit anderer Schreibweise", "\"klasse\":\"BUG\"", [], "BUG", null!, null!, null!),
        ("Labels doppelt", "\"labels\":[\"ui\",\"ui\"]", [], null!, ["ui", "ui"], null!, null!),
        ("Labels in anderer Schreibweise doppelt", "\"labels\":[\"UI\",\"ui\"]", [], null!, ["UI", "ui"], null!, null!),
        ("Fälligkeit ungültig", "\"faellig\":\"2026-02-30\"", [], null!, null!, "2026-02-30", null!),
        ("Fälligkeit im falschen Format", "\"faellig\":\"24.12.2026\"", [], null!, null!, "24.12.2026", null!),
        ("Herkunft mit unbekannter Anwendung", "\"herkunft\":[\"zz:1\"]", [], null!, null!, null!, ["zz:1"]),
        ("Herkunft doppelt", "\"herkunft\":[\"kd:1\",\"kd:1\"]", [], null!, null!, null!, ["kd:1", "kd:1"]),
        ("Herkunft ohne Doppelpunkt", "\"herkunft\":[\"kd\"]", [], null!, null!, null!, ["kd"]),
        ("Zuständige bekannt", "\"zustaendige\":[\"jb\"]", ["jb"], null!, null!, null!, null!),
        ("Zuständige unbekannt", "\"zustaendige\":[\"nobody\"]", ["nobody"], null!, null!, null!, null!),
        ("Zuständige in anderer Schreibweise", "\"zustaendige\":[\"JB\"]", ["JB"], null!, null!, null!, null!),
        ("Zuständige doppelt", "\"zustaendige\":[\"jb\",\"jb\"]", ["jb", "jb"], null!, null!, null!, null!),
        ("Zuständige mit Leerzeichen", "\"zustaendige\":[\"jb \"]", ["jb "], null!, null!, null!, null!)
    ];

    [TestCaseSource(nameof(Namen))]
    public async Task E5_Wenn_ein_Eintrag_als_Liste_und_als_Einzelaufgabe_kommt_dann_gleicher_Code_und_gleicher_Zustand(string name)
    {
        var fall = Faelle.Single(eintrag => eintrag.Name == name);
        foreach (var anleger in new[] { "mi", "superadmin" })
        {
            await using var welt = await AnlegenAsync();
            var benutzer = anleger == "mi" ? welt.Mi : welt.Superadmin;
            var einzeln = await new AufgabeAnlegen(welt.Verbindung, welt.Sammel.Welt.Uhr, new LeererEreignisverteiler(), Guid.NewGuid)
                .AusfuehrenAsync(benutzer, new Aufgabenanfrage("Gleich", welt.Entwicklung, fall.Zustaendige, null, null, null,
                    new Anlagefelder(fall.Klasse, fall.Labels, fall.Faellig, fall.Herkunft)));
            var liste = await welt.FuehreAusAsync(benutzer, welt.Koerper($"{{\"titel\":\"Gleich\"{(fall.Eintragsfelder.Length == 0 ? "" : "," + fall.Eintragsfelder)}}}"));

            var codeEinzeln = Code(einzeln);
            var codeListe = Code(liste);
            Assert.That(codeListe, Is.EqualTo(codeEinzeln), $"{name} ({anleger})");
            if (codeEinzeln == "ok")
            {
                var idEinzeln = ((Aufgabenanlageergebnis.AufgabeAngelegt)einzeln).Aufgabe.Id;
                var idListe = Angelegt(liste).Zeilen[0].Id;
                Assert.That(await ZustandAsync(welt, idListe), Is.EqualTo(await ZustandAsync(welt, idEinzeln)), $"{name} ({anleger}): derselbe Zustand und Verlauf");
            }
        }
    }

    [Test]
    public async Task B7_Wenn_der_Agent_ueber_den_Key_handelt_dann_tragen_alle_Verlaufszeilen_Benutzer_und_Person_wie_am_Einzelweg()
    {
        await using var welt = await AnlegenAsync();
        var person = (int)(await Datenbank.LiesWertAsync(welt.Verbindung, """
            DECLARE @Neu TABLE (Id INT NOT NULL);

            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 OUTPUT INSERTED.Id INTO @Neu
                 VALUES (N'entw', N'Entwickler', 2, SYSDATETIMEOFFSET());

            SELECT Id
              FROM @Neu;
            """))!;
        var agent = welt.Mi with { Zugang = Zugangsart.Key, KeyId = Guid.NewGuid(), Handelnde = new Handelnder(person, "entw", "Entwickler", Personenart.Agent) };
        var einzeln = await new AufgabeAnlegen(welt.Verbindung, welt.Sammel.Welt.Uhr, new LeererEreignisverteiler(), Guid.NewGuid)
            .AusfuehrenAsync(agent, new Aufgabenanfrage("Gleich", welt.Entwicklung, [], null, null, null, new Anlagefelder("bug", ["x"], "2026-12-24", ["kd:1"])));
        var liste = await welt.FuehreAusAsync(agent, welt.Koerper("{\"titel\":\"Gleich\",\"klasse\":\"bug\",\"labels\":[\"x\"],\"faellig\":\"2026-12-24\",\"herkunft\":[\"kd:1\"]}"));

        var idListe = Angelegt(liste).Zeilen[0].Id;
        var idEinzeln = ((Aufgabenanlageergebnis.AufgabeAngelegt)einzeln).Aufgabe.Id;
        Assert.That(await ZustandAsync(welt, idListe), Is.EqualTo(await ZustandAsync(welt, idEinzeln)));
        var ohnePerson = await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.AufgabeEreignis WHERE AufgabeId = '{idListe}' AND (PersonId IS NULL OR PersonId <> {person} OR BenutzerId <> {welt.Mi.Id});");
        Assert.That(ohnePerson, Is.Zero, "jede Zeile des Verlaufs trägt den Benutzer und die handelnde Person");
    }

    [Test]
    public async Task E5_Wenn_die_Liste_ein_Eingeladener_mit_nur_Lesen_sendet_dann_antwortet_sie_wie_der_Einzelweg()
    {
        await using var welt = await AnlegenAsync();
        var einzeln = await new AufgabeAnlegen(welt.Verbindung, welt.Sammel.Welt.Uhr, new LeererEreignisverteiler(), Guid.NewGuid)
            .AusfuehrenAsync(welt.Jb, new Aufgabenanfrage("Gleich", welt.Entwicklung, [], null));

        var liste = await welt.FuehreAusAsync(welt.Jb, welt.Koerper(Texte("Gleich")));

        Assert.That(einzeln, Is.TypeOf<Aufgabenanlageergebnis.OhneBearbeitungsrecht>());
        Assert.That(liste, Is.TypeOf<Listenanlageergebnis.OhneBearbeitungsrecht>());
        Assert.That(await welt.AufgabenAsync(), Is.EqualTo(1));
    }

    public static IEnumerable<string> Namen() => Faelle.Select(fall => fall.Name);

    private static string Code(Aufgabenanlageergebnis ergebnis) => ergebnis switch
    {
        Aufgabenanlageergebnis.AufgabeAngelegt => "ok",
        Aufgabenanlageergebnis.TitelAbgelehnt => "titel.ungueltig",
        Aufgabenanlageergebnis.ZustaendigeAbgelehnt => "zustaendige.ungueltig",
        Aufgabenanlageergebnis.UnbekannteZustaendige => "zustaendige.unbekannt",
        Aufgabenanlageergebnis.StillgelegteZustaendige => "zustaendige.stillgelegt",
        Aufgabenanlageergebnis.FeldAbgelehnt feld => feld.Code,
        Aufgabenanlageergebnis.UnzulaessigeSpalte => "spalte.ungueltig",
        _ => ergebnis.GetType().Name
    };

    private static string Code(Listenanlageergebnis ergebnis) => ergebnis switch
    {
        Listenanlageergebnis.Angelegt => "ok",
        Listenanlageergebnis.EintragAbgelehnt eintrag => eintrag.Code,
        Listenanlageergebnis.KopfAbgelehnt kopf => kopf.Code,
        _ => ergebnis.GetType().Name
    };

    // Alles, was die Anlage hinterlässt, ohne Kennung und Zeit: Titel, Felder, Zuständige, Labels, Herkunft und der Verlauf nach Art, Benutzer, Person und Wert in Folge.
    private static async Task<string> ZustandAsync(Listenwelt welt, Guid id)
    {
        var abfragen = new[]
        {
            $"SELECT CONCAT(a.Titel, '|', a.KlasseId, '|', a.Faellig, '|', a.Version) FROM dbo.Aufgabe a WHERE a.Id = '{id}'",
            $"SELECT STRING_AGG(CAST(z.PersonId AS NVARCHAR(20)) COLLATE DATABASE_DEFAULT, ',') WITHIN GROUP (ORDER BY z.PersonId) FROM dbo.AufgabeZustaendige z WHERE z.AufgabeId = '{id}'",
            $"SELECT STRING_AGG(CAST(CONCAT(l.Position, ':', l.Label, ':', l.Faltschluessel) AS NVARCHAR(MAX)) COLLATE DATABASE_DEFAULT, ',') WITHIN GROUP (ORDER BY l.Position) FROM dbo.AufgabeLabel l WHERE l.AufgabeId = '{id}'",
            $"SELECT STRING_AGG(CAST(CONCAT(h.AnwendungId, ':', h.Verweis) AS NVARCHAR(MAX)) COLLATE DATABASE_DEFAULT, ',') WITHIN GROUP (ORDER BY h.AnwendungId, h.Verweis) FROM dbo.AufgabeHerkunft h WHERE h.AufgabeId = '{id}'",
            $"SELECT STRING_AGG(CAST(CONCAT(e.Art, ':', e.BenutzerId, ':', e.PersonId, ':', e.AlterWert, ':', e.NeuerWert) AS NVARCHAR(MAX)) COLLATE DATABASE_DEFAULT, ';') WITHIN GROUP (ORDER BY e.Nr) FROM dbo.AufgabeEreignis e WHERE e.AufgabeId = '{id}' AND e.Art <> 'aufgabe.angelegt'",
            $"SELECT STRING_AGG(CAST(CONCAT(e.Art, ':', e.BenutzerId, ':', e.PersonId) AS NVARCHAR(MAX)) COLLATE DATABASE_DEFAULT, ';') WITHIN GROUP (ORDER BY e.Nr) FROM dbo.AufgabeEreignis e WHERE e.AufgabeId = '{id}' AND e.Art = 'aufgabe.angelegt'"
        };
        var teile = new List<string>();
        foreach (var abfrage in abfragen)
        {
            teile.Add(Convert.ToString(await Datenbank.LiesWertAsync(welt.Verbindung, abfrage)) ?? "");
        }

        return string.Join(" // ", teile);
    }
}
