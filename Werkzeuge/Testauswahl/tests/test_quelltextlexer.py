import re
import unittest

from Werkzeuge.Testauswahl.quelltextlexer import ohne_literale_und_kommentare


class QuelltextlexerTests(unittest.TestCase):
    def test_rohstrings_behalten_die_begrenzerbreite(self):
        self._pruefe_maskierung(
            '"""} }"""', '""""}"""}""""', '"""""{ """" }"""""',
            '""""\r\nvar d = """\r\n{\r\n""";\r\n""""',
        )

    def test_rohe_interpolation_unterscheidet_text_und_loecher(self):
        self._pruefe_maskierung(
            '$"""{x} }"""', '$$"""{ {{x}} }"""',
            '$""""{x} """ }""""', '$$""""{{x}} """ { }""""',
            '$$"""{ """',  # Eine einzelne Klammer darf kein Loch öffnen.
            '$$"""\n{ {{ """}""" }} }\n"""',
            '$$$"""\n{{ {{{ """}""" }}} }}\n"""',
        )

    def test_interpolation_liest_verschachtelte_literale(self):
        self._pruefe_maskierung(
            '$"{ "}" }"', '$"{ \'}\' }"', '$"{ """}""" }"', '$"{ $"{ "}" }" }"',
            '$"{{{42}}}"',
            '$"{ global::System.String.Concat("}") }"',
            '$"{ new[] { "}" }[0] }"', '$"{x:N2} }"', '$"{x:[[} }"',
        )

    def test_woertliche_interpolation_erkennt_beide_praefixe(self):
        self._pruefe_maskierung(
            '$@"{ "}" }"', '@$"{ "}" }"',
            '$@"{{ ""Text"" }} { "}" }"', '@$"{{ ""Text"" }} { "}" }"',
        )

    def test_einfache_literale_und_blockkommentare_werden_geleert(self):
        self._pruefe_maskierung(
            "'{'", r"'\''", """'"'""", r'"\"}"', '@"""}"', '/* { \n } */',
        )

    def test_zeilenkommentare_und_direktiven_enden_vor_dem_folgecode(self):
        text = "a // {\n  #region ' }\r\nb"
        self.assertEqual(ohne_literale_und_kommentare(text),
                         "a     \n" + " " * len("  #region ' }") + "\r\nb")

    def test_offene_literale_und_kommentare_enden_am_dateiende(self):
        for offen in ('""""\n""" }', '$"{ "}', '$$"""{{x}', '"\\', "'\\", '/* {',
                      '$"{ ' * 1500):
            with self.subTest(offen=offen):
                self.assertEqual(ohne_literale_und_kommentare("a " + offen),
                                 "a " + re.sub(r"[^\r\n]", " ", offen))

    def _pruefe_maskierung(self, *literale):
        for literal in literale:
            with self.subTest(literal=literal):
                text = "vorher " + literal + " nachher"
                erwartet = "vorher " + re.sub(r"[^\r\n]", " ", literal) + " nachher"
                self.assertEqual(ohne_literale_und_kommentare(text), erwartet)
