from dataclasses import dataclass
from pathlib import Path
import re
import subprocess


PROJEKTE = {
    "KanbanE.BL.Tests": "unit",
    "KanbanE.BL.IntegrationTests": "integration",
    "KanbanE.AcceptanceTests": "akzeptanz",
}

# NUnit-Attribute, die eine Methode zum Test machen.
TESTATTRIBUTE = {"Test", "TestCase", "TestCaseSource", "Theory",
                 "Combinatorial", "Sequential", "Pairwise"}
# Grobes Netz, unabhängig vom Klassenparser: eine Zeile, die mit einer
# Attributliste beginnt und ein Testattribut nennt.
GROBES_TESTATTRIBUT = re.compile(
    r"^[ \t]*\[[^\]\n]*\b(?:Test|TestCase|TestCaseSource|Theory)\b", re.MULTILINE)
# Kommentare, Direktiven und Literale können Klammern ohne Blockwirkung enthalten.
IGNORIERT = "|".join((
    r"//[^\n]*", r"/\*[\s\S]*?\*/", r'"""[\s\S]*?"""', r'@"(?:""|[^"])*"',
    r'"(?:\\.|[^"\\])*"', r"'(?:\\.|[^'\\])*'", r"^[ \t]*#[^\n]*",
))
LITERAL = re.compile(IGNORIERT, re.MULTILINE)
CS_TOKEN = re.compile(
    rf"(?P<ignoriert>{IGNORIERT})"
    r"|(?P<namespace>\bnamespace\s+(?P<raum>[\w.]+)\s*(?P<raumende>[{;]))"
    # Eine Klasse beginnt am Zeilenanfang oder hinter einer Attributliste oder
    # Klammer, nicht hinter `where T :`.
    r"|(?P<klasse>(?:^|(?<=[\]};{]))[ \t]*(?P<modifikatoren>(?:(?:public|internal|protected|"
    r"private|sealed|static|abstract|partial|new|file)\s+)*)class\s+(?P<name>\w+)"
    # Ein Semikolon beendet die Klasse, ohne einen Block zu öffnen.
    rf"(?P<kopf>(?>{IGNORIERT}|[^{{}};])*)(?P<klassenende>[{{;]))"
    r"|(?P<attribut>(?<![\w)\]])\[)"
    r"|(?P<klammer>[{}])",
    re.MULTILINE,
)


@dataclass(frozen=True)
class Testklasse:
    projekt: str
    ebene: str
    thema: str
    datei: str
    name: str
    kategorien: tuple[str, ...] = ()

    @property
    def klasse(self) -> str:
        return self.name.rsplit(".", 1)[-1].rsplit("+", 1)[-1]

    @property
    def flaeche(self) -> str:
        if "Browser" in self.klasse or "Browser" in self.kategorien:
            return "browser"
        return "api"


def diff_pfade(wurzel: Path, basis: str) -> list[str]:
    def git(*args: str) -> subprocess.CompletedProcess:
        return subprocess.run(["git", "-C", str(wurzel), *args], capture_output=True)

    # Erst zum Commit auflösen, damit die Basis weder Optionsargument noch
    # Pfad sein kann. NUL trennt auch Pfade mit Tab oder Zeilenumbruch.
    revision = git("rev-parse", "--verify", "--end-of-options", f"{basis}^{{commit}}")
    if revision.returncode:
        raise ValueError(f"Basis {basis!r} ist kein bekannter Commit")
    diff = git("diff", "--name-only", "-z", "--no-renames",
               revision.stdout.decode("ascii").strip(), "HEAD", "--")
    if diff.returncode:
        raise ValueError(f"Git-Diff fehlgeschlagen: {diff.stderr.decode(errors='replace').strip()}")
    return sorted(set(filter(None, diff.stdout.decode("utf-8", "surrogateescape").split("\0"))))


def thema_von_testpfad(pfad: str) -> str:
    _, projekt, *teile = pfad.split("/")
    if projekt == "KanbanE.AcceptanceTests" and teile[0] in ("Testfaelle", "Testsprache"):
        teile = teile[1:]
    return teile[0] if len(teile) > 1 else "Geruest"


def quelle_dateien(ordner: Path) -> list[Path]:
    return sorted(pfad for pfad in ordner.rglob("*") if pfad.is_file()
                  and not {"bin", "obj"} & set(pfad.relative_to(ordner).parts[:-1]))


def index(wurzel: Path) -> list[Testklasse]:
    funde = _alle_funde(wurzel)
    bekannt: dict[str, set[str]] = {}
    for fund in funde:
        if fund.eigene_tests:
            bekannt.setdefault(fund.kurzname, set()).update(fund.kategorien)
    # Eine Klasse ohne eigene Tests, die von einer Testklasse erbt, führt deren
    # Tests aus: sie gehört in den Index, auch über mehrere Stufen.
    wachstum = True
    while wachstum:
        wachstum = False
        for fund in funde:
            erbt = [basis for basis in fund.basen if basis in bekannt]
            if not erbt:
                continue
            kategorien = fund.kategorien.union(*(bekannt[basis] for basis in erbt))
            if fund.kurzname not in bekannt or not kategorien <= bekannt[fund.kurzname]:
                bekannt.setdefault(fund.kurzname, set()).update(kategorien)
                wachstum = True
    klassen = {}
    for fund in funde:
        erbt = [basis for basis in fund.basen if basis in bekannt]
        if fund.abstrakt or not (fund.eigene_tests or erbt):
            continue
        kategorien = set(fund.kategorien).union(*(bekannt[basis] for basis in erbt))
        klassen[fund.name, fund.datei] = Testklasse(
            fund.projekt, fund.ebene, fund.thema, fund.datei, fund.name,
            tuple(sorted(kategorien)))
    return sorted(klassen.values(), key=lambda k: (k.name, k.datei))


def unerfasste_testdateien(wurzel: Path) -> list[str]:
    """Dateien `*Tests.cs` mit Testattribut, in denen der Parser keine Testklasse fand."""
    unerfasst = []
    for projekt in PROJEKTE:
        ordner = wurzel / "Source" / projekt
        for pfad in quelle_dateien(ordner):
            if not pfad.name.endswith("Tests.cs"):
                continue
            text = pfad.read_text(encoding="utf-8-sig")
            if GROBES_TESTATTRIBUT.search(text) and not any(
                    fund.eigene_tests for fund in _testklassen(text)):
                unerfasst.append(pfad.relative_to(wurzel).as_posix())
    return unerfasst


@dataclass(frozen=True)
class _Fund:
    name: str
    kategorien: frozenset[str]
    abstrakt: bool
    basen: tuple[str, ...]
    eigene_tests: bool

    @property
    def kurzname(self) -> str:
        return self.name.rsplit(".", 1)[-1].rsplit("+", 1)[-1]


@dataclass(frozen=True)
class _OrtFund(_Fund):
    projekt: str = ""
    ebene: str = ""
    thema: str = ""
    datei: str = ""


def _alle_funde(wurzel: Path) -> list[_OrtFund]:
    funde = []
    for projekt, ebene in PROJEKTE.items():
        ordner = wurzel / "Source" / projekt
        if not ordner.is_dir():
            raise ValueError(f"Testprojekt fehlt: {ordner}")
        for pfad in quelle_dateien(ordner):
            if pfad.suffix != ".cs":
                continue
            datei = pfad.relative_to(wurzel).as_posix()
            thema = thema_von_testpfad(datei)
            for fund in _testklassen(pfad.read_text(encoding="utf-8-sig")):
                funde.append(_OrtFund(**vars(fund), projekt=projekt, ebene=ebene,
                                      thema=thema, datei=datei))
    return funde


@dataclass
class _Deklaration:
    name: str
    tiefe: int
    kategorien: set[str]
    abstrakt: bool
    basen: tuple[str, ...]
    hat_test: bool = False

    def fund(self) -> _Fund:
        return _Fund(self.name, frozenset(self.kategorien), self.abstrakt,
                     self.basen, self.hat_test)


def _testklassen(text: str) -> list[_Fund]:
    klassen, raeume, gefunden = [], [], []
    tiefe = 0
    kategorien = set()
    position = 0
    while token := CS_TOKEN.search(text, position):
        position = token.end()
        if token.group("namespace"):
            block = token.group("raumende") == "{"
            tiefe += int(block)
            raeume.append((tiefe, token.group("raum")))
        elif token.group("klasse"):
            vorfahren = ".".join(raum for _, raum in raeume)
            name = token.group("name")
            if klassen:
                name = klassen[-1].name + "+" + name
            elif vorfahren:
                name = f"{vorfahren}.{name}"
            block = token.group("klassenende") == "{"
            tiefe += int(block)
            klasse = _Deklaration(
                name, tiefe, kategorien, "abstract" in token.group("modifikatoren").split(),
                _basisklassen(token.group("kopf")))
            if block:
                klassen.append(klasse)
            elif klasse.basen:
                gefunden.append(klasse.fund())
            kategorien = set()
        elif token.group("attribut"):
            position = _attributende(text, token.start())
            testet, neue = _attributliste(text[token.start():position])
            kategorien.update(neue)
            if testet and klassen:
                klassen[-1].hat_test = True
        elif token.group("klammer") == "{":
            if klassen and klassen[-1].tiefe <= tiefe:
                klassen[-1].kategorien.update(kategorien)
                kategorien = set()
            tiefe += 1
        elif token.group("klammer") == "}":
            if klassen and klassen[-1].tiefe == tiefe:
                klasse = klassen.pop()
                if klasse.hat_test or klasse.basen:
                    klasse.kategorien.update(kategorien)
                    gefunden.append(klasse.fund())
                kategorien = set()
            if raeume and raeume[-1][0] == tiefe:
                raeume.pop()
            tiefe -= 1
    return gefunden


def _basisklassen(kopf: str) -> tuple[str, ...]:
    kopf = LITERAL.sub(" ", kopf)
    while (kuerzer := re.sub(r"<[^<>]*>|\([^()]*\)", "", kopf)) != kopf:
        kopf = kuerzer
    liste = re.match(r"\s*:(.*)", re.split(r"\bwhere\b", kopf)[0], re.DOTALL)
    if liste is None:
        return ()
    return tuple(name.strip().rsplit(".", 1)[-1] for name in liste.group(1).split(",")
                 if name.strip())


def _attributende(text: str, start: int) -> int:
    """Position hinter der `]`, die die Attributliste ab `text[start]` schließt."""
    tiefe, position = 0, start
    while position < len(text):
        literal = LITERAL.match(text, position)
        if literal:
            position = literal.end()
            continue
        tiefe += {"[": 1, "]": -1}.get(text[position], 0)
        position += 1
        if tiefe == 0:
            return position
    return position


def _attributliste(liste: str) -> tuple[bool, set[str]]:
    """Ob die Liste ein Testattribut enthält, und ihre Category-Werte."""
    elemente, tiefe, anfang, position = [], 0, 1, 1
    while position < len(liste):
        literal = LITERAL.match(liste, position)
        if literal:
            position = literal.end()
            continue
        zeichen = liste[position]
        tiefe += (zeichen in "([{") - (zeichen in ")]}")
        if zeichen == "," and tiefe == 0:
            elemente.append(liste[anfang:position])
            anfang = position + 1
        position += 1
    elemente.append(liste[anfang:position])
    testet, kategorien = False, set()
    for element in elemente:
        treffer = re.match(r"\s*(?:\w+\s*:\s*)?([\w.]+)", element)
        if treffer is None:
            continue
        name = treffer.group(1).rsplit(".", 1)[-1].removesuffix("Attribute")
        testet |= name in TESTATTRIBUTE
        wert = re.search(r'\(\s*"([^"]+)"', element)
        if name == "Category" and wert:
            kategorien.add(wert.group(1))
    return testet, kategorien
