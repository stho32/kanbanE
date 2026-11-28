---
id: A00008
name: Einheitstests
code: KanbanE.Einheitstests
ebene: Komponente
eltern: A00007
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Einheitstests/
verwandt: []
domaene: []
---

# Einheitstests

## Verantwortung

Die Einheitstests prüfen Operationen des Kerns ohne Datenbank, Uhr oder Netz.

## Schnittstellen

- eingehend: `dotnet test Source/KanbanE.Einheitstests --filter TestCategory=Einheit`
- ausgehend: der Kern mit eigenen Testimplementierungen seiner Provider (Zeit, Zufall, Datenzugriff als Attrappe)

## Abhaengigkeiten

- [A00004 Anwendung und Domäne](A00004-anwendung-und-domaene.md)

## Entscheidungen

- [ADR-0001: Solution-Schnitt und Test-Framework](../ADRs/0001-solution-schnitt-und-test-framework.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Keine.

## Notizen / Quellen

Handgeschriebene Testimplementierungen statt Mock-Bibliothek (Hausvorlage `dotnet-cli-tool`); NUnit 4.
