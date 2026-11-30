---
id: A00070
name: Testparallelität
code: GlobalUsings.cs
ebene: Komponente
eltern: A00007
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.AcceptanceTests/GlobalUsings.cs
  - Source/KanbanE.BL.IntegrationTests/GlobalUsings.cs
verwandt:
  - A00009
  - A00010
domaene: []
blackbox: "Zwei Assembly-Attribute je Testprojekt und die Regel, welche Klassen nicht parallel laufen."
---

# Testparallelität

## Verantwortung

Die Testparallelität lässt die Testklassen der Integrations- und der Akzeptanzstufe gleichzeitig laufen, mit einer sicheren Vorgabe für die Zahl der Worker und einer Umschaltung je Aufruf.

## Schnittstellen

- eingehend: `[assembly: Parallelizable(ParallelScope.Fixtures)]` und `[assembly: LevelOfParallelism(2)]` in der `GlobalUsings.cs` von `KanbanE.BL.IntegrationTests` und `KanbanE.AcceptanceTests`; `KanbanE.BL.Tests` bleibt seriell
- eingehend: der Aufruf `dotnet test … -- NUnit.NumberOfTestWorkers=<n>` überschreibt die Vorgabe (Tag 3, Nacht 2, Eingrenzen 1)
- ausgehend: `[NonParallelizable]` (Klasse oder Methode, mit Grund) an Tests, die den ganzen Prozess verändern; NUnit führt sie allein nach dem parallelen Teil aus

## Abhaengigkeiten

- [A00009 Integrationstests](A00009-integrationstests.md) (geplant), [A00010 Akzeptanztests](A00010-akzeptanztests.md) (geplant)
- [A00073 Portvergabe](A00073-portvergabe.md) (geplant) — jeder Test bekommt seinen Port
- [A00071 Parallelitätswächter](A00071-parallelitaetswaechter.md) (geplant) — wacht über die Regeln

## Entscheidungen

- [ADR-0027: Testklassen parallel ausführen](../ADRs/0027-testklassen-parallel-ausfuehren-fixtures-ebene-grad-per-aufruf-ressourcenregeln-portvergabe-ausserhalb-des-kurzlebigen-bereichs-und-waechter-r7.md) — Akzeptiert, 2026-11-30 (Entscheidungen 1–3)

## Offene Fragen

- Keine; `Children` für die drei größten Akzeptanzklassen hängt an der Messung des vollen Laufs (ADR-0027, Entscheidung 1).

## Notizen / Quellen

Gemessen (ADR-0027): Integration 229 Tests, 3 Worker: 273 s statt 792 s; Akzeptanz, vier Browserklassen, 3 Worker: 162 s, Gleichzeitigkeit 3; `ProgrammquelleTests` läuft als letzte, allein. Nicht parallel heute: `ProgrammquelleTests` (Umgebungsvariable `KANBANE_PROGRAMM`), die `umask`-Methode in `ZertifikatsablageTests`, `ProtokollaufbauTests` (Konsole, SelfLog — neu); Σ ≈ 0,2 % der Testzeit, Grenze 5 %. `Browserpfad` setzt `PLAYWRIGHT_BROWSERS_PATH` einmal in einem `[ModuleInitializer]`.
