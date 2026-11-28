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
  - Source/KanbanE.BL.Tests/
  - Source/KanbanE.BL.IntegrationTests/
  - Source/KanbanE.AcceptanceTests/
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

- [ADR-0001: Solution-Schnitt und Test-Framework](../ADRs/0001-solution-schnitt-und-test-framework.md) — teilweise ersetzt durch ADR-0009, 2026-11-28 (NUnit 4 und die drei Ebenen gelten)
- [ADR-0009: Solution nach Hausvorlage, Fachlogik nach Topics](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Keine.

## Notizen / Quellen

Ebenen nach Skill `test-pyramide` und Leitplanke 10: viel Einheit, Integration gegen echte Infrastruktur, Akzeptanz über den echten Einstieg. Jeder Test muss rot werden können (Skill `test-ehrlichkeit`); Coverage wird über die ganze Solution gemessen, nie je Projekt.

Testprojekte heißen wie das geprüfte Projekt plus Ebene, und ihre Ordner spiegeln die Topics der Fachlogik ([ADR-0009](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md)): `KanbanE.BL.Tests/Instanz/`, `KanbanE.BL.IntegrationTests/Migrationen/`, `KanbanE.AcceptanceTests/Testfaelle/`. `KanbanE.Tools` ist kein Testprojekt und nicht Teil der Suite ([A00020](A00020-werkzeuge.md)).
