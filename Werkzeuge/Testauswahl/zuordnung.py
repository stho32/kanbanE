from dataclasses import dataclass
from fnmatch import fnmatchcase
from pathlib import Path
import re
import tomllib

from .klassen import (PROJEKTE, Testklasse, quelle_dateien, thema_von_testpfad,
                      unerfasste_testdateien)
from .lpt import kontention_aus


@dataclass(frozen=True)
class Wirkung:
    art: str
    thema: str | None = None
    flaeche: str = "api"
    direkt: tuple[str, ...] = ()
    ebenen: tuple[str, ...] = ("integration", "akzeptanz")
    zusatz: tuple[str, ...] = ()
    warnung: str | None = None


def lese_regeln(pfad: Path) -> dict:
    text = pfad.read_text(encoding="utf-8")
    regeln = tomllib.loads(text)
    _validiere_regeln(regeln, text.splitlines())
    return regeln


def _validiere_regeln(daten: dict, zeilen: list[str]) -> None:
    def fehler(nummer: int, grund: str) -> None:
        raise ValueError(f"zuordnung.toml, Zeile {nummer}: {grund}")

    def schluessel(tabelle: dict, erlaubt: set[str], ab: int = 0) -> None:
        for key in sorted(tabelle.keys() - erlaubt):
            nummer = next((i + 1 for i in range(ab, len(zeilen))
                           if re.match(rf'\s*["\']?{re.escape(key)}["\']?\s*=', zeilen[i])),
                          ab + 1)
            fehler(nummer, f"unbekannter Schlüssel {key!r}")

    def textliste(tabelle: dict, key: str, nummer: int) -> None:
        wert = tabelle.get(key, [])
        if not isinstance(wert, list) or any(not isinstance(x, str) or not x for x in wert):
            fehler(nummer, f"{key!r} erwartet eine Liste nichtleerer Texte")

    schluessel(daten, {"budget", "alias", "hilfsordner", "kern", "waechter", "themen", "regeln"})
    if type(daten.get("budget")) is not int or daten["budget"] <= 0:
        fehler(1, "budget muss eine positive ganze Sekundenzahl sein")
    for name in ("alias", "hilfsordner", "kern", "themen"):
        if not isinstance(daten.get(name), dict):
            fehler(1, f"Tabelle {name!r} fehlt oder ist keine Tabelle")
    themen = daten["themen"]
    schluessel(daten["kern"], {"akzeptanz"})
    textliste(daten["kern"], "akzeptanz", 1)
    if not daten["kern"].get("akzeptanz"):
        fehler(1, "Kern ohne Rauchtest")
    waechter = daten.get("waechter", {})
    if not isinstance(waechter, dict):
        fehler(1, "waechter muss eine Tabelle sein")
    for klasse in waechter:
        textliste(waechter, klasse, 1)
        if not waechter[klasse]:
            fehler(1, f"Wächter ohne Pfadmuster: {klasse}")
    for ort in daten["hilfsordner"]:
        textliste(daten["hilfsordner"], ort, 1)
    for alias, thema in daten["alias"].items():
        if not isinstance(thema, str) or thema not in themen:
            fehler(1, f"Alias {alias!r} verweist nicht auf ein bekanntes Thema")
    for thema, eintrag in themen.items():
        if not isinstance(eintrag, dict):
            fehler(1, f"Thema {thema!r} muss eine Tabelle sein")
        schluessel(eintrag, {"leit", "zieht"})
        textliste(eintrag, "leit", 1)
        textliste(eintrag, "zieht", 1)
        if set(eintrag.get("zieht", [])) - themen.keys():
            fehler(1, f"Thema {thema!r} zieht ein unbekanntes Thema")

    regeln = daten.get("regeln")
    if not isinstance(regeln, list) or not all(isinstance(r, dict) for r in regeln):
        fehler(1, "regeln muss eine Liste von Tabellen sein")
    anfaenge = [i for i, z in enumerate(zeilen) if re.match(r"\s*\[\[regeln\]\]", z)]
    for nummer, regel in enumerate(regeln):
        ab = anfaenge[nummer] if nummer < len(anfaenge) else 0
        schluessel(regel, {"muster", "wirkung", "thema", "flaeche", "direkt",
                           "ebenen", "zusatz"}, ab)
        art = regel.get("wirkung")
        if art not in ("kern", "thema", "stichprobe", "breit"):
            fehler(ab + 1, f"unbekannte wirkung {art!r}")
        if not isinstance(regel.get("muster"), str) or not regel["muster"]:
            fehler(ab + 1, "muster fehlt oder ist leer")
        if art == "thema" and (not isinstance(regel.get("thema"), str)
                               or regel["thema"] not in themen):
            fehler(ab + 1, f"unbekanntes Thema {regel.get('thema')!r}")
        if regel.get("flaeche", "api") not in ("api", "browser"):
            fehler(ab + 1, f"unbekannte flaeche {regel['flaeche']!r}")
        for key in ("direkt", "ebenen", "zusatz"):
            textliste(regel, key, ab + 1)
        if set(regel.get("ebenen", [])) - set(PROJEKTE.values()):
            fehler(ab + 1, f"unbekannte Ebene in {regel['ebenen']!r}")


def passt(pfad: str, muster: str) -> bool:
    def teile_passen(teile: list[str], globs: list[str]) -> bool:
        if not globs:
            return not teile
        glob, *rest = globs
        if glob == "**":
            return any(teile_passen(teile[i:], rest) for i in range(len(teile) + 1))
        return bool(teile and fnmatchcase(teile[0], glob) and teile_passen(teile[1:], rest))

    return teile_passen(pfad.split("/"), muster.split("/"))


def klassenmuster(klasse: Testklasse, muster: str) -> bool:
    return fnmatchcase(klasse.klasse, muster) or fnmatchcase(klasse.name, muster)


def ausdrueckliche_regel(pfad: str, regeln: dict) -> dict | None:
    return next((r for r in regeln["regeln"] if passt(pfad, r["muster"])), None)


def pfadwaechter(pfad: str, regeln: dict) -> tuple[str, ...]:
    return tuple(klasse for klasse, pfadmuster in regeln.get("waechter", {}).items()
                 if any(passt(pfad, muster) for muster in pfadmuster))


def wirkung(pfad: str, regeln: dict) -> Wirkung:
    regel = ausdrueckliche_regel(pfad, regeln)
    if regel is not None:
        return Wirkung(regel["wirkung"], regel.get("thema"), regel.get("flaeche", "api"),
                       tuple(regel.get("direkt", [])),
                       tuple(regel.get("ebenen", ["integration", "akzeptanz"])),
                       tuple(regel.get("zusatz", [])))

    teile = pfad.split("/")
    if teile[0] != "Source":
        return Wirkung("kern")
    if len(teile) >= 3:
        projekt = teile[1]
        thema = None
        if projekt in PROJEKTE:
            thema = thema_von_testpfad(pfad)
        elif projekt in ("KanbanE.BL", "KanbanE.Web") and len(teile) >= 4:
            thema = regeln["alias"].get(teile[2], teile[2])
        if thema in regeln["themen"]:
            return Wirkung("thema", thema)
    return Wirkung("breit", warnung=f"Keine Zuordnung: {pfad} → breit")


def leitklassen(klassen: list[Testklasse], regeln: dict) -> set[str]:
    return {
        klasse.name for klasse in klassen
        for muster in regeln["themen"].get(klasse.thema, {}).get("leit", [])
        if klassenmuster(klasse, muster)
    }


def pruefen(wurzel: Path, regeln: dict, klassen: list[Testklasse],
            zeiten: dict) -> tuple[list[str], list[str]]:
    fehler, hinweise = _pruefe_zuordnungen(wurzel, regeln)
    fehler.extend(f"Testdatei ohne erkannte Testklasse: {datei}"
                  for datei in unerfasste_testdateien(wurzel))
    fehler.extend(f"Testklasse ohne Themenordner: {datei}"
                  for datei in sorted({k.datei for k in klassen if k.datei.count("/") == 2}))
    for thema, daten in sorted(regeln["themen"].items()):
        for muster in daten.get("leit", []):
            treffer = [k for k in klassen if k.thema == thema and klassenmuster(k, muster)]
            if not treffer:
                fehler.append(f"Leitklasse ohne Treffer ({thema}): {muster}")
    for muster in regeln["kern"]["akzeptanz"]:
        if not any(k.ebene == "akzeptanz" and klassenmuster(k, muster) for k in klassen):
            fehler.append(f"Rauchtest ohne Treffer: {muster}")
    for muster in regeln.get("waechter", {}):
        if not any(klassenmuster(k, muster) for k in klassen):
            fehler.append(f"Wächter ohne Treffer: {muster}")
    for regel in regeln["regeln"]:
        for muster in regel.get("direkt", []):
            if not any(klassenmuster(k, muster) for k in klassen):
                fehler.append(f"direkt ohne Treffer ({regel['muster']}): {muster}")

    laufzeiten = zeiten["klassen"]
    dauer_leit = {}
    leit = leitklassen(klassen, regeln)
    for name in sorted({k.name for k in klassen}):
        if name not in laufzeiten:
            hinweise.append(f"Klasse ohne Laufzeitdaten: {name}")
        elif name in leit:
            messung = laufzeiten[name]
            sekunden = messung["sekunden"]
            projekt = messung["projekt"]
            dauer_leit[projekt] = dauer_leit.get(projekt, 0) + sekunden
            if sekunden > 90:
                hinweise.append(f"Leitklasse über 90 s ({sekunden:.0f} s): {name}")
    kontention = kontention_aus(zeiten)
    if any(sekunden * kontention.get(projekt, {}).get("1", 1) > 600
           for projekt, sekunden in dauer_leit.items()):
        hinweise.append("Stichprobe über 600 s")
    return sorted(fehler), sorted(hinweise)


def _pruefe_zuordnungen(wurzel: Path, regeln: dict) -> tuple[list[str], list[str]]:
    fehler = []
    source = wurzel / "Source"
    acceptance = source / "KanbanE.AcceptanceTests"
    ordner = [source / name for name in ("KanbanE.BL", "KanbanE.Web", *PROJEKTE)]
    ordner.extend(acceptance / name for name in ("Testfaelle", "Testsprache"))
    for basis in ordner:
        ort = basis.relative_to(source).as_posix()
        bekannt = set(regeln["themen"]) | set(regeln["hilfsordner"].get(ort, []))
        if ort == "KanbanE.Web":
            bekannt.update(regeln["alias"])
        for pfad in basis.iterdir():
            if pfad.is_dir() and pfad.name not in bekannt | {"bin", "obj"}:
                fehler.append(f"Unbekannter Ordner: {pfad.relative_to(wurzel).as_posix()}/")

    verwendet = set()
    for datei in quelle_dateien(source):
        pfad = datei.relative_to(wurzel).as_posix()
        regel = ausdrueckliche_regel(pfad, regeln)
        if regel is not None:
            verwendet.add(regel["muster"])
        elif pfad.startswith("Source/KanbanE.Web/wwwroot/"):
            fehler.append(f"Datei in wwwroot ohne ausdrückliche Regel: {pfad}")
        elif meldung := wirkung(pfad, regeln).warnung:
            fehler.append(meldung)
    for bereich in ("AI-Team", "Anforderungen", "Auslieferung", "Dokumentation", ".github"):
        for datei in quelle_dateien(wurzel / bereich):
            regel = ausdrueckliche_regel(datei.relative_to(wurzel).as_posix(), regeln)
            if regel is not None:
                verwendet.add(regel["muster"])
    return fehler, [f"Regel ohne Datei: {r['muster']}" for r in regeln["regeln"]
                    if r["muster"] not in verwendet]
