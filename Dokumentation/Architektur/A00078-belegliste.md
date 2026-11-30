---
id: A00078
name: Belegliste
code: ""
ebene: Komponente
eltern: A00007
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Dokumentation/Tests/
verwandt:
  - A00077
domaene: []
blackbox: "Ein Dokument je Karte mit einer Tabelle; es hat keine Struktur im Code, geprüft wird es im Review und gegen das TRX des Gate-Laufs."
---

# Belegliste

## Verantwortung

Die Belegliste weist je Ausdünnung von Browser-Varianten nach, dass kein betroffenes Akzeptanzkriterium seine Probe verliert.

## Schnittstellen

- eingehend: der testability-consultant erstellt sie je Klasse vor dem Umbau, der entwickler schreibt die Spalten „nachher“ und „Mutant“ mit dem Umbau fort und committet sie mit ihm unter `Dokumentation/Tests/Belegliste-<Karte>.md`; der code-reviewer prüft sie
- ausgehend: Zeilen mit Kriterium (Anforderung, Zeile), Test vorher (voller Name, Ebene), Test nachher (Name, Ebene), Mutant (Datei, Änderung), Ergebnis des Mutanten nachher (rot an welchem Test), Fälle und Sekunden vorher/nachher, Art (Vertreter, Mitglied, Spiegel, gestrichen, nach unten verschoben)
- Prüfung: jeder Test der Spalte „nachher“ kommt im TRX des Gate-Laufs vor und ist bestanden; Mutanten laufen nur auf committetem Stand in einer eigenen Kopie

## Abhaengigkeiten

- [A00007 Test-Suite](A00007-test-suite.md)
- [A00077 Variantenraster](A00077-variantenraster.md) (geplant) — liefert die Fallarten, die die Liste je Klasse benennt
- [A00067 Testauswahl](A00067-testauswahl.md) (geplant) — `lernen` schreibt die Zeit „nachher“ fort

## Entscheidungen

- [ADR-0029: Browser-Varianten ausdünnen](../ADRs/0029-browser-varianten-ausduennen-aequivalenzklassen-mit-mitgliedsfaellen-spiegelfaelle-je-rolle-belegliste-mit-mutant-reihenfolge-nach-ersparnis-und-grenze.md) — Vorgeschlagen, 2026-11-30 (Entscheidung 3)

## Offene Fragen

- Keine.

## Notizen / Quellen

Der Ordner `Dokumentation/Tests/` ist neu; er gehört keiner Befehlsfamilie und wird vom Entwickler beschrieben. Anlass ist die Abnahme der Karte #172 („Liste Kriterium → Test vor und nach“). Eine maschinelle Prüfung (alle Namen der Spalte „nachher“ im TRX) ist als Vorschlag im Bericht der Karte genannt; ohne sie ist der Review-Punkt die Durchsetzung.
