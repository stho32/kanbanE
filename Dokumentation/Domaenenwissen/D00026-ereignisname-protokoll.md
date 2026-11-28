---
id: D00026
name: Ereignisname (Protokoll)
status: Aktiv
sprache: de
verwandt: [D00016, D00024, D00028]
gebiet: Betrieb/Protokollierung
code: [ereignis, anfrage.abgewiesen, start.bereit]
---

# Ereignisname (Protokoll)

## Definition

Der Ereignisname ist die stabile Bezeichnung für die Art des betrieblichen Vorgangs, den eine Protokollzeile meldet. Er dient zum Filtern nach dieser Art, nicht zum Identifizieren eines einzelnen Vorkommens.

## ELI14

Mit dem Ereignisnamen findet der Betreiber alle Zeilen zur gleichen Art von Vorgang, etwa alle abgewiesenen Anfragen.

## Bestandteile

- JSON-Feld `ereignis`, beispielsweise mit dem Wert `start.bereit` oder `anfrage.abgewiesen`.
- Die Werte folgen `^[a-z]+(\.[a-z-]+)+$`.

## Beziehungen

- Jede [Protokollzeile](D00024-protokollzeile.md) trägt genau einen Ereignisnamen.
- `anfrage.abgewiesen` bezeichnet die zusammenfassende Zeile zur [Abweisung](D00028-abweisung.md); deren konkrete Ursache steht getrennt in `grund`.

## Wechselwirkungen

- Das erste Wort der Nachrichtenvorlage liefert den Ereignisnamen; aus dem Rest entsteht `nachricht`.

## Vorkommen in Anforderungen

- [R00010 Protokoll schreiben](../../Anforderungen/R00010-protokoll-schreiben.md), „Domänenbezug“, „Jede Abweisung genau einmal“ und „Zeilenform“.

## Notizen / Quellen

- Nicht verwenden: „Ereignis“ für den Ereignisnamen — ein [Ereignis der Historie](D00016-ereignis.md) ist ein einzelner Fachdatensatz mit eigener `Art`, kein Name einer Protokollzeile. `ereignis` bleibt der festgelegte JSON-Schlüssel.
- Belegt: [ADR-0017 Protokollzeile bauen](../ADRs/0017-protokollzeile-ereignisname-abweisung-und-geheimnisse.md), Entscheidung 1, ersetzt den Platzhalter `{Ereignis}` aus ADR-0006 durch das erste Wort der Vorlage; bestätigt durch R00010, „Zeilenform“ und „Tests“.
