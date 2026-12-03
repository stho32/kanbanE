---
id: D00056
name: abgelöstes Kürzel
status: Aktiv
sprache: de
verwandt: [D00040, D00041, D00055]
gebiet: Zugang und Rechte
synonyme: [früheres Kürzel]
code: [dbo.Kuerzelregister, Kuerzelregisterwechsel.AbgeloestesKuerzelId]
---

# abgelöstes Kürzel

## Definition

Ein abgelöstes Kürzel ist ein früheres Personenkürzel, das durch einen bestätigten Wechsel ersetzt wurde. Es bleibt dauerhaft vergeben, auch gegenüber der bisherigen Person, wird aber an keinem Eingang mehr zur Person aufgelöst oder auf ihr neues Kürzel umgeleitet.

## ELI14

Wenn aus `pk` nun `pko` wird, läuft `pk` ins Leere und kann nie wieder vergeben werden.

## Bestandteile

- Im Kürzelregister steht jeder je vergebene Wert genau einmal, ob aktuell oder abgelöst. Die Registerzeile enthält eine eigene Id, den Kürzelwert, die `PersonId` und den Vergabezeitpunkt.
- Beim Wechsel werden der Ablösezeitpunkt und die Id des handelnden Benutzers in der bisherigen Registerzeile festgehalten. Bei einem Benutzer verweist das Wechselereignis über die Primärschlüssel auf die frühere und die neue Registerzeile.

## Beziehungen

- War ein aktuelles [Kürzel](D00041-kuerzel.md) genau einer [Person](D00040-person.md); die dokumentierte Zuordnung bleibt im Register erhalten.
- Die [Folgenwarnung](D00055-folgenwarnung.md) kündigt die dauerhafte Sperre vor der Bestätigung an.

## Wechselwirkungen

- Blockiert die erneute Vergabe beim Anlegen einer Person oder eines Benutzers sowie bei jedem weiteren Kürzelwechsel. Ein Eingang mit dem abgelösten Wert wird abgewiesen, nicht umgeleitet.

## Vorkommen in Anforderungen

- [R00052 Kürzel ändern mit Folgenwarnung](../../Anforderungen/R00052-kuerzel-aendern-mit-folgenwarnung.md)

## Notizen / Quellen

- Abgrenzung: Ein aktuelles Kürzel einer stillgelegten Person bleibt ebenfalls vergeben, ist dadurch aber nicht abgelöst. Das Kürzelregister ist weder ein Aliasverzeichnis für Eingaben noch das Anwendungsregister.
- Bestätigt: R00052, US-3, K4 und „Funktionale Anforderungen“; [PO #202](../../AI-Team/po-entscheidungen.md), 2026-12-03, Zeilen 161–164.
- Beobachtet: `0023_kuerzel_aenderbar.sql`, Zeilen 8–21 und 27–49, setzt die Nichtwiedervergabe mit `UNIQUE` in Binärkollation über alle vergebenen Werte um. `KuerzelwechselRepository.WechsleAsync` speichert im Benutzerereignis `altkuerzelId` und `neukuerzelId`.
- Oberfläche (de): „Dieses Kürzel ist bereits vergeben. Auch frühere Kürzel bleiben vergeben.“ Die Meldung beim Wechsel gilt für aktuell vergebene und für abgelöste Werte. Die Warnung sagt z. B.: „„pk“ wird nie wieder frei, auch nicht für „Prüfagent“.“
