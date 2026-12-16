---
id: R00159
status: In Arbeit
datum: 2026-12-16
ursprung: Bug-Report
ursprungslauf: R00150
---

# R00159: Eine Schreibzeit beim Anlegen

## Beschreibung

Beim Anlegen liest der Server die Uhr zweimal. Wechselt dazwischen der Tag, setzt `due:heute` die Fälligkeit einen Tag zu spät. Wie in ADR-0074 Punkt 6 gilt eine einzige Schreibzeit, auch für den Serverkalendertag nach ADR-0104 Entscheidung 4.

Zahlt ein auf: [Vision](R00000-vision.md) — vollständiges Archiv mit unveränderlicher Historie.

### Domänenbezug
[Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md), [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md), [Nachtragen](../Dokumentation/Domaenenwissen/D00017-nachtragen.md)

## User Stories

### US-1
**Fälligkeit am Tag der Schreibzeit**

Als Board-Administratorin möchte ich beim Nachtragen „heute“ auf die Schreibzeit beziehen, damit die Aufgabe auch um Mitternacht am richtigen Tag fällig ist.

- **Gegeben** in New York ist es am 15.12.2026 23:59:59, die Uhr geht pro Abruf eine Sekunde weiter.
- **Wenn** mi „Abgabe due:heute“ mit Schnelleingabe und einem einen Monat zurückliegenden Zeitpunkt anlegt,
- **Dann** ist die Aufgabe am 15.12.2026 fällig und die Meldung trägt die Schreibzeit 16.12.2026 04:59:59 UTC neben dem früheren fachlichen Zeitpunkt.

## Ursachenanalyse

### Root Cause
Seit `61330e77` fragt `AufgabeAnlegen.cs` (Stand `a919760f`, Zeilen 60 und 253) nach der Nachtragsentscheidung über `Serverkalendertag.Heute()` nochmals die Uhr, sogar ohne Schnelleingabe. Ereignis und Strom nutzen schon dieselbe Schreibzeit. Der Nachtragstest (R00113) zählt die Zugriffe, gehört aber zum Thema Ereignisse statt Aufgaben.

### Betroffene Komponenten
Aufgabenanlage, Serverkalendertag und Testauswahl.

## Lösungsvorschlag

### Langfristige Lösung
Den Tag in der Serverzone aus `GeschriebenAm` ableiten, nur bei Schnelleingabe. Die Vorschau bleibt eine eigene Anfrage.

### Alternative Ansätze
Nur die zweite Lesung in die Schnelleingabe zu verschieben ließe den Tageswechsel offen. Eine zwischenspeichernde Uhr führte unnötigen Zustand ein.

## Test-Strategie

### Reproduktion und Regression
`NachtragenAnlegenTests.Wenn_eine_Aktion_laeuft_dann_fragt_sie_die_Uhr_genau_einmal` unverändert gegen SQL Server; zusätzlich US-1 über den Interactor mit gestellter Uhr und Rücklesen der Fälligkeit. Keine Extraktion nötig. Vertragstest für die Auswahl bei einer Sekunde Budget.

## Akzeptanzkriterien
- [ ] Beim Anlegen mit Nachtrag ohne Schnelleingabe wird die Uhr genau einmal gelesen.
- [ ] In US-1 bleibt der 15.12. fällig; ein Abruf, Schreibzeit und fachlicher Zeitpunkt wie angegeben.
- [x] Bei Änderungen am Anlegen bleibt die Nachtragsprobe auch unter Budgetdruck gewählt.

## Implementierungshinweise
Die bereits entschiedene Zeitangabe gilt auch bei Wiederholung nach einem Schlüsselkonflikt. Keine Änderung an Schema oder API.

## Offene Fragen
Keine.

## Warum löst diese Anforderung das Problem?
Zwei Abrufe können verschiedene Tage ergeben. Die Schreibzeit liegt beim Auflösen der Datumswörter bereits vor. Ihre Umrechnung in die Serverzone braucht keine weitere Zeitmessung. So ändert die Laufzeit der Transaktion die Fälligkeit nicht.

## Notizen
Befund #326 aus dem Gate von #47. Die Auswahl muss die themenübergreifende Abhängigkeit auch ohne Änderung der Testdatei kennen.
