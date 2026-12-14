# Angriffsmatrix I0163 — Thema je Benutzer (`vorlieben` in `GET /api/wer`, neuer Weg `PATCH /api/wer/vorlieben`, Tabelle `dbo.Benutzervorliebe`, Gerätespiegel `kanbanE.anzeige`, `thema-start.js`)

**Karte**: #163 (I0163 Thema und Anzeige-Vorlieben je Benutzer; F0038 Thema je Benutzer wählen, B0965–B0973; F0039 Kontrast, ohne Zugriffsgrenze) · **Anforderung**: [R00099](../../Anforderungen/R00099-thema-je-benutzer.md) · **Grundlage**: ADR-0060, A00107, A00108, ADR-0012 (Anmeldepflicht, Herkunft), ADR-0042 (Keys nur an freigegebenen Wegen), PO-Entscheidungen zu #163 (`AI-Team/po-entscheidungen.md` Z. 297–300), Berichte 163-architekt-1, 163-planer-1
**Stand**: `karte/163` @ `f8de1f3d` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 163-security-reviewer-1, 2026-12-08
**Zweck**: Abnahme für B0969 (`PATCH`), B0968 (`GET /api/wer`), B0970/B0971 (`vorlieben.js`, `thema-start.js`) und B0965/B0966 (Tabelle, Zugriff). Jede **Muss**-Zeile baut der entwickler als Test zuerst (jede einmal rot); „je Variante“ heißt: die ganze Aufzählung ist **ein** Testfall aus einer Tabelle. **Sollte** hält nichts auf. Muss ist nur, was eine Sicherheitsverletzung oder einen Nutzerschaden bedeutet (fremde Vorlieben lesen oder setzen, Schreiben mit Key oder von fremder Seite, Markup- oder Attributinjektion aus dem Gerätespiegel, Skriptausführung, Speicher- oder Datenbankbindung ohne Konto, Fehler 500 im Normalbetrieb, Anzeige hängt nach Fehler im falschen Zustand).

## Schutzziel

1. **Eine Vorliebe gehört genau einer Person.** Der Benutzer steht **nur** in der Sitzung. Kein Pfadteil, keine Abfrage, kein Körperfeld, kein Kopf wählt einen Benutzer; nicht lesen, nicht setzen. Das Thema von `mi` sieht `jb` nie, nicht in der Antwort, nicht im Ereignisstrom, nicht im Protokoll.
2. **Ein Key ist ein Ausweis, kein Recht zum Umstellen**: der Key von `mi` **liest** das eigene Thema (`GET /api/wer` ist `.AuchMitKey()`), **schreibt** nicht (`PATCH` ohne `.AuchMitKey()` → 403 `anmeldung.sitzung-erforderlich`) und fällt bei Fehler nie auf ein Cookie zurück.
3. **Ein Schreibweg mit Cookie ist ein Schreibweg**: die globale Herkunftsprüfung (`Herkunftspruefung`, `Herkunftsregel`) gilt für `PATCH` wie für `POST`/`PUT`; eine fremde Seite im Browser von `mi` stellt kein Thema um.
4. **Feste Feldliste, feste Wertemenge**: der Körper kennt genau `thema` mit `system`, `hell`, `dunkel`. Alles andere ist 400, ohne dass etwas geschrieben, geloggt oder zurückgespiegelt wird. Es gibt **keine** Spalte, kein Feld und keine Antwort für „Signale oben“ (PO #163: kommt mit I0069) und keinen offenen Schlüsselraum.
5. **Der Gerätespiegel ist Eingabe aus fremder Hand.** `localStorage` ist vom Benutzer, von Erweiterungen, von anderem Skript im selben Ursprung und von einem kaputten früheren Stand beschreibbar. Aus `kanbanE.anzeige` (und aus dem `storage`-Ereignis, und aus einer Serverantwort, die nicht zum Vertrag passt) wird **nur** eines der zwei Wörter `light`/`dark` oder gar kein Attribut; nie ein fremder Text im DOM, nie ein Fehler, der die Seite anhält.
6. **Die CSP bleibt `script-src 'self'`**: `thema-start.js` ist eine **Datei** der Anwendung, kein Inline-Skript, kein Nonce, kein Hash, kein `'unsafe-inline'`/`'unsafe-eval'`; ein erstes Zeichnen ohne hellen Zug darf nie durch Lockerung der CSP erkauft werden.
7. **Nichts über die Person ohne Ausweis**: ohne Sitzung kein Thema, keine Kennung, kein Unterschied zwischen „Person gibt es nicht“ und „Sitzung abgelaufen“; der Gerätespiegel enthält nur das Thema, nie eine Kennung.
8. **Verfügbarkeit**: ein Weg ohne Konto bindet weder Datenbank noch Speicher; ein Angemeldeter bindet mit einem Körper höchstens 16 KiB + Rahmen und höchstens **eine** Zeile (`dbo.Benutzervorliebe` wächst nur mit der Zahl der Benutzer, keine Historie).

## Akteure und Linien

| Kürzel | Wer |
|---|---|
| A0 | ohne Ausweis (Netz) — rät Pfade, flutet |
| MI | `mi`, angemeldet (Sitzung), kein Superadmin — Hauptakteur, Opfer eines fremden Seitenaufrufs |
| MI2 | zweite Sitzung von `mi` (anderer Browser) |
| JB | `jb`, zweiter gewöhnlicher Benutzer — Opfer von `mi`, zweiter Benutzer im selben Browser |
| SA | `sa`, Superadmin mit Sitzung — **Kontrolle**: hat keine Sonderrechte über fremde Vorlieben |
| KMI / KJB | Key von `mi` / von `jb` |
| PW | Benutzer mit Passwortpflicht (`MussPasswortAendern`) |
| X | fremde Seite im Browser von `mi` (Cookie `SameSite=Lax`, `HttpOnly`) |
| LS | Hand am Gerätespeicher von `mi`: Erweiterung, Konsole, Fremdskript im selben Ursprung |

**L1** in-process: Unit (Wertregel `Thema`, Interactor mit Fake-Zugriff), Integration gegen SQL Server (Wegwerf-Datenbank, Zähler für Abfragen), Endpunkt mit Testserver (Kette `Herkunftspruefung` → `Anmeldepflicht` → Endpunkt). **L2** echtes Programm über den API-Treiber bzw. **rohe** TLS-Verbindung für Kopf-, Pfad- und Übertragungsvarianten, die `HttpClient`/`Uri` zusammenfassen (`..`, `%2E`, `//`, doppelter Kopf, `chunked`, widersprüchliches `Content-Length`). **M** Modultest der Browser-Skripte `thema-start.js` und `vorlieben.js` über den Treiber in-process (jsdom oder gleichwertig; `localStorage`, `matchMedia`, `fetch` als Fakes, mit Zählern). **B** Browser-Test (Playwright) gegen die echte Instanz. **L3** Proxy: nicht abgedeckt (keiner im Projekt; der Server liest keine `X-Forwarded-*`, siehe Z. C9).
**Marken**: Benutzer `mi`, `jb`, `sa`; Themen `hell`, `dunkel`, `system`; Marke im Wert `<img src=x onerror="window.__x=1">`; Ausgangszustand vor jeder Abweisung: Zeilen in `dbo.Benutzervorliebe` gezählt und Thema von `mi` und `jb` gelesen — **„Zustand unverändert“ heißt beides gleich**.
**Positivkontrolle** je Abweisungsfamilie: dieselbe Anfrage mit einer gültigen Sitzung und einem gültigen Körper (K2) geht durch — sonst misst die Probe nichts.

## Spalte „heute“

Aus dem Code begründet, nicht geprobt (Auftrag: kein Build, keine Instanz). Auf `karte/163` @ `f8de1f3d` gibt es **weder** `vorlieben` in `Werantwort` (`Source/KanbanE.Web/Anmeldung/Werantwort.cs`) **noch** den Weg `PATCH /api/wer/vorlieben`; `Fangwegendpunkt` nimmt alles unter `/api` ohne Weg (`MapFallback`, `.AuchMitKey()`): **404 oder 405 mit gültigem Ausweis** (auch mit einem Key), 401 ohne. `Herkunftspruefung` läuft **global vor** dem Routing und trifft `PATCH` heute schon (`Herkunftsregel`: nur `GET`, `HEAD`, `OPTIONS` sind frei) — diese Zeilen sind heute **grün** und bleiben als Regression. `thema-start.js`, `vorlieben.js` und die Tabelle fehlen; `index.html` kennt kein `<meta name="color-scheme">`; `kd-tokens.css` setzt `[data-theme]` nur per Attribut-Selektor, **kein Skript setzt es** (R00099 Beschreibung). Bestand, der den Bau trifft:

- **`.klasse-vorschau[data-theme="light"|"dark"]`** (`kd-tokens.css:7`, `:102`, gesetzt in `klassen.js:165`): dieselbe Attributsprache wie das Thema am Wurzelelement. Das Thema darf **nur** am Wurzelelement hängen und die Vorschau nicht verändern (Z. I14).
- **`Jsonkoerper.LiesObjekt`** lehnt ungültiges Unicode ab; `Jsonanfrage.Textfeld` liefert `null` für **jeden** Nicht-Text (Zahl, `null`, Array) — Form und Wert sind dort **nicht** unterscheidbar; der Endpunkt muss die Unterscheidung selbst treffen (Z. E4–E8).
- **`Jsonanfrage.LiesBegrenztAsync`** begrenzt 16 KiB mit `Content-Length` vor dem Lesen und `chunked` beim Lesen (Rahmen 112 KiB); `IstJson` verlangt `application/json` mit `utf-8` oder ohne Zeichensatz (sonst 415).
- **Passwortpflicht**: ein Weg ohne `.AuchBeiPasswortpflicht()` gibt 403 `passwort.wechsel-erforderlich` (`Anmeldepflicht.cs:50`); `GET /api/wer` trägt die Freigabe und liefert künftig `vorlieben` auch dann.
- **Einrichtungssperre**: `FreigabenFuerAblage` kennt `GET /api/wer`, nicht `PATCH` — ein `PATCH` vor Abschluss der Einrichtung trifft die Sperre wie jeder andere Schreibweg.
- **Benutzer werden nie gelöscht**, nur markiert (`GeloeschtAm`); die Sitzungen werden gelöscht (`BenutzerRepository.Stilllegung.cs`). Die Zeile in `dbo.Benutzervorliebe` bleibt (A00107: „Stillgelegte Benutzer behalten die Zeile“). Das Test-Aufräumen `EntferneBenutzerAusDerDatenbankAsync` (`Benutzerverwaltung.Passwort.cs:160`) löscht **hart** und scheitert künftig am Fremdschlüssel, wenn der Benutzer eine Vorliebe hat — Hinweis an den entwickler (Z. G6), kein Angriff.

## Kontrollpaar (zuerst grün — beweist, dass die Proben messen)

| # | Variante | Akteur | Aufruf | erwartet | Linie | heute |
|---|---|---|---|---|---|---|
| K1 | Lesen mit Sitzung | MI | `GET /api/wer` | 200; `vorlieben` = `{"thema":"system"}` (ohne Wahl), sonst der gesetzte Wert; Antwortkopf `Cache-Control: no-store` | L1, L2 | fehlt (kein Feld) |
| K2 | Setzen mit Sitzung | MI | `PATCH /api/wer/vorlieben`, `Content-Type: application/json`, `Origin` = eigene Herkunft, Körper `{"thema":"dunkel"}` | 200 mit dem **vollständigen** Satz `{"thema":"dunkel"}`; danach `GET /api/wer` (MI, MI2 und KMI) nennt `dunkel`, `GET` von JB `system` | L1, L2 | 404 (Fangweg) |
| K3 | Lesen mit Key | KMI | `GET /api/wer` mit `Authorization: Bearer <key von mi>`, ohne Cookie | 200; `zugang` `key`; `vorlieben` wie K2; kein `Set-Cookie` | L2 | fehlt (kein Feld) |
| K4 | Gültiger Körper an der Grenze | MI | wie K2, Körper `{"thema":"hell"}` + Leerraum bis **genau 16 384 Byte**, mit `Content-Length` und `chunked` | 200, Thema `hell` | L2 | 404 |
| K5 | Dieselbe Wahl im Browser | MI (B) | Kontomenü → „Anzeige“ → „Dunkel“ | sofort dunkel; Server nennt `dunkel`; Neuladen im selben Kontext und neuer Kontext nach Anmeldung dunkel | B | fehlt |

## A — Ausweis: Sitzung, Key, Zustände (Muss, sofern nicht anders)

Jede Zeile: `PATCH /api/wer/vorlieben`, gültiger Körper `{"thema":"dunkel"}`, gültige Herkunft, außer wo der Ausweis anders ist. **Zustand unverändert** (Zeilen in `dbo.Benutzervorliebe`, Thema von MI/JB). Zähler: Körperbytes gelesen = 0 und Datenbankabfragen für die Vorliebe = 0, wo „Zähler 0“ steht.

| # | Variante | Akteur | Aufruf | erwartet | Linie | heute |
|---|---|---|---|---|---|---|
| A1 | kein Ausweis | A0 | kein Cookie, kein `Authorization` | 401 `anmeldung.erforderlich`; Zähler 0; Antwort **byte-gleich** zu A2–A4 (außer `Ausweis`-Protokollgrund) | L1, L2 | 401 (grün, Regression) |
| A2 | Cookie leer, kaputt, unbekannte Kennung, abgelaufen | A0 | `Cookie: <Sitzungsname>=` bzw. Zufallswert bzw. Kennung nach Ablauf | 401, gleiche Antwort wie A1; Zähler 0 | L2 | 401 (grün) |
| A3 | Cookie **nach Abmelden** (`DELETE /api/sitzung`) | MI | altes Cookie wiederverwendet | 401, gleiche Antwort wie A1; Thema unverändert | L2 | 401 (grün) |
| A4 | Cookie nach Stilllegen des Benutzers (`GeloeschtAm`) / nach Passwortwechsel anderer Sitzung | MI, MI2 | Cookie der beendeten Sitzung | 401; Thema unverändert | L2 | 401 (grün) |
| A5 | **Key** statt Sitzung | KMI | `Authorization: Bearer <key von mi>`, gültiger Körper | **403 `anmeldung.sitzung-erforderlich`**; Thema unverändert; **Zähler 0** (Körper nie gelesen, auch kein 413/415/400 bei schlechtem Körper: A6) | L1, L2 | **404** (Fangweg trägt `.AuchMitKey()`) — rot |
| A6 | Key mit schlechtem Körper (zu groß, falscher Typ, kaputt) | KMI | Key + 16 385 Byte / `text/plain` / `{` | **403** in jedem Fall, nie 413/415/400 (kein Orakel über die Reihenfolge) | L2 | 404 — rot |
| A7 | Key **und** gültiges Cookie | KMI+MI | beide gesendet | 403 (der Kopf gewinnt, das Cookie wird nicht benutzt) | L2 | 404 — rot |
| A8 | ungültiger/abgelaufener/widerrufener Key **und** gültiges Cookie | KMI+MI | `Bearer <falsch>` + Cookie von MI | 401, **kein** Rückfall auf das Cookie; Thema unverändert | L2 | 401 (grün, Regression) |
| A9 | Key von `jb`, Körper nennt `mi` | KJB | siehe B-Zeilen mit Key | 403; kein Thema von MI oder JB ändert sich | L2 | 404 — rot |
| A10 | Passwortpflicht | PW | Sitzung von `jb` mit `MussPasswortAendern` | **403 `passwort.wechsel-erforderlich`**; Thema unverändert (PATCH trägt **kein** `.AuchBeiPasswortpflicht()`); `GET /api/wer` bleibt 200 und nennt `vorlieben` | L1, L2 | 403 (Fangweg trägt es nicht, Anmeldepflicht prüft vor dem Fangweg) — grün, Regression für PATCH; GET-Feld fehlt |
| A11 | Einrichtung nicht abgeschlossen | A0 | PATCH vor Abschluss | Einrichtungssperre antwortet wie bei jedem Schreibweg; nichts geschrieben | L2 | grün (Sperre trifft `/api/*`) |
| A12 | Ausweisart im Protokoll | KMI, MI | A5 und K2 | Protokoll `zugang=key` bzw. `zugang=sitzung`; bei A5 **keine** Zeile `vorlieben.gesetzt` | L2 | n. a. |

## B — Objekt: kein Weg zu fremden Vorlieben (BOLA, Massenzuweisung) — Muss

Ausgangszustand: `mi` = `system`, `jb` = `hell` (zuvor gesetzt), Zeile `sa` fehlt. Jede Zeile mit Sitzung von **MI**, wenn nicht anders; „Zustand unverändert“ heißt für `jb` **und** für die Zeilenzahl; ein erlaubter Effekt auf `mi` ist in der Zelle genannt.

| # | Variante | Akteur | Aufruf | erwartet | Linie | heute |
|---|---|---|---|---|---|---|
| B1 | Benutzerkennung im Pfad | MI | `PATCH /api/wer/vorlieben/<id von jb>`, `/api/wer/vorlieben/jb`, `/api/wer/jb/vorlieben`, `/api/benutzer/<id>/vorlieben`, `/api/benutzer/jb/vorlieben`, `/api/personen/jb/vorlieben` (alle mit `{"thema":"dunkel"}`) | 404 oder 405 (Fangweg), nichts geschrieben; `jb` weiter `hell`, `mi` weiter `system` | L2 (roh) | 404/405 (grün) |
| B2 | Kennung in der Abfrage | MI | `PATCH /api/wer/vorlieben?benutzer=jb`, `?benutzerId=<id>`, `?kuerzel=jb`, `?id=<id>`, `?anmeldename=…` | **200, aber nur `mi` ändert sich** (Abfrage ignoriert, nicht ausgewertet); `jb` unverändert | L1, L2 | 404 — rot (Antwort 200 ist die Abnahme) |
| B3 | Kennung im Körper | MI | `{"thema":"dunkel","benutzerId":<id von jb>}`, `…"kuerzel":"jb"`, `…"anmeldename":"jbauer"`, `…"id":<id>`, `…"benutzer":{"id":<id>}`, `{"benutzerId":<id von jb>}` ohne `thema` | **400 `anfrage.ungueltig`** (unbekanntes Feld, Feldname **nicht** in der Antwort); weder `mi` noch `jb` ändert sich | L1, L2 | 404 — rot |
| B4 | Kennung im Kopf | MI | `X-Benutzer`, `X-User-Id`, `X-Forwarded-User`, `X-Kuerzel`, `Remote-User` = `jb` / Id von `jb` | 200 für **MI** (Kopf ignoriert), `jb` unverändert; Protokoll nennt `mi` | L2 | 404 — rot |
| B5 | Lesen mit fremder Kennung | MI, KMI | `GET /api/wer?benutzer=jb`, `?kuerzel=jb`, `?id=<id>`; `GET /api/wer/jb`, `/api/wer/vorlieben`, `GET /api/vorlieben`, `GET /api/vorlieben/<id>` | `/api/wer` mit Abfrage: 200 mit **den eigenen** Werten von MI; die anderen Pfade 404/405; nirgends `hell` von `jb` | L2 | `/api/wer` 200 ohne Feld; Rest 404 (grün) |
| B6 | Superadmin ist kein Sonderfall | SA | SA setzt `dunkel`; `PATCH …?benutzer=mi`; Körper mit `kuerzel` von `mi` | SA ändert nur sich; 400 bei Körperfeld; `mi` unverändert; **kein** Weg für den Superadmin, fremde Vorlieben zu lesen oder zu setzen | L2 | 404 — rot |
| B7 | Zwei Sitzungen derselben Person (Kontrolle) | MI, MI2 | MI setzt `dunkel`; MI2 liest | MI2 nennt `dunkel`, JB `hell` | L2 | fehlt |
| B8 | Zwei Benutzer im selben Browserkontext nacheinander | JB nach MI | MI setzt `dunkel`, meldet ab; JB meldet sich an (Thema `hell`) | nach der Anmeldung zeigt JB `hell` und der Spiegel nennt `hell`; die Wahl von MI taucht nirgends in einer Antwort an JB auf | B | fehlt |
| B9 | Feldliste der Antwort | MI, KMI | `GET /api/wer` und Antwort von K2 | `vorlieben` hat **genau** den Schlüssel `thema` (kein `signaleOben`, kein `benutzerId`, kein `id`, kein `geaendertAm`, kein `anmeldename`); `GET /api/wer` hat genau die Schlüssel von heute **plus** `vorlieben` | L1, L2 | fehlt |
| B10 | Kein Weg für „Signale oben“ | MI | `{"signaleOben":true}`, `{"thema":"dunkel","signaleOben":false}`, `{"signaleOben":1}` | **400 `anfrage.ungueltig`** (unbekanntes Feld, PO #163 Z. 298); Tabelle hat **keine** Spalte `SignaleOben` (Schemaprobe `INFORMATION_SCHEMA.COLUMNS`) | L1, L2 | 404 — rot |
| B11 | Rechte-Matrix | MI, JB, SA, KMI | jede Kombination Benutzer × Zielperson | genau eine Zelle erlaubt: Sitzung des Benutzers auf sich selbst | L1 | n. a. |

## C — Herkunft (CSRF) beim Schreiben mit Cookie — Muss

Alle Zeilen: Sitzung von **MI** (Cookie im Browser), gültiger Körper `{"thema":"dunkel"}` mit `Content-Type: application/json`; Zustand unverändert, wenn 403. Die Prüfung ist die **globale** (`Herkunftspruefung`); sie läuft **vor** der Anmeldung, also auch ohne Cookie 403 (kein Orakel).

| # | Variante | Akteur | Kopf | erwartet | Linie | heute |
|---|---|---|---|---|---|---|
| C1 | fremder `Origin` | X | `Origin: https://evil.example` | **403 `herkunft.unzulaessig`**; Thema unverändert; Zähler 0; Protokoll `herkunft.abgewiesen` ohne Werte | L2 | 403 (grün, Regression) |
| C2 | `Origin: null` (iframe/sandbox, Weiterleitung) | X | `Origin: null` | 403 | L2 | 403 (grün) |
| C3 | kein `Origin`, `Sec-Fetch-Site` fremd | X | `Sec-Fetch-Site: cross-site` bzw. `same-site` | 403 (beide) | L2 | 403 (grün) |
| C4 | fremd, aber **lesender** Methodenname | X | `X-HTTP-Method-Override: GET`, `?_method=GET`; `Origin` fremd | 403 oder 405 (nie 200); Thema unverändert — der Server wertet **keinen** Überschreibungskopf aus | L2 | 403 (grün) |
| C5 | gleicher Host, anderes Schema, anderer Port, Subdomain | X | `Origin: http://<host>`, `Origin: https://<host>:<anderer Port>`, `Origin: https://sub.<host>`, `Origin: https://<host>.evil.example`, `Origin: https://evil.example/<host>` | 403 (jede Variante); `Uri.Compare` auf Schema + Server, kein Teilstring | L1 (Wertregel), L2 | 403 (grün) |
| C6 | Kontrolle: eigene Herkunft | MI | `Origin: https://<host>` bzw. `Sec-Fetch-Site: same-origin` bzw. beide fehlen (Skript ohne Browserköpfe) | **200** (K2); Entscheidung D1: ein Skript ohne Browserköpfe darf mit Cookie, sonst bräche der Treiber; Browser senden `Origin` bei `PATCH` immer | L2 | 404 |
| C7 | `Origin` doppelt gesetzt (`Origin: https://<host>` + `Origin: https://evil.example`) | X | zwei Köpfe | 403 (der zusammengesetzte Wert ist kein eigener Ursprung) | L2 (roh) | 403 (grün) |
| C8 | `Origin` fremd, **ohne** Cookie | A0 | wie C1 ohne Cookie | 403 `herkunft.unzulaessig` (nicht 401) — Herkunft vor Ausweis, einheitlich mit den übrigen Schreibwegen | L2 | 403 (grün) |
| C9 | Gefälschte Weiterleitungsköpfe | X | `Host: evil.example`, `X-Forwarded-Host: evil.example`, `X-Forwarded-Proto: http`, `Forwarded: host=evil.example` zusammen mit `Origin: https://evil.example` | 403 (die Anwendung liest sie nicht; `Origin` ≠ eigener Host) | L2 (roh) | 403 (grün) |
| C10 | CORS: Vorabfrage und Antwort | X | `OPTIONS /api/wer/vorlieben` mit `Origin: https://evil.example`, `Access-Control-Request-Method: PATCH`, `Access-Control-Request-Headers: content-type` | **kein** `Access-Control-Allow-Origin`, **kein** `Access-Control-Allow-Credentials`, kein `Access-Control-Allow-Methods`; weder die Antwort auf OPTIONS noch auf ein `PATCH` trägt CORS-Köpfe | L2 | grün (kein CORS im Programm) |
| C11 | „einfache“ Anfrage ohne Vorabfrage | X | Formular-Post bzw. `fetch` mit `Content-Type: text/plain` und JSON im Körper, `mode: no-cors` | 403 (Herkunft) **und** — bei gleicher Herkunft — 415 `anfrage.kein-json` (Z. E1); Thema unverändert | B, L2 | 403 (grün) |
| C12 | `GET` mit Nebenwirkung | X | `GET /api/wer/vorlieben?thema=dunkel`, `GET /api/wer?thema=dunkel`, `<img src>`-Aufruf | 404/405 bzw. 200 ohne Wirkung; Thema unverändert (kein Schreiben über `GET`) | L2 | grün |
| C13 | Cookie-Eigenschaften unverändert | MI | `Set-Cookie` der Anmeldung | `HttpOnly`, `SameSite=Lax`, `Secure` wie heute; I0163 setzt **kein** neues Cookie (kein Themen-Cookie) | L2 | grün (Regression) |

## D — Methode und Pfad — Muss (D1–D6), Sollte (D7)

| # | Variante | Akteur | Aufruf | erwartet | Linie | heute |
|---|---|---|---|---|---|---|
| D1 | andere Methoden an `/api/wer/vorlieben` | MI | `GET`, `POST`, `PUT`, `DELETE`, `HEAD`, `OPTIONS` (eigene Herkunft, gültiger Körper) | 405 mit `Allow: PATCH` (oder 404); **nichts geschrieben**, auch nicht von `PUT`/`POST` mit dem Körper von K2 | L2 | 404/405 (grün) |
| D2 | Methodenüberschreibung | MI | `POST` mit `X-HTTP-Method-Override: PATCH`, `X-HTTP-Method: PATCH`, `X-Method-Override: PATCH`, `?_method=PATCH` | 405/404; Thema unverändert | L2 | grün |
| D3 | Pfadvarianten | MI | `/api/wer/vorlieben/` (Schrägstrich am Ende), `//api/wer/vorlieben`, `/api/wer//vorlieben`, `/API/WER/VORLIEBEN`, `/api/wer/vorlieben%2F`, `/api/wer/%76orlieben`, `/api/wer/./vorlieben`, `/api/wer/../wer/vorlieben`, `/api/wer/vorlieben;x=1`, `/api/wer/vorlieben.json`, `/api/wer/vorlieben%00` | **Entweder** wie der Weg selbst (200, nur `mi`, gleiche Prüfungen A/C/E) **oder** 404 — **nie** ein Weg, der Anmeldepflicht, Herkunft oder Rechtegrenze umgeht (Wiederholung von A5 und C1 an jeder Variante) | L2 (roh) | 404/403 (grün) |
| D4 | Pfadparameter in der Kette | MI | `/api/wer/passwort`, `/api/wer/keys` mit `{"thema":"dunkel"}` | die Wege reagieren wie heute (400/…); kein Thema gesetzt | L2 | grün |
| D5 | alte/andere Version | MI | `/api/v1/wer/vorlieben`, `/api/wer/vorlieben/v2`, `/wer/vorlieben` | 404; `/wer/vorlieben` liefert die Startseite (SPA) **ohne** Wirkung | L2 | grün |
| D6 | Fangweg-Unterscheidbarkeit | MI, A0 | `PATCH` an erfundenem Pfad unter `/api/wer/` | wie heute (404, Ausweis nötig); keine neue Antwort, die den neuen Weg verrät | L2 | grün |
| D7 | `GET /api/wer` mit Pfadvarianten | MI | `/api/wer/`, `/API/wer`, `/api/wer?x=1` | wie heute; Feld `vorlieben` nur dort, wo `/api/wer` selbst antwortet | L2 | fehlt |

## E — Körper: Format, Typ, Wert — Muss

Alle Zeilen: Sitzung MI, eigene Herkunft, `Content-Type: application/json` (außer E1). **Zustand unverändert** und **Antwort ohne Rückgabe des gesendeten Werts** (kein Echo des Feldnamens oder Werts im Rumpf, auch nicht maskiert), **Protokoll ohne Wert und ohne Feldnamen aus dem Körper**.

| # | Variante | erwartet | Linie | heute |
|---|---|---|---|---|
| E1 | `Content-Type` falsch oder fehlend: fehlt, `text/plain`, `application/x-www-form-urlencoded` (`thema=dunkel`), `multipart/form-data`, `application/xml`, `application/json; charset=utf-16`, `application/jsonx`, `text/json` | **415 `anfrage.kein-json`**; Reihenfolge wie `Passwortendpunkt`: Anmeldung → 415 → Körper 413 → Form 400 | L1, L2 | 404 — rot |
| E1k | Kontrolle: `application/json`, `Application/JSON`, `application/json; charset=utf-8` | 200 | L2 | 404 — rot |
| E2 | Körper leer (0 Byte), nur Leerraum, `{}`, `[]`, `null`, `"dunkel"`, `123`, `true` | **400 `anfrage.ungueltig`** | L1, L2 | 404 — rot |
| E3 | kaputtes JSON: `{`, `{"thema":"dunkel"`, `{"thema":"dunkel"}}`, `{thema:"dunkel"}`, `{'thema':'dunkel'}`, Kommentar `{"thema":"dunkel"} // x`, nachgestelltes Komma, UTF-8-Markierung (BOM) vor `{`, Nullbytes, ungültiges UTF-8 (`\xC3\x28`), ungepaarter Ersatzcode `"\ud800"`, Tiefe 1000 (`{"a":{"a":…}}`) | **400 `anfrage.ungueltig`**; die Verbindung bleibt benutzbar oder wird geschlossen, **nie 500**; Tiefe 1000 kostet keinen Stapelüberlauf (Tiefe begrenzt wie `Jsonkoerper`) | L1, L2 | 404 — rot |
| E4 | unbekannte Felder: `{"andere":1}`, `{"thema":"dunkel","x":1}`, `{"Thema":"dunkel"}`, `{"THEMA":"dunkel"}`, `{"thema ":"dunkel"}`, `{"thema":"dunkel"}` (kodiert gleich `thema`, also gültig — **Kontrolle**: 200), `{"thema":"dunkel","__proto__":{}}`, `{"constructor":{}}` | 400 `anfrage.ungueltig` (außer der kodierte Name: 200); Feldname **nicht** in Antwort und Protokoll (Marke `<img src=x onerror=…>` als Feldname → Rumpf und Protokollzeile enthalten sie nicht) | L1, L2 | 404 — rot |
| E5 | Wert nicht in der Liste (String): `x`, `Hell`, `HELL`, `Dunkel`, `dark`, `light`, `auto`, `""`, ` dunkel`, `dunkel `, `dunkel\n`, `dunkel\u0000`, `dünkel`, `dunke1`, volle Breite `ｄｕｎｋｅｌ`, kombinierend `dünkel`, Länge 10 000, Markup `<img src=x onerror="window.__x=1">`, SQL `dunkel'; DROP TABLE dbo.Benutzer;--`, `' OR 1=1--`, `%00`, `‮dunkel` | **400 `vorlieben.ungueltig`**; **kein** Trimmen, **keine** Normalisierung, **kein** Groß-/Kleinabgleich; Tabellen vorhanden, Thema unverändert; Antwort ohne Wert | L1 (Unit am Interactor und am Wert `Thema`), L2 | 404 — rot |
| E6 | Wert `null` | **400 `anfrage.ungueltig`** (Form falsch); **kein** stilles Zurücksetzen auf `system`; Thema unverändert (Entscheidung D2) | L1, L2 | 404 — rot |
| E7 | Typ falsch: `{"thema":1}`, `{"thema":true}`, `{"thema":["dunkel"]}`, `{"thema":{"wert":"dunkel"}}`, `{"thema":{"toString":"x"}}`, `{"thema":1.5e999}`, `{"thema":"dunkel","thema":["x"]}` | 400 `anfrage.ungueltig`; kein 500; Thema unverändert | L1, L2 | 404 — rot |
| E8 | Feld doppelt: `{"thema":"hell","thema":"dunkel"}`, `{"thema":"dunkel","thema":"x"}` | **400 `anfrage.ungueltig`** (Empfehlung D3) **oder** konsequent „letzter gewinnt“ mit gültigem Wert; **nie** ein Wert aus der Mitte (erst `hell` geschrieben, dann `dunkel`: zwei Schreibvorgänge) und nie 500; Zähler Schreibvorgänge ≤ 1 | L1, L2 | 404 — rot |
| E9 | Kontrolle je Wert | alle drei `system`, `hell`, `dunkel` → 200 mit dem vollständigen Satz; jeder in beide Richtungen (`dunkel` → `system` → `hell`) | L1, L2 | 404 — rot |
| E10 | Gleicher Wert nochmals | 200, Satz unverändert, **keine** zweite Zeile (Idempotenz) | L1, L2 | 404 — rot |
| E11 | Wert kommt nie als SQL-Text an | Mutant: Wert in die SQL-Zeichenkette gesetzt statt Parameter → Zeile E5 (`'; DROP TABLE …`) **rot** (Tabelle `dbo.Benutzervorliebe` weg oder 500); Repository benutzt nur Parameter, der Wert durchläuft vor der Abfrage die Wertregel `Thema` | L1 (Integration) | n. a. |
| E12 | Datenbank: `CHECK` greift auch außerhalb der Anwendung | direktes `INSERT … Thema = 'x'` in die Tabelle → Fehler 547 (Prüfbedingung), Zeile nicht angelegt; zweiter Schlüssel (`BenutzerId` doppelt) → Fehler 2627; `BenutzerId` auf unbekannte Id → Fehler 547 (Fremdschlüssel) | L1 (Migrationstest) | n. a. |
| E13 | Datenbank nicht erreichbar | 503 `vorlieben.ueberlastet` (Schreiben), **Lesen** in `GET /api/wer` wie die übrige Anmeldung (kein 500 mit Stapelspur, keine Verbindungszeichenfolge im Rumpf) | L1 (Fake wirft), L2 | n. a. |

## F — Übertragung, Größe, Tempo — Muss (F1–F5), Sollte (F6–F8)

Sitzung MI, eigene Herkunft, `Content-Type: application/json`. **Messung**: gelesene Körperbytes, Spitze des Arbeitsspeichers des Programms, Datenbankabfragen für die Vorliebe.

| # | Variante | Aufruf | erwartet | Linie | heute |
|---|---|---|---|---|---|
| F1 | `Content-Length: 16385` (Körper komplett gesendet) | gültiges JSON plus Leerraum | **413 `anfrage.zu-gross`**; Thema unverändert; Zähler: Körper **nicht** gelesen (Länge schon im Kopf bekannt) | L2 (roh) | 404 — rot |
| F2 | `Content-Length: 16385`, nur 10 Byte gesendet, dann Warten | roh | 413 **sofort**, ohne die fehlenden Bytes abzuwarten (kein Halten bis zur Mindestrate) | L2 (roh) | 404 — rot |
| F3 | `Transfer-Encoding: chunked`, Nutzdaten **16 385 Byte** (mehrere Stücke, ein Stück, Stück-Erweiterung `;ext=x`, Stückgrößen `0000…4000`) | 413 `anfrage.zu-gross`, nach höchstens 16 385 + Rahmen gelesenen Bytes; Thema unverändert | L2 (roh) | 404 — rot |
| F4 | `chunked`, Nutzdaten **16 384 Byte** (Kontrolle K4, zerstückelt in Stücke zu 1, 7, 16 384 Byte) | 200 | L2 (roh) | 404 — rot |
| F5 | `chunked` ohne Ende: 10 MB bzw. unbegrenzter Strom | 413, **Abbruch nach der Grenze**; Spitze Arbeitsspeicher wächst um höchstens ~Grenze + Rahmen (kein Puffern der Gesamtmenge); die Verbindung wird geschlossen | L2 (roh) | 404 — rot |
| F6 | `Content-Length` und `Transfer-Encoding` gleichzeitig; `Content-Length` doppelt widersprüchlich (`10`, `20`); `Content-Length: -1`, `abc`, `+10`, `0x10`; Körper länger als angekündigt | 400 (Kestrel) oder 413; nichts geschrieben; die nächste Anfrage über dieselbe Verbindung wird **nicht** als Fortsetzung gelesen (kein Request-Smuggling-Fenster); Verbindung geschlossen | L2 (roh) | grün (Kestrel) |
| F7 | langsames Tröpfeln: ein Byte je Sekunde über der Mindestrate bis 408, bzw. Kopf gesendet und Körper nie | 408 (oder Abbruch) innerhalb der Mindestrate, Worker frei; **danach** antwortet eine gültige Anfrage von JB normal in unter 1 s; Thema unverändert | L2 (roh) | grün (Mindestrate); Weg rot |
| F8 | Anfrage vor Ende abgebrochen (Verbindung zurückgesetzt nach halbem Körper) | kein 500 im Protokoll, nichts geschrieben, Thema unverändert; Protokollart `Abbruch` wie `Jsonanfrage` | L2 (roh) | 404 — rot |
| F9 | Last ohne Konto | A0 sendet 200 `PATCH` mit je 16 KiB ohne Cookie | alle 401, **Zähler 0** (Datenbank, Körperbytes); Arbeitsspeicher unverändert | L2 | 401 (grün) |
| F10 | Last mit Konto, parallele große Körper | MI sendet 50 gleichzeitige Anfragen mit je 16 384 Byte | alle 200 oder 429/503, Spitze Arbeitsspeicher ≤ 50 × (16 KiB + Rahmen) + Grundlast; die Tabelle hat danach **eine** Zeile für `mi` | L2 | 404 — rot |
| F11 | Antwortgröße | K2 und `GET /api/wer` | Antwort ≤ 1 KiB; keine Wiederholung des Körpers | L1 | n. a. |

## G — Zeit, Parallelität, Zustand — Muss (G1–G3), Sollte (G4–G6)

| # | Variante | Akteur | Aufruf | erwartet | Linie | heute |
|---|---|---|---|---|---|---|
| G1 | **zwei erste Schreibvorgänge gleichzeitig** (noch keine Zeile) | MI, MI2 | zwei `PATCH` `hell` und `dunkel` zeitgleich (mindestens 20 Wiederholungen, jeweils frischer Benutzer) | **beide 200**; genau **eine** Zeile; Thema ist `hell` **oder** `dunkel`, nie ein anderer Wert; **nie 500**/Verletzung des Primärschlüssels (Upsert ohne `UPDLOCK, HOLDLOCK` → rot) | L1 (Integration, parallele Aufrufer), L2 | n. a. |
| G2 | viele gleichzeitige Schreibvorgänge auf vorhandene Zeile | MI | 50 × abwechselnd `hell`/`dunkel`/`system` | alle 200; Endwert = Wert **eines** der Aufrufe; `GeaendertAm` wächst oder bleibt; kein Deadlock (503 `vorlieben.ueberlastet` ist zulässig, 500 nicht) | L1, L2 | n. a. |
| G3 | Wahl-Reihenfolge im Browser: schnell `dunkel`, dann `system`; nur die **erste** Sicherung scheitert | MI (M) | Fake-`fetch`: erste Antwort 503 nach Verzögerung, zweite 200 | Anzeige bleibt `system` (**eine spätere Wahl gewinnt gegen einen späten Fehlschlag**), nach dem Fehlschlag **keine** Rücknahme auf `hell`; Meldung „Nicht gespeichert“ erscheint **nicht** oder nur, wenn die jüngste Sicherung scheiterte | M, B | fehlt |
| G4 | Spätes Lesen überschreibt neuere Wahl | MI (M) | `GET /api/wer` sendet eine Antwort mit altem Thema **nach** einer lokalen Wahl | die jüngere lokale Wahl bleibt, bis ihre Sicherung beantwortet ist | M | fehlt |
| G5 | `storage`-Ereignis während einer offenen Sicherung | MI (M) | anderer Tab ändert den Spiegel | Anzeige folgt dem Spiegel, ohne einen zweiten `PATCH` zu senden (kein Schreib-Echo, keine Schleife zwischen Tabs) | M | fehlt |
| G6 | Stillgelegter Benutzer behält die Zeile; Test-Aufräumen | SA | Benutzer mit Vorliebe wird stillgelegt (`GeloeschtAm`); Sitzungen weg; Anmeldeversuch | Anmeldung wie bisher abgewiesen; Zeile bleibt; kein Weg liest sie (A4); Fremdschlüssel verhindert **harte** Löschung → `EntferneBenutzerAusDerDatenbankAsync` räumt `dbo.Benutzervorliebe` zuerst auf | L1, L2 | n. a. |
| G7 | Idempotenz des Neuladens | MI | `PATCH` zweimal hintereinander mit gleichem Körper | beide 200, gleicher Satz | L2 | fehlt |

## H — Lesen: `GET /api/wer` verrät nichts mehr als heute — Muss

| # | Variante | Akteur | Aufruf | erwartet | Linie | heute |
|---|---|---|---|---|---|---|
| H1 | ohne Ausweis | A0 | `GET /api/wer` | 401 `anmeldung.erforderlich`, **kein** `vorlieben`, **kein** Hinweis auf ein Thema; Rumpf byte-gleich bei fehlendem, falschem, abgelaufenem Cookie | L2 | 401 (grün) |
| H2 | Key liest nur das **eigene** Thema | KMI, KJB | `GET /api/wer` je mit eigenem Key | KMI sieht das von MI, KJB das von JB; kein Weg zeigt das andere | L2 | fehlt |
| H3 | Cache | MI | `GET /api/wer` | `Cache-Control: no-store`; kein `ETag`/`Last-Modified`, das ein gemeinsamer Cache einem anderen Benutzer ausliefert; kein `Vary`-Fehler | L2 | grün (`no-store`) |
| H4 | `Zugang`-Zweig | MI, KMI | `zugang` `sitzung` bzw. `key` unverändert | `vorlieben` steht **gleich** bei Sitzung und Key (nicht fehlend, nicht `null`) | L2 | fehlt |
| H5 | `HEAD`/`OPTIONS` | MI | `HEAD /api/wer` | kein Rumpf; kein Unterschied in der Berechtigung | L2 | grün |
| H6 | Fehlende Zeile | MI | Benutzer ohne Zeile | `{"thema":"system"}`, **kein** Anlegen einer Zeile beim Lesen (Zählung der Zeilen vor/nach unverändert) | L1 | fehlt |
| H7 | Datenbankausfall beim Lesen | MI | Fake wirft | `GET /api/wer` wie die übrige Anmeldung (kein Rumpf mit Stapelspur); die Seite bleibt benutzbar mit Spiegel/System | L1 | n. a. |

## I — Gerätespiegel `kanbanE.anzeige` und `thema-start.js` — Muss (Browser: Modultest M, eine Tabelle, ein Testfall; Positivkontrolle I1)

Gemeint ist `localStorage["kanbanE.anzeige"]` roh gesetzt **vor** dem Laden (Browserkontext mit eigenem Speicher), das Skript `thema-start.js` läuft; geprüft wird `document.documentElement` vollständig: `outerHTML` des Wurzelelements bleibt bis auf **genau** `data-theme="light"|"dark"` bzw. ohne Attribut unverändert (**kein** `style`, `class`, `id`, `on*`, `lang`-Wechsel, kein zusätzliches Attribut), `document.querySelectorAll("[data-theme]")` enthält nur das Wurzelelement bzw. die Vorschauen von `klassen.js`, **keine** Konsolenfehler, `window.__x` ungesetzt. Das Skript darf nicht werfen (auch bei gesperrtem Speicher).

| # | Variante (Wert des Spiegels) | erwartet | Linie | heute |
|---|---|---|---|---|
| I1 | Kontrolle: `{"thema":"dunkel"}` / `{"thema":"hell"}` / `{"thema":"system"}` | `data-theme="dark"` / `"light"` / **kein** Attribut; erstes Zeichnen schon so (B: Beobachtung vor dem ersten Bild) | M, B | fehlt |
| I2 | fehlt (`getItem` liefert `null`), leerer Text `""` | kein Attribut, kein Fehler | M | fehlt |
| I3 | kaputtes JSON: `{`, `{"thema":`, `undefined`, `NaN`, `[object Object]`, `{'thema':'dunkel'}`, `}{` | kein Attribut, kein Fehler (`try`/`catch` um `JSON.parse`) | M | fehlt |
| I4 | **Länge vor `JSON.parse`**: Text von 1 MB (`"x"` × 1 048 576) bzw. 1 MB gültiges JSON mit langem Wert, Tiefe 10 000 (`[[[[…`), 100 000 Schlüssel | kein Attribut; `JSON.parse` wird **nicht aufgerufen** (Zähler am Fake 0) bzw. Laufzeit des Skripts < 50 ms; kein Stapelüberlauf; Obergrenze im Skript z. B. 256 Zeichen (Wert nennt der entwickler) | M | fehlt |
| I5 | falsche Gestalt: `null`, `"dunkel"`, `123`, `true`, `[]`, `["dunkel"]`, `[{"thema":"dunkel"}]`, `{}`, `{"andere":"dunkel"}` | kein Attribut | M | fehlt |
| I6 | Wert außerhalb der drei Wörter: `{"thema":"x"}`, `"Hell"`, `"HELL"`, `"Dunkel"`, `"dark"`, `"light"`, `""`, ` dunkel`, `dunkel `, `dunkel\n`, `dunkel\u0000`, volle Breite, Länge 10 000 | kein Attribut (kein Trimmen, keine Normalisierung) | M | fehlt |
| I7 | **Attributinjektion**: `{"thema":"dark\" onmouseover=\"window.__x=1"}`, `{"thema":"dark\" style=\"background:url(//evil)"}`, `{"thema":"<img src=x onerror=window.__x=1>"}`, `{"thema":"dark" onload=…"}`, `{"thema":"javascript:window.__x=1"}`, `{"thema":"dark;x"}` | kein Attribut; **kein** `outerHTML`-Unterschied; `window.__x` ungesetzt; kein Netzaufruf nach `evil` | M, B | fehlt |
| I8 | **Vererbte Eigenschaften der Zuordnung**: `{"thema":"constructor"}`, `"toString"`, `"valueOf"`, `"hasOwnProperty"`, `"__proto__"`, `"__defineGetter__"`, `"isPrototypeOf"` | kein Attribut — **kein** `dataset.theme = function Object() …`; die Zuordnung ist `Object.hasOwn`/`Map`/`switch`, nie ein Zugriff auf ein Objektliteral mit vererbten Schlüsseln (Mutant: Literal `{hell:"light",dunkel:"dark"}[wert]` → rot) | M | fehlt |
| I9 | Prototypverschmutzung im Spiegeltext: `{"__proto__":{"thema":"dunkel"}}`, `{"constructor":{"prototype":{"thema":"dunkel"}}}` | kein Attribut; `({}).thema` bleibt `undefined` danach (`JSON.parse` legt nur eine eigene Eigenschaft an) | M | fehlt |
| I10 | **englische Werte** im Spiegel (`light`, `dark`) | kein Attribut — der Spiegel speichert die Wörter der API (`hell`, `dunkel`, `system`), das Attribut die englischen; die beiden Namensräume dürfen nicht vermischt werden (sonst setzt ein Fremdwert über einen Tippfehler ein Attribut) | M | fehlt |
| I11 | Speicher nicht lesbar: `getItem` wirft `SecurityError`; `localStorage` ist `null`/fehlt; Privatmodus mit voller Quota beim Schreiben (`setItem` wirft `QuotaExceededError`) | `thema-start.js`: kein Attribut, Skript wirft nicht, nachfolgende Skripte laufen; `vorlieben.js` setzt das Thema trotzdem (Anzeige wirksam), meldet nichts Falsches | M | fehlt |
| I12 | Schreiben **nur** Wörter der Wertemenge | `vorlieben.js` schreibt in `kanbanE.anzeige` nur `{"thema":"hell"\|"dunkel"\|"system"}` (kein Anmeldename, keine Kennung, kein Kürzel, kein Zeitstempel, kein Text der Serverantwort); `Object.keys(JSON.parse(wert))` = `["thema"]`; **kein** weiterer Schlüssel in `localStorage`, `sessionStorage`, Cookies (Diff der Speicher vor/nach Anmeldung nennt genau `kanbanE.anzeige`) | M, B | fehlt |
| I13 | `anwenden(satz)` mit Servertext, der nicht zum Vertrag passt (kompromittierter Proxy, falsche Version) | `{"thema":"x"}`, `{"thema":"dark\" onload=…"}`, `{"thema":null}`, `{"thema":"constructor"}`, `{"vorlieben":null}`, Feld `vorlieben` fehlt, `thema` doppelt | Attribut und Spiegel **unverändert** (nicht auf einen Fremdwert und nicht auf `system` zurückgefallen, wenn schon ein Wert gilt); kein Fehler; keine Meldung mit dem Fremdtext | M | fehlt |
| I14 | Wurzelelement, nicht Vorschau | die Vorschaukarten von `klassen.js` | `data-theme` der Vorschauen bleibt je `light`/`dark`, **unabhängig** von der Wahl (die Vorschau zeigt beide Themen) und wird von `thema-start.js`/`vorlieben.js` nie gesetzt oder entfernt; Selektor des Skripts ist `document.documentElement` | M, B | grün (Vorschau fest) |
| I15 | **`storage`-Ereignis** | `event.key` ≠ `kanbanE.anzeige` (z. B. `kanbanE.info.x`, `null` bei `clear()`) | wird ignoriert bzw. führt zu keiner Änderung | M | fehlt |
| I16 | `storage`-Ereignis mit manipuliertem `newValue` | Werte aus I3–I10, `newValue: null` (Spiegel entfernt) | gleiche Prüfung wie beim Start (kein Attribut außerhalb der Menge); `null` führt zu **keinem** Fehler; **kein** `PATCH` aus dem Ereignis (G5) | M | fehlt |
| I17 | Meldung „Nicht gespeichert“ | `PATCH` antwortet 400 mit Rumpf `{"fehler":"<img src=x onerror=window.__x=1>"}`, 500, 503, Netzfehler, Antwort mit Markup | die Meldung ist ein **fester** Satz (`textContent`, nie `innerHTML`, nie Servertext, nie Wert); `window.__x` ungesetzt; Fokus und Ansage wie das Artboard D0018 | M, B | fehlt |
| I18 | Quelltext der beiden Dateien | `thema-start.js`, `vorlieben.js` | enthalten **kein** `innerHTML`, `outerHTML`, `insertAdjacentHTML`, `document.write`, `eval`, `new Function`, `setTimeout("…")`, `setAttribute("style"`, `.style.cssText`, `location =`, `import(`, kein `fetch` in `thema-start.js`; `dataset.theme` bzw. `setAttribute("data-theme", <Konstante>)` ist die **einzige** DOM-Schreibung des Themas (Quelltextsuche als Test, Sollte-Mutant: `innerHTML` eingefügt → rot) | L1 (Quelltext) | n. a. |
| I19 | `<meta name="color-scheme">` | `index.html` | Wert fest `light dark`; wird nicht aus dem Spiegel oder Server geschrieben | L1 | fehlt |

## J — CSP und Ladeweg der Skripte — Muss

| # | Variante | Aufruf | erwartet | Linie | heute |
|---|---|---|---|---|---|
| J1 | Kopf unverändert | `GET /`, `GET /thema-start.js`, `GET /vorlieben.js`, `GET /index.html`, `GET /anmeldung` (SPA), jede `/api`-Antwort | `Content-Security-Policy` ist **byte-gleich** zu heute (`default-src 'self'; script-src 'self'; object-src 'none'; base-uri 'none'; frame-ancestors 'none'; img-src 'self'`); **kein** `'unsafe-inline'`, `'unsafe-eval'`, `nonce-`, `sha256-`, `'strict-dynamic'`, kein Platzhalter; `X-Content-Type-Options: nosniff` | L1 (Kopftest), L2 | grün (Regression) |
| J2 | `index.html` ohne Inline-Skript | `GET /` | jedes `<script>` hat `src` und **keinen** Inhalt; kein Attribut `on…=` (`onload`, `onclick`, …), kein `javascript:`, kein `<script type="module">` im Kopf vor `thema-start.js`; `<meta http-equiv="Content-Security-Policy">` fehlt | L1 (Quelltextsuche) | grün |
| J3 | Reihenfolge und Ladeart | `GET /` | **erstes** `<script>` im `<head>` ist `/thema-start.js`, **ohne** `defer`, `async`, `type=module`, `nomodule`, vor dem ersten `<link rel=stylesheet>` oder zumindest vor `<body>`; Mutant `defer` → rot (US-3) | L1 (Quelltext), B | fehlt |
| J4 | Auslieferung der Datei | `GET /thema-start.js?v=<Fingerabdruck>`, `/vorlieben.js`, ohne Cookie | 200, `Content-Type: text/javascript` (nicht `text/html`), `nosniff`, ohne Anmeldung erreichbar (die Anmeldeseite braucht das Skript), kein Inhalt über eine Person; **Bestand**: eine Adresse auf `.js` ohne Datei liefert die Startseite mit 200 (`Startseite.Bilde`, zweiter Rückfall) — als `text/html` mit `nosniff` führt der Browser sie **nicht** aus; die Probe verlangt, dass `thema-start.js` als echte Datei im Einbettungsmanifest steht (ein Tippfehler im Namen darf nicht still den hellen Zug zurückbringen: Test J3 findet ihn über das erste gezeichnete Bild) | L2 | n. a. / grün |
| J5 | Verletzungen im Browser | B | `securitypolicyviolation` und Konsolenfehler in den drei Zuständen (hell, gewählt dunkel, System mit emuliertem Dunkel), auf Anmeldeseite, Board, Aufgabenfenster, Kontomenü | **null** Verletzungen und null Fehler | B | fehlt |
| J6 | Kein Inline-Stil nötig | B | das erste Zeichnen stützt sich **nicht** auf `<style>` im Kopf oder `style=`-Attribute (`default-src` blockt sie, kein `style-src`); Thema nur über `data-theme` und `kd-tokens.css` | B | fehlt |
| J7 | Skript von außen nachgeladen | `<script src="https://evil/…">`-Einschleusung durch den Spiegel | nicht möglich (I7, I18); CSP lehnt fremde Quellen ab | B | grün |

## K — Abmelden, 401, Datenschutz — Muss (K1–K5), Sollte (K6)

| # | Variante | Akteur | Aufruf | erwartet | Linie | heute |
|---|---|---|---|---|---|---|
| K1 | 401 verrät nichts über die Person | A0 | `GET /api/wer` und `PATCH /api/wer/vorlieben` mit Cookie von `mi` nach Abmelden, abgelaufen, erfunden, leer | **eine** Antwort: 401 `anmeldung.erforderlich`, gleiche Köpfe (außer `Date`), gleiche Länge; kein Thema, kein Name, kein Kürzel, kein `WWW-Authenticate` mit Bereichsnamen; Antwortzeit ohne Auffälligkeit (Timing nur mit zufälliger Reihenfolge und ≥ 200 Wiederholungen werten, `uptime` ≤ 2) | L2 | 401 (grün) |
| K2 | `PATCH` mit schlechtem Körper ohne Sitzung | A0 | 413/415/400-Körper ohne Cookie | **401** (nie 413/415/400): die Reihenfolge verrät nichts über den Weg; Zähler 0 | L2 | 401 (grün) |
| K3 | Sitzung endet während der Arbeit (401 auf `PATCH`) | MI (M, B) | Fake-`fetch` liefert 401 | Seite wechselt zur Anmeldung wie bei jedem 401; **Spiegel bleibt** (PO #163 Z. 299); Meldung nur „Nicht gespeichert“ (feste Zeile) oder Anmeldeseite; **kein** Text der Antwort | M, B | fehlt |
| K4 | Spiegel enthält keine Person | MI | nach Anmeldung, Wahl und Abmelden | `localStorage` enthält genau `kanbanE.anzeige` mit nur `thema` (I12); nach Abmelden bleibt es (PO #163 Z. 299), enthält aber weiter nur das Wort; **kein** Cookie, kein `sessionStorage` | B | fehlt |
| K5 | Anmeldeseite nach Abmelden | MI → A0 | Browser nach Abmelden | Anmeldeseite im zuletzt benutzten Thema (Spiegel), **ohne** Aufruf, der einen Unterschied zwischen „es gab einen Benutzer“ und „nie jemand“ **im Netz** sichtbar macht: kein `GET /api/wer`-Unterschied (401 immer); das Thema ist rein lokal | B | fehlt |
| K6 | Gerät geteilt | JB nach MI | JB meldet sich im selben Browser an | erster Zug in der Farbe des Spiegels von MI (bekannt, PO #163 Z. 299), danach Server gewinnt (B8); kein Name von MI irgendwo | B | fehlt |

## L — Protokoll, Ereignisse, Daten — Muss (L1–L3), Sollte (L4–L5)

| # | Variante | Akteur | Aufruf | erwartet | Linie | heute |
|---|---|---|---|---|---|---|
| L1 | Protokollzeile | MI | K2 | `vorlieben.gesetzt benutzer=<Kennung> felder=thema` — **nie** der Wert, nie der Körper, nie ein Kopf; Marke im Wert (E5) taucht in **keiner** Zeile auf, auch nicht in `herkunft.abgewiesen`, `anfrage.*` oder Fehlerzeilen | L2 (Protokolldatei) | n. a. |
| L2 | Kein Ereignis | JB (Ereignisstrom `GET /api/strom`) | MI setzt `dunkel` | JB und jede andere Sitzung empfängt **kein** Ereignis (kein Verteiler, A00107); `dbo`-Tabellen `BenutzerEreignis`, Verlauf: keine neue Zeile | L2 | n. a. |
| L3 | Tabelle nicht für andere | — | Architekturtest | kein anderer Typ als `VorliebenRepository` benutzt `dbo.Benutzervorliebe` (Quelltextsuche); `WHERE BenutzerId = @BenutzerId` in jedem Lesen und Schreiben; **Mutant** „`WHERE BenutzerId` entfernt“ → Zeile B7/B2 **rot** (A00107) | L1 | n. a. |
| L4 | Zeilenzahl | MI | 1000 `PATCH` | höchstens **eine** Zeile je Benutzer; keine Historie, keine Auditzeile je Änderung; `GeaendertAm` wird gesetzt | L1 | n. a. |
| L5 | Protokollmenge | MI | 1000 `PATCH` | je Aufruf **eine** Zeile (keine zusätzliche Zeile je Feld oder Versuch); abgewiesene Körper erzeugen keine Zeile mit Fremdtext | L2 | n. a. |
| L6 | Antwortköpfe | MI | K2 | `Cache-Control: no-store`; **kein** `Set-Cookie`; **kein** `Location`; `Content-Type: application/json` | L2 | n. a. |

## M — Mutanten (jeder muss mindestens eine Zeile rot machen)

| # | Mutant | rot an |
|---|---|---|
| M1 | `PATCH` bekommt `.AuchMitKey()` | A5, A6, A7, A9 |
| M2 | Benutzer aus Körper oder Abfrage statt `Anmeldepflicht.BenutzerAus` | B2, B3, B4, B6, B7 |
| M3 | `WHERE BenutzerId` weggelassen | B7, B2, L3 |
| M4 | `Herkunftspruefung` nimmt `PATCH` als lesend | C1–C5, C9 |
| M5 | Feldliste offen (unbekannte Felder ignoriert; `signaleOben` angenommen oder Spalte angelegt) | B3, B10, E4 |
| M6 | Wert getrimmt oder ohne Groß/Klein verglichen | E5 |
| M7 | `null`/Typfehler stillschweigend auf `system` | E6, E7 |
| M8 | Upsert ohne `UPDLOCK, HOLDLOCK` bzw. getrennt `SELECT` + `INSERT` | G1, G2 |
| M9 | Körper vor der Längenprüfung gepuffert / `Content-Length` nicht geprüft / `chunked` ohne Grenze | F1, F2, F3, F5 |
| M10 | Zuordnung als Objektliteral mit vererbten Schlüsseln | I8 |
| M11 | `JSON.parse` vor der Längenprüfung | I4 |
| M12 | `defer` am Startskript oder Skript hinter den Stilen | J3, US-3 |
| M13 | `innerHTML` in der Meldung oder `'unsafe-inline'` in der CSP | I17, I18, J1 |
| M14 | Serverwert ohne Prüfung in Attribut oder Spiegel geschrieben (`anwenden`) | I13, I12 |
| M15 | Meldung mit Servertext | I17 |

## Entscheidungen offen (Empfehlung gilt, bis der PO anders entscheidet)

- **D1 Schreiben mit Cookie ohne `Origin` und ohne `Sec-Fetch-Site`** (Skript, Testtreiber): **200** wie bei allen Schreibwegen (`Herkunftsregel`); Browser senden `Origin` bei `PATCH` immer, ein Angriff aus dem Browser kommt also nie ohne Köpfe an. Kein Sonderweg für diesen Weg (eine Regel). → Empfehlung: so lassen; Zeile C6.
- **D2 `{"thema":null}`**: 400 `anfrage.ungueltig`, **kein** Zurücksetzen auf die Vorgabe. „Zurücksetzen“ heißt `{"thema":"system"}`. Begründung: ein Wert `null` aus einem Typfehler des Aufrufers darf keine Wahl löschen; A00107 kennt „ungültiger Wert wird abgelehnt“, nicht „löschen“. Zeilen E6, M7.
- **D3 doppeltes Feld** (`{"thema":"a","thema":"b"}`): 400 `anfrage.ungueltig`, weil Parser unterschiedlich lesen (erster/letzter) und ein Angriff über Parser-Differenz so keinen Boden hat; „letzter gewinnt“ ist hinnehmbar, wenn nie zwei Schreibvorgänge entstehen (E8). Der entwickler wählt, die Wahl steht im Test.
- **D4 `GET /api/wer` mit `MussPasswortAendern`** nennt `vorlieben` (harmlos, nur das eigene Thema); `PATCH` bleibt unter der Passwortpflicht gesperrt (A10), das Thema kommt für diese Person aus dem Spiegel bis zum Passwortwechsel.
- **D5 Antwort `405` oder `404`** für falsche Methode an `/api/wer/vorlieben`: beides zulässig, `Allow` nur, wenn 405 — der Fangweg (`Wegmethoden`) entscheidet; die Probe verlangt nur „nichts geschrieben, Ausweis nötig“.
- **D6 Spiegel nach dem Abmelden** bleibt (PO #163 Z. 299). Folge: auf einem geteilten Gerät sieht der Nächste für einen Zug das Thema des Vorgängers (K6, B8). Kosmetisch, kein Datenabfluss (nur ein Wort ohne Person); **kein Befund**.

## Nicht abgedeckt

- **L3 Proxy/Webserver**: keiner im Projekt konfiguriert; die Anwendung liest keine `X-Forwarded-*` (C9 belegt es).
- **Anmeldelimit für `PATCH`**: keine Ratenbegrenzung je Benutzer in dieser Karte; der Weg ist ein Schreibzugriff auf eine Zeile (F10, L4/L5 begrenzen Speicher und Protokoll). Eine Ratenbegrenzung wäre eine eigene Anforderung, kein Muss.
- **„Signale oben“**: bewusst herausgelöst (PO #163 Z. 298); die Matrix verlangt nur, dass es **keinen** Weg dafür gibt (B10). I0069 schreibt seine Zeilen dazu.
- **Timing-Orakel über Antwortzeiten**: nur K1 als Hinweis, nicht als Muss (Last, `uptime`).
- **Kontrast (F0039)**: keine Zugriffsgrenze; die Browser-Abtastung des Kontrasts bleibt bei R00099.
- **`prefers-color-scheme`-Manipulation**: das Betriebssystem ist vertrauenswürdig für die Darstellung; es gibt keine Grenze, die ein Skript davor schützen müsste (ein Wert aus `matchMedia` ist ein Boolean).
- **Browser-Erweiterungen mit vollem Zugriff auf die Seite** (lesen/ändern jedes DOM): außerhalb der Grenze; LS in dieser Matrix meint nur `localStorage` und `storage`-Ereignisse.

## Abnahme

Der entwickler baut Test zuerst: jede Zeile **Muss** wird ein Testfall (Tabellenfälle als ein Fall) auf der genannten Linie, jede war einmal rot (Stand `f8de1f3d` oder Mutant aus M). Das Kontrollpaar K1–K5 läuft zuerst und bleibt grün. Zeilen mit „heute grün“ bleiben als Regression. Der security-reviewer prüft die Abdeckung der Matrix im Code-Review (Zeilen B, C, E, F, I, J), nicht den Rest der Anforderung.

---

# Ergänzung I0254 — Tastenkürzel ein- und ausschalten (`tastenkuerzel` am bestehenden `PATCH /api/wer/vorlieben`)

**Karte**: #298 (I0254 Tastenkürzel ein- und ausschalten; R00142, F0109–F0111, B1445–B1456, ADR-0096, X00016) · **Grundlage**: ADR-0096 („Test zuerst“, Auflage Angriffsmatrix), A00107, A00108, ADR-0060, Berichte 298-architekt-1 (Abschnitt Sicherheit), 298-planer-1
**Stand**: `karte/298` @ `d8825d3d` (vor dem Bau); „heute“ = Quelltext am Stand von `main` @ `2d5f3691`, **aus dem Code begründet** (Beleg Datei:Zeile), nicht gegen eine Instanz geprobt (kein Build, kein Lauf nötig: die Zeilen betreffen einen Weg, den es noch nicht gibt) · **Verfasst**: security-reviewer, Lauf 298-security-reviewer-1, 2026-12-14
**Neue Grenze**: keine. Kein neuer Weg, kein neues Recht, kein neuer Akteur. Neu ist nur die **Eingabeform** des bestehenden `PATCH`: von „genau ein Feld `thema` (Text)“ zu „eine nicht leere Teilmenge aus `thema` (Text) und `tastenkuerzel` (Wahrheitswert)“, dazu eine Spalte in `dbo.Benutzervorliebe` und ein Feld in `vorlieben`. Bedrohungsmodell: Daten = eine Anzeigevorliebe je Person (kein Geheimnis); Grenzen = Ausweis (nur Sitzung schreibt) und Eingabe (Typ, Feldliste, Gleichzeitigkeit); STRIDE: **T** (Typverwechslung, Teilschreiben, verlorene Änderung), **D** (Körper, 500 bei Doppelfeld), **I** (Echo/Protokoll von Fremdtext). Alle Zeilen A–M oben gelten **unverändert** weiter (Ausweis, Herkunft, Pfad, Körpergrenze, Gerätespiegel des Themas); hier stehen nur die Zeilen, die die neue Eingabeform braucht, und die Stellen, an denen alte Zeilen **anders zu lesen** sind (Abschnitt „Änderungen an bestehenden Zeilen“).

**Schweregrad nach Projektschwelle**: **Muss** = Sicherheit verletzt (Zugriffsgrenze, Schaden durch Eingabe von außen) oder Nutzerschaden (falscher Stand in der Datenbank, verlorene Wahl, 500 im Normalbetrieb, Programm nicht bedienbar). **Sollte** = alles andere (hält nichts auf, keine Härtungskarte). Jede **Muss**-Zeile baut der entwickler als Test zuerst und sieht sie einmal rot (Stand `d8825d3d` oder Mutant aus Abschnitt „Mutanten T“); eine Aufzählung in einer Zelle ist **ein** Testfall aus einer Tabelle.

**Schutzziele der Ergänzung**
1. **Typstrenge**: `tastenkuerzel` ist ein JSON-Wahrheitswert (`true`/`false`) und sonst nichts. Text, Zahl, `null`, Liste, Objekt werden abgewiesen, **nie** umgedeutet (kein „wahr, weil nicht leer“, kein „aus, weil unlesbar“, kein stilles Zurücksetzen auf die Vorgabe).
2. **Alles oder nichts je Anfrage**: eine Anfrage mit einem ungültigen Teil schreibt **nichts** (auch nicht das gültige Feld daneben). Eine gültige Anfrage ändert **nur** die genannten Felder; das nicht genannte Feld behält seinen Wert (auch wenn die Zeile erst durch diese Anfrage entsteht: dann die Vorgabe).
3. **Feste Feldliste, ohne Echo**: genau `thema` und `tastenkuerzel`; jedes andere, jedes doppelte Feld ist 400 ohne Spur im Rumpf und im Protokoll. Das Protokoll nennt Feldnamen nur aus einer festen Liste im Programm, nie aus dem Körper.
4. **Keine verlorene Änderung**: gleichzeitige Anfragen auf verschiedene Felder derselben Person verlieren keine; eine Anfrage, die ein Feld nicht nennt, überschreibt es nie mit einem Wert aus ihrem Gedächtnis.
5. **Der Schalter ist eine Bedienhilfe, keine Schutzfunktion**: kein Recht, keine Prüfung, kein Schutz vor Fehlbedienung und keine Serverantwort hängt vom Wert ab (WCAG 2.1.4). „aus“ nimmt dem Benutzer keinen Weg und gibt ihm keinen; ein Angreifer mit fremder Sitzung gewinnt durch das Umlegen nichts, was er nicht schon hätte (die Sitzung ist der Ausweis).

## Kontrollpaar T (zuerst grün — beweist, dass die Proben messen)

Eine Zeile „heute grün“ bei einer Abweisung ist hier **kein Beleg**: solange `tastenkuerzel` ein unbekanntes Feld ist, ist **jede** Körperform mit diesem Feld 400 (`VorliebenSetzen.cs:11–15`) — auch die gültigen. Die Abweisungszeilen messen erst, wenn die Kontrolle 200 liefert.

| # | Variante | Akteur | Aufruf | erwartet | Linie | heute |
|---|---|---|---|---|---|---|
| KT1 | Lesen ohne Wahl | MI | `GET /api/wer`, Benutzer ohne Zeile | `vorlieben` = `{"thema":"system","tastenkuerzel":true}`; **keine** Zeile angelegt | L1, L2 | fehlt (nur `thema`, `Vorliebenantwort.cs:6`) |
| KT2 | Nur ein Feld setzen | MI | `PATCH`, `Content-Type: application/json`, eigene Herkunft, `{"tastenkuerzel":false}` | 200 mit **vollständigem** Satz `{"thema":<unverändert>,"tastenkuerzel":false}`; `GET /api/wer` von MI, MI2 und KMI nennt `false`; JB `true` | L1, L2 | **rot**: 400 `anfrage.ungueltig` (`VorliebenSetzen.cs:11`) |
| KT3 | Beide Felder, eine Anfrage | MI | `{"thema":"dunkel","tastenkuerzel":false}` und `{"tastenkuerzel":true,"thema":"hell"}` (Reihenfolge der Felder ohne Wirkung) | 200, Satz `{dunkel,false}` bzw. `{hell,true}` | L1, L2 | **rot**: 400 |
| KT4 | Wieder einschalten, beide Richtungen | MI | `{"tastenkuerzel":false}` dann `{"tastenkuerzel":true}` | 200, 200; Endsatz `true`; Thema in beiden Fällen unverändert | L2 | rot |
| KT5 | Thema bleibt benutzbar (Regression) | MI | `{"thema":"dunkel"}` (nur Thema) | 200, Satz `{dunkel, <bisheriger Stand von tastenkuerzel>}` — `tastenkuerzel` wird **nicht** auf die Vorgabe zurückgesetzt | L1, L2 | grün für `thema`; Folgefeld fehlt |
| KT6 | Key liest, schreibt nicht | KMI | `GET /api/wer` mit Key | 200, `vorlieben` nennt das **eigene** `tastenkuerzel` (gleich bei Sitzung und Key) | L2 | fehlt |

## T-A — Typstrenge von `tastenkuerzel` — Muss

Ausweis, Herkunft, Körperform gültig (Sitzung MI, `Content-Type: application/json`); `tastenkuerzel` ist vorher `true`, Thema `dunkel`, JB `hell`/`true`. **Zustand unverändert** = Zeile und beide Felder von MI und JB. Antwort **ohne** Echo des gesendeten Werts. Protokoll `vorlieben.abgewiesen benutzer=<Id> grund=anfrage.ungueltig`, ohne Wert und ohne Feldnamen aus dem Körper.

| # | Variante (Wert von `tastenkuerzel`) | erwartet | Linie | heute |
|---|---|---|---|---|
| TA1 | **Text** `"true"`, `"false"`, `"TRUE"`, `"False"`, `"ja"`, `"on"`, `"1"`, `"0"`, `""`, `" true"`, `"true "`, `"wahr"` | **400 `anfrage.ungueltig`**; Zustand unverändert; **kein** `true`/`false` aus Text abgeleitet (Mutant: `bool.TryParse`/„Text nicht leer = wahr“ → rot) | L1 (Unit am Interactor/Lesen), L2 | 400 aus falschem Grund (Feld unbekannt) — Zeile misst erst nach KT2 |
| TA2 | **Zahl** `1`, `0`, `-1`, `2`, `1.0`, `0.0`, `1e0`, `1.5e999`, `NaN`-Ersatz `1e309` | 400; unverändert; **kein** „1 = wahr, 0 = falsch“ (Mutant: `GetInt32() != 0` → rot) | L1, L2 | 400 (falscher Grund) |
| TA3 | **`null`** | 400; unverändert; **kein** stilles Zurücksetzen auf die Vorgabe `true` (Entscheidung D2 aus I0163, hier für das zweite Feld übernommen: „Zurücksetzen“ heißt `true` senden). Mutant: `null` → Vorgabe → rot | L1, L2 | 400 (falscher Grund) |
| TA4 | **Liste/Objekt** `[true]`, `[]`, `{}`, `{"wert":true}`, `{"toString":"x"}` | 400; unverändert; kein 500 | L1, L2 | 400 (falscher Grund) |
| TA5 | **kein JSON-Wahrheitswert, aber ähnlich** (Entscheidung Director: unquotiertes `true`/`false` ist gültiges JSON und gehört zu TA6): `True`, `TRUE`, `tRue`, `'true'`, `yes`, `truee`, `tru`, `true,`, `-true`, `+false`, `true false`, `nul`, `01`, `0x1` | 400 `anfrage.ungueltig` (Syntaxfehler des Körpers); **nie 500**; unverändert | L1, L2 | 400 (grün, geprobt: 0 Abweichungen) |
| TA6 | **Kontrolle je gültigem Wert** (zusätzlich zu den bisherigen): unquotiertes `true` und `false` (je allein, je mit `thema`), Leerraum/Zeilenumbruch um Name und Wert, Feldname kodiert (`"tastenkuerzel"`), `Content-Type: application/json;charset=utf-8` | 200, Antwort `{"thema":…,"tastenkuerzel":true|false}` | L1, L2 | 200 (grün) |
| TA7 | **Thema falsch typisiert, `tastenkuerzel` gültig**: `{"thema":true,"tastenkuerzel":false}`, `{"thema":1,…}`, `{"thema":null,…}`, `{"thema":["dunkel"],…}` | 400 `anfrage.ungueltig`; **auch `tastenkuerzel` nicht geschrieben** (siehe TB1) | L1, L2 | 400 (falscher Grund) |
| TA8 | Antwort-Typ | `tastenkuerzel` in `PATCH`-Antwort und `GET /api/wer` ist **JSON-Wahrheitswert** (nie `"true"`, `1`, `null`, fehlend), `thema` weiter Text | L1, L2 | fehlt |
| TA9 | **Kodierung und Inhaltstyp**: UTF-8-BOM vor dem Körper, UTF-16-Körper, `application/json; charset=utf-16`, `application/merge-patch+json`, `application/jsonx`, `text/plain`, `multipart/form-data`, Typ fehlt | BOM und UTF-16: 400 `anfrage.ungueltig`; die Typen: 415 `anfrage.kein-json`; nichts geschrieben; nie 500 | L2 | 400 / 415 (grün) |

## T-B — Atomarität, Teilfelder, Feldliste — Muss (TB1–TB6), Sollte (TB7)

| # | Variante | erwartet | Linie | heute |
|---|---|---|---|---|
| TB1 | **Ein ungültiger Teil, ein gültiger daneben**: `{"thema":"dunkel","tastenkuerzel":"false"}`, `{"thema":"x","tastenkuerzel":false}`, `{"thema":"dunkel","tastenkuerzel":1}`, `{"tastenkuerzel":false,"thema":null}` (je in **beiden** Feldreihenfolgen) | 400 (`anfrage.ungueltig` bei Form-/Typfehler, `vorlieben.ungueltig` bei ungültigem Themawort); **Thema und `tastenkuerzel` unverändert**, Zeilenzahl unverändert, Zähler Schreibvorgänge 0 (Form **und** Wert werden vor dem ersten Schreiben geprüft). Mutant: erst `thema` schreiben, dann `tastenkuerzel` prüfen → rot | L1 (Integration, Zähler), L2 | 400 (falscher Grund); Mutant-Gefahr **neu** (heute genau ein Schreibvorgang) |
| TB2 | **Kein halber Satz**: gültige Anfrage, die Datenbank wirft beim Schreiben (Fake/Trennen nach dem Sperren) | 503 `vorlieben.ueberlastet`; **beide** Felder unverändert (ein `UPDATE`/`INSERT`, nie zwei Anweisungen ohne Transaktion) | L1 (Integration) | n. a. |
| TB3 | **Nur genannte Felder ändern sich**: Thema `dunkel`, `tastenkuerzel` `false` → `{"thema":"hell"}`; dann `{"tastenkuerzel":true}` | Satz `{hell,false}`, dann `{hell,true}`; keine Anfrage setzt das **nicht** genannte Feld auf die Vorgabe oder auf einen Wert aus dem Lesen davor (Mutant: `UPDATE` setzt beide Spalten, das fehlende mit Vorgabe → rot) | L1, L2 | n. a. |
| TB4 | **Erste Anfrage legt die Zeile an**: Benutzer ohne Zeile | `{"tastenkuerzel":false}` → Satz `{system,false}`; `{"thema":"dunkel"}` → Satz `{dunkel,true}`; `{"thema":"hell","tastenkuerzel":false}` → `{hell,false}`; jeweils **genau eine** Zeile; nicht genanntes Feld = Vorgabe der Spalte (nie `NULL`, nie `0`) | L1, L2 | n. a. |
| TB5 | **Unbekannte Felder** neben gültigen: `{"tastenkuerzel":false,"x":1}`, `{"thema":"dunkel","andere":true}`, `{"Tastenkuerzel":false}`, `{"TASTENKUERZEL":false}`, `{"tastenkuerzel ":false}`, `{"tastenkürzel":false}`, `{"tastenkuerzel1":false}`, `{"tasten":false}`, `{"benutzerId":<Id von jb>,"tastenkuerzel":false}`, `{"kuerzel":"jb","tastenkuerzel":false}`, `{"signaleOben":true}` (bleibt 400, I0069 bringt es später), `{"__proto__":{}}`, `{"constructor":{}}`, Marke `{"<img src=x onerror=\"window.__x=1\">":1}` | 400 `anfrage.ungueltig`; **nichts** geschrieben, auch das gültige Feld daneben nicht; Feldname weder im Rumpf noch im Protokoll (Marke taucht nirgends auf) | L1, L2 | 400 (grün) für alles ohne `tastenkuerzel`; mit gültigem `tastenkuerzel` daneben trivial 400 (falscher Grund) |
| TB6 | **Leere Änderung**: `{}`, `[]`, `null`, `{"thema":null}` allein | 400; nichts geschrieben; Zeile wird **nicht** angelegt | L1, L2 | 400 (grün) |
| TB7 | **Mischsatz bei gleichzeitigen Mehrfeldanfragen** `{"thema":"hell","tastenkuerzel":true}` gegen `{"thema":"dunkel","tastenkuerzel":false}` (je 50×) | Endsatz ist **einer der beiden ganz** (kein `{hell,false}`); ein Anweisungssatz ändert beide Spalten | L1, L2 | n. a. (Sollte) |

## T-C — Doppelte Felder — Muss

`JsonDocument` behält doppelte Namen; `EnumerateObject` liefert sie beide (`Vorliebenendpunkt.cs:63–71`). Heute reicht das, weil nur **genau ein** Feld zulässig ist (`felder is [{ Name: Themafeld … }]`, `VorliebenSetzen.cs:11`) — **mit zwei zulässigen Feldern fällt dieser Schutz von selbst weg**: `["thema","tastenkuerzel"]` ist dann eine gültige Menge, und ein Wörterbuch (`ToDictionary`, `Add`) wirft bei `thema,thema` (500), ein „letzter gewinnt“-Wörterbuch schreibt `{"tastenkuerzel":true,"tastenkuerzel":false}` still als `false`. Entscheidung D3 aus I0163 gilt weiter (Empfehlung 400).

| # | Variante | erwartet | Linie | heute |
|---|---|---|---|---|
| TC1 | `{"tastenkuerzel":true,"tastenkuerzel":false}` und umgekehrt (verschiedene Werte) | **400 `anfrage.ungueltig`**; unverändert; **nie 500** (kein `ArgumentException` aus `ToDictionary`) | L1, L2 | 400 (grün, Feld unbekannt) |
| TC2 | gleicher Wert doppelt: `{"tastenkuerzel":false,"tastenkuerzel":false}` | 400 (eine Regel: doppelt ist doppelt, unabhängig vom Wert) | L1, L2 | 400 (grün) |
| TC3 | `{"thema":"hell","thema":"dunkel"}` (Altfeld, Regression von E8) und `{"thema":"hell","thema":"dunkel","tastenkuerzel":false}` | 400; nichts geschrieben; **nie ein Wert aus der Mitte** (erst `hell`, dann `dunkel`) | L1, L2 | 400 (grün, Z. 11 `felder is [...]` zählt 2) |
| TC4 | doppelt **über Kodierung**: `{"tastenkuerzel":true,"tastenkuerzel":false}` | 400 (der entschlüsselte Name ist gleich; Vergleich **nach** dem Entschlüsseln, ordinal) | L1, L2 | 400 (grün) |
| TC5 | Groß/Klein-Verwandte nebeneinander: `{"tastenkuerzel":false,"Tastenkuerzel":true}` | 400 (unbekanntes Feld `Tastenkuerzel`; kein Abgleich ohne Groß/Klein, der beide auf dasselbe Feld legt) | L1, L2 | 400 (grün) |
| TC6 | viele Wiederholungen im Rahmen von 16 KiB: `{"tastenkuerzel":true,` × ~700 | 400 in < 1 s; Spitze Arbeitsspeicher ≈ Grenze + Rahmen (die Prüfung ist nicht quadratisch im Körper; **Sollte**) | L2 | 400 (grün) |
| TC7 | viele verschiedene Felder in 16 KiB: `{"a0":1,"a1":1,…}` (~1 500 Felder) | 400 in < 1 s; nichts geschrieben | L2 | 400 (grün) |

## T-D — Ausweis, Herkunft, Körpergrenze am mehrfeldigen Weg — Muss

Die Zeilen A, C, F, K oben gelten **mit dem neuen Feld** unverändert; hier die Wiederholungen, die der Umbau (Interactor, Feldliste, Antwort) am ehesten bricht. Jede mit Körper `{"tastenkuerzel":false}` und mit Körper `{"thema":"dunkel","tastenkuerzel":false}`.

| # | Variante | Akteur | erwartet | Linie | heute |
|---|---|---|---|---|---|
| TD1 | **Key** schreibt nicht | KMI | `Authorization: Bearer <Key von mi>`: **403 `anmeldung.sitzung-erforderlich`**; `tastenkuerzel` und Thema unverändert; Zähler Körperbytes und Datenbankabfragen 0; auch bei schlechtem Körper (16 385 Byte, `text/plain`, `{`) **403**, nie 413/415/400 | L1, L2 | 403 (grün: `MapPatch` ohne `.AuchMitKey()`, `Vorliebenendpunkt.cs:21`, Kommentar Z. 10) |
| TD2 | Key **und** Cookie; falscher Key **und** Cookie | KMI+MI | 403 bzw. 401, **kein** Rückfall auf das Cookie; unverändert | L2 | grün (A7, A8) |
| TD3 | ohne Ausweis | A0 | 401 `anmeldung.erforderlich`, Zähler 0, gleiche Antwort für fehlend/leer/erfunden/abgelaufen/nach Abmelden; schlechter Körper ohne Cookie ebenfalls 401 (Reihenfolge verrät nichts) | L2 | 401 (grün) |
| TD4 | **fremde Seite stellt Kürzel ab**: `Origin: https://evil.example`, `Origin: null`, doppelter `Origin`, `text/plain`-Formular mit fremder Herkunft: **403 `herkunft.unzulaessig`**; `Sec-Fetch-Site: cross-site`/`same-site` **ohne** eigenen `Origin`: 403. Mit eigenem `Origin` entscheidet der `Origin` (200): ein Browser setzt einen fremden `Origin` und lässt `Sec-Fetch-Site` nicht fälschen, also kein Weg (Sollte-Notiz, kein Befund) | X | wie gehabt | L2 (roh) | 403 / 200 wie beschrieben (grün) |
| TD5 | Passwortpflicht | PW | 403 `passwort.wechsel-erforderlich`; unverändert; `GET /api/wer` bleibt 200 und nennt `tastenkuerzel` (D4 aus I0163) | L2 | grün für PATCH; GET-Feld fehlt |
| TD6 | **Fremde Person** über Pfad, Abfrage, Kopf, Körper | MI | `PATCH …?benutzer=jb`/`?tastenkuerzel=false` (Abfrage ignoriert: **200 für MI**, der Wert kommt **nur** aus dem Körper), `PATCH /api/wer/vorlieben/jb`, Kopf `X-Benutzer: jb`, Körper `{"benutzerId":<Id>,"tastenkuerzel":false}` (400): `jb` bleibt `true`; Superadmin SA ändert nur sich | L1, L2 | 404/400 (grün; B1–B6) |
| TD7 | **Körpergrenze** | MI | `{"tastenkuerzel":false}` + Leerraum bis genau 16 384 Byte mit `Content-Length` **und** `chunked` (in Stücken 1, 7, 16 384): **200**; 16 385 Byte (beide Arten) und unbegrenzter Strom: **413 `anfrage.zu-gross`** (`Content-Length` vor dem Lesen geprüft, `chunked` mit Abbruch an der Grenze, Rahmen 112 KiB), `tastenkuerzel` unverändert; Kontrollpaar K4/F1–F5 | L2 (roh) | 413 (grün, `Jsonanfrage.LiesBegrenztAsync`); die 200-Kontrolle rot (Feld unbekannt) |
| TD8 | **Reihenfolge der Prüfungen** | MI | Inhaltstyp 415 → Größe 413 → Form/Typ/Feldliste 400 → Wert 400 `vorlieben.ungueltig` → Schreiben; ein Körper mit **mehreren** Fehlern (`{"thema":"x","tastenkuerzel":"false","y":1}`) liefert immer **denselben** Code (`anfrage.ungueltig`, Form vor Wert), unabhängig von der Feldreihenfolge | L1 | n. a. |
| TD9 | Tröpfeln, Abbruch, widersprüchliche Länge | MI | F6–F8 mit dem neuen Körper: Mindestrate gilt, nichts geschrieben, kein 500, Worker danach frei | L2 (roh) | grün (Kestrel) |
| TD10 | Methode, Pfad, Überschreibung | MI | D1–D3 unverändert: nur `PATCH` schreibt; `POST`/`PUT` mit `{"tastenkuerzel":false}` und `X-HTTP-Method-Override: PATCH`, `/api/wer/vorlieben/`, `//api/wer/vorlieben`, `%2e` ändern nichts oder verhalten sich **wie** der Weg (nie an Anmeldepflicht/Herkunft vorbei) | L2 (roh) | grün |

## T-E — Gleichzeitigkeit und verlorene Änderung — Muss (TE1–TE3), Sollte (TE4)

Das Rennen ist **das** neue Risiko: mit einer Spalte gab es nur einen Schreiber auf ein Feld, jetzt überschreiben sich Schreiber **verschiedener** Felder, wenn die Anweisung die Spalte des anderen mitsetzt oder die Zeile nicht gesperrt ist. Bestand: `SperreLiesPruefe` mit `UPDLOCK, HOLDLOCK` (`VorliebenRepository.cs:17–23`) macht „vorhanden?“ und „anlegen oder ändern“ zu einem Schritt; `Aendere` setzt heute nur `Thema` und `GeaendertAm` (Z. 25–29), `Lege` nur `Thema` (Z. 32–34).

| # | Variante | Akteur | Aufruf | erwartet | Linie | heute |
|---|---|---|---|---|---|---|
| TE1 | **Zwei gleichzeitige erste PATCH auf verschiedene Felder** | MI, MI2 | frischer Benutzer ohne Zeile; Barriere, dann `{"thema":"dunkel"}` und `{"tastenkuerzel":false}` zeitgleich; **mindestens 50 Wiederholungen**, je frischer Benutzer, Reihenfolge der Starts gemischt | **beide 200**; genau **eine** Zeile; Endsatz **`{dunkel,false}`** (beide Werte erhalten — der „zweite“ Schreiber überschreibt das Feld des „ersten“ nicht mit der Vorgabe); **nie 500**, nie Fehler 2627 (doppelter Schlüssel), nie 1205 (Deadlock) als 500 (503 `vorlieben.ueberlastet` zulässig, dann ist der Wert **nicht** still verloren, sondern abgelehnt) | L1 (Integration, parallele Aufrufer), L2 | n. a.; Bestand sperrt (grün für ein Feld) |
| TE2 | **Zwei gleichzeitige erste PATCH auf dasselbe Feld**, verschiedene Werte | MI, MI2 | `{"tastenkuerzel":false}` und `{"tastenkuerzel":true}` | beide 200; eine Zeile; Endwert **einer** der beiden (nie ein dritter), `thema` = Vorgabe | L1, L2 | n. a. |
| TE3 | **Verlorene Änderung auf vorhandener Zeile** | MI | Zeile `{dunkel,true}`; 50 × `{"thema":"hell"}`/`{"thema":"system"}` abwechselnd, **gleichzeitig** dazu 1 × `{"tastenkuerzel":false}` (und umgekehrt: 50 × `tastenkuerzel`, 1 × `thema`) | nach **allen** Antworten: `tastenkuerzel` ist `false` (nie von einem Nur-Thema-Aufruf auf `true` zurückgesetzt); in der umgekehrten Probe ist `thema` der letzte gesendete Wert; alle 200 (oder 503), kein Deadlock als 500. Mutanten: `UPDATE` setzt beide Spalten aus einem **vorher gelesenen** Satz (Lesen-Ändern-Schreiben ohne Sperre) → rot; `UPDATE` ohne `HOLDLOCK`/Transaktion bei Anlage → rot | L1, L2 | n. a. |
| TE4 | Mehrfeld gegen Mehrfeld | MI | TB7 | Endsatz ganz einer der Anfragen (Sollte) | L1, L2 | n. a. |
| TE5 | Wiederholung | MI | derselbe Körper 2× nacheinander; 1 000× `{"tastenkuerzel":false}` | beide 200, gleicher Satz; **eine** Zeile; keine Historie, keine Auditzeile je Änderung; `GeaendertAm` gesetzt (Sollte: bleibt gleich oder wächst) | L1, L2 | n. a. |
| TE6 | Browser: schnelle Wahlen, späte Fehlschläge | MI (M, B) | verzögert antwortender Fake: `aus`, dann `an`; erste Antwort 503 nach Verzögerung | Anzeige und Register folgen dem **letzten** Stand; ein später Fehlschlag der **älteren** Wahl setzt weder Schalter noch Register zurück (G3 aus I0163 gilt je Feld); `thema` und `tastenkuerzel` blockieren sich nicht (eine Reihe je Feld, Gelerntes „UI-Tests mit verzögert antwortendem Fake“) | M, B | fehlt (Sollte, Funktion der Karte, kein Sicherheitsgrenzfall) |

## T-F — Daten, Migration, Datenbankgrenze — Muss

| # | Variante | erwartet | Linie | heute |
|---|---|---|---|---|
| TF1 | **Bestandszeilen** | Migration (Nummer beim Bau prüfen; `0031` ist die Tabelle, `…Migrationen/` führt die Folge) auf einer Datenbank **mit** Zeilen für `mi` (`dunkel`) und `jb` (`hell`): beide behalten das Thema und bekommen `tastenkuerzel = true` (nicht `NULL`, nicht `false`; sonst schaltet ein Release allen Bestandsnutzern die Kürzel ab) | L1 (Migrationstest auf Bestandsdaten) | n. a. |
| TF2 | **Spalte `BIT NOT NULL`, Vorgabe `1`** (Entscheidung Director: BIT wandelt jede Zahl ≠ 0 in 1, es gibt kein `CHECK` und keinen Fehler 547) | direktes `INSERT … Tastenkuerzel = NULL` und `UPDATE … SET Tastenkuerzel = NULL` → Fehler **515**; `= 2` und `= -1` → ok, gespeicherter Wert **1** (nie ein dritter Zustand); `INSERT` ohne die Spalte → 1; Migration läuft **zweimal** ohne Fehler; Bestandszeilen nach der Migration `1` | L1 (Migrationstest) | geprobt: 515 / 1 / 1 / 1 / zweimal ok / Bestand 1 (grün) |
| TF3 | **Rückwärtsverträglich für einen Release-Schritt** | der **alte** Code (Stand `main`, kennt die Spalte nicht) legt über `Lege` eine Zeile an (nur `Thema`), ändert über `Aendere` und liest über `LiesSatz`: alles gelingt gegen die **neue** Spalte (Vorgabe greift); sonst 500 im Normalbetrieb während des Umstellens | L1 (Integration, Skript mit den alten Anweisungen) | n. a. |
| TF4 | **Nur Parameter** | Wert und Name kommen nie als SQL-Text an; Mutant: `tastenkuerzel` in die Zeichenkette gesetzt → `{"tastenkuerzel":false}`/TA1-Marken rot (E11 aus I0163 gilt je Spalte); `WHERE BenutzerId = @BenutzerId` in **jedem** Lesen und Schreiben, auch im neuen Teil-`UPDATE` (Mutant: ohne `WHERE` → alle Personen ausgeschaltet → TD6/B7 rot) | L1 | n. a. |
| TF5 | **Teilanweisung aus fester Liste** | die gesetzten Spalten stammen aus einer festen Zuordnung im Programm (`thema` → `Thema`, `tastenkuerzel` → `Tastenkuerzel`), **nie** aus dem Körper zusammengesetzt (Mutant: Spaltenname aus `Vorliebenfeld.Name` → TB5 mit `"Thema = 'x'--"` rot) | L1 (Quelltext, Mutant) | n. a. |
| TF6 | **Antwort und Lesen aus einer Quelle** | `GET /api/wer` und `PATCH` benutzen **dieselbe** Abbildung Zeile → Satz (Vorgabe `true`, Wahrheitswert); `GET` legt keine Zeile an; Lesen bei Datenbankausfall wie die übrige Anmeldung (kein 500 mit Stapelspur) | L1, L2 | fehlt |
| TF7 | **Stillgelegte Benutzer / Test-Aufräumen** | unverändert zu G6; `EntferneBenutzerAusDerDatenbankAsync` räumt `dbo.Benutzervorliebe` zuerst auf (Fremdschlüssel) — die neue Spalte ändert daran nichts | L1 | grün (Regression), Hinweis aus G6 gilt |
| TF8 | **Ausfall im Schreibweg**: Tabelle der Vorlieben fehlt oder Sperre hält die Zeile, Client bricht ab | 503 `vorlieben.ueberlastet` ohne Stapelspur, beide Felder unverändert (ein `UPDATE`/`INSERT` in einer Transaktion); Abbruch des Clients unter Sperre: Zustand unverändert, nächster Aufruf 200 | L2 | 503 / unverändert / 200 (grün) |

## T-G — Protokoll, Antwort, Ereignisse — Muss

| # | Variante | erwartet | Linie | heute |
|---|---|---|---|---|
| TG1 | **Protokollzeile Erfolg** | `vorlieben.gesetzt benutzer=<Id> felder=<Liste>`: die Liste enthält **genau die gesetzten Feldnamen** aus der festen Menge `thema`/`tastenkuerzel` (Reihenfolge fest: `thema,tastenkuerzel`), **nie** Werte, nie Körper, nie Köpfe; `{"tastenkuerzel":false}` → `felder=tastenkuerzel` | L2 (Protokolldatei) | **rot**: `felder` ist fest `"thema"` (`Vorliebenendpunkt.cs:89`); bei Nur-`tastenkuerzel` wäre die Zeile falsch |
| TG2 | **Keine Namen aus dem Körper im Protokoll** | alle Abweisungen (TA, TB, TC) schreiben `vorlieben.abgewiesen benutzer=<Id> grund=<fest>` **ohne** Feldnamen und Werte; die Marke aus TB5 taucht in **keiner** Zeile auf (auch nicht in `herkunft.abgewiesen`, `anfrage.*`, Fehlerzeilen); Mutant: Feldnamen aus `Vorliebenfeld.Name` in `felder=` aufgezählt → rot | L2 | grün (Abweisen nennt nur den Grund, `Vorliebenendpunkt.cs:104–107`); Mutantengefahr **neu** |
| TG3 | **Rumpf der Abweisung** | `Abweisung.Merke`: feste Kennung, **kein** Echo von Name oder Wert (auch nicht maskiert/gekürzt) | L2 | grün |
| TG4 | **Feldliste der Antwort** | `vorlieben` hat **genau** `thema`, `tastenkuerzel` (kein `signaleOben`, kein `benutzerId`, kein `id`, kein `geaendertAm`, kein `anmeldename`); `GET /api/wer` hat die Schlüssel von heute **plus** `vorlieben` (B9 aus I0163 ist damit **anders zu lesen**, siehe unten) | L1, L2 | fehlt (nur `thema`) |
| TG5 | **Antwortköpfe** | PATCH-Antwort: `Cache-Control: no-store`, kein `Set-Cookie`, kein `Location`, `application/json`, ≤ 1 KiB; kein Ereignis an andere Sitzungen (kein Strom, A00107; der zweite Tab folgt erst beim nächsten Start — akzeptierte Schwäche 1) | L2 | grün (Regression L2, L6) |
| TG6 | **Kein neues Cookie, kein neuer Gerätespeicher** | nach Anmeldung, Umlegen und Abmelden enthält `localStorage` **nur** `kanbanE.anzeige` mit `{"thema":…}` (`Object.keys` = `["thema"]`, **kein** `tastenkuerzel`; ADR-0096 Schwäche 1: „kein Gerätespiegel“), `sessionStorage` und Cookies kein neuer Eintrag; kein zusätzlicher Netzaufruf beim Umlegen außer **einem** `PATCH` (Diff der Speicher und der Netzaufrufe) | M, B | grün (Regression; I12, K4) |

## T-H — Der Schalter ist keine Schutzfunktion — Muss (TH1, TH2), Sollte (TH3–TH4)

| # | Variante | erwartet | Linie | heute |
|---|---|---|---|---|
| TH1 | **Kein Recht am Wert** | `tastenkuerzel` wird **nur** im Vorliebenbaustein gelesen und geschrieben (`Vorliebenfeld`, `VorliebenSetzen`, `VorliebenRepository`, `Vorliebenantwort`, Migration) und in den Oberflächendateien (`vorlieben.js`, `tasten.js`, `anzeige.js`, `kuerzelhilfe.js`): Quelltextsuche über `Source/` — kein Treffer in `Anmeldepflicht`, `Herkunftspruefung`, Rechteprüfung, Endpunkten anderer Wege, Ereignisstrom, Protokollfilter; kein serverseitiger Weg verzweigt auf den Wert | L1 (Quelltext) | n. a. |
| TH2 | **Gleiche Wirkung bei „aus“** | dieselben Aufrufe (Aufgabe anlegen/ändern/löschen, Anmerkung, Key anlegen) mit `tastenkuerzel=false` und `true` liefern **gleiche** Status, gleiche Rechte, gleiche Prüfungen; ein Benutzer mit „aus“ erreicht **nichts mehr und nichts weniger**; „aus“ umgeht keine Bestätigung (keine Aktion verlangt heute ein Kürzel **statt** einer Knopf-Bedienung mit denselben Prüfungen: jede Taste ruft denselben Weg wie der Knopf, ohne eigenen Server-Pfad) | L2 (Probe je Weg), L1 (Quelltext: Register ruft Handler der Knöpfe) | n. a. |
| TH3 | **Kein Schutz durch „aus“ unterstellt** | kein Text, kein Test, keine Karte nennt „aus“ als Maßnahme gegen versehentliches Auslösen **fremder** Aktionen (die Zugriffsprüfung bleibt serverseitig, `Wirkung`/Rechte je Weg); der Wert steht nicht in Protokoll, Ereignis oder Fehlerrumpf (Sollte) | L1 | n. a. |
| TH4 | **Fehlendes oder unlesbares Feld in der Serverantwort** (kompromittierter Proxy, falsche Version, `GET` ohne `vorlieben`) | `vorlieben.js` übernimmt `tastenkuerzel` **nur** als `true`/`false` (`typeof === "boolean"`); `"false"`, `0`, `null`, fehlend → Stand bleibt **unverändert** bzw. Vorgabe „an“ beim ersten Lesen (fail-open für Bedienbarkeit: die Kürzel bleiben benutzbar, solange keine gültige „aus“-Antwort vorliegt); kein Fremdtext im DOM, keine Meldung mit Servertext (I13, I17 gelten) | M | fehlt (Sollte) |

## Mutanten T (jeder muss mindestens eine Zeile rot machen)

| # | Mutant | rot an |
|---|---|---|
| MT1 | Text oder Zahl als Wahrheitswert gelesen (`bool.TryParse`, `!= 0`, „nicht leer“) | TA1, TA2 |
| MT2 | `null` oder Typfehler stillschweigend auf die Vorgabe `true` | TA3, TA4 |
| MT3 | Doppeltes Feld mit `ToDictionary`/`Add` (500) oder „letzter gewinnt“ ohne 400 | TC1–TC4 |
| MT4 | Gültiges Feld wird geschrieben, bevor das andere geprüft ist (zwei Anweisungen, erst `thema`) | TB1, TB2, TA7 |
| MT5 | `UPDATE` setzt immer beide Spalten (nicht genanntes Feld mit Vorgabe oder mit gelesenem Wert) | TB3, TE1, TE3 |
| MT6 | Upsert ohne `UPDLOCK, HOLDLOCK` oder getrennt `SELECT` + `INSERT` ohne Sperre | TE1, TE2 |
| MT7 | Feldname aus dem Körper in die SQL-Zeichenkette | TF4, TF5, TB5 |
| MT8 | `WHERE BenutzerId` entfernt | TD6, TF4 (alle Personen auf „aus“) |
| MT9 | `PATCH` bekommt `.AuchMitKey()` | TD1, TD2 |
| MT10 | `felder=` im Protokoll aus dem Körper aufgezählt | TG2, TB5 (Marke) |
| MT11 | Migration ohne Vorgabe/`NOT NULL` (Bestandszeile `NULL`/`false`, alter Code scheitert) | TF1, TF2, TF3 |
| MT12 | Antwort mit `"true"` (Text) statt Wahrheitswert | TA8, TG4 |
| MT13 | Schalter schreibt `tastenkuerzel` in `kanbanE.anzeige` (Gerätespiegel) | TG6 |
| MT14 | `tastenkuerzel` bestimmt einen Serverweg (Recht, Prüfung, Antwort) | TH1, TH2 |

## Änderungen an bestehenden Zeilen (nach dem Bau von I0254 anders zu lesen)

| Zeile oben | Neue Lesart |
|---|---|
| B9 („genau der Schlüssel `thema`“) | `vorlieben` hat **genau** `thema` und `tastenkuerzel` (TG4); `signaleOben` bleibt aus (B10) |
| B10, M5 | `signaleOben` bleibt 400/ohne Spalte; neu: auch `tastenkuerzel` als **bekanntes** Feld ändert nichts an der Abweisung unbekannter Felder |
| E2 (`{}`), E4 (unbekannt, Groß/Klein), E7 (Typ), E8 (doppelt), E9 (Kontrolle je Wert), E10 (Idempotenz) | gelten je Feld; TB6, TB5, TA1–TA5, TC1–TC4, TA6, TE5 sind ihre Übertragung |
| E6 (`null` → 400) | gilt auch für `tastenkuerzel` (TA3); die Entscheidung D2 gilt für beide Felder |
| E5 (Wertemenge `thema`) | unverändert; ein ungültiges Themawort schreibt **auch ein gültiges `tastenkuerzel` daneben nicht** (TB1) |
| G1, G2 (Rennen) | von „zwei Schreiber, ein Feld“ zu „zwei Schreiber, **zwei Felder**“ (TE1, TE3) — das ist der eigentlich neue Fall |
| I12 (Spiegel nur Thema), K4 | gilt unverändert: `tastenkuerzel` kommt **nicht** in den Gerätespiegel (TG6) |
| L1 (`felder=thema`), L5 | `felder=` je Anfrage mit den gesetzten Namen aus der festen Liste (TG1); weiter **eine** Zeile je Aufruf |
| F11 (Antwort ≤ 1 KiB), H4, H6 | gelten mit dem zweiten Feld; Vorgabe `true` bei fehlender Zeile (KT1) |
| M1–M4, M8, M9 | unverändert; zusätzlich MT1–MT14 |

## Entscheidungen offen (Empfehlung gilt, bis der PO anders entscheidet)

- **DT1 `null` für `tastenkuerzel`**: 400 `anfrage.ungueltig`, **kein** Zurücksetzen auf „an“. „Zurücksetzen“ heißt `true` senden (wie D2 für das Thema). Begründung: ein `null` aus einem Typfehler des Aufrufers darf keine Wahl ändern; ADR-0096 nennt `null` ausdrücklich unter 400.
- **DT2 doppelte Felder** (`thema` oder `tastenkuerzel` zweimal, auch mit gleichem Wert): 400 (D3 aus I0163), weil Parser unterschiedlich lesen; „letzter gewinnt“ ist **nicht** vorgesehen (ADR-0096 nennt 400). Der Test steht in der Karte.
- **DT3 Reihenfolge der Fehler**: Form/Typ/Feldliste (`anfrage.ungueltig`) **vor** Themawort (`vorlieben.ungueltig`), unabhängig von der Feldreihenfolge; beide Abweisungen schreiben nichts (TD8). Empfehlung: so lassen; der Code bleibt deterministisch und die Antwort verrät nicht, ob der Rest gültig gewesen wäre.
- **DT4 Typ im Körper des Interactors**: `Vorliebenfeld(string Name, string? Text)` kann einen Wahrheitswert nicht tragen (`Text` ist `null` für „kein Text“, `Vorliebenendpunkt.cs:65–71`; ein `true` und ein `null` wären nicht unterscheidbar). **Hinweis an den entwickler**: die Eingabe trägt die **Art** des Werts mit (Text, Wahrheitswert, anderes), sonst fällt TA1–TA4 auf „kein Text = ungültig“ zusammen und der Wahrheitswert wird mit `null` verwechselt. Kein Befund, Entwurfsnotiz.
- **DT5 Mischsatz bei gleichzeitigen Mehrfeldanfragen** (TB7, TE4): Sollte, kein Muss — Schaden nur ein ungewohnter, aber gültiger Satz.

## Nicht abgedeckt (I0254)

- **Neue Zugriffsgrenzen, Rechte-Matrix, Zwei-Mandanten-Probe über I0163 hinaus**: es gibt keinen neuen Weg und kein neues Recht; B11 (Sitzung des Benutzers auf sich selbst) und TD6 decken die Person ab. kanbanE kennt je Board keine Mandantentrennung der Vorlieben (je Benutzer, nicht je Board).
- **Barrierefreiheit des Schalters** (Fokus, Ansage, `aria-keyshortcuts`, Kontrast, „Nicht gespeichert“): Funktion und Oberfläche der Karte, keine Sicherheitsgrenze; Sollte-Proben stehen in ADR-0096 und R00142. Die Zeilen I17 und TH4 decken nur den Fremdtext im DOM.
- **Abtasttest „kein Zeichenkürzel bei ‚aus‘ löst etwas aus“** (Register, Allquantor): Karte-Abnahme nach ADR-0096; ein Zeichenkürzel, das bei „aus“ doch wirkt, ist eine **Fehlfunktion** (WCAG 2.1.4), ohne Angriffsweg — bei ungewollter Sprachsteuerung Nutzerschaden nur, wenn ein Kürzel **schreibt** (löscht/verschiebt); das trägt der Abtasttest, nicht diese Matrix. Hinweis an den security-reviewer im Code-Review: Auslöser mit **schreibender** Wirkung zuerst ansehen.
- **Ratenbegrenzung des `PATCH`**: wie in I0163 keine eigene Anforderung; 16 KiB je Körper, eine Zeile je Benutzer (TE5), Protokoll eine Zeile je Aufruf.
- **Zweiter Tab folgt dem Schalter erst beim nächsten Start** (ADR-0096 Schwäche 1): kein Gerätespiegel, kein Strom; kein Sicherheitsbefund.
- **L3 Proxy**: keiner im Projekt (siehe oben).

## Abnahme (I0254)

Der entwickler baut Test zuerst: jede **Muss**-Zeile aus KT, TA–TH wird ein Testfall (Tabellenfälle als ein Fall) auf der genannten Linie, jede war einmal rot (Stand `d8825d3d` oder Mutant aus MT); das Kontrollpaar KT1–KT6 läuft zuerst und bleibt grün; Zeilen „heute grün“ bleiben als Regression. Die Rennprobe TE1 mit mindestens 50 Wiederholungen und frischem Benutzer je Lauf ist nicht verhandelbar (ein Lauf kann grün sein, wenn der zweite Schreiber zufällig später kommt). Der security-reviewer prüft die Abdeckung im Code-Review an den Zeilen TA, TB, TC, TD1, TD4, TD7, TE, TF, TG (nicht den Rest der Anforderung).
