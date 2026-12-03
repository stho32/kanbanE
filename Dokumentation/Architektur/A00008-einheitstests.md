---
id: A00008
name: Einheitstests
code: KanbanE.BL.Tests
ebene: Komponente
eltern: A00007
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL.Tests/
verwandt: []
domaene: []
---

# Einheitstests

## Verantwortung

Die Einheitstests prüfen die Operationen der Fachlogik ohne Datenbank, Uhr oder Netz.

## Schnittstellen

- eingehend: `dotnet test Source/KanbanE.BL.Tests --filter TestCategory=Einheit`
- ausgehend: die Topics der Fachlogik mit eigenen Testimplementierungen ihrer API- und Provider-Interfaces (Zeit, Zufall, Datei, Datenzugriff als Attrappe)
- ausgehend: im Architekturtest `Source/kanbanE.sln` und der Ordnerbaum der Fachlogik, gelesen über eine API-Klasse

## Abhaengigkeiten

- [A00004 Anwendung und Domäne](A00004-anwendung-und-domaene.md)
- [A00071 Parallelitätswächter](A00071-parallelitaetswaechter.md) (geplant) — Architekturtest R7 über die parallelen Testprojekte

## Entscheidungen

- [ADR-0001: Solution-Schnitt und Test-Framework](../ADRs/0001-solution-schnitt-und-test-framework.md) — teilweise ersetzt durch ADR-0009, 2026-11-28
- [ADR-0009: Solution nach Hausvorlage, Fachlogik nach Topics](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md) — Akzeptiert, 2026-11-28
- [ADR-0054: Zyklenfreiheit in allen Topics — Verweise nur über Typen auf oberster Ebene, R6 mit Ringsuche](../ADRs/0054-zyklenfreiheit-in-allen-topics-herkunft-im-lesen-als-eigener-lesewert-verweise-nur-ueber-typen-auf-oberster-ebene-vor-adr-0053.md) — Akzeptiert, 2026-12-03

## Offene Fragen

- Keine.

## Notizen / Quellen

Handgeschriebene Testimplementierungen statt Mock-Bibliothek (Hausvorlage `dotnet-cli-tool`; C18); NUnit 4. Ordner je Topic: `Instanz/`, `Konfiguration/`, `Zertifikate/` …; daneben `Architektur/` mit dem Architekturtest.

Der Architekturtest trägt die Regeln, die die Projektgrenze aus ADR-0001 nicht mehr erzwingt ([ADR-0009](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md)): **R1** Solution nennt genau die sechs Projekte; **R2** `KanbanE.BL` referenziert kein anderes Projekt und kein `Microsoft.AspNetCore.*`, kein Testprojekt referenziert `KanbanE.Web` als Assembly (ein Bauerzeug-Verweis `ReferenceOutputAssembly="false"` ist erlaubt); **R3** die obersten Ordner der Fachlogik heißen nicht `Operations`, `Integrations`, `Models`, `Interfaces`, `Common`, `Shared`, `Helpers`, `Utils`, `Services`, `Extensions`, `Dtos`; **R4** ein Typ mit `Microsoft.Data.SqlClient` liegt im Topic `Datenzugriff` oder `Migrationen` oder ist ein `Repository`-Typ eines Fachthemas; **R5** jeder oberste Ordner der Testprojekte (außer `Testhilfen`, `Architektur`) hat einen gleichnamigen Topic-Ordner in der Fachlogik; **R6** kein Topic und keine Komponente eines Topics erreicht sich über eine Kette von Verweisen selbst (Ringsuche über alle obersten Ordner; als Verweis zählen nur Typen auf oberster Ebene, [ADR-0054](../ADRs/0054-zyklenfreiheit-in-allen-topics-herkunft-im-lesen-als-eigener-lesewert-verweise-nur-ueber-typen-auf-oberster-ebene-vor-adr-0053.md)).
