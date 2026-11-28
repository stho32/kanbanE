---
id: D00025
name: Protokollstufe
status: Aktiv
sprache: de
verwandt: [D00011, D00023, D00024]
gebiet: Betrieb/Protokollierung
code: [stufe, log-stufe]
---

# Protokollstufe

## Definition

Die Protokollstufe ist der Rang eines Eintrags nach seiner Bedeutung für den Betrieb. Die konfigurierte Protokollstufe ist die Untergrenze für die Ausgabe.

## ELI14

Mit der Protokollstufe stellt der Betreiber ein, ob er auch die kleinsten Details oder nur wichtigere Meldungen sehen will.

## Bestandteile

- Aufsteigende Ränge: `Debug`, `Information`, `Warning`, `Error`.
- `stufe` ist der Rang der einzelnen [Protokollzeile](D00024-protokollzeile.md); `log-stufe` ist die konfigurierte Untergrenze, standardmäßig `Information`.

## Beziehungen

- Steuert den Umfang des [Protokolls](D00023-protokoll.md), nicht den Inhalt eines Feldwerts.

## Wechselwirkungen

- `Debug`-Zeilen erscheinen nur mit `log-stufe` `Debug`; auch dann bleiben unzulässige Inhalte aus dem Protokoll.
- Eine Ausnahme steht auf `Error` mit dem Feld `ausnahme`; `Exception` ist keine fünfte Protokollstufe.

## Vorkommen in Anforderungen

- [R00010 Protokoll schreiben](../../Anforderungen/R00010-protokoll-schreiben.md), „Protokollstufe“.

## Notizen / Quellen

- Nicht verwenden: „Stufe“ allein für die Protokollstufe — die [Stufe](D00011-stufe.md) ist der Wert eines Board-Rechts. `stufe` bleibt der festgelegte JSON-Schlüssel.
- Bestätigt: R00010, „Funktionale Anforderungen“ und „Protokollstufe“; [PO-Entscheidung vom 2026-11-28 zur Ausnahme](../../AI-Team/po-entscheidungen.md), Karte #6, klärt die abweichende Aufzählung in [Vision, Leitplanke 11](../../Anforderungen/R00000-vision.md).
