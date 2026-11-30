---
id: A00069
name: Laufzeitdaten
code: Werkzeuge/Testauswahl/laufzeiten.json
ebene: Komponente
eltern: A00067
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Werkzeuge/Testauswahl/laufzeiten.json
verwandt: []
domaene: []
blackbox: "Eine vom Werkzeug geschriebene JSON-Datei, deren Aufbau und Fortschreibung in A00067 beschrieben sind."
---

# Laufzeitdaten

## Verantwortung

Die Laufzeitdaten halten die gemessene Dauer der Testklassen fest.

## Schnittstellen

- eingehend: `lernen --trx <ordner> [--build-sekunden <n>]` schreibt je gelaufener Klasse Sekunden und Testzahl, je Testprojekt und Worker-Zahl `kontention` (Wanduhr ÷ Makespan der seriell gemessenen Klassendauern auf `n` Workern; 1,0 für `n = 1`, ersetzt den bisherigen Parallelitätsfaktor) und auf Angabe den gemessenen Aufschlag für Bau und Start; Schlüssel sortiert, eine Klasse je Zeile
- ausgehend: `waehle --worker <n>` schätzt die Auswahl als `kontention(n) × Makespan_LPT(Klassen, n)` (fehlt `n`, gilt das nächstkleinere, markiert „geschätzt“; für `n = 1` wie bisher Faktor × Summe); unbekannte Klassen mit dem 90-Perzentil ihres Projekts, markiert als geschätzt; `abgleichen` meldet „veraltet“ bei fehlenden oder um mehr als 50 % abweichenden Klassen

## Abhaengigkeiten

- [A00067 Testauswahl](A00067-testauswahl.md) (geplant)
- Gate-Ergebnisse (TRX) von `dotnet test`

## Entscheidungen

- [ADR-0026: Gate höchstens 30 Minuten — Testauswahl nach Diff](../ADRs/0026-gate-hoechstens-30-minuten-testauswahl-nach-diff-themenzuordnung-fester-kern-zeitbudget-und-python-werkzeug.md) — Akzeptiert, 2026-11-30 (Entscheidung 6)
- [ADR-0027: Testklassen parallel ausführen](../ADRs/0027-testklassen-parallel-ausfuehren-fixtures-ebene-grad-per-aufruf-ressourcenregeln-portvergabe-ausserhalb-des-kurzlebigen-bereichs-und-waechter-r7.md) — Akzeptiert, 2026-11-30 (Entscheidung 6 ergänzt ADR-0026, Entscheidung 6)

## Offene Fragen

- Keine.

## Notizen / Quellen

Anfangsstand aus den TRX der Gate-Läufe von #51 und #11: Einheit 11 s, Integration 781 s, Akzeptanz 5 197 s, Faktor je Projekt 1,0. Fortgeschrieben vom entwickler im Worktree nach seinem Gate, wenn `abgleichen` „veraltet“ meldet (Commit `[I…] Laufzeitdaten`). Nach #170 (Testklassen parallel) steht `kontention` je Worker-Zahl hier — Messung ADR-0027: Akzeptanz `n = 3`: 1,12, Integration `n = 3`: 1,03; nach #171 (Vorlagen-Datenbank) die Klassendauern; beides erscheint hier, ohne dass das Werkzeug sich ändert.
