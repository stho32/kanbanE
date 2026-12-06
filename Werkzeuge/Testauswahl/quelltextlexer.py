from dataclasses import dataclass
import re


_ANFANG = re.compile(
    r"(?P<leer>^[ \t]*#[^\r\n]*|//[^\r\n]*|/\*[\s\S]*?(?:\*/|\Z)"
    r"|'(?:\\[\s\S]?|[^'\\])*(?:'|\Z))"
    r'|(?P<praefix>\$@|@\$?|\$*)"',
    re.MULTILINE,
)
_NICHT_UMBRUCH = re.compile(r"[^\r\n]+")
_STRING_ZEICHEN = re.compile(r'["\\{]')
_ROHSTRING_ZEICHEN = re.compile(r'["{]')


def ohne_literale_und_kommentare(text: str) -> str:
    """Leert Nicht-Code, ohne Quelltextpositionen oder Zeilenumbrüche zu ändern."""
    teile, position = [], 0
    while anfang := _ANFANG.search(text, position):
        teile.append(text[position:anfang.start()])
        position = (anfang.end() if anfang.group("leer") is not None
                    else _Stringleser(text).bis_stringende(anfang))
        teile.append(_NICHT_UMBRUCH.sub(lambda zeile: " " * len(zeile[0]),
                                         text[anfang.start():position]))
    teile.append(text[position:])
    return "".join(teile)


@dataclass(frozen=True)
class _String:
    anfuehrungszeichen: int
    dollarzeichen: int
    woertlich: bool

    @property
    def roh(self) -> bool:
        return self.anfuehrungszeichen >= 3


@dataclass
class _Loch:
    breite: int
    tiefe: int = 0


class _Stringleser:
    def __init__(self, text: str):
        self._text = text
        # Verschachtelte Literale und Löcher brauchen keinen Python-Aufrufstapel.
        self._stapel: list[_String | _Loch] = []

    def bis_stringende(self, anfang: re.Match[str]) -> int:
        position = self._oeffne_string(anfang)
        while self._stapel and position < len(self._text):
            rahmen = self._stapel[-1]
            if isinstance(rahmen, _String):
                position = self._lies_string(position, rahmen)
            else:
                position = self._lies_loch(position, rahmen)
        return min(position, len(self._text))

    def _oeffne_string(self, anfang: re.Match[str]) -> int:
        zitat = anfang.end() - 1
        praefix = anfang.group("praefix")
        woertlich = "@" in praefix
        folge = 1 if woertlich else self._folge(zitat, '"')
        breite = folge if folge >= 3 else 1
        self._stapel.append(_String(breite, praefix.count("$"), woertlich))
        return zitat + breite

    def _lies_string(self, position: int, string: _String) -> int:
        if string.roh:
            return self._lies_rohstring(position, string)
        treffer = _STRING_ZEICHEN.search(self._text, position)
        if treffer is None:
            return len(self._text)
        position, zeichen = treffer.start(), treffer[0]
        if not string.woertlich and zeichen == "\\":
            return position + 2
        if zeichen == '"':
            if string.woertlich and self._text.startswith('""', position):
                return position + 2
            self._stapel.pop()
        if string.dollarzeichen and zeichen == "{":
            if self._text.startswith("{{", position):
                return position + 2
            self._stapel.append(_Loch(1))
        return position + 1

    def _lies_rohstring(self, position: int, string: _String) -> int:
        treffer = _ROHSTRING_ZEICHEN.search(self._text, position)
        if treffer is None:
            return len(self._text)
        position, zeichen = treffer.start(), treffer[0]
        if zeichen == '"':
            folge = self._folge(position, '"')
            if folge >= string.anfuehrungszeichen:
                self._stapel.pop()
                return position + string.anfuehrungszeichen
            return position + folge
        if string.dollarzeichen and zeichen == "{":
            folge = self._folge(position, "{")
            if folge >= string.dollarzeichen:
                self._stapel.append(_Loch(string.dollarzeichen))
            return position + folge
        return position + 1

    def _lies_loch(self, position: int, loch: _Loch) -> int:
        zeichen = self._text[position]
        if loch.tiefe == 0:
            schluss = "}" * loch.breite
            if zeichen == "}" and self._text.startswith(schluss, position):
                self._stapel.pop()
                return position + loch.breite
            if zeichen == ":":
                if self._text.startswith("::", position):
                    return position + 2
                # Die Formatangabe ist Text, kein C#-Ausdruck.
                ende = self._text.find(schluss, position + 1)
                self._stapel.pop()
                return len(self._text) if ende < 0 else ende + loch.breite
        if anfang := _ANFANG.match(self._text, position):
            if anfang.group("leer") is not None:
                return anfang.end()
            return self._oeffne_string(anfang)
        if zeichen in "([{":
            loch.tiefe += 1
        elif loch.tiefe and zeichen in ")]}":
            loch.tiefe -= 1
        return position + 1

    def _folge(self, position: int, zeichen: str) -> int:
        ende = position
        while ende < len(self._text) and self._text[ende] == zeichen:
            ende += 1
        return ende - position
