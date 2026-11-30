from dataclasses import dataclass
from pathlib import Path
import re
import subprocess


PROJEKTE = {
    "KanbanE.BL.Tests": "unit",
    "KanbanE.BL.IntegrationTests": "integration",
    "KanbanE.AcceptanceTests": "akzeptanz",
}

TESTATTRIBUT = re.compile(r"\[(?:Test|TestCase|TestCaseSource)\b")
# Kommentare und Literale müssen vor den Klammern erkannt werden: sie können
# C#-Beispiele, JSON und sogar ganze Programme enthalten.
CS_TOKEN = re.compile(
    r'(?P<ignoriert>//[^\n]*|/\*[\s\S]*?\*/|"""[\s\S]*?"""|@"(?:""|[^"])*"'
    r'''|"(?:\\.|[^"\\])*"|'(?:\\.|[^'\\])*')'''
    r"|(?P<namespace>\bnamespace\s+(?P<raum>[\w.]+)\s*(?P<raumende>[{;]))"
    r"|(?P<klasse>^[ \t]*(?:(?:public|internal|protected|private|sealed|static|abstract|partial|"
    r"new|file)\s+)*class\s+(?P<name>\w+))"
    r'|(?P<kategorie>\bCategory\("(?P<wert>[^"]+)"\))'
    r"|(?P<test>\[(?:Test|TestCase|TestCaseSource)\b)"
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
    klassen = {}
    for projekt, ebene in PROJEKTE.items():
        ordner = wurzel / "Source" / projekt
        if not ordner.is_dir():
            raise ValueError(f"Testprojekt fehlt: {ordner}")
        for pfad in quelle_dateien(ordner):
            if pfad.suffix != ".cs":
                continue
            datei = pfad.relative_to(wurzel).as_posix()
            thema = thema_von_testpfad(datei)
            for name, kategorien in _testklassen(pfad.read_text(encoding="utf-8-sig")):
                schluessel = name, datei
                neu = Testklasse(projekt, ebene, thema, datei, name, kategorien)
                klassen[schluessel] = neu
    return sorted(klassen.values(), key=lambda k: (k.name, k.datei))


@dataclass
class _Deklaration:
    name: str
    tiefe: int
    kategorien: set[str]
    hat_test: bool = False


def _testklassen(text: str) -> list[tuple[str, tuple[str, ...]]]:
    if not TESTATTRIBUT.search(text):
        return []
    klassen, raeume, gefunden = [], [], []
    tiefe = 0
    kategorien = set()
    for token in CS_TOKEN.finditer(text):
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
            klassen.append(_Deklaration(name, tiefe + 1, kategorien))
            kategorien = set()
        elif token.group("kategorie"):
            kategorien.add(token.group("wert"))
        elif token.group("test") and klassen:
            klassen[-1].hat_test = True
        elif token.group("klammer") == "{":
            if klassen and klassen[-1].tiefe <= tiefe:
                klassen[-1].kategorien.update(kategorien)
                kategorien = set()
            tiefe += 1
        elif token.group("klammer") == "}":
            if klassen and klassen[-1].tiefe == tiefe:
                klasse = klassen.pop()
                if klasse.hat_test:
                    gefunden.append((klasse.name, tuple(sorted(klasse.kategorien | kategorien))))
                kategorien = set()
            if raeume and raeume[-1][0] == tiefe:
                raeume.pop()
            tiefe -= 1
    return gefunden
