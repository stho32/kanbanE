---
id: D00029
name: Fehlversuch
status: Aktiv
sprache: de
verwandt: [D00014, D00030, D00031, D00013]
gebiet: Zugang und Rechte
synonyme: [falsche Anmeldung]
code: [Fehlversuchsbremse, Fehlversuchsbremse.Buche, Buchung, Buchung.Erfolg, Buchung.Zuruecknehmen, Zaehlschluessel, fehlversuche]
---

# Fehlversuch

## Definition

Ein Fehlversuch ist ein Anmeldeversuch, bei dem kanbanE das Passwort geprüft hat und es nicht stimmt — für einen Anmeldenamen, den es gibt, ebenso wie für einen, den es nicht gibt (dann gegen den Scheinhash). Fehlversuche werden je Benutzer gezählt; „in Folge“ heißt: seit der letzten erfolgreichen Anmeldung und ohne dass kanbanE die Zählung vergessen hat.

## ELI14

Ein Fehlversuch ist jedes Mal, wenn jemand beim Anmelden ein falsches Passwort eintippt und kanbanE das wirklich nachgeprüft hat.

## Bestandteile

- Zählschlüssel (`Zaehlschluessel`): die Id des Benutzers, den der getippte [Anmeldename](D00014-anmeldename.md) findet; gibt es keinen, der normalisierte Name (Leerzeichen am Ende entfernt, Großbuchstaben) in einem eigenen Namensraum
- Anzahl `n` der Fehlversuche in Folge und Zeitpunkt des letzten Versuchs, nur im Speicher des laufenden Programms
- die Buchung: der Versuch wird vor der Passwortprüfung gezählt; stimmt das Passwort, löscht `Buchung.Erfolg()` die Zählung, und ohne [Prüfplatz](D00031-pruefplatz.md) nimmt `Buchung.Zuruecknehmen()` sie zurück

## Beziehungen

- gehört zu genau einem Zählschlüssel, also zu genau einem Benutzer oder einem unbekannten Namen
- ab dem 5. Fehlversuch in Folge folgt eine [Wartezeit](D00030-wartezeit.md)
- jede Passwortprüfung braucht einen [Prüfplatz](D00031-pruefplatz.md)
- ein Fehlversuch stellt keine [Sitzung](D00013-sitzung.md) aus

## Wechselwirkungen

- Fehlversuch → Wartezeit: der 5. Fehlversuch in Folge löst die erste Wartezeit (30 s) aus, jeder weitere nach deren Ablauf verdoppelt sie bis höchstens 900 s
- erfolgreiche Anmeldung → Fehlversuch: setzt die Zählung auf null
- Ruhe → Fehlversuch: kommt nach dem Ende der Wartezeit 15 min lang kein Versuch, vergisst kanbanE die Fehlversuche; bei weniger als 5 gilt das 15 min nach dem letzten Versuch
- Anmeldename → Fehlversuch: jede Schreibweise, die die Datenbank als denselben Anmeldenamen findet (`mi`, `MI`, `mi␣`), trifft dieselbe Zählung; `mi` mit U+00A0 am Ende ist ein anderer, unbekannter Name
- „Eigenes Passwort ändern“ (I0016) zählt ein falsches bisheriges Passwort in derselben Zählung desselben Benutzers

## Vorkommen in Anforderungen

- [R00011 Fehlversuche bremsen](../../Anforderungen/R00011-fehlversuche-bremsen.md)

## Notizen / Quellen

- Belegt: [Q01 Auftrag](../Auftrag/kanbanE-auftrag.md), Abschnitt „Anmeldung → Benutzer“, Zeile 84: „Wiederholte Fehlversuche bei der Anmeldung werden gebremst.“ — der Auftrag nennt das Wort, nicht seine Regeln.
- Bestätigt: R00011, „Funktionale Anforderungen“ (Zählen je Benutzer, vor der Prüfung, Zurücksetzen) und User Story US-4, US-5; [ADR-0019](../ADRs/0019-fehlversuche-bremsen-zaehler-je-benutzer-im-speicher-und-obergrenze-der-hashpruefungen.md), „Schlüssel des Zählers“ (Option B) und „Konsequenzen“; Verfall nach PO-Entscheidung 2026-11-28 (`AI-Team/po-entscheidungen.md`, #15 I0015); Teilen mit der Passwortänderung nach ADR-0018 (entsteht auf `karte/16`, noch nicht auf main) und ADR-0019, „Kontext“, Punkt 3.
- Keine Fehlversuche sind: ein Versuch während der Wartezeit (abgewiesen mit 429, ohne Prüfung), ein Versuch ohne Prüfplatz (503, zurückgenommen) und Formfehler (400, 413, 415). Ein leerer Anmeldename ist dagegen eine fehlgeschlagene Anmeldung ([D00014](D00014-anmeldename.md)) und zählt unter dem leeren normalisierten Namen.
- Abgrenzung zur Antwort: 401 `anmeldung.fehlgeschlagen` mit „Anmeldung fehlgeschlagen.“ ist die Antwort auf einen Fehlversuch. Die Meldung der [Wartezeit](D00030-wartezeit.md) beginnt mit denselben Worten, gehört aber zu keinem Fehlversuch.
- Protokoll: das Feld `fehlversuche=` der Zeile `anmeldung.gesperrt` nennt `n`, nie den Anmeldenamen (R00011, US-7).
- Oberfläche (de): kein eigenes Wort; die Anmeldeseite zeigt nur „Anmeldung fehlgeschlagen.“.
- Nicht verwenden: „Anmeldeversuch“ als Ersatz — jeder Fehlversuch ist ein Anmeldeversuch, aber nicht jeder Anmeldeversuch ein Fehlversuch; „Login-Versuch“, „Fehlanmeldung“ — die Quellen sagen Anmeldung und Fehlversuch; „Fehlschlag“ in Code und Doku für den Fehlversuch selbst (ADR-0019 sagt „bei Fehlschlag bleibt die Buchung“; gemeint ist der Fehlversuch).
- Hinweis zum Code: Die Bezeichner `Buchung` und `Zaehlschluessel` sind Teile der Fehlversuchsbremse und keine eigenen Fachbegriffe; „Buchung“ hat im Projekt keine zweite Bedeutung (geprüft mit `git grep`, 2026-11-28).
