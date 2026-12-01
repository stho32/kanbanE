# ADR-0042: API-Key anlegen — Bearer-Schlüssel `kbe_` mit 256 Bit Zufall, nur der SHA-256 in der Datenbank, einmalige Anzeige, Keys nur dort, wo ein Weg sie ausdrücklich zulässt, Pflege und Instanzwege nur mit Sitzung

**Status**: Akzeptiert
**Datum**: 2026-12-01
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #28)
**Kontext-Anforderung**: — (WBS I0028 API-Key anlegen; Auftrag Abschnitte „API-Keys“, „Identität“, „Regeln für Agenten“; Vision Leitplanken 2, 6, 11, 12)
**Erprobt durch**: — (jede Festlegung ist am Bau prüfbar; keine Wegwerfprobe nötig: die Schlüsselform entspricht dem Sitzungswert aus ADR-0010 mit anderem Präfix, der Hash demselben Verfahren)
**Ergänzt**: ADR-0010 (Sitzungswert, Hash der Sitzung, Auflösung an der Grenze), ADR-0012 (Anmeldepflicht, Herkunftsprüfung), ADR-0018 (Key bekommt 403 beim Passwort), ADR-0041 (Person, `X-KanbanE-Wer`)

## Kontext

I0028 führt den zweiten Weg ein, sich anzumelden: ein **Geheimnis im Kopf jeder Anfrage, ohne Sitzung, ohne Anmeldung davor**. Das ist eine neue Zugriffsgrenze mit anderer Natur als das Cookie: der Browser hängt es nie von selbst an (kein Cross-Site-Fälschungsweg), es lebt aber lange, steht in Skripten und Umgebungen von Automatisierungen und gilt ohne den zweiten Schritt „Passwort“. Der Auftrag legt fest: 0:N Keys je Benutzer mit Namen, der Benutzer ist der Meister, der Key erbt alle Rechte seines Benutzers, Klartext genau einmal, gehasht abgelegt, „zuletzt benutzt“ sichtbar, Widerruf; ein gelöschter Benutzer entwertet seine Keys. Vorlage `Dokumentation/Auftrag/Wireframes/ApiKeys.html` zeigt Präfix `kbe_`, `Authorization: Bearer <key>` und widerrufene Keys weiter in der Liste.

Bestand, auf dem das aufsetzt:

- Sitzung: 32 Byte Zufall, `Base64Url`, nur `SHA-256` hex (`CHAR(64)`) liegt in `dbo.Sitzung` (`Sitzungswert`, `IZufall`); Auflösung im Host in `Anmeldepflicht` → `Sitzung.AufloesenAsync` → `AngemeldeterBenutzer`; `Herkunftsregel` prüft schreibende Anfragen mit Herkunft oder `Sec-Fetch-Site` — eine Anfrage ohne beides (curl, Agent) passiert.
- Mehrere ADRs und Architekturseiten halten „Key bekommt 403“ fest, ohne dass es Keys gibt: `PUT /api/wer/passwort` (ADR-0018, `anmeldung.sitzung-erforderlich`), `POST /api/boards/{slug}/benutzt` (A00029), „Zugang mit API-Key“ im Planungsvermerk dieser Interaction. Ein Muster für „nur mit Sitzung“ fehlt als Mechanismus.
- Die Bremse (ADR-0019) schützt das **Passwort** je Benutzer. Ein Key hat 256 Bit Zufall; Raten ist aussichtslos, das Kosten-Risiko ist nur die Flut (I0047).
- Spätere Karten: I0029 widerrufen, I0030 zuletzt benutzt, I0031 mit Key aufrufen (alle Wege, Beschreibung `securitySchemes`), I0032 Wer-Kopf, I0021 Benutzer löschen (Keys 401).

## Optionen

### Frage 1 — Speicherung und Prüfung

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **SHA-256 des Klartexts, hex, ungesalzen, eindeutiger Index; Prüfung = Nachschlagen des Hashs.** Gewählt | wie die Sitzung (ein Muster); eine Indexsuche je Anfrage (50/s im Lastprofil trivial); bei 256 Bit Zufall ist Salz wirkungslos, weil kein Wörterbuch existiert; Zeitkanal nutzlos (der Angreifer müsste Hash-Vorbilder wählen) | wer nur die Datenbank liest, erhält keine nutzbaren Keys (gewollt), aber ein schwacher Zufall würde den Hash angreifbar machen — deshalb `IZufall` mit `RandomNumberGenerator` und Längenprüfung wie bei der Sitzung |
| B | HMAC-SHA-256 mit Serverschlüssel aus der Konfiguration | Datenbankabzug allein reicht auch bei schlechtem Zufall nicht | zweites Geheimnis in Konfiguration und Betrieb (Rotation, Sicherung) für ein Risiko, das bei 256 Bit nicht besteht; Datenbank und Konfiguration liegen auf demselben Rechner |
| C | PBKDF2 wie das Passwort | „Standardantwort“ für Geheimnisse | je Anfrage 210 000 Runden (rund 100 ms): bei 50 Anfragen/s und 30 Agenten unbezahlbar, und jede Flut mit falschen Keys wäre Hash-Last (genau das, was ADR-0019 mit der Prüfplatz-Obergrenze begrenzt); der Grund für langsame Hashes (schwaches Geheimnis) fehlt |

### Frage 2 — Rechte des Keys

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Der Key erbt alle Rechte seines Benutzers, auch der Superadmin; die Rechte entscheidet weiter allein der Baustein `Rechte` (A00015); Wege, die der Auftrag oder diese ADR nicht ausdrücklich für Keys freigeben, bleiben nur mit Sitzung (Frage 3).** Gewählt | Auftrag wörtlich; eine Rechteprüfung, keine zweite Rechtewelt; „nie mehr als der Benutzer“ ist trivial erfüllt | ein gestohlener Superadmin-Key trägt alle Boardrechte; Instanzwege sind durch Frage 3 geschützt |
| B | Keys mit Umfang je Key (nur lesen, Board-Liste) | der „sensor“-Key könnte nur lesen; kleinerer Schaden bei Verlust | eine zweite Rechtewelt unterhalb des Benutzers; Vision „Keine Rechte unterhalb eines Boards“ schließt Feinheit aus, der Wer-Kopf und die Agentenregeln decken den Bedarf; Aufwand quer durch alle Wege |
| C | Superadmin darf keine Keys anlegen | kleinster Schaden bei Verlust | der Superadmin kann nichts skripten (Board-Verwaltung für alle Boards, Karten übernehmen); verlangt eine Ausnahme im Weg und einen Sonderfall im Test; der Schutz der Instanzwege (A) ist feiner und gleich teuer |

### Frage 3 — Wo gilt ein Key

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Sitzung ist die Vorgabe, ein Weg lässt den Key mit `.AuchMitKey()` zu.** Gewählt | sicher durch Vorgabe: ein neuer Weg, den niemand bedenkt, ist für Keys zu; Passwort, `benutzt`, Pflege der Keys und alle Instanzwege des Superadmin (Benutzer, Ablage, Signale, Klassen-Vorgabe, Register, Zertifikate) sind es ohne eine Zeile Code; der Abtasttest „jeder Weg ist anonym, nur Sitzung oder auch Key“ erzwingt die Entscheidung bei jedem neuen Weg | I0031 muss jeden Datenweg einmal kennzeichnen (Aufwand einmalig, je Weg eine Zeile; fehlt eine, merkt es die Akzeptanzprobe des Weges als 403 für den Agenten) |
| B | Key überall zugelassen, `.NurMitSitzung()` an den Ausnahmen | I0031 ohne Kennzeichnung | wer einen Weg vergisst, öffnet ihn für Keys, ohne dass ein Test es merkt (Fehler in Richtung Angreifer); die Liste der Ausnahmen wächst mit jedem Instanzweg |

### Frage 4 — Wo lebt der Baustein

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Im Topic `Benutzer`, Unterordner `Keys/`, neben `Sitzung`.** Gewählt | die Auflösung verbindet `dbo.ApiKey` mit `dbo.Benutzer` (Lesen fremder Tabellen entfällt); I0021 löscht Benutzer, Sitzungen und Keys in einer Transaktion; Datenhoheit „Benutzer, Passwörter, Sitzungen“ wird um „Keys“ erweitert, nicht gebrochen | das Topic wächst (Anmelden, Bremse, Pruefplatz, Notweg, Keys) — Kind-Komponente A00091 hält die Fläche klein |
| B | Eigenes Topic `ApiKeys` | klar abgegrenzt | die Auflösung braucht Benutzer-Daten (Name, Kürzel, Superadmin) über eine Schnittstelle oder einen Join in fremde Tabellen; die Löschung (I0021) wäre ein Topic-übergreifender Aufruf in einer Transaktion |

## Entscheidung

**Gewählt: 1 A, 2 A, 3 A, 4 A.**

### Form des Schlüssels

- `kbe_` + `Base64Url(32 Byte Zufall)` = **47 Zeichen**, Zeichen `[A-Za-z0-9_-]` nach dem Präfix; 256 Bit Entropie. Das Präfix macht den Schlüssel für Menschen und Suchwerkzeuge (Geheimnis-Scanner, Protokoll-Filter) erkennbar; es trägt keine Information und senkt die Entropie nicht.
- Zufall über `IZufall` (CSPRNG), eine Fabrik `Schluesselwert.StelleAus(zufall)` im Stil von `Sitzungswert` (rein, Länge geprüft).
- **Formprüfung vor der Datenbank**: Länge ≠ 47, falsches Präfix oder fremdes Zeichen ⇒ 401 ohne Indexsuche (Flut mit Müll kostet keine Abfrage).

### Speicherung

`dbo.ApiKey`: `Id INT IDENTITY` (intern), `KeyId UNIQUEIDENTIFIER` (öffentlich, in Liste und späteren Wegen; keine Zahlen im Pfad), `BenutzerId` (Fremdschlüssel ohne Kaskade, wie `Sitzung`; I0021 löscht ausdrücklich), `Name NVARCHAR(64)`, `SchluesselHash CHAR(64)` mit eindeutigem Index, `AngelegtAm DATETIMEOFFSET`, `WiderrufenAm DATETIMEOFFSET NULL` (I0029 setzt es; die Zeile bleibt für die Liste und die Nachvollziehbarkeit, das 401 des Keys bleibt). Gefilterter eindeutiger Index `(BenutzerId, Name) WHERE WiderrufenAm IS NULL` (Namen widerrufener Keys werden frei). Die Spalte für „zuletzt benutzt“ bringt I0030 mit; sie wird nie je Anfrage geschrieben (siehe Bauhinweis). Der Klartext liegt **nirgends**: nicht in der Datenbank, nicht im Protokoll, nicht in einer Antwort außer der des Anlegens.

### Angaben und Grenzen

- **Name**: nach Trimmen 1–64 UTF-16-Einheiten, keine Steuerzeichen (400 `name.ungueltig`); innerhalb der aktiven Keys eines Benutzers eindeutig, Vergleich nach der Kollation der Datenbank (409 `key.name-vergeben`). Der Name ist Text; die Oberfläche zeigt ihn nur als Text (X00013); das Protokoll nennt ihn nie.
- **Obergrenze**: 20 aktive Keys je Benutzer (409 `key.zu-viele`), Zählen und Einfügen in einer Transaktion mit `UPDLOCK, HOLDLOCK` (Muster ADR-0041). Das Lastprofil nennt 30 Agenten für die ganze Instanz.
- Kein Ablaufdatum, keine Umfänge je Key (Frage 2 B verworfen: Widerruf ist der Rückweg).

### Schnittstelle (nur mit Sitzung, siehe unten)

| Aufruf | Antwort |
|---|---|
| `POST /api/wer/keys` `{name}` | 201 `{id, name, schluessel, angelegtAm}`, `Cache-Control: no-store`, kein `Location` |
| `GET /api/wer/keys` | 200 `{keys: [{id, name, angelegtAm, widerrufenAm?}]}` (eigene Keys, aktive zuerst; nie ein Teil des Klartexts, kein Hash) |

Abweisungen in der Reihenfolge 401 (`anmeldung.erforderlich`), 403 (`anmeldung.sitzung-erforderlich`, **bevor der Rumpf gelesen wird**), 415 `anfrage.kein-json`, 413 `anfrage.zu-gross`, 400 (`anfrage.ungueltig`, `name.ungueltig`), 409 (`key.name-vergeben`, `key.zu-viele`). `DELETE /api/wer/keys/{id}` (I0029) liegt am selben Pfad; die Liste ist **die** Antwort „Liste zeigt nie den Klartext“.

### Anmelden mit dem Key

- **Übertragung nur im Kopf** `Authorization: Bearer <schluessel>`. Nie als Abfrageparameter (Zugriffsprotokolle, Verlauf, Referer), nie im Rumpf, nie als Cookie.
- **Vorrang und kein Rückfall**: nennt die Anfrage `Authorization`, ist das der **einzige** Ausweis; ein gültiges Cookie daneben zählt nicht, ein ungültiger Key fällt nicht auf das Cookie zurück (401). Mehrere `Authorization`-Köpfe, ein anderes Schema als `Bearer` oder ein Schlüssel falscher Form: 401. Ein Key setzt nie ein Cookie und legt nie eine Sitzung an.
- **Eine Antwort für alles Falsche**: unbekannt, falsche Form, widerrufen, Benutzer weg — 401 `anmeldung.erforderlich`, gleicher Rumpf, gleiche Kopfzeilen. Den Grund (`key.form`, `key.unbekannt`, `key.widerrufen`) sieht nur das Protokoll als `grund=` der Abweisungszeile (ADR-0017), nie mit dem Schlüssel und nie mit einem Teil davon.
- **Auflösung**: `AngemeldeterBenutzer` bekommt die Art des Zugangs (`Sitzung` | `Key`) und die `KeyId`; `IdHash` (der der Sitzung) ist bei einem Key leer. Aus dem Zugang folgen die Rechte wie bisher aus dem Benutzer (ADR-0007: `(benutzer, person, key)`); ein Key hat keine eigenen Rechte.
- **Wer-Kopf**: bleibt I0032. Bis dahin handelt der Benutzer des Keys.
- **Herkunftsprüfung**: unverändert. Ein Agent sendet weder `Origin` noch `Sec-Fetch-Site` und passiert; ein Browser, der einen Key im Kopf mitschickt, braucht ohnehin eine Vorabanfrage (`Authorization` ist kein sicherer Kopf), und CORS ist nicht eingerichtet. **CORS bleibt aus**; wer es einführt, ändert diese ADR.

### Wo Keys gelten

`Anmeldepflicht` löst Cookie **oder** Key auf; ein Key an einem Weg ohne `.AuchMitKey()` ⇒ 403 `anmeldung.sitzung-erforderlich` (nach dem 401, vor dem Endpunkt, vor dem Rumpf; Muster `Anonymitaet`: ein Metadatum am Endpunkt, in der Beschreibung als `security` sichtbar). In I0028 trägt **`GET /api/wer`** das Metadatum (Kriterium); I0031 kennzeichnet die Datenwege. Dadurch gilt ohne Sonderfall:

- nur mit Sitzung (Vorgabe): `PUT /api/wer/passwort`, `POST /api/boards/{slug}/benutzt`, **die Pflege der Keys selbst** (ein gestohlener Key legt keinen zweiten an und widerruft keinen fremden: weder Fortbestand noch Aussperren des Meisters) und **alle Instanzwege des Superadmin** (Benutzer anlegen und löschen, Ablageordner, Signale, Klassen-Vorgabe, Register, Zertifikatsweg, Einstellungen): ein Key des Superadmin trägt Boardrechte, nie die Verwaltung der Instanz. Das ist eine Eingrenzung gegenüber „alle Rechte“ im Auftrag (Frage 1 an den PO).
- mit Key (I0031): Lesen und Schreiben an Boards, Aufgaben, Personen (ADR-0041), Info, Ereignissen.

### Protokoll

`benutzer` und `person` wie bisher; neu `zugang` (`sitzung`|`key`) und bei einem Key die `KeyId` (GUID). **Nie**: der Schlüssel, der `Authorization`-Kopf, ein Teil davon. Ein Abtasttest mit Marke (Schlüssel in jedem Kopf und Pfad einer abgewiesenen und einer gelungenen Anfrage; Protokolldatei und Konsole enthalten die Marke nie) hält es.

## Konsequenzen

- `Benutzer/Keys/`: `Schluesselwert` (rein), `ApiKeyAnlegen` (Integration), `ApiKeyRepository` (`dbo.ApiKey`), `Schluesselaufloesung` (Hash → `AngemeldeterBenutzer`). Neue Migration `0011_api_key.sql` (nächste freie Nummer beim Bau).
- Host: `Anmeldepflicht` löst beide Zugänge; Metadatum `.AuchMitKey()` neben `.Anonym()`; neuer Endpunkt `Benutzer/Keyendpunkt`; `Werantwort` bekommt `zugang` (nur neues Feld). ADR-0018 verlagert das „403 bei Key“ vom Einzelweg in den gemeinsamen Mechanismus (gleiches Verhalten, ein Ort); A00029 gilt unverändert.
- I0029 setzt `WiderrufenAm`; I0021 löscht Keys in der Transaktion mit Benutzer und Sitzungen; I0030 schreibt „zuletzt benutzt“ gedrosselt; I0031 kennzeichnet die Datenwege und ergänzt die Beschreibung (`securitySchemes`, ADR-0024 Frage 2); I0047 begrenzt Anfragen je Key.
- Passwort ändern oder zurücksetzen lässt Keys bestehen (ein Key ist keine Sitzung); der Notweg des Superadmin (ADR-0035) widerruft sie nicht — Vorschlag unten.
- Offenes Fenster, benannt: eine offene Ereignisverbindung (I0070, I0178) überlebt den Widerruf, wenn der Verteiler sie nicht schließt — I0029 braucht dafür eine Probe.

## Pre-Mortem

- *Es ist gescheitert, weil* der Klartext in einem Protokoll oder einer Fehlerseite landete (`Authorization` im Anfrageprotokoll, Ausnahme mit Kopf). Gegenmittel: Geheimnisse durch Bauart (ADR-0017), kein Kopf-Protokoll, Marke-Test über Erfolg, Abweisung und Ausnahme.
- *…weil* ein neuer Weg versehentlich mit Key funktionierte und Passwort oder Rechte eines Boards ohne Sitzung änderte. Gegenmittel: Vorgabe „nur Sitzung“, Abtasttest über die Routentabelle mit der Liste der Wege, die Keys zulassen (Änderung der Liste ist ein sichtbarer Diff).
- *…weil* Keys für die Vergabe weiterer Keys benutzt wurden und ein Widerruf nichts nützte. Gegenmittel: Pflege der Keys nur mit Sitzung; Test mit Key an `POST`, `GET`, später `DELETE`.
- *…weil* Cookie und Key sich mischten (CSRF-Schutz umgangen, weil „Key vorhanden“ die Herkunftsprüfung ersetzte). Gegenmittel: Herkunftsprüfung unverändert vor der Authentifizierung; kein Rückfall auf das Cookie, Key setzt kein Cookie; Test mit Cookie plus ungültigem Key.
- *…weil* ein Angreifer Keys erriet oder aus der Antwortzeit ableitete. Gegenmittel: 256 Bit, Formprüfung, Index auf dem Hash (kein vergleichender Zeitkanal über Klartext); keine Unterscheidung der 401-Fälle.
- *…weil* ein Datenbankabzug alle Keys offenlegte. Gegenmittel: nur SHA-256; die Vorbilder sind nicht zu raten. (Wer die Datenbank lesen darf, ist außerhalb der Zugriffsgrenze, siehe Vision: kein direkter Zugriff.)
- *…weil* zwei parallele Anlagen die Obergrenze oder den Namen unterliefen. Gegenmittel: `UPDLOCK, HOLDLOCK`, gefilterter eindeutiger Index (2627/2601 → 409), Wettlauftest mit 20 Aufrufen.
- *…weil* ein gelöschter oder gesperrter Benutzer weiter über seinen Key handelte. Gegenmittel: die Auflösung verbindet `dbo.Benutzer`; I0021 löscht in derselben Transaktion; Test „Benutzer weg ⇒ 401“ gehört zu I0021.

## Fragen an den PO (mit Empfehlung)

1. Ein Key des Superadmin trägt Boardrechte, aber nie die Verwaltung der Instanz (Benutzer, Ablage, Signale, Klassen, Register, Zertifikate nur mit Sitzung) — gewollt? Empfehlung: ja; der Auftrag sagt „alle Rechte“, ohne den Superadmin zu bedenken, und ein verlorener Superadmin-Key soll nicht die Instanz übergeben.
2. Obergrenze 20 aktive Keys je Benutzer? Empfehlung: ja (30 Agenten im Lastprofil, ein Key je Factory und Aufgabe).
3. Keine Keys mit eingeschränktem Umfang (nur lesen, nur ein Board) in dieser Ausbaustufe? Empfehlung: ja; Widerruf und Wer-Kopf genügen, die Vision lässt keine Rechte unterhalb eines Boards zu.
4. Soll der Notweg des Superadmin (`--superadmin-passwort`, ADR-0035) zusätzlich dessen Keys widerrufen? Empfehlung: ja, als eigene Anforderung nach I0029 (der Notweg ist die Antwort auf einen Verdacht auf Kompromittierung); heute nicht Teil dieser Karte.
5. Wird I0028 zuerst über die API abgenommen und die Seite nach dem Artboard D0005 (Vorlage `ApiKeys.html` liegt vor) als eigene Bubble nachgezogen? Empfehlung: ja (wie ADR-0041).

## Quellen / Bezuege

`Dokumentation/Auftrag/kanbanE-auftrag.md` (API-Keys, Identität, Regeln für Agenten, Factory), `Dokumentation/Auftrag/Wireframes/ApiKeys.html`, Vision Leitplanken 2, 6, 11, 12, D00019 API-Key, D00018 Agent, D00013 Sitzung, WBS I0028–I0032, I0021, I0047, ADR-0006, ADR-0007, ADR-0010, ADR-0012, ADR-0017, ADR-0018, ADR-0019, ADR-0024, ADR-0035, ADR-0041, X00003, `Source/KanbanE.BL/Benutzer/Sitzungswert.cs`, `Source/KanbanE.Web/Anmeldung/Anmeldepflicht.cs`.
