---
id: A00010
name: Akzeptanztests
code: KanbanE.Akzeptanztests
ebene: Komponente
eltern: A00007
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Akzeptanztests/
verwandt: []
domaene: []
---

# Akzeptanztests

## Verantwortung

Die Akzeptanztests prüfen jeden Testfall der Fachsprache gegen das gestartete Programm über genau einen Treiber.

## Schnittstellen

- eingehend: `dotnet test Source/KanbanE.Akzeptanztests --filter TestCategory=Akzeptanz`
- eingehend: derselbe Testfall mit `ApiTreiber` und mit `BrowserTreiber`, wo Oberfläche und API denselben Ablauf bieten
- ausgehend: das echte Programm als Kindprozess auf freiem Port mit eigener Test-Datenbank

## Abhaengigkeiten

- [A00011 Testfälle in Fachsprache](A00011-testfaelle-in-fachsprache.md) (geplant)
- [A00012 Testsprache](A00012-testsprache.md) (geplant)
- [A00013 Treiber](A00013-treiber.md) (geplant)
- [A00014 Testumgebung](A00014-testumgebung.md) (geplant)
- [A00002 kanbanE-Programm](A00002-kanbane-programm.md)

## Entscheidungen

- [ADR-0001: Solution-Schnitt und Test-Framework](../ADRs/0001-solution-schnitt-und-test-framework.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Keine für I0001.

## Notizen / Quellen

Vier Schichten der Leitplanke 10: Testfall (Fachsprache), Testsprache/DSL, Treiber, echtes Programm. Selektoren, URLs und Statuscodes stehen **nur** im Treiber. Erster Testfall des Projekts: I0001 „Gerüst: Programm starten" — leere Test-Datenbank, Konfiguration mit freiem Port, Migrationen vor der ersten Anfrage, `GET /api/instanz` mit Adresse und Version, `GET /` liefert die Oberfläche, kein Browserfenster.
