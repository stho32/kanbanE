---
id: D00030
name: Wartezeit
status: Aktiv
sprache: de
verwandt: [D00029, D00031, D00014, D00013, D00008]
gebiet: Zugang und Rechte
synonyme: [Sperre nach Fehlversuchen]
code: [Wartezeit, Wartezeit.Nach, Wartezeit.Vergessensfrist, Wartezeit.GanzeSekunden, Bremsentscheid, wartezeitSekunden, anmeldung.warten, passwort.warten, anmeldung.gesperrt, Retry-After]
---

# Wartezeit

## Definition

Die Wartezeit ist die Zeitspanne nach dem 5. und jedem weiteren [Fehlversuch](D00029-fehlversuch.md) in Folge, in der kanbanE jeden Anmeldeversuch für diesen Benutzer abweist, auch mit dem richtigen Passwort, ohne das Passwort zu prüfen. Sie beträgt `min(900 s, 30 s · 2^(n−5))` ab dem letzten Fehlversuch, also 30, 60, 120, 240, 480 und danach 900 s.

## ELI14

Wer sich fünfmal hintereinander vertippt, muss eine Weile warten, bevor kanbanE wieder ein Passwort annimmt, und jedes weitere Vertippen macht die Pause länger.

## Bestandteile

- Dauer in Sekunden, abhängig von der Anzahl `n` der Fehlversuche in Folge; Obergrenze 900 s (15 min)
- Restzeit, die die Antwort nennt: `wartezeitSekunden` als ganze Zahl, aufgerundet, mindestens 1, gleich dem Kopf `Retry-After`
- Zustand „gesperrt“ des Zählschlüssels, solange die Wartezeit läuft (`Bremsentscheid` gesperrt)

## Beziehungen

- folgt auf genau eine Folge von [Fehlversuchen](D00029-fehlversuch.md) eines Zählschlüssels
- gilt für alle Schreibweisen desselben [Anmeldenamens](D00014-anmeldename.md) und genauso für Namen, die es nicht gibt
- betrifft andere Benutzer nicht; auch der [Superadmin](D00008-superadmin.md) meldet sich an, während ein anderer Name wartet
- ein Versuch während der Wartezeit stellt keine [Sitzung](D00013-sitzung.md) aus (kein `Set-Cookie`)

## Wechselwirkungen

- Versuch während der Wartezeit → 429 `{fehler: "anmeldung.warten", wartezeitSekunden}` mit `Retry-After` und `Cache-Control: no-store`; er wird nicht gezählt und verlängert die Wartezeit nicht
- Fehlversuch nach Ablauf → beginnt die nächste, doppelt so lange Wartezeit (höchstens die Obergrenze von 900 s) und schreibt die Protokollzeile `anmeldung.gesperrt fehlversuche={n} wartezeitSekunden={s}`
- Ruhe nach Ablauf → nach 15 min ohne Versuch vergisst kanbanE die Fehlversuche (`Wartezeit.Vergessensfrist`)
- Neustart des Programms → hebt jede Wartezeit auf; einen Befehl zum Entsperren gibt es nicht
- „Eigenes Passwort ändern“ (I0016) antwortet in der Wartezeit mit 429 `passwort.warten` und derselben Zahl

## Vorkommen in Anforderungen

- [R00011 Fehlversuche bremsen](../../Anforderungen/R00011-fehlversuche-bremsen.md)

## Notizen / Quellen

- Bestätigt: R00011, „Beschreibung“ und „Funktionale Anforderungen“ (Folge, 429, Rundung, Neustart), User Story US-1, US-2, US-3; [ADR-0019](../ADRs/0019-fehlversuche-bremsen-zaehler-je-benutzer-im-speicher-und-obergrenze-der-hashpruefungen.md), „Konsequenzen → Zähler und Wartezeit“ und „Antworten“; Schwelle und Folge: Betreiber-Entscheidung 2026-11-28 (ADR-0019, „Kontext“); kein Entsperren und kein Herunterzählen: PO-Entscheidungen 2026-11-28 (`AI-Team/po-entscheidungen.md`, #15 I0015).
- Oberfläche (de): „Anmeldung fehlgeschlagen. Nächster Versuch in 30 s.“ mit der Zahl aus `wartezeitSekunden` (1 bis 900), in `role="alert"`; die Zahl zählt nicht herunter. Wortlaut nach [Q01 Wireframe Anmelden](../Auftrag/Wireframes/Anmelden.html) und [Dialog D0003 Anmelden](../Wireframes/D0003.dc.html), Zustand „Wartezeit“. Das Wort „Wartezeit“ selbst steht nicht auf dem Bildschirm.
- Die 401 des 5. Fehlversuchs nennt noch keine Wartezeit; sie erscheint mit dem nächsten Versuch (R00011, „Offene Fragen“).
- Zwei Namen für einen Zustand, geduldet: Fehlercode `anmeldung.warten` (Antwort, aus Sicht des Anrufers) und Ereignisname `anmeldung.gesperrt` (Protokoll, aus Sicht des Betreibers). Beides ist Wire- bzw. Protokollformat (Risikoklasse ROT), keine Umbenennung.
- Abgrenzung: „Sperre“ ist in diesem Projekt mehrdeutig — [Einrichtungssperre](D00012-einrichtung.md) (Zugang vor der Einrichtung), Sperre als `lock` im Code der Bremse und die Sperrform der Oberfläche (`sperre.js` des Vorgängers, Q03 F21). Darum ist „Sperre“ nur in der Fügung „Sperre nach Fehlversuchen“ Synonym; Code und Oberfläche sagen „Wartezeit“ bzw. „gesperrt“.
- Nicht verwenden: „Kontosperre“, „Konto gesperrt“ — gesperrt ist der Zählschlüssel, nicht das Konto, und unbekannte Namen haben keines; „Sperrzeit“, „Lockout“, „Timeout“ — die Quellen sagen Wartezeit; „Wartezeit“ für das Warten auf einen [Prüfplatz](D00031-pruefplatz.md) (1 s) — das ist die Belegfrist.
