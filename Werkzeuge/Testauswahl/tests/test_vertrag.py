import json
from pathlib import Path
import re
import shutil
import subprocess
import sys
import tempfile
import tomllib
import unittest

from Werkzeuge.Testauswahl import testauswahl as gate
from Werkzeuge.Testauswahl.klassen import Testklasse


VORLAGEN = Path(__file__).parent
WERKZEUG = VORLAGEN.parent
PROJEKT = WERKZEUG.parents[1]


class FallbuchTests(unittest.TestCase):
    def test_fallbuch(self):
        klassen = gate.index(PROJEKT)
        regeln = gate.lese_regeln(WERKZEUG / "zuordnung.toml")
        zeiten = json.loads((VORLAGEN / "laufzeit-vorlage.json").read_text())
        for fall in tomllib.loads((VORLAGEN / "faelle.toml").read_text())["fall"]:
            with self.subTest(fall=fall["name"]):
                pfade = fall.get("pfade")
                if pfade is None:
                    pfade = (VORLAGEN / fall["pfaddatei"]).read_text().splitlines()
                plan = gate.auswahl(pfade, klassen, regeln, zeiten)
                namen = {k["name"].rsplit(".", 1)[-1] for k in plan["gewaehlt"]}
                self.assertEqual(plan["ausgang"], fall.get("ausgang", 0))
                self.assertTrue(set(fall.get("erwartet", [])) <= namen, namen)
                self.assertFalse(set(fall.get("fehlt", [])) & namen)
                self.assertTrue(set(fall.get("muss", [])) <= {
                    k["name"].rsplit(".", 1)[-1]
                    for k in plan["gewaehlt"] if k["rang"] == 0
                })
                self.assertTrue(set(fall.get("direkt", [])) <= {
                    k["name"].rsplit(".", 1)[-1]
                    for k in plan["gewaehlt"] if k["grund"].startswith("direkt")
                })
                self.assertEqual(
                    set(fall.get("zusatz", [])),
                    {marker for marker in ("vertrag.sh", "actionlint")
                     if any(marker in befehl for befehl in plan["zusatz"])},
                )
                if fall.get("kern"):
                    self.assertEqual({k["name"] for k in plan["gewaehlt"]}, {
                        k.name for k in klassen if k.ebene == "unit"
                        or k.klasse == "GeruestProgrammStartenTests"
                    })
                    self.assertTrue(all(k["grund"].startswith("Kern")
                                        for k in plan["gewaehlt"]))
                    self.assertLess(plan["soll"], 300)
                if fall.get("breit"):
                    self.assertTrue({k.name for k in klassen if k.ebene == "integration"}
                                    <= {k["name"] for k in plan["gewaehlt"]})
                    self.assertTrue({m for t in regeln["themen"].values()
                                     for m in t.get("leit", [])} <= namen)
                if "soll" in fall:
                    self.assertAlmostEqual(plan["soll"], fall["soll"], delta=1)
                if plan["ausgang"] != 11:
                    self.assertLessEqual(plan["soll"], plan["budget"])


def kandidat(klasse, rang, sekunden):
    return dict(name=f"Beispiel.{klasse}", projekt="P", ebene="akzeptanz",
                rang=rang, sekunden=sekunden, tests=1, grund="Beispiel",
                geschaetzt=False)


class BudgetTests(unittest.TestCase):
    def test_kappung_ueberspringt_teuren_kandidaten_und_nennt_ihn(self):
        kandidaten = [kandidat(n, r, s) for n, r, s in (
            ("Kern", 0, 600), ("A", 2, 500), ("B", 2, 400),
            ("C", 2, 300), ("L", 5, 90),
        )]
        plan = gate.kappen(kandidaten, {"P": 1}, 1800, 180)
        self.assertEqual([k["name"] for k in plan["gewaehlt"]],
                         ["Beispiel.Kern", "Beispiel.C", "Beispiel.B", "Beispiel.L"])
        self.assertEqual((plan["ausgang"], plan["soll"]), (10, 1570))
        self.assertIn("Beispiel.A — 500 s · budget", gate.ausgabedateien(plan)["auswahl.md"])
        self.assertIn("zurückgestellt 1 Klasse (8,3 min)", gate.kurzfassung(plan))
        offen = gate.kappen(kandidaten, {"P": 1}, 1800, 180, ohne_kappung=True)
        self.assertEqual((offen["ausgang"], offen["soll"], offen["zurueckgestellt"]),
                         (0, 2070, []))
        self.assertIn("über Budget 30 min", gate.kurzfassung(offen))

    def test_muss_ueber_budget_und_grenzwert(self):
        for dauer, code in ((1698, 11), (1620, 10)):
            with self.subTest(dauer=dauer):
                plan = gate.kappen(
                    [kandidat(f"Muss{i}", 0, dauer / 4) for i in range(4)]
                    + [kandidat("Optional", 1, 1)], {"P": 1}, 1800, 180,
                )
                self.assertEqual(plan["ausgang"], code)
                self.assertEqual({k["name"] for k in plan["gewaehlt"]},
                                 {f"Beispiel.Muss{i}" for i in range(4)})
                self.assertEqual(plan["soll"], dauer + 180)
                if code == 11:
                    for text in (gate.kurzfassung(plan), gate.ausgabedateien(plan)["auswahl.md"]):
                        self.assertIn("Muss-Menge allein über Budget", text)
                        self.assertIn("31,3 min", text)

    def test_filter_deterministisch_ohne_praefixtreffer(self):
        kandidaten = [kandidat("BoardWechselnImBrowserTests", 0, 50),
                      kandidat("AndersesProjekt", 1, 300) | {"projekt": "Q"}]
        plan = gate.kappen(kandidaten, {"P": 1, "Q": 0.5}, 1800, 180)
        dateien = gate.ausgabedateien(plan)
        self.assertEqual(dateien, gate.ausgabedateien(
            gate.kappen(reversed(kandidaten), {"Q": 0.5, "P": 1}, 1800, 180)))
        gespeichert = json.loads(dateien["auswahl.json"])
        self.assertEqual(dateien["auswahl.filter"], "|".join(
            f"FullyQualifiedName~{k['name']}." for k in gespeichert["gewaehlt"]) + "\n")
        self.assertEqual(gespeichert["soll"], 330)

    def test_unbekannte_klasse_nutzt_das_90_perzentil_ihres_projekts(self):
        regeln = gate.lese_regeln(WERKZEUG / "zuordnung.toml")
        pfad = "Source/KanbanE.BL.IntegrationTests/Boards/NeuTests.cs"
        neu = Testklasse("Integration", "integration", "Boards", pfad, "Neu.Tests")
        zeiten = dict(aufschlag=180, faktoren={"Integration": 0.5}, klassen={
            f"Alt.Test{dauer}": dict(projekt="Integration", sekunden=dauer, tests=1)
            for dauer in range(1, 11)
        } | {"Anderes.Projekt": dict(projekt="Akzeptanz", sekunden=999, tests=1)})
        plan = gate.auswahl([pfad], [neu], regeln, zeiten)
        klasse, = plan["gewaehlt"]
        self.assertEqual((klasse["rang"], klasse["sekunden"], klasse["geschaetzt"]),
                         (0, 9, True))
        self.assertEqual(plan["soll"], 184.5)
        self.assertIn("9 s (geschätzt)", gate.ausgabedateien(plan)["auswahl.md"])

    def test_niedrigster_rang_und_flaechen_der_pfadauswahl(self):
        regeln = gate.lese_regeln(WERKZEUG / "zuordnung.toml")
        projekt = "P"
        specs = [
            ("Boards", "integration", "BoardsucheTests", 1),
            ("Boards", "akzeptanz", "BoardWechselnApiTests", 1),
            ("Boards", "akzeptanz", "BoardAnsehenImBrowserTests", 2),
            ("Boards", "akzeptanz", "BoardAnsehenApiTests", 3),
            ("Aufgaben", "integration", "AufgabenTest", 4),
            ("Aufgaben", "akzeptanz", "AufgabeAnlegenProtokollTests", 4),
            ("Benutzer", "akzeptanz", "EigenesPasswortBrowserTests", 5),
        ]
        klassen = [
            Testklasse(projekt, ebene, thema, f"/{name}.cs", f"Test.{name}")
            for thema, ebene, name, _ in specs
        ]
        zeiten = dict(aufschlag=0, faktoren={}, klassen={
            k.name: dict(projekt=projekt, sekunden=10, tests=1) for k in klassen
        })
        plan = gate.auswahl(
            ["Source/KanbanE.Web/wwwroot/board-wechsel.js", "Source/KanbanE.Web/wwwroot/seite.js"],
            klassen, regeln, zeiten,
        )
        self.assertEqual({k["name"]: k["rang"] for k in plan["gewaehlt"]},
                         {f"Test.{name}": rang for _, _, name, rang in specs})


class BaumTests(unittest.TestCase):
    def test_index_erfasst_testdateien_mit_echtem_namensraum(self):
        klassen = gate.index(PROJEKT)
        dateien = {k.datei for k in klassen}
        erwartet = {
            pfad.relative_to(PROJEKT).as_posix()
            for projekt in gate.PROJEKTE
            for pfad in (PROJEKT / "Source" / projekt).rglob("*.cs")
            if re.search(r"\[(?:Test|TestCase|TestCaseSource)\b",
                         pfad.read_text(encoding="utf-8-sig"))
        }
        self.assertEqual(dateien, erwartet)
        self.assertTrue(any(k.thema == "Migrationen" and ".Einspielwerk." in k.name
                            for k in klassen))
        tasten, = [k for k in klassen if k.klasse == "TastenregisterTests"]
        self.assertIn("Browser", tasten.kategorien)
        self.assertEqual(tasten.flaeche, "browser")

    def test_index_unterscheidet_mehrere_klassen_von_helfern(self):
        with tempfile.TemporaryDirectory() as ordner:
            wurzel = Path(ordner)
            for projekt in gate.PROJEKTE:
                (wurzel / "Source" / projekt).mkdir(parents=True)
            quelle = wurzel / "Source/KanbanE.BL.Tests"
            (quelle / "Mischung.cs").write_text('''
namespace Proben.Erste {
    [Category("Browser")]
    public partial class ErsteTests {
        [TestCase(1)]
        public void Probe(int nr) {}
    }
    public class NurHelfer {
        private string attribut = "[Test]";
    }
}
namespace Proben.Zweite {
    public class ZweiteTests {
        [Test]
        public void Probe() {}
    }
}
''', encoding="utf-8")
            klassen = gate.index(wurzel)
            self.assertEqual([(k.name, k.kategorien) for k in klassen], [
                ("Proben.Erste.ErsteTests", ("Browser",)), ("Proben.Zweite.ZweiteTests", ()),
            ])

    def test_pfadwirkungen_und_erste_passende_regel(self):
        regeln = gate.lese_regeln(WERKZEUG / "zuordnung.toml")
        for pfad, art, thema, flaeche in (
            ("Source/KanbanE.BL/Boards/Board.cs", "thema", "Boards", "api"),
            ("Source/KanbanE.Web/Anmeldung/Anmelden.cs", "thema", "Benutzer", "api"),
            ("Source/KanbanE.Web/wwwroot/board-wechsel.js", "thema", "Boards", "browser"),
            ("Source/KanbanE.Web/wwwroot/seite.js", "stichprobe", None, "api"),
            ("Source/KanbanE.Web/Startseite.cs", "stichprobe", None, "api"),
            ("Source/KanbanE.Web/Programm.cs", "breit", None, "api"),
            ("Source/KanbanE.Web/KanbanE.Web.csproj", "breit", None, "api"),
            ("Source/KanbanE.Web/wwwroot/unbekannt.js", "breit", None, "api"),
            ("Dokumentation/Eintrag.md", "kern", None, "api"),
        ):
            with self.subTest(pfad=pfad):
                folge = gate.wirkung(pfad, regeln)
                self.assertEqual((folge.art, folge.thema, folge.flaeche), (art, thema, flaeche))
                self.assertEqual(bool(folge.warnung), "unbekannt" in pfad)

    def test_pruefen_wacht_ueber_baum_und_ziele(self):
        regeln = gate.lese_regeln(WERKZEUG / "zuordnung.toml")
        klassen = gate.index(PROJEKT)
        zeiten = json.loads((VORLAGEN / "laufzeit-vorlage.json").read_text())
        self.assertEqual(gate.pruefen(PROJEKT, regeln, klassen, zeiten)[0], [])
        with tempfile.TemporaryDirectory() as ordner:
            wurzel = Path(ordner)
            shutil.copytree(PROJEKT / "Source", wurzel / "Source")
            kommentare = wurzel / "Source/KanbanE.BL/Kommentare"
            kommentare.mkdir()
            self.assertTrue(any("Source/KanbanE.BL/Kommentare/" in f
                                for f in gate.pruefen(wurzel, regeln, klassen, zeiten)[0]))
            regeln["themen"]["Kommentare"] = {}
            self.assertEqual(gate.pruefen(wurzel, regeln, klassen, zeiten)[0], [])
            neue_datei = wurzel / "Source/KanbanE.Web/wwwroot/kommentar-liste.js"
            neue_datei.touch()
            regeln["themen"]["Kommentare"]["leit"] = ["KeineLeitklasse"]
            fehler, _ = gate.pruefen(wurzel, regeln, klassen, zeiten)
            self.assertTrue(any(neue_datei.name in f for f in fehler))
            self.assertTrue(any("KeineLeitklasse" in f for f in fehler))

    def test_unbekannte_regelmeldungen_nennen_zeile(self):
        quelle = (WERKZEUG / "zuordnung.toml").read_text()
        with tempfile.TemporaryDirectory() as ordner:
            pfad = Path(ordner) / "regeln.toml"
            for text in ("unbekannt = true", 'wirkung = "unbekannt"'):
                with self.subTest(text=text):
                    regel = '[[regeln]]\nmuster = "x"\n'
                    if text.startswith("unbekannt"):
                        regel += 'wirkung = "kern"\n'
                    pfad.write_text(quelle + "\n" + regel + text + "\n")
                    with self.assertRaisesRegex(ValueError, r"Zeile \d+.*unbekannt"):
                        gate.lese_regeln(pfad)


class GitTests(unittest.TestCase):
    def test_fehlende_basis_und_umbenennung(self):
        with tempfile.TemporaryDirectory() as ordner:
            wurzel = Path(ordner)
            shutil.copytree(PROJEKT / "Source", wurzel / "Source")

            def git(*args):
                return subprocess.run(["git", "-C", ordner, *args], check=True,
                                      capture_output=True, text=True).stdout.strip()

            git("init", "-q")
            git("config", "user.email", "test@example.invalid")
            git("config", "user.name", "Test")
            alt = "Source/KanbanE.AcceptanceTests/Testfaelle/Boards/A.cs"
            neu = "Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/A.cs"
            for datei in (alt, "weg", "geaendert"):
                pfad = wurzel / datei
                pfad.parent.mkdir(parents=True, exist_ok=True)
                pfad.write_text("Anfang\n")
            git("add", "--", alt, "weg", "geaendert")
            git("commit", "-qm", "Basis")
            git("rm", "weg")
            (wurzel / "hin").write_text("Neu\n")
            (wurzel / "geaendert").write_text("Anderer Inhalt\n")
            git("mv", alt, neu)
            git("add", "--", "hin", "geaendert")
            git("commit", "-qm", "Änderung")
            ausgabe = wurzel / "ausgabe"
            ausgabe.mkdir()
            werkzeug = wurzel / "Werkzeuge/Testauswahl"
            werkzeug.mkdir(parents=True)
            for datei in [*WERKZEUG.glob("*.py"), WERKZEUG / "zuordnung.toml"]:
                shutil.copyfile(datei, werkzeug / datei.name)
            shutil.copyfile(VORLAGEN / "laufzeit-vorlage.json", werkzeug / "laufzeiten.json")

            def waehle(*args):
                return subprocess.run(
                    [sys.executable, str(werkzeug / "testauswahl.py"), "waehle",
                     "--basis", "refs/gate/gruen", "--ausgabe", str(ausgabe), *args],
                    cwd=wurzel, capture_output=True, text=True,
                )

            lauf = waehle()
            self.assertEqual(lauf.returncode, 2)
            self.assertIn("refs/gate/gruen", lauf.stderr)
            self.assertEqual(list(ausgabe.iterdir()), [])
            git("update-ref", "refs/gate/gruen", "HEAD~1")
            pfade = gate.diff_pfade(wurzel, "refs/gate/gruen")
            self.assertEqual(pfade, sorted([alt, neu, "weg", "hin", "geaendert"]))
            regeln = gate.lese_regeln(WERKZEUG / "zuordnung.toml")
            self.assertEqual({gate.wirkung(p, regeln).thema for p in (alt, neu)},
                             {"Boards", "Aufgaben"})
            lauf = waehle("--budget", "200")
            self.assertEqual(lauf.returncode, 11, lauf.stderr)
            erster = {p.name: p.read_bytes() for p in ausgabe.iterdir()}
            self.assertEqual(set(erster), {"auswahl.json", "auswahl.filter", "auswahl.md"})
            self.assertEqual(waehle("--budget", "200").returncode, 11)
            self.assertEqual(erster, {p.name: p.read_bytes() for p in ausgabe.iterdir()})
            knapp = waehle("--budget", "300")
            self.assertEqual(knapp.returncode, 10, knapp.stderr)
            offen = waehle("--budget", "300", "--ohne-kappung")
            self.assertEqual(offen.returncode, 0, offen.stderr)
            self.assertIn("über Budget 5 min", offen.stdout)


def trx_vorlage(ordner, ergebnisse):
    """Minimale VSTest-TRX mit Anzeigenamen, die nicht den Klassennamen tragen."""
    ausgaben, definitionen = [], []
    for nr, (klasse, status) in enumerate(ergebnisse):
        ausgaben.append(f'<UnitTestResult testId="{nr}" testName="Variantenfall(1)" '
                        f'outcome="{status}" duration="00:00:10.0000000" />')
        definitionen.append(f'<UnitTest id="{nr}"><TestMethod className="{klasse}" '
                            'codeBase="/build/P.dll" /></UnitTest>')
    (ordner / "probe.trx").write_text(
        '<TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">'
        '<Times start="2026-11-30T10:00:00Z" finish="2026-11-30T10:00:15Z"/>'
        f'<Results>{"".join(ausgaben)}</Results>'
        f'<TestDefinitions>{"".join(definitionen)}</TestDefinitions></TestRun>',
        encoding="utf-8",
    )


class LaufTests(unittest.TestCase):
    def test_abgleich_fehlt_rot_oder_gruen_mit_zeithinweis(self):
        plan = gate.kappen([kandidat(n, 0, 10) for n in "ABC"], {"P": 1}, 1800, 180)
        with tempfile.TemporaryDirectory() as temp:
            ordner = Path(temp)
            for ergebnisse, code, meldung in (
                ([("Beispiel.A", "Passed"), ("Beispiel.B", "Passed")], 1, "Beispiel.C"),
                ([("Beispiel.A", "Passed"), ("Beispiel.B", "Failed"),
                  ("Beispiel.C", "Passed")], 1, "Beispiel.B"),
                ([("Beispiel.A", "Passed"), ("Beispiel.B", "Passed"),
                  ("Beispiel.C", "Passed")], 0, "über 30 min"),
            ):
                with self.subTest(meldung=meldung):
                    trx_vorlage(ordner, ergebnisse)
                    status, text = gate.abgleichen(plan, gate.lese_trx(ordner), 1860, 140)
                    self.assertEqual(status, code)
                    self.assertIn(meldung, text)
                    if code == 0:
                        self.assertIn("Laufzeitdaten veraltet", text)
                        self.assertIn("Gate: 3 Klassen / 3 Tests · Soll 3,5 min · Ist 31 min"
                                      " (Bau 2,3 min) · zurückgestellt 0 Klassen (0 min),"
                                      " Liste: auswahl.md", text)

    def test_abgleich_ohne_trx_meldet_jede_fehlende_klasse(self):
        plan = gate.kappen([kandidat("A", 0, 10)], {"P": 1}, 1800, 180)
        with tempfile.TemporaryDirectory() as temp:
            code, text = gate.abgleichen(plan, gate.lese_trx(Path(temp)), 0, 0)
        self.assertEqual(code, 1)
        self.assertIn("Klasse ohne Ergebnis: Beispiel.A", text)

    def test_lernen_schreibt_deterministisch_und_erhaelt_nichtgelaufenes(self):
        with tempfile.TemporaryDirectory() as temp:
            ordner = Path(temp)
            datei = ordner / "laufzeiten.json"
            alt = dict(aufschlag=180, faktoren={"Q": 1},
                       klassen={"Alt.Test": {"projekt": "Q", "sekunden": 12, "tests": 2}})
            datei.write_text(json.dumps(alt))
            trx_vorlage(ordner, [("Beispiel.B", "Passed"), ("Beispiel.A", "Passed"),
                                 ("Beispiel.A", "Passed")])
            trx = gate.lese_trx(ordner)
            gate.lernen(datei, trx, 140)
            vorher = datei.read_bytes()
            gelernt = json.loads(vorher)
            self.assertEqual(gelernt["aufschlag"], 140)
            self.assertEqual(gelernt["faktoren"], {"P": 0.5, "Q": 1})
            self.assertEqual(gelernt["klassen"]["Alt.Test"], alt["klassen"]["Alt.Test"])
            self.assertEqual(gelernt["klassen"]["Beispiel.A"],
                             {"projekt": "P", "sekunden": 20, "tests": 2})
            self.assertLess(vorher.index(b'"Beispiel.A"'), vorher.index(b'"Beispiel.B"'))
            gate.lernen(datei, trx, 140)
            self.assertEqual(datei.read_bytes(), vorher)
