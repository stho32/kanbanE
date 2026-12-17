using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

[TestFixture]
public class ArchitekturTests
{
    private static readonly string[] VerboteneOberordner =
    [
        "Operations", "Integrations", "Models", "Interfaces", "Common", "Shared", "Helpers", "Utils", "Services", "Extensions", "Dtos"
    ];

    private static readonly string[] Testhilfeordner = ["Testhilfen", "Architektur"];

    private readonly Quelltext _quelle = Quelltext.Finde();

    [Test]
    public void R1_die_solution_enthaelt_genau_die_sechs_projekte_aus_adr_0009()
    {
        string[] erwartet =
        [
            "KanbanE.AcceptanceTests", "KanbanE.BL", "KanbanE.BL.IntegrationTests", "KanbanE.BL.Tests", "KanbanE.Tools", "KanbanE.Web"
        ];

        Assert.That(_quelle.ProjekteDerSolution(), Is.EqualTo(erwartet));
    }

    [Test]
    public void R2_die_bl_verweist_weder_auf_ein_projekt_noch_auf_asp_net_core()
    {
        Assert.Multiple(() =>
        {
            Assert.That(_quelle.Projektverweise("KanbanE.BL"), Is.Empty);
            Assert.That(_quelle.Paketverweise("KanbanE.BL").Where(name => name.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal)), Is.Empty);
        });
    }

    [Test]
    public void R2_kein_quelltext_der_bl_nutzt_asp_net_core()
    {
        var mitAspNetCore = _quelle.DateienMitText("KanbanE.BL", "Microsoft.AspNetCore");

        Assert.That(mitAspNetCore, Is.Empty);
    }

    [Test]
    public void R2_kein_testprojekt_bindet_die_web_assembly()
    {
        string[] testprojekte = ["KanbanE.BL.Tests", "KanbanE.BL.IntegrationTests", "KanbanE.AcceptanceTests"];

        foreach (var testprojekt in testprojekte)
        {
            Assert.That(_quelle.Projektverweise(testprojekt), Does.Not.Contain("KanbanE.Web"), testprojekt);
        }
    }

    [Test]
    public void R3_die_obersten_ordner_der_bl_sind_topics_und_keine_technischen_sammelordner()
    {
        var verboten = _quelle.ObersteOrdner("KanbanE.BL").Intersect(VerboteneOberordner);

        Assert.That(verboten, Is.Empty);
    }

    [Test]
    public void R4_sql_client_steht_nur_im_datenzugriff_in_den_migrationen_oder_in_einem_repository()
    {
        var abseits = _quelle.DateienMitText("KanbanE.BL", "Microsoft.Data.SqlClient")
            .Where(pfad => !pfad.StartsWith("Datenzugriff" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            .Where(pfad => !pfad.StartsWith("Migrationen" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            .Where(pfad => !Path.GetFileNameWithoutExtension(pfad).EndsWith("Repository", StringComparison.Ordinal));

        Assert.That(abseits, Is.Empty);
    }

    [TestCase("Board", "Boards/BoardRepository.cs")]
    // dbo.Spalte schreiben zwei Stellen (Anlegen des Boards, Spalten einrichten): SpaltenSperrenTests.
    [TestCase("BoardRecht", "Boards/Rechte/RechteRepository.cs")]
    [TestCase("Nummernkreis", "Nummernkreise/NummernkreisRepository.cs")]
    [TestCase("BoardEreignis", "Ereignisse/EreignisRepository.cs")]
    [TestCase("BenutzerEreignis", "Ereignisse/BenutzerEreignisRepository.cs")]
    [TestCase("BoardNutzung", "Boards/Nutzung/BoardnutzungRepository.cs")]
    [TestCase("BoardInfo", "Boards/Info/BoardInfoRepository.cs")]
    [TestCase("Platz", "Boards/Platzierung/PlatzRepository.cs")]
    [TestCase("Aufgabe", "Aufgaben/AufgabenRepository.cs")]
    [TestCase("AufgabeZustaendige", "Aufgaben/AufgabenRepository.cs")]
    [TestCase("AufgabeBeschreibung", "Aufgaben/AufgabenRepository.cs")]
    [TestCase("AufgabeLabel", "Aufgaben/AufgabenRepository.cs")]
    [TestCase("Klasse", "Klassenvorgabe/KlassenRepository.cs")]
    [TestCase("AufgabeHerkunft", "Aufgaben/AufgabenRepository.cs")]
    [TestCase("AufgabeFortschritt", "Aufgaben/Fortschritt/FortschrittRepository.cs")]
    [TestCase("AufgabeReservierung", "Aufgaben/Reservierung/ReservierungRepository.cs")]
    // I0109 (ADR-0120 Invariante 1): nur das Topic Aufgaben/Abhaengigkeiten schreibt die beiden Kantentabellen und die Wächterzeile.
    [TestCase("AufgabeBraucht", "Aufgaben/Abhaengigkeiten/AbhaengigkeitRepository.cs")]
    [TestCase("AufgabeVerwandt", "Aufgaben/Abhaengigkeiten/AbhaengigkeitRepository.cs")]
    [TestCase("AufgabeEreignis", "Ereignisse/EreignisRepository.cs")]
    [TestCase("Spaltenwechsel", "Ereignisse/EreignisRepository.cs")]
    [TestCase("Transkriptvorgabe", "Transkripterfassung/TranskripterfassungRepository.cs")]
    [TestCase("BoardTranskriptwert", "Transkripterfassung/TranskripterfassungRepository.cs")]
    public void R4_jede_Boardtabelle_hat_genau_ein_schreibendes_Repository(string tabelle, string repository)
    {
        var dateien = _quelle.QuelldateienMit("KanbanE.BL", Schreibzugriff(tabelle).IsMatch);

        var erwarteterPfad = repository.Replace('/', Path.DirectorySeparatorChar);
        Assert.That(dateien, Is.EqualTo(new[] { erwarteterPfad }));
    }

    // ADR-0120 Invariante 4: genau ein Text sagt, wann ein Vorgänger offen ist. `Wartesicht` ruft ihn, Fenster und Karte rufen `Wartesicht` — niemand ruft `Erledigtsicht.Offen` für diese Frage
    // an anderer Stelle und niemand setzt die Erledigt-Regel für Vorgänger selbst zusammen.
    [Test]
    public void R4_genau_ein_Text_sagt_wann_ein_Vorgaenger_offen_ist()
    {
        var wartesichtRufer = _quelle.QuelldateienMit("KanbanE.BL", text => text.Contains("Wartesicht.Offen(", StringComparison.Ordinal));
        var erledigtRufer = _quelle.QuelldateienMit("KanbanE.BL", text => text.Contains("Erledigtsicht.Offen(", StringComparison.Ordinal));

        Assert.That(erledigtRufer, Is.EqualTo(new[] { Path.Combine("Boards", "Platzierung", "Wartesicht.cs") }), "nur Wartesicht ruft die Erledigt-Regel für „Vorgänger offen“");
        Assert.That(wartesichtRufer, Is.EqualTo(new[] { Path.Combine("Aufgaben", "Lesen", "Abhaengigkeitensicht.cs"), Path.Combine("Boards", "Ansicht", "Kartenwartet.cs") }),
            "Fenster (Leseantwort) und Karte rufen dasselbe Fragment");
    }

    [Test]
    public void R4_nur_Boards_Spaltenverweise_und_Loeschhistorie_lesen_Plaetze_und_nur_die_Platzierung_zieht_PlatzOben()
    {
        var platzleser = _quelle.QuelldateienMit("KanbanE.BL", text => text.Contains("FROM dbo.Platz", StringComparison.Ordinal));
        var aufgabenleser = _quelle.QuelldateienMit("KanbanE.BL", text => text.Contains("JOIN dbo.Aufgabe ", StringComparison.Ordinal));
        var folge = _quelle.QuelldateienMit("KanbanE.BL", text => text.Contains("NEXT VALUE FOR dbo.PlatzOben", StringComparison.Ordinal));

        Assert.That(platzleser, Is.EquivalentTo(new[] { Path.Combine("Boards", "Ansicht", "BoardleseRepository.cs"),
            Path.Combine("Boards", "Archivierung", "ArchivierteBoardsRepository.cs"),
            Path.Combine("Boards", "Uebersicht", "BoarduebersichtRepository.cs"),
            Path.Combine("Boards", "Platzierung", "Aufgabensichtbarkeit.cs"),
            Path.Combine("Boards", "Platzierung", "Erledigtsicht.cs"),
            Path.Combine("Boards", "Platzierung", "PlatzRepository.cs"),
            Path.Combine("Boards", "Spalten", "Spaltenverweise.cs"),
            Path.Combine("Aufgaben", "Ziehen", "Zugkandidaten.cs"),
            Path.Combine("Aufgaben", "Reservierung", "BoardReservierungenRepository.cs"),
            Path.Combine("Ereignisse", "EreignisRepository.cs") }));
        // Das SchluesselRepository liest die Karte seines Schlüssels samt Platz (Treffer beim Anlegen, ADR-0100); die Aufgabenliste liest Aufgabe und Platz für die Seite und die Zahl aus den
        // Rechten (ADR-0123 Entscheidung 4); sonst liest nur die Boardansicht Aufgabe und Platz zusammen.
        // Die Leser der Abhängigkeiten (ADR-0120, A00179: die Leseantwort in Aufgaben, der Wartehinweis der Karte in Boards/Ansicht) lesen die Aufgabe des Gegenstücks für Nummer und Titel; ihre Sichtbarkeit steht in derselben Anweisung.
        Assert.That(aufgabenleser, Is.EqualTo(new[] { Path.Combine("Aufgaben", "Lesen", "Abhaengigkeitensicht.cs"), Path.Combine("Aufgaben", "Liste", "AufgabenlisteRepository.cs"), Path.Combine("Aufgaben", "Reservierung", "BoardReservierungenRepository.cs"), Path.Combine("Aufgaben", "Schluessel", "SchluesselRepository.cs"),
            Path.Combine("Boards", "Ansicht", "BoardleseRepository.cs"), Path.Combine("Boards", "Ansicht", "Kartenwartet.cs") }));
        Assert.That(folge, Is.EqualTo(new[] { Path.Combine("Boards", "Platzierung", "PlatzRepository.cs") }));
    }

    private static Regex Schreibzugriff(string tabelle)
    {
        var muster = $@"\b(?:INSERT\s+(?:INTO\s+)?|UPDATE\s+|DELETE\s+(?:FROM\s+)?|MERGE\s+(?:INTO\s+)?)dbo\.{tabelle}\b";
        return new Regex(muster, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    [Test]
    public void R4_der_Superadmin_Notweg_ist_nur_am_Programmeinstieg_verdrahtet()
    {
        var host = _quelle.QuelldateienMit("KanbanE.Web", text =>
            Regex.IsMatch(text, @"\b(SuperadminNotweg|ErsetzeSuperadminPasswortAsync|SuperadminNotwegStart)\b"));
        var bl = _quelle.QuelldateienMit("KanbanE.BL", text =>
            Regex.IsMatch(text, @"\bErsetzeSuperadminPasswortAsync\b"));

        Assert.That(host, Is.EquivalentTo(new[] { "Program.cs", Path.Combine("Start", "SuperadminNotwegStart.cs") }));
        Assert.That(bl, Is.EquivalentTo(new[]
        {
            Path.Combine("Benutzer", "IBenutzerRepository.cs"),
            Path.Combine("Benutzer", "NotwegBenutzerRepository.cs"),
            Path.Combine("Benutzer", "Notweg", "SuperadminNotweg.cs")
        }));
    }

    [Test]
    public void R4_keine_Migration_setzt_die_Folge_der_obersten_Plaetze_zurueck()
    {
        var ordner = Path.Combine(_quelle.Wurzel.FullName, "KanbanE.BL", "Migrationen");
        var aendertFolge = new Regex(@"\bALTER\s+SEQUENCE\s+(?:\[?dbo\]?\s*\.\s*)?\[?PlatzOben\]?\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        var migrationen = Directory.GetFiles(ordner, "*.sql");
        Assert.That(migrationen, Is.Not.Empty);
        Assert.That(migrationen.Where(datei => aendertFolge.IsMatch(File.ReadAllText(datei))), Is.Empty);
    }

    [Test]
    public void R4_nur_das_BoardRepository_schreibt_das_Board_und_kein_UPDATE_setzt_seinen_Slug()
    {
        var source = _quelle.Wurzel.FullName;
        var boardRepository = Path.Combine(source, "KanbanE.BL", "Boards", "BoardRepository.cs");
        var dateien = Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories)
            .Where(IstSqlQuelleDesProgramms).ToArray();
        var schreiber = dateien.Where(datei => SchreibtBoard(File.ReadAllText(datei))).ToArray();
        Assert.That(schreiber, Is.EquivalentTo(new[] { boardRepository }));
        Assert.That(File.ReadAllText(boardRepository), Does.Match(@"(?i)\bSET\s+Titel\s*="));
        var loeschmarken = Regex.Matches(File.ReadAllText(boardRepository), @"(?i)\bGeloeschtAm\s*=");
        Assert.That(loeschmarken, Has.Count.EqualTo(1), "Genau eine Schreibstelle für die Löschmarke des Boards.");
        Assert.That(dateien.Where(datei => SetztBoardSlug(File.ReadAllText(datei))), Is.Empty);
    }

    [TestCase("UPDATE dbo.Board SET Titel = @titel, Slug = @slug WHERE Id = @id;")]
    [TestCase("UPDATE b SET b.[Slug] = @slug FROM [dbo].[Board] AS b WHERE b.Id = @id;")]
    public void R4_der_Slugwaechter_erkennt_Schreibungen_direkt_und_ueber_einen_Alias(string sql)
    {
        Assert.That(SchreibtBoard(sql), Is.True);
        Assert.That(SetztBoardSlug(sql), Is.True);
        Assert.That(SetztBoardSlug("UPDATE dbo.Board SET Titel = @Titel WHERE Slug = @Slug;"), Is.False);
        Assert.That(SetztBoardSlug("UPDATE dbo.Andere SET Slug = @Slug;"), Is.False);
    }

    private static bool IstSqlQuelleDesProgramms(string datei)
    {
        var extension = Path.GetExtension(datei);
        var teilpfade = datei.Split(Path.DirectorySeparatorChar);
        var istProduktiv = !teilpfade.Any(teil => teil is "bin" or "obj" or "KanbanE.BL.Tests" or "KanbanE.BL.IntegrationTests" or "KanbanE.AcceptanceTests");
        var istBestehendeMigration = teilpfade.Contains("Migrationen") &&
            string.CompareOrdinal(Path.GetFileName(datei), "0033") < 0;
        return istProduktiv && !istBestehendeMigration && extension is ".sql" or ".cs";
    }

    private const string BoardTabelle = @"(?:\[?dbo\]?\s*\.\s*)?\[?Board\]?(?![\w])";
    private const RegexOptions SqlMuster = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    private static bool SchreibtBoard(string sql) =>
        Regex.IsMatch(sql, $@"\b(?:INSERT\s+INTO|DELETE\s+FROM|MERGE(?:\s+INTO)?)\s+{BoardTabelle}\s", SqlMuster)
        || BoardUpdates(sql).Any();

    private static bool SetztBoardSlug(string sql) =>
        BoardUpdates(sql).Any(set => Regex.IsMatch(set, @"(?:^|,)\s*(?:\[?\w+\]?\s*\.\s*)?\[?Slug\]?\s*=", SqlMuster));

    private static IEnumerable<string> BoardUpdates(string sql)
    {
        var updates = Regex.Matches(sql, @"\bUPDATE\s+(?<ziel>[\w.\[\]]+)\s+SET\s+(?<set>.*?)(?=\bFROM\b|\bWHERE\b|;)(?<rest>[^;]*)",
            SqlMuster | RegexOptions.Singleline);
        foreach (Match update in updates)
        {
            var ziel = update.Groups["ziel"].Value;
            var istBoardTabelle = Regex.IsMatch(ziel, $"^{BoardTabelle}$", SqlMuster);
            var alias = Regex.Escape(ziel.Trim('[', ']'));
            var istBoardAlias = Regex.IsMatch(update.Groups["rest"].Value,
                $@"\bFROM\s+{BoardTabelle}\s+(?:AS\s+)?\[?{alias}\]?(?!\w)", SqlMuster);
            if (istBoardTabelle || istBoardAlias)
            {
                yield return update.Groups["set"].Value;
            }
        }
    }

    // Jede Schreibstelle eines Ereigniswerts läuft in der Abtastung von EreignisinhalteTests (Integration) mit:
    // eine neue Schreibstelle macht diesen Test rot, bis sie dort ergänzt ist (ADR-0049 Festlegung 5).
    // KarteBewegen schreibt nur Spaltenwechsel, die keinen Wert tragen.
    [Test]
    public void R4_Ereigniswerte_entstehen_nur_an_den_bekannten_Schreibstellen()
    {
        var schreibaufruf = new Regex(@"\.\s*\w*Anhaengen\w*Async\s*\(", RegexOptions.CultureInvariant);

        var schreibstellen = _quelle.QuelldateienMit("KanbanE.BL", schreibaufruf.IsMatch)
            .Where(pfad => !pfad.StartsWith("Ereignisse" + Path.DirectorySeparatorChar, StringComparison.Ordinal));

        string[] bekannte =
        [
            Path.Combine("Aufgaben", "Abhaengigkeiten", "AbhaengigkeitTransaktion.cs"),
            Path.Combine("Aufgaben", "Aendern", "Feldhistorie.cs"),
            Path.Combine("Aufgaben", "Aufgabenanlegeschritt.cs"),
            Path.Combine("Aufgaben", "Ausgliedern", "AusgliederungRepository.cs"),
            Path.Combine("Aufgaben", "Sammeln", "Sammelschreiber.cs"),
            Path.Combine("Aufgaben", "Ziehen", "Zug.cs"),
            Path.Combine("Aufgaben", "Aufgabenherkunft", "AufgabenherkunftTransaktion.cs"),
            Path.Combine("Aufgaben", "Commits", "CommitsTransaktion.cs"),
            Path.Combine("Aufgaben", "Reservierung", "AufgabeFreigeben.cs"),
            Path.Combine("Aufgaben", "Reservierung", "AufgabeReservieren.cs"),
            Path.Combine("Aufgaben", "Aufgabensignale", "AufgabensignalTransaktion.cs"),
            Path.Combine("Aufgaben", "Teilaufgaben", "Teilaufgabentransaktion.cs"),
            Path.Combine("Aufgaben", "Teilaufgaben", "Teilaufgabentransaktion.Entfernen.cs"),
            Path.Combine("Aufgaben", "Teilaufgaben", "Teilaufgabentransaktion.Wiederherstellen.cs"),
            Path.Combine("Aufgaben", "Zustaendige", "ZustaendigeTransaktion.cs"),
            Path.Combine("Boards", "Anwendungen", "AnwendungBinden.cs"),
            Path.Combine("Boards", "Anwendungen", "AnwendungLoesen.cs"),
            Path.Combine("Boards", "Termine", "TerminAendern.cs"),
            Path.Combine("Boards", "Termine", "TerminAnlegen.cs"),
            Path.Combine("Boards", "Termine", "TerminEntfernen.cs"),
            Path.Combine("Benutzer", "BenutzerRepository.Passwortaenderung.cs"),
            Path.Combine("Benutzer", "BenutzerRepository.Passwortsetzung.cs"),
            Path.Combine("Benutzer", "BenutzerRepository.cs"),
            Path.Combine("Benutzer", "NotwegBenutzerRepository.cs"),
            Path.Combine("Benutzerverwaltung", "Loeschen", "BenutzerLoeschen.cs"),
            Path.Combine("Boardklassen", "BoardklasseAendern.cs"),
            Path.Combine("Boardklassen", "BoardklasseAnlegen.cs"),
            Path.Combine("Boardklassen", "BoardklasseEntfernen.cs"),
            Path.Combine("Boardklassen", "KlassenquelleSetzen.cs"),
            Path.Combine("Boards", "Archivierung", "Boardarchivierung.cs"),
            Path.Combine("Boards", "Loeschung", "BoardLoeschen.cs"),
            Path.Combine("Boards", "Bewegen", "KarteBewegen.cs"),
            Path.Combine("Boards", "BoardAnlegen.cs"),
            Path.Combine("Boards", "Nummernkreiszuordnung", "BoardNummernkreisSetzen.cs"),
            Path.Combine("Boards", "Rechte", "Verwaltung", "AlleRechteEntziehen.cs"),
            Path.Combine("Boards", "Rechte", "Verwaltung", "RechtEntziehen.cs"),
            Path.Combine("Boards", "Rechte", "Verwaltung", "RechtSetzen.cs"),
            Path.Combine("Boards", "Berichtsbasis", "ErledigtHeisstSetzen.cs"),
            Path.Combine("Boards", "Berichtsbasis", "RechnenAbSetzen.cs"),
            Path.Combine("Boards", "Fever", "FeverSetzen.cs"),
            Path.Combine("Boards", "Spalten", "SpalteAnlegen.cs"),
            Path.Combine("Boards", "Spalten", "SpalteEinstellen.cs"),
            Path.Combine("Boards", "Spalten", "SpalteEntfernen.cs"),
            Path.Combine("Boards", "Spalten", "SpalteOrdnen.cs"),
            Path.Combine("Boards", "Spalten", "SpalteUmbenennen.cs"),
            Path.Combine("Boards", "Umbenennen", "BoardUmbenennen.cs"),
            Path.Combine("Boardkopie", "BoardDuplizieren.cs"),
            Path.Combine("Personen", "Kuerzelwechsel", "KuerzelwechselRepository.cs"),
            Path.Combine("Transkripterfassung", "BoardTranskriptSetzen.cs"),
            Path.Combine("Transkripterfassung", "BoardTranskriptZuruecksetzen.cs")
        ];
        Assert.That(schreibstellen, Is.EquivalentTo(bekannte));
    }

    // B0853 (ADR-0056 Festlegung 4, Angriffsmatrix I0229 B7): der Anlegeschritt läuft in der Transaktion des Aufrufers — keine eigene Verbindung, keine
    // Rechteprüfung —, und es gibt keinen zweiten Weg, eine Aufgabe einzufügen.
    [Test]
    public void R4_der_Anlegeschritt_oeffnet_keine_Verbindung_prueft_keine_Rechte_und_ist_der_einzige_Weg_eine_Aufgabe_einzufuegen()
    {
        var schritt = File.ReadAllText(Path.Combine(_quelle.Wurzel.FullName, "KanbanE.BL", "Aufgaben", "Aufgabenanlegeschritt.cs"));
        var einfueger = _quelle.QuelldateienMit("KanbanE.BL", text => text.Contains("_aufgaben.EinfuegenAsync(", StringComparison.Ordinal));

        Assert.That(schritt, Does.Not.Contain("RechteRepository").And.Not.Contain("Boardstufe").And.Not.Contain("MitVerbindungAsync").And.Not.Contain("SqlConnection"));
        Assert.That(einfueger, Is.EquivalentTo(new[] { Path.Combine("Aufgaben", "Aufgabenanlegeschritt.cs") }));
    }

    // Angriffsmatrix I0198 B8, I0229 B7: Recht und Sicht stehen an der einen Stelle SperreUndPruefeAsync; der Entfernen-Schritt (auch für das Ausgliedern aus einer fremden
    // Transaktion) hat keine Prüfung und darf darum nur dort gerufen werden, wo sie vorher lief: in der Teilaufgabentransaktion und im Interactor des Ausgliederns, und dort nach
    // der Prüfung der Quelle und des Zielboards im selben Rumpf. Kein Interactor spricht das Repository an.
    [Test]
    public void R4_der_Entfernen_Schritt_wird_nur_nach_Sperre_und_Recht_in_der_Teilaufgabentransaktion_und_im_Ausgliedern_gerufen()
    {
        var aufrufer = _quelle.QuelldateienMit("KanbanE.BL", text => text.Contains("EntferneSchrittAsync(", StringComparison.Ordinal));

        Assert.That(aufrufer, Is.EquivalentTo(new[]
        {
            Path.Combine("Aufgaben", "Teilaufgaben", "Teilaufgabentransaktion.Entfernen.cs"), Path.Combine("Aufgaben", "Ausgliedern", "TeilaufgabeAusgliedern.cs")
        }));
        var rumpf = File.ReadAllText(Path.Combine(_quelle.Wurzel.FullName, "KanbanE.BL", "Aufgaben", "Teilaufgaben", "Teilaufgabentransaktion.Entfernen.cs"));
        var ersteSperre = rumpf.IndexOf("await SperreUndPruefeAsync(", StringComparison.Ordinal);
        var ersterAufruf = rumpf.IndexOf("await EntferneSchrittAsync(", StringComparison.Ordinal);
        Assert.That(ersteSperre, Is.GreaterThanOrEqualTo(0));
        Assert.That(ersterAufruf, Is.GreaterThan(ersteSperre), "der Schritt steht nach der Prüfung im selben Rumpf");
        Assert.That(rumpf, Does.Contain("internal async Task<long> EntferneSchrittAsync("), "nicht öffentlich");
        var ausgliedern = File.ReadAllText(Path.Combine(_quelle.Wurzel.FullName, "KanbanE.BL", "Aufgaben", "Ausgliedern", "TeilaufgabeAusgliedern.cs"));
        var quellpruefung = ausgliedern.IndexOf("await _teilaufgaben.SperreUndPruefeMitPlaetzenAsync(", StringComparison.Ordinal);
        var zielpruefung = ausgliedern.IndexOf("FindeZiel(pruefung.Plaetze", StringComparison.Ordinal);
        var zielrecht = ausgliedern.IndexOf("benutzer.IstSuperadmin || ziel.Bearbeitbar", StringComparison.Ordinal);
        var anlegen = ausgliedern.IndexOf("await _anlegen.LegeAnAsync(", StringComparison.Ordinal);
        var entfernen = ausgliedern.IndexOf("await _teilaufgaben.EntferneSchrittAsync(", StringComparison.Ordinal);
        Assert.That(new[] { quellpruefung, zielpruefung, zielrecht, anlegen, entfernen }, Is.Ordered.Ascending.And.All.GreaterThanOrEqualTo(0),
            "Quelle, Zielboard, Recht am Zielboard, dann erst Anlegen und Entfernen");
        Assert.That(ausgliedern, Does.Not.Contain("FindeSichtbaresAsync").And.Not.Contain("RechteRepository").And.Not.Contain("Bearbeitungsrecht.Gilt"),
            "das Zielboard wird nie global gelesen, kein zweites Recht und keine kopierte Quellprüfung");
    }

    [Test]
    public void R4_nur_die_Teilaufgabentransaktion_und_das_Repository_selbst_sprechen_das_TeilaufgabenRepository_an()
    {
        var nutzer = _quelle.QuelldateienMit("KanbanE.BL", text => text.Contains("TeilaufgabenRepository", StringComparison.Ordinal));

        Assert.That(nutzer.Select(pfad => Path.GetFileName(pfad)), Is.EquivalentTo(new[]
        {
            "TeilaufgabenRepository.cs", "Teilaufgabentransaktion.cs"
        }), "Interactoren gehen durch die Transaktion (deren Teile das Feld halten), die Sperre und Recht an einer Stelle prüft");
    }

    // Die Historie wird nur ergänzt (ADR-0014): keine Migration umgeht die Auslöser einer Historientabelle (Angriffsmatrix I0196 C3).
    [TestCase("TRUNCATE TABLE dbo.AufgabeEreignis;")]
    [TestCase("DISABLE TRIGGER dbo.TR_BoardEreignis_Unveraenderlich ON dbo.BoardEreignis;")]
    [TestCase("ALTER TABLE dbo.BenutzerEreignis DISABLE TRIGGER ALL;")]
    [TestCase("DROP TRIGGER dbo.TR_Spaltenwechsel_Unveraenderlich;")]
    [TestCase("ALTER TRIGGER dbo.TR_AufgabeEreignis_Unveraenderlich ON dbo.AufgabeEreignis INSTEAD OF UPDATE AS BEGIN RETURN; END;")]
    [TestCase("ALTER TABLE dbo.AufgabeEreignis SWITCH TO dbo.Leer;")]
    [TestCase("EXEC sp_rename N'dbo.BoardEreignis', N'Alt';")]
    [TestCase("DROP TABLE dbo.Spaltenwechsel;")]
    [TestCase("SELECT Nr INTO dbo.Kopie FROM dbo.BenutzerEreignis;")]
    public void R4_die_Pruefung_auf_Umgehung_der_Historie_erkennt(string umgehung)
    {
        Assert.That(UmgehungDerHistorie().IsMatch(umgehung), Is.True);
    }

    [TestCase("INSERT INTO dbo.AufgabeEreignis (Art) VALUES ('x');")]
    [TestCase("CREATE TRIGGER dbo.TR_AufgabeEreignis_Unveraenderlich ON dbo.AufgabeEreignis INSTEAD OF UPDATE, DELETE AS THROW 50001, N'x', 1;")]
    public void R4_die_Pruefung_auf_Umgehung_der_Historie_laesst_Ergaenzen_und_Schuetzen_zu(string erlaubt)
    {
        Assert.That(UmgehungDerHistorie().IsMatch(erlaubt), Is.False);
    }

    [Test]
    public void R4_keine_Migration_umgeht_die_Unveraenderlichkeit_der_Historie()
    {
        var ordner = Path.Combine(_quelle.Wurzel.FullName, "KanbanE.BL", "Migrationen");
        var migrationen = Directory.GetFiles(ordner, "*.sql");

        Assert.That(migrationen, Is.Not.Empty);
        Assert.That(migrationen.Where(datei => UmgehungDerHistorie().IsMatch(File.ReadAllText(datei))).Select(Path.GetFileName), Is.Empty);
    }

    private static Regex UmgehungDerHistorie()
    {
        const string historie = @"(?:AufgabeEreignis|Spaltenwechsel|BoardEreignis|BenutzerEreignis|PersonEreignis)(?:_Unveraenderlich)?\b";
        const string umgehung = @"\b(?:TRUNCATE\s+TABLE|DISABLE\s+TRIGGER|DROP\s+TRIGGER|ALTER\s+TRIGGER|SWITCH|sp_rename|DROP\s+TABLE|(?<!\bINSERT\s+)INTO)\b";
        return new Regex($@"{umgehung}[^;]*?{historie}|{historie}[^;]*?\b(?:DISABLE\s+TRIGGER|SWITCH)\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    [TestCase("KanbanE.BL.Tests")]
    [TestCase("KanbanE.BL.IntegrationTests")]
    public void R5_jeder_oberste_testordner_spiegelt_einen_topic_der_bl(string testprojekt)
    {
        var topics = _quelle.ObersteOrdner("KanbanE.BL");
        var ohneGegenstueck = _quelle.ObersteOrdner(testprojekt)
            .Except(Testhilfeordner)
            .Except(topics);

        Assert.That(ohneGegenstueck, Is.Empty, testprojekt);
    }

    [Test]
    public void R5_ein_ordner_ohne_quelltext_wie_testresults_zaehlt_nicht_als_topic()
    {
        var wurzel = Directory.CreateTempSubdirectory("kanbanE-Quelltext-");
        try
        {
            Directory.CreateDirectory(Path.Combine(wurzel.FullName, "Projekt", "Start"));
            File.WriteAllText(Path.Combine(wurzel.FullName, "Projekt", "Start", "A.cs"), "class A;");
            Directory.CreateDirectory(Path.Combine(wurzel.FullName, "Projekt", "TestResults", "guid"));
            File.WriteAllText(Path.Combine(wurzel.FullName, "Projekt", "TestResults", "guid", "coverage.xml"), "<x/>");
            Directory.CreateDirectory(Path.Combine(wurzel.FullName, "Projekt", "obj"));
            File.WriteAllText(Path.Combine(wurzel.FullName, "Projekt", "obj", "Erzeugt.cs"), "class E;");

            var ordner = Quelltext.Aus(wurzel).ObersteOrdner("Projekt");

            Assert.That(ordner, Is.EqualTo(new[] { "Start" }));
        }
        finally
        {
            wurzel.Delete(recursive: true);
        }
    }

    [Test]
    public void R6_nur_der_Host_kennt_das_Topic_Boardkopie()
    {
        var verweis = new Regex(@"\b(BoardDuplizieren|Kopierergebnis|Boardkopie)\b", RegexOptions.CultureInvariant);
        var ausAnderenTopics = _quelle.QuelldateienMit("KanbanE.BL", verweis.IsMatch)
            .Where(datei => !datei.StartsWith("Boardkopie" + Path.DirectorySeparatorChar, StringComparison.Ordinal));
        Assert.That(ausAnderenTopics, Is.Empty);
    }

    [Test]
    public void R6_die_topics_der_bl_bilden_keinen_ring()
    {
        var verweise = _quelle.Topicverweise("KanbanE.BL");

        Assert.That(Ringsuche.Ringe(verweise), Is.Empty);
    }

    [Test]
    public void R6_Abfragen_ist_ein_Blatt_ohne_Verweise_auf_Fachthemen()
    {
        Assert.That(_quelle.DateienMitTopicverweisen("KanbanE.BL", "Abfragen"), Is.Empty);
    }

    [TestCase("internal record Ziffernspanne(long Zahl);", false)]
    [TestCase("internal record Ziffernspanne(Personenart Art);", true)]
    public void R6_die_Blattregel_nennt_die_Datei_und_das_Ziel_eines_Verweises(string ziffernspanne, bool hatVerweis)
    {
        var wurzel = Directory.CreateTempSubdirectory("kanbanE-Quelltext-");
        try
        {
            var abfragen = Directory.CreateDirectory(Path.Combine(wurzel.FullName, "Projekt", "Abfragen"));
            var personen = Directory.CreateDirectory(Path.Combine(wurzel.FullName, "Projekt", "Personen"));
            File.WriteAllText(Path.Combine(abfragen.FullName, "Ziffernspanne.cs"), ziffernspanne);
            File.WriteAllText(Path.Combine(personen.FullName, "Personenart.cs"), "enum Personenart { Mensch, Agent }");

            var funde = Quelltext.Aus(wurzel).DateienMitTopicverweisen("Projekt", "Abfragen").ToArray();

            if (hatVerweis)
            {
                Assert.That(funde, Is.EqualTo(new[] { Path.Combine("Abfragen", "Ziffernspanne.cs") + " → Personen: Personenart" }));
            }
            else
            {
                Assert.That(funde, Is.Empty);
            }
        }
        finally
        {
            wurzel.Delete(recursive: true);
        }
    }

    [TestCaseSource(nameof(TopicsDerBl))]
    public void R6_die_komponenten_eines_topics_bilden_keinen_ring(string topic)
    {
        var verweise = _quelle.Komponentenverweise("KanbanE.BL", topic);

        Assert.That(Ringsuche.Ringe(verweise), Is.Empty);
    }

    private static IEnumerable<string> TopicsDerBl()
    {
        return Quelltext.Finde().ObersteOrdner("KanbanE.BL");
    }

    [Test]
    public void R6_der_komponentenfall_laeuft_fuer_jeden_obersten_ordner_der_bl_ohne_feste_liste()
    {
        var methode = typeof(ArchitekturTests).GetMethod(nameof(R6_die_komponenten_eines_topics_bilden_keinen_ring))!;
        var laufendeFaelle = Testfaelle.ErsteArgumente(methode);
        var ordnerAufDerPlatte = Directory.GetDirectories(Path.Combine(_quelle.Wurzel.FullName, "KanbanE.BL"))
            .Where(ordner => Path.GetFileName(ordner) is not ("bin" or "obj"))
            .Where(ordner => Directory.EnumerateFiles(ordner, "*.cs", SearchOption.AllDirectories).Any())
            .Select(ordner => Path.GetFileName(ordner));

        Assert.That(laufendeFaelle, Is.EquivalentTo(ordnerAufDerPlatte));
        Assert.That(laufendeFaelle, Does.Contain("Aufgaben").And.Contain("Benutzerverwaltung"), "Positivkontrolle: die Topics mit den früheren Ringen sind dabei");
    }

    // R00088 K10, ADR-0056 Durchsetzung (b): Ausgliedern hängt von Teilaufgaben, Aendern und Lesen ab; keine von ihnen kennt Ausgliedern.
    [Test]
    public void R6_Ausgliedern_haengt_nur_von_Teilaufgaben_Aendern_und_Lesen_ab_und_keiner_kennt_Ausgliedern()
    {
        var verweise = _quelle.Komponentenverweise("KanbanE.BL", "Aufgaben");

        Assert.That(verweise.Keys, Does.Contain("Ausgliedern").And.Contain("Teilaufgaben"), "Positivkontrolle: die Komponente ist da");
        Assert.That(verweise["Ausgliedern"], Is.SubsetOf(new[] { "Teilaufgaben", "Aendern", "Lesen" }));
        Assert.That(verweise["Ausgliedern"], Is.EquivalentTo(new[] { "Teilaufgaben", "Aendern", "Lesen" }), "und nutzt alle drei");
        Assert.That(verweise.Where(eintrag => eintrag.Key != "Ausgliedern" && eintrag.Value.Contains("Ausgliedern")).Select(eintrag => eintrag.Key), Is.Empty);
    }

    [Test]
    public void R6_das_lesen_der_aufgaben_nennt_keinen_typ_der_aufgabenherkunft()
    {
        var verweise = _quelle.Komponentenverweise("KanbanE.BL", "Aufgaben");
        var lesedateienMitHerkunftsnamensraum = _quelle.DateienMitText("KanbanE.BL", "using KanbanE.BL.Aufgaben.Aufgabenherkunft;")
            .Where(pfad => pfad.StartsWith(Path.Combine("Aufgaben", "Lesen"), StringComparison.Ordinal));

        Assert.That(verweise.Keys, Does.Contain("Lesen").And.Contain("Aufgabenherkunft"), "Positivkontrolle: beide Komponenten gelesen");
        Assert.That(verweise["Lesen"], Does.Not.Contain("Aufgabenherkunft"));
        Assert.That(lesedateienMitHerkunftsnamensraum, Is.Empty);
    }
}
