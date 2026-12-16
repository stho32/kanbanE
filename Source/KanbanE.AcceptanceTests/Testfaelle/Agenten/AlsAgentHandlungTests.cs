using System.Collections.Immutable;
using KanbanE.AcceptanceTests.Testsprache.Agenten;
using KanbanE.AcceptanceTests.Testsprache.Keys;

namespace KanbanE.AcceptanceTests.Testfaelle.Agenten;

// R00111 K6–K9 (I0032, F0064, B1119): die Handlung trägt die Person, der Benutzer des Keys bleibt, und der Kopf erweitert keine Rechte.
[TestFixture]
[Category("Akzeptanz")]
public sealed class AlsAgentHandlungTests
{
    // Spalten mit Personen- oder Benutzerbezug, die keine Handlung der Schreibwege festhalten, mit dem Grund.
    private static Dictionary<string, string> KeineHandlungsspalte() => new()
    {
        ["dbo.Benutzer.PersonId"] = "die Person des Benutzers selbst",
        ["dbo.AufgabeZustaendige.PersonId"] = "wer zuständig ist, nicht wer handelt",
        ["dbo.Kuerzelregister.PersonId"] = "Besitzerin des Kürzels",
        ["dbo.Kuerzelregister.AbgeloestVonBenutzerId"] = "Kürzelwechsel nur mit Sitzung",
        ["dbo.PersonEreignis.PersonId"] = "Zielperson des Zustandswechsels, nur mit Sitzung",
        ["dbo.PersonEreignis.BenutzerId"] = "Zustandswechsel nur mit Sitzung",
        ["dbo.Person.AngelegtVonBenutzerId"] = "POST /api/personen schreibt nur den Benutzer des Keys (ohne Personenspalte)",
        ["dbo.ApiKey.BenutzerId"] = "Eigentümer des Keys",
        ["dbo.ApiKey.ZuletztAlsPersonId"] = "Nutzungsvermerk (K15), kein Schreibweg einer Handlung",
        ["dbo.Sitzung.BenutzerId"] = "Sitzung des Benutzers",
        ["dbo.BoardRecht.BenutzerId"] = "Rechte des Benutzers, nie der handelnden Person",
        ["dbo.BoardNutzung.BenutzerId"] = "zuletzt benutzte Boards des Benutzers, nur mit Sitzung",
        ["dbo.BenutzerEreignis.PersonId"] = "Ereignisse der Benutzerverwaltung, nur mit Sitzung",
        ["dbo.BenutzerEreignis.BenutzerId"] = "Ereignisse der Benutzerverwaltung, nur mit Sitzung",
        ["dbo.Benutzervorliebe.BenutzerId"] = "Vorlieben des Benutzers, nur mit Sitzung",
        ["dbo.Ablage.AbgeloestVonBenutzerId"] = "Ablage nur mit Sitzung",
        ["dbo.Ablage.FestgelegtVonBenutzerId"] = "Ablage nur mit Sitzung",
        ["dbo.Anwendung.GeaendertVonBenutzerId"] = "Anwendungsregister nur mit Sitzung",
        ["dbo.Anwendungskuerzelregister.AbgeloestVonBenutzerId"] = "Anwendungsregister nur mit Sitzung",
        ["dbo.Benutzer.AngelegtVonBenutzerId"] = "Benutzerverwaltung nur mit Sitzung",
        ["dbo.BenutzerEreignis.BetroffenerBenutzerId"] = "Benutzerverwaltung nur mit Sitzung",
        ["dbo.Board.ArchiviertVonBenutzerId"] = "Archivieren nur mit Sitzung",
        ["dbo.GitRemote.GeaendertVonBenutzerId"] = "Git-Remotes nur mit Sitzung",
        ["dbo.Klassenvorgabe.GeaendertVonBenutzerId"] = "Klassenvorgabe nur mit Sitzung",
        ["dbo.Signaleinrichtung.GeaendertVonBenutzerId"] = "Signale einrichten nur mit Sitzung",
        ["dbo.Transkriptvorgabe.GesetztVonBenutzerId"] = "Transkripte nur mit Sitzung",
        ["dbo.BoardTranskriptwert.GesetztVonBenutzerId"] = "Transkripte nur mit Sitzung",
        ["dbo.BoardKlasse.AngelegtVonBenutzerId"] = "Klassen des Boards nur mit Sitzung",
        ["dbo.BoardKlasse.GeaendertVonBenutzerId"] = "Klassen des Boards nur mit Sitzung",
        ["dbo.BoardKlassenwahl.GesetztVonBenutzerId"] = "Klassen des Boards nur mit Sitzung",
        ["dbo.Klasse.ErstmalsVonBenutzerId"] = "Klassenvorgabe der Instanz nur mit Sitzung",
        ["dbo.BoardBerichtsbasis.AngelegtVonBenutzerId"] = "Berichtsbasis nur mit Sitzung",
        ["dbo.BoardBerichtsbasis.GeaendertVonBenutzerId"] = "Berichtsbasis nur mit Sitzung",
        ["dbo.BoardTermin.AngelegtVonBenutzerId"] = "Termine des Boards nur mit Sitzung",
        ["dbo.BoardTermin.GeaendertVonBenutzerId"] = "Termine des Boards nur mit Sitzung",
        ["dbo.BoardFever.AngelegtVonBenutzerId"] = "Fever des Boards nur mit Sitzung",
        ["dbo.BoardFever.GeaendertVonBenutzerId"] = "Fever des Boards nur mit Sitzung",
        ["dbo.BoardAnwendung.GebundenVonBenutzerId"] = "Anwendungen des Boards nur mit Sitzung",
    };

    [Test]
    public async Task Wenn_entw_ueber_den_Key_eine_Aufgabe_anlegt_dann_nennt_die_Historie_entw_als_Person_und_mi_als_Benutzer()
    {
        await using var fall = await AlsAgent.GegebenAsync();

        var alsAgent = await fall.LegeAufgabeAnAsync("Release prüfen", "entw");
        var ohneKopf = await fall.LegeAufgabeAnAsync("Freigabe");

        Assert.That(alsAgent.Status, Is.EqualTo(201), alsAgent.Inhalt);
        Assert.That(ohneKopf.Status, Is.EqualTo(201), ohneKopf.Inhalt);
        var historie = await fall.LiesTextAsync("""
            SELECT STRING_AGG(CONCAT(a.Titel, ':', p.Kuerzel, '/', b.Anmeldename), ',') WITHIN GROUP (ORDER BY a.Titel)
              FROM dbo.AufgabeEreignis e
              JOIN dbo.Aufgabe         a ON a.Id = e.AufgabeId
              JOIN dbo.Person          p ON p.Id = e.PersonId
              JOIN dbo.Benutzer        b ON b.Id = e.BenutzerId
             WHERE e.Art = 'aufgabe.angelegt'
               AND a.Titel IN ('Release prüfen', 'Freigabe');
            """);
        Assert.That(historie, Is.EqualTo("Freigabe:mi/mi,Release prüfen:entw/mi"));
    }

    // K7: jeder Schreibweg der festen Liste, mit „factory“ und X-KanbanE-Wer: entw.
    [Test]
    public async Task Wenn_entw_jeden_Schreibweg_der_Liste_ruft_dann_steht_in_jeder_geschriebenen_Zeile_entw_und_der_Benutzer_ist_mi()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var entw = (await fall.PersonIdAsync("entw")).ToString();
        var mi = await fall.LiesTextAsync("SELECT Id FROM dbo.Benutzer WHERE Anmeldename = 'mi'");
        var vorher = await fall.LiesHandlungszeilenAsync();
        var jetzt = vorher;
        var verstoesse = new List<string>();
        var ohneZeile = new List<string>();

        var folge = await fall.SpieleAlleSchreibwegeAsync(fall.Keys.Entwicklung, fall.Factory, null, "ka", ["entw"], async (weg, antwort) =>
        {
            var danach = await fall.LiesHandlungszeilenAsync();
            var geschrieben = danach.Where(zeile => !jetzt.TryGetValue(zeile.Key, out var alt) || alt != zeile.Value).ToList();
            jetzt = danach;
            verstoesse.AddRange(geschrieben.Where(zeile => zeile.Value.Person is not null && zeile.Value.Person != entw).Select(zeile => $"{weg}: {zeile.Key} Person {zeile.Value.Person}"));
            verstoesse.AddRange(geschrieben.Where(zeile => zeile.Value.Benutzer != mi).Select(zeile => $"{weg}: {zeile.Key} Benutzer {zeile.Value.Benutzer}"));
            var hatPersonenzeile = geschrieben.Any(zeile => zeile.Value.Person is not null);
            if (!hatPersonenzeile)
            {
                ohneZeile.Add(weg);
            }
        });

        Assert.That(folge.Where(schritt => schritt.Status >= 300).Select(schritt => $"{schritt.Weg}: {schritt.Status} {schritt.Code}"), Is.Empty, "jeder Weg gelingt mit dem Kopf");
        Assert.That(verstoesse, Is.Empty, "jede geschriebene Zeile nennt entw und mi");
        Assert.That(ohneZeile.Distinct(), Is.EquivalentTo(AlsAgent.WegeOhnePersonenzeile), "Positivkontrolle: jeder andere Weg hat mindestens eine Zeile mit Personenspalte geschrieben");
        Assert.That(folge.Select(schritt => schritt.Weg).Distinct(), Is.EquivalentTo(await fall.SchreibwegeDerInstanzAsync()),
            "Positivkontrolle: gefahrene Wege = Schreibwege der Instanz; ein neuer Weg macht den Test rot, bis er abgetastet ist");
        Assert.That(AlsAgent.AlleSchreibwege, Has.Count.EqualTo(28));
    }

    // Die Abtastung fängt eine Schreibstelle, die die Person weiter aus dem Benutzer ableitet: ohne Kopf ist sie mi, mit Kopf muss sie entw sein.
    [Test]
    public async Task Wenn_die_Spalten_der_Datenbank_gelesen_werden_dann_ist_jede_Person_und_Benutzerspalte_eingeordnet()
    {
        await using var fall = await AlsAgent.GegebenAsync();

        var ohneEinordnung = await fall.SpaltenOhneEinordnungAsync(KeineHandlungsspalte());

        Assert.That(string.Join("\n", ohneEinordnung), Is.Empty, "eine neue Spalte mit Personen- oder Benutzerbezug braucht Handlungsspalte oder Grund");
        Assert.That(AlsAgent.Handlungsspalten, Has.Length.GreaterThanOrEqualTo(10));
    }

    // K8: der Kopf erweitert keine Rechte — Status und Fehlercode je Weg sind mit und ohne Kopf dieselben, an Boards ohne Recht, mit Leserecht und mit Bearbeitungsrecht.
    // Je Aufruf ein frisches Board: das Schreiben der Board-Info ist gedrosselt und würde eine zweite Folge am selben Board verfälschen.
    [Test]
    public async Task Wenn_jeder_Schreibweg_mit_und_ohne_Kopf_an_drei_Boards_laeuft_dann_sind_Status_und_Fehlercode_gleich()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        string[][] koepfe = [[], ["mi"], ["entw"]];
        (string Name, byte? Stufe)[] arten = [("Fremd", null), ("Lesen", 1), ("Entw", 2)];

        foreach (var (name, stufe) in arten)
        {
            var folgen = new List<IReadOnlyList<(string Weg, int Status, string Code)>>();
            var lesewege = new List<IReadOnlyList<(int Status, string Code)>>();
            for (var nummer = 0; nummer < koepfe.Length; nummer++)
            {
                var ziel = await fall.Keys.LegeBoardMitStufeVonMiAnAsync($"{name}{nummer}", stufe);
                var kuerzel = $"{name[..1].ToLowerInvariant()}{nummer}";
                folgen.Add(await fall.SpieleAlleSchreibwegeAsync(ziel, fall.Factory, null, kuerzel, koepfe[nummer]));
                var antworten = new List<(int, string)>();
                foreach (var pfad in KeyAufrufe.Lesewege(ziel))
                {
                    var antwort = await fall.RufeAsync("GET", pfad, null, koepfe[nummer]);
                    antworten.Add((antwort.Status, KeyAufrufe.FehlercodeOderLeer(antwort)));
                }

                lesewege.Add(antworten);
            }

            Assert.That(folgen[1], Is.EqualTo(folgen[0]), $"{name}: eigenes Kürzel wie ohne Kopf");
            Assert.That(folgen[2], Is.EqualTo(folgen[0]), $"{name}: Agent wie ohne Kopf");
            Assert.That(lesewege[2], Is.EqualTo(lesewege[0]), $"{name}: Lesewege mit Agent wie ohne Kopf");
            Assert.That(folgen[0].Select(schritt => schritt.Weg).Distinct(), Is.EquivalentTo(AlsAgent.AlleSchreibwege), $"{name}: Positivkontrolle");
            Assert.That(lesewege[0], Has.Count.EqualTo(6), $"{name}: Positivkontrolle");
        }
    }

    // K8, Matrix E4: wer als Agent ein Board anlegt, macht den Benutzer des Keys zum Administrator, nie die Person entw.
    [Test]
    public async Task Wenn_entw_ein_Board_anlegt_dann_ist_mi_Administrator_und_das_Ereignis_nennt_entw()
    {
        await using var fall = await AlsAgent.GegebenAsync();

        var angelegt = await fall.RufeAsync("POST", "/api/boards", KeyAufrufe.Koerper(new { titel = "Agentenboard" }), "entw");

        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        var rechte = await fall.LiesTextAsync("""
            SELECT STRING_AGG(CONCAT(b.Anmeldename, ':', r.Stufe), ',')
              FROM dbo.BoardRecht r
              JOIN dbo.Board      o ON o.Id = r.BoardId
              JOIN dbo.Benutzer   b ON b.Id = r.BenutzerId
             WHERE o.Slug = 'agentenboard';
            """);
        Assert.That(rechte, Does.StartWith("mi:"), "nur mi hat ein Recht");
        Assert.That(rechte, Does.Not.Contain(","), "sonst niemand");
        var ereignis = await fall.LiesTextAsync("""
            SELECT CONCAT(p.Kuerzel, '/', b.Anmeldename)
              FROM dbo.BoardEreignis e
              JOIN dbo.Board         o ON o.Id = e.BoardId
              JOIN dbo.Person        p ON p.Id = e.PersonId
              JOIN dbo.Benutzer      b ON b.Id = e.BenutzerId
             WHERE o.Slug = 'agentenboard'
               AND e.Art = 'board.angelegt';
            """);
        Assert.That(ereignis, Is.EqualTo("entw/mi"));
    }

    // Matrix E5: Zusatzfelder bestimmen nie, wer handelt oder wem etwas gehört.
    [Test]
    public async Task Wenn_ein_Aufruf_Personen_im_Koerper_mitsendet_dann_bleibt_die_Person_der_Kopf_und_der_Benutzer_mi()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var koerper = KeyAufrufe.Koerper(new
        {
            titel = "Mit Zusatzfeldern", board = fall.Keys.Entwicklung.Slug, spalte = fall.Keys.Entwicklung.Spalte,
            person = "jb", personId = 1, autor = "jb", handelnde = "sa", benutzerId = 1, gesetztVon = "jb", ueber = new { kuerzel = "lb" }
        });

        var antwort = await fall.RufeAsync("POST", "/api/aufgaben", koerper, "entw");

        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        var zeile = await fall.LiesTextAsync("""
            SELECT CONCAT(p.Kuerzel, '/', b.Anmeldename)
              FROM dbo.AufgabeEreignis e
              JOIN dbo.Aufgabe         a ON a.Id = e.AufgabeId
              JOIN dbo.Person          p ON p.Id = e.PersonId
              JOIN dbo.Benutzer        b ON b.Id = e.BenutzerId
             WHERE a.Titel = 'Mit Zusatzfeldern'
               AND e.Art = 'aufgabe.angelegt';
            """);
        Assert.That(zeile, Is.EqualTo("entw/mi"));
    }
}
