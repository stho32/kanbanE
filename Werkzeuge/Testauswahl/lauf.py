from collections import Counter, defaultdict
from dataclasses import dataclass
from datetime import datetime
import json
import math
from pathlib import Path, PurePosixPath
from tempfile import NamedTemporaryFile
import xml.etree.ElementTree as ET

from .ausgabe import minuten, rueckstellung


TRX_NS = {"t": "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"}


@dataclass(frozen=True)
class Ergebnis:
    klasse: str
    projekt: str
    test: str
    status: str
    sekunden: float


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
        ergebnisse.append(Ergebnis(klasse, projekt, daten["testName"], daten["outcome"], dauer))
    return Lauf(wanduhr, tuple(ergebnisse))


def abgleichen(plan: dict, laeufe: list[Lauf], ist: float, bau: float) -> tuple[int, str]:
    ergebnisse = [ergebnis for lauf in laeufe for ergebnis in lauf.ergebnisse]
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


def lese_laufzeiten(pfad: Path) -> dict:
    daten = json.loads(pfad.read_text(encoding="utf-8"))
    _sekunden(daten["aufschlag"])
    for faktor in daten["faktoren"].values():
        _sekunden(faktor)
        if faktor <= 0:
            raise ValueError("Parallelitätsfaktor muss positiv sein")
    for klasse in daten["klassen"].values():
        _sekunden(klasse["sekunden"])
        if type(klasse["tests"]) is not int or klasse["tests"] < 1:
            raise ValueError("Testzahl muss positiv sein")
    return daten


def _sekunden(wert: float) -> None:
    if type(wert) not in (int, float) or not math.isfinite(wert) or wert < 0:
        raise ValueError(f"Ungültige Sekundenzahl: {wert!r}")


def lernen(pfad: Path, laeufe: list[Lauf], aufschlag: float | None) -> None:
    alt = lese_laufzeiten(pfad) if pfad.exists() else {
        "aufschlag": 180, "faktoren": {}, "klassen": {},
    }
    neu = gelernte_zeiten(alt, laeufe, aufschlag)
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


def gelernte_zeiten(alt: dict, laeufe: list[Lauf], aufschlag: float | None) -> dict:
    klassen, faktoren = alt["klassen"].copy(), alt["faktoren"].copy()
    dauert_klasse, dauert_projekt = defaultdict(list), defaultdict(list)
    wanduhr = Counter()
    for lauf in laeufe:
        projekte = {ergebnis.projekt for ergebnis in lauf.ergebnisse}
        if len(projekte) > 1:
            raise ValueError("Lernen erwartet eine TRX je Testprojekt")
        for projekt in projekte:
            wanduhr[projekt] += lauf.wanduhr
        for ergebnis in lauf.ergebnisse:
            dauert_klasse[ergebnis.klasse, ergebnis.projekt].append(ergebnis.sekunden)
            dauert_projekt[ergebnis.projekt].append(ergebnis.sekunden)
    if not dauert_klasse:
        raise ValueError("Keine Testergebnisse zum Lernen")
    for (klasse, projekt), dau in dauert_klasse.items():
        klassen[klasse] = dict(projekt=projekt, sekunden=round(math.fsum(dau), 7), tests=len(dau))
    for projekt, dau in dauert_projekt.items():
        summe = math.fsum(dau)
        if summe > 0 and wanduhr[projekt] > 0:
            faktoren[projekt] = round(wanduhr[projekt] / summe, 9)
    return dict(aufschlag=alt["aufschlag"] if aufschlag is None else aufschlag,
                faktoren=faktoren, klassen=klassen)


def formatiere_laufzeiten(daten: dict) -> str:
    klassen = ",\n".join(
        f"    {json.dumps(name)}: {json.dumps(wert, sort_keys=True)}"
        for name, wert in sorted(daten["klassen"].items())
    )
    return (f'{{\n  "aufschlag": {json.dumps(daten["aufschlag"])},\n'
            f'  "faktoren": {json.dumps(daten["faktoren"], sort_keys=True)},\n'
            f'  "klassen": {{\n{klassen}\n  }}\n}}\n')
