import unittest

from Werkzeuge.Testauswahl.klassen import _testklassen


class KlassenTests(unittest.TestCase):
    def test_hilfsdeklarationen_lassen_testklassen_und_geschwister_intakt(self):
        helfer = {
            "Klasse ohne Rumpf": "private sealed class Abbruch : Exception;",
            "Klasse mit Rumpf": "private sealed class Helfer { public int Wert { get; } }",
            "Record": "private sealed record Daten(int Wert);",
            "Record mit Rumpf": "private sealed record Daten { public int Wert { get; } }",
            "Interface": "private interface IHelfer { int Wert { get; } }",
            "Lambda": "private Action aktion = () => { Console.WriteLine(); };",
            "Initialisierer": "private int[] werte = new[] { 1, 2 };",
            "Literale mit Klammern": '''private string text = @"{ [Test] {";
                private string roh = """} }""";
                private string interpoliert = $"{{{42}}}";
                private char klammer = '{';''',
            "Kommentar im Klassenkopf": "private sealed class Helfer /* ; { */ {}",
            "Region mit Klammer": "#region Helfer }\nprivate sealed class Helfer {}\n#endregion",
        }
        for variante, deklaration in helfer.items():
            with self.subTest(variante=variante):
                text = f"""
namespace Probe;
public class AussenTests {{
    {deklaration}
    public class InnenTests {{
        [Test] public void Probe() {{}}
    }}
    [Test] public void Nachher() {{}}
}}
public class NachbarTests {{
    [Test] public void Probe() {{}}
}}
"""
                self.assertCountEqual(
                    [fund.name for fund in _testklassen(text) if fund.eigene_tests],
                    ["Probe.AussenTests", "Probe.AussenTests+InnenTests", "Probe.NachbarTests"],
                )

    def test_klasse_ohne_rumpf_behaelt_basis_und_kategorie(self):
        text = """
namespace Probe;
[Category("Browser")]
public class GeerbteTests : BasisTests;
public class EigeneTests { [Test] public void Probe() {} }
"""
        funde = _testklassen(text)
        self.assertEqual([fund.name for fund in funde],
                         ["Probe.GeerbteTests", "Probe.EigeneTests"])
        geerbt, eigen = funde
        self.assertEqual((geerbt.name, geerbt.basen, geerbt.kategorien, geerbt.eigene_tests),
                         ("Probe.GeerbteTests", ("BasisTests",), {"Browser"}, False))
        self.assertEqual((eigen.name, eigen.kategorien, eigen.eigene_tests),
                         ("Probe.EigeneTests", set(), True))
