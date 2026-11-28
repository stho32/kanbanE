---
id: A00007
name: Test-Suite
code: kanbanE.sln
ebene: Container
eltern: A00001
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Einheitstests/
  - Source/KanbanE.Integrationstests/
  - Source/KanbanE.Akzeptanztests/
verwandt: []
domaene: []
---

# Test-Suite

## Verantwortung

Die Test-Suite führt die drei Ebenen der Solution aus, jede gegen die Wirklichkeit ihrer Umgebung.

## Schnittstellen

- eingehend: `dotnet test Source/kanbanE.sln` (Gate), Filter je Ebene (`TestCategory`)
- ausgehend: das gestartete Programm, die Test-Datenbank und der Browser, soweit die Ebene sie braucht

## Abhaengigkeiten

- [A00008 Einheitstests](A00008-einheitstests.md) (geplant)
- [A00009 Integrationstests](A00009-integrationstests.md) (geplant)
- [A00010 Akzeptanztests](A00010-akzeptanztests.md) (geplant)

## Entscheidungen

- [ADR-0001: Solution-Schnitt und Test-Framework](../ADRs/0001-solution-schnitt-und-test-framework.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Keine.

## Notizen / Quellen

Ebenen nach Skill `test-pyramide` und Leitplanke 10: viel Einheit, Integration gegen echte Infrastruktur, Akzeptanz über den echten Einstieg. Jeder Test muss rot werden können (Skill `test-ehrlichkeit`); Coverage wird über die ganze Solution gemessen, nie je Projekt.
