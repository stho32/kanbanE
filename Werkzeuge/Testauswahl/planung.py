from collections import defaultdict
from collections.abc import Iterable
import math

from .klassen import Testklasse
from .lpt import kontention_aus, projektworker, schaetze
from .zuordnung import Wirkung, klassenmuster, leitklassen, pfadwaechter, wirkung


def auswahl(pfade: Iterable[str], klassen: list[Testklasse], regeln: dict, zeiten: dict,
            *, budget: int | None = None, ohne_kappung: bool = False, worker: int = 1) -> dict:
    kandidaten, zusatz, warnungen = _kandidaten(sorted(set(pfade)), klassen, regeln)
    messungen = [_mit_dauer(klasse, rang, grund, zeiten)
                 for klasse, rang, grund in kandidaten.values()]
    plan = kappen(messungen, kontention_aus(zeiten),
                  regeln["budget"] if budget is None else budget,
                  zeiten["aufschlag"], ohne_kappung=ohne_kappung, worker=worker)
    return plan | {"zusatz": zusatz, "warnungen": warnungen}


def _kandidaten(pfade: list[str], klassen: list[Testklasse],
                regeln: dict) -> tuple[dict, list[str], list[str]]:
    kandidaten, zusatz, warnungen = {}, [], []
    leit = leitklassen(klassen, regeln)
    nach_datei = defaultdict(list)

    def anbieten(klasse: Testklasse, rang: int, grund: str) -> None:
        bisher = kandidaten.get(klasse.name)
        if bisher is None or rang < bisher[1]:
            kandidaten[klasse.name] = klasse, rang, grund

    for klasse in klassen:
        nach_datei[klasse.datei].append(klasse)
        if klasse.ebene == "unit":
            anbieten(klasse, 0, "Kern: Einheitstest")
        elif klasse.ebene == "akzeptanz" and any(
            klassenmuster(klasse, muster) for muster in regeln["kern"]["akzeptanz"]
        ):
            anbieten(klasse, 0, "Kern: Rauchtest")

    for pfad in pfade:
        folge = wirkung(pfad, regeln)
        zusatz.extend(befehl for befehl in folge.zusatz if befehl not in zusatz)
        if folge.warnung:
            warnungen.append(folge.warnung)
        flaechen = set()
        for klasse in nach_datei[pfad]:
            anbieten(klasse, 0, f"Testdatei im Diff: {pfad}")
            flaechen.add(klasse.flaeche)
        gezogen = regeln["themen"].get(folge.thema, {}).get("zieht", [])
        waechter = pfadwaechter(pfad, regeln)
        for klasse in klassen:
            if any(klassenmuster(klasse, muster) for muster in waechter):
                anbieten(klasse, 0, f"Pfadwächter: {pfad}")
            treffer = _rang(klasse, folge, flaechen or {folge.flaeche}, gezogen, leit)
            if treffer is not None:
                rang, grund = treffer
                anbieten(klasse, rang, f"{grund}: {pfad}")
    return kandidaten, zusatz, warnungen


def _rang(klasse: Testklasse, folge: Wirkung, flaechen: set[str],
          gezogen: list[str], leit: set[str]) -> tuple[int, str] | None:
    ist_leit = klasse.name in leit
    if any(klassenmuster(klasse, muster) for muster in folge.direkt):
        return 1, "direkt"
    if folge.art in ("breit", "stichprobe"):
        if folge.art == "breit" and klasse.ebene == "integration" and "integration" in folge.ebenen:
            return 1, "breit: Integration"
        if ist_leit and klasse.ebene in folge.ebenen:
            return 5, "Stichprobe: Leitklasse"
    if folge.art != "thema":
        return None
    if klasse.thema in gezogen and (klasse.ebene == "integration" or ist_leit):
        return 4, f"gezogen {klasse.thema}"
    if klasse.thema != folge.thema:
        return None
    if klasse.ebene == "integration":
        return 1, f"Thema {folge.thema}: Integration"
    if klasse.ebene == "akzeptanz":
        if ist_leit or klasse.flaeche in flaechen:
            return 2, f"Thema {folge.thema}: Fläche oder Leitklasse"
        return 3, f"Thema {folge.thema}: andere Fläche"
    return None


def _mit_dauer(klasse: Testklasse, rang: int, grund: str, zeiten: dict) -> dict:
    messung = zeiten["klassen"].get(klasse.name)
    geschaetzt = messung is None
    if geschaetzt:
        messreihen = sorted(wert["sekunden"] for wert in zeiten["klassen"].values()
                           if wert["projekt"] == klasse.projekt)
        if not messreihen:
            raise ValueError(f"Keine Laufzeitdaten für Projekt {klasse.projekt}")
        messung = {"sekunden": messreihen[math.ceil(0.9 * len(messreihen)) - 1],
                   "tests": None}
    return dict(name=klasse.name, projekt=klasse.projekt, ebene=klasse.ebene,
                rang=rang, grund=grund, sekunden=messung["sekunden"],
                tests=messung["tests"], geschaetzt=geschaetzt)


def kappen(kandidaten: Iterable[dict], kontention: dict, budget: int, aufschlag: float,
           *, ohne_kappung: bool = False, worker: int = 1) -> dict:
    gewaehlt, zurueckgestellt = [], []
    klassendauern = defaultdict(list)
    soll_projekt = {}
    geschaetzte_kontention = set()
    muss_ueber_budget = False
    for kandidat in sorted(kandidaten, key=lambda k: (
        k["projekt"], k["rang"], k["sekunden"], k["name"],
    )):
        projekt = kandidat["projekt"]
        neu = [*klassendauern[projekt], kandidat["sekunden"]]
        werte = kontention.get(projekt, {})
        if isinstance(werte, (int, float)):
            werte = {"1": werte}
        soll, geschaetzt = schaetze(neu, werte, projektworker(projekt, worker))
        passt = soll + aufschlag <= budget
        muss = kandidat["rang"] == 0
        muss_ueber_budget |= muss and not passt
        if muss or passt or ohne_kappung:
            gewaehlt.append(kandidat)
            klassendauern[projekt] = neu
            soll_projekt[projekt] = soll
            if geschaetzt:
                geschaetzte_kontention.add(projekt)
        else:
            zurueckgestellt.append(kandidat | {"auslassgrund": "budget"})

    ausgang = 11 if muss_ueber_budget or aufschlag > budget else (10 if zurueckgestellt else 0)
    soll = max(soll_projekt.values(), default=0) + aufschlag
    return dict(gewaehlt=gewaehlt, zurueckgestellt=zurueckgestellt, ausgang=ausgang,
                soll=soll, soll_projekt=soll_projekt, budget=budget, aufschlag=aufschlag,
                worker=worker, geschaetzte_kontention=sorted(geschaetzte_kontention),
                zusatz=[], warnungen=[])
