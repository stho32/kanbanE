---
id: D00024
name: Protokollzeile
status: Aktiv
sprache: de
verwandt: [D00016, D00023, D00025, D00026, D00027, D00028]
gebiet: Betrieb/Protokollierung
code: [Protokollzeilenformat, zeit, stufe, ereignis, nachricht, anfrage, ausnahme]
---

# Protokollzeile

## Definition

Eine Protokollzeile ist die Darstellung genau eines betrieblichen Protokolleintrags als eigenständig lesbares JSON-Objekt auf einer physischen Zeile.

## ELI14

Eine Protokollzeile hält auf einer einzigen Zeile fest, wann was im Betrieb passiert ist.

## Bestandteile

- Immer: `zeit` (ISO 8601 mit Versatz der Ortszeit), `stufe` ([Protokollstufe](D00025-protokollstufe.md)), `ereignis` ([Ereignisname](D00026-ereignisname-protokoll.md)) und `nachricht` (lesbarer Text).
- Je nach Eintrag weitere flache, kleingeschriebene Felder, etwa `anfrage` bei Bezug zu einer Anfrage oder `grund` bei einer [Abweisung](D00028-abweisung.md).
- Bei einer Ausnahme: `stufe` ist `Error`, `ausnahme` enthält nur den Ausnahmetyp, weder Meldungstext noch Aufrufspur noch Eingaben.

## Beziehungen

- Gehört zum [Protokoll](D00023-protokoll.md).
- Während einer Anfrage trägt die Zeile genau deren [Anfrage-Kennung](D00027-anfrage-kennung.md); eine Startmeldung vor der ersten Anfrage hat keine.

## Wechselwirkungen

- Ein Zeilenumbruch in einem Feldwert ändert die Anzahl der ausgegebenen Zeilen nicht.

## Vorkommen in Anforderungen

- [R00010 Protokoll schreiben](../../Anforderungen/R00010-protokoll-schreiben.md), „Zeilenform“.

## Notizen / Quellen

- Abgrenzung: Ein [Ereignis der Historie](D00016-ereignis.md) ist ein Fachdatensatz, keine Protokollzeile.
- Bestätigt: R00010, „Funktionale Anforderungen“, „Sicherheit“, „Zeilenform“ und „Grobentwurf“ (`Protokollzeilenformat`, geplant).
- Belegt: [ADR-0006 Logging mit Serilog](../ADRs/0006-logging-mit-serilog.md#konsequenzen), „Festlegungen, die dazugehören“, zur Zeilenform; für `ausnahme` gilt statt der dort genannten Aufrufspur [ADR-0017 Protokollzeile bauen](../ADRs/0017-protokollzeile-ereignisname-abweisung-und-geheimnisse.md#entscheidung-3-wie-bleiben-marke-und-key-aus-dem-protokoll) (Entscheidung 3), bestätigt durch die [PO-Entscheidung vom 2026-11-28 zur Ausnahme](../../AI-Team/po-entscheidungen.md), Karte #6.
