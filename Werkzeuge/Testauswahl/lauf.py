from collections import defaultdict
from dataclasses import dataclass
from datetime import datetime
from hashlib import sha256
import json
import math
from pathlib import Path, PurePosixPath
from tempfile import NamedTemporaryFile
import xml.etree.ElementTree as ET

from .ausgabe import minuten, rueckstellung
from .lpt import kontention_aus, makespan, projektworker


TRX_NS = {"t": "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"}


@dataclass(frozen=True)
class Ergebnis:
    klasse: str
    projekt: str
    test: str
    status: str
    sekunden: float
    start: datetime | None = None
    ende: datetime | None = None
    ausserhalb_des_gates: bool = False


@dataclass(frozen=True)
class Lauf:
    wanduhr: float
    ergebnisse: tuple[Ergebnis, ...]


def lese_trx(ordner: Path) -> list[Lauf]:
    if not ordner.is_dir():
        raise ValueError(f"TRX-Ordner fehlt: {ordner}")
    dateien = sorted(ordner.glob("*.trx"))
    laeufe = []
    for datei in dateien:
        try:
            laeufe.append(_lese_trx_datei(datei))
        except (ET.ParseError, KeyError, ValueError) as fehler:
            raise ValueError(f"Ungültige TRX-Datei {datei.name}: {fehler}") from fehler
    return laeufe


def _lese_trx_datei(datei: Path) -> Lauf:
    wurzel = ET.parse(datei).getroot()
    zeiten = wurzel.find("t:Times", TRX_NS)
    if zeiten is None:
        raise ValueError("Times fehlt")
    wanduhr = (datetime.fromisoformat(zeiten.attrib["finish"])
               - datetime.fromisoformat(zeiten.attrib["start"])).total_seconds()
    if wanduhr < 0:
        raise ValueError("Laufende liegt vor Laufstart")
    definitionen = {}
    for definition in wurzel.findall("t:TestDefinitions/t:UnitTest", TRX_NS):
        methode = definition.find("t:TestMethod", TRX_NS)
        if methode is not None:
            assembly = PurePosixPath(methode.attrib["codeBase"].replace("\\", "/")).stem
            definitionen[definition.attrib["id"]] = methode.attrib["className"], assembly

    ergebnisse = []
    for element in wurzel.findall("t:Results//t:UnitTestResult", TRX_NS):
        daten = element.attrib
        klasse, projekt = definitionen[daten["testId"]]
        stunden, minuten_, sekunden = daten.get("duration", "0:0:0").split(":")
        dauer = 3600 * int(stunden) + 60 * int(minuten_) + float(sekunden)
        if not math.isfinite(dauer) or dauer < 0:
            raise ValueError("ungültige Testdauer")
        start = datetime.fromisoformat(daten["startTime"]) if "startTime" in daten else None
        ende = datetime.fromisoformat(daten["endTime"]) if "endTime" in daten else None
        test, status = daten["testName"], daten["outcome"]
        grund = element.findtext("t:Output/t:ErrorInfo/t:Message", default="", namespaces=TRX_NS)
        ergebnisse.append(Ergebnis(klasse, projekt, test, status, dauer, start, ende,
                                  _ist_explizite_zeitprobe(klasse, test, status, grund)))
    return Lauf(wanduhr, tuple(ergebnisse))


def _ist_explizite_zeitprobe(klasse, test, status, grund):
    # R00005 führt genau diesen Test als manuelle Rauchprobe, nicht als Teil des Gates.
    return (status == "NotExecuted"
            and klasse == "KanbanE.AcceptanceTests.Testfaelle.Benutzer.AnmeldenUndAbmeldenTests"
            and test == ("Wenn_unbekannter_name_und_falsches_passwort_abwechselnd_"
                         "gemessen_werden_dann_brauchen_beide_vergleichbar_lange")
            and grund.startswith("Zeit-Rauchprobe, kein Gate (R00005)"))


def abgleichen(plan: dict, laeufe: list[Lauf], ist: float, bau: float) -> tuple[int, str]:
    alle = [ergebnis for lauf in laeufe for ergebnis in lauf.ergebnisse]
    ergebnisse = [ergebnis for ergebnis in alle if not ergebnis.ausserhalb_des_gates]
    pro_klasse = defaultdict(list)
    fehler = []
    for ergebnis in ergebnisse:
        pro_klasse[ergebnis.klasse].append(ergebnis.sekunden)
        if ergebnis.status != "Passed":
            fehler.append(f"{ergebnis.status}: {ergebnis.klasse} · {ergebnis.test}")

    veraltet = ist > plan["soll"] * 1.5
    for klasse in plan["gewaehlt"]:
        name = klasse["name"]
        if name not in pro_klasse:
            fehler.append(f"Klasse ohne Ergebnis: {name}")
            veraltet = True
            continue
        soll = klasse["sekunden"]
        ist_klasse = math.fsum(pro_klasse[name])
        veraltet |= klasse["geschaetzt"] or abs(ist_klasse - soll) > soll * 0.5

    zeilen = sorted(fehler)
    abweichungen = _schaetzabweichungen(plan, laeufe)
    zeilen.extend(abweichungen)
    veraltet |= bool(abweichungen)
    ausserhalb = len(alle) - len(ergebnisse)
    if ausserhalb:
        zeilen.append(f"Hinweis: {ausserhalb} ausdrücklich nicht im Gate (Zeit-Rauchprobe R00005)")
    if ist > 1800:
        zeilen.append("Hinweis: Ist über 30 min")
    if veraltet:
        zeilen.append("Hinweis: Laufzeitdaten veraltet")
    zeilen.append(
        f"Gate: {len(plan['gewaehlt'])} Klassen / {len(ergebnisse)} Tests · "
        f"Soll {minuten(plan['soll'])} min · Ist {minuten(ist)} min "
        f"(Bau {minuten(bau)} min) · {rueckstellung(plan)}, Liste: auswahl.md"
    )
    return int(bool(fehler)), "\n".join(zeilen)


def _schaetzabweichungen(plan: dict, laeufe: list[Lauf]) -> list[str]:
    gewaehlt = defaultdict(set)
    for klasse in plan["gewaehlt"]:
        gewaehlt[klasse["projekt"]].add(klasse["name"])
    je_projekt = defaultdict(list)
    for lauf in laeufe:
        ergebnisse = [test for test in lauf.ergebnisse if not test.ausserhalb_des_gates]
        projekte = {test.projekt for test in ergebnisse}
        if len(projekte) == 1:
            je_projekt[projekte.pop()].append((lauf.wanduhr, {test.klasse for test in ergebnisse}))
    hinweise = []
    for projekt, soll in sorted(plan.get("soll_projekt", {}).items()):
        projektlaeufe = je_projekt[projekt]
        if len(projektlaeufe) != 1:
            continue
        (ist, gelaufen), = projektlaeufe
        if gelaufen == gewaehlt[projekt] and ist > 0 and abs(soll - ist) > .2 * ist:
            hinweise.append(f"Hinweis: Schätzabweichung {projekt}: {abs(soll - ist) / ist:.1%} "
                            f"(Soll {soll:.1f} s, Ist {ist:.1f} s)")
    return hinweise


def lese_laufzeiten(pfad: Path) -> dict:
    daten = json.loads(pfad.read_text(encoding="utf-8"))
    _sekunden(daten["aufschlag"])
    daten["kontention"] = kontention_aus(daten)
    daten.pop("faktoren", None)
    for werte in daten["kontention"].values():
        for worker, faktor in werte.items():
            _sekunden(faktor)
            if faktor <= 0 or not worker.isdecimal() or int(worker) < 1:
                raise ValueError("Kontention und Worker-Zahl müssen positiv sein")
    for klasse in daten["klassen"].values():
        _sekunden(klasse["sekunden"])
        if type(klasse["tests"]) is not int or klasse["tests"] < 1:
            raise ValueError("Testzahl muss positiv sein")
    return daten


def _sekunden(wert: float) -> None:
    if type(wert) not in (int, float) or not math.isfinite(wert) or wert < 0:
        raise ValueError(f"Ungültige Sekundenzahl: {wert!r}")


def lernen(pfad: Path, laeufe: list[Lauf], aufschlag: float | None, *, worker: int = 1) -> None:
    alt = lese_laufzeiten(pfad) if pfad.exists() else {
        "aufschlag": 180, "kontention": {}, "klassen": {},
    }
    neu = gelernte_zeiten(alt, laeufe, aufschlag, worker=worker)
    inhalt = formatiere_laufzeiten(neu)
    with NamedTemporaryFile(mode="w", dir=pfad.parent, encoding="utf-8",
                            newline="\n", delete=False) as datei:
        temporaer = Path(datei.name)
        try:
            datei.write(inhalt)
            datei.close()
            temporaer.replace(pfad)
        finally:
            temporaer.unlink(missing_ok=True)


def gelernte_zeiten(alt: dict, laeufe: list[Lauf], aufschlag: float | None,
                   *, worker: int) -> dict:
    klassen = alt["klassen"].copy()
    kontention = {projekt: werte.copy() for projekt, werte in kontention_aus(alt).items()}
    letzter_lauf = alt.get("letzter_lauf", {}).copy()
    je_projekt = defaultdict(list)
    for lauf in laeufe:
        projekte = {ergebnis.projekt for ergebnis in lauf.ergebnisse if not ergebnis.ausserhalb_des_gates}
        if len(projekte) > 1:
            raise ValueError("Lernen erwartet eine TRX je Testprojekt")
        for projekt in projekte:
            je_projekt[projekt].append(lauf)
    if not je_projekt:
        raise ValueError("Keine Testergebnisse zum Lernen")
    for projekt, projektlaeufe in je_projekt.items():
        grad = projektworker(projekt, worker)
        kennung = sha256(repr(projektlaeufe).encode()).hexdigest()
        if letzter_lauf.get(projekt) == {"worker": grad, "kennung": kennung}:
            continue
        faktor, neue_klassen = _lerne_projekt(klassen, projekt, projektlaeufe, grad)
        if faktor is not None:
            kontention.setdefault(projekt, {})[str(grad)] = faktor
        klassen.update(neue_klassen)
        letzter_lauf[projekt] = {"worker": grad, "kennung": kennung}
    return dict(aufschlag=alt["aufschlag"] if aufschlag is None else aufschlag,
                kontention=kontention, letzter_lauf=letzter_lauf, klassen=klassen)


def _lerne_projekt(klassen, projekt, laeufe, grad):
    gemessen = defaultdict(list)
    soll_je_lauf = []
    for lauf in laeufe:
        im_lauf = defaultdict(list)
        for test in lauf.ergebnisse:
            if test.ausserhalb_des_gates:
                continue
            gemessen[test.klasse].append(test.sekunden)
            im_lauf[test.klasse].append(test.sekunden)
        basis = [klassen[name]["sekunden"] if grad > 1 and name in klassen else math.fsum(dauern)
                 for name, dauern in im_lauf.items()]
        soll_je_lauf.append(makespan(basis, grad))
    soll = math.fsum(soll_je_lauf)
    ist = math.fsum(lauf.wanduhr for lauf in laeufe)
    faktor = round(ist / soll, 9) if soll > 0 and ist > 0 else None
    neu = {name: dict(projekt=projekt, sekunden=round(math.fsum(dauern), 7), tests=len(dauern))
           for name, dauern in gemessen.items()}
    return faktor, neu


def formatiere_laufzeiten(daten: dict) -> str:
    klassen = ",\n".join(
        f"    {json.dumps(name)}: {json.dumps(wert, sort_keys=True)}"
        for name, wert in sorted(daten["klassen"].items())
    )
    return (f'{{\n  "aufschlag": {json.dumps(daten["aufschlag"])},\n'
            f'  "kontention": {json.dumps(daten["kontention"], sort_keys=True)},\n'
            f'  "letzter_lauf": {json.dumps(daten["letzter_lauf"], sort_keys=True)},\n'
            f'  "klassen": {{\n{klassen}\n  }}\n}}\n')
