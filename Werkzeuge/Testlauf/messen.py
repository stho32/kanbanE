import argparse
from dataclasses import dataclass
import math
from pathlib import Path
from statistics import median
import sys

if not __package__:
    sys.dont_write_bytecode = True
    sys.path.insert(0, str(Path(__file__).resolve().parents[2]))

from Werkzeuge.Testauswahl.lauf import Lauf, lese_trx
from Werkzeuge.Testauswahl.lpt import makespan, projektworker


@dataclass(frozen=True)
class Laufmessung:
    projekt: str
    wanduhr: float
    summe: float
    gleichzeitig: int
    ueberschneidungen: dict[str, int]
    reihenfolge: tuple[str, ...]
    anzahl: int
    ausserhalb_des_gates: int
    fehler: tuple[str, ...]
    klassendauern: dict[str, float]


def werte_lauf_aus(lauf: Lauf) -> Laufmessung:
    ergebnisse = [test for test in lauf.ergebnisse if not test.ausserhalb_des_gates]
    projekte = {test.projekt for test in ergebnisse}
    if len(projekte) != 1:
        raise ValueError("Es wird eine TRX je Testprojekt mit Ergebnissen erwartet")
    if any(test.start is None or test.ende is None or test.ende < test.start
           for test in ergebnisse):
        raise ValueError("Ungültiges oder fehlendes Testintervall")
    tests = sorted(ergebnisse, key=lambda test: test.start)
    reihenfolge = tuple(dict.fromkeys(test.klasse for test in tests))
    ueberschneidungen = dict.fromkeys(reihenfolge, 0)
    klassendauern = dict.fromkeys(reihenfolge, 0.0)
    gleichzeitig = 1
    aktiv = []
    for test in tests:
        klassendauern[test.klasse] += test.sekunden
        if test.ende == test.start:
            continue
        aktiv = [anderer for anderer in aktiv if anderer.ende > test.start]
        for anderer in aktiv:
            if anderer.klasse != test.klasse:
                ueberschneidungen[anderer.klasse] += 1
                ueberschneidungen[test.klasse] += 1
        aktiv.append(test)
        gleichzeitig = max(gleichzeitig, len(aktiv))
    fehler = tuple(f"{test.status}: {test.klasse} · {test.test}"
                   for test in tests if test.status != "Passed")
    return Laufmessung(projekte.pop(), lauf.wanduhr, math.fsum(klassendauern.values()),
                       gleichzeitig, ueberschneidungen, reihenfolge, len(tests),
                       len(lauf.ergebnisse) - len(tests), fehler, klassendauern)


@dataclass(frozen=True)
class Lastprobe:
    zeit: float
    last: float
    cpu_aktiv: float
    cpu_gesamt: float


@dataclass(frozen=True)
class Lastmessung:
    grundlast: float | None = None
    maximum: float | None = None
    perzentil95: float | None = None
    stationaer: float | None = None
    cpu: float | None = None

    @property
    def grad_senken(self) -> bool:
        return ((self.stationaer is not None and self.stationaer > 6)
                or (self.cpu is not None and self.cpu > 75))


def werte_last_aus(proben: list[Lastprobe]) -> Lastmessung:
    if not proben:
        return Lastmessung()
    lasten = sorted(probe.last for probe in proben)
    zeitspanne = proben[-1].zeit - proben[0].zeit
    fenster = [probe for probe in proben
               if zeitspanne * .2 <= probe.zeit - proben[0].zeit <= zeitspanne * .8]
    grundwerte = (proben[0].last, lasten[-1], lasten[math.ceil(len(lasten) * .95) - 1])
    if len(fenster) < 3:
        return Lastmessung(*grundwerte)
    anfang, ende = fenster[0], fenster[-1]
    gesamt = ende.cpu_gesamt - anfang.cpu_gesamt
    if gesamt <= 0:
        return Lastmessung(*grundwerte)
    cpu = 100 * (ende.cpu_aktiv - anfang.cpu_aktiv) / gesamt
    return Lastmessung(*grundwerte, median(probe.last for probe in fenster), cpu)


def _lese_last(datei: Path) -> Lastmessung:
    try:
        proben = [Lastprobe(*map(float, zeile.split()))
                  for zeile in datei.read_text(encoding="utf-8").splitlines() if zeile.strip()]
        pruefe_lastproben(proben)
        return werte_last_aus(proben)
    except (TypeError, ValueError) as fehler:
        raise ValueError(f"{datei}: {fehler}") from fehler


def pruefe_lastproben(proben: list[Lastprobe]) -> None:
    for probe in proben:
        werte = (probe.zeit, probe.last, probe.cpu_aktiv, probe.cpu_gesamt)
        if any(not math.isfinite(wert) or wert < 0 for wert in werte):
            raise ValueError("Ungültige Lastprobe")
        if probe.cpu_aktiv > probe.cpu_gesamt:
            raise ValueError("Aktive CPU-Zähler über dem Gesamtzähler")
    for vorher, nachher in zip(proben, proben[1:]):
        if (vorher.zeit >= nachher.zeit or vorher.cpu_aktiv > nachher.cpu_aktiv
                or vorher.cpu_gesamt >= nachher.cpu_gesamt):
            raise ValueError("Zeit oder CPU-Zähler laufen rückwärts oder stehen still")


def _berichte_last(last: Lastmessung) -> None:
    if last.grundlast is None:
        print("Last nicht auswertbar")
        return
    print(f"Last: Grundlast {last.grundlast:g}, Maximum {last.maximum:g}, "
          f"95. Perzentil {last.perzentil95:g}")
    if last.grundlast > 2:
        print("Hinweis: Grundlast über 2,0")
    if last.stationaer is None:
        print("Last nicht auswertbar")
        return
    print(f"Stationärwert {last.stationaer:g}, CPU-Mittel {last.cpu:.1f} %")
    if last.grad_senken:
        stationaer = f"{last.stationaer:g}".replace(".", ",")
        grund = (f"Stationärwert {stationaer} > 6,0" if last.stationaer > 6
                 else f"CPU-Mittel {last.cpu:g} % > 75 %")
        print(f"Grad-Empfehlung: 2 ({grund})")


def _messungen(ordner: Path) -> list[Laufmessung]:
    laeufe = lese_trx(ordner)
    if not laeufe:
        raise ValueError(f"Keine TRX-Dateien in {ordner}")
    return [werte_lauf_aus(lauf) for lauf in laeufe]


def _berichte_lauf(messung: Laufmessung, vorher: Laufmessung | None, grad: int | None) -> bool:
    print(f"{messung.projekt}: Wanduhr {messung.wanduhr:.1f} s, Σ {messung.summe:.1f} s, "
          f"Gleichzeitigkeit {messung.gleichzeitig}, {messung.anzahl} Ergebnisse, "
          f"{len(messung.fehler)} nicht bestanden")
    if messung.ausserhalb_des_gates:
        print(f"  {messung.ausserhalb_des_gates} ausdrücklich nicht im Gate (Zeit-Rauchprobe R00005)")
    if vorher:
        print(f"  Vorher: Wanduhr {vorher.wanduhr:.1f} s, "
              f"Differenz {messung.wanduhr - vorher.wanduhr:+.1f} s")
    if grad:
        ideal = makespan(messung.klassendauern.values(), projektworker(messung.projekt, grad))
        print(f"  LPT aus gemessenen Klassendauern: {ideal:.1f} s")
    for klasse in messung.reihenfolge:
        print(f"  {klasse}: {messung.klassendauern[klasse]:.2f} s, "
              f"{messung.ueberschneidungen[klasse]} fremde Überschneidungen")
    for fehler in messung.fehler:
        print(f"  {fehler}")
    if not grad or grad <= messung.gleichzeitig or messung.projekt == "KanbanE.BL.Tests":
        return False
    seriell = len(messung.reihenfolge) >= 2 and messung.gleichzeitig == 1
    art = "Fehler" if seriell else "Hinweis"
    print(f"  {art}: Gleichzeitigkeit {messung.gleichzeitig} bei Grad {grad}")
    return seriell


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Testlauf und Rechnerlast messen")
    parser.add_argument("--trx", type=Path, required=True)
    parser.add_argument("--vorher", type=Path)
    parser.add_argument("--last", type=Path)
    parser.add_argument("--grad", type=int)
    args = parser.parse_args(argv)
    if args.grad is not None and args.grad < 1:
        parser.error("--grad muss positiv sein")
    try:
        aktuell = _messungen(args.trx)
        vorher = {lauf.projekt: lauf for lauf in _messungen(args.vorher)} if args.vorher else {}
        last = _lese_last(args.last) if args.last else None
    except (OSError, ValueError, TypeError) as fehler:
        print(f"Laufmessung: {fehler}", file=sys.stderr)
        return 2
    seriell = False
    for lauf in aktuell:
        seriell |= _berichte_lauf(lauf, vorher.get(lauf.projekt), args.grad)
    if last is not None:
        _berichte_last(last)
    return int(seriell)


if __name__ == "__main__":
    raise SystemExit(main())
