---
id: X00011
name: Browser-Varianten und Beleglage
art: Aspekt
geltung: Makro
befund: Uneinheitlich
hausantwort: ""
betrifft:
  - A00007
  - A00010
  - A00013
  - A00077
  - A00078
herkunft: dialog
quellen:
  - Source/KanbanE.AcceptanceTests/Testfaelle/Benutzer/EigenesPasswortImBehaelterBrowserTests.cs
  - Source/KanbanE.AcceptanceTests/Testfaelle/Boards/BoardWechselnImBrowserTests.cs
  - Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/AufgabeAnlegenImBrowserTests.cs
  - Dokumentation/ADRs/0029-browser-varianten-ausduennen-aequivalenzklassen-mit-mitgliedsfaellen-spiegelfaelle-je-rolle-belegliste-mit-mutant-reihenfolge-nach-ersparnis-und-grenze.md
---

# Browser-Varianten und Beleglage

## Hausantwort

Keine — der Katalog lässt das je System entscheiden; entschieden ist es in [ADR-0029](../../ADRs/0029-browser-varianten-ausduennen-aequivalenzklassen-mit-mitgliedsfaellen-spiegelfaelle-je-rolle-belegliste-mit-mutant-reihenfolge-nach-ersparnis-und-grenze.md).

## Systemantwort

- Eine Browser-Probe mit mehreren Achsen ist ein Kreuzprodukt über **Äquivalenzklassen** der Oberfläche: jeder Weg × jeder Behälter × jede Ausgangsklasse; Werte, die im Oberflächen-Code dieselbe Verzweigung und denselben sichtbaren Zustand erzeugen, bilden eine Klasse (Vertreter plus Mitgliedsfälle mit demselben Prüfkörper); jede weitere Rolle hat Spiegelfälle, die jedes Paar Rolle × Weg, Rolle × Klasse und Rolle × Behälter decken.
- Eine Variante ist entbehrlich, wenn sie in einer Klasse mit Vertreter steht, ihr fachlicher Unterschied unten geprüft ist, ein Mutant sie nachher auf dem Vertreter oder unten rot macht und keine Grenze G1–G5 des ADR zutrifft. Weg und Behälter werden nie verengt.
- Der Nachweis „kein Akzeptanzkriterium verliert seine Probe“ steht in einer Belegliste je Karte ([A00078](../A00078-belegliste.md)).
- Die Fälle entstehen aus den Aufzählungen ([A00077](../A00077-variantenraster.md)); ein Wert ohne Klasse bricht die Erzeugung.

## Abweichungen

- [A00010](../A00010-akzeptanztests.md), `EigenesPasswortImBehaelterBrowserTests`: 120 Fälle als Vollprodukt (2 × 2 × 5 × 6); nach ADR-0029 56 (50 Vertreter, 1 Mitglied, 5 Spiegel).
- [A00010](../A00010-akzeptanztests.md), `BoardWechselnImBrowserTests`: 72 Kreuzprodukt-Fälle (6 × 6 × 2); nach ADR-0029 37 (30, 1, 6).
- [A00010](../A00010-akzeptanztests.md), `AufgabeAnlegenImBrowserTests`: 56 Kreuzprodukt-Fälle (7 × 4 × 2); nach ADR-0029 27 (20, 2, 5).
- [A00010](../A00010-akzeptanztests.md), `BoardAnlegenImBrowserTests` (50 Fälle, 4 Wege × 5 Ausgänge × 2 Rollen) und die Kreuzprodukte in `KarteZiehenTests`: gleiches Muster, noch nicht gelesen — Folgeklassen.

## Offene Fragen

- Gibt der Betreiber die Lockerung der Projektregel „Formular in einem flüchtigen Behälter“ (`AI-Team/entwickler.md`) frei? Bis dahin ist die ADR `Vorgeschlagen`.

## Notizen / Quellen

Durchsetzung (Makro): der Erzeuger wirft bei einem Aufzählungswert ohne Klasse; ein Test der Erzeugung (ohne Browser) prüft die Abdeckung der Achsen und Paare; die Belegliste ist Review-Punkt des code-reviewer; Mutanten der Oberfläche machen Vertreter und Mitgliedsfall rot (ADR-0029, „Konsequenzen“, m1–m10). Quelle der Messwerte: `Werkzeuge/Testauswahl/laufzeiten.json`, TRX des Gate-Laufs von #11, Zählung in der Factory-Ablage `gemeinsam/scratchpad/arch-172/zaehlung.md`.
