---
id: D00028
name: Abweisung
status: Aktiv
sprache: de
verwandt: [D00019, D00024, D00026, D00027]
gebiet: Betrieb/Protokollierung
code: [Abweisung.Merke, anfrage.abgewiesen, status, grund, methode, pfad]
---

# Abweisung

## Definition

Eine Abweisung ist im Anwendungsumfang I0006 die Ablehnung einer HTTP-Anfrage mit einem Antwortstatus von 400 bis 499. Ihre Ursache wird als stabiler Fehlercode festgehalten.

## ELI14

Bei einer Abweisung sagt der Server Nein zu einem Aufruf und hält fest, warum.

## Bestandteile

- `status`: HTTP-Status der Antwort; `grund`: nicht leerer Fehlercode, z. B. `anmeldung.erforderlich` bei 401 ohne Anmeldung, kein Freitext und keine Eingabe.
- Die Abweisungszeile trägt außerdem `methode` und `pfad` (ohne Abfragezeichenkette). Rumpf, Köpfe und [API-Key](D00019-api-key.md) gehören nicht in die Zeile.

## Beziehungen

- Je Abweisung entsteht genau eine zusammenfassende [Protokollzeile](D00024-protokollzeile.md) mit dem [Ereignisnamen](D00026-ereignisname-protokoll.md) `anfrage.abgewiesen`, wenn die Ausgabeschwelle die Zeile zulässt.
- Weitere Zeilen derselben Anfrage, etwa `anfrage.beantwortet` bei `Debug`, sind über die [Anfrage-Kennung](D00027-anfrage-kennung.md) zuordenbar und keine zweite Abweisungszeile dieses Namens.

## Vorkommen in Anforderungen

- [R00010 Protokoll schreiben](../../Anforderungen/R00010-protokoll-schreiben.md), „Abweisung ohne Geheimnisse“ und „Jede Abweisung genau einmal“.

## Notizen / Quellen

- Abgrenzung: Eine erfolgreiche Antwort und eine 500 aus einer Ausnahme erzeugen keine Zeile `anfrage.abgewiesen`; der Serverfehler heißt `anfrage.fehlgeschlagen`. Die 503 einer Überlast gehört nicht zum Umfang dieser Karte.
- Bestätigt: Q01 [Auftrag](../Auftrag/kanbanE-auftrag.md), „Agenten → API“ (Ursache ohne Inhalte und Key); R00010, „Funktionale Anforderungen“ und „Jede Abweisung genau einmal“ (400–499); [PO-Entscheidung vom 2026-11-28](../../AI-Team/po-entscheidungen.md), Karte #6 (400–499 für I0006).
- Belegt: [ADR-0017 Protokollzeile bauen](../ADRs/0017-protokollzeile-ereignisname-abweisung-und-geheimnisse.md), Entscheidungen 2 und 3 (`Abweisung.Merke` geplant; dort noch mit Blick auf spätere 503, nicht als Umfang von I0006).
