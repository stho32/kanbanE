---
id: R00077
status: Erledigt
datum: 2026-12-03
ursprung: Bug-Report
ursprungslauf: R00018
---

# R00077: Behebung der Klassenerkennung der Testauswahl an vierfachen Rohstrings und Strings in Löchern

## Beschreibung

Die Testauswahl des Gates findet in einer gültigen C#-Testdatei keine Testklasse, sobald darin ein Rohstring mit vier Anführungszeichen (`""""…""""`) oder ein String im Loch eines interpolierten Strings (`$"{ "}" }"`) steht. `pruefen` endet dann mit Ausgang 1 und der Zeile „Testdatei ohne erkannte Testklasse: …“, und `waehle` lässt die Klasse aus jeder Auswahl fallen. So geschehen in Bau #216 (Lauf 216-entwickler-1): Der Test P4 in `Source/KanbanE.BL.Tests/Architektur/QuelltextTests.cs` musste seinen Quelltext als verketteten String schreiben (Commit 611a670), damit das Gate lief.

Erwartet: Die Klassenerkennung liest jede Literalart von C# so wie der Lexer der Architekturtests (`Quelltextlexer`, I0220, auf `karte/216`): Rohstrings mit n ≥ 3 Anführungszeichen, interpolierte Rohstrings mit `$`-Folgen, interpolierte Strings mit beliebigen Literalen im Loch. Klammern in Literalen und Kommentaren verschieben die Tiefe der Klassen nicht mehr.

Zahlt ein auf: [Vision](R00000-vision.md) — Leitplanke 10 (ATDD, jeder Test läuft). Entwicklungs-Infrastruktur, kein Zielbild-Punkt: Eine Testklasse, die das Gate nicht erkennt, läuft in keiner Auswahl.

Die Anforderung bricht keine neue Zusage. Sie hält eine bestehende ein: R00018, Aktualität, „Gegeben der echte Baum, wenn `pruefen` läuft, dann ist der Ausgang 0“. Am echten Baum von `karte/216` war er 1, obwohl die Datei gültiges C# war. Diese Anforderung klammert die Bubbles **B0770**, **B0771** und **B0772** unter I0173 der WBS.

## User Stories

### US-1
**Gültige Testdatei mit vierfachem Rohstring**

Als entwickler der Factory, der in einem Architekturtest C#-Quelltext als Rohstring mit vier Anführungszeichen einbettet (weil der Quelltext selbst `"""` enthält), möchte ich, dass `pruefen` grün bleibt und die Klasse in der Auswahl steht, damit ich den Test nicht umschreiben muss und er im Gate läuft.

**Szenario: P4 in seiner ursprünglichen Fassung**
- **Gegeben** eine Kopie des Baums von `main` mit `Source/KanbanE.BL.Tests/Architektur/QuelltextTests.cs` in der Fassung vor Commit 611a670 (P4 mit `""""` … `"""` … `""""`)
- **Wenn** `pruefen` läuft
- **Dann** endet es mit Ausgang 0
- **Und** der Index der Testklassen enthält `KanbanE.BL.Tests.Architektur.QuelltextTests`

**Szenario: Rohstring ohne Ende**
- **Gegeben** dieselbe Kopie, in der die Testdatei nach `""""` kein schließendes `""""` mehr hat
- **Wenn** `pruefen` läuft
- **Dann** endet es mit Ausgang 1 und nennt die Datei
- **Und** es endet ohne Ausnahme und ohne zu hängen

## Ursachenanalyse

### Root Cause
`Werkzeuge/Testauswahl/klassen.py:21–24` beschreibt Literale als reguläre Ausdrücke. Daraus entstehen zwei Fehler:
- **Rohstring fest mit drei Anführungszeichen** (`r'"""[\s\S]*?"""'`, Zeile 22): Bei `""""` endet der Treffer an der ersten Folge von drei Anführungszeichen im Inhalt oder am Ende. Das vierte `"` öffnet dann einen normalen String, der bis zum nächsten `"` läuft. Danach stimmt die Klammertiefe nicht mehr.
- **Loch eines interpolierten Strings nicht gelesen** (`r'"(?:\\.|[^"\\])*"'`, Zeile 22; `$` ist für `CS_TOKEN` gewöhnlicher Text): Ein `"` im Loch beendet den äußeren String.

Dieselben Ausdrücke nutzen `CS_TOKEN` (Zeilen 26–38), `_basisklassen` (240), `_attributende` (254) und `_attributliste` (269). Am heutigen Stand (64b15a9) geprobt mit dem Rahmen „Klasse `AussenTests` mit einem Feld = Literal und `[Test]` danach, Klasse `NachbarTests` dahinter“. Rot sind: `""""\n var d = """\n {\n """;\n """"`, `""""}"""}""""`, `$""""{x} """ }""""`, `$"{ "}" }"`, `$"{ """}""" }"`, `$@"{ "}" }"`, `@$"{ "}" }"`. Die Original-P4-Datei ergibt keine Testklasse. Grün sind, teils zufällig: `"""} }"""`, `"""""{ """" }"""""`, `$"""{x} }"""`, `$$"""{ {{x}} }"""`, `$$""""{{x}} """ { }""""`, `$"{ '}' }"`, `$"{x:N2} }"`. Beleg: `/home/shoff/Projekte/Software-Factory/gemeinsam/scratchpad/plan-220/probe3.txt`.

Ausgeschlossen: Nach dem Leeren nur des P4-Literals findet der Parser `KanbanE.BL.Tests.Architektur.QuelltextTests`. Der Rest der Datei ist für ihn lesbar, der Fehler liegt allein am Literal.

### Betroffene Komponenten
- `Werkzeuge/Testauswahl/klassen.py` (`IGNORIERT`, `LITERAL`, `CS_TOKEN` und die drei Hilfsfunktionen)
- über den Index: `pruefen` (`zuordnung.py:149–150`) und `waehle`

## Lösungsvorschlag

### Langfristige Lösung
**Option A**: Ein Lexer in Python (Standardbibliothek) bildet den `Quelltextlexer` aus I0220 nach. Er leert Kommentare und Literale, ihr Text wird zu Leerzeichen, Zeilenumbrüche bleiben, die Länge bleibt gleich. Präprozessor-Direktiven leert er wie heute die Zeile `#…`. Der Klassenparser liest Klammern, Klassenköpfe und Attributlisten nur noch auf dem geleerten Text. Die Werte von `Category("…")` liest er an derselben Stelle aus dem Originaltext, was die gleiche Länge erlaubt. Die Literal-Ausdrücke `IGNORIERT` und `LITERAL` entfallen.

| Option | Komplexität | Testbarkeit | Reversibilität | Risiko |
|---|---|---|---|---|
| **A** Lexer nach `Quelltextlexer`, Parser auf geleertem Text | mittel: ein Vorbild (`Quelltextlexer.cs`, 298 Zeilen C#, gezählt) mit 28 Literalfällen | Unit-Test je Literalart, Längentreue über den ganzen Baum | voll | gering; Category-Werte müssen aus dem Original kommen |
| B Ausdrücke erweitern (`("{3,})…\1`, `$`-Präfixe) | gering | gut für Rohstrings | voll | Strings im Loch sind verschachtelt und mit regulären Ausdrücken nicht vollständig lesbar; Rückverweise kollidieren mit der doppelten Einbettung von `IGNORIERT` in `CS_TOKEN` |
| C Roslyn-Werkzeug in C# fragen | hoch | gut | gering | widerspricht ADR-0026, Entscheidung 3 (Python vor dem Bau, nur Standardbibliothek) |

### Alternative Ansätze
- B verworfen: Damit wären nur die Rohstrings behoben. Ein String im Loch (`$"{ "}" }"`) bliebe rot, und die nächste Literalart käme als neue Befundkarte.
- C verworfen: Dann hinge die Auswahl am Bau. ADR-0026 schließt das aus, weil ein Übersetzungsfehler dem Director sonst die Auswahl nimmt.

## Test-Strategie

### Unit Test zur Bug-Reproduktion
`test_klassen.py` erhält je Literalart einen Test mit `subTest` je Variante im Rahmen aus „Root Cause“. Erwartet werden genau `Probe.AussenTests` und `Probe.NachbarTests` mit eigenen Tests. Ohne Fix rot an den Varianten, die unter „Root Cause“ als rot genannt sind.

### Code-Extraktion für isoliertes Testing
Der Lexer ist eine pure Funktion `str → str` (geleerter Text gleicher Länge) und bekommt eigene Tests. Den Ort im Werkzeug entscheidet der entwickler.

### Regressionstests
- Die 34 Bestandstests von `python3 -m unittest discover -s Werkzeuge/Testauswahl/tests` bleiben grün (am Ausgangsstand 64b15a9 geprobt: „Ran 34 tests“, „OK“).
- Mutanten auf dem Lexer, die der entwickler im Bericht nennt, jeder macht mindestens einen Test rot:
  1. Ende eines Rohstrings nach genau drei statt mindestens n Anführungszeichen → K1;
  2. `$`-Zahl ignoriert, also jedes `{` öffnet ein Loch → K2 (`$$"""{ {{x}} }"""`);
  3. Loch nicht gelesen, ein `"` darin beendet den String → K3;
  4. Formatangabe nicht übersprungen → K3 (`$"{x:N2} }"`);
  5. `@` und `$` nur in einer Reihenfolge erkannt → K3;
  6. Category-Wert aus dem geleerten Text gelesen → K4.

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern. Das Werkzeug ist Python außerhalb der Solution ohne Interactor (ADR-0026, wie R00018). Deshalb gibt es `unittest` gegen seine Funktionen und am Befehl `pruefen`. Der „Rahmen“ ist der aus „Root Cause“: `namespace Probe;`, Klasse `AussenTests` mit dem Feld `private string s = <Literal>;` und danach `[Test] public void Nachher() {}`, dahinter Klasse `NachbarTests` mit `[Test] public void Probe() {}`.

- [x] **K1 Rohstrings** Gegeben der Rahmen mit dem Literal `"""} }"""`, `""""` + Zeilen `var d = """`, `{`, `""";` + `""""`, `""""}"""}""""` bzw. `"""""{ """" }"""""`, wenn die Klassenerkennung läuft, dann findet sie je Variante genau `Probe.AussenTests` und `Probe.NachbarTests` mit eigenen Tests. Heute rot: beide Varianten mit vier Anführungszeichen. (Unit, `test_klassen.py`)
- [x] **K2 Interpolierte Rohstrings** Gegeben der Rahmen mit `$"""{x} }"""`, `$$"""{ {{x}} }"""`, `$""""{x} """ }""""` bzw. `$$""""{{x}} """ { }""""`, wenn die Klassenerkennung läuft, dann findet sie je Variante genau die beiden Klassen. Ein Loch öffnen so viele `{`, wie `$` vorangehen, kürzere Folgen sind Inhalt. Heute rot: `$""""{x} """ }""""`. (Unit)
- [x] **K3 Literale im Loch** Gegeben der Rahmen mit `$"{ "}" }"`, `$"{ '}' }"`, `$"{ """}""" }"`, `$"{x:N2} }"`, `$@"{ "}" }"` bzw. `@$"{ "}" }"`, wenn die Klassenerkennung läuft, dann findet sie je Variante genau die beiden Klassen. Heute rot: String im Loch, Rohstring im Loch, `$@` und `@$` mit String im Loch. (Unit)
- [x] **K4 Bestand** Gegeben die Bestandstests von `test_klassen.py` und `test_vertrag.py`, dazu der Rahmen mit `'{'`, `'\''`, `'"'`, `"\"}"`, `@"""}"`, `// {`, `/* { */` und `#region Helfer }`, wenn die Tests laufen, dann sind alle grün. `[Category("Browser")] public class GeerbteTests : BasisTests;` behält die Kategorie `Browser`. Heute grün (Bestand); Mutant 6 → rot. (Unit)
- [x] **K5 `pruefen` mit Probedatei** Gegeben eine Kopie des Baums (`kopie_mit_werkzeug`) mit `Source/KanbanE.BL.Tests/Architektur/QuelltextTests.cs` in der Fassung vor 611a670 (P4 mit vierfachem Rohstring, als Testvorlage im Ordner `tests/` abgelegt), wenn `pruefen` läuft, dann ist der Ausgang 0 und der Index enthält `KanbanE.BL.Tests.Architektur.QuelltextTests`. Fehlfall: Hat die Vorlage nach dem öffnenden `""""` kein schließendes mehr, ist der Ausgang 1, die Meldung nennt die Datei, und der Lauf endet ohne Ausnahme. Heute: Ausgang 1 mit „Testdatei ohne erkannte Testklasse: Source/KanbanE.BL.Tests/Architektur/QuelltextTests.cs“. (Integration, `unittest` gegen eine Kopie wie `test_pruefen_endet_mit_1_bei_neuem_ordner_und_mit_0_am_echten_baum`)
- [x] **K6 Abtastung des echten Baums** Gegeben jede `.cs`-Datei der drei Testprojekte (gezählt aus dem Baum, nie fest im Test), wenn der Lexer sie leert, dann ist das Ergebnis gleich lang und hat die Zeilenumbrüche an denselben Stellen. `pruefen` am echten Baum endet mit 0. Dazu eine Probe des entwickler, kein Dauertest: Der Index des echten Baums (Name, Datei, Kategorien) ist vor und nach dem Umbau gleich. Die Zahl der Klassen steht im Bericht. (Unit über den echten Baum; Probe)

## Implementierungshinweise

- Vorbild ist `Source/KanbanE.BL.Tests/Architektur/Quelltextlexer.cs` auf `karte/216` (Commit fa82798, ADR-0054 dort). Den Code liest der entwickler mit `git show karte/216:<pfad>`. Die Lesart der Rohstrings folgt der C#-Sprachreferenz „Raw string literals“ (learn.microsoft.com). Das Ende ist die erste Folge von mindestens n Anführungszeichen. n `$` öffnen ein Loch mit n Klammern.
- Anders als das Vorbild: Präprozessor-Zeilen (`#region`, `#if`) werden geleert wie heute. Der Lexer endet bei jedem offenen Literal am Textende, ohne Ausnahme.
- Category-Werte: `_attributliste` liest den Wert an der Position des geleerten Texts aus dem Original. Ein Wert mit Klammern (`[Category("a]b")]`) darf die Liste nicht vorzeitig schließen.
- Die Testvorlage für K5 bekommt eine Endung, die weder `pruefen` noch das Gate als Quelltext liest (Vorschlag `tests/quelltexttests-p4.cs.txt`). Liegt #216 bereits auf `main`, überschreibt die Kopie die Datei des Baums. Der Test bleibt gleich.
- Keine Änderung unter `Source/`. P4 auf `karte/216` bleibt verkettet. Ob P4 nach beiden Merges wieder als Rohstring geschrieben wird, entscheidet der entwickler einer späteren Karte. Ein eigener Anlass dafür besteht nicht.

## Offene Fragen
- Keine an den Betreiber. Nach Empfehlung entschieden: Option A, Präprozessor-Zeilen wie heute, Testvorlage im Ordner `tests/`.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser war Bau #216: Ein gültiger Architekturtest mit vierfachem Rohstring machte `pruefen` rot, und der entwickler musste den Test unleserlicher schreiben, damit das Gate lief. Hätte er `pruefen` übergangen, wäre die Klasse still aus jeder Auswahl gefallen. Die Ursache sind reguläre Ausdrücke, die nur Literale fester Form kennen. Jede neue Literalart, die C# erlaubt und ein Test braucht (Quelltext-, JSON- oder SQL-Vorlagen), verschiebt so die Klammertiefe. Ein Lexer, der Literale wie der Compiler abgrenzt, entkoppelt die Klassenerkennung vom Inhalt der Strings. `pruefen` wird dann nur noch rot, wenn wirklich eine Testklasse fehlt. Der Hebel sitzt im Lexer und nicht im Wächter `pruefen`, weil der Wächter richtig meldet: Der Index hatte die Klasse tatsächlich verloren.

## Notizen
- Priorität: Mittel. Kein Produktfehler. Ohne Fix fällt eine Testklasse still aus der Auswahl, wenn jemand `pruefen` übergeht, sonst bleibt das Gate rot.
- Label `test`: Das betrifft nur die Test-Infrastruktur (Gate, Testauswahl). Es gibt keine Oberfläche, keine Zugriffsgrenze und keine Eingabe von außen.
- Betroffene Nutzer/Systeme: entwickler und Director (Gate), jede Karte mit Literalen in Tests.
- Workaround: verketteter String statt Rohstring (611a670).
- Verworfene Alternativen: B und C (siehe „Alternative Ansätze“).
