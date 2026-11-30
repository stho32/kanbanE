---
id: A00068
name: Zuordnung
code: Werkzeuge/Testauswahl/zuordnung.toml
ebene: Komponente
eltern: A00067
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Werkzeuge/Testauswahl/zuordnung.toml
verwandt:
  - A00008
  - A00009
  - A00010
domaene: []
blackbox: "Eine von Hand gepflegte TOML-Datei mit Regeln, Themen, Leitklassen und Kanten; ihre Auslegung steht ausschließlich in A00067."
---

# Zuordnung

## Verantwortung

Die Zuordnung hält fest, welche Änderung welche Tests zieht, soweit der Ordnername es nicht schon sagt.

## Schnittstellen

- eingehend: gelesen von `waehle` und `pruefen` ([A00067](A00067-testauswahl.md)); gepflegt von Hand im Review
- Inhalt: Alias der Host-Ordner (`Anmeldung`, `Einrichtung` → `Benutzer`); geordnete Regeln (`muster`, `wirkung` = `kern` | `thema` | `stichprobe` | `breit`, `flaeche`, `direkt`, `ebenen`, `zusatz`); je Thema `leit` (höchstens eine API- und eine Browser-Klasse, Sollwert ≤ 90 s) und `zieht`; `kern.akzeptanz`; die Vorgabe `budget` ohne den gemessenen Aufschlag

## Abhaengigkeiten

- Themenordner der Fachlogik, des Hosts und der drei Testprojekte ([A00008](A00008-einheitstests.md), [A00009](A00009-integrationstests.md), [A00010](A00010-akzeptanztests.md)) — die Ordnerkonvention aus ADR-0009 ist ihre Grundlage

## Entscheidungen

- [ADR-0026: Gate höchstens 30 Minuten — Testauswahl nach Diff](../ADRs/0026-gate-hoechstens-30-minuten-testauswahl-nach-diff-themenzuordnung-fester-kern-zeitbudget-und-python-werkzeug.md) — Akzeptiert, 2026-11-30 (Entscheidungen 1, 2, 7)

## Offene Fragen

- Keine für den Entwurf; Leitklassen und Anfangsbelegung bestätigt der entwickler (ADR, Frage 4).

## Notizen / Quellen

Die Datei benennt Ausnahmen, nicht jede Klasse: ein Test gehört zu seinem Ordner. Durchsetzung: `pruefen` — jeder oberste Ordner der BL, des Hosts und der Testprojekte ist ein bekanntes Thema, Alias oder Hilfsordner; jede Datei in `wwwroot/` trifft eine ausdrückliche Regel; Leitklassen und `direkt`-Muster treffen mindestens eine Klasse. Jeder Fund, den erst der volle Lauf bringt, wird eine Kante oder ein `direkt` und ein Fall im Fallbuch.
