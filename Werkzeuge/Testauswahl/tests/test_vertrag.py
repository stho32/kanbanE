import contextlib
import io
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
from Werkzeuge.Testauswahl.klassen import Testklasse, quelle_dateien
from Werkzeuge.Testauswahl.quelltextlexer import ohne_literale_und_kommentare


VORLAGEN = Path(__file__).parent
WERKZEUG = VORLAGEN.parent
PROJEKT = WERKZEUG.parents[1]


def lauf_main(*argv, wurzel):
    ausgabe, fehler = io.StringIO(), io.StringIO()
    with contextlib.redirect_stdout(ausgabe), contextlib.redirect_stderr(fehler):
        code = gate.main(list(argv), wurzel=wurzel)
    return code, ausgabe.getvalue(), fehler.getvalue()


def kopie_mit_werkzeug(wurzel):
    """Kopie von Source und Werkzeugdateien, auf der `main` ohne Folgen laufen darf."""
    shutil.copytree(PROJEKT / "Source", wurzel / "Source")
    werkzeug = wurzel / "Werkzeuge/Testauswahl"
    werkzeug.mkdir(parents=True)
    shutil.copyfile(WERKZEUG / "zuordnung.toml", werkzeug / "zuordnung.toml")
    shutil.copyfile(VORLAGEN / "laufzeit-vorlage.json", werkzeug / "laufzeiten.json")
    return wurzel


FALLSCHLUESSEL = {"name", "pfade", "pfaddatei", "ausgang", "erwartet", "fehlt", "muss",
                  "direkt", "zusatz", "kern", "breit", "soll", "ohne_kappung"}


class FallbuchTests(unittest.TestCase):
    def test_anlegen_waehlt_die_nachtragsprobe_auch_bei_knappem_budget(self):
        regeln = gate.lese_regeln(WERKZEUG / "zuordnung.toml")
        zeiten = json.loads((VORLAGEN / "laufzeit-vorlage.json").read_text())
        klassen = gate.index(PROJEKT)
        for datei in ["BL/Aufgaben/AufgabeAnlegen.cs", "BL/Aufgaben/Aufgabenanlegeschritt.cs",
                      "BL/Aufgaben/Schnelleingabe/Serverkalendertag.cs", "Web/Aufgaben/Aufgabenendpunkt.cs"]:
            with self.subTest(datei=datei):
                plan = gate.auswahl([f"Source/KanbanE.{datei}"], klassen, regeln, zeiten, budget=1, worker=1)
                pflicht = {k["name"] for k in plan["gewaehlt"] if k["rang"] == 0}
                self.assertIn("KanbanE.BL.IntegrationTests.Ereignisse.Nachtragen.NachtragenAnlegenTests", pflicht)

    def test_neuer_aufgabenweg_ohne_board_waehlt_die_abtastungen_aller_wege_auch_bei_knappem_budget(self):
        # #98 (B1604): ein neuer Weg in einer Aufgaben-Endpunktdatei muss die Listen der Wege sehen — Key-Wege, falsche Methode, Superadmin, Eingeladener.
        regeln = gate.lese_regeln(WERKZEUG / "zuordnung.toml")
        zeiten = json.loads((VORLAGEN / "laufzeit-vorlage.json").read_text())
        klassen = gate.index(PROJEKT)
        plan = gate.auswahl(["Source/KanbanE.Web/Aufgaben/Aufgabenohneboardendpunkt.cs"], klassen, regeln, zeiten, budget=1, worker=1)
        pflicht = {k["name"].rsplit(".", 1)[-1] for k in plan["gewaehlt"] if k["rang"] == 0}
        for klasse in ["ApiKeyAnlegenTests", "FalscheMethodeTests", "LesewegeDesSuperadminTests", "SchreibwegeDesSuperadminTests", "EingeladenerSiehtNurTests"]:
            with self.subTest(klasse=klasse):
                self.assertIn(klasse, pflicht)

    def test_key_aufrufe_bleiben_bei_anmeldepflicht_takt_und_boardrechten_im_budget(self):
        regeln = gate.lese_regeln(WERKZEUG / "zuordnung.toml")
        zeiten = json.loads((VORLAGEN / "laufzeit-vorlage.json").read_text())
        klassen = gate.index(PROJEKT)
        for pfad in ["Source/KanbanE.Web/Anmeldung/Anmeldepflicht.cs",
                     "Source/KanbanE.Web/Anmeldung/Taktpruefung.cs",
                     "Source/KanbanE.Web/Boards/Rechteendpunkt.cs"]:
            with self.subTest(pfad=pfad):
                plan = gate.auswahl([pfad], klassen, regeln, zeiten, budget=1, worker=1)
                pflicht = {k["name"] for k in plan["gewaehlt"] if k["rang"] == 0}
                erwartet = {"KanbanE.AcceptanceTests.Testfaelle.Keys.KeyAufrufeLesenTests",
                            "KanbanE.AcceptanceTests.Testfaelle.Keys.KeyAufrufeSchreibenTests"}
                self.assertEqual(erwartet - pflicht, set())

    def test_kreissichtbarkeit_waehlt_die_aufgabenlese_integration_auch_bei_knappem_budget(self):
        regeln = gate.lese_regeln(WERKZEUG / "zuordnung.toml")
        zeiten = json.loads((VORLAGEN / "laufzeit-vorlage.json").read_text())
        klassen = gate.index(PROJEKT)
        for pfad in ["Source/KanbanE.BL/Boards/Platzierung/Kreissichtbarkeit.cs",
                     "Source/KanbanE.BL/Aufgaben/Lesen/AufgabenleseRepository.cs"]:
            with self.subTest(pfad=pfad):
                plan = gate.auswahl([pfad], klassen, regeln, zeiten, budget=1, worker=1)
                pflicht = {k["name"] for k in plan["gewaehlt"] if k["rang"] == 0}
                self.assertIn("KanbanE.BL.IntegrationTests.Aufgaben.Lesen.AufgabeLesenTests", pflicht)

    def test_teilaufgaben_methodenprobe_bleibt_bei_routing_und_kreisweg_im_budget(self):
        regeln = gate.lese_regeln(WERKZEUG / "zuordnung.toml")
        zeiten = json.loads((VORLAGEN / "laufzeit-vorlage.json").read_text())
        klassen = gate.index(PROJEKT)
        for pfad in ["Source/KanbanE.Web/Aufgaben/Aufgabennummerendpunkt.cs",
                     "Source/KanbanE.Web/Aufgaben/Teilaufgabenendpunkt.cs",
                     "Source/KanbanE.Web/Start/Webanwendung.cs",
                     "Source/KanbanE.Web/ApiWege.cs",
                     "Source/KanbanE.Web/Wege/Fangwegendpunkt.cs",
                     "Source/KanbanE.Web/Wege/Wegmethoden.cs",
                     "Source/KanbanE.BL/Wege/Fangweg.cs",
                     "Source/KanbanE.BL/Aufgaben/Lesen/AufgabeLesen.cs",
                     "Source/KanbanE.BL/Aufgaben/Lesen/Nummernadresse.cs"]:
            with self.subTest(pfad=pfad):
                plan = gate.auswahl([pfad], klassen, regeln, zeiten, budget=1, worker=1)
                pflicht = {k["name"] for k in plan["gewaehlt"] if k["rang"] == 0}
                self.assertIn("KanbanE.AcceptanceTests.Testfaelle.Aufgaben.TeilaufgabenUeberDieApiTests", pflicht)

    def test_aufgabenleseweg_waehlt_die_feldpruefung_der_api_auch_bei_knappem_budget(self):
        regeln = gate.lese_regeln(WERKZEUG / "zuordnung.toml")
        zeiten = json.loads((VORLAGEN / "laufzeit-vorlage.json").read_text())
        klassen = gate.index(PROJEKT)
        for pfad in ["Source/KanbanE.Web/Aufgaben/Aufgabenleseantwort.cs",
                     "Source/KanbanE.Web/Aufgaben/Aufgabenleseendpunkt.cs",
                     "Source/KanbanE.Web/Aufgaben/Aufgabennummerendpunkt.cs",
                     "Source/KanbanE.BL/Aufgaben/Lesen/AufgabeLesen.cs",
                     "Source/KanbanE.BL/Aufgaben/Lesen/AufgabenleseRepository.cs"]:
            with self.subTest(pfad=pfad):
                plan = gate.auswahl([pfad], klassen, regeln, zeiten, budget=1, worker=1)
                pflicht = {k["name"] for k in plan["gewaehlt"] if k["rang"] == 0}
                self.assertIn("KanbanE.AcceptanceTests.Testfaelle.Aufgaben.AufgabeLesenTests", pflicht)

    def test_key_und_kartenzug_bleiben_auch_bei_knappem_budget_gewaehlt(self):
        regeln = gate.lese_regeln(WERKZEUG / "zuordnung.toml")
        zeiten = json.loads((VORLAGEN / "laufzeit-vorlage.json").read_text())
        klassen = gate.index(PROJEKT)
        gemeinsam = ["BL/Benutzer/AngemeldeterBenutzer.cs", "BL/Wege/Agentensperre.cs", "BL/Wege/Wegwirkung.cs",
                     "Web/Anmeldung/Anmeldepflicht.cs", "BL/Boards/Einstellungen/Boardeinstellungszugang.cs"]
        proben = {
            "SpaltenAnlegenUmbenennenTests": gemeinsam + ["BL/Boards/Spalten/Spaltenzugang.cs", "Web/Boards/Spaltenendpunkt.cs"],
            "TermineSchreibenTests": gemeinsam + ["BL/Boards/Termine/Terminzugang.cs", "Web/Boards/Termineendpunkt.cs"],
            "KarteZiehenTests": ["AcceptanceTests/Treiber/KartenzugImBrowser.cs",
                                 "AcceptanceTests/Testsprache/Browser/KartenzugImBrowser.cs"],
        }
        for klasse, pfade in proben.items():
            for datei in pfade:
                with self.subTest(datei=datei, klasse=klasse):
                    plan = gate.auswahl([f"Source/KanbanE.{datei}"], klassen, regeln, zeiten, budget=1, worker=1)
                    pflicht = {k["name"].rsplit(".", 1)[-1] for k in plan["gewaehlt"] if k["rang"] == 0}
                    self.assertIn(klasse, pflicht)

    def test_kopfzeile_zieht_die_popoverproben_auch_bei_knappem_budget(self):
        regeln = gate.lese_regeln(WERKZEUG / "zuordnung.toml")
        zeiten = json.loads((VORLAGEN / "laufzeit-vorlage.json").read_text())
        klassen = gate.index(PROJEKT)
        erwartet = {"BoardAnlegenImBrowserTests", "BoardAnsehenImBrowserTests",
                    "BoardWechselnImBrowserTests", "KopfzeileSchmalImBrowserTests"}
        for datei in ["index.html", "anmeldung.js", "anmeldung.css", "board-anlegen.css"]:
            with self.subTest(datei=datei):
                pfad = f"Source/KanbanE.Web/wwwroot/{datei}"
                plan = gate.auswahl([pfad], klassen, regeln, zeiten, budget=1, worker=1)
                pflicht = {k["name"].rsplit(".", 1)[-1] for k in plan["gewaehlt"] if k["rang"] == 0}
                self.assertEqual(erwartet - pflicht, set())

    def test_boardteilewaechter_wird_bei_jeder_schemaaenderung_und_am_inventar_unkappbar_gewaehlt(self):
        regeln = gate.lese_regeln(WERKZEUG / "zuordnung.toml")
        zeiten = json.loads((VORLAGEN / "laufzeit-vorlage.json").read_text())
        klassen = gate.index(PROJEKT)
        for pfad in ["Source/KanbanE.BL/Migrationen/9999_neuer_boardteil.sql",
                     "Source/KanbanE.BL/Boardkopie/Boardteile.cs"]:
            with self.subTest(pfad=pfad):
                plan = gate.auswahl([pfad], klassen, regeln, zeiten, budget=1, worker=1)
                pflicht = {k["name"].rsplit(".", 1)[-1] for k in plan["gewaehlt"] if k["rang"] == 0}
                self.assertIn("BoardteileTests", pflicht)

    def test_schemawaechter_laufen_bei_jeder_migration_auf_rang_0(self):
        # #39: dbo.AufgabeSchluessel fehlte in Boardteile, das Gate hatte BoardteileTests nicht gewählt; jede Klasse, die das ganze Schema
        # nach einer Eigenschaft ihrer Tabellen absucht (sys.tables, sys.foreign_keys), gehört unkappbar zu jeder Migration.
        regeln = gate.lese_regeln(WERKZEUG / "zuordnung.toml")
        zeiten = json.loads((VORLAGEN / "laufzeit-vorlage.json").read_text())
        klassen = gate.index(PROJEKT)
        erwartet = {"BoardteileTests", "SchemaregelTests", "SpaltenverweiseTests", "WeltFeldlisteTests"}
        for pfad in ["Source/KanbanE.BL/Migrationen/9999_neue_tabelle.sql", "Source/KanbanE.BL/Migrationen/0049_aufgabe_schluessel.sql"]:
            with self.subTest(pfad=pfad):
                plan = gate.auswahl([pfad], klassen, regeln, zeiten, budget=1, worker=1)
                pflicht = {k["name"].rsplit(".", 1)[-1] for k in plan["gewaehlt"] if k["rang"] == 0}
                self.assertEqual(erwartet - pflicht, set())

    def test_feldinventar_bleibt_fuer_alle_markup_und_skriptquellen_im_budget(self):
        regeln = gate.lese_regeln(WERKZEUG / "zuordnung.toml")
        zeiten = json.loads((VORLAGEN / "laufzeit-vorlage.json").read_text())
        klassen = gate.index(PROJEKT)
        wurzel = PROJEKT / "Source/KanbanE.Web/wwwroot"
        felderweiterungen = {".js", ".html", ".mjs"}
        bestand = [pfad.relative_to(wurzel) for pfad in wurzel.rglob("*")
                   if pfad.is_file() and pfad.suffix in felderweiterungen]
        neue_dateien = ["neues-feld.js", "neue-maske.html", "unterordner/neues-feld.mjs"]
        for datei in [*bestand, *neue_dateien, "neuer-stil.css"]:
            with self.subTest(datei=datei):
                pfad = (wurzel / datei).relative_to(PROJEKT).as_posix()
                plan = gate.auswahl([pfad], klassen, regeln, zeiten, budget=1, worker=1)
                pflichtklassen = {k["name"].rsplit(".", 1)[-1] for k in plan["gewaehlt"]
                                  if k["rang"] == 0}
                self.assertEqual("FeldansichtenInventarTests" in pflichtklassen,
                                 Path(datei).suffix in felderweiterungen)

    def test_wegwaechter_laufen_bei_jeder_registrierung_und_freigabe_von_wegen(self):
        regeln = gate.lese_regeln(WERKZEUG / "zuordnung.toml")
        zeiten = json.loads((VORLAGEN / "laufzeit-vorlage.json").read_text())
        klassen = gate.index(PROJEKT)
        wegcode = re.compile(r"\.Map(?:Get|Post|Put|Delete|Patch|Methods|Fallback)\(|\bAuchMitKey\b|\bAuchBeiPasswortpflicht\b")
        bestand = [pfad.relative_to(PROJEKT).as_posix() for pfad in (PROJEKT / "Source/KanbanE.Web").rglob("*.cs")
                   if pfad.name != "Startseite.cs" and wegcode.search(pfad.read_text(encoding="utf-8"))]  # Startseite: Seite, kein API-Weg
        self.assertGreater(len(bestand), 20)
        neue = ["Source/KanbanE.Web/Neu/Neuerendpunkt.cs", "Source/KanbanE.Web/Neu/NeuerEndpunkt.cs"]
        for pfad in [*bestand, *neue]:
            with self.subTest(pfad=pfad):
                plan = gate.auswahl([pfad], klassen, regeln, zeiten, budget=1, worker=1)
                pflicht = {k["name"].rsplit(".", 1)[-1] for k in plan["gewaehlt"] if k["rang"] == 0}
                self.assertLessEqual({"ApiKeyAnlegenTests", "VergebenesPasswortApiTests",
                                      "AlsAgentHandlungTests", "SchreibwegeDesSuperadminTests",
                                      "PfadwertregelnRoutentestTests"}, pflicht)

    def test_pfadwertregeln_routentest_wird_bei_wegen_wegvorlagen_und_tabelle_unkappbar_gewaehlt(self):
        # #312: #35 brachte `/api/aufgaben/{kreis}/{nummer}` ohne Zeile der Tabelle, und kein Gate wählte den Wächter.
        regeln = gate.lese_regeln(WERKZEUG / "zuordnung.toml")
        zeiten = json.loads((VORLAGEN / "laufzeit-vorlage.json").read_text())
        klassen = gate.index(PROJEKT)
        dateien = ["Source/KanbanE.Web/Aufgaben/Aufgabennummerendpunkt.cs", "Source/KanbanE.Web/Aufgaben/Ziehendpunkt.cs",
                   "Source/KanbanE.Web/Start/Webanwendung.cs", "Source/KanbanE.Web/ApiWege.cs", "Source/KanbanE.Web/Protokoll/Pfadfeld.cs",
                   "Source/KanbanE.BL.Tests/Wege/Pfadwertregeln.cs",
                   "Source/KanbanE.AcceptanceTests/Testsprache/Api/Beschreibungspruefung.Pfadwertregeln.cs"]
        for pfad in dateien:
            with self.subTest(pfad=pfad):
                plan = gate.auswahl([pfad], klassen, regeln, zeiten, budget=1, worker=1)
                pflicht = {k["name"].rsplit(".", 1)[-1] for k in plan["gewaehlt"] if k["rang"] == 0}
                self.assertIn("PfadwertregelnRoutentestTests", pflicht)

    def test_spalten_keywege_und_pflichtmeldungen_bleiben_auch_bei_knappem_budget_gewaehlt(self):
        regeln = gate.lese_regeln(WERKZEUG / "zuordnung.toml")
        zeiten = json.loads((VORLAGEN / "laufzeit-vorlage.json").read_text())
        klassen = gate.index(PROJEKT)
        keywege = {"AlsAgentHandlungTests", "SchreibwegeDesSuperadminTests"}
        browser = {"VergebenesPasswortBrowserTests"}
        dateien = {
            "KanbanE.BL/Migrationen/9999_neue_tabelle.sql": {"AlsAgentHandlungTests"},
            "KanbanE.Web/Anmeldung/Anmeldepflicht.cs": keywege | browser,
            "KanbanE.Web/Anmeldung/Keyfreigabe.cs": keywege,
            "KanbanE.AcceptanceTests/Testsprache/Api/FalscheMethode.Keys.cs": keywege,
            "KanbanE.AcceptanceTests/Testsprache/Keys/EigeneKeys.cs": keywege,
            "KanbanE.Web/wwwroot/index.html": browser,
            "KanbanE.Web/wwwroot/passwortpflicht.js": browser,
            "KanbanE.AcceptanceTests/Treiber/Anmeldeseite.Passwortpflicht.cs": browser,
        }
        for datei, erwartet in dateien.items():
            with self.subTest(datei=datei):
                plan = gate.auswahl(["Source/" + datei], klassen, regeln, zeiten, budget=1, worker=1)
                pflicht = {k["name"].rsplit(".", 1)[-1] for k in plan["gewaehlt"] if k["rang"] == 0}
                self.assertLessEqual(erwartet, pflicht)

    def test_neue_aufgabenwege_waehlen_die_wegabtastungen_und_die_boardloeschung(self):
        regeln = gate.lese_regeln(WERKZEUG / "zuordnung.toml")
        zeiten = json.loads((VORLAGEN / "laufzeit-vorlage.json").read_text())
        klassen = gate.index(PROJEKT)
        for pfad in ["Source/KanbanE.Web/Aufgaben/Aufgabenlisteendpunkt.cs", "Source/KanbanE.Web/Aufgaben/Aufgabennummerendpunkt.cs",
                     "Source/KanbanE.Web/Aufgaben/Aufgabenreservierungsendpunkt.cs", "Source/KanbanE.Web/Aufgaben/Ziehendpunkt.cs"]:
            with self.subTest(pfad=pfad):
                plan = gate.auswahl([pfad], klassen, regeln, zeiten, budget=1, worker=1)
                pflicht = {k["name"].rsplit(".", 1)[-1] for k in plan["gewaehlt"] if k["rang"] == 0}
                self.assertLessEqual({"ApiKeyAnlegenTests", "BoardLoeschenApiTests", "LesewegeDesSuperadminTests",
                                      "SchreibwegeDesSuperadminTests", "FalscheMethodeTests"}, pflicht)

    def test_zustaendigenauswahl_wird_auch_ohne_geaenderte_testklasse_gewaehlt(self):
        regeln = gate.lese_regeln(WERKZEUG / "zuordnung.toml")
        zeiten = json.loads((VORLAGEN / "laufzeit-vorlage.json").read_text())
        klassen = gate.index(PROJEKT)
        dateien = {
            "Source/KanbanE.Web/wwwroot/personen-auswahl.js": None,
            "Source/KanbanE.Web/wwwroot/personen-auswahlsuche.js": "personen-auswahlsuche.test.cjs",
            "Source/KanbanE.Web/wwwroot/kuerzelstueck.js": "personen-auswahl.test.cjs",
            "Source/KanbanE.Web/wwwroot/aufgabe-neu.js": None,
            "Source/KanbanE.Web/wwwroot/personen-auswahl.css": None,
        }
        for datei, modultest in dateien.items():
            with self.subTest(datei=datei):
                plan = gate.auswahl([datei], klassen, regeln, zeiten, worker=1, ohne_kappung=True)
                direkt = {k["name"].rsplit(".", 1)[-1] for k in plan["gewaehlt"]
                          if k["grund"].startswith("direkt")}
                self.assertIn("ZustaendigeWaehlenImBrowserTests", direkt)
                if modultest:
                    self.assertIn(f"node --test Werkzeuge/Tests/{modultest}", plan["zusatz"])

    def test_fallbuch(self):
        regeln = gate.lese_regeln(WERKZEUG / "zuordnung.toml")
        zeiten = json.loads((VORLAGEN / "laufzeit-vorlage.json").read_text())
        klassen = gate.index(PROJEKT)
        for fall in tomllib.loads((VORLAGEN / "faelle.toml").read_text())["fall"]:
            with self.subTest(fall=fall["name"]):
                self.assertLessEqual(fall.keys(), FALLSCHLUESSEL)
                pfade = fall.get("pfade")
                if pfade is None:
                    pfade = (VORLAGEN / fall["pfaddatei"]).read_text().splitlines()
                ohne_kappung = fall.get("ohne_kappung", False)
                plan = gate.auswahl(pfade, klassen, regeln, zeiten,
                                    ohne_kappung=ohne_kappung, worker=1)
                rang_null = {k["name"] for k in plan["gewaehlt"] if k["rang"] == 0}
                kurznamen = {name.rsplit(".", 1)[-1] for name in rang_null}
                self.assertEqual(set(fall.get("muss", [])) - rang_null - kurznamen, set())
                namen = {k["name"].rsplit(".", 1)[-1] for k in plan["gewaehlt"]}
                if not ohne_kappung or "ausgang" in fall:
                    self.assertEqual(plan["ausgang"], fall.get("ausgang", 0))
                self.assertTrue(set(fall.get("erwartet", [])) <= namen, namen)
                self.assertFalse(set(fall.get("fehlt", [])) & namen)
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
                        or k.klasse in {"GeruestProgrammStartenTests", "BeschreibungspruefungTests"}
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
                if not ohne_kappung and plan["ausgang"] != 11:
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
    def test_bei_jeder_testquelle_bleiben_laenge_und_umbruchpositionen_gleich(self):
        for projekt in gate.PROJEKTE:
            quellen = [pfad for pfad in quelle_dateien(PROJEKT / "Source" / projekt)
                       if pfad.suffix == ".cs"]
            self.assertTrue(quellen, projekt)
            for pfad in quellen:
                with self.subTest(pfad=pfad):
                    with pfad.open(encoding="utf-8-sig", newline="") as datei:
                        text = datei.read()
                    geleert = ohne_literale_und_kommentare(text)
                    self.assertEqual(len(geleert), len(text))
                    self.assertEqual(umbrueche(geleert), umbrueche(text))

    def test_index_erfasst_testdateien_mit_echtem_namensraum(self):
        klassen = gate.index(PROJEKT)
        dateien = {k.datei for k in klassen}
        erwartet = {
            pfad.relative_to(PROJEKT).as_posix()
            for projekt in gate.PROJEKTE
            for pfad in (PROJEKT / "Source" / projekt).rglob("*.cs")
            if re.search(r"^[ \t]*\[[^\]\n]*\b(?:Test|TestCase|TestCaseSource|Theory)\b",
                         pfad.read_text(encoding="utf-8-sig"), re.MULTILINE)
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

    def test_index_erkennt_jede_form_einer_testklasse(self):
        quellen = {
            "RetryTests": "[TestFixture]\npublic class RetryTests {\n"
                          "    [Retry(2), Test]\n    public void P() {}\n}\n",
            "CategoryTests": "public class CategoryTests {\n"
                             '    [Category("x"), Test]\n    public void P() {}\n}\n',
            "TheoryTests": "public class TheoryTests {\n    [Theory]\n"
                           "    public void P(int wert) {}\n}\n",
            "EinzeiligTests": "[TestFixture] public class EinzeiligTests "
                              "{ [Test] public void P() {} }\n",
            "ReiheTests": "public class ReiheTests {\n"
                          "    [TestCase(new[] { 1, 2 })]\n    public void Reihe(int[] werte) {}\n"
                          "    [Test]\n    public void Wert([Values(1, 2)] int x) {}\n}\n",
            "BasisTests": "public abstract class BasisTests {\n    [Test]\n"
                          "    public void Geerbt() {}\n}\n",
            "AbgeleitetTests": "public class AbgeleitetTests : BasisTests\n{\n}\n",
            "AAFolgeTests": "public sealed class AAFolgeTests : AErbeTests\n{\n}\n",
            "AErbeTests": "public class AErbeTests : MittelTests\n{\n}\n",
            "MittelTests": "public abstract class MittelTests : BasisTests\n{\n}\n",
            "Hilfe": "public class Hilfe<T> where T : class\n{\n"
                     "    private string attribut = \"[Test]\";\n}\n",
        }
        with tempfile.TemporaryDirectory() as ordner:
            wurzel = Path(ordner)
            for projekt in gate.PROJEKTE:
                (wurzel / "Source" / projekt).mkdir(parents=True)
            for name, text in quellen.items():
                datei = wurzel / f"Source/KanbanE.BL.Tests/Boards/{name}.cs"
                datei.parent.mkdir(exist_ok=True)
                datei.write_text("namespace Proben.Formen;\n" + text, encoding="utf-8")
            self.assertEqual([k.name for k in gate.index(wurzel)], [
                f"Proben.Formen.{name}" for name in (
                    "AAFolgeTests", "AErbeTests", "AbgeleitetTests", "CategoryTests",
                    "EinzeiligTests", "ReiheTests", "RetryTests", "TheoryTests")])

    def test_neue_testdatei_in_allen_formen_liegt_auf_rang_0(self):
        regeln = gate.lese_regeln(WERKZEUG / "zuordnung.toml")
        for text in ("[Retry(2), Test]", '[Category("x"), Test]', "[Theory]"):
            with self.subTest(attribut=text), tempfile.TemporaryDirectory() as ordner:
                wurzel = Path(ordner)
                for projekt in gate.PROJEKTE:
                    (wurzel / "Source" / projekt).mkdir(parents=True)
                pfad = "Source/KanbanE.BL.Tests/Boards/NeuTests.cs"
                (wurzel / pfad).parent.mkdir()
                (wurzel / pfad).write_text(
                    f"namespace KanbanE.BL.Tests.Boards;\npublic class NeuTests\n{{\n"
                    f"    {text}\n    public void P() {{}}\n}}\n", encoding="utf-8")
                zeiten = dict(aufschlag=0, faktoren={}, klassen={
                    "Anderes.Test": dict(projekt="KanbanE.BL.Tests", sekunden=1, tests=1)})
                plan = gate.auswahl([pfad], gate.index(wurzel), regeln, zeiten)
                self.assertIn("FullyQualifiedName~KanbanE.BL.Tests.Boards.NeuTests.",
                              gate.ausgabedateien(plan)["auswahl.filter"])
                self.assertEqual({k["name"]: k["rang"] for k in plan["gewaehlt"]
                                  if k["name"].endswith("NeuTests")},
                                 {"KanbanE.BL.Tests.Boards.NeuTests": 0})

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

    def test_pruefen_meldet_testdatei_ohne_erkannte_klasse(self):
        with tempfile.TemporaryDirectory() as ordner:
            wurzel = kopie_mit_werkzeug(Path(ordner))
            datei = wurzel / "Source/KanbanE.BL.Tests/Boards/RandfallTests.cs"
            datei.write_text("namespace Proben;\npublic record RandfallTests\n{\n"
                             "    [Test]\n    public void P() {}\n}\n", encoding="utf-8")
            code, _, fehler = lauf_main("pruefen", wurzel=wurzel)
            self.assertEqual(code, 1)
            self.assertIn("Boards/RandfallTests.cs", fehler)

    def test_pruefen_meldet_testklasse_ohne_themenordner(self):
        with tempfile.TemporaryDirectory() as ordner:
            wurzel = kopie_mit_werkzeug(Path(ordner))
            datei = wurzel / "Source/KanbanE.BL.IntegrationTests/RandfallTests.cs"
            datei.write_text("namespace Proben;\npublic class RandfallTests\n{\n"
                             "    [Test]\n    public void P() {}\n}\n", encoding="utf-8")
            code, _, fehler = lauf_main("pruefen", wurzel=wurzel)
            self.assertEqual(code, 1)
            self.assertIn("IntegrationTests/RandfallTests.cs", fehler)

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


def umbrueche(text):
    return [(treffer.start(), treffer.group()) for treffer in re.finditer(r"[\r\n]", text)]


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

    def test_pfade_mit_umlaut_und_leerzeichen_kommen_unverstuemmelt_an(self):
        with tempfile.TemporaryDirectory() as ordner:
            def git(*args):
                subprocess.run(["git", "-C", ordner, *args], check=True, capture_output=True)

            git("init", "-q")
            git("config", "user.email", "test@example.invalid")
            git("config", "user.name", "Test")
            (Path(ordner) / "start").write_text("x\n")
            git("add", "--", "start")
            git("commit", "-qm", "Basis")
            pfad = "Source/Größe Prüfung/Straße.cs"
            (Path(ordner) / pfad).parent.mkdir(parents=True)
            (Path(ordner) / pfad).write_text("y\n")
            git("add", "--", pfad)
            git("commit", "-qm", "Neu")
            self.assertEqual(gate.diff_pfade(Path(ordner), "HEAD~1"), [pfad])


def trx_vorlage(ordner, ergebnisse, name="probe.trx", projekt="P"):
    """Minimale VSTest-TRX mit Anzeigenamen, die nicht den Klassennamen tragen."""
    ausgaben, definitionen = [], []
    for nr, (klasse, status) in enumerate(ergebnisse):
        ausgaben.append(f'<UnitTestResult testId="{nr}" testName="Variantenfall(1)" '
                        f'outcome="{status}" duration="00:00:10.0000000" />')
        definitionen.append(f'<UnitTest id="{nr}"><TestMethod className="{klasse}" '
                            f'codeBase="/build/{projekt}.dll" /></UnitTest>')
    (ordner / name).write_text(
        '<TestRun xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010">'
        '<Times start="2026-11-30T10:00:00Z" finish="2026-11-30T10:00:15Z"/>'
        f'<Results>{"".join(ausgaben)}</Results>'
        f'<TestDefinitions>{"".join(definitionen)}</TestDefinitions></TestRun>',
        encoding="utf-8",
    )


class LaufTests(unittest.TestCase):
    def test_abgleich_unterscheidet_r00005_zeitprobe_von_ausgefallenen_gatetests(self):
        projekt = "KanbanE.AcceptanceTests"
        klasse = projekt + ".Testfaelle.Benutzer.AnmeldenUndAbmeldenTests"
        zeitprobe = ("Wenn_unbekannter_name_und_falsches_passwort_abwechselnd_"
                     "gemessen_werden_dann_brauchen_beide_vergleichbar_lange")
        plan = gate.kappen([kandidat("A", 0, 10) | {"name": klasse, "projekt": projekt}],
                           {projekt: 1}, 1800, 180)
        with tempfile.TemporaryDirectory() as temp:
            ordner = Path(temp)
            for status, grund, erwartet in [
                ("NotExecuted", "Zeit-Rauchprobe, kein Gate (R00005)", 0),
                ("NotExecuted", "Anderer Grund", 1),
                ("Failed", "Zeit-Rauchprobe, kein Gate (R00005)", 1),
            ]:
                with self.subTest(status=status, grund=grund):
                    trx_vorlage(ordner, [(klasse, "Passed"), (klasse, status)], "probe.trx", projekt)
                    datei = ordner / "probe.trx"
                    text = datei.read_text()
                    alt = (f'<UnitTestResult testId="1" testName="Variantenfall(1)" '
                           f'outcome="{status}" duration="00:00:10.0000000" />')
                    neu = (f'<UnitTestResult testId="1" testName="{zeitprobe}" '
                           f'outcome="{status}" duration="00:00:10.0000000">'
                           f'<Output><ErrorInfo><Message>{grund}</Message></ErrorInfo>'
                           f'</Output></UnitTestResult>')
                    self.assertIn(alt, text)
                    text = text.replace(alt, neu)
                    datei.write_text(text)
                    code, meldung = gate.abgleichen(plan, gate.lese_trx(ordner), 20, 0)
                    self.assertEqual(erwartet, code, meldung)
                    if erwartet == 0:
                        self.assertIn("1 ausdrücklich nicht im Gate", meldung)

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
            self.assertEqual(gelernt["kontention"], {"P": {"1": 0.5}, "Q": {"1": 1}})
            self.assertEqual(gelernt["klassen"]["Alt.Test"], alt["klassen"]["Alt.Test"])
            self.assertEqual(gelernt["klassen"]["Beispiel.A"],
                             {"projekt": "P", "sekunden": 20, "tests": 2})
            self.assertLess(vorher.index(b'"Beispiel.A"'), vorher.index(b'"Beispiel.B"'))
            gate.lernen(datei, trx, 140)
            self.assertEqual(datei.read_bytes(), vorher)

    def test_lese_trx_liest_jede_datei_des_ordners(self):
        plan = gate.kappen([kandidat("A", 0, 10), kandidat("D", 0, 10) | {"projekt": "Q"}],
                           {"P": 1, "Q": 1}, 1800, 180)
        with tempfile.TemporaryDirectory() as temp:
            ordner = Path(temp)
            trx_vorlage(ordner, [("Beispiel.A", "Passed")], "a.trx", "P")
            trx_vorlage(ordner, [("Beispiel.D", "Passed")], "d.trx", "Q")
            laeufe = gate.lese_trx(ordner)
            self.assertEqual({e.klasse for lauf in laeufe for e in lauf.ergebnisse},
                             {"Beispiel.A", "Beispiel.D"})
            self.assertEqual(gate.abgleichen(plan, laeufe, 20, 0)[0], 0)
            datei = ordner / "laufzeiten.json"
            datei.write_text(json.dumps(dict(aufschlag=180, faktoren={}, klassen={})))
            gate.lernen(datei, laeufe, None)
            self.assertEqual(set(json.loads(datei.read_text())["kontention"]), {"P", "Q"})


class BefehlsTests(unittest.TestCase):
    """Die Ausgänge, an denen das Gate hängt, über `main` wie im Gate-Aufruf."""

    def test_pruefen_erkennt_p4_mit_vierfachem_rohstring(self):
        self._pruefe_p4(geschlossen=True)

    def test_pruefen_meldet_p4_mit_offenem_rohstring(self):
        self._pruefe_p4(geschlossen=False)

    def _pruefe_p4(self, *, geschlossen):
        pfad = "Source/KanbanE.BL.Tests/Architektur/QuelltextTests.cs"
        name = "KanbanE.BL.Tests.Architektur.QuelltextTests"
        vorlage = (VORLAGEN / "quelltexttests-p4.cs.txt").read_text(encoding="utf-8")
        if not geschlossen:
            kopf, ende = vorlage.rsplit('""""', 1)
            vorlage = kopf + ende

        with tempfile.TemporaryDirectory() as ordner:
            wurzel = kopie_mit_werkzeug(Path(ordner))
            (wurzel / pfad).write_text(vorlage, encoding="utf-8")
            werkzeug = wurzel / "Werkzeuge/Testauswahl"
            for datei in WERKZEUG.glob("*.py"):
                shutil.copyfile(datei, werkzeug / datei.name)

            lauf = subprocess.run(
                [sys.executable, str(werkzeug / "testauswahl.py"), "pruefen"],
                cwd=wurzel, capture_output=True, text=True, timeout=60,
            )
            index = {(k.name, k.datei) for k in gate.index(wurzel)}

            if geschlossen:
                self.assertEqual((lauf.returncode, lauf.stderr), (0, ""))
                self.assertIn("Zuordnung geprüft", lauf.stdout)
                self.assertIn((name, pfad), index)
            else:
                self.assertEqual(lauf.returncode, 1)
                self.assertIn(f"Testdatei ohne erkannte Testklasse: {pfad}", lauf.stderr)
                self.assertNotIn("Traceback", lauf.stderr)
                self.assertNotIn((name, pfad), index)

    def test_pruefen_endet_mit_1_bei_neuem_ordner_und_mit_0_am_echten_baum(self):
        code, ausgabe, fehler = lauf_main("pruefen", wurzel=PROJEKT)
        self.assertEqual((code, fehler), (0, ""))
        self.assertIn("Zuordnung geprüft", ausgabe)
        with tempfile.TemporaryDirectory() as ordner:
            wurzel = kopie_mit_werkzeug(Path(ordner))
            self.assertEqual(lauf_main("pruefen", wurzel=wurzel)[0], 0)
            (wurzel / "Source/KanbanE.BL/Kommentare").mkdir()
            code, _, fehler = lauf_main("pruefen", wurzel=wurzel)
            self.assertEqual(code, 1)
            self.assertIn("Source/KanbanE.BL/Kommentare/", fehler)

    def test_abgleichen_endet_mit_1_ohne_ergebnis_und_mit_0_bei_bestandenen(self):
        plan = gate.kappen([kandidat(n, 0, 10) for n in "ABC"], {"P": 1}, 1800, 180)
        with tempfile.TemporaryDirectory() as temp:
            wurzel = Path(temp)
            auswahl, trx = wurzel / "auswahl.json", wurzel / "trx"
            trx.mkdir()
            auswahl.write_text(gate.ausgabedateien(plan)["auswahl.json"], encoding="utf-8")
            argumente = ("abgleichen", "--auswahl", str(auswahl), "--trx", str(trx),
                         "--sekunden", "40", "--build-sekunden", "140")
            trx_vorlage(trx, [("Beispiel.A", "Passed"), ("Beispiel.B", "Passed")])
            code, ausgabe, _ = lauf_main(*argumente, wurzel=wurzel)
            self.assertEqual(code, 1)
            self.assertIn("Klasse ohne Ergebnis: Beispiel.C", ausgabe)
            trx_vorlage(trx, [(f"Beispiel.{n}", "Passed") for n in "ABC"])
            code, ausgabe, _ = lauf_main(*argumente, wurzel=wurzel)
            self.assertEqual(code, 0)
            self.assertIn("(Bau 2,3 min)", ausgabe)

    def test_lernen_schreibt_laufzeitdaten_mit_dem_aufschlag(self):
        with tempfile.TemporaryDirectory() as temp:
            wurzel = kopie_mit_werkzeug(Path(temp))
            trx = wurzel / "trx"
            trx.mkdir()
            trx_vorlage(trx, [("Beispiel.A", "Passed")])
            code, ausgabe, _ = lauf_main("lernen", "--trx", str(trx),
                                         "--build-sekunden", "140", wurzel=wurzel)
            self.assertEqual(code, 0)
            self.assertIn("Laufzeitdaten geschrieben", ausgabe)
            gelernt = json.loads((wurzel / "Werkzeuge/Testauswahl/laufzeiten.json").read_text())
            self.assertEqual(gelernt["aufschlag"], 140)
            self.assertEqual(gelernt["klassen"]["Beispiel.A"],
                             {"projekt": "P", "sekunden": 10, "tests": 1})

    def test_fehlender_trx_ordner_endet_mit_2(self):
        with tempfile.TemporaryDirectory() as temp:
            wurzel = kopie_mit_werkzeug(Path(temp))
            code, _, fehler = lauf_main("lernen", "--trx", str(wurzel / "weg"), wurzel=wurzel)
            self.assertEqual(code, 2)
            self.assertIn("TRX-Ordner fehlt", fehler)
