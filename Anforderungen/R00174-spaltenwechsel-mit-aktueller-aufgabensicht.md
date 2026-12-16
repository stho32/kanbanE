---
id: R00174
status: Neu
datum: 2026-12-16
ursprung: Bug-Report
ursprungslauf: R00157
---

# R00174: Spaltenwechsel mit aktueller Aufgabensicht lesen

## Beschreibung

Seit #128 scheitert `GET /api/boards/{slug}/spaltenwechsel` bei einer nicht leeren Seite mit 500 statt 200. Befund #332 zu I0043 im Merge-Gate auf 3fcce013.

Zahlt ein auf: [Vision](R00000-vision.md) — unveränderliche Historie über die gemeinsame API lesen.

## User Stories

### US-1: Wechsel auf einem sichtbaren Board lesen

Als Administratorin möchte ich die Wechsel auf „Personal“ lesen, damit ich den Verlauf einer Aufgabe nachvollziehen kann.

- **Gegeben** auf „Personal“ liegt eine Aufgabe mit einem Zugang, `mi` sieht das Board und `jb` nicht.
- **Wenn** beide die Spaltenwechsel lesen,
- **Dann** bekommt `mi` 200 mit der sichtbaren Aufgabe und `jb` dieselbe 404 wie für ein unbekanntes Board.

## Ursachenanalyse

`AufgabenangabenRepository.cs:20` übergibt die Spalte `a.Id` an `Aufgabensichtbarkeit.IstSichtbar`. Seit 8fc50154 ergänzt das Prädikat selbst `.Id` und greift auch auf `.AngelegtVonBenutzerId` zu. SQL Server verwirft `a.Id.Id` schon beim Binden (258: `Cannot call methods on uniqueidentifier.`). Eine leere Seite überspringt die Auflösung.

## Lösungsvorschlag

Wie beim Einzelweg den Zeilenalias `a` übergeben. Weder ein Index noch eine Neukompilierung kann einen ungültigen Spaltenzugriff beheben. Eine eigene Sichtregel für die Historie würde von R00172 abweichen können.

## Test-Strategie

Den Mengenleser gegen die SQL-Testwelt `Ohneboardlagen` prüfen, einschließlich Entzug, Archiv und gelöschter Boards. Ein Stringvergleich im Unit-Test würde die SQL-Bindung nicht prüfen. Über die API die unveränderten drei Klassen der Abnahme fahren.

## Akzeptanzkriterien

- [x] Die Historie löst je Leser genau die laut Wahrheitstabelle sichtbaren Aufgaben auf.
- [ ] US-1 gelingt; die sechs Fehler in `NurSichtbaresTests`, `LesewegeDesSuperadminTests` und `BeschreibungspruefungTests` treten im ungekürzten Lauf nicht mehr auf.
- [x] Fristen und Zugriffsregeln bleiben unverändert.

## Warum löst diese Anforderung das Problem?

Mit dem Alias kann SQL Server beide Spalten der Aufgabenzeile binden. Die Historie verwendet wieder dieselbe Sichtprüfung wie der Einzelweg.
