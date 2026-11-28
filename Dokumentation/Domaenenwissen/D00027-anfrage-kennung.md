---
id: D00027
name: Anfrage-Kennung
status: Aktiv
sprache: de
verwandt: [D00019, D00024, D00028]
gebiet: Betrieb/Protokollierung
synonyme: [Kennung der Anfrage]
code: [anfrage, HttpContext.TraceIdentifier, Anfragekontext]
---

# Anfrage-Kennung

## Definition

Die Anfrage-Kennung ist ein eindeutiger Wert je HTTP-Anfrage, der die bei ihrer Verarbeitung entstehenden Protokollzeilen verbindet. Zeilen derselben Anfrage tragen denselben Wert; verschiedene Anfragen tragen verschiedene Werte.

## ELI14

An der Anfrage-Kennung erkennt der Betreiber, welche Zeilen zum selben Aufruf gehören.

## Bestandteile

- JSON-Feld `anfrage`; sein Wert kommt aus `HttpContext.TraceIdentifier`, nicht aus dem Anfragerumpf.

## Beziehungen

- Genau eine Kennung je Anfrage; sie kann in mehreren [Protokollzeilen](D00024-protokollzeile.md) stehen.

## Wechselwirkungen

- Ist eine Anfrage abgewiesen und läuft das Protokoll auf `Debug`, verbindet dieselbe Kennung die [Abweisungszeile](D00028-abweisung.md) mit der Debug-Zeile `anfrage.beantwortet`.

## Vorkommen in Anforderungen

- [R00010 Protokoll schreiben](../../Anforderungen/R00010-protokoll-schreiben.md), „Kennung der Anfrage“.

## Notizen / Quellen

- Abgrenzung: Die Kennung weist keine Identität oder Berechtigung nach und ist kein [API-Key](D00019-api-key.md). Ein Antwortkopf `X-Anfrage` gehört nicht zu I0006.
- Bestätigt: R00010, „Kennung der Anfrage“ und „Ablauf“; `Anfragekontext` ist der geplante Adaptername aus „Grobentwurf“. Belegt: [ADR-0006 Logging mit Serilog](../ADRs/0006-logging-mit-serilog.md#konsequenzen), „Kontext“ unter „Festlegungen, die dazugehören“; [PO-Entscheidung vom 2026-11-28](../../AI-Team/po-entscheidungen.md), Karte #6, zum Antwortkopf.
