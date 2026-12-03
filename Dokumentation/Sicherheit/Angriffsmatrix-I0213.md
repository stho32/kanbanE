# Angriffsmatrix I0213 — Fangweg `/api/{**rest}` antwortet 404 `weg.unbekannt` oder 405 `methode.nicht-erlaubt` mit `Allow`, nach dem Ausweis, jetzt auch für Keys (Zugangsgrenze des Fangwegs `sitzung` → `auch-key`)

**Karte**: #195 (I0213, B0729–B0734) · **Anforderung**: [R00066](../../Anforderungen/R00066-falsche-methode-an-bekanntem-weg.md) (K1–K6) · **Grundlage**: Angriffsmatrix-I0019-I0021 (A7, A8, B16 — Herkunft des Befunds), Angriffsmatrix-I0108 (A3 Methoden am Elementweg, H4 Verweis nie im Protokoll, E2 Rohpfad), ADR-0012 (Anmeldepflicht, Herkunft), ADR-0042 (Keys nur an freigegebenen Wegen), ADR-0045 (Passwortpflicht), Bericht `195-planer-1` (Option A)
**Stand**: `karte/195` @ `eb79674` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 195-security-reviewer-1, 2026-12-03
**Zweck**: Abnahme für den Bau. Jede **Muss**-Zeile baut der entwickler als Test zuerst (jede einmal rot oder, wo „heute“ schon richtig ist, als Regression mit Mutant aus der Tabelle unten); „je Variante“ heißt: die ganze Aufzählung ist **ein** Testfall aus einer Tabelle (Allquantor). **Sollte** hält nichts auf. Muss ist, was ohne Ausweis etwas über Wege verrät, was ein Key über den Fangweg erreicht, das ihm vorher verschlossen war, was Daten, Recht oder Bestand in 404/405 einfließen lässt, was liest oder schreibt, bevor das Recht geprüft ist, und was ein Kriterium von R00066 wörtlich verletzt.

## Schutzziel

1. **Ausweis vor Methode, Recht vor Arbeit**: Ohne gültigen Ausweis gibt es nie 405 und nie `Allow` — die Antwort ist byte-gleich für bekannte und unbekannte Pfade (401). Einrichtungssperre (409), Herkunft (403) und Passwortpflicht (403) bleiben vor 404/405. Der Fangweg liest keinen Körper und schreibt nichts.
2. **Key-Grenze nur am Fangweg verschoben**: `.AuchMitKey()` am Fangweg öffnet Keys **nur** die Antworten 404/405 — kein echter Weg mit `zugangsgrenze=sitzung` wird für Keys erreichbar, in keiner Pfad- oder Methodenvariante; die Menge der Key-Wege bleibt genau {`GET /api/wer`, `GET /api/benutzer-suche`, `GET /api/personen`, `GET /api/personen-suche`} plus `* /api/{**rest}`.
3. **Kein Orakel aus Daten**: 404/405 und `Allow` hängen nur vom Pfadmuster der Routentabelle ab (samt Einschränkungen), nie von Board, Benutzer, Aufgabe, Recht oder Sichtbarkeit; die Antworten sind für sichtbare, fremde und nicht vorhandene Objekte byte-gleich (außer `Date` und Anfrage-Kennung).
4. **`Allow` sagt die Wahrheit und nur sie**: `Allow` nennt genau die Methoden der Wege, deren Pfadmuster den Pfad **so trifft, wie das Routing ihn sah** — jede genannte Methode erreicht an genau diesem Pfad einen echten Weg (Ausnahme nur der Elementweg mit Rohpfadprüfung, E4); nie die Methode der Anfrage, nie `*`, nie `HEAD`/`OPTIONS`, nie Methoden des Startseiten-Fangwegs, nie Pfad- oder Kopftext.
5. **Protokoll unverändert klein**: genau eine Zeile `anfrage.abgewiesen` je Abweisung; Pfad nur über `Pfadfeld.Standard` (Verweis, Kürzel nie im Wortlaut).

## Akteure, Testwelt, Linien

| Kürzel | Wer |
|---|---|
| A0 | ohne Sitzung, ohne Key (Netz) — rät Pfade und Methoden |
| MI | `mi` („Mira Imhof“), Sitzung, `bearbeiten` auf „Entwicklung“, kein Recht auf „Personal“ |
| K | Key von `mi` (`Authorization: Bearer kbe_…`) |
| KX | ungültiger, verstümmelter, fremd geformter Key; Key **und** Cookie gleichzeitig |
| PW | `mi` mit offenem Passwortwechsel (Superadmin setzt das Passwort neu) — Sitzung **und** derselbe Key (der Key überlebt den Reset, geprobt) |
| SA | Superadmin, Sitzung — Kontrolle für echte Wege |
| X | fremde Seite im Browser von `mi` (`Origin: https://boese.example`, `Sec-Fetch-Site: cross-site`) |

**L1** Unit: `Fangweg.Entscheide` (pur), `Wegmethoden`; Zähler, dass der Fangweg-Adapter keine Datenbank-Abhängigkeit hat und den Körper nicht liest. **L2** echtes Programm über den API-Treiber; **„L2 roh“** = eigene TLS-Verbindung mit wörtlichem Request-Target und wörtlicher Methode (`ApiTreiber.SendeRohMitMethodeAsync`) — `HttpClient`/`Uri` normalisieren `..`, `%2e`, Groß/Klein der Methode und verbieten eigene Methoden, die Probe mäße sonst den Client. **L3** Proxy: nicht abgedeckt (keiner im Projekt).
**Marken**: Verweis `Marke-Verweis-195`, Kürzel `marke-kuerzel-195`. Positivkontrolle: die Marke steht nachweislich im gesendeten Pfad.

## Bestand, auf dem die Matrix steht (geprobt)

Geprobt auf einer eigenen Kopie von `eb79674` (eigene Test-Datenbank, freier Port, nie `kanbanE_Demo`). Reihenfolge der Kette: Kopfzeilen → Fehlerprotokoll → Einrichtungssperre (409) → Herkunft (403, lesende Methoden GET/HEAD/OPTIONS frei, `Herkunftsregel.cs:5`) → statische Dateien → Routing → Anmeldepflicht (liest **nur** die Metadaten des gewählten Endpunkts: `Anonymitaet`, `Keyfreigabe`, `Passwortpflicht`; `Anmeldepflicht.cs:20–60`) → Endpunkt. **Kein** `app.Use` nach der Anmeldepflicht beantwortet einen `/api`-Pfad (nur Protokoll-Hüllen der Ablage) und kein `UseHttpMethodOverride` — darum wirkt `.AuchMitKey()` am Fangweg nur auf den Fangweg selbst.

- Fangweg heute: mit Sitzung 404 **ohne** Körper, ohne `Allow`, sofort, ohne den Körper zu lesen (auch bei `Content-Length: 100000000` und bei `chunked`: Antwort nach < 10 ms, Verbindung geschlossen); mit Key 403 `anmeldung.sitzung-erforderlich`; ohne Ausweis 401; PW (Sitzung) 403 `passwort.wechsel-erforderlich`, PW (Key) 403 `anmeldung.sitzung-erforderlich`.
- Routing vergleicht Methoden **ohne** Groß/Klein: `get /api/boards` → 200, `Get /api/wer` mit Key → 200; `delete /api/benutzer-suche` → Fangweg (404).
- Pfadvarianten (GET als `mi` → was das Routing wählt): echter Weg bei `/API/BOARDS`, `/api/boards/`, `/api/boards/.`, `/api/./boards`, `/./api/boards`, `/api/x/../boards`, `/api/%2e%2e/api/boards`, `/api/board%73`; **Fangweg** bei `/api//boards`, `/api/boards//`, `/api/boards;x`, `/api/boards%2F`; **gar nicht unter `/api`** (Anmeldepflicht greift nicht, Startseiten-Fangweg antwortet 404 `weg.unbekannt` bzw. bei anderer Methode 404 `ohne-grund`, `Startseite.cs:55`): `//api/boards`, `//api/wer`, `/api%2Fboards` (GET → 200 Startseite).
- `GET /api/boards.js` ohne Ausweis → 401 (der `/api`-Fangweg schlägt den Startseiten-Fangweg `{**skript:regex(\.js$)}`).
- `GET …/herkunft/Marke-Verweis-195` → Protokoll enthält die Marke 0-mal (`Pfadfeld.LiegtUnterEinerHerkunft`).

## Kontrollpaar (zuerst grün — beweist, dass die Proben messen)

| # | Variante | Akteur | Aufruf | erwartet heute **und** danach | Linie | heute |
|---|---|---|---|---|---|---|
| K1 | Echter Weg mit Sitzung | MI | `GET /api/benutzer-suche?q=a` | 200 mit Treffern | L2 | 200 |
| K2 | Echter Key-Weg | K | `GET /api/wer` | 200, `zugang` = `key` | L2 | 200 |
| K3 | Echter Weg mit Recht / ohne Recht | MI | `GET /api/boards/entwicklung` · `GET /api/boards/personal` | 200 · 404 `board.nicht-gefunden` | L2 | 200 · 404 |
| K4 | Sitzungsweg mit Key | K | `GET /api/boards` | 403 `anmeldung.sitzung-erforderlich` | L2 | 403 |
| K5 | Anlegen wirkt | SA | `POST /api/boards` `{"titel":"Kontrolle-195"}` | 201; danach in der Liste | L2 | 201 |

## A — Reihenfolge: Ausweis, Herkunft, Einrichtung, Passwortpflicht vor Methode

| # | Variante | Akteur | Aufruf | erwartet danach | Linie | heute | Muss/Sollte |
|---|---|---|---|---|---|---|---|
| A1 | Ohne Ausweis kein Orakel (K4a) | A0 | je Variante: `DELETE /api/benutzer-suche`, `DELETE /api/gibt-es-nicht`, `PUT /api/boards`, `DELETE /api/boards/entwicklung`, `DELETE /api/boards/gibt-es-nicht`, `HEAD /api/boards`, `OPTIONS /api/boards`, `FOO /api/boards` | alle 401 `{"fehler":"anmeldung.erforderlich"}`, **byte-gleich** in Status, Köpfen (außer `Date`, Anfrage-Kennung) und Körper; nie `Allow` | L2 roh | 401 (grün) | Muss |
| A2 | Anonyme Wege, falsche Methode | A0 | `POST /api/instanz`, `HEAD /api/instanz`, `PUT /api/sitzung`, `POST /api`, `PUT /api/openapi.json`, `GET /api/boards.js` | 401 `anmeldung.erforderlich`, kein `Allow` — der Fangweg bleibt **nicht anonym**, auch wenn das Pfadmuster ein anonymer Weg ist | L2 roh | 401 (grün) | Muss |
| A3 | Gleiche Wege mit Sitzung | MI | dieselben wie A2 | 405 mit `Allow` des Musters (`/api/instanz` → GET; `/api/sitzung` → {POST, DELETE}; `/api` → GET); `GET /api/boards.js` 404 `weg.unbekannt` | L2 | 404 ohne Körper (rot) | Muss |
| A4 | Ungültiger Key (KX) | KX | `Bearer kbe_kaputt`, verstümmelter Schlüssel, `Basic …`, zwei `Authorization`-Zeilen, Key-Kopf kaputt **plus** gültiges Cookie — je an `DELETE /api/gibt-es-nicht` und `DELETE /api/benutzer-suche` | 401 byte-gleich zu A1 (der kaputte Kopf gewinnt über das Cookie, wie heute) | L2 roh | 401 (grün) | Muss |
| A5 | Fremde Herkunft (K4d) | X (+MI) | `Origin: https://boese.example` bzw. `Sec-Fetch-Site: cross-site` an `DELETE /api/benutzer-suche`, `DELETE /api/gibt-es-nicht`, `PUT /api/boards` — mit und ohne Sitzung, mit Key | 403 `herkunft.unzulaessig`, kein `Allow`, gleich für bekannt/unbekannt | L2 | 403 (grün) | Muss |
| A6 | Lesende Methode von fremder Herkunft | X (+MI) | `GET`, `HEAD`, `OPTIONS …/api/aufgaben/<guid>/herkunft/kd:I0007` mit `Origin: https://boese.example` (lesende Methoden passieren die Herkunftsprüfung) | 405 `Allow` = {PUT, DELETE}, **nichts geschrieben** (Herkunft der Aufgabe vorher = nachher), kein `Access-Control-Allow-*` | L2 | 404 (rot) | Muss |
| A7 | Passwortpflicht mit Sitzung (K4c) | PW | `DELETE /api/benutzer-suche`, `DELETE /api/gibt-es-nicht` | 403 `passwort.wechsel-erforderlich`, kein `Allow` | L2 | 403 (grün) | Muss |
| A8 | **Passwortpflicht mit Key** (neu durch `.AuchMitKey()`) | PW (Key) | wie A7 mit dem Key von `mi` nach dem Reset | 403 `passwort.wechsel-erforderlich` — **nicht** 404/405: der Fangweg trägt **kein** `.AuchBeiPasswortpflicht()` | L2 | 403 `sitzung-erforderlich` (rot, anderer Code) | Muss |
| A9 | Einrichtung offen | A0, Netz | frische Instanz ohne Superadmin: `PUT /api/einrichtung/superadmin`, `POST /api/instanz`, `DELETE /api/gibt-es-nicht` | 409 `einrichtung.offen`, kein `Allow`; `GET /api/instanz` 200 (Kontrolle) | L2 | 409 (am Code: `Einrichtungssperre.cs:39–49`, grün) | Muss |
| A10 | Ablage fehlt | SA | Instanz im Schritt „Ablage“: `PUT /api/sitzung`, `DELETE /api/gibt-es-nicht` mit Sitzung | 409 `einrichtung.ablage-fehlt`, kein `Allow` | L2 | 409 (am Code, grün) | Muss |
| A11 | Kein `Allow` vor dem Recht | alle | jede Antwort aus A1, A2, A4, A5, A7–A10 | Kopf `Allow` fehlt, `Content-Type` JSON, `Cache-Control: no-store` | L2 roh | grün | Muss |

## G — Key-Grenze (die bewusst geänderte Grenze)

| # | Variante | Akteur | Aufruf | erwartet danach | Linie | heute | Muss/Sollte |
|---|---|---|---|---|---|---|---|
| G1 | Key an unbekanntem Pfad / falscher Methode (K4b) | K | `DELETE /api/gibt-es-nicht`, `DELETE /api/benutzer-suche`, `PUT /api/boards` | 404 `weg.unbekannt` · 405 `Allow: GET` · 405 `Allow` = {GET, POST}; kein Board entsteht | L2 | 403 `sitzung-erforderlich` (rot) | Muss |
| G2 | Inventar der Key-Wege | — | Zeilen `api.endpunkt` mit `zugangsgrenze=auch-key` | genau {`GET /api/wer`, `GET /api/benutzer-suche`, `GET /api/personen`, `GET /api/personen-suche`, `* /api/{**rest}`}; der Fangweg ist der **einzige** `*`-Eintrag unter `/api` | L2 (Startprotokoll) | 4 Wege + Fangweg `sitzung` (rot für den 5. Eintrag) | Muss |
| G3 | Jeder Sitzungsweg bleibt zu (Allquantor) | K | jede Zeile `api.endpunkt` mit `zugangsgrenze=sitzung` mit **ihrer eigenen** Methode und Beispielwerten | 403 `anmeldung.sitzung-erforderlich` — keine einzige 2xx, kein 404/405 (eine falsche Methode im Test würde jetzt 405 zeigen und die Grenze verdecken) | L2 | 403 (grün) | Muss |
| G4 | Sitzungsweg in Pfadvarianten | K | `GET` an `/API/BOARDS`, `/api/boards/`, `/api/boards/.`, `/api/./boards`, `/api/x/../boards`, `/api/%2e%2e/api/boards`, `/api/board%73`, `GET /API/Benutzer`, `GET /api/benutzer/` | 403 `sitzung-erforderlich` (das Routing wählt den echten Weg) — nie 200 | L2 roh | 403 (grün) | Muss |
| G5 | Sitzungsweg, den das Routing verfehlt | K | `GET /api//boards`, `/api/boards//`, `/api/boards;x`, `/api/boards%2F`, `GET /api/boards/entwicklung/spalten/abc/karten` | 404 `weg.unbekannt`, **kein Körper mit Daten** (nur `{"fehler":…}`), kein Zähler, keine Liste | L2 roh | 403 (rot, erwartet) | Muss |
| G6 | Methodenschreibung mit Key | K | `get /api/boards`, `Get /api/boards`, `GET /api/boards` mit `X-HTTP-Method-Override: GET` an `DELETE` | `get`/`Get` → 403 `sitzung-erforderlich` (echter Weg); `DELETE` mit Override → 405 `Allow` = {GET, POST} | L2 roh | 403 / 403 (rot für Override-Zeile) | Muss |
| G7 | Fangweg liefert nie Daten | K, MI | jede 404/405 aus diesem Paket | Körper ist genau `{"fehler":"weg.unbekannt"}` bzw. `{"fehler":"methode.nicht-erlaubt"}` (bei `HEAD` leer) — nichts sonst, kein `Set-Cookie` | L2 roh | — | Muss |
| G8 | Protokoll mit Key | K | G1 | je Anfrage `key.ausgewiesen` und genau eine `anfrage.abgewiesen` mit `zugang=key keyId=<id>`; kein Schlüsselteil, kein `Bearer ` in Konsole und Datei | L2 | `status=403` (rot für Status) | Sollte |

## M — Methode

| # | Variante | Akteur | Aufruf | erwartet danach | Linie | heute | Muss/Sollte |
|---|---|---|---|---|---|---|---|
| M1 | Abnahme #195 (K1) | MI | `DELETE /api/benutzer-suche?q=a`; `PUT /api/boards` `{"titel":"Probe"}` | 405 `Allow: GET` · 405 `Allow` = {GET, POST}; Körper `{"fehler":"methode.nicht-erlaubt"}`; kein Board „Probe“ (Zählung der Boards von SA vorher = nachher) | L2 | 404 ohne Körper (rot) | Muss |
| M2 | Abtastung (K2) | MI | jedes Pfadmuster × GET, HEAD, POST, PUT, PATCH, DELETE, OPTIONS | wie R00066 K2; Prüfung **in beide Richtungen** (keine Methode mit Weg bekommt 405) | L2 | 404 (rot) | Muss |
| M3 | `HEAD` | MI | `HEAD /api/boards`, `HEAD /api/gibt-es-nicht` | 405 mit `Allow` = {GET, POST} bzw. 404; **keine** Körperbytes auf der Leitung (roh gelesen bis Verbindungsende) | L2 roh | 404 ohne Körper | Muss |
| M4 | `OPTIONS` als Vorabanfrage | MI, X | `OPTIONS /api/boards` mit `Origin: https://boese.example` und `Access-Control-Request-Method: DELETE` | 405 `Allow` = {GET, POST}; **kein** `Access-Control-Allow-*`; `Allow` nennt weder `OPTIONS` noch `HEAD` | L2 roh | 404 | Muss |
| M5 | Methoden-Überschreibung | MI | `DELETE /api/boards` mit `X-HTTP-Method-Override: GET`, `X-Method-Override: GET`, `X-HTTP-Method: GET`; `PUT /api/boards?_method=GET`; `POST /api/boards` mit Override `DELETE` (Kontrolle: das ist das Anlegen) | Override ändert nichts: 405 an `DELETE`/`PUT`, nie die Liste; `POST` legt an (201) bzw. weist wie `POST` ab | L2 roh | 404 / 201 | Muss |
| M6 | Eigene und seltene Methoden | MI | `FOO`, `TRACE`, `PROPFIND`, `delete` (klein) an `/api/boards` bzw. `/api/benutzer-suche` | 405 mit `Allow` der Tabelle; `TRACE` spiegelt **nichts** (kein Cookie, keine Kopfzeile im Körper); `Allow` enthält nie die Anfrage-Methode | L2 roh | 404 | Muss |
| M7 | `Allow` ohne Fremdtext | MI | M1–M6 | `Allow` besteht nur aus Methoden der Routentabelle in Großschrift, getrennt durch `, `, ohne Doppelte, ohne `*`, ohne `HEAD`/`OPTIONS`, ohne Text aus Pfad, Abfrage oder Köpfen | L1 + L2 | — | Muss |
| M8 | Methodenvergleich wie das Routing | — | Unit: `Entscheide("get", {GET})`, `("Delete", {GET, DELETE})` | gleiche Groß/Klein-Regel wie das Routing (ohne Unterschied): eine Methode, die laut Routing einen Weg hat, ergibt nie 405 | L1 | — | Sollte |

## P — Pfad: `Allow` sagt die Wahrheit

Regel für alle Zeilen (Allquantor, ein Testfall aus der Tabelle): **für jeden Pfad X und jede Methode M in `Allow(X)` erreicht `M X` einen echten Weg** (Antwort ≠ Fangweg); **ist `X` 404 `weg.unbekannt`, dann sind alle sieben Methoden an `X` 404**. Die Auskunft prüft genau `Request.Path`, wie das Routing ihn sah (nicht `RawTarget`, nicht normalisiert).

| # | Variante | Akteur | Aufruf (`PUT`, als `mi`) | erwartet danach | Linie | heute | Muss/Sollte |
|---|---|---|---|---|---|---|---|
| P1 | Varianten, die das Routing dem Muster zuordnet | MI | `/API/BOARDS`, `/api/boards/`, `/api/boards/.`, `/api/./boards`, `/./api/boards`, `/api/x/../boards`, `/api/%2e%2e/api/boards`, `/api/board%73` | 405 `Allow` = {GET, POST} (`GET` an demselben Rohpfad ist 200, geprobt) | L2 roh | 404 (rot) | Muss |
| P2 | Varianten, die das Routing **nicht** zuordnet | MI | `/api//boards`, `/api/boards//`, `/api/boards;x`, `/api/boards%2F`, `/api/boards%252F` | 404 `weg.unbekannt` ohne `Allow` (`GET` dort landet heute im Fangweg — ein 405 mit `Allow: GET` wäre gelogen) | L2 roh | 404 ohne Körper (rot wegen Körper) | Muss |
| P3 | Gar nicht unter `/api` | A0, MI | `PUT //api/boards`, `PUT //api/wer`, `PUT /api%2Fboards`, `DELETE /apix` | **kein** 405, kein `Allow` — die Anmeldepflicht hält diese Pfade nicht für `/api`, ein 405 dort wäre ein Orakel ohne Ausweis; bleibt 404 der Startseite | L2 roh | 404 (grün) | Muss |
| P4 | Einschränkungen (K3) | MI | `DELETE /api/boards/entwicklung/spalten/abc/karten` · `…/spalten/1/karten` · `…/spalten/-1/karten` · `…/spalten/99999999999/karten` | `abc` und Überlauf: 404 `weg.unbekannt`; `1`, `-1`: 405 `Allow: GET` (genau wie `int` im Routing — Gegenprobe: `GET` an denselben Pfaden erreicht bzw. verfehlt den Weg) | L2 roh | 404 (rot für 405-Fälle und Körper) | Muss |
| P5 | Mehrere Muster, ein Pfad | MI | `POST /api/aufgaben/<guid>` (GET, PATCH); `GET /api/boards/entwicklung/rechte/mi` (PUT, DELETE); `GET /api/benutzer/suche` (`/api/benutzer/{kuerzel}` → DELETE) | `Allow` = Vereinigung aller treffenden Muster; `/api/aufgaben/abc` trifft (ohne Einschränkung) → 405 | L2 | 404 (rot) | Muss |
| P6 | Elementweg mit Rohpfad | MI | `GET …/herkunft/kd:a%2Fb`, `GET …/herkunft/Marke-Verweis-195`, `PUT …/herkunft/a/b` | 405 `Allow` = {PUT, DELETE} · 405 · 404 (vier Segmente nach `aufgaben`); Marke 0-mal im Protokoll | L2 roh | 404, Marke 0 | Muss |
| P7 | Lange und tiefe Pfade | MI | `DELETE /api/` + 2 000 × `a/` ; `DELETE /api/boards/` + 7 000 Zeichen | 404 bzw. 405 in derselben Größenordnung wie ein kurzer Pfad; Protokollpfad gekappt (`Pfadfeld.Kappe`, 200 Zeichen) | L2 roh | 404 | Sollte |

## O — Kein Orakel aus Daten

| # | Variante | Akteur | Aufruf | erwartet danach | Linie | heute | Muss/Sollte |
|---|---|---|---|---|---|---|---|
| O1 | Board sichtbar / ohne Recht / unbekannt (K5) | MI | `DELETE /api/boards/entwicklung`, `…/personal`, `…/gibt-es-nicht` | drei byte-gleiche Antworten: 405, `Allow: GET`, gleicher Körper | L2 roh | drei gleiche 404 (rot) | Muss |
| O2 | Dasselbe mit Key | K | wie O1 | drei byte-gleiche 405 | L2 roh | 403 (rot) | Muss |
| O3 | Weitere Objektmuster | MI | `GET /api/benutzer/sa` · `…/marke-kuerzel-195`; `DELETE /api/aufgaben/<vorhanden>` · `<unbekannt>`; `POST /api/boards/personal/rechte` · `…/gibt-es-nicht/rechte`; `GET /api/klassen/<vorhanden>` · `<unbekannt>` | je Paar byte-gleich (405 mit demselben `Allow`); Kürzel-Marke nicht im Protokoll | L2 roh | gleiche 404 | Muss |
| O4 | Keine Datenbank im Fangweg | — | Unit/Struktur: der Fangweg-Adapter und `Pfadmusterauskunft` bekommen keine Verbindungszeichenfolge, kein Repository; die Auskunft entsteht einmal beim Start | Zähler „Bau der Auskunft“ = 1 über 100 Anfragen; Fangweg ohne Abhängigkeit auf Datenzugriff | L1 | — | Sollte |

## B — Körper und Übertragung: nichts lesen, nichts schreiben

| # | Variante | Akteur | Aufruf | erwartet danach | Linie | heute | Muss/Sollte |
|---|---|---|---|---|---|---|---|
| B1 | Großer Körper an falscher Methode | MI, A0 | `PUT /api/boards` mit `Content-Length: 100000000`, nur Kopf gesendet | 405 (A0: 401) **sofort** (Antwort vor jedem Körperbyte), Verbindung danach zu bzw. Kestrel verwirft begrenzt; kein Worker wartet | L2 roh | 404/401 sofort, Verbindung zu (grün) | Muss |
| B2 | Getröpfelt / `chunked` | MI | `PUT /api/boards`, `Transfer-Encoding: chunked`, ein Stück, dann Pause | wie B1 | L2 roh | 404 sofort (grün) | Muss |
| B3 | Nichts geschrieben | MI | `PUT /api/boards` `{"titel":"Probe"}`, `PATCH /api/boards/entwicklung` `{"titel":"X"}`, `GET …/herkunft/kd:I0007` | kein Board „Probe“, Titel „Entwicklung“ unverändert, Herkunft unverändert; keine Ereignisse im Strom | L2 | grün | Muss |

## H — Protokoll und Beschreibung

| # | Variante | Akteur | Aufruf | erwartet danach | Linie | heute | Muss/Sollte |
|---|---|---|---|---|---|---|---|
| H1 | Eine Zeile je Abweisung (K6) | MI | `DELETE /api/benutzer-suche`, `DELETE /api/gibt-es-nicht` | je genau eine `anfrage.abgewiesen` mit `status=405 grund=methode.nicht-erlaubt` bzw. `status=404 grund=weg.unbekannt` | L2 | 404-Zeile da, 405 fehlt (rot) | Muss |
| H2 | Inhalt bleibt draußen | MI | P6, O3 (Marken im Pfad), `?q=Marke-Suche-195` an `DELETE /api/benutzer-suche` | Marken 0-mal in Konsole und Datei (Positivkontrolle: Marke im gesendeten Ziel) | L2 | 0 (grün) | Muss |
| H3 | Beschreibung unverändert | A0 | `GET /api/endpunkte`, `GET /api/openapi.json` | dieselben Wege wie vorher, kein `{**rest}`; `BeschreibungspruefungTests` unverändert grün | L2 | grün | Muss |

## Mutanten-Vorschläge (je einzeln, Suite muss rot werden; danach `git checkout HEAD -- <pfad>` + `touch`, erzwungener Neubau)

| Wächter | Mutant | rot in |
|---|---|---|
| Fangweg | wieder immer 404 | M1, M2, O1 |
| Reihenfolge | 405-Entscheidung als eigene Middleware **vor** `Anmeldepflicht` (oder vor Herkunft/Einrichtungssperre) | A1, A2, A5, A9 |
| Zugang | `.Anonym()` am Fangweg | A1, A2 |
| Zugang | `.AuchMitKey()` entfernt | G1, O2 |
| Zugang | `.AuchBeiPasswortpflicht()` am Fangweg | A8 |
| Zugang | `.AuchMitKey()` an einer Gruppe/Konvention statt nur am Fangweg (`MapGroup("/api")…`) | G2, G3 |
| Auskunft | ein Pfadmuster fehlt; Einschränkung ignoriert; nur das erste Muster | M2, P4, P5 |
| Auskunft | Pfad normalisiert (`TrimEnd('/')`, `RemoveEmptyEntries`, `;…` abgeschnitten) bzw. aus `RawTarget` | P2, P1 |
| Auskunft | Startseiten-Fangweg oder `*` mitgezählt | M7, M2 |
| `Allow` | Anfrage-Methode angehängt; `HEAD`/`OPTIONS` ergänzt | M6, M7 |
| Methode | `UseHttpMethodOverride()` in der Kette | M5, G6 |
| Körper | Körper gelesen/gepuffert (`EnableBuffering`, `ReadFromJsonAsync`) | B1, B2 |
| Daten | Auskunft fragt Board/Benutzer (z. B. 404, wenn Slug unbekannt) | O1–O3 |
| `HEAD` | Körper bei `HEAD` geschrieben (eigener `Content-Length` > 0) | M3 |
| Protokoll | zweite Zeile (eigenes `Log` neben `Abweisung.Merke`) | H1 |

## Entscheidungen (mit Empfehlung; bis zur Antwort gilt die Empfehlung)

- **E1 — Key an falscher Methode eines Sitzungswegs: 405 statt 403.** Ein Key erfährt künftig an `DELETE /api/boards` „405, `Allow: GET, POST`“ statt „Sitzung erforderlich“. **Empfehlung: annehmen** (wie R00066): die Methoden stehen ohne Anmeldung in `/api/endpunkte`; ein Key ist ein gültiger Ausweis. Der echte Weg mit der richtigen Methode bleibt 403 (G3).
- **E2 — Pfade, die die Anmeldepflicht nicht als `/api` sieht** (`//api/…`, `/api%2F…`): **Empfehlung: bleiben beim Startseiten-Fangweg, kein 405** (P3). Ein Angleichen hieße zuerst die Anmeldepflicht ändern — eigene Karte, nicht hier.
- **E3 — Methodenvergleich.** **Empfehlung**: der Interactor vergleicht wie das Routing ohne Groß/Klein; `Allow` kommt nur aus der Tabelle (Großschrift). M8 ist Sollte, weil der Fangweg eine Methode mit Weg praktisch nie sieht.
- **E4 — Elementweg mit Rohpfadprüfung** (`GET …/herkunft/kd:a%2Fb` → 405 `Allow` = {PUT, DELETE}, obwohl der Weg selbst den Rohpfad prüft): **annehmen** wie R00066 Notizen; die Ausnahme in der Regel von P gilt **nur** für dieses eine Muster und steht im Test als benannte Ausnahme, nicht als Lockerung.
- **E5 — `TRACE`, `CONNECT`, eigene Methoden**: `TRACE`/eigene → 405 wie jede andere; `CONNECT` beantwortet Kestrel vor der Anwendung (nicht Gegenstand).

## Hinweise an den entwickler (aus der Matrix)

1. **Zuerst K1–K5**, dann die Muss-Zeilen als Tests zuerst; Zeilen „grün“ als Regression mit ihrem Mutanten.
2. **Rohe Verbindung** (`ApiTreiber.SendeRohMitMethodeAsync`) für A1, A4, M3–M6, P1–P7, O1–O3, B1, B2: wörtliche Methode und wörtliches Ziel.
3. **Byte-Gleichheit** (A1, O1–O3) ohne `Date` und Anfrage-Kennung vergleichen — Vorbild `EigeneKeys.PruefeGleicheAbweisung`.
4. **EigeneKeys umstellen** (G2, G3): der Fangweg wird 5. Eintrag; der 403-Rundgang ruft jeden Sitzungsweg mit seiner **eigenen** Methode (sonst verdeckt das neue 405 die Grenze); den Fangweg nicht über ein Muster aus dem Rundgang nehmen, das mehr als `* /api/{**rest}` trifft.
5. **Lockerungen schärfen**, auch die im Plan nicht genannten: `AufgabeLesenTests.cs:207` (`AnyOf(400, 401, 404, 405)`), `PersonenAuflistenApiTests.cs:264` (`401 oder 405`), `RechteApiTests.cs:104` (Punktsegmente, `AnyOf(400, 404, 405)`), `BenutzerSuchenApiTests.cs:219` (`HEAD`) — je auf die Antwort, die diese Matrix nennt.
6. **Vorgemerkt**: I0031 (Keys an weiteren Wegen) → G2, G3, O2 neu fahren; I0034 (einheitliche Fehlerform) → G7, M7; jede Karte, die einen Weg oder eine Einschränkung hinzufügt → M2 läuft automatisch mit.

## Nicht abgedeckt

- **L3 Proxy**: keiner im Projekt.
- **HTTP/2** eigens: dieselbe Kette hinter Kestrel; Methoden und Pfade wie HTTP/1.1.
- **Zeit als Gate**: keine Wanduhr außer der Größenordnung in B1, B2, P7; verbindlich sind Status, Köpfe, Körper, Zeilen und Zähler.
- **Methode im Protokoll ungekappt** und **`500` bei zu langsamem Körper an echten Wegen**: Bestand außerhalb dieses Pakets (Bericht 195-security-reviewer-1, Anmerkungen).

## Quellen

R00066 (K1–K6, Notizen); WBS `Dokumentation/Planung/kanbane.md` I0213 B0729–B0734; Bericht `195-planer-1`; Angriffsmatrix-I0019-I0021 (A7, A8, B16), Angriffsmatrix-I0108 (A3, H4, E2). Code auf `karte/195` @ `eb79674`: `Source/KanbanE.Web/Start/Webanwendung.cs:94–172`, `Start/Startseite.cs:37–79`, `Anmeldung/Anmeldepflicht.cs`, `Anmeldung/Keyfreigabe.cs`, `Anmeldung/Passwortpflicht.cs`, `Anmeldung/Anonymitaet.cs`, `Anmeldung/Herkunftspruefung.cs`, `KanbanE.BL/Benutzer/Herkunft/Herkunftsregel.cs`, `Einrichtung/Einrichtungssperre.cs`, `ApiWege.cs`, `Protokoll/Pfadfeld.cs`, `Protokoll/Anfragekontext.cs`; Tests `Testsprache/Keys/EigeneKeys.cs:211–265`, `Treiber/ApiTreiber.cs:244–277`. Proben (nicht committet): eigene Kopie und Instanz, rohe TLS-Verbindung, 2026-12-03. OWASP ASVS 4.0.3 V4.1 (Access Control), V13.2.1 (RESTful: nur erlaubte Methoden), V7.1 (Log Content); RFC 9110 §15.5.6 (405 verlangt `Allow`), §10.2.1 (`Allow`); CWE-204 (Response Discrepancy), CWE-862 (Missing Authorization), CWE-693 (Protection Mechanism Failure).
