# ADR-0001: Solution-Schnitt und Test-Framework

**Status**: Teilweise ersetzt durch ADR-0009
**Datum**: 2026-11-28
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber)
**Kontext-Anforderung**: — (aus Vision und WBS I0001; das Gerüst ist die erste Karte)
**Erprobt durch**: Probe 2026-11-28 — `dotnet new nunit` (net10.0) grün (`Bestanden! … gesamt: 1`), `Microsoft.Playwright` 1.65.1 startet Chromium headless auf .NET 10 ohne `pwsh` (Weg über `Microsoft.Playwright.Program.Main`, Titel einer `data:`-Seite gelesen); Ablage `~/.cache/software-factory/kanbanE/target-1-arch/probe-*`
**Teilweise abgelöst**: [ADR-0009](0009-solution-nach-hausvorlage-bl-nach-topics.md) ersetzt den Projekt-Schnitt (Option A) und die Ablage unter `Source/`; Test-Framework NUnit 4, die vier Schichten der Akzeptanztests und die Test-Datenbank-Regeln gelten unverändert

## Kontext

kanbanE ist ein Prozess, der Oberfläche und REST-API ausliefert, mit SQL Server als Speicher (Vision Leitplanken 1 und 2) und Akzeptanztests in einem eigenen Projekt mit vier Schichten (Leitplanke 10). Es gibt noch keinen Code; I0001 legt das Gerüst an. Die Hausvorlage für .NET-Werkzeuge (`~/.claude/app-architectures/dotnet-cli-tool/`) schichtet Einstieg, Fachlogik und Tests und legt NUnit als Test-Framework fest; eine Vorlage für Web-APIs fehlt, ihre Regeln (IOSP, Provider, parametrisiertes SQL, keine Ausnahmen über Schichtgrenzen) gelten trotzdem.

## Optionen

### Option A: Sieben Projekte, geschichtet, Themenordner im Kern
`KanbanE.Host` (ASP.NET Core, Endpunkte, eingebettete Dateien, Start), `KanbanE.Kern` (Interactors und Fachregeln, ein Projekt, innen Themenordner), `KanbanE.Datenzugriff` (SQL, Repositories, Migrationen), `KanbanE.Einheitstests`, `KanbanE.Integrationstests`, `KanbanE.Akzeptanztests`, dazu das kleine Konsolenprogramm `KanbanE.Werkzeuge` (Browser-Installation, spätere Wartungsläufe).

- Vorteile: Abhängigkeitsrichtung erzwingbar (Host → Kern → Datenzugriff); Kern ohne Infrastruktur testbar; AT-Projekt getrennt wartbar; deckt Leitplanke 10 wörtlich ab; nah an der Hausvorlage.
- Nachteile: sieben Projektdateien statt einer; der Kern wird groß und muss über Themenordner geschnitten werden.

### Option B: Ein Web-Projekt mit Ordnern, zwei Testprojekte
Alles in `KanbanE.Web`, Tests für Einheit+Integration zusammen, Akzeptanztests daneben.

- Vorteile: kleinster Aufwand, ein Projekt zu pflegen.
- Nachteile: der Kern lässt sich nicht ohne Web-Abhängigkeiten bauen und testen; Fachlogik und Endpunkte können sich vermischen; Leitplanke 10 verlangt getrennte Ebenen.

### Option C: Modulprojekte je Bounded Context
Je Fachkontext (Boards, Aufgaben, Rechte, Berichte) ein Projekt, dazu Host und Datenzugriff.

- Vorteile: harte Modulgrenzen, gut bei vielen Teams und langer Lebensdauer.
- Nachteile: vor dem ersten Slice geraten; 166 Interactions kennen ihre Grenzen noch nicht; jede neue Grenze kostet ein Projekt und eine Referenz.

### Test-Framework
NUnit 4 (Hausstil, Vorlage), Browser-Treiber `Microsoft.Playwright.NUnit`, API-Treiber `HttpClient`; kein xUnit, kein MSTest.

## Entscheidung

**Gewählt: Option A**, Test-Framework **NUnit 4**.

Die Schichtung ist die kleinste Form, die die Abhängigkeitsrichtung und die vier Testebenen der Leitplanke 10 trägt, ohne Modulgrenzen zu erfinden, die noch niemand belegen kann. Der Kern bleibt ein Projekt mit Themenordnern (Skill `csharp-stil`, IOSP); wird ein Thema nachweislich unabhängig (eigene Daten, eigene Regeln), kann es als Projekt herausgezogen werden — der Schnitt ändert sich dabei nicht, nur die Projektdatei.

Bewusst in Kauf genommen: Der Kern wird über die 166 Interactions groß; die Themenordnung muss der Entwickler je Slice halten, sonst entsteht ein Sammelprojekt. Und: sechs Projektdateien sind mehr Pflege als eine.

## Konsequenzen

**Positiv:**
- Ein Architekturtest kann später prüfen, dass `KanbanE.Kern` nicht auf `KanbanE.Host` und `KanbanE.Datenzugriff` nicht auf `KanbanE.Host` verweist.
- Akzeptanztests können das echte Programm starten, ohne die Testlogik im Web-Projekt zu tragen.

**Negativ / Inkauf zu nehmen:**
- Mehr Projektdateien; Änderungen an einem Ablauf berühren in der Regel Kern + Datenzugriff + Host (drei Stellen, dafür mit klarer Richtung).

**Festlegungen, die dazugehören:**
- Ablage: `Source/kanbanE.sln`, darunter `Source/KanbanE.Host/`, `Source/KanbanE.Kern/`, `Source/KanbanE.Datenzugriff/`, `Source/KanbanE.Einheitstests/`, `Source/KanbanE.Integrationstests/`, `Source/KanbanE.Akzeptanztests/`, `Source/KanbanE.Werkzeuge/`. `TargetFramework net10.0`, `Nullable enable`, `TreatWarningsAsErrors` in jeder Projektdatei.
- Pakete der Testprojekte nach Hausreferenz (`Common/snippets/nunit4-testprojekt.csproj.md`): `Microsoft.NET.Test.Sdk`, `NUnit`, `NUnit3TestAdapter`, `NUnit.Analyzers`, `coverlet.collector`. Erprobt ist die Kombination des SDK-Templates (NUnit 4.3.2 / Adapter 5.0.0 / Test.Sdk 17.14.0); die neuere Hausreferenz (4.4.0 / 6.0.0 / 18.0.1) erst nach einer grünen Probe heben.
- Akzeptanztests sind ein eigenes Projekt mit vier Ordnern als Schichten: `Testfaelle/` (Szenarien in Fachsprache, ein Test je Interaction-Kriterium, derselbe Testfall nimmt einen Treiber als Parameter), `Testsprache/` (DSL: `Gegeben…`, `Wenn…`, `Dann…`, board- und kartenbezogene Bausteine), `Treiber/` (Schnittstelle `ITreiber`, Umsetzungen `ApiTreiber` und `BrowserTreiber`; URLs, Selektoren, Statuscodes und JSON-Formen **nur hier**), `Testumgebung/` (freier Port, Konfiguration schreiben, Programm starten und warten, Test-Datenbank anlegen und löschen).
- Echtes Programm: Die Testumgebung startet `KanbanE.Host` als Kindprozess (`dotnet <pfad>/KanbanE.Host.dll --konfiguration <temporär>`), wartet auf `GET /api/instanz`, beendet ihn im Teardown. Kein `WebApplicationFactory` — der Test soll Start, Migrationen und Konfiguration mitprüfen.
- Test-Datenbank: Name `kanbanE_Test_<guid>`, angelegt über `master` vor dem Start, im Teardown `ALTER DATABASE … SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE`. `kanbanE_Demo` wird nie angefasst.
- Browser headless; `PLAYWRIGHT_BROWSERS_PATH` zeigt auf einen Ordner der Laufumgebung, nicht ins Repository.
- Browser installieren ohne `pwsh` (auf dem Rechner nicht vorhanden, damit ist das mitgelieferte `playwright.ps1` nicht nutzbar): `KanbanE.Werkzeuge` reicht seine Argumente an `Microsoft.Playwright.Program.Main` weiter; `dotnet run --project Source/KanbanE.Werkzeuge -- install chromium`. In der Probe 2026-11-28 so gelaufen.
- Lizenz MIT wie kanbanD (Vision Leitplanke 14): `LICENSE` und der Lizenzhinweis für übernommene Oberflächenteile (`LIZENZEN.md`) kommen mit dem Gerüst; die Oberfläche I0165 liefert sie später mit aus.

## Quellen / Bezuege

- Vision `Anforderungen/R00000-vision.md`, Leitplanken 1, 2, 10, 14; WBS `Dokumentation/Planung/kanbane.md`, I0001
- `~/.claude/app-architectures/dotnet-cli-tool/ARCHITECTURE.md` (Schichtung, NUnit, Provider, keine Ausnahmen über Schichtgrenzen)
- `~/.claude/app-architectures/Common/snippets/nunit4-testprojekt.csproj.md`
- Verwandt: [ADR-0003](0003-oberflaeche-eingebettet.md) (Oberfläche im Host), [ADR-0006](0006-logging-mit-serilog.md)
