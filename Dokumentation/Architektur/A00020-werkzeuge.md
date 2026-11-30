---
id: A00020
name: Werkzeuge
code: KanbanE.Tools
ebene: Container
eltern: A00001
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Tools/
verwandt: []
domaene: []
blackbox: "Ein Program.cs, das seine Argumente an Microsoft.Playwright.Program.Main weiterreicht; keine eigene Fachlichkeit, die zu verfeinern wäre."
---

# Werkzeuge

## Verantwortung

Das Werkzeug installiert die Playwright-Browser für die Akzeptanztests, ohne dass `pwsh` vorhanden sein muss.

## Schnittstellen

- eingehend: Kommandozeile, z. B. `dotnet run --project Source/KanbanE.Tools -- install chromium`
- ausgehend: `Microsoft.Playwright.Program.Main` mit denselben Argumenten
- ausgehend: der Browserordner aus `PLAYWRIGHT_BROWSERS_PATH` (außerhalb des Repositories)
- eingehend (geplant): `dotnet run --project Source/KanbanE.Tools -- lizenzen [--pruefen]` — schreibt `wwwroot/LIZENZEN.md` bzw. vergleicht ([A00065 Lizenzgenerator](A00065-lizenzgenerator.md))

## Abhaengigkeiten

- Extern: NuGet-Paket `Microsoft.Playwright` (Startprogramm), Browserordner
- [A00065 Lizenzgenerator](A00065-lizenzgenerator.md) (geplant)

## Entscheidungen

- [ADR-0001: Solution-Schnitt und Test-Framework](../ADRs/0001-solution-schnitt-und-test-framework.md) — teilweise ersetzt durch ADR-0009, 2026-11-28 (der Weg über `Microsoft.Playwright.Program.Main` gilt)
- [ADR-0009: Solution nach Hausvorlage, Fachlogik nach Topics](../ADRs/0009-solution-nach-hausvorlage-bl-nach-topics.md) — Akzeptiert, 2026-11-28 (Projektname `KanbanE.Tools`)
- [ADR-0025: Lizenzhinweise mitliefern](../ADRs/0025-lizenzhinweise-mitliefern-erzeugte-datei-im-programm-utf-8-antwort-und-abdeckungspruefung-aus-der-programmbeschreibung.md) — Akzeptiert, 2026-11-30 (zweiter Befehl `lizenzen`)

## Offene Fragen

- Keine für I0001.

## Notizen / Quellen

Eigener Container, weil das Programm eigenständig startbar ist und nichts mit dem laufenden kanbanE-Prozess teilt. Spätere Wartungsläufe bekommen hier ihren Ort; der erste ist `lizenzen` (I0165, ADR-0025) — der Container ist damit kein reiner Weiterreicher mehr, das `blackbox`-Feld gilt bis zur Umsetzung. Kein Testprojekt referenziert ihn.
