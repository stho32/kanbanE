---
id: D00031
name: Prüfplatz
status: Aktiv
sprache: de
verwandt: [D00029, D00030]
gebiet: Zugang und Rechte
code: [Pruefplatz, Pruefplatz.BelegeAsync, anmeldung.ueberlastet, passwort.ueberlastet]
---

# Prüfplatz

## Definition

Ein Prüfplatz ist einer von höchstens `max(1, Kernzahl / 2)` Plätzen, von denen jede laufende Passwortprüfung genau einen belegt; so rechnen nie mehr Passwort-Hashes gleichzeitig, als Plätze da sind. Wer binnen 1 s keinen Prüfplatz bekommt, wird mit 503 abgewiesen, und sein Versuch zählt nicht.

## ELI14

Prüfplätze sind wie Kassen im Supermarkt: Es sind nur halb so viele offen, wie der Rechner Kerne hat, und wer zu lange warten müsste, wird gebeten, es gleich noch mal zu versuchen.

## Bestandteile

- Anzahl der Prüfplätze: `max(1, Kernzahl / 2)`, beim Start festgelegt (8 Kerne → 4, 3 Kerne → 1, 1 Kern → 1)
- Belegfrist: höchstens 1 s Warten auf einen freien Prüfplatz
- Belegung: genau ein Platz je Passwortprüfung, auch für den Scheinhash und den Neu-Hash bei veralteten Runden; frei nach dem Hash

## Beziehungen

- eine Menge Prüfplätze je laufendem Programm, geteilt von Anmelden und „Eigenes Passwort ändern“ (I0016)
- nur ein Versuch, dessen [Fehlversuch](D00029-fehlversuch.md)-Zählung gebucht ist und der nicht in einer [Wartezeit](D00030-wartezeit.md) liegt, belegt einen Prüfplatz

## Wechselwirkungen

- kein Prüfplatz nach 1 s → 503 `{fehler: "anmeldung.ueberlastet"}` mit `Retry-After: 1`; die Buchung des Fehlversuchs wird zurückgenommen
- Wartezeit → Prüfplatz: ein Versuch in der Wartezeit belegt keinen Platz
- Prüfplatz → Antwortzeit: die übrigen Kerne bleiben für die Anfragen der Angemeldeten frei
- „Eigenes Passwort ändern“ antwortet ohne Platz mit 503 `passwort.ueberlastet`

## Vorkommen in Anforderungen

- [R00011 Fehlversuche bremsen](../../Anforderungen/R00011-fehlversuche-bremsen.md)

## Notizen / Quellen

- Bestätigt: R00011, „Beschreibung“, „Funktionale Anforderungen“ (Obergrenze, 1 s, 503), Akzeptanzkriterium „Überlast“ und User Story US-6; [ADR-0019](../ADRs/0019-fehlversuche-bremsen-zaehler-je-benutzer-im-speicher-und-obergrenze-der-hashpruefungen.md), „Obergrenze gleichzeitiger Passwortprüfungen“ (Option A); [ADR-0012](../ADRs/0012-anmelden-und-abmelden.md) verweist die Obergrenze hierher; Baustein [A00047](../Architektur/A00047-pruefplatz.md).
- Das Wort ist eine Prägung des Projekts (R00011, ADR-0019); Auftrag und Vorgänger (Q01, Q03) kennen es nicht. Herkunft: bestätigt, nicht belegt.
- „Belegfrist“ für die 1 s ist ein Vorschlag des Fachspezialisten (Karte #15), damit „Wartezeit“ eindeutig bei der [Wartezeit](D00030-wartezeit.md) nach Fehlversuchen bleibt; A00047 verwendet dafür seit Karte #15 ebenfalls „Belegfrist“.
- Oberfläche (de): kein eigenes Wort; bei 503 zeigt die Anmeldeseite wie bisher „Die Anmeldung hat nicht geklappt. Bitte erneut versuchen.“
- Abgrenzung: nicht zu verwechseln mit dem Platz einer Aufgabe auf einem Board (Spalte und Position); der Bezeichner trägt darum immer „Pruef“, nie nur `Platz`. Nicht zu verwechseln mit der Flutgrenze je API-Key (I0047), die Anfragen eines Keys begrenzt, nicht Passwortprüfungen.
- Nicht verwenden: „Slot“, „Semaphore“ als Fachwort (technisch: `SemaphoreSlim` ist die Umsetzung); „Ratenbegrenzung“, „Rate-Limit“ — der Prüfplatz begrenzt Gleichzeitigkeit, keine Rate; „Wartezeit“ für die Belegfrist.
