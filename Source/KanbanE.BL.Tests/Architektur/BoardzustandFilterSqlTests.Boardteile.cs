using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Architektur;

public sealed partial class BoardzustandFilterSqlTests
{
    private static readonly Regex Kindlesung = new(
        @"\b(?:FROM|JOIN)\s+(?:\[dbo\]|dbo)\s*\.\s*\[?(?<tabelle>Platz|Spalte|BoardRecht|BoardInfo|BoardTranskriptwert|BoardNutzung)\b\]?(?:\s+(?:AS\s+)?\[?(?<alias>\w+)\]?)?",
        RegexOptions.IgnoreCase);

    private static readonly Regex NurSchreibziel = new(@"^\s*DELETE\s*$", RegexOptions.IgnoreCase);
    private static readonly Regex Bedingungsbeginn = new(@"\bWHERE\b", RegexOptions.IgnoreCase);
    private static readonly Regex Klammerpaar = new(@"\([^()]*\)");

    private static readonly Dictionary<string, string> KindAusnahmen = new(StringComparer.Ordinal)
    {
        ["SchluesselRepository.cs/LiesKarte/Platz"] = "Der Platz ist über BoardId und AufgabeId an die Schlüsselzeile gebunden (Fremdschlüssel), und die Anweisung filtert das Board dieser Zeile als aktiv.",
        ["SchluesselRepository.cs/LiesKarte/Spalte"] = "Die Spalte ist über die Spalte des Platzes dieser Karte gebunden, und die Anweisung filtert das Board der Schlüsselzeile als aktiv.",
        ["Aufgabensichtbarkeit.cs//Platz"] = "Die verwaiste Aufgabe ist eine ohne jede Platzzeile, auch ohne eine auf gelöschtem oder archiviertem Board (LiesVerwaisteAufgabe, A00098): die Frage kennt kein Board.",
        ["ArchivierteBoardsRepository.cs/LiesArchivierteSeite/Platz"] = "Die Zählung ist über platz.BoardId an das archivierte Lesefenster gebunden.",
        ["BoardleseRepository.cs/Kartenprojektion/Platz"] = "Der eingebettete Ausdruck bezieht die Board-ID aus der gefilterten Spalte.",
        ["BoardleseRepository.cs/LiesErsteSeite/Platz"] = "Die Zählung ist an die gefilterte Spalte und deren Board gebunden.",
        ["BoardleseRepository.cs/LiesSeiteNachCursor/Platz"] = "Die Zählung ist an die gefilterte Spalte und deren Board gebunden.",
        ["BoardleseRepository.cs/LiesSpaltenMitErsterSeite/Platz"] = "Die Zählung ist an die gefilterte Spalte und deren Board gebunden.",
        ["Boardberichtsbasis.cs/LiesStand/Spalte"] = "Die Spalten sind über BoardId an die äußere Boardzeile gebunden, die als aktiv gefiltert ist.",
        ["BoardBerichtsbasisRepository.cs/SucheSpalte/Spalte"] = "Die Suche läuft unter der Sperre der aktiven Boardzeile und bindet die Spalte über BoardId an dieses Board.",
        ["BoardInfoRepository.cs/SperreStand/BoardInfo"] = "Die Version wird nur als interne Schreibvoraussetzung unter der Infozeilensperre gelesen.",
        ["BoardInfoRepository.cs/KopiereVorlageninfo/BoardInfo"] = "Die Kopie liest unter der Sperre der geprüften aktiven Vorlage.",
        ["BoardRepository.cs/KopiereAktiveSpalten/Spalte"] = "Vorlagenspalten und ihre Rückzuordnung werden unter derselben Vorlagensperre gelesen.",
        ["TranskripterfassungRepository.cs/SperreBoardwert/BoardTranskriptwert"] = "Das Lesen liegt unter der UPDLOCK-Sperre der aktiven Boardzeile (Boardeinstellungszugang), gefiltert nur über BoardId.",
        ["TranskripterfassungRepository.cs/KopiereVorlagenwert/BoardTranskriptwert"] = "Die Kopie liest unter der Sperre der geprüften aktiven Vorlage.",
        ["SpaltennamenRepository.cs/LiesNamen/Spalte"] = "Die Namen werden erst gelesen, nachdem der Interactor das Board als sichtbar und aktiv bestätigt hat; die Anweisung bindet die Spalten über BoardId an genau dieses Board, entfernte Spalten behalten ihren Namen (R00157, ADR-0111).",
        ["SpaltenRepository.cs/LiesAktive/Spalte"] = "Die Spalten werden unter der UPDLOCK-Sperre der aktiven Boardzeile gelesen (Spaltenzugang).",
        ["SpaltenRepository.cs/FuegeAmEndeEin/Spalte"] = "Die Position des Endes wird unter der UPDLOCK-Sperre der aktiven Boardzeile gelesen.",
        ["SpaltenRepository.cs/SetzeFolge/Spalte"] = "Die Folge wird unter der UPDLOCK-Sperre der aktiven Boardzeile geschrieben, die Zeilen sind über BoardId gebunden.",
        ["SpaltenRepository.cs/LiesEinstellungGesperrt/Spalte"] = "Die Spaltenzeile wird unter der UPDLOCK-Sperre der aktiven Boardzeile gelesen und über BoardId gebunden (Board vor Spalte).",
        ["SpaltenRepository.cs/SperreSpalteZumEntfernen/Spalte"] = "Die Spaltenzeile wird unter der UPDLOCK-Sperre der aktiven Boardzeile gesperrt (Board vor Spalte).",
        ["Spaltenverweise.cs//Platz"] = "Die Zählung der Plätze einer Spalte läuft unter den Sperren von aktiver Boardzeile und Spaltenzeile.",
        ["PlatzRepository.cs/LiesVerwaisteAufgabe/Platz"] = "Die Frage gilt der Aufgabe ohne jede Platzzeile, auch ohne die auf gelöschten oder archivierten Boards; ein Boardzustandsfilter würde sie falsch beantworten (I0093, PO #93 Zeile 517).",
        ["Zugkandidaten.cs/LiesNaechsten/Platz"] = "AufgabeZiehen hat das aktive Board in derselben Transaktion gesperrt (Sicht und Recht erst danach, Angriffsmatrix I0038 B12); die Lesung ist über BoardId und SpalteId gebunden.",
        ["PlatzRepository.cs/LiesSpaltenDesBoards/Spalte"] = "AufgabeZiehen hat das aktive Board in derselben Transaktion gesperrt; die Spalten sind über BoardId gebunden.",
        ["PlatzRepository.cs/LiesBisherigenPlatz/Platz"] = "KarteBewegen hat das aktive Board in derselben Transaktion gesperrt.",
        ["PlatzRepository.cs/LiesBisherigenPlatz/Spalte"] = "KarteBewegen hat das aktive Board in derselben Transaktion gesperrt.",
        ["PlatzRepository.cs/LiesHoechstePosition/Platz"] = "Das Rangende wird beim Bewegen unter der Sperre des aktiven Boards gelesen.",
        ["PlatzRepository.cs/LiesNachbarn/Platz"] = "Die Rangnachbarn werden beim Bewegen unter der Sperre des aktiven Boards gelesen.",
        ["PlatzRepository.cs/LiesZielspalte/Spalte"] = "Die Zielspalte wird beim Bewegen unter der Sperre des aktiven Boards gelesen.",
        ["PlatzRepository.cs/OrdneNeu/Platz"] = "Die Neunummerierung liest die Ränge unter der Sperre des aktiven Boards.",
        ["PlatzRepository.cs/ZaehleLoeschfolgen/Platz/p"] = "Die äußere Lesung zählt die Plätze des geprüften Boards unter seiner Sperre, auch nach Setzen des Löschzeitpunkts.",
        ["EreignisRepository.cs/FuegeBoardEntferntAn/Platz/p"] = "Die äußere Lesung schreibt die Historie aus den erhaltenen Plätzen des unter Sperre gelöschten Boards.",
        ["EreignisRepository.cs/LiesRestboardWeckrufe/Platz/p"] = "Die innere Existenzprüfung liest nur die Plätze des unter Sperre gelöschten Boards.",
        ["PlatzRepository.cs/LiesSichtbarePlaetzeDerAufgabe/BoardRecht"] = "Die Existenzprüfung ist an das gefilterte Board der äußeren Leseanweisung gebunden.",
        ["PlatzRepository.cs/LiesSichtbarePlaetzeJeAufgabe/BoardRecht"] = "Die Existenzprüfung ist an das gefilterte Board der äußeren Leseanweisung gebunden (Mengenform für den Sammelweg).",
        ["PlatzRepository.cs/LiesVerwaisteAufgaben/Platz"] = "Wie LiesVerwaisteAufgabe für viele Aufgaben: die Frage gilt der Aufgabe ohne jede Platzzeile, auch ohne die auf gelöschten oder archivierten Boards (I0036, A00153).",
        ["RechteRepository.cs/SperreRechtzeile/BoardRecht"] = "Das Ändern der Rechte sperrt zuerst das aktive Board.",
        ["RechteRepository.cs/ZaehleAdministratorzeilen/BoardRecht"] = "Der Rechteentzug hält die Sperre des aktiven Boards.",
        ["RechteRepository.cs/SperreBoardsMitRechtDesBenutzers/BoardRecht"] = "Die innere Auswahl liefert nur Kennungen an die gefilterte Board-Sperre.",
        ["RechteRepository.cs/LiesBoardsOhneAdministrator/BoardRecht"] = "Die Existenzprüfung greift nur auf Rechte des nicht gelöschten äußeren Boards zu.",
        ["VerwaisteBoardsRepository.cs/LiesNochVerwaiste/BoardRecht"] = "Die Existenzprüfung greift nur auf Rechte des nicht gelöschten äußeren Boards zu.",
        ["Sichtbarkeitsfilter.cs/ArchiviertBIstVerwaltbar/BoardRecht"] = "Das Prädikat bindet die Rechte an das gefilterte archivierte Board der äußeren Abfrage.",
        ["Sichtbarkeitsfilter.cs/BoardBIstSichtbar/BoardRecht"] = "Das Prädikat bindet die Rechte an das gefilterte aktive Board der äußeren Abfrage."
    };

    [Test]
    public void Wenn_Produktionscode_Boardteile_liest_dann_sind_die_Lesungen_gefiltert_oder_begruendet()
    {
        var quelltext = Quelltext.Finde();
        var lesungen = new[] { "KanbanE.BL", "KanbanE.Web" }.SelectMany(projekt => LiesProjekt(quelltext, projekt))
            .Where(lesung => lesung.Kindtabelle is not null).ToArray();
        var ungefiltert = lesungen.Where(lesung => !lesung.IstGefiltert).ToArray();
        var unbegruendet = ungefiltert.Where(lesung => !KindAusnahmen.TryGetValue(lesung.Schluessel, out var grund)
            || string.IsNullOrWhiteSpace(grund));
        (string Tabelle, int Mindestens)[] mindestzahlen =
            [("Platz", 12), ("Spalte", 7), ("BoardRecht", 12), ("BoardInfo", 5), ("BoardTranskriptwert", 2), ("BoardNutzung", 1)];

        Assert.Multiple(() =>
        {
            Assert.That(string.Join('\n', unbegruendet.Select(lesung => $"{lesung.Schluessel}: {lesung.Sql.Trim()}")), Is.Empty);
            Assert.That(KindAusnahmen.Keys.Except(ungefiltert.Select(lesung => lesung.Schluessel)), Is.Empty,
                "Ausnahme ohne ungefilterte Kindlesung");
            Assert.That(lesungen.Count(lesung => lesung.IstGefiltert), Is.GreaterThanOrEqualTo(15),
                "Positivkontrolle: eigenständig am zugehörigen Board gefilterte Lesungen");
            foreach (var (tabelle, mindestens) in mindestzahlen)
            {
                Assert.That(lesungen.Count(lesung => string.Equals(lesung.Kindtabelle, tabelle, StringComparison.OrdinalIgnoreCase)),
                    Is.GreaterThanOrEqualTo(mindestens), tabelle);
            }
        });
    }

    [TestCase("SELECT p.BoardId FROM dbo.Platz p;", false)]
    [TestCase("SELECT p.BoardId FROM dbo.Platz p JOIN dbo.Benutzer b ON b.Id = p.BoardId WHERE b.GeloeschtAm IS NULL;", false)]
    [TestCase("""SELECT p.BoardId FROM dbo.Platz p JOIN dbo.Benutzer b ON b.Id = p.BoardId WHERE {{Boardzustand.Aktiv("b")}};""", false)]
    [TestCase("""SELECT p.BoardId FROM dbo.Platz p JOIN dbo.Board b ON b.Id = p.BoardId WHERE p.BoardId > 0 /* AND {{Boardzustand.Aktiv("b")}} */;""", false)]
    [TestCase("""SELECT p.BoardId FROM dbo.Platz p JOIN dbo.Board b ON b.Id = p.BoardId WHERE {{Boardzustand.Aktiv("x")}};""", false)]
    [TestCase("""SELECT p.BoardId FROM dbo.Platz p JOIN dbo.Board b ON b.Id = p.BoardId WHERE {{Boardzustand.Aktiv("b")}} OR p.BoardId = 1;""", false)]
    [TestCase("""SELECT p.BoardId FROM dbo.Platz p JOIN dbo.Board b ON b.Id = p.SpalteId WHERE {{Boardzustand.Aktiv("b")}};""", false)]
    [TestCase("""SELECT p.BoardId FROM dbo.Platz p LEFT JOIN dbo.Board b ON b.Id = p.BoardId AND {{Boardzustand.Aktiv("b")}};""", false)]
    [TestCase("""INSERT INTO dbo.Ziel (BoardId) SELECT p.BoardId FROM dbo.Platz p JOIN dbo.Board b ON b.Id = p.BoardId WHERE {{Boardzustand.Aktiv("b")}};""", true)]
    [TestCase("""SELECT p.BoardId FROM dbo.Platz p JOIN dbo.Board b ON b.Id = p.BoardId WHERE {{Boardzustand.Archiviert("b")}};""", true)]
    public void Wenn_eine_Kindlesung_das_eigene_Board_nicht_filtert_dann_gilt_sie_als_ungefiltert(string sql, bool gefiltert)
    {
        var lesungen = LiesSql("Probe.cs", "Probe", sql).Where(lesung => lesung.Schluessel.EndsWith("/Platz")).ToArray();

        Assert.That(lesungen.Select(lesung => lesung.IstGefiltert), Is.EqualTo(new[] { gefiltert }), sql);
    }

    [Test]
    public void Wenn_eine_Anweisung_nur_Kindzeilen_loescht_dann_zaehlt_das_nicht_als_Lesung()
    {
        const string sql = "DELETE FROM dbo.BoardRecht WHERE BenutzerId = @BenutzerId;";

        var lesungen = LiesSql("Probe.cs", "Probe", sql);

        Assert.That(lesungen, Is.Empty);
    }

    private static IEnumerable<Lesung> LiesKindtabellen(string datei, string name, string sql, string anweisung)
    {
        foreach (Match kind in Kindlesung.Matches(anweisung))
        {
            if (NurSchreibziel.IsMatch(anweisung[..kind.Index]))
            {
                continue;
            }

            var tabelle = kind.Groups["tabelle"].Value;
            var alias = LiesAlias(kind, tabelle);
            var zweig = LiesAbfragezweig(anweisung, kind.Index);
            var istGefiltert = HatEigenenBoardfilter(zweig, alias);
            var schluessel = $"{Path.GetFileName(datei)}/{name}/{tabelle}";
            var istLoeschlesung = name is "ZaehleLoeschfolgen" or "FuegeBoardEntferntAn" or "LiesRestboardWeckrufe";
            if (istLoeschlesung)
            {
                schluessel += $"/{alias}";
            }

            yield return new Lesung(datei, schluessel, sql, istGefiltert, tabelle);
        }
    }

    private static bool HatEigenenBoardfilter(string zweig, string kindalias)
    {
        var ohneAufrufe = Filter.Replace(zweig,
            treffer => $"{treffer.Groups["operator"].Value} BoardzustandFilter_{treffer.Groups["alias"].Value} ");
        var flach = EntferneUnterabfragenUndKlammern(ohneAufrufe);
        var bedingung = Bedingungsbeginn.Match(flach);
        if (!bedingung.Success)
        {
            return false;
        }

        foreach (Match board in Boardlesung.Matches(flach))
        {
            var boardalias = LiesAlias(board, "Board");
            var abfragefilter = flach[bedingung.Index..];
            var istGefiltert = Regex.IsMatch(abfragefilter, $@"\bBoardzustandFilter_{Regex.Escape(boardalias)}\b")
                && HatFilter(zweig, 0, boardalias);
            if (istGefiltert && SindKindUndBoardVerbunden(flach[..bedingung.Index], kindalias, boardalias))
            {
                return true;
            }
        }

        return false;
    }

    private static bool SindKindUndBoardVerbunden(string tabellenquellen, string kindalias, string boardalias)
    {
        var kind = $@"\b{Regex.Escape(kindalias)}\.BoardId\b";
        var board = $@"\b{Regex.Escape(boardalias)}\.Id\b";
        return Regex.IsMatch(tabellenquellen, $@"\bON\s+(?:{board}\s*=\s*{kind}|{kind}\s*=\s*{board})",
            RegexOptions.IgnoreCase);
    }

    private static string EntferneUnterabfragenUndKlammern(string sql)
    {
        while (Klammerpaar.IsMatch(sql))
        {
            sql = Klammerpaar.Replace(sql, " ");
        }

        return sql;
    }

    private static string LiesAlias(Match tabelle, string tabellenname)
    {
        var alias = tabelle.Groups["alias"].Value;
        var istOhneAlias = alias.Length == 0 || SqlWoerter.Contains(alias);
        if (istOhneAlias)
        {
            return tabellenname;
        }

        return alias;
    }
}
