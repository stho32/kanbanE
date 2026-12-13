---
id: R00103
status: Neu
datum: 2026-12-08
---

# R00103: Mit API-Key aufrufen — Boards und Aufgaben lesen und schreiben mit den Rechten des Eigentümers, Key-Zugang in der API-Beschreibung

## Beschreibung

Ein Agent arbeitet mit dem API-Key seines Benutzers an Boards und Aufgaben: er liest die sichtbaren Boards, ihre Karten, Aufgaben und Kommentare, legt Aufgaben und Boards an, bewegt, ändert, kommentiert, setzt den Info-Text und legt Agenten-Personen an — bei jedem Aufruf mit genau den Rechten, die der Eigentümer des Keys in diesem Augenblick hat. Ohne gültigen Ausweis antwortet jeder nicht anonyme Weg mit derselben 401, die das Schema `Bearer` nennt. Die API-Beschreibung sagt einem Agenten ohne Vorwissen, wie er den Key sendet und welcher Weg ihn annimmt (Schema `Key`, `security` je Weg, Feld `zugangsgrenze` und Kopf `ausweis` in `GET /api/endpunkte`, Spalte „Zugang“ auf der Seite). Ausweis, Rechte, Instanzverwaltung, `benutzt` und die Pflege der Menschen bleiben nur mit Sitzung erreichbar.

Nicht Teil: Ereignisstrom mit Key (I0238, nach I0029), Handeln als Agent über `X-KanbanE-Wer` (I0032 — bis dahin wird der Kopf nicht ausgewertet, jeder Key handelt als die Person seines Benutzers), Widerruf (I0029; „widerrufener Key ⇒ 401“ wird hier über einen unbekannten Key geprüft und nach dem Merge von #29 in die Abtastung genommen), Grenzen je Key (I0047), Agenten stilllegen mit Key (PO #31 Frage 2: bleibt Sitzung).

Zahlt ein auf: [Vision](R00000-vision.md) — Menschen und Agenten arbeiten an denselben Boards, Agenten über einen Key ihres Benutzers (Zielbild 1); Leitplanken 6 (API zuerst, Mensch und Agent gleichberechtigt), 2 (Antwortzeiten), 11 (Protokoll ohne Schlüssel), 12 (Mengengerüst: Größe der Beschreibung). Kein Widerspruch zur Vision.

### Domänenbezug
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md), [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md), [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md), [API-Beschreibung](../Dokumentation/Domaenenwissen/D00053-api-beschreibung.md)
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md), [Person](../Dokumentation/Domaenenwissen/D00040-person.md), [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md), [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md), [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md), [Instanzrecht](../Dokumentation/Domaenenwissen/D00044-instanzrecht.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md), [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md), [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md), [Protokoll](../Dokumentation/Domaenenwissen/D00023-protokoll.md)

## User Stories

„Eingerichtete Instanz“ heißt wie in R00034: Superadmin `sa` und Ablageordner festgelegt; `mi` ist Benutzer ohne Superadmin-Recht. Board „Entwicklung“ (Administrator `sa`) gibt `mi` das Recht `bearbeiten`; auf Board „Personal“ hat `mi` kein Recht. `mi` legt mit ihrer Sitzung den Key „factory“ an (R00034) und gibt ihn ihrer Factory.

### US-1
**Mit dem Key lesen, was der Eigentümer sieht**

Als Agent der Factory von `mi` möchte ich mit „factory“ die Boards, Karten und Aufgaben lesen, die `mi` sieht, damit ich ohne Browser-Sitzung die nächste Arbeit finde.

**Szenario: Nur sichtbare Boards**
- **Gegeben** die eingerichtete Instanz und „factory“ von `mi`
- **Wenn** der Agent mit „factory“ `GET /api/boards` ruft
- **Dann** nennt die Antwort „Entwicklung“ und nicht „Personal“

**Szenario: Entzug wirkt beim nächsten Aufruf**
- **Gegeben** der Agent liest „Entwicklung“ mit „factory“
- **Wenn** `sa` `mi` das Recht auf „Entwicklung“ entzieht und der Agent danach `GET /api/boards/entwicklung` ruft
- **Dann** antwortet kanbanE wie mit der Sitzung von `mi` (404 `board.nicht-gefunden`)

### US-2
**Ohne gültigen Ausweis immer dieselbe Antwort**

Als `mi` möchte ich, dass ein Aufruf ohne oder mit falschem Key nichts verrät, damit ein Angreifer nicht unterscheiden kann, ob ein Key existiert.

**Szenario: Fehlender und falscher Key**
- **Gegeben** die eingerichtete Instanz
- **Wenn** `GET /api/boards` ohne Ausweis, mit `Authorization: Basic …`, mit `Bearer abc`, mit einem nie vergebenen Key passender Form und mit Cookie `abgelaufen` plus nie vergebenem Key gerufen wird
- **Dann** antwortet jeder Aufruf 401 `{"fehler":"anmeldung.erforderlich"}` mit `WWW-Authenticate: Bearer realm="kanbanE"`, Körper und Kopfzeilen (ohne `date`) gleich

**Szenario: Die Beschreibung bleibt frei**
- **Gegeben** die eingerichtete Instanz
- **Wenn** ohne Ausweis `GET /api/openapi.json`, `GET /api/endpunkte`, `GET /api` und `GET /api/instanz` gerufen werden
- **Dann** antwortet jeder Weg 200

### US-3
**Aus der Beschreibung allein lernen, wie man den Key sendet**

Als Agent ohne Vorwissen über kanbanE möchte ich aus `GET /api/endpunkte` erfahren, welche Kopfzeile den Key trägt und welche Wege ihn annehmen, damit mein erster Aufruf `GET /api/wer` gelingt.

**Szenario: Erster Aufruf nach der Beschreibung**
- **Gegeben** „factory“ von `mi` und nur die Adresse der Instanz
- **Wenn** der Agent `GET /api/endpunkte` liest und daraus Kopfzeile und Weg für „wer bin ich“ entnimmt
- **Dann** gelingt `GET /api/wer` mit „factory“ und nennt `mi`
- **Und** der Eintrag `GET /api/wer` nennt die Zugangsgrenze `auch-key`, der Eintrag `PUT /api/wer/passwort` die Zugangsgrenze `sitzung`

### US-4
**Mit dem Key arbeiten wie der Eigentümer**

Als Agent der Factory von `mi` möchte ich mit „factory“ Aufgaben anlegen, bewegen, ändern, kommentieren, den Info-Text setzen, ein eigenes Board und eine Agenten-Person anlegen, damit ich ohne Mensch an Karten arbeite.

**Szenario: Arbeit auf „Entwicklung“**
- **Gegeben** „factory“ von `mi`
- **Wenn** der Agent auf „Entwicklung“ die Aufgabe „Release prüfen“ anlegt, in die nächste Spalte bewegt, kommentiert und den Info-Text auf „Factory läuft“ setzt
- **Dann** gelingt jeder Aufruf mit derselben Antwort wie mit der Sitzung von `mi`
- **Und** die Historie der Aufgabe nennt die Person `mi`

**Szenario: Kein Recht auf „Personal“**
- **Gegeben** „factory“ von `mi`
- **Wenn** der Agent auf „Personal“ eine Aufgabe anlegt
- **Dann** antwortet kanbanE wie mit der Sitzung von `mi` (404 `board.nicht-gefunden`), und „Personal“ hat keine neue Aufgabe

**Szenario: Eigenes Board und Agent anlegen**
- **Gegeben** „factory“ von `mi`
- **Wenn** der Agent das Board „Agentenboard“ und die Agenten-Person `entw` anlegt
- **Dann** kommt je 201, `mi` ist Administrator von „Agentenboard“ (PO #49), `entw` steht in der Personenliste

### US-5
**Ausweis, Rechte und Instanz bleiben dem Menschen**

Als `mi` möchte ich, dass ein gestohlener Key weder mein Passwort, meine Keys, die Rechte an Boards noch die Instanz ändern kann, damit der Schaden auf das begrenzt bleibt, was ich auf Boards bearbeiten darf.

**Szenario: Sitzungswege mit Key**
- **Gegeben** „factory“ von `mi` und ein Key „admin“ von `sa`
- **Wenn** mit „factory“ `POST /api/wer/keys`, `PUT /api/boards/entwicklung/rechte/mi` und `POST /api/boards/entwicklung/benutzt` und mit „admin“ `POST /api/benutzer` gerufen werden
- **Dann** antwortet jeder Aufruf 403 `anmeldung.sitzung-erforderlich`, und nichts ist geändert

## Funktionale Anforderungen

- Sitzung bleibt die Vorgabe; ein Weg nimmt einen Key nur an, wenn er die drei Bedingungen aus ADR-0064 erfüllt (Fachdaten unter Boardrecht oder „jeder Angemeldete“, für Agenten nötig, ändert weder Ausweis noch Rechte noch Instanz).
- Geöffnet werden genau diese 25 Wege — Lesen (F0046): `GET /api/boards`, `GET /api/boards/{slug}`, `GET /api/boards/{slug}/spalten/{id}/karten`, `GET /api/boards/{slug}/info`, `GET /api/aufgaben/{guid}`, `GET /api/aufgaben/{guid}/kommentare`; Schreiben (F0047): `POST /api/boards`, `POST /api/boards/{slug}/bewegen`, `PUT /api/boards/{slug}/info`, `POST /api/aufgaben`, `PATCH /api/aufgaben/{guid}`, `PUT` und `DELETE /api/aufgaben/{guid}/herkunft/{element}`, `PUT` und `DELETE /api/aufgaben/{guid}/signale/{schluessel}`, `PUT` und `DELETE /api/aufgaben/{guid}/zustaendige/{kuerzel}`, `POST /api/aufgaben/{guid}/kommentare`, `POST /api/aufgaben/{guid}/teilaufgaben`, `PATCH` und `DELETE /api/aufgaben/{guid}/teilaufgaben/{id}`, `POST /api/aufgaben/{guid}/teilaufgaben/entfernen`, `POST /api/aufgaben/{guid}/teilaufgaben/wiederherstellen`, `POST /api/aufgaben/{guid}/teilaufgaben/{id}/ausgliedern`, `POST /api/personen`.
- Schon offen bleiben (10): `GET /api/wer`, `GET /api/benutzer-suche`, `GET /api/personen`, `GET /api/personen-suche`, `GET /api/git-remotes`, `GET /api/anwendungen`, `GET /api/anwendungen/{kuerzel}`, `GET /api/transkripte/vorgabe`, `GET /api/boards/{slug}/transkripte`, `* /api/{**rest}`.
- Nur Sitzung bleiben (Stand 6c0220e9 gelesen; maßgeblich ist die Zeile `api.endpunkt … zugangsgrenze=sitzung`): Ausweis (`DELETE /api/sitzung`, `PUT /api/wer/passwort`, `GET`/`POST /api/wer/keys`, `PATCH /api/wer/vorlieben`), `POST /api/boards/{slug}/benutzt`, Rechte (`GET /api/boards/{slug}/rechte`, `PUT`/`DELETE /api/boards/{slug}/rechte/{kuerzel}`), Instanzverwaltung (`/api/benutzer…` außer der Suche, `/api/klassen…`, `/api/signale…`, Pflege unter `/api/git-remotes` und `/api/anwendungen…`, `PUT /api/transkripte/vorgabe`, `/api/ablage`, `POST /api/einrichtung/ablage`), Pflege der Menschen (`PUT /api/personen/{kuerzel}/zustand`, `POST /api/personen/{kuerzel}/anmeldung`, `GET /api/personen/{kuerzel}/kuerzel-folgen`, `PUT /api/personen/{kuerzel}/kuerzel`) und `GET /api/ereignisse` (bis I0238).
- Anonym bleiben: `GET /api/openapi.json`, `GET /api/endpunkte`, `GET /api`, `GET /api/instanz`, `POST /api/sitzung`, `POST /api/einrichtung/superadmin` (solange offen), `GET /api/zertifikat`.
- Rechte hängen am Benutzer des Keys, bei jedem Aufruf neu gelesen; kein Zugangszweig in der Fachlogik; ein Key handelt als die Person seines Benutzers.
- Jede 401 trägt `WWW-Authenticate: Bearer realm="kanbanE"` — immer genau dieser Wert, ohne `error`, `error_description`, `scope` (gewollte Abweichung von RFC 6750 §3.1, als Kommentar im Quelltext; PO #31 Frage 9); Körper und übrige Kopfzeilen bleiben über alle Gründe gleich.
- Das Schema `Bearer` wird ohne Rücksicht auf Groß-/Kleinschreibung angenommen (`bearer`, `BEARER`); zwei Leerzeichen oder ein Tabulator zwischen Schema und Key sind keine gültige Form (401) (PO #31 Frage 8).
- `POST /api/personen` mit Key legt nur Agenten an; `art:"human"` mit Key ist 403 `anmeldung.sitzung-erforderlich`, nichts angelegt; die Beschreibung des Wegs nennt das (PO #31 Frage 5).
- Die Zugangsgrenze (`anonym | auch-key | sitzung`) wird an genau einer Stelle berechnet und speist Protokollzeile, OpenAPI, Endpunktliste und Seite.
- OpenAPI: Schema `Key` (`http`, `bearer`, Form `kbe_…`) neben `Sitzung`; `security` je Weg nach Zugangsgrenze; Sitzungswege nennen 403 `anmeldung.sitzung-erforderlich`; `info.description` nennt Kopfzeile und Beispiel `GET /api/wer`.
- `GET /api/endpunkte`: je Eintrag zusätzlich `zugangsgrenze`; an der Wurzel ein Kopf `ausweis` (Kopfzeile, Form, Beispiel `GET /api/wer`, woher der Key kommt, 401 ohne gültigen Key, 403 an Sitzungswegen). Die Seite `GET /api` zeigt eine Spalte „Zugang“ statt „Anonymität“ und einen Abschnitt „Anmelden“ mit demselben Satz. Kein Beispielwert ist ein gültiger Key (`kbe_<43 Zeichen>`).

## Nicht-funktionale Anforderungen

- Sicherheit: ein vergessener Weg ist für Keys zu (403), nie offen; die feste Liste im Abtasttest ist die Durchsetzung, jede Erweiterung ein sichtbarer Diff. Angriffsmatrix des security-reviewer vor dem Bau (Ziele in ADR-0064, Konsequenzen).
- Protokoll: nie Key, Hash oder Kopfwert; der Grund einer 401 nur im Protokoll.
- Größe (ADR-0024, PO #199): `openapi.json` ≤ 327 680 Byte (320 KiB), `endpunkte` ≤ 32 768 Byte (32 KiB); beide vor und nach dem Bau **gemessen** und im Bericht genannt. Wird eine Grenze erreicht, geht eine Frage an den PO; die Grenze wird nicht still angehoben.
- Kein Zwischenspeicher der Auflösung oder der Rechte (ADR-0062).

## Akzeptanzkriterien

In Klammern die vorgeschlagene Testebene; die endgültige nennt der entwickler im Bericht. Zugriffsgrenzen und Beschreibung als Akzeptanztest über den API-Treiber gegen das echte Programm (der Host ist der Adapter, die Prüfung sitzt vor dem Endpunkt; Einheitstests scheiden aus, Testprojekte referenzieren `KanbanE.Web` nicht — R2); kein Browser-Test (kein Hot Path, kein Browser-Eigenes; die Seite wird per HTTP geprüft). Heute rot (6c0220e9): `GET /api/boards` und jeder Weg unter `/api/aufgaben` sind mit Key 403, die 401 hat keinen `WWW-Authenticate`, `securitySchemes` nennt nur `Sitzung`, `endpunkte` hat kein Feld `zugangsgrenze`.

Fertig-Kriterium von I0031 im Wortlaut (umformuliert nach PO #31 Frage 1): „Gegeben ein gültiger Key von `mi`, der auf Board „Entwicklung“ bearbeiten darf, auf „Personal“ nicht, wenn er `GET /api/boards` ruft, dann kommt nur „Entwicklung“; ohne Key oder mit ungültigem Key kommt 401 `{fehler}`; die anonymen Wege (API-Beschreibung, Instanzzustand, Anmelden, Einrichtung solange offen, Stammzertifikat) antworten ohne Key wie bisher.“ — K1 und K2 prüfen es. Aus I0033 (ADR-0024 Frage 2): „`GET /api/openapi.json` nennt den Key unter `components.securitySchemes`, und jeder nicht anonyme Weg nennt ihn neben der Sitzung unter `security`“ — K5, gelesen als „jeder Weg mit Key-Zugang“ (Sitzungswege nennen ihn ausdrücklich nicht, ADR-0064 Frage 3).

### Lesen mit Key, Zugang in der Beschreibung (F0046)

- [x] **K1** Gegeben „factory“ von `mi` (bearbeiten auf „Entwicklung“, kein Recht auf „Personal“), wenn er `GET /api/boards` ruft, dann nennt die Antwort genau „Entwicklung“, gleich der Antwort mit der Sitzung von `mi`; jeder der 6 Lesewege antwortet mit „factory“ wie mit der Sitzung (Status und Körper), auf „Personal“ wie mit der Sitzung. (Akzeptanz)
- [x] **K2** Gegeben jeder der 6 Lesewege, wenn er ohne Ausweis, mit `Basic`, mit `Bearer abc`, mit einem nie vergebenen Key passender Form und mit kaputtem Cookie plus nie vergebenem Key gerufen wird, dann antworten alle 30 Aufrufe 401 `{"fehler":"anmeldung.erforderlich"}` mit `WWW-Authenticate: Bearer realm="kanbanE"`, je Weg Körper und Kopfzeilen (ohne `date`) gleich; ohne Ausweis antwortet jeder Weg, der nicht anonym ist, 401 mit diesem Körper und Kopf, und keiner der 7 anonymen Wege antwortet 401 (Abtastung aller Zeilen `api.endpunkt`). (Akzeptanz)
- [x] **K3** Gegeben die Zeilen `api.endpunkt` des laufenden Programms, wenn der Abtasttest die Wege mit `zugangsgrenze=auch-key` liest, dann sind es genau die 10 bisherigen und die 6 Lesewege (16) — als feste Liste in `FalscheMethode.Keys.cs`; jeder Weg mit `sitzung` antwortet mit „factory“ und seiner eigenen Methode 403 `anmeldung.sitzung-erforderlich` (Positivkontrolle: ≥ 20 Sitzungswege gelesen). Mutant „ein Leseweg ohne `.AuchMitKey()`“ und Mutant „`.AuchMitKey()` an `GET /api/boards/{slug}/rechte`“ → je rot. (Akzeptanz)
- [x] **K4** Gegeben „factory“ liest „Entwicklung“ (200), wenn `sa` `mi` das Recht auf „Entwicklung“ entzieht und „factory“ sofort danach `GET /api/boards/entwicklung` ruft, dann kommt 404 `board.nicht-gefunden` wie mit der Sitzung von `mi`; gibt `sa` das Recht zurück, kommt beim nächsten Aufruf wieder 200; ein Key „admin“ von `sa` sieht „Personal“ und „Entwicklung“, an `GET /api/benutzer` bekommt er 403 `anmeldung.sitzung-erforderlich`. (Akzeptanz)
- [x] **K5** Gegeben `GET /api/openapi.json`, wenn der Beschreibungstest es gegen die Zeilen `api.endpunkt` prüft, dann nennt `components.securitySchemes` `Sitzung` (unverändert) und `Key` (`type` `http`, `scheme` `bearer`, Beschreibung mit `Authorization: Bearer kbe_…` und `GET /api/wer`); jeder Weg mit `auch-key` hat `security` genau `[{Key}, {Sitzung}]`, jeder mit `sitzung` genau `[{Sitzung}]` und nennt 403 `anmeldung.sitzung-erforderlich`, jeder `anonym=immer` `[]`, `einrichtung` wie bisher. (Akzeptanz)
- [x] **K6** Gegeben `GET /api/endpunkte`, wenn ein Eintrag gelesen wird, dann hat er genau die Felder `methode, pfad, anonym, zugangsgrenze, zusammenfassung`, und `zugangsgrenze` ist gleich der Zeile `api.endpunkt` desselben Wegs (`GET /api/wer` → `auch-key`, `PUT /api/wer/passwort` → `sitzung`, `GET /api/instanz` → `anonym`); die Wurzel nennt `ausweis` mit Kopfzeile `Authorization`, Form `Bearer kbe_<43 Zeichen>`, Beispiel `GET /api/wer`, Herkunft „Eigene API-Keys“, 401 und 403. (Akzeptanz)
- [x] **K7** Gegeben `GET /api`, wenn die Seite gelesen wird, dann hat jede Wegtabelle die Spalte „Zugang“ (nicht mehr „Anonymität“) mit dem Wert je Weg passend zu `zugangsgrenze`, und ein Abschnitt „Anmelden“ nennt dieselbe Kopfzeile und dasselbe Beispiel wie `ausweis`; ohne `<script`, ohne fremde Adresse, CSP unverändert. (Akzeptanz, HTTP)
- [x] **K8** Abnahme aus #28: Gegeben „factory“ von `mi` und nur die Adresse der Instanz, wenn ein Prüfer (Mensch oder Agent) ohne Vorwissen nur `GET /api/endpunkte` liest und danach `GET /api/wer` mit „factory“ ruft, dann nennt die Antwort `mi`. Im Test: Kopfzeile, Form und Weg werden aus `ausweis` gelesen, nicht aus Konstanten der Testsprache; Mutant „Kopf `ausweis` fehlt“ → rot. (Akzeptanz; der entwicklertester fährt es zusätzlich von Hand)
- [x] **K9** Gegeben der Stand vor dem Bau (6c0220e9) und nach dem Bau, wenn `openapi.json` und `endpunkte` gemessen werden, dann gilt nach dem Bau `openapi.json` ≤ 327 680 Byte und `endpunkte` ≤ 32 768 Byte; beide Messpaare stehen im Bericht des entwicklers (Byte vorher → nachher). (Akzeptanz, bestehende Probe `PruefeEinmaligenBauAsync`)
- [x] **K16** Gegeben „factory“ von `mi`, wenn `GET /api/boards` mit `Authorization: bearer <key>` und mit `BEARER <key>` gerufen wird, dann kommt je 200 wie mit `Bearer <key>`; mit `Bearer  <key>` (zwei Leerzeichen) und mit `Bearer\t<key>` (Tabulator) kommt 401 `anmeldung.erforderlich`. Jede 401 aus K2 und aus diesen Formfehlern trägt `WWW-Authenticate` mit genau dem Wert `Bearer realm="kanbanE"` — kein `error`, `error_description`, `scope`, `error_uri`, auch nicht beim unbekannten Key passender Form. Mutant „unbekannter Key ⇒ `error="invalid_token"`“ → rot. (Akzeptanz; PO #31 Fragen 8 und 9, Matrix C1, C2, C5)

### Schreiben mit Key (F0047)

- [x] **K10** Gegeben „factory“ von `mi`, wenn er auf „Entwicklung“ die Aufgabe „Release prüfen“ anlegt, ihren Titel ändert, sie bewegt, kommentiert, eine Teilaufgabe anlegt und den Info-Text auf „Factory läuft“ setzt, dann antwortet jeder Aufruf wie dieselbe Folge mit der Sitzung von `mi` (Status und Körperform), und die Historie der Aufgabe nennt als handelnde Person `mi`. (Akzeptanz)
- [x] **K11** Gegeben „factory“ von `mi`, wenn er das Board „Agentenboard“ anlegt und die Agenten-Person `entw` anlegt, dann kommt je 201, `mi` ist Administrator von „Agentenboard“ und `entw` steht in `GET /api/personen`; mit „factory“ `PUT /api/personen/entw/zustand` → 403 `anmeldung.sitzung-erforderlich`. (Akzeptanz)
- [x] **K12** Gegeben die 19 Schreibwege, wenn jeder mit „factory“ auf „Personal“ (bzw. an einer Aufgabe nur auf „Personal“) gerufen wird, dann antwortet er wie mit der Sitzung von `mi` (Status und Fehlercode) und „Personal“ ist unverändert (Zähler der Aufgaben und Historie gleich); setzt `sa` die Stufe von `mi` auf „Entwicklung“ von `bearbeiten` auf `eingeladen` (nur sehen), bekommt der nächste Schreibaufruf mit „factory“ dieselbe Abweisung wie die Sitzung (403 `recht.fehlt`). (Akzeptanz)
- [x] **K13** Gegeben die feste Abtastliste, wenn der Abtasttest läuft, dann sind genau die 35 Wege `auch-key` (10 bisherige, 6 Lesewege, 19 Schreibwege); K2 gilt für jeden der 19 Schreibwege (401 mit `WWW-Authenticate`, gleich über alle Gründe), K3 für alle Sitzungswege; Mutant je Gruppe (Boards, Aufgaben, Personen) „ein Weg ohne `.AuchMitKey()`“ → rot. (Akzeptanz)
- [x] **K14** Gegeben „factory“ von `mi`, wenn ein Schreibweg mit Key und fremdem `Origin` bzw. mit einem Körper über der Grenze gerufen wird, dann antwortet er wie derselbe Aufruf mit der Sitzung (Herkunftsprüfung und 413/415 unverändert); ein Kopf `X-KanbanE-Wer: entw` ändert nichts an der Antwort oder der Historie (handelnde Person bleibt `mi`, bis I0032). (Akzeptanz)
- [x] **K15** Gegeben „factory“ von `mi`, wenn er `POST /api/personen` mit `art:"human"` (Name „Lena Berg“, Kürzel `lb`) ruft, dann kommt 403 `anmeldung.sitzung-erforderlich` und `GET /api/personen` nennt `lb` nicht; derselbe Aufruf mit Sitzung antwortet wie heute (Bestand unverändert); `art:"agent"` mit „factory“ bleibt 201 (K11); die Beschreibung von `POST /api/personen` in `GET /api/openapi.json` sagt, dass mit Key nur Agenten angelegt werden. (Akzeptanz; PO #31 Frage 5, Matrix A10, E2)

### Bestandstests, die sich ändern (vorher benannt)

Diese Tests schreiben heute die Sitzungspflicht oder die Feldmenge fest und werden bewusst umgestellt, nicht gelöscht; der Diff jedes Tests nennt das Kriterium: `Beschreibungspruefung.cs:216` (Feldmenge der Endpunktliste → K6), `ThemaAusweisApiTests.cs:37` (kein `WWW-Authenticate` → genau `Bearer realm="kanbanE"`, K2), `FalscheMethode.Keys.cs` (Liste, `SitzungswegeInPfadvarianten` mit `/API/BOARDS`, `get`/`Get` auf `/api/boards` → ein Sitzungsweg, K3), `AufgabeLesenTests.cs:138`, `KommentareUeberDieApiTests.cs:196-197`, `HerkunftAendernTests.cs:270`, `SignaleUeberDieApiTests.cs:281`, `ZustaendigeAngriffeUeberDieApiTests.cs:83`, `TeilaufgabenUeberDieApiTests.cs:235-236`, `TeilaufgabenEntfernenUeberDieApiTests.cs:234-236`, `TeilaufgabeAusgliedernUeberDieApiTests.cs:226`, `BeschreibungAendernTests.cs:202`, `FuellzeichenFelderTests.cs:321`, `PersonenAuflistenApiTests.cs:272` (Key ⇒ 403 an jetzt geöffneten Wegen → Antwort wie mit Sitzung). Leser der Endpunktliste über `.GetProperty("endpunkte")` bleiben unberührt. Weitere Funde beim Bau nennt der entwickler im Bericht.

## Betroffene Verzeichnisstruktur

Wegfreigaben in den Endpunkten unter `Source/KanbanE.Web/Boards/`, `Aufgaben/`, `Personen/`; Zugangsgrenze und 401-Kopf unter `Source/KanbanE.Web/Anmeldung/`; Beschreibung unter `Source/KanbanE.Web/Api/` und `ApiWege.cs`; Tests unter `Source/KanbanE.AcceptanceTests/Testfaelle/Keys/`, `Testfaelle/Api/`, `Testsprache/Api/` (Abtastung, Beschreibung).

## Technische Überlegungen

### Ablauf

1. **Zugangsgrenze herauslösen** (B1005) — `Zugangsgrenze.Von(metadaten)` aus `ApiWege`; Protokollzeile unverändert.
2. **401 mit `WWW-Authenticate`** (B1006) — nur `Anmeldepflicht.WeiseAbAsync`.
3. **Lesewege öffnen** (B1007) — `.AuchMitKey()` an 6 Wegen, Abtastliste.
4. **Beschreibung** (B1008–B1010) — Schema `Key` und `security`; `zugangsgrenze` und `ausweis`; Spalte „Zugang“.
5. **Testfälle Lesen** (B1011) — K1–K9.
6. **Schreibwege öffnen** (B1012–B1014) — Boards, Aufgaben, Personen; Bestandstests umstellen.
7. **Testfälle Schreiben** (B1015) — K10–K14.

Die Bubbles sind **Vorplanung** (WBS, F0046 B1005–B1011, F0047 B1012–B1015); welche es am Ende werden, entscheidet der entwickler.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `Anmeldepflicht` (Middleware vor jedem Weg), Endpunktregistrierungen der 25 Wege, `Dokumenttransformer`/`Wegtransformer` (OpenAPI), `Wegliste` und `Beschreibungsseite` (Sichten), `ApiWege` (Protokollzeile).

- `Zugangsgrenze` (Operation, statisch, pur) — einzige Berechnung der Zugangsgrenze aus den Metadaten eines Wegs.
  - `static string Von(IReadOnlyList<object> metadaten)` → `anonym | auch-key | sitzung`
- `Keyfreigabe` (Bestand) — zweite Überladung `GiltFuer(IEnumerable<object>)`; Kommentar trägt Regel 1–3.

### Änderungen an bestehenden Klassen

- `Anmeldepflicht.WeiseAbAsync`: Kopf `WWW-Authenticate` bei 401.
- `ApiWege`: nutzt `Zugangsgrenze.Von`.
- `Dokumenttransformer`: Schema `Key`, `info.description`.
- `Wegtransformer.ErgaenzeZugang`: `security` nach Zugangsgrenze, 403 an Sitzungswegen.
- `Wegliste`: Feld `zugangsgrenze`, Kopf `ausweis`. `Beschreibungsseite`: Spalte „Zugang“, Abschnitt „Anmelden“.
- 25 Endpunkte: `.AuchMitKey()`; Kommentare „kein .AuchMitKey() bis I0031“ entfallen.

## Tests

Nach `test-pyramide`: Kriterien als Akzeptanztests über den API-Treiber (siehe oben); keine Unit-Kandidaten im Host (R2). Integration: keine neue Ressource. E2E im Browser: keiner (Begründung oben). Jeder neue Test war einmal rot (Stand 6c0220e9 oder Mutant).

## Abhängigkeiten

- Abhängig von: I0028 API-Key anlegen (R00034, grün).
- Reihenfolge zu #29 (I0029, R00101) und #30 (I0030, R00102): #31 ändert `Schluesselaufloesung` nicht und darf vor oder nach beiden gemergt werden; nach dem Merge von #29 kommt „widerrufener Key ⇒ 401“ in K2/K13.
- Blockiert: I0238 Ereignisstrom mit Key, I0032 Als Agent handeln, I0034, I0035, I0036, I0039, I0041, I0043, I0047.

## Offene Fragen

Alle beantwortet (PO #31 2026-12-08, `AI-Team/po-entscheidungen.md`, gleich der Empfehlung): 1 ja, 2 nein (Stilllegen bleibt Sitzung, K11), 3 ja (I0238), 4 ja, belassen bis I0047. Dazu entschieden: 5 `art:"human"` mit Key 403 (K15), 8 `bearer` ohne Groß-/Kleinschreibung (K16), 9 `WWW-Authenticate` immer gleich ohne `error=` (K16). Frühere Fragen:
1. „Nur die API-Beschreibung antwortet ohne Key“ gilt für alle anonymen Wege? Empfehlung: ja.
2. Key darf Agenten stilllegen (`PUT /api/personen/{kuerzel}/zustand`)? Empfehlung: nein in I0031.
3. Ereignisstrom mit Key als eigene Interaction I0238? Empfehlung: ja.
4. Stromplätze 10 je Benutzer gemeinsam? Empfehlung: belassen bis I0047.

## Manuelle Vorbereitungstätigkeiten

- Angriffsmatrix (security-reviewer) vor dem Bau; RFC 6750 Abschnitt 3 und RFC 9110 Abschnitt 11.6.1 gegenlesen (Lücke des architekt).

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser: der Entwicklertest von #28 zeigte, dass ein Agent mit gültigem Key weder Boards noch Aufgaben erreicht (403 an `GET /api/boards` und jedem Weg unter `/api/aufgaben`) und aus der Beschreibung nicht erfährt, wie er den Key sendet. Wenn die 25 Datenwege nach einer Regel `.AuchMitKey()` tragen, dann arbeitet die Factory von `mi` mit genau ihren Boardrechten, ohne Browser-Sitzung; weil die Rechte am Benutzer hängen und bei jedem Aufruf neu gelesen werden, wirkt ein Entzug sofort, und weil die Vorgabe „nur Sitzung“ bleibt, ist jeder vergessene Weg zu statt offen. Wenn die Zugangsgrenze an einer Stelle berechnet und in OpenAPI, Endpunktliste und Seite gezeigt wird, dann findet ein Agent ohne Vorwissen Kopfzeile und Wege, und die Beschreibung kann von der Prüfung nicht abweichen. Der Hebel liegt an der Weg-Freigabe und der Beschreibung, nicht an der Auflösung des Keys — die funktioniert seit I0028.

## Missing-Docs

- RFC 6750/9110 zum Kopf `WWW-Authenticate` aus dem Gedächtnis (architekt); Darstellung eines `http`/`bearer`-Schemas in `Microsoft.OpenApi` 2.x nicht im Projekt belegt.

## Notizen

Verworfene Alternativen (ADR-0064): Key überall mit Ausnahmen (fail-open); Freigabe je Pfadfamilie (`benutzt` und `rechte` erben unbedacht); Pflichtenum je Weg (~120 Wege für dieselbe Sicherheit); Rechte beim Anlegen einfrieren oder je Key beschneiden (verletzt „nie mehr als der Benutzer“ bzw. PO #28); nur Schema ohne Feld in der Endpunktliste (Abnahme #28 nicht erfüllt); Strom im selben Slice (zu groß, braucht #29). Umfang: F0046 7 Bubbles (5 Standard, 2 unklar), F0047 4 Bubbles (2 Standard, 2 unklar) — Richtwerte ungemessen.

Beim Bau gelesen (Lauf 31-entwickler-1, 2026-12-08): (1) Die sieben immer anonymen Wege sind `GET /api/openapi.json`, `/api/endpunkte`, `/api`, `/api/instanz`, `/api/zertifikat`, `POST /api/sitzung` und `DELETE /api/sitzung` (Abmelden); `POST /api/einrichtung/superadmin` ist nur solange die Einrichtung offen ist anonym und antwortet danach ohne Ausweis 401. K2 prüft diese Menge wörtlich über `x-anonym`. (2) `GET /api/boards` ohne Suchtext liefert die zuletzt benutzten Boards (`benutzt` ist Sitzung); die sichtbaren Boards liefert `?q=`. K1 prüft beides. (3) Die 401 `anmeldung.fehlgeschlagen` von `POST /api/sitzung` (falsches Passwort) trägt kein `WWW-Authenticate`: sie ist keine Herausforderung des Schemas `Bearer`. (4) Messung: `openapi.json` 293 461 → 299 289 Byte, `endpunkte` 21 978 → 24 510 Byte (Grenzen 327 680 und 32 768).

## Ergänzung 2026-12-13 (PO #80)

Anlass: Mit den drei Wegen der Berichtsbasis (I0080) misst `endpunkte` 33 422 Byte; die Grenze von 32 768 Byte war überschritten. Der Text oben bleibt stehen; ab diesem Datum gilt (Protokoll: `AI-Team/po-entscheidungen.md`, Zeile 478; ADR-0024, Ergänzung 2026-12-13):

- **Grenze**: `endpunkte` höchstens 40 960 Byte — in „Nicht-funktionale Anforderungen“ (Größe) und in **K9** („… und `endpunkte` ≤ 32 768 Byte“) gilt dieser Wert; die Messung vorher → nachher im Bericht des entwicklers bleibt Pflicht. `openapi.json` bleibt bei 327 680 Byte.
- **Schwelle**: ab 36 864 Byte (90 %) im Bericht des entwicklers kommt die Karte „Endpunkte-Beschreibung als Kurzform“ vor die nächste Karte, die einen Weg bringt. Wird 40 960 Byte erreicht, geht eine Frage an den PO; die Grenze wird nicht still angehoben.
