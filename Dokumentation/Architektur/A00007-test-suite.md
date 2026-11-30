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

- eingehend: `dotnet test Source/kanbanE.sln` (voller Lauf, Karte #174), im Gate mit dem Filter der Testauswahl ([A00067](A00067-testauswahl.md)), Filter je Ebene (`TestCategory`)
- ausgehend: das gestartete Programm, die Test-Datenbank und der Browser, soweit die Ebene sie braucht

## Abhaengigkeiten

- [A00008 Einheitstests](A00008-einheitstests.md) (geplant)
- [A00009 Integrationstests](A00009-integrationstests.md) (geplant)
- [A00010 Akzeptanztests](A00010-akzeptanztests.md) (geplant)
- [A00067 Testauswahl](A00067-testauswahl.md) (geplant) — wählt die Testklassen des Gates nach dem Diff
- [A00070 Testparallelität](A00070-testparallelitaet.md) (geplant) — Integration und Akzeptanz laufen klassenweise parallel
- [A00072 Laufmessung](A00072-laufmessung.md) (geplant) — misst Wanduhr, Gleichzeitigkeit und Last eines Laufs
- [A00074 Testdatenbank](A00074-testdatenbank.md) — je Test eine eigene Datenbank auf dem echten SQL Server
- [A00075 Datenbankvorlage](A00075-datenbankvorlage.md) (geplant) — Entwurf ab Schwelle, ADR-0028
- [A00076 Datenbankaufräumer](A00076-datenbankaufraeumer.md) (geplant)
- [A00078 Belegliste](A00078-belegliste.md) (geplant) — weist je Ausdünnung von Browser-Varianten nach, dass kein Kriterium seine Probe verliert

## Entscheidungen

- [ADR-0001: Solution-Schnitt und Test-Framework](../ADRs/0001-solution-schnitt-und-test-framework.md) — teilweise ersetzt durch ADR-0009, 2026-11-28 (NUnit 4 und die drei Ebenen gelten)
- [ADR-0009: Solution nach Hausvorlage, Fachlogik nach Topics](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md) — Akzeptiert, 2026-11-28
- [ADR-0026: Gate höchstens 30 Minuten — Testauswahl nach Diff](../ADRs/0026-gate-hoechstens-30-minuten-testauswahl-nach-diff-themenzuordnung-fester-kern-zeitbudget-und-python-werkzeug.md) — Akzeptiert, 2026-11-30
- [ADR-0027: Testklassen parallel ausführen](../ADRs/0027-testklassen-parallel-ausfuehren-fixtures-ebene-grad-per-aufruf-ressourcenregeln-portvergabe-ausserhalb-des-kurzlebigen-bereichs-und-waechter-r7.md) — Akzeptiert, 2026-11-30 (Entscheidungen 1–7)
- [ADR-0028: Testdatenbank — Pool vor dem Löschen leeren, Vorlage per Restore erst ab Schwelle, echter Weg für Migrationen und Start, Aufräumen je Lauf](../ADRs/0028-testdatenbank-pool-vor-dem-loeschen-leeren-vorlage-per-restore-erst-ab-schwelle-echter-weg-fuer-migrationen-und-start-aufraeumen-je-lauf.md) — Akzeptiert, 2026-11-30
- [ADR-0029: Browser-Varianten ausdünnen](../ADRs/0029-browser-varianten-ausduennen-aequivalenzklassen-mit-mitgliedsfaellen-spiegelfaelle-je-rolle-belegliste-mit-mutant-reihenfolge-nach-ersparnis-und-grenze.md) — Vorgeschlagen, 2026-11-30

## Offene Fragen

- Keine.

## Notizen / Quellen

Ebenen nach Skill `test-pyramide` und Leitplanke 10: viel Einheit, Integration gegen echte Infrastruktur, Akzeptanz über den echten Einstieg. Jeder Test muss rot werden können (Skill `test-ehrlichkeit`); Coverage wird über die ganze Solution gemessen, nie je Projekt.

Testprojekte heißen wie das geprüfte Projekt plus Ebene, und ihre Ordner spiegeln die Topics der Fachlogik ([ADR-0009](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md)): `KanbanE.BL.Tests/Instanz/`, `KanbanE.BL.IntegrationTests/Migrationen/`, `KanbanE.AcceptanceTests/Testfaelle/`. `KanbanE.Tools` ist kein Testprojekt und nicht Teil der Suite ([A00020](A00020-werkzeuge.md)).

Gate-Zeit (ADR-0026, Aspekt [X00008](Aspekte/X00008-gate-zeit-und-testauswahl.md)): heute rund 100 Minuten Testzeit, 87 Minuten Wanduhr (Einheit 11 s, Integration 13 Minuten, Akzeptanz 87 Minuten, davon 70 % im Browser); das Gate fährt höchstens 30 Minuten nach Diff-Auswahl, der volle Lauf bleibt eigener Lauf. Neue Themenordner und neue `wwwroot`-Dateien brauchen eine Zuordnung ([A00068](A00068-zuordnung.md)), sonst wird `pruefen` rot.

Parallelität (ADR-0027, Aspekt [X00009](Aspekte/X00009-parallele-testausfuehrung.md)): Integration und Akzeptanz laufen klassenweise parallel, Vorgabe 2 Worker, im Aufruf `-- NUnit.NumberOfTestWorkers=<n>` (Tag 3, Nacht 2); gemessen: Integration 273 s statt 792 s bei 3 Workern, Akzeptanz mit vier Browserklassen Beschleunigung 2,6. Die Karte #170 zielt auf höchstens 45 Minuten Akzeptanz am Tag.
