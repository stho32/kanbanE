---
id: R00003
status: Neu
datum: 2026-11-28
---

# R00003: Superadmin-Passwort festlegen

## Beschreibung

Auf einer leeren Datenbank lässt kanbanE nichts anderes zu, bis der Superadmin sein Passwort festgelegt hat: die Oberfläche zeigt nur die Einrichtung mit dem festen Anmeldenamen `superadmin` und dem Passwort zweimal, und die API weist jede Anfrage außer Instanz, API-Beschreibung und der Einrichtung selbst ab. Wer das Passwort festlegt, ist danach als Superadmin angemeldet. Ein zweites Festlegen über diesen Weg wird abgewiesen, auch wenn zwei Menschen gleichzeitig dieselbe frische Instanz einrichten.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 2 (ein Superadmin für die Instanz), Leitplanken 7 (eine Transaktion je Aktion), 11 (nie Passwörter im Protokoll) und 15 (nur HTTPS, `Secure`-Cookie); Nicht-Ziel „kein Passwort-Reset per E-Mail“.

## User Stories

Als Betreiber, der kanbanE zum ersten Mal auf einer leeren Datenbank gestartet hat und die Adresse im Browser öffnet,
möchte ich als Erstes das Passwort des Superadmins festlegen und danach angemeldet sein,
damit die Instanz einen Verantwortlichen hat, bevor irgendjemand sonst etwas mit ihr tun kann, und niemand dieses Passwort später über denselben Weg überschreibt.

### US-1

**Eine frische Instanz fragt nur nach dem Superadmin**

- **Gegeben** kanbanE läuft auf Port 51234 mit einer leeren Datenbank
- **Wenn** ich `https://nuc5:51234/` im Browser öffne
- **Dann** sehe ich nur die Einrichtung mit dem Anmeldenamen `superadmin` und zwei Feldern für das Passwort, und ein Agent, der `GET /api/boards` ruft, bekommt 409 `einrichtung.offen`, während `GET /api/instanz` mit `einrichtung: "offen"` antwortet

### US-2

**Passwort festlegen und angemeldet sein**

- **Gegeben** die Einrichtung aus US-1
- **Wenn** ich `korrekt-pferd-42` zweimal eingebe und den Superadmin anlege
- **Dann** bin ich als `superadmin` angemeldet, nach dem Neuladen weiterhin, und die Einrichtung erscheint nicht mehr

### US-3

**Zu kurzes oder ungleiches Passwort**

- **Gegeben** die Einrichtung aus US-1
- **Wenn** ich `kurz-pferd1` (11 Zeichen) zweimal eingebe bzw. `korrekt-pferd-42` und `korrekt-pferd-43`, oder ein Passwort mit 129 Zeichen
- **Dann** nennt die Seite den Grund (mindestens 12 Zeichen, höchstens 128 Zeichen bzw. die Eingaben stimmen nicht überein), meine Eingaben bleiben stehen, und die Einrichtung bleibt offen

### US-4

**Kein zweites Festlegen**

- **Gegeben** der Superadmin ist mit `korrekt-pferd-42` festgelegt
- **Wenn** jemand über die Einrichtung `anderes-passwort-99` festlegen will
- **Dann** wird er mit 409 `einrichtung.abgeschlossen` abgewiesen, und `korrekt-pferd-42` bleibt das Passwort des Superadmins

### US-5

**Zwei gleichzeitig**

- **Gegeben** eine leere Datenbank, und zwei Menschen öffnen die Einrichtung zur selben Zeit
- **Wenn** beide fast gleichzeitig ein Passwort festlegen
- **Dann** gelingt es genau einem; der andere sieht „Der Superadmin ist bereits festgelegt“, und es gibt genau einen Superadmin

### US-6

**Die Seite lädt oder der Server hakt**

- **Gegeben** ich öffne die Adresse einer frischen Instanz
- **Wenn** die Instanz noch nicht antwortet, oder ich das Passwort festlege und das Festlegen nicht klappt (Serverfehler, Netz weg)
- **Dann** sehe ich zuerst nur „Einrichtung wird geladen …“ bzw. bei Ausfall eine Meldung mit „Seite neu laden“, nie ein Formular ohne Auskunft; scheitert das Festlegen, steht „Das Festlegen hat nicht geklappt. Bitte erneut versuchen.“, meine Eingaben bleiben, und ich kann sofort erneut absenden

## Funktionale Anforderungen

- Solange kein Superadmin besteht, gilt die Instanz als „Einrichtung offen“; der Zustand ergibt sich allein daraus, ob ein Benutzer mit dem Recht Superadmin existiert.
- Bei offener Einrichtung beantwortet kanbanE unter `/api/` nur `GET /api/instanz`, die API-Beschreibung (`GET /api`, `GET /api/openapi.json`, `GET /api/endpunkte`) und `POST /api/einrichtung/superadmin`; jede andere Anfrage unter `/api/` bekommt 409 mit dem Fehlercode `einrichtung.offen`. Die Dateien der Oberfläche werden ausgeliefert, damit die Einrichtung erscheint.
- `GET /api/instanz` nennt zusätzlich `einrichtung`: `offen` oder `abgeschlossen`.
- Die Oberfläche entscheidet beim Start über `GET /api/instanz`: bis zur Antwort zeigt sie nur „Einrichtung wird geladen …“, bei 5xx oder Netzfehler eine Meldung mit „Seite neu laden“ — beide ohne Formular; bei offener Einrichtung zeigt sie nur die Einrichtung: Anmeldename `superadmin` (nicht änderbar), Passwort, Passwort wiederholen (je Feld „Passwort anzeigen“); sonst nichts, was Daten zeigt oder ändert. Sie ist auf 320 bis 1280 px ohne waagrechtes Scrollen bedienbar, der Knopf „Superadmin anlegen“ bleibt bei geöffneter Bildschirmtastatur erreichbar (Artboard D0002).
- Das Passwort hat mindestens 12 und höchstens 128 Zeichen (gezählt in Unicode-Codepunkten), ohne Zwang zu Zeichenklassen; Oberfläche und Server prüfen dieselbe Regel, entscheidend ist der Server (400 mit Grund).
- Nach dem Festlegen besteht genau ein Superadmin mit Anmeldename `superadmin` und Kürzel `sa`; die Antwort setzt das Sitzungs-Cookie, und der Superadmin ist angemeldet.
- `GET /api/wer` nennt für eine Cookie-Sitzung den Anmeldenamen; ohne Sitzung antwortet er 401.
- Ist die Einrichtung abgeschlossen, antwortet `POST /api/einrichtung/superadmin` mit einer Sitzung des Superadmins oder eines Benutzers mit 409 `einrichtung.abgeschlossen`, ohne Sitzung mit 401 `anmeldung.erforderlich` (anonym ist der Weg nur bei offener Einrichtung, R00005); das bestehende Passwort bleibt in beiden Fällen. Verliert ein Aufruf den Wettlauf bei offener Einrichtung, antwortet er 409 `einrichtung.abgeschlossen`.

## Nicht-funktionale Anforderungen

- Sicherheit: das Passwort steht nie im Klartext in Konsole, Protokoll, einer Antwort oder der Datenbank; abgelegt wird nur der Hash im Format `pbkdf2-sha512$210000$<salz>$<hash>` (ADR-0010).
- Sicherheit: das Cookie heißt `__Host-kanbanE-sitzung` und trägt `Secure`, `HttpOnly`, `SameSite=Lax`, `Path=/`, kein `Domain`; die Datenbank hält nur den SHA-256 des Cookie-Werts. Gültigkeit 12 Stunden Leerlauf, höchstens 7 Tage (ADR-0010).
- Sicherheit: die Einrichtung nimmt nur `Content-Type: application/json` an (sonst 415), damit eine fremde Seite sie nicht als einfaches Formular absenden kann.
- Integrität: Festlegen und erste Sitzung sind eine Transaktion; „genau ein Superadmin“ sichert zusätzlich ein gefilterter Unique-Index, dessen Verletzung als 409 und nie als 500 antwortet (Leitplanke 7).
- Leistung: ein Hash dauert auf dem Entwicklungsrechner rund 166 ms (gemessen, ADR-0010); Schranke für die ganze Einrichtungsanfrage 300 ms im 95. Perzentil (Leitplanke 12, grob).
- Architektur: das Topic `Benutzer` liegt in `KanbanE.BL` ohne ASP.NET Core; der Architekturtest aus ADR-0009 (R2 Abhängigkeitsrichtung, R4 SQL nur im Provider, R5 Testspiegel) deckt es ab und wird mit dem neuen Ordner einmal rot gesehen (Probe: ein `using Microsoft.AspNetCore.Http;` im Topic).

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige Ebene nennt der entwickler im Bericht. „Leere Datenbank“ heißt: eine frische Test-Datenbank, auf der das Programm beim Start alle Migrationen eingespielt hat. P ist ein freier Port, das Passwort der Beispiele `korrekt-pferd-42` (16 Zeichen).

### Sperre bei offener Einrichtung

- [ ] Gegeben eine leere Datenbank, wenn ein Client `GET /api/instanz` ruft, dann ist die Antwort 200 mit Adresse, Version und `einrichtung: "offen"`; `GET /api`, `GET /api/openapi.json` und `GET /api/endpunkte` antworten nicht mit 409 (bis I0033 API-Beschreibung lesen gebaut ist: 404). (Akzeptanztest über den API-Treiber)
- [ ] Gegeben eine leere Datenbank, wenn ein Client die Abtastung aus `GET /api/boards`, `POST /api/aufgaben`, `DELETE /api/boards/entwicklung`, `GET /api/wer`, `GET /api/gibt-es-nicht`, `GET /API/boards` und `GET /api/instanz/../boards` sendet, dann antwortet jede mit 409 und `{"fehler": "einrichtung.offen"}`; `GET /` liefert weiterhin die Oberfläche. (Akzeptanztest über den API-Treiber; die Abtastung umfasst zusätzlich jeden Endpunkt, den das Programm registriert, außer den freigegebenen — ein neuer Endpunkt fällt ohne Testpflege hinein)
- [ ] Gegeben eine leere Datenbank, wenn ein Mensch die Startseite im Browser öffnet, dann sieht er nur die Einrichtung des Superadmins mit dem festen Anmeldenamen `superadmin` und zwei Passwortfeldern, und keine andere Ansicht ist erreichbar; bis `GET /api/instanz` antwortet, steht nur „Einrichtung wird geladen …“, bei einem Ausfall dieser Antwort eine Meldung mit „Seite neu laden“, jeweils ohne Formular; bei 320 und 1280 Pixel Breite gibt es kein waagrechtes Scrollen. (Browser-E2E: Hot Path des ersten Starts; Ladefehler und Breiten als Probe im Browser-Treiber)

### Festlegen

- [ ] Gegeben eine leere Datenbank, wenn ein Client `POST /api/einrichtung/superadmin` mit `{"passwort": "korrekt-pferd-42"}` sendet, dann ist die Antwort 200 mit dem Cookie `__Host-kanbanE-sitzung` (`Secure`, `HttpOnly`, `SameSite=Lax`, `Path=/`, ohne `Domain`); `GET /api/wer` mit diesem Cookie nennt `superadmin`, ohne Cookie 401; `GET /api/instanz` nennt `einrichtung: "abgeschlossen"`, und `GET /api/boards` antwortet nicht mehr mit `einrichtung.offen`. (Akzeptanztest über den API-Treiber)
- [ ] Gegeben eine leere Datenbank, wenn ein Mensch im Browser `korrekt-pferd-42` zweimal eingibt und den Superadmin anlegt, dann ist er als `superadmin` angemeldet („Angemeldet als superadmin“, Schritt 2 „Ablageordner“ als folgend), und nach dem Neuladen der Seite ist er es weiterhin und sieht die Einrichtung nicht mehr; während die Anfrage läuft, ist der Knopf deaktiviert („Wird festgelegt …“), und ein doppelter Klick oder Enter sendet genau eine Anfrage. (Browser-E2E: Hot Path)
- [ ] Gegeben eine leere Datenbank, wenn ein Passwort mit 11, 12, 128 und 129 Zeichen bzw. aus 11 Emoji (11 Codepunkte, 22 UTF-16-Einheiten) festgelegt werden soll, dann wird 12 und 128 angenommen, 11, 129 und die 11 Emoji mit 400 und einem Grund abgewiesen (zu kurz bzw. zu lang), und nach einer Abweisung bleibt `einrichtung: "offen"`; `aaaaaaaaaaaa` (nur Kleinbuchstaben) wird angenommen. (Unit: Passwortregel mit allen Werten; Akzeptanztest über den API-Treiber: 11 und 12 Zeichen)
- [ ] Gegeben eine leere Datenbank, wenn ein Mensch im Browser ein Passwort mit 11 oder 129 Zeichen eingibt, zwei verschiedene Passwörter eingibt, anlegt, nachdem ein anderer die Instanz schon eingerichtet hat, oder anlegt, während der Server mit 415, 5xx oder gar nicht antwortet, dann nennt die Seite jeweils den Grund (zu kurz, zu lang; die Eingaben stimmen nicht überein; der Superadmin ist bereits festgelegt und die Felder sind gesperrt; „Das Festlegen hat nicht geklappt. Bitte erneut versuchen.“), die Einrichtung bleibt außer im dritten Fall offen, die Eingaben bleiben stehen und der Knopf ist beim vierten Fall wieder aktiv, und im dritten Fall zeigt die Seite nach dem Neuladen nicht mehr die Einrichtung. (Browser-E2E: Fehlerpfade durch die Oberfläche; 415, 5xx und Netzfehler über die Testinstanz oder einen abgefangenen Aufruf)

### Kein zweites Festlegen

- [ ] Gegeben eine Instanz, deren Superadmin mit `korrekt-pferd-42` festgelegt ist, wenn `POST /api/einrichtung/superadmin` mit `{"passwort": "anderes-passwort-99"}` gesendet wird, dann ist die Antwort mit dem Cookie der ersten Sitzung 409 `{"fehler": "einrichtung.abgeschlossen"}` und ohne Cookie 401 `{"fehler": "anmeldung.erforderlich"}`; beide Male wird kein Cookie gesetzt, und `GET /api/wer` mit dem ersten Cookie nennt weiterhin `superadmin`. (Akzeptanztest über den API-Treiber)
- [ ] Gegeben eine leere Datenbank, wenn zwei Einrichtungen gleichzeitig ankommen, dann erhält genau eine „festgelegt“ (200) und die andere „abgeschlossen“ (409), und es besteht genau ein Benutzer mit dem Recht Superadmin; dasselbe gilt, wenn die zweite Anfrage zwischen der Prüfung „noch kein Superadmin“ und dem Anlegen eintrifft — die Verletzung des Unique-Index wird 409, nie 500. (Integrationstest gegen die Einrichtung auf echter Test-Datenbank: deterministisch über einen Haken zwischen Prüfung und Anlegen, zusätzlich ein Lauf mit zwei parallelen Aufrufen)

### Passwort bleibt geheim

- [ ] Gegeben eine leere Datenbank, wenn der Superadmin mit der Marke `Kanbane-Marke-7391` als Passwort festgelegt wird und danach ein Versuch mit `Kanbane-Marke-7392` mit dem Cookie der ersten Sitzung mit 409 scheitert, dann enthält weder die Konsolen- und Protokollausgabe noch eine Antwort noch eine Spalte der Datenbank eine der beiden Marken, und `PasswortHash` des Superadmins hat die Form `pbkdf2-sha512$210000$<salz>$<hash>` mit 16 Byte Salz und 32 Byte Hash (base64). (Akzeptanztest, echtes Programm, mit Positivkontrolle: die Marke steht im gesendeten Anfragekörper; Datenbankprüfung als Integrationstest)

## Betroffene Verzeichnisstruktur

Solution-Schnitt nach ADR-0009 (Umbaukarte #167 läuft vor dieser Karte); innerhalb von `KanbanE.BL` nach Topics:

- Topic `Benutzer`: `Source/KanbanE.BL/Benutzer/` — Einstiege `Einrichtung` und `Sitzung`, dazu `Passwort`, `Passwortregel`, Sitzungswert und das Repository mit seinem SQL (A00021).
- Migration: `Source/KanbanE.BL/Migrationen/` — nächste freie Nummer, Tabellen `dbo.Benutzer` und `dbo.Sitzung`.
- Topic `Instanz`: `Source/KanbanE.BL/Instanz/` — Feld `einrichtung`.
- Host: `Source/KanbanE.Web/Einrichtung/` (Sperre, Einrichtungsendpunkt, Cookie), `Source/KanbanE.Web/Anmeldung/` (Sitzung an der Grenze auflösen, `GET /api/wer`) (A00022); Oberfläche in `Source/KanbanE.Web/wwwroot/`.
- Tests: `Source/KanbanE.BL.Tests/Benutzer/` (Regel, Hash, Sitzungswert), `Source/KanbanE.BL.IntegrationTests/Benutzer/` (Repository, Einrichtung, Wettlauf, Sitzung auflösen), `Source/KanbanE.AcceptanceTests/` (Testfälle „Superadmin festlegen“, Testsprache, API- und Browser-Treiber).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0027–B0039); welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Jede Anfrage unter `/api/`** (Einrichtungssperre, B0034)
   - 1.1 `Einrichtung.Zustand()`; abgeschlossen ist im Prozess gemerkt, offen wird jedes Mal gefragt
   - 1.2 offen und nicht freigegeben → 409 `einrichtung.offen`; sonst weiter zu Authentifizierung und Rechten
2. **`POST /api/einrichtung/superadmin`** (B0035 → B0032)
   - 2.1 nicht JSON → 415
   - 2.2 Passwortregel (B0028) → 400 mit Grund
   - 2.3 Hash vor der Transaktion (B0029), Sitzungswert ausstellen (B0030)
   - 2.4 eine Transaktion: Superadmin anlegen nur `WHERE NOT EXISTS` unter `UPDLOCK, HOLDLOCK`, dann Sitzung; Fehler 2601/2627 → abgeschlossen (B0031)
   - 2.5 festgelegt → 200 + `Set-Cookie`; abgeschlossen → 409 `einrichtung.abgeschlossen` (mit Sitzung), ohne Sitzung 401 aus der Anmeldepflicht
3. **`GET /api/wer`** (B0036 → B0033): Cookie → SHA-256 → Sitzung lesen, Ablauf prüfen → Anmeldename bzw. 401
4. **`GET /api/instanz`** (B0037): Auskunft um `einrichtung` erweitert
5. **Oberfläche** (B0038): `GET /api/instanz` → offen: Einrichtung; sonst Startseite mit dem angemeldeten Benutzer aus `GET /api/wer`
6. **Akzeptanztest** (B0039): Testsprache „Superadmin festlegen“, API-Treiber mit Cookie, Browser-Treiber, Protokoll der Testinstanz lesen

Artboard: `Dokumentation/Wireframes/D0002.dc.html` (Dialog D0002 Erster Start, entsteht vor dem Bau durch den gestalter aus `Dokumentation/Auftrag/Wireframes/ErsterStart.html`, Abschnitt „Passwort des Superadmins“); für diesen Slice gelten Schritt 1 und seine Zustände leer, Fehler, bereits festgelegt und erledigt. Schritt 2 (Ablageordner) gehört I0013.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** Middleware-Kette in `Program.cs` (`KanbanE.Web`, Sperre vor Authentifizierung und Rechten); Endpunkte `POST /api/einrichtung/superadmin` und `GET /api/wer`; Migration; `index.html` der Oberfläche.

- `Passwortregel` (Operation, pur) — prüft Länge in Codepunkten.
  - `static Passwortpruefung Pruefe(string passwort)`
- `Passworthash` (DTO, immutable) — der abgelegte Wert mit Verfahren, Runden, Salz, Hash.
- `Passwort` (Operation) — hasht mit Salz aus dem Zufallsprovider, prüft in konstanter Zeit.
  - `Passworthash Hashe(string passwort)`, `bool Stimmt(Passworthash hash, string passwort)`
- `NeueSitzung` (DTO, immutable) — Cookie-Wert, IdHash, Beginn, Ablauf.
- `Benutzerrepository` (Operation, Ressourcenzugriff, wirft) — Superadmin vorhanden, Superadmin mit Sitzung anlegen, Sitzung nach IdHash lesen.
  - `Festlegeergebnis LegeSuperadminAn(Passworthash hash, NeueSitzung sitzung)`
- `Einrichtung` (Integration, Einstieg des Topics) — Zustand und Festlegen.
  - `Einrichtungszustand Zustand()`, `Einrichtungsergebnis SuperadminFestlegen(string passwort)`
- `Sitzung` (Integration, Einstieg) — Cookie-Wert zu Benutzer.
  - `AufgeloesterBenutzer? Aufloesen(string wert)`

### Änderungen an bestehenden Klassen

- `Program.cs` in `KanbanE.Web`: Sperre einhängen, zwei Endpunkte.
- `Instanzauskunft` und `InstanzInteractor` (Topic `Instanz`): Feld `einrichtung`.
- `index.html` (I0001): Einrichtung vor der Startseite.
- Testumgebung und Treiber (I0001, I0003): API-Treiber mit Cookie-Speicher; Browser-Treiber für die Einrichtung.

## Tests

Nach Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“: Regel, Hash und Sitzungswert sind pure Logik; Wettlauf und Indexverletzung zeigen sich nur gegen SQL Server; Sperre, Cookie und Anmeldung laufen gegen das echte Programm über den API-Treiber; der Browser nur für den ersten Start selbst und die Fehlerpfade der Seite.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- `Passwortregel`: 11/12/128/129 Codepunkte, Emoji, nur Kleinbuchstaben.
- `Passwort`: Format mit festem Salz, Prüfung richtig/falsch.
- Sitzungswert: Länge, IdHash, Ablauf mit gestellter Uhr.
- Instanzauskunft mit Zustand offen/abgeschlossen.

**Integration:** Migration (Index-Verletzung 2601), Repository und Einrichtung gegen eine Test-Datenbank, Wettlauf deterministisch und parallel, Sitzung auflösen mit Ablauf.
**E2E:** API-Treiber für Sperre, Festlegen, zweites Festlegen, Marke im Protokoll; Browser-Treiber für Einrichtung, Erfolg mit Neuladen und Fehlerpfade.

## Abhängigkeiten

- Abhängig von: R00001 Gerüst: Programm starten (I0001, Code auf `main`); Umbaukarte #167 (Solution nach ADR-0009, läuft); R00002 Nur HTTPS (I0003) für das `Secure`-Cookie und den `__Host-`-Präfix — ohne HTTPS setzt der Browser das Cookie nicht; ADR-0010, A00021, A00022, X00003.
- Blockiert: I0013 Ablageordner festlegen, I0014 Anmelden und abmelden, I0010 Superadmin-Passwort auf dem Server neu setzen (alle `Braucht` I0012).

## Offene Fragen

- Keine offenen. Entschieden (Director nach Empfehlung des architekt, Karte #12): fester Anmeldename `superadmin`, Kürzel `sa`; Passwort 12–128 Zeichen ohne Zeichenklassen-Zwang (Hypothese, bei der Abnahme zu bestätigen); „weist jeden anderen Aufruf ab“ gilt für `/api/`, die Dateien der Oberfläche werden ausgeliefert. Entschieden mit Empfehlung (planer, Karte #12): `GET /api/wer` entsteht hier für Cookie-Sitzungen, damit „angemeldet“ beobachtbar ist; I0028 erweitert ihn um Keys. Zeichen zählen in Unicode-Codepunkten.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist der Auftrag: eine frische Instanz hat keinen Benutzer, und ohne Superadmin kann niemand Benutzer anlegen oder den Ablageordner festlegen. Wenn kanbanE bei offener Einrichtung alles außer Instanz, API-Beschreibung und Einrichtung mit 409 abweist und die Oberfläche nur nach dem einen Passwort fragt, dann kann niemand auf der frischen Instanz Daten anlegen, bevor sie einen Verantwortlichen hat, und der Mensch, der sie gestartet hat, erreicht den Superadmin ohne Konsole und ohne Standardpasswort. Weil Festlegen und Sitzung eine Transaktion sind und ein Unique-Index „genau einen Superadmin“ hält, kann ein zweiter Aufruf — spät oder gleichzeitig — das Passwort nie überschreiben; der einzige Weg zum Neusetzen bleibt der Notweg auf dem Server (I0010). Der Hebel liegt hier, weil Passwort-Hash, Sitzung und die Auflösung an der Grenze hier zum ersten Mal entstehen und I0014, I0016 und I0010 sie unverändert übernehmen.

## Missing-Docs

- Normalisierung des Pfads im ASP.NET-Core-Routing unter .NET 10 (`/API/…`, `/api/x/../y`, kodierte Schrägstriche): welche Form die Middleware vor dem Routing sieht — im Projekt noch nicht erprobt.
- Ob Chromium headless das `__Host-`-Cookie über den Schlüssel-Pin aus ADR-0008 als sicheren Kontext annimmt.

## Notizen

**Verworfene Alternativen** (Optionen aus ADR-0010, dort mit Achsen bewertet):
- Prüfung je Endpunkt statt einer Sperre vor dem Routing: verworfen, weil jeder neue Endpunkt sie vergessen kann.
- Verschlüsseltes Cookie des Frameworks: verworfen, weil der Schlüsselring vor I0013 keinen sicheren Ort hat und Widerruf doch eine Tabelle braucht.
- „Angemeldet“ nur am gesetzten Cookie prüfen statt über `GET /api/wer`: verworfen, weil ein gesetztes Cookie nicht beweist, dass der Server die Sitzung kennt.

**Außerhalb dieses Slices:** Anmelden und Abmelden (I0014), Fehlversuche bremsen (I0015), Neusetzen auf dem Server (I0010), Ablageordner (I0013), API-Beschreibung selbst (I0033), Keys in `GET /api/wer` (I0028).

**Umfang:** I0012: 13 Bubbles — 10 Standardmuster (2h), 3 unklar (2–4h): 26–32h, ungemessen (0 von 13 Werten belegt, Richtwerte).
