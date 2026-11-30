---
id: A00067
name: Testauswahl
code: Werkzeuge/Testauswahl/testauswahl.py
ebene: Komponente
eltern: A00007
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Werkzeuge/Testauswahl/
verwandt:
  - A00010
  - A00020
domaene: []
---

# Testauswahl

## Verantwortung

Die Testauswahl bestimmt aus einem Diff die Testklassen des Gates innerhalb des Zeitbudgets von 30 Minuten.

## Schnittstellen

- eingehend: `python3 Werkzeuge/Testauswahl/testauswahl.py waehle --basis <rev> [--budget 1800] [--ohne-kappung] --ausgabe <ordner>` — schreibt `auswahl.json`, `auswahl.filter`, `auswahl.md`; Ausgang 0 im Budget, 10 gekappt, 11 Muss-Menge über Budget, 2 Aufruf- oder Zuordnungsfehler
- eingehend: `abgleichen --auswahl <auswahl.json> --trx <ordner> --sekunden <n>` (jede gewählte Klasse lief, Soll gegen Ist), `lernen --trx <ordner>` (schreibt die Laufzeitdaten fort), `pruefen` (Zuordnung gegen den Baum)
- ausgehend: `git diff --name-only --no-renames <basis> HEAD`; der Quelltext der drei Testprojekte (Index der Klassen: Namensraum, Klasse, Ordner, Kategorien); die Dateien [A00068](A00068-zuordnung.md) und [A00069](A00069-laufzeitdaten.md)
- ausgehend: der Filter für `dotnet test Source/kanbanE.sln --no-build --filter "$(cat auswahl.filter)"` und die Zusatzbefehle (`bash Auslieferung/Tests/vertrag.sh`, `actionlint`), die es nur nennt, nie ausführt

## Abhaengigkeiten

- [A00068 Zuordnung](A00068-zuordnung.md) (geplant)
- [A00069 Laufzeitdaten](A00069-laufzeitdaten.md) (geplant)
- Extern: Python 3.11 oder neuer (nur Standardbibliothek, `tomllib`), Git

## Entscheidungen

- [ADR-0026: Gate höchstens 30 Minuten — Testauswahl nach Diff](../ADRs/0026-gate-hoechstens-30-minuten-testauswahl-nach-diff-themenzuordnung-fester-kern-zeitbudget-und-python-werkzeug.md) — Akzeptiert, 2026-11-30 (Entscheidungen 1–7)
- [ADR-0027: Testklassen parallel ausführen](../ADRs/0027-testklassen-parallel-ausfuehren-fixtures-ebene-grad-per-aufruf-ressourcenregeln-portvergabe-ausserhalb-des-kurzlebigen-bereichs-und-waechter-r7.md) — Akzeptiert, 2026-11-30 (ergänzt Entscheidungen 4 und 6: Schätzung als LPT-Makespan × `kontention`, Parameter `--worker`)

## Offene Fragen

- Keine; die offenen Fragen 1–5 der ADR gehören dem Director, dem planer und dem entwickler.

## Notizen / Quellen

Kern des Gates: Bau `--warnaserror`, alle Klassen von `KanbanE.BL.Tests` (samt Architekturtests), `GeruestProgrammStartenTests`, `pruefen` und die Selbsttests des Werkzeugs — rund eine Minute Test. Rang 0 (Muss, nie gekappt): Kern und alle Klassen, deren Testdatei im Diff liegt; Rang 1–5 füllen bis `Budget − Aufschlag` auf, billigste Klasse je Rang zuerst; was nicht passt, steht als zurückgestellt mit Dauer in der Ausgabe. Das Werkzeug ist reine Berechnung aus Git und Dateien (gleiche Eingaben, gleiche Ausgabe), startet keinen Dienst und schreibt außer `lernen` nur in den Ausgabeordner. Der volle Lauf ohne Filter bleibt ein eigener Befehl (Karte #174). Zeitmaß: Wanduhr je Projekt = Faktor × Summe der Klassendauern, die drei Projekte laufen gleichzeitig (TRX #51/#11). Mutanten und Fallbuch: ADR-0026, Abschnitt „Konsequenzen“.

Parallelität (ADR-0027, Entscheidung 6): `waehle` bekommt `--worker <n>` (Vorgabe 2) und schätzt die Wanduhr je Testprojekt als `kontention(n) × Makespan_LPT(Klassendauern, n)`; für `n = 1` ist das `Σ` wie in ADR-0026. Die Messung liefert [A00072](A00072-laufmessung.md).
