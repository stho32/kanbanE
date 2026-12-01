---
id: R00034
status: Neu
datum: 2026-12-01
---

# R00034: API-Key anlegen

## Beschreibung

Ein angemeldeter Benutzer legt für eine Automatisierung einen benannten API-Key an, etwa „factory“. kanbanE zeigt den Schlüssel genau einmal im Klartext und legt nur seinen Hash ab; danach nennt die Liste der eigenen Keys nur noch Namen und Anlagezeitpunkt. Mit dem Schlüssel im Kopf `Authorization: Bearer …` weist sich die Automatisierung ohne Sitzung als ihr Benutzer aus — in diesem Slice nur an `GET /api/wer`; jeder Weg, der Keys nicht ausdrücklich zulässt, bleibt der Sitzung vorbehalten.

Zahlt ein auf: [Vision](R00000-vision.md) — Menschen und Agenten arbeiten an denselben Boards; Agenten handeln über einen Key ihres Benutzers, nie mit mehr Rechten als er. Abweichung vom Auftrag („der Key erbt alle Rechte“), entschieden nach Empfehlung (Director #28, 2026-12-01): ein Key des Superadmin trägt nie die Verwaltung der Instanz.

### Domänenbezug
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)
- [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)

Der Begriff „Zugang“ (Sitzung oder Key, Feld `zugang`) und „widerrufen“ fehlen im Glossar (Vorschlag an den fachspezialist, siehe Offene Fragen).

## User Stories

„Eingerichtete Instanz“ heißt: Superadmin und Ablageordner festgelegt (zentrale Testhilfe aus #13, B0350); `mi` und `jb` sind Benutzer ohne Superadmin-Recht (über `POST /api/benutzer` angelegt, I0019).

### US-1

**Key anlegen, Klartext einmal**

Als Benutzer `mi`, der eine Factory an kanbanE anbinden will, möchte ich einen Key „factory“ anlegen, damit die Factory sich ohne mein Passwort ausweist und ich den Schlüssel nur einmal in ihre Konfiguration kopiere.

**Szenario: Anlegen und Liste**
- **Gegeben** eine eingerichtete Instanz und `mi` mit Sitzung
- **Wenn** `mi` den Key „factory“ anlegt
- **Dann** bekommt er einmal den Schlüssel `kbe_` + 43 Zeichen
- **Und** seine Liste nennt danach „factory“ mit Anlagezeitpunkt, nie den Schlüssel oder ein Stück davon, und die Liste von `jb` nennt „factory“ nicht

### US-2

**Name und Obergrenze**

Als `mi` möchte ich meine Keys an eindeutigen Namen erkennen, damit ich weiß, welcher Automatisierung welcher gehört.

**Szenario: Grenzen des Namens, 20 Keys**
- **Gegeben** `mi` hat den Key „factory“
- **Wenn** er „  factory  “, einen leeren Namen oder einen mit 65 Zeichen anlegt
- **Dann** wird er abgewiesen (vergeben bzw. ungültig), und seine Liste ist unverändert
- **Und** hat er 20 Keys, wird der 21. abgewiesen

### US-3

**Mit dem Key ausweisen**

Als Factory mit dem Key „factory“ von `mi` möchte ich mich mit dem Schlüssel im Kopf ausweisen, damit ich ohne Anmeldung als `mi` handle.

**Szenario: Gültig, falsch, gemischt**
- **Gegeben** `mi` hat den Key „factory“
- **Wenn** die Factory `GET /api/wer` mit `Authorization: Bearer <schluessel>` aufruft
- **Dann** nennt kanbanE den Benutzer `mi` mit Zugang „key“ und setzt kein Cookie
- **Und** ein erfundener, verstümmelter oder anders übertragener Schlüssel wird abgewiesen wie eine Anfrage ganz ohne Ausweis, auch wenn daneben ein gültiges Cookie steht

### US-4

**Der Key bleibt in seinen Grenzen**

Als `mi` möchte ich, dass ein gestohlener Key weder mein Passwort ändert noch neue Keys anlegt, damit ein Verlust nicht meinen Zugang übernimmt — und als Superadmin, dass mein Key nie die Instanz verwaltet.

**Szenario: Nur mit Sitzung**
- **Gegeben** `mi` und der Superadmin haben je einen Key
- **Wenn** mit dem Key das Passwort geändert, ein Board als benutzt gemerkt, ein Key angelegt oder gelistet bzw. mit dem Key des Superadmin ein Signal angelegt wird
- **Dann** wird jeder Aufruf abgewiesen, weil eine Sitzung nötig ist, und nichts ändert sich
- **Und** derselbe Aufruf mit Sitzung gelingt

### US-5

**Im Browser anlegen**

Als `mi` möchte ich meine Keys auf der Seite „Eigene API-Keys“ anlegen, damit ich dafür keinen API-Aufruf brauche.

**Szenario: Anzeige genau einmal**
- **Gegeben** `mi` ist im Browser angemeldet
- **Wenn** er auf der Seite „Eigene API-Keys“ den Key „factory“ anlegt
- **Dann** sieht er den Schlüssel einmal und kann ihn kopieren
- **Und** nach dem Neuladen steht nur noch „factory“ in der Liste

## Funktionale Anforderungen

- Ein Key hat einen Namen (nach Trimmen 1–64 Zeichen, keine Steuerzeichen), gehört genau einem Benutzer und ist unter dessen aktiven Keys eindeutig benannt; höchstens 20 aktive Keys je Benutzer.
- Der Schlüssel ist `kbe_` + Base64Url aus 32 Byte Zufall (4 + 43 = 47 Zeichen); gespeichert wird nur sein SHA-256 (64 Hex-Zeichen), der Klartext steht nur in der Antwort des Anlegens.
- Ein Key wird nur im Kopf `Authorization: Bearer <schluessel>` angenommen; steht der Kopf da, ist er der einzige Ausweis (kein Rückfall auf das Cookie), und ein Key legt nie ein Cookie oder eine Sitzung an.
- Jeder Weg ist anonym, nur mit Sitzung (Vorgabe) oder auch mit Key; in diesem Slice lässt nur `GET /api/wer` Keys zu, ein Key an einem anderen Weg bekommt 403 `anmeldung.sitzung-erforderlich`, bevor der Rumpf gelesen wird.
- Keys anlegen und die eigenen Keys lesen nur mit Sitzung; jeder sieht nur die eigenen Keys.
- `GET /api/wer` nennt zusätzlich den Zugang (`sitzung` oder `key`).

## Nicht-funktionale Anforderungen

- Sicherheit: neue Zugriffsgrenze mit Geheimnis — Angriffsmatrix durch den security-reviewer vor dem Bau (ADR-0042, Kandidaten im Bericht 28-architekt-1). Alles Falsche am Key ist nach außen **ein** 401 mit gleichem Rumpf; den Grund sieht nur das Protokoll. Formprüfung vor jeder Datenbankabfrage. Herkunftsprüfung unverändert, CORS bleibt aus.
- Betrieb: Protokoll nennt `zugang` und bei einem Key die `KeyId`; Zeilen `key.angelegt` (mit `KeyId`) und `key.abgewiesen grund=<code>`; nie der Schlüssel, der `Authorization`-Kopf, ein Teil davon oder der Name des Keys.
- Antwort des Anlegens mit `Cache-Control: no-store`; Anfragekörper über 16 KiB werden vor dem Lesen abgewiesen (Bestand `Jsonanfrage`).

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige nennt der entwickler im Bericht. Alle Kriterien sind heute rot: `/api/wer/keys` gibt es nicht, `Anmeldepflicht` liest nur das Cookie und übergeht `Authorization` (geprüft auf `karte/28` 16a71e4 = `main` 9bf3aa8 + ADR).

### Anlegen

- [ ] Gegeben eine eingerichtete Instanz und `mi` mit Sitzung, wenn `mi` den Key „factory“ anlegt, dann antwortet kanbanE 201 mit `schluessel` aus `kbe_` und 43 Zeichen `[A-Za-z0-9_-]` (47 Zeichen), `Cache-Control: no-store` und ohne `Location`; die Liste der Keys von `mi` nennt danach „factory“ mit Anlagezeitpunkt und enthält weder den Schlüssel noch eine Teilzeichenkette ab 8 Zeichen daraus; die Liste von `jb` ist leer; in `dbo.ApiKey` steht nur der SHA-256 des Schlüssels als 64 Hex-Zeichen, der Klartext in keiner Spalte. (Integration gegen den Interactor und SQL Server für die Speicherung; Akzeptanztest über den API-Treiber)
- [ ] Gegeben `mi` hat den Key „factory“, wenn er „  factory  “ anlegt, dann 409 `key.name-vergeben`; ein leerer Name, nur Leerzeichen, 65 Zeichen oder ein Tab im Namen → 400 `name.ungueltig`, 64 Zeichen → 201; hat `mi` 20 aktive Keys, wird der 21. mit 409 `key.zu-viele` abgewiesen; 20 gleichzeitige Anlagen mit verschiedenen Namen bei 19 vorhandenen ergeben genau einmal 201 und 19-mal 409 `key.zu-viele`, nie 500; nach jeder Abweisung ist die Liste unverändert. (Unit für die Namensregel; Integration gegen SQL Server mit Haken zwischen Zählen und Einfügen; Akzeptanztest für vergeben und 65 Zeichen)

### Mit dem Key ausweisen

- [ ] Gegeben `mi` hat den Key „factory“, wenn `GET /api/wer` mit `Authorization: Bearer <schluessel>` und ohne Cookie aufgerufen wird, dann antwortet kanbanE 200 mit Anmeldename `mi` und `zugang: "key"` und ohne `Set-Cookie`; mit Sitzung ohne Kopf steht dort `zugang: "sitzung"`; ein erfundener Schlüssel gültiger Form, der Schlüssel ohne sein letztes Zeichen (46 Zeichen), Schema `Basic` statt `Bearer`, der Schlüssel als Abfrageparameter `?key=` und ein gültiges Cookie von `mi` zusammen mit einem erfundenen Key ergeben je 401 `anmeldung.erforderlich` mit demselben Rumpf wie eine Anfrage ganz ohne Ausweis. (Integration für die Auflösung; Akzeptanztest über den API-Treiber)
- [ ] Gegeben `mi` und der Superadmin haben je einen Key, wenn mit dem Key von `mi` `PUT /api/wer/passwort`, `POST /api/boards/{slug}/benutzt`, `POST /api/wer/keys` und `GET /api/wer/keys` bzw. mit dem Key des Superadmin `POST /api/signale` aufgerufen wird, dann antwortet kanbanE je 403 `anmeldung.sitzung-erforderlich`, ohne den Rumpf zu lesen; Passwort, Keys und Signale sind unverändert, und dieselben Aufrufe mit Sitzung gelingen (Positivkontrolle); die Abtastung aller registrierten Wege ordnet jeden genau einer Art zu (anonym, nur Sitzung, auch Key), und die Wege mit Key sind genau `GET /api/wer`. (Akzeptanztest über den API-Treiber; die Abtastung über die Routentabelle, nicht über eine feste Pfadliste)
- [ ] Gegeben `mi` hat den Key „factory“, wenn der Schlüssel an `GET /api/wer` (200), mit einem verfälschten letzten Zeichen (401) und an `PUT /api/wer/passwort` (403) gesendet und ein Key mit dem Namen „Marke-Name-28“ angelegt wird, dann enthalten Protokolldatei und Konsole weder den Schlüssel noch eine Teilzeichenkette ab 8 Zeichen daraus noch „Marke-Name-28“, und die Zeilen dieser Anfragen nennen `zugang=key` und die `KeyId` bzw. `key.abgewiesen grund=key.unbekannt`; Positivkontrolle: ein gezielt geschriebenes Markenwort wird gefunden. (Akzeptanztest gegen das echte Programm mit Protokolldatei)

### Im Browser

- [ ] Gegeben `mi` ist im Browser angemeldet, wenn er auf der Seite „Eigene API-Keys“ den Key „factory“ anlegt, dann zeigt die Seite den Schlüssel genau einmal mit der Möglichkeit, ihn zu kopieren, und nach dem Neuladen steht „factory“ in der Liste, der Schlüssel nirgends in der Seite; ein vergebener Name erscheint als Meldung in Worten, die Eingabe bleibt stehen. (Browser-E2E: Browser-Eigenes — einmalige Anzeige, Klartext nicht im DOM nach Neuladen; erst nach Artboard D0005)

## Betroffene Verzeichnisstruktur

- Topic `Benutzer`, Unterordner `Keys`: `Source/KanbanE.BL/Benutzer/Keys/` — `Schluesselwert`, `ApiKeyRepository` mit SQL, `ApiKeyAnlegen`, `Schluesselaufloesung` (A00091); `AngemeldeterBenutzer` in `Source/KanbanE.BL/Benutzer/`; Migration in `Source/KanbanE.BL/Migrationen/`.
- Host: `Source/KanbanE.Web/Anmeldung/Anmeldepflicht.cs` (Cookie oder Key, Metadatum `.AuchMitKey()` neben `Anonymitaet`), `Werantwort.cs`; `Source/KanbanE.Web/Benutzer/Keyendpunkt.cs`; Oberfläche in `Source/KanbanE.Web/wwwroot/`.
- Tests: `Source/KanbanE.BL.Tests/Benutzer/Keys/`, `Source/KanbanE.BL.IntegrationTests/Benutzer/Keys/`, `Source/KanbanE.AcceptanceTests/Testfaelle/Keys/` und Testsprache.

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0384–B0391) und ADR-0042; welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Anmeldepflicht** (B0388) — unter `/api`, nach der Herkunftsprüfung:
   - 1.1 anonymer Weg → weiter
   - 1.2 `Authorization` vorhanden → nur dieser Ausweis: Schema `Bearer`, genau ein Kopf → Auflösung (B0387: Form → Hash → Nachschlagen) → sonst 401 mit Grund nur im Protokoll
   - 1.3 sonst Cookie → Sitzung (Bestand)
   - 1.4 Zugang `Key` an einem Weg ohne `.AuchMitKey()` → 403 `anmeldung.sitzung-erforderlich`, vor dem Endpunkt
2. **Anlegen** `POST /api/wer/keys` (B0389 → B0386): Name prüfen → Schlüssel ausstellen (B0384) → Zählen und Einfügen in einer Transaktion unter `UPDLOCK, HOLDLOCK` (B0385), 2627/2601 → 409 über den Indexnamen → Protokollzeile → 201
3. **Lesen** `GET /api/wer/keys` (B0386): eigene Keys, aktive zuerst, ohne Hash
4. **Seite** „Eigene API-Keys“ (B0391) nach Artboard D0005

Artboard: `Dokumentation/Wireframes/D0005.dc.html` fehlt; Vorlage `Dokumentation/Auftrag/Wireframes/ApiKeys.html`. Der gestalter zeichnet D0005 vor B0391 (Zustände mindestens leer, lädt, Ladefehler, Klartext einmal, Name vergeben, Obergrenze, 401/403 beim Anlegen), der product-owner gibt frei.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `Anmeldepflicht.Setze` (Middleware), Bindung des `Keyendpunkt` in der Webanwendung neben `Passwortendpunkt`, Migration, Endpunktliste und API-Beschreibung.

- `Schluesselwert` (Operation, pur) — stellt `kbe_` + Base64Url(32 Byte) aus und prüft die Form eines Kopfwerts; Muster `Sitzungswert`.
- `ApiKeyRepository` (Ressource) — Anlegen mit Obergrenze und Namen, eigene Keys lesen, Nachschlagen nach Hash mit Join auf `dbo.Benutzer`.
- `ApiKeyAnlegen` (Interactor) — `AnlegenAsync(aufrufer, rohangaben, ct)` → `Angelegt | Ungueltig | NameVergeben | ZuViele`; Lesen der eigenen Keys.
- `Schluesselaufloesung` (Integration) — `AufloesenAsync(wert, ct)` → `AngemeldeterBenutzer` mit Zugang `Key` oder Abweisungsgrund.
- `Keyliste` (benannte Collection), `NeuerKey`, `Keyeintrag` (DTOs, immutable).

### Änderungen an bestehenden Klassen

- `AngemeldeterBenutzer`: Zugang (`Sitzung` | `Key`) und `KeyId`; `IdHash` leer bei Key.
- `Anmeldepflicht`: Cookie oder Key, Metadatum `.AuchMitKey()`, 403 vor dem Endpunkt.
- `Werantwort` + `zugang`; `GET /api/wer` trägt `.AuchMitKey()`.
- Protokollkontext: `zugang`, `KeyId`.

### Bauhinweise für den entwickler

- **Test zuerst**, in dieser Reihenfolge (Bauhinweis des architekt): `Schluesselwert` (Unit) → Migration und `ApiKeyRepository` (Integration gegen SQL Server, Obergrenze mit Haken zwischen Zählen und Einfügen, nicht nur Threads) → `ApiKeyAnlegen` → `Schluesselaufloesung` → `Anmeldepflicht` mit Abtastung der Routentabelle → Endpunkte und Marke-Probe (Akzeptanz) → Seite (Browser, erst nach Artboard).
- **Testhilfe**: Ausgangszustand aller Akzeptanztests ist die „eingerichtete Instanz“ aus #13 (`GegebenEingerichteteInstanzAsync`, B0350); `jb` über `POST /api/benutzer`. Der API-Treiber setzt `Authorization` schon (`ApiTreiber`, Feld `Autorisierung`).
- **Migrationsnummer beim Bau prüfen**: `main` endet heute bei `0010_signal.sql`, #23 bringt `0011`; weitere Karten (#24, #133) können vor dem Merge dazukommen — die nächste freie Nummer auf dem Stand nach dem Rebase nehmen.
- **Rumpf nie gelesen** (Kriterium 4) beweisen, nicht vermuten: z. B. ein Rumpf, dessen Lesen den Test rot machen würde (gezählter Strom oder ungültiges JSON, das sonst 400 ergäbe) — die Probe muss am Mutanten „Prüfung nach dem Endpunkt“ rot werden.
- **Abtastung** erweitert die vorhandene aus B0076 (alle Wege aus der Endpunktliste); die Liste der Key-Wege steht als feste Erwartung im Test, damit jede Erweiterung (I0031) ein sichtbarer Diff ist.
- **Ein 401 für alles**: Rumpf und Köpfe der Key-Abweisungen byte-gleich zur Abweisung ohne Ausweis (außer `Date`); der Grund nur als `grund=` im Protokoll.
- **Nicht hier**: „zuletzt benutzt“ (I0030, gedrosselt, nie je Anfrage schreiben), Widerruf (I0029), Löschen mit dem Benutzer (I0021, gleiche Transaktion, FK ohne Kaskade), Key an Datenwegen und `securitySchemes` (I0031), Wer-Kopf (I0032).

## Tests

Nach Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“.

**Kandidaten für Unit Tests:** `Schluesselwert` (Form, Länge, Präfix, gleicher Zufall ⇒ gleicher Hash), Namensregel.
**Integration:** Migration, `ApiKeyRepository` (Obergrenze, Name, Wettlauf, Nachschlagen), `ApiKeyAnlegen`, `Schluesselaufloesung` gegen SQL Server.
**E2E:** API-Akzeptanz für die Kriterien 1–5 über den API-Treiber gegen das echte Programm; Browser nur für Kriterium 6.

## Abhängigkeiten

- Abhängig von: R00005 Anmelden und abmelden (I0014, Sitzung, Anmeldepflicht, Herkunftsprüfung); R00028 Ablageordner festlegen (I0013, Testhilfe); R00012 Benutzer anlegen (I0019, zweiter Benutzer `jb`); R00030 Signale der Instanz pflegen (I0022, Instanzweg für Kriterium 4); ADR-0042, ADR-0010, ADR-0012, ADR-0017, ADR-0018; Architektur A00091, A00021.
- Blockiert: I0029 API-Key widerrufen, I0030 Letzte Nutzung je Key sehen, I0031 Mit API-Key aufrufen (und darüber I0032, I0046).

## Offene Fragen

- Keine für den Bau. Entschieden (Director #28, 2026-12-01, nach Empfehlung des architekt): Superadmin-Key trägt Boardrechte, nie die Verwaltung der Instanz; höchstens 20 aktive Keys je Benutzer; keine Keys mit eingeschränktem Umfang; der Notweg widerruft die Keys des Superadmin als eigene Anforderung nach I0029; API zuerst, Seite nach Artboard D0005.
- An den fachspezialist: D00019 nachziehen („Code entsteht mit I0028“, widerrufen, Liste mit widerrufenen Keys) und den Begriff „Zugang (Sitzung/Key)“ aufnehmen.
- An den security-reviewer (Angriffsmatrix): Verhalten eines Keys, dessen Benutzer sein Passwort ändern muss (I0017); Groß-/Kleinschreibung des Schemas `Bearer`; mehrere `Authorization`-Köpfe.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser: Agenten und Factories sollen an kanbanE mitarbeiten, haben aber kein Passwort und keine Browser-Sitzung — heute kann sich nur ein Mensch mit Cookie ausweisen, und jeder Datenweg (I0031) und der Wer-Kopf (I0032) warten auf einen zweiten Ausweis. Wenn ein Benutzer einen Key anlegt, den kanbanE nur als Hash kennt und nur einmal zeigt, dann gibt er einer Automatisierung einen eigenen, später einzeln widerrufbaren Zugang, ohne sein Passwort herzugeben. Weil Keys nur dort gelten, wo ein Weg sie ausdrücklich zulässt, und Passwort, Key-Pflege und Instanzverwaltung der Sitzung vorbehalten bleiben, übernimmt ein verlorener Key nie den Zugang seines Benutzers. Der Hebel liegt hier, weil Anlegen und Auflösen die Grundlage aller späteren Key-Interactions sind und der Mechanismus „Sitzung als Vorgabe“ jetzt entsteht, bevor I0031 die Datenwege öffnet.

## Missing-Docs

- Keine.

## Notizen

**Verworfene Alternativen** (aus ADR-0042, dort mit Begründung):
- HMAC mit Serverschlüssel — zweites Geheimnis ohne Nutzen bei 256 Bit Zufall; PBKDF2 — rund 100 ms je Anfrage, Flut wird Hash-Last.
- Keys mit Umfang je Key — zweite Rechtewelt unter dem Benutzer; Superadmin ohne Keys — nimmt die Skriptbarkeit.
- Key überall mit `.NurMitSitzung()` an Ausnahmen — ein vergessener Weg öffnet sich still.

**Außerhalb dieses Slices:** widerrufene Keys und ihr 401 (I0029, „widerrufen“ ist heute nicht herstellbar), gelöschter Benutzer (I0021), „zuletzt benutzt“ (I0030), Boardrechte mit Key und `securitySchemes` (I0031), Wer-Kopf (I0032), Flut je Key (I0047).

**Umfang:** I0028: 8 Bubbles — 4 Standardmuster (2h), 4 unklar (2–4h): 16–24h, Hypothesen-Zählung aus der Untergrenze je Bubble, ungemessen (Richtwerte).
