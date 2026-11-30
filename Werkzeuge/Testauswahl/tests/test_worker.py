from datetime import datetime, timezone
import json
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest

from Werkzeuge.Testauswahl import testauswahl
from Werkzeuge.Testauswahl.lauf import Ergebnis, Lauf, abgleichen, lernen, lese_laufzeiten
from Werkzeuge.Testauswahl.planung import kappen


PROJEKT = "KanbanE.AcceptanceTests"
KONTENTION = {PROJEKT: {"1": 1.0, "3": 1.12}}


def klasse(name, sekunden, rang=0):
    return dict(name=name, sekunden=sekunden, rang=rang, projekt=PROJEKT,
                ebene="akzeptanz", grund="Beispiel", tests=1, geschaetzt=False)


class WorkerVertrag(unittest.TestCase):
    def test_soll_nach_grad_mit_geschaetztem_ersatzwert(self):
        kandidaten = [klasse(str(dauer), dauer) for dauer in (600, 500, 400, 300)]
        for worker, soll, geschaetzt in [(3, 784, False), (1, 1800, False),
                                        (2, 900, True), (4, 672, True)]:
            with self.subTest(worker=worker):
                plan = kappen(kandidaten, KONTENTION, 2000, 0, worker=worker)
                self.assertAlmostEqual(soll, plan["soll_projekt"][PROJEKT])
                self.assertEqual(geschaetzt, PROJEKT in plan["geschaetzte_kontention"])

    def test_kappung_berechnet_den_neuen_makespan_nach_jeder_aufnahme(self):
        kandidaten = [klasse(str(dauer), dauer, rang) for dauer, rang in
                      [(600, 0), (500, 0), (300, 2), (400, 2), (1500, 2)]]
        for worker, soll, zurueck in [(3, 964, [1500]), (1, 1580, [400, 1500])]:
            with self.subTest(worker=worker):
                plan = kappen(kandidaten, KONTENTION, 1800, 180, worker=worker)
                self.assertEqual(10, plan["ausgang"])
                self.assertAlmostEqual(soll, plan["soll"])
                self.assertEqual(zurueck, [k["sekunden"] for k in plan["zurueckgestellt"]])

    def test_worker_vorgabe_zwei_und_null_ist_aufruffehler(self):
        for argumente in [("waehle", "--basis", "HEAD", "--ausgabe", "."),
                           ("lernen", "--trx", ".")]:
            with self.subTest(befehl=argumente[0]):
                self.assertEqual(2, testauswahl._parser().parse_args(argumente).worker)
                with self.assertRaises(SystemExit) as fehler:
                    testauswahl._parser().parse_args([*argumente, "--worker", "0"])
                self.assertEqual(2, fehler.exception.code)

    def test_lernen_rechnet_gegen_die_gespeicherten_dauern_des_laufs_und_ist_idempotent(self):
        basis = dict(zip("ABCD", (600, 500, 400, 300)))
        klassen = {name: {"projekt": PROJEKT, "sekunden": sekunden, "tests": 1}
                   for name, sekunden in basis.items()}
        zeit = datetime(2026, 1, 1, tzinfo=timezone.utc)
        gelaufen = dict(zip("ABCD", (660, 550, 440, 330)))
        trx = [Lauf(784, tuple(Ergebnis(name, PROJEKT, name, "Passed", dauer, zeit, zeit)
                               for name, dauer in gelaufen.items()))]
        with TemporaryDirectory() as ablage:
            datei = Path(ablage) / "laufzeiten.json"
            datei.write_text(json.dumps(dict(aufschlag=180, faktoren={PROJEKT: 1.03},
                                             klassen=klassen)))
            lernen(datei, trx, None, worker=3)
            vorher = datei.read_bytes()
            gelernt = json.loads(vorher)
            self.assertEqual(1.03, gelernt["kontention"][PROJEKT]["1"])
            self.assertAlmostEqual(784 / 770, gelernt["kontention"][PROJEKT]["3"])
            self.assertEqual(gelaufen, {name: daten["sekunden"]
                                        for name, daten in gelernt["klassen"].items()})
            lernen(datei, trx, None, worker=3)
            self.assertEqual(vorher, datei.read_bytes())

    def test_nach_lernen_trifft_die_schaetzung_die_gemessene_wanduhr(self):
        zeit = datetime(2026, 1, 1, tzinfo=timezone.utc)
        for gespeichert in ({}, {name: {"projekt": PROJEKT, "sekunden": 100, "tests": 1} for name in "ABCD"}):
            with self.subTest(vorher=len(gespeichert)), TemporaryDirectory() as ablage:
                gelaufen = dict(zip("ABCD", (660, 550, 440, 330)))
                trx = [Lauf(784, tuple(Ergebnis(name, PROJEKT, name, "Passed", dauer, zeit, zeit)
                                       for name, dauer in gelaufen.items()))]
                datei = Path(ablage) / "laufzeiten.json"
                datei.write_text(json.dumps(dict(aufschlag=180, kontention={}, klassen=gespeichert)))

                lernen(datei, trx, None, worker=3)

                daten = lese_laufzeiten(datei)
                kandidaten = [klasse(name, wert["sekunden"]) for name, wert in daten["klassen"].items()]
                plan = kappen(kandidaten, daten["kontention"], 2000, 0, worker=3)
                self.assertAlmostEqual(784, plan["soll_projekt"][PROJEKT], delta=0.001)

    def test_abgleich_meldet_abweichung_ueber_20_prozent_nur_bei_gleicher_auswahl(self):
        plan = kappen([klasse("A", 100)], {PROJEKT: {"3": 1}}, 1000, 0, worker=3)
        ergebnis = Ergebnis("A", PROJEKT, "A", "Passed", 100)
        zusatz = Ergebnis("B", PROJEKT, "B", "Passed", 1)
        for dauer, ergebnisse, hat_hinweis in [
            (125, (ergebnis,), False),
            (126, (ergebnis,), True),
            (126, (ergebnis, zusatz), False),
        ]:
            with self.subTest(dauer=dauer, ergebnisse=ergebnisse):
                code, bericht = abgleichen(plan, [Lauf(dauer, ergebnisse)], dauer, 0)
                self.assertEqual(0, code)
                self.assertEqual(hat_hinweis, "Schätzabweichung" in bericht)
