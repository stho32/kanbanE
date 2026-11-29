---
id: D00023
name: Protokoll
status: Aktiv
sprache: de
verwandt: [D00015, D00019, D00024, D00025]
gebiet: Betrieb/Protokollierung
code: [Protokollaufbau, log-ordner, log-stufe]
---

# Protokoll

## Definition

Das Protokoll ist die Betriebsausgabe einer kanbanE-Instanz. Es hält Vorgänge für die Diagnose fest und lässt sich anhand seiner strukturierten Einträge durchsuchen.

## ELI14

Im Protokoll kann der Betreiber nachlesen, was beim Start und im laufenden Betrieb passiert ist.

## Bestandteile

- Ausgabe auf der Konsole und nach dem Einlesen und Prüfen der Konfiguration dieselben Zeilen zusätzlich in `<log-ordner>/kanbanE-<JJJJMMTT>.json`.
- Vor dem Einlesen der Konfiguration: dieselbe Zeilenform, nur auf der Konsole.
- Je Instanz ein eigener Log-Ordner; Vorgabe `log/` neben der Konfigurationsdatei.

## Beziehungen

- Besteht aus null bis vielen [Protokollzeilen](D00024-protokollzeile.md).
- Die konfigurierte [Protokollstufe](D00025-protokollstufe.md) legt die Ausgabeschwelle fest.

## Wechselwirkungen

- Rumpf, Köpfe, Abfragezeichenkette, Passwörter und [API-Keys](D00019-api-key.md) bleiben auf jeder Protokollstufe außerhalb des Protokolls; Eingaben erscheinen höchstens als Länge oder Kennung.

## Vorkommen in Anforderungen

- [R00010 Protokoll schreiben](../../Anforderungen/R00010-protokoll-schreiben.md)

## Notizen / Quellen

- Abgrenzung: Die [Historie](D00015-historie.md) hält die Ereignisse schreibender Aktionen dauerhaft für Verlauf und Berichte fest. Das Protokoll dient der Betriebsdiagnose, ist nach Protokollstufe gefiltert und enthält auch Vorgänge ohne fachliche Änderung.
- Bestätigt: [R00010 Protokoll schreiben](../../Anforderungen/R00010-protokoll-schreiben.md), „Beschreibung“, „Funktionale Anforderungen“ und „Nicht-funktionale Anforderungen“; Q01 [Auftrag](../Auftrag/kanbanE-auftrag.md), „Agenten → API“; Q03 [Frage F12](../Vorgaenger/kanband/offene-fragen.md), Konfiguration von Protokollstufe und Protokollziel.
- Code-Zuordnung: `Protokollaufbau` ist der geplante Bezeichner aus R00010, „Grobentwurf“; `log-ordner` und `log-stufe` sind Konfigurationsschlüssel.
