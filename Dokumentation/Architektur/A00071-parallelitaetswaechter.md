---
id: A00071
name: Parallelitätswächter
code: ParallelitaetTests
ebene: Komponente
eltern: A00008
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL.Tests/Architektur/ParallelitaetTests.cs
verwandt:
  - A00070
domaene: []
blackbox: "Architekturtest R7: liest den Quelltext der beiden parallelen Testprojekte und prüft drei Regeln."
---

# Parallelitätswächter

## Verantwortung

Der Parallelitätswächter macht das Gate rot, wenn eine Testdatei der parallelen Projekte veränderlichen statischen Zustand oder prozessweite Aufrufe ohne `[NonParallelizable]` enthält oder ein Projekt die Parallelität verliert.

## Schnittstellen

- eingehend: Testlauf von `KanbanE.BL.Tests` (Kern des Gates, Sekunden); liest die Quelldateien über die vorhandene `Quelltext`-Hilfe (`ArchitekturTests`, R1–R6)
- Regeln: R7a beide Projekte tragen `Parallelizable(ParallelScope.Fixtures)` und `LevelOfParallelism(`; R7b kein `static`-Feld ohne `readonly`/`const`, keine `static`-Eigenschaft mit `set`, kein `static readonly` mit veränderlichem Typ (`List<`, `Dictionary<`, `HashSet<`, `Queue<`, `Concurrent…`, `Random`); R7c prozessweite Aufrufe (`Environment.SetEnvironmentVariable`, `Console.SetOut/SetError/SetIn`, `Directory.SetCurrentDirectory`, `Environment.CurrentDirectory =`, `umask(`, `SelfLog.Enable`, `Log.Logger =`, `CultureInfo.DefaultThread…`, `CultureInfo.Current… =`, `AppContext.SetSwitch`) nur in Dateien mit `[NonParallelizable]`
- Ausnahmen stehen mit Grund in einer Liste im Test

## Abhaengigkeiten

- [A00008 Einheitstests](A00008-einheitstests.md) (geplant) — der Test liegt im Einheitsprojekt
- [A00070 Testparallelität](A00070-testparallelitaet.md) (geplant)

## Entscheidungen

- [ADR-0027: Testklassen parallel ausführen](../ADRs/0027-testklassen-parallel-ausfuehren-fixtures-ebene-grad-per-aufruf-ressourcenregeln-portvergabe-ausserhalb-des-kurzlebigen-bereichs-und-waechter-r7.md) — Akzeptiert, 2026-11-30 (Entscheidung 5)

## Offene Fragen

- Keine.

## Notizen / Quellen

Quelltext statt Bedeutung: ein prozessweiter Aufruf über eine Hilfsmethode in einer anderen Datei bleibt ungesehen; `[NonParallelizable]` irgendwo in der Datei genügt (grob). Gegenmaßnahme ist die Messung am vollen Lauf. Mutanten: ADR-0027, „Konsequenzen“.
