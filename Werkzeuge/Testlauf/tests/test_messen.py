from contextlib import redirect_stderr, redirect_stdout
from datetime import datetime, timedelta, timezone
from io import StringIO
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest
import xml.etree.ElementTree as ET

from Werkzeuge.Testlauf import messen


def trx(ordner, intervalle):
    beginn = datetime(2026, 1, 1, tzinfo=timezone.utc)

    def zeit(sekunden):
        return (beginn + timedelta(seconds=sekunden)).isoformat()

    wurzel = ET.Element("TestRun", xmlns="http://microsoft.com/schemas/VisualStudio/TeamTest/2010")
    ET.SubElement(wurzel, "Times", start=zeit(0), finish=zeit(max(e for _, _, e in intervalle)))
    definitionen = ET.SubElement(wurzel, "TestDefinitions")
    ergebnisse = ET.SubElement(wurzel, "Results")
    for nummer, (klasse, start, ende) in enumerate(intervalle):
        kennung = str(nummer)
        definition = ET.SubElement(definitionen, "UnitTest", id=kennung)
        ET.SubElement(definition, "TestMethod", className=klasse,
                      codeBase="KanbanE.AcceptanceTests.dll")
        ET.SubElement(ergebnisse, "UnitTestResult", testId=kennung, testName=kennung,
                      outcome="Passed", startTime=zeit(start), endTime=zeit(ende),
                      duration=str(timedelta(seconds=ende - start)))
    ET.ElementTree(wurzel).write(ordner / "lauf.trx")


class Laufmessung(unittest.TestCase):
    def test_ende_gleich_anfang_ueberlappt_nicht(self):
        with TemporaryDirectory() as ablage:
            ordner = Path(ablage)
            trx(ordner, [("A", 0, 100), ("A", 100, 160), ("B", 10, 90),
                         ("C", 20, 150), ("D", 160, 162)])
            [lauf] = messen.lese_trx(ordner)
            messung = messen.werte_lauf_aus(lauf)
        self.assertEqual((162, 372, 3), (messung.wanduhr, messung.summe, messung.gleichzeitig))
        self.assertEqual({"A": 3, "B": 2, "C": 3, "D": 0}, messung.ueberschneidungen)
        self.assertEqual(("A", "B", "C", "D"), messung.reihenfolge)

    def test_grad_unterscheidet_seriellen_lauf_kleine_auswahl_und_aufruffehler(self):
        faelle = [
            ([], 2, "TRX"),
            ([("A", 0, 10), ("B", 10, 20)], 1, "Gleichzeitigkeit 1 bei Grad 3"),
            ([("A", 0, 10)], 0, "Hinweis"),
            ([("A", 0, 10), ("B", 1, 20)], 0, "Hinweis"),
            ([("A", 0, 10), ("B", 1, 20), ("C", 2, 20)], 0, "Gleichzeitigkeit 3"),
        ]
        for intervalle, ausgang, meldung in faelle:
            with self.subTest(intervalle=intervalle), TemporaryDirectory() as ablage:
                ordner = Path(ablage)
                if intervalle:
                    trx(ordner, intervalle)
                text = StringIO()
                with redirect_stdout(text), redirect_stderr(text):
                    self.assertEqual(ausgang, messen.main(["--trx", ablage, "--grad", "3"]))
                self.assertIn(meldung, text.getvalue())
                if ausgang == 2:
                    self.assertIn(ablage, text.getvalue())

    def test_stationaerlast_und_cpu_strikt_ueber_grenze(self):
        werte = [2, 3, 5, 5.8, 6, 6.2, 5.9, 6.1, 6, 4, 2.5]
        for zuschlag, cpu, erwartet in [(0, 74, False), (.1, 74, True),
                                       (0, 75, False), (0, 76, True)]:
            with self.subTest(zuschlag=zuschlag, cpu=cpu):
                proben = [messen.Lastprobe(i * 10, wert + (zuschlag if 2 <= i <= 8 else 0),
                                           i * cpu, i * 100)
                           for i, wert in enumerate(werte)]
                last = messen.werte_last_aus(proben)
                self.assertAlmostEqual(6 + zuschlag, last.stationaer)
                self.assertAlmostEqual(6.2 + zuschlag, last.maximum)
                self.assertEqual(2, last.grundlast)
                self.assertAlmostEqual(cpu, last.cpu)
                self.assertEqual(erwartet, last.grad_senken)

    def test_zu_kurzer_lauf_hat_keine_grad_empfehlung(self):
        proben = [messen.Lastprobe(i * 5, 2.5 + i, i * 80, i * 100) for i in range(3)]
        last = messen.werte_last_aus(proben)
        self.assertIsNone(last.stationaer)
        self.assertFalse(last.grad_senken)
        self.assertEqual(2.5, last.grundlast)

    def test_leere_lastdatei_ist_nicht_auswertbar_aber_kein_rotes_gate(self):
        with TemporaryDirectory() as ablage:
            ordner = Path(ablage)
            trx(ordner, [("A", 0, 10)])
            datei = ordner / "last.tsv"
            datei.touch()
            text = StringIO()
            with redirect_stdout(text):
                ausgang = messen.main(["--trx", ablage, "--last", str(datei)])
        self.assertEqual(0, ausgang)
        self.assertIn("Last nicht auswertbar", text.getvalue())
