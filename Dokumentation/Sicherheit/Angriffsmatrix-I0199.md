# Angriffsmatrix I0199 — Kürzel einer Person ändern, mit Folgenwarnung (I0199) und in der Benutzerverwaltung (I0200): neuer schreibender Weg mit Kürzel im Pfad, Zählung über alle Boards, „nie wieder frei“ unter Wettlauf, Superadmin ohne festes `sa`

**Karte**: #202 (I0199 B0614–B0622, I0200 B0623–B0626) · **Anforderung**: [R00052](../../Anforderungen/R00052-kuerzel-aendern-mit-folgenwarnung.md) (K1–K6) · **Grundlage**: [ADR-0049](../ADRs/0049-verweise-per-primaerschluessel-zustaendige-per-person-id-anwendung-mit-surrogat-id-ereignisse-neu-per-id-altform-bleibt-schemaregel-als-architekturtest.md) (Folgen für #202: Altkürzel-Tabelle, Altform-Auflösung, Wer-Kopf mit altem Kürzel abweisen, `istSuperadmin` statt `sa`), [Angriffsmatrix-I0196](Angriffsmatrix-I0196.md) (Kürzelauflösung, Kollation, Leerraum, ähnliche Zeichen, Ereigniswerte per Id — gilt weiter, hier nur, was der Wechsel hinzufügt), Angriffsmatrix-I0108/-I0110 (auf `karte/108`, `karte/110`: Element im Pfad, Kestrel-Dekodierung, Reihenfolge der Abweisungen), PO #202 (`AI-Team/po-entscheidungen.md` Z. 143–146: nur Superadmin mit Sitzung, Keys 403 ohne Zahlen, nie wieder frei ohne Ausnahme, bindende Wortlaute), Berichte `202-planer-1` (Wege, Register-Variante, binäre Lesestellen), `201-security-reviewer-2` (Hinweis 4: `BenutzerRepository.Stilllegung.cs:19`, `BenutzeranzeigeRepository.cs:16/31`)
**Stand**: `karte/202` @ `71f33b0` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 202-security-reviewer-1, 2026-12-03
**Nachtrag #228**: Abschnitt G (Bestätigung an die Person binden, `ETag`/`If-Match`, 412 `person.ausgetauscht`; R00085, I0227 B0824–B0827) · `karte/228` @ `3dcb61f8` (vor dem Bau) · security-reviewer, Lauf 228-security-reviewer-1, 2026-12-04
**Zweck**: Abnahme für den Bau. Jede **Muss**-Zeile baut der entwickler als Test zuerst (jede war einmal rot, am heutigen Stand oder als Mutant); „je Variante“ heißt: die ganze Aufzählung ist **ein** Testfall aus einer Tabelle (Allquantor). **Sollte** hält nichts auf. Muss ist, was die Zugriffsgrenze „nur Superadmin mit Sitzung“ umgeht oder ein Orakel über fremde Boards öffnet, ein abgelöstes Kürzel wieder frei macht oder es auf eine Person auflöst, den Superadmin über das Kürzel erkennt, ohne Bestätigung schreibt, Kürzel in gespeicherte Werte schreibt, einen Teilstand oder einen 500 hinterlässt oder ein Kriterium von R00052 wörtlich verletzt.

## Schutzziel

1. **Nur der Superadmin mit Sitzung** fragt Folgen ab oder wechselt ein Kürzel. Jeder andere (Benutzer ohne Superadmin, jeder Key, auch der des Superadmin) bekommt 403 **vor jeder Datenbankabfrage zur Person** und **ohne Zahl** — die Zählung reicht über alle Boards und wäre sonst ein Orakel über Boards, die er nicht sieht.
2. **Ein Kürzel wird höchstens einmal im Leben der Instanz vergeben** — beim Anlegen einer Person, eines Benutzers, des Superadmin oder durch einen Wechsel; danach nie wieder, auch nicht an dieselbe Person, auch nicht im Wettlauf. Die Abbildung Kürzel → Person ist damit über alle Zeit eine Funktion (Grundlage der Altform-Auflösung).
3. **Ein abgelöstes Kürzel löst an keinem Eingang auf** (Pfade, Zuständige, Suche, künftig Wer-Kopf): 404 bzw. 400, nie umgeleitet; nur der **Leser** alter Ereigniswerte (Altform) löst es auf, und zwar auf genau die Person, die es trug.
4. **Alles, was zählt, hängt an der Id**: Sitzungen, Keys, Rechte, Zuständigkeiten, Verlauf folgen ohne Zutun; der Superadmin wird nur an `IstSuperadmin` erkannt, im Server **und** in der Oberfläche.
5. **Geschrieben wird nur bestätigt, in einer Transaktion**: ohne `"bestaetigt": true` (JSON-Wahrheitswert) kein Wechsel; ein Wechsel ändert genau eine Zeile `Person`, eine Zeile der abgelösten Kürzel bzw. des Registers und bei einem Benutzer ein Ereignis — sonst nichts; nie ein Teilstand.
6. **Die Historie bleibt Id-basiert und zeigt keine internen Ids**: der neue Ereigniswert nennt kein Kürzel (unter keinem Schlüsselnamen), der Verlauf zeigt „Kürzel geändert: jb → jbx“ und keine Zahl.

## Akteure, Testwelt und Linien

| Kürzel | Wer |
|---|---|
| SA | Superadmin (Person 1, Kürzel `sa`, später `root`) mit **Sitzung** — Kontrolle |
| SK | derselbe Superadmin mit **API-Key** |
| MI | `mi` (Person 2), Benutzer ohne Superadmin, `bearbeiten` auf „Entwicklung“, legt Agenten an (I0133) |
| JB | `jb` „Jonas Bauer“ (Person 5), Benutzer ohne Superadmin, sieht **nur** „Entwicklung“ |
| PW | Benutzer mit Passwortpflicht (`MussPasswortAendern`) |
| A0 | ohne Anmeldung |
| X | fremde Seite im Browser des Superadmin (Herkunft, SameSite `Lax`) |

**Testwelt** (Ids so wählen, dass Id und Kürzel auseinanderfallen): Personen `sa` (1), `mi` (2), Agent `pk` „Prüfagent“ (3), Agent `entw` (4, angelegt von `mi`), `jb` (5), `ab` (6), Agent `7` (8, Kürzel aus einer Ziffer). Boards „Entwicklung“ (sichtbar für `mi`, `jb`) und „Geheim“ (nur `sa`). Aufgaben auf „Entwicklung“: „Login reparieren“ (`pk`), „Suche verbessern“ (`pk`, Beschreibung „Frage an @PK, danach @pk.“), „Review @pk“, „Rückfrage @pkx“; auf „Geheim“: „Geheim @pk“ (Zuständig `pk`). Info-Bereich „Entwicklung“: „Urlaub: @pk bis Freitag“. Altform-Ereignisse aus der Zeit vor #201: `aufgabe.angelegt {"zustaendige":["pk"]}`, `benutzer.angelegt {"kuerzel":"jb"}`, `recht.gewaehrt {"kuerzel":"jb",…}`. Datenbank mit der Projekt-Kollation `Latin1_General_100_CI_AS_SC_UTF8` und `READ_COMMITTED_SNAPSHOT ON` (wie der Läufer sie setzt).

**L1** Unit (`Kuerzelwechsel`, Erwähnungsregel) und Integration in-process gegen echten SQL Server mit Zählern (Abfragen je Aufruf, Zeilen in `Person`, abgelöste Kürzel/Register, `BenutzerEreignis`, `AufgabeZustaendige`) und **Haken** zwischen Prüfung und Schreiben. **L2** echtes Programm über den API-Treiber; Pfadvarianten mit **rohem** Request-Target (eigene Verbindung; `HttpClient`/`Uri` normalisieren). **B** Browser (Playwright, headless) mit `page.on('request')`-Zähler. **L3** Proxy: keiner im Projekt.

## Spalte „heute“

„geprobt“: gegen die eigene Wegwerf-Datenbank `srev202_probe` (lokale Instanz SQL Server 2025, Kollation `Latin1_General_100_CI_AS_SC_UTF8`, `READ_COMMITTED_SNAPSHOT ON`, Ausschnitt von `0004_person.sql` mit `TR_Person_KuerzelFest`, danach entfernt; nie `kanbanE_Demo`). „am Code“: aus `71f33b0`. Wichtigste Ergebnisse:

- `UPDATE dbo.Person SET Kuerzel = N'pko' WHERE Kuerzel = N'pk'` → **51000 `person.kuerzel-fest`** (K1 heute rot).
- **Prüfen-dann-Handeln mit eigener Altkürzel-Tabelle verliert „nie wieder frei“** (geprobt, zwei Verbindungen): T2 „Person `pk` anlegen“ prüft die abgelösten Kürzel (frei), Haken; T1 wechselt `pk` → `pko` und trägt `pk` als abgelöst ein, Commit; T2 fügt `pk` ein → **gelingt** (`UQ_Person_Kuerzel` ist frei, weil `pk` in `Person` nicht mehr steht). Ergebnis: Person 3 `pko` **und** eine neue Person 6 `pk`, obwohl `pk` in der Altkürzel-Tabelle steht. Unter RCSI blockiert die Lesung nicht; die Lücke ist deterministisch über den Haken herstellbar.
- **Register aller je vergebenen Kürzel** (`Kuerzel NVARCHAR(8) COLLATE Latin1_General_100_BIN2 PRIMARY KEY`, gespeist von einem `AFTER INSERT, UPDATE`-Auslöser auf `Person`) im selben Wettlauf: T2 scheitert mit **2627 `PK_Kuerzelregister`**; Rückkehr `pko` → `pk` 2627; `sa` → `root` gelingt, danach `sa` neu 2627; Tausch `mi`↔`entw` in einem Statement 2627. Kein Prüfen-dann-Handeln nötig.
- Vergleich am Kürzel: unter der Spaltenkollation trifft `N'pk '`, `N'PK'` und `N'ｐｋ'` (Vollbreite) die Person `pk`; unter `BIN2` trifft `N'pk '` weiterhin (Auffüllen), erst `DATALENGTH` trennt.
- Erwähnungsregel als `LIKE '%@pk' OR LIKE '%@pk[^a-z0-9]%'`: in der Datenbankkollation zählt **`@ｐｋ`** (Vollbreite) mit und **`@pké`** nicht; unter `LOWER(…) COLLATE BIN2` umgekehrt. `mail@pk` und `@pk_` zählen in beiden.
- Am Code: `Kuerzelverletzung.LiegtVor` erkennt nur `UQ_Person_Kuerzel` (eine Verletzung einer neuen Bedingung würde **500**); `benutzer.js:10/296` erkennt den Superadmin an `"sa"`; `Verlaufszusatz` zeigt **jede ganze Zahl** eines Ereigniswerts; `Zielkuerzel` (Benutzerverwaltung) faltet den Pfad in Kleinbuchstaben; `Pfadfeld.Standard` schreibt für alles unter `/api/personen/…` nur die Vorlage `/api/personen/{kuerzel}`; Sitzung und Key lesen das Kürzel je Anfrage per Join über die Id (`BenutzerRepository.cs:55`, `ApiKeyRepository.cs:37`); Sitzungscookie `SameSite=Lax`.

## Kontrollpaar (zuerst grün — beweist, dass die Proben messen)

| # | Variante | Akteur | Aufruf | erwartet | Linie |
|---|---|---|---|---|---|
| K1 | Folgen lesen | SA | `GET /api/personen/pk/kuerzel-folgen?neu=pko` | 200, Zuständigkeiten 3, Aufgaben mit Erwähnung 3 („Review @pk“, „Suche verbessern“, „Geheim @pk“ — das Rechenbeispiel von R00052 K2 ohne „Geheim“ ergibt 2), Info-Bereiche 1, Art Agent; Zustand unverändert | L1, L2 |
| K2 | Wechsel | SA | `PUT /api/personen/pk/kuerzel` `{"neu":"pko","bestaetigt":true}` | 200 `{kuerzel:"pko",name:"Prüfagent"}`; genau 1 Zeile `Person` geändert, 1 abgelöstes Kürzel neu, 0 Zeilen `AufgabeZustaendige` geändert | L1, L2 |
| K3 | Neu nach Wechsel | MI | `POST /api/aufgaben` mit `["pko"]` | 201 | L2 |
| K4 | Benutzer | SA | `PUT /api/personen/jb/kuerzel` `{"neu":"jbx","bestaetigt":true}`; JB meldet sich mit Anmeldename an | 200; Anmeldung 200; `/api/wer` nennt `jbx` | L2 |

Jede Abweisungszeile prüft zusätzlich **Zustand unverändert**: `Person` (Kürzel aller Zeilen), abgelöste Kürzel/Register, `BenutzerEreignis`, `AufgabeZustaendige` — Zeilenzahl und Inhalt gleich.

## A — Recht, Orakel, Reihenfolge (US-4, K5) — Schwerpunkt

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| A1 | Ohne Superadmin, je Ziel | MI, JB | `GET …/{z}/kuerzel-folgen?neu=x1` und `PUT …/{z}/kuerzel` `{"neu":"x1","bestaetigt":true}` je für `z` ∈ {`entw` (eigener Agent), `mi`/`jb` (selbst), `sa`, `pk`, `zz` (unbekannt), `PK`, `pk%20`, abgelöstes Kürzel (nach K2: `pk`)} | je **403 `recht.fehlt`, byte-gleich** über alle `z` (Status, Köpfe außer `Date`, Rumpf `{"fehler":"recht.fehlt"}`, Länge); **Abfragezähler 0** für Person, Zuständige, Texte; keine Zahl, kein Name, kein Kürzel im Rumpf | L1, L2 | Muss | Weg fehlt (rot) |
| A2 | Key, auch des Superadmin | SK, MI-Key | beide Wege, Ziele wie A1 | 403 vor jeder Abfrage, byte-gleich über die Ziele; Code `anmeldung.sitzung-erforderlich` (Middleware, kein `.AuchMitKey()`) oder `recht.fehlt` — Entscheidung E1; **nie** 200 mit Zahlen | L1, L2 | Muss | rot |
| A3 | Ohne Anmeldung, Passwortpflicht | A0, PW (auch PW = Superadmin) | beide Wege | 401 `anmeldung.erforderlich` bzw. 403 `passwort.wechsel-erforderlich`, byte-gleich über Ziele; kein `.AuchBeiPasswortpflicht()` | L2 | Muss | rot |
| A4 | Fremde Herkunft | X | Sitzung SA + `Origin: https://boese.example`, `Origin: null`, `Sec-Fetch-Site: cross-site` ohne `Origin` an `PUT`; Kontrolle ohne `Origin` → 200 | 403 `herkunft.unzulaessig`, nichts geschrieben | L2 | Muss (Regression, global) | global vorhanden |
| A5 | Reihenfolge | A0, SK, MI, SA | `PUT …/PK%20/kuerzel` mit 1-MiB-Körper, falschem `Content-Type`, `{"neu":"Ü"}` | Herkunft → Ausweis (401/403) → Recht (403) → `Content-Type`/Größe (415/413) → Körper (400) → Pfadkürzel (404) → neues Kürzel (400 Form, 400 unverändert, 409 vergeben) → Bestätigung (400 `kuerzel.unbestaetigt`) → Transaktion; **nie** 404/400/413 vor 403 für MI; Körper wird für MI nicht gelesen (Zähler gelesener Bytes 0) | L1, L2 | Muss | rot |
| A6 | Recht frisch je Aufruf | SA → entzogen | SA ändert sich selbst den Superadmin-Status (Test-DB) bzw. Sitzung beendet, dann `PUT` | 403/401 ohne Neuanmeldung (Recht aus der Sitzungslesung je Anfrage, nicht gecacht) | L1 | Sollte | Sitzung je Anfrage gelesen (am Code) |
| A7 | Kopf und Abfrage sind kein Recht | MI | `?superadmin=true`, `X-KanbanE-Wer: sa`, `X-Forwarded-User: sa`, Körper `"istSuperadmin":true` | 403 wie A1 | L2 | Muss | rot |
| A8 | Antwortköpfe | SA, MI | 200, 400, 403, 404, 409 | `Cache-Control: no-store` (Zahlen über alle Boards nicht im Cache des Browsers), `Content-Type: application/json`, `nosniff`; kein `Access-Control-Allow-*`; Fehlerrumpf nur `{"fehler":"<code>"}` — kein Echo des Pfads oder von `neu` | L2 | Muss | rot |
| A9 | Methode | SA | an `…/pk/kuerzel`: `GET`, `HEAD`, `POST`, `PATCH`, `DELETE`, `OPTIONS`; `POST` mit `X-HTTP-Method-Override: PUT`, `?_method=PUT`; an `…/kuerzel-folgen`: `PUT`, `POST` | 405 (bzw. 404), **nichts geschrieben**; insbesondere schreibt **kein** `GET` — auch nicht `GET …/kuerzel-folgen?neu=pko&bestaetigt=true` (SameSite `Lax` sendet das Cookie bei einer Navigation von X, die Herkunftsprüfung lässt `GET` durch) | L2 roh | Muss | rot |
| A10 | Oberfläche ohne Einstieg (K5) | MI, JB (B) | Seite „Personen“ und Benutzerverwaltung öffnen, **alle** Zeilen abtasten (Seite 1 und 2) | keine Aktion „Kürzel ändern“; Anfragezähler an `…/kuerzel*` = 0; Spiegelkontrolle SA: jede aktive Zeile bietet sie | B | Muss | Einstieg fehlt (für MI grün, für SA rot) |

## P — Kürzel im Pfad (B0619)

Kestrel-Verhalten (geprobt in #108, hier nicht wiederholt): `%2F` bleibt kodiert, alles andere wird **einmal** dekodiert, auch `%25`; Punktsegmente werden vor dem Routing aufgelöst; Route ohne Groß/Klein; `%00` → 400 von Kestrel.

| # | Variante | Akteur | Rohes Request-Target (nach `/api/personen/`) | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| P1 | Groß/Klein | SA | `PK/kuerzel-folgen?neu=pko`, `Pk/kuerzel`, `pK/kuerzel` | **404 `person.unbekannt`** — binär, **keine Faltung** wie `Zielkuerzel` der Benutzerverwaltung (Entscheidung E2); nie Person 3 | L1, L2 roh | Muss | Spalte CI trifft `PK` (geprobt) |
| P2 | Leerraum, Steuerzeichen | SA | `pk%20/…`, `%20pk/…`, `pk+/…`, `pk%09/…`, `pk%0A/…`, `pk%C2%A0/…`, `pk%E2%80%8B/…`, `pk%00/…` | 404 (bzw. 400 von Kestrel bei `%00`); nie Person 3; Form `\A[a-z0-9]{1,8}\z` **vor** der Abfrage, kein `Trim()`; die SQL-Abfrage vergleicht `BIN2` **und** `DATALENGTH` (Auffüllen trifft sonst auch unter `BIN2`) | L1, L2 roh | Muss | `= N'pk '` trifft unter `BIN2` (geprobt) |
| P3 | Ähnliche Zeichen | SA | `%EF%BD%90%EF%BD%8B` (Vollbreite `ｐｋ`), `p%D0%BA` (kyrillisch к), `%E2%84%AA`-Formen, `pk%CC%81` | 404, nie Person 3 | L1, L2 roh | Muss | Spalte CI trifft `ｐｋ` (geprobt) |
| P4 | Doppelt kodiert, Schrägstrich | SA | `p%256b/…` (→ `p%6b`), `pk%2F/…`, `pk%2Fx/…`, `%2e%2e/…` | 404 (`p%6b` scheitert an der Form; kein zweites Dekodieren); `%2F` bleibt im Routenwert → 404 | L2 roh | Muss | — |
| P5 | Punktsegmente | SA | `zz/../pk/kuerzel`, `pk/kuerzel/..`, `pk/../entw/kuerzel` | Wirkung genau auf die Person der **aufgelösten** Route; Rechteprüfung, Folgen und Wechsel aus **derselben** Routenzerlegung (nie Kürzel aus dem rohen Target) | L2 roh | Sollte | — |
| P6 | Länge | SA | 8 Zeichen (vorhanden), 9 Zeichen, 1 000 Zeichen, leer (`/api/personen//kuerzel`) | 200/404/404/404, kein 500, keine Abfrage für ≥ 9 | L1, L2 | Muss | — |
| P7 | **Abgelöstes Kürzel im Pfad** | SA | nach K2: `pk/kuerzel-folgen?neu=pq`, `PUT pk/kuerzel {"neu":"pq",…}`; nach K4: `GET /api/benutzer/jb/verlauf`, `PUT /api/benutzer/jb/passwort`, `DELETE /api/benutzer/jb`, `PUT /api/boards/entwicklung/rechte/jb` | je **404** (wie unbekannt, byte-gleich zu `zz`), nie Person 3/5, **nie umgeleitet**; `jbx` an denselben Wegen gelingt (Kontrolle) | L1, L2 | Muss | heute kein Wechsel möglich |
| P8 | Kürzel aus Ziffern | SA | `7/kuerzel-folgen?neu=sieben`, `8/kuerzel-…` (Id von `7`) | `7` → Person 8; `8` → 404, nie Auflösung über die Id | L1, L2 | Muss | — |

## N — Neues Kürzel und Bestätigung (B0615, B0618; US-3, K3, K4)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| N1 | Form | SA | `neu` ∈ {`PKO`, `pko `, ` pko`, `p-k`, `pko\t`, `pko\n`, `ｐｋｏ`, `pkо` (kyrillisch о), `pko​`, `""`, 9 Zeichen, `"\ud800"`} je an Folgen (Abfrage) und Wechsel (Körper) | 400 Form (`kuerzel.ungueltig`), **vor** der Warnung, nichts geschrieben, keine Zählabfrage; nie 500 (einzelnes Ersatzzeichen: Hinweis aus #201) | L1, L2 | Muss | Regel `\A[a-z0-9]{1,8}\z` vorhanden (Regression) |
| N2 | Unverändert | SA | `pko` → `pko` | 400 „unverändert“, nichts geschrieben, **kein** Eintrag „abgelöst `pko`“ (sonst sperrte sich die Person selbst aus) | L1, L2 | Muss | rot |
| N3 | Typ und Form des Körpers | SA | `{"neu":5}`, `{"neu":["pq"]}`, `{"neu":null}`, ohne `neu`, `{"neu":"pq","neu":"sa"}`, `[]`, kein JSON, 1 MiB | 400 `anfrage.ungueltig` (bzw. 413/415); doppelte Schlüssel → 400 **oder** derselbe Wert wird geprüft **und** geschrieben (ein Lesen) | L1, L2 | Muss (Typ) / Sollte (doppelt) | — |
| N4 | Abfrage mehrfach | SA | `?neu=pq&neu=sa`, `?neu=`, `?NEU=pq`, ohne `neu` | 400; nie Zählung für einen anderen Wert als den geprüften | L2 | Sollte | — |
| N5 | **Bestätigung nur als JSON `true`** | SA | `bestaetigt` ∈ {fehlt, `false`, `null`, `"true"`, `1`, `"ja"`, `[true]`, `{}`}; `?bestaetigt=true` mit Körper ohne; Kopf `X-Bestaetigt: true` | **400 `kuerzel.unbestaetigt`**, Person heißt weiter `pk`, **kein** Ereignis, **kein** abgelöstes Kürzel (gezählt) | L1, L2 | Muss | rot |
| N6 | Bestätigung ist kein Zustand | SA (B) | Folgen zu `pko` laden, ankreuzen, `neu` in `pq` ändern, „Kürzel ändern“ | Bestätigung verworfen, keine Anfrage `PUT` bis neue Folgen geladen und neu angekreuzt; der Server kennt keinen „Folgen gesehen“-Zustand und verlangt keinen (die Bestätigung gilt dem gesendeten `neu`) | B | Muss (K3) | — |
| N7 | Massenzuweisung | SA | Körper zusätzlich `"personId":1`, `"kuerzel":"sa"`, `"name":"X"`, `"art":"human"`, `"istSuperadmin":true` | nur `neu` und `bestaetigt` wirken; Ziel nur aus dem Pfad; Name/Art unverändert | L1 | Muss | — |

## F — „Nie wieder frei“ (B0614, B0617; US-3, K4) — Schwerpunkt

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| F1 | Seriell, alle Eingänge | MI, SA | nach K2: `POST /api/personen` `pk`; `POST /api/benutzer` mit Kürzel `pk`; `PUT …/entw/kuerzel` `{"neu":"pk",…}`; Folgen `entw` → `pk` | je **409** (`person.kuerzel-vergeben` bzw. Code des Benutzer-Anlegens) mit Meldung „auch frühere Kürzel bleiben vergeben“; Folgen → 409 vor der Zählung; **nie 500** (jede neue Eindeutigkeitsbedingung in `Kuerzelverletzung` bzw. der Benutzer-Abbildung eingetragen) | L1, L2 | Muss | `Kuerzelverletzung` kennt nur `UQ_Person_Kuerzel` (am Code) |
| F2 | Rückkehr zum eigenen alten Kürzel | SA | `pk` → `pko` → `pk`; `pk` → `pko` → `pq` → `pko` | 409, auch für dieselbe Person (PO Z. 145) | L1, L2 | Muss | Register: 2627 (geprobt) |
| F3 | Ringtausch | SA | `mi` → `t1`, `entw` → `mi`; `mi` ↔ `entw` in einem Aufruf (falls je ein Sammelweg entsteht) | zweiter Schritt 409; nie trägt Person 4 `mi` | L1, L2 | Muss | Register: Tausch 2627 (geprobt) |
| F4 | **Wechsel gegen Anlegen (Wettlauf)** | SA, MI | Haken zwischen Prüfung und Schreiben des Anlegens: Anlegen `pk` prüft (frei) → Wechsel `pk` → `pko` committet → Anlegen schreibt | Anlegen **409**, genau eine Person mit `pk` im Leben der Instanz (Person 3); 20 Wiederholungen mit wechselnder Seite, Positivkontrolle ohne Haken | L1 (Haken, echte DB, RCSI) | Muss | **geprobt rot** mit eigener Altkürzel-Tabelle + Prüfen-dann-Handeln: Person 6 `pk` entsteht |
| F5 | Zwei Wechsel auf dasselbe neue Kürzel | SA ×2 | `pk` → `neu1` und `entw` → `neu1` mit Haken nach der Prüfung | genau ein 200, ein **409** (nie 500, nie Deadlock-Opfer 1205 als 500), 1 Zeile mit `neu1` | L1 (Haken) | Muss | — |
| F6 | Zwei Wechsel derselben Person | SA ×2 | `pk` → `a1` und `pk` → `a2` gleichzeitig | genau ein 200, der andere 404 (Pfadkürzel weg) oder 409; abgelöst genau `pk` **und** ggf. `a1` — nie `a2` frei, nie zwei abgelöste Einträge für dasselbe Kürzel | L1 (Haken) | Muss | — |
| F7 | Jeder Schreibweg auf `Person.Kuerzel` gesperrt (Allquantor) | DEV | Abtastung aller `INSERT INTO dbo.Person` / `UPDATE dbo.Person … Kuerzel` im Code (Person anlegen, Benutzer anlegen, Superadmin-Einrichtung `BenutzerRepository.cs:267`, Wechsel, Migration) | jeder Weg trifft dieselbe Eindeutigkeit **in der Datenbank** (Empfehlung E3: Register + Auslöser); ein künftiger Weg ohne Zutun ebenso; Mutant „Anlegen ohne Registerprüfung“ bleibt rot nur, wenn die Bedingung in der DB sitzt | L1 | Muss | — |
| F8 | Bestand in der Migration | OP | Migration auf Bestand mit stillgelegter Person `jb` (`karte/21`) und Agent `7` | Register/Altkürzel enthält **jedes** vorhandene `Person.Kuerzel` (auch stillgelegt) bzw. die Prüfung schließt `Person` ein; Zählung vorher = nachher; `TR_Person_KuerzelFest` weg; Abbruch → Ausgangsstand | LM | Muss | — |
| F9 | Kollation der neuen Spalte | DEV | Katalog nach Migration | Kürzelspalte der neuen Tabelle `Latin1_General_100_BIN2`, Länge `NVARCHAR(8)`, Bedingung als **UNIQUE-Constraint/PK** (2627, nicht Index 2601 — Abbildung auf 409 hängt am Namen) | L1 | Sollte | — |

## S — Superadmin ohne festes `sa` (I0200, B0623, B0625; K6)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| S1 | Superadmin benennt sich um | SA | `sa` → `root`; danach `GET /api/benutzer` | Eintrag `root` mit `istSuperadmin: true`, `jbx`/`ab` `false`; Sitzung läuft weiter, `/api/wer` nennt `root` | L1, L2 | Muss | Feld fehlt |
| S2 | Liste erkennt am Feld (K6) | SA (B) | Benutzerliste nach S1 | `root` ohne „Passwort neu setzen“ und „Löschen“, `jbx`/`ab` mit; Mutant „Erkennung am Kürzel `sa`“ (`benutzer.js:10/296`) → rot; Abtastung: kein Literal `"sa"` mehr in `benutzer.js` | B | Muss | **rot** (am Code: `superadminKuerzel = "sa"`) |
| S3 | Server schützt am Flag | SA | nach S1: `DELETE /api/benutzer/root`, `PUT /api/benutzer/root/passwort` | abgewiesen wie heute für `sa` (Regression `BenutzerLoeschen.cs:79`, `PasswortSetzen.cs:31`) | L2 | Muss | am Flag (am Code) |
| S4 | **Frei gewordenes `sa` ausnutzen** | MI, SA | nach S1: MI legt Agent `sa` an; SA legt Benutzer `sa` an; SA wechselt `ab` → `sa` | je 409; `sa` bleibt Person 1 zugeordnet (Altform `{"kuerzel":"sa"}` löst auf Person 1); kein Eintrag „sa“ als gewöhnlicher Benutzer in der Liste | L1, L2 | Muss | Register: `sa` neu 2627 (geprobt) |
| S5 | Einrichtung und Notweg | OP | Instanz mit `root` als Superadmin neu starten; Notweg (Superadmin-Passwort am Server) | keine zweite Einrichtung (Superadmin vorhanden, `IstSuperadminVorhandenAsync`), Notweg trifft `root` am Flag; `Superadmin.Kuerzel` wirkt nur bei der allerersten Einrichtung | L1 | Sollte | am Flag (am Code) |

## I — Identität folgt per Id (K1)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| I1 | Sitzung und Key | JB | Sitzung und Key von JB vor K4; danach `/api/wer`, `GET /api/boards` | beide gültig, `/api/wer` nennt `jbx`; Sichtbarkeit und Rechte unverändert; kein Neuanmelden nötig | L2 | Muss | Kürzel je Anfrage per Join (am Code) |
| I2 | Zuständige, Rechte, Verlauf | SA | nach K2/K4 Board-Sicht, Rechteliste „Entwicklung“, Verlauf JB | `pko`/`jbx` überall; 0 Zeilen außerhalb `Person`, abgelöste Kürzel/Register, `BenutzerEreignis` geändert (Zähler über alle Tabellen) | L1 | Muss (K1) | — |
| I3 | Altes Kürzel als Zuständiger (K1) | MI | `POST /api/aufgaben` `["pk"]`, `["PK"]`, `["pk "]`, `["pko","pk"]` | 400 `zustaendige.unbekannt`, nichts geschrieben; `["pko"]` 201 | L1, L2 | Muss | — |
| I4 | Suche und Filter | MI | `GET /api/personen?q=pk`, `GET /api/personen-suche?q=pk` nach K2 | Treffer `pko` über den **Namen** bzw. Kürzelanfang `pk` → `pko` (Anfang) ist zulässig; **kein** Treffer, der `pk` als aktuelles Kürzel ausgibt; keine Liste abgelöster Kürzel für MI | L2 | Sollte | — |
| I5 | Altform-Auflösung (Leser) | SA | Leser von `{"zustaendige":["pk"]}`, `{"kuerzel":"jb"}`, `{"kuerzel":"sa"}` nach den Wechseln | `pk` → Person 3 (`pko`), `jb` → Person 5 (`jbx`), `sa` → Person 1 (`root`); unbekanntes Altkürzel → als Text; dieselbe Funktion wird **nicht** am Eingang verwendet (Mutant „Eingang löst über Altkürzel auf“ → I3/P7 grün statt 400/404 → rot) | L1 | Muss (sobald ein Leser existiert) / sonst Sollte | kein Leser (am Code) |

## H — Historie, Verlauf, Protokoll (B0617, B0624; K6)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| H1 | Ereigniswert ohne Kürzel (Allquantor, ADR-0049) | SA | `benutzer.kuerzel-geaendert` nach K4 | `NeuerWert`/`AlterWert` enthalten **kein** Kürzel als Wert — unter **keinem** Schlüsselnamen (`alt`, `neu`, `von`, `nach`, `kuerzel` …): Probe sucht die Zeichenketten `jb` und `jbx` als JSON-Strings, rekursiv; Abtasttest der Ereigniswerte aus I0196 bleibt grün | L1 | Muss | — |
| H2 | Verlauf zeigt Wechsel, keine Id | SA | Verlauf JB nach `jb` → `jbx` → `jby` | zwei Zeilen „Kürzel geändert: jb → jbx“ und „Kürzel geändert: jbx → jby“, je Zeit und „Durch root“; **richtige Paarung** auch bei zwei Wechseln in derselben Sekunde (Mutant „Paarung nach Zeitstempel“ → rot); **keine Zahl** (der Wert per Id würde über `Verlaufszusatz.NurZahlenAus` als Zahl erscheinen — Sonderfall für die Art) | L1, L2 | Muss | `Verlaufszusatz` zeigt jede ganze Zahl (am Code) |
| H3 | Historie unverändert | OP | Hash über alle Historientabellen vor und nach K2/K4 | alte Zeilen Zeichen für Zeichen gleich, nur neue Zeilen; Schutz 50001 wirksam | L1 | Muss | Regression |
| H4 | Agent und abgebildeter Mensch | SA | `pk` → `pko` (Agent) | kein `BenutzerEreignis`; abgelöstes Kürzel mit Zeit und Handelndem (Id) | L1 | Muss | — |
| H5 | Protokoll | SA, MI | Marke `Marke202x` als `neu` (Abfrage und Körper) und als Pfadkürzel über 200, 400, 403, 404, 409 | Protokoll nennt `personId`, `benutzerId`, Ausgang — **nie** die Marke (Pfad erscheint als `/api/personen/{kuerzel}`, Abfrage nie); Positivkontrolle: Marke steht im gesendeten Request | L2 (Protokolldatei) | Muss | Pfad als Vorlage (am Code), Abfrage ungeloggt |

## Z — Zählung: Orakel, Regel, Last (B0616; K2)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| Z1 | Zählung nur Zahlen, alle Boards | SA | K1 | Antwort enthält **nur** Zahlen, Art, „mit Benutzer“ — **kein** Titel, kein Board-Name, keine Aufgaben-Kennung (Abtastung der JSON-Schlüssel); „Geheim @pk“ zählt mit (der Superadmin sieht alles) | L1, L2 | Muss | — |
| Z2 | Zählung nur für den Superadmin | MI, JB, SK | wie A1/A2 mit Zielen, deren Zahlen sich zwischen „Geheim“ mit und ohne Erwähnung unterscheiden | Antwort byte-gleich in beiden Zuständen (kein Seitenkanal über Status, Länge, Zeit als Gate — nur Abfragezähler 0) | L1, L2 | Muss | — |
| Z3 | Regel der Erwähnung, eine Quelle | SA | Tabelle: `@pk`, `@PK`, `@pk.`, `@pkx` (0), `@pk1` (0), `@pkX`, `@pk` am Ende, `@pk\n`, `mail@pk`, `@pk_`, `@ｐｋ`, `@pké`, `@@pk` | ein Ergebnis je Zeile, festgelegt in einer Unit-Tabelle **und** gegen die echte DB (Kollation); Entscheidung E5 für `@pkX`, `@ｐｋ`, `@pké` | L1 | Sollte | DB-Kollation zählt `@ｐｋ`, nicht `@pké` (geprobt) |
| Z4 | Kein Muster aus Eingabe | SA | Pfadkürzel ist immer das **gespeicherte** Kürzel der Person (aus der Auflösung), nie der Pfad- oder Abfragetext; `%`, `_`, `[` können nicht ins Muster gelangen | Mutant „Muster aus Pfadwert“ mit Pfad `p%` (nach Formprüfung unmöglich) — Regressionstest über die Formprüfung (P2–P4) | L1 | Sollte | — |
| Z5 | Arbeit begrenzt | SA | 10 / 1 000 / 10 000 Aufgaben mit 80 000-Byte-Beschreibungen | **eine** Abfrage, ≤ 1 gelieferte Zeile (Zähler am Lesepfad); keine Texte in den Anwendungsspeicher; falls Regex in C#: festes Muster mit `Regex.Escape`, `NonBacktracking` oder Zeitlimit; `CommandTimeout` begrenzt; Zeit auf dem Messbestand nur beobachtet (kein Gate, R00052 Performance) | L1 | Muss (Zähler) / Sollte (Zeit) | — |
| Z6 | Folgen per Navigation einer fremden Seite | X | `<a href>`/Top-Level-Navigation des Superadmin zu `…/kuerzel-folgen?neu=…` (SameSite `Lax` sendet das Cookie) | rein lesend (A9), Ergebnis nur im eigenen Fenster sichtbar, kein CORS; Wiederholung bindet je Klick eine Zählung (Z5) | L2 | Sollte | — |

## O — Oberfläche (B0621, B0625)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| O1 | Pfadbau | SA (B) | Personenliste per Route-Fälschung mit Kürzel `"../benutzer/jb"`, `"a?b"`, `"%2e%2e"` | genau eine Anfrage an `/api/personen/<encodeURIComponent(kuerzel)>/kuerzel-folgen?neu=<encodeURIComponent(neu)>` bzw. `…/kuerzel`; nie ein anderer Pfad; Mutant „Verkettung ohne `encodeURIComponent`“ → rot | B | Sollte | — |
| O2 | Fremdtext | SA (B) | Name `<img src=x onerror="window.__x=1">` in Dialog, Warnung („auch nicht für „…““), Statuszeile | nur `textContent`; `window.__x` undefiniert | B | Muss | — |
| O3 | Abbrechen und Esc (K3) | SA (B) | Dialog schließen in jedem Zustand | `PUT`-Zähler 0 | B | Muss | — |
| O4 | Doppelklick, verzögerter Server | SA (B) | „Kürzel ändern“ zweimal, Server 2 s verzögert | genau ein `PUT`; zweiter Klick wirkungslos; späte Antwort einer verworfenen Eingabe überschreibt nichts | B | Muss | — |

## G — Bestätigung an die Person binden (Nachtrag #228, R00085 K1–K7, I0227 B0824–B0827) — Schwerpunkt

**Neu**: `GET …/kuerzel-folgen` nennt im Kopf `ETag: "person-<PersonId>"` (nur bei 200); `PUT …/kuerzel` liest `If-Match` als erwarteten Stand und weist unter derselben Sperre, unter der geschrieben wird, einen Stand ab, der nicht die Person unter dem Kürzel meint: **412 `person.ausgetauscht`**, nichts geschrieben. Ohne `If-Match` bleibt alles wie heute (PO #228 Frage 1, planer-Frage 3.6). Der Wortlaut des Dialogs ist vom PO entschieden (`AI-Team/po-entscheidungen.md` Z. 187–188): „Unter diesem Kürzel gibt es jetzt eine andere Person. Lade die Liste neu, bevor du ein Kürzel änderst.“

**Einordnung (ehrlich)**: heute ist die Bindung **kein Angriffsweg** — ein Personenkürzel wird nie wieder frei (`UQ_Kuerzelregister_Kuerzel`, Migration 0023; Personen werden nur stillgelegt), und der Wechsel sperrt Anlegen und Ziel vor jeder Prüfung. Geprobt (Wegwerf-Datenbank `srev228_probe`, SQL Server 2025, `Latin1_General_100_CI_AS_SC_UTF8`, RCSI, Ausschnitt `Person`/`Kuerzelregister`/Auslöser nach 0023, danach entfernt; nie `kanbanE_Demo`): eine Person ohne ihre Registerzeile löschen → **547**; neue Person unter einem eingetragenen Kürzel → **2627**; nur **unter Umgehung** (Registerzeile und Person löschen, neue Person anlegen) entsteht unter demselben Kürzel eine andere Person, und sie bekommt eine **neue Id** (Identity: die alte war 1, die neue 4 — auch ein fehlgeschlagener Insert verbraucht eine Id). Die Bindung ist Vorsorge und Gleichstand des Vertrags im geteilten Baustein; die Zeilen sind deshalb **Muss**, wo ein Kriterium von R00085 wörtlich verletzt wird oder der Vertrag umgangen werden kann, sonst Sollte. Die Zugriffsgrenze (nur Superadmin mit Sitzung) ändert sich nicht — sie ist hier nur Reihenfolge und Regression.

**Testwelt-Zusatz** (zu der oben): Agent `ax` „Ohne Zuständigkeit“ (Id 9, ohne Zuständigkeit und ohne Erwähnung), danach per Test-SQL ersetzt durch eine neue Person `ax` (Id 10). Stände der Welt: `"person-1"` sa, `"person-2"` mi, `"person-3"` pk, `"person-4"` entw, `"person-5"` jb, `"person-6"` ab, `"person-8"` `7`, `"person-9"` ax. Anwendung `kd` mit Id 3 (gleiche Zahl wie `pk`) für die Namensraum-Probe.

### Kontrollpaar-Nachtrag (zuerst grün)

| # | Variante | Akteur | Aufruf | erwartet | Linie | heute |
|---|---|---|---|---|---|---|
| KG1 | Folgen mit Stand | SA | `GET /api/personen/pk/kuerzel-folgen?neu=pko` | 200 wie K1, dazu **genau ein** Kopf `ETag: "person-3"` (stark, in Anführungszeichen); der Rumpf bleibt unverändert die fünf Felder aus K1 — kein Stand im Rumpf | L1, L2 | **rot** (kein `ETag`, am Code `Kuerzelendpunkt.cs`) |
| KG2 | Wechsel mit richtigem Stand | SA | `PUT /api/personen/pk/kuerzel` `If-Match: "person-3"` `{"neu":"pko","bestaetigt":true}` | 200 `{kuerzel:"pko",name:"Prüfagent"}`; 1 Zeile `Person`, 1 abgelöstes Kürzel neu, 0 Zeilen `AufgabeZustaendige`, 0 `BenutzerEreignis` (Agent) | L1, L2 | grün (Kopf wird ignoriert — Positivkontrolle für G11) |
| KG3 | Ohne `If-Match` | SA | wie K2 | 200 wie heute, gleiche Zähler | L1, L2 | grün |

Jede Abweisungszeile in G prüft zusätzlich **Zustand unverändert** (wie oben): `Person` (Kürzel aller Zeilen), `Kuerzelregister`, `BenutzerEreignis`, `AufgabeZustaendige` — Zeilenzahl und Inhalt gleich — und, bei 412, dass **keine Sperre zurückbleibt** (G23).

### G1–G9 Stand an den Folgen (US-1, K1)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| G1 | Stand je Person | SA | Folgen für `pk`, `entw`, `jb`, `ab`, `7`, `ax` mit je gültigem `neu` | je `ETag: "person-<Id>"` mit der **Id** der Person (nicht Kürzel, nicht Name, nicht `neu`, nicht die Zahlen); paarweise verschieden; zweimal geholt gleich; Mutant „Stand aus Kürzel“ (`"person-pk"`) → G2 rot | L1, L2 | Muss | rot |
| G2 | Stand hängt nur an der Person | SA | Folgen `pk`→`pko`; Name der Person ändern; `pk`→`pkx` wechseln; Folgen `pkx`→`pq` | **derselbe** Stand `"person-3"` in allen vier Antworten; Zuständigkeit hinzufügen ändert ihn nicht (E6: gebunden wird die Person, nicht die Zählung) | L1 | Muss (R00085 „nie von Kürzel oder Name“) | rot |
| G3 | Stand nur an der 200 der Folgen | SA, MI, A0 | alle Antworten der beiden Wege außer „Folgen 200“: GET 400 (`neu` fehlt, ungültig, unverändert), 403, 404 (`zz`), 409 (vergeben); PUT 200, 400, 403, 404, 409, 412, 413, 415 | **kein** `ETag`-Kopf und im Rumpf nirgends die Zeichenfolge `person-`; Mutant „Kopf vor der Prüfung gesetzt“ → rot | L1, L2 | Muss | grün für die Abweisungen, Folgen-200 rot |
| G4 | Ohne Recht kein Stand (Regression A1–A3) | MI, JB, SK, A0, PW | `GET …/{z}/kuerzel-folgen?neu=x1` mit `z` ∈ {`pk`, `zz`, `PK`, abgelöstes Kürzel} | wie A1/A2/A3: 403 bzw. 401, byte-gleich über alle `z`, **kein `ETag`**, Abfragezähler 0; Mutant „Stand lesen vor `DarfKuerzelAendern`“ → rot | L1, L2 | Muss | grün |
| G5 | Zwischenspeicher | SA | Folgen 200 mit `If-None-Match: "person-3"`, mit `If-Match: "person-4"`, mit `If-Modified-Since` | jeweils **200 mit Rumpf** (kein 304, kein 412 am lesenden Weg); `Cache-Control: no-store` bleibt (A8) | L2 | Sollte | grün (kein ETag-Zwischenstück, am Code) |
| G6 | Stand an keinem anderen Ort | SA | Antworten von `/api/personen`, `/api/personen-suche`, `/api/wer`, Benutzerliste | kein `ETag` mit `person-`, keine Id im Rumpf, die es heute nicht gibt (Schutzziel 6: keine internen Ids) | L2 | Sollte | grün |

### G10–G19 Wechsel mit Stand (US-2, K2, K3, K4)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| G10 | Richtiger Stand, Person und Benutzer | SA | `PUT pk/kuerzel` mit `"person-3"`; `PUT jb/kuerzel` mit `"person-5"` | 200; gezählt 1 Person, 1 abgelöstes Kürzel, bei `jb` 1 `BenutzerEreignis` | L1, L2 | Muss (K2) | grün |
| G11 | **Fremder Stand, Kreuzprodukt** | SA | `PUT {z}/kuerzel` `{"neu":"x1","bestaetigt":true}` für jedes `z` ∈ {`pk`, `entw`, `jb`, `ab`, `7`, `ax`} mit dem Stand jeder **anderen** Person (6 × 5 Paare, **ein** Tabellentest) | je **412 `person.ausgetauscht`**, Rumpf nur der Code, nichts geschrieben; Kontrolle: Diagonale (eigener Stand) 200 in einer frischen Welt | L1, L2 | Muss (K3) | **rot: 200** — der Kopf wird nicht gelesen (am Code `Kuerzelendpunkt.WechsleAsync`) |
| G12 | Unlesbar oder falsch geformt (Allquantor, ein Testfall) | SA | `If-Match` ∈ {`*`, leer, `"person-0"`, `"person--3"`, `"person-+3"`, `"person-03"`, `"person-3 "`, `"person- 3"`, `"person-3x"`, `"person-3.0"`, `"person-99999999999"`, `"Person-3"`, `"PERSON-3"`, `person-3` (ohne Anführungszeichen), `"person-3` (offen), `W/"person-3"`, `w/"person-3"`, `"3"`, `"person-٣"` (arabisch-indische Ziffer), `"person-３"` (Vollbreite), `"benutzer-5"`} an `pk`→`pko` | je 412, nichts geschrieben, nie 500, nie 200; Mutanten „`int.Parse`“, „`Contains`“, „`StartsWith`“, „`Trim()`“, „Vergleich ohne Ordinal“, „`*` genügt“ → rot (`03`, `+3`, `3 `, `３`, `٣`, `*`) | L1, L2 roh | Muss (K3: `*`, `W/…`) | rot (200) |
| G13 | **Namensraum** | SA | `"anwendung-3"` an Person `pk` (Id 3, Anwendung `kd` hat Id 3); in I0201 umgekehrt `"person-3"` an Anwendung `kd` | 412 beide Richtungen; der Präfix gehört zum Vertrag, nie nur die Zahl | L1, L2 | Muss | rot (200) |
| G14 | Mehrere Angaben | SA | `If-Match: "person-3", "person-3"`; `"person-3", "person-4"`; `"person-4", "person-3"`; `"person-3",`; **zwei Köpfe** `If-Match` je `"person-3"`; zwei Köpfe (richtig, falsch) und (falsch, richtig) | je 412 (K3 „zwei Stände in einer Angabe“: strikte Zeichenkette, E7), nichts geschrieben | L2 roh | Muss | rot (200) |
| G15 | Kopfname, Leerraum, Bytes | SA | `if-match`, `IF-MATCH` mit richtigem Stand; ` "person-3" ` (Leerraum außen); Tab oder NBSP oder ZWSP **innen**; Wert mit Byte `0xC3 0xA9` angehängt; Steuerzeichen; `If-Match:` ohne Wert | Kopfname ohne Groß/Klein: 200; Leerraum außen: 200 oder 412 (Kestrel schneidet), **nie 500**; innen und Bytes: 412 bzw. 400 von Kestrel; ohne Wert: 412 (nicht „kein Kopf“: der Aufrufer wollte binden, E8; rohe Verbindung, `HttpClient` verwirft leere Köpfe) | L2 roh | Muss (nie 500, nie 200 für Fremdes) | rot (200) |
| G16 | Länge | SA | `If-Match` mit 1 KiB, 16 KiB, 40 KiB (über der Kopfgrenze) | 412 bzw. 431 von Kestrel, nie 500; Antwort ohne Echo; kein Wachstum des Prozessspeichers über 100 Wiederholungen hinaus (vor/nach) | L2 roh | Muss (nie 500) / Sollte (Speicher) | 200 |
| G17 | Stand an anderer Stelle ist kein Stand | SA | `?if-match="person-4"`, `?stand=person-4` an den PUT; Körper `{"neu":"pko","bestaetigt":true,"stand":"person-4"}`, `"ifMatch"`, `"etag"`; Köpfe `X-If-Match`, `X-Stand`, `If-None-Match`, `If-Unmodified-Since` mit fremdem Wert | Abfrage und fremde Köpfe wirkungslos (200 wie ohne, **kein** zweiter Vertrag); Körper mit unbekanntem Feld **400 `anfrage.ungueltig`** (nur `neu` und `bestaetigt`, je einmal — N7) | L1, L2 | Muss | grün (Regression) |
| G18 | Methode | SA | `GET`, `POST` mit `X-HTTP-Method-Override: PUT`, `?_method=PUT` an `…/kuerzel` mit `If-Match: "person-4"`; `PUT` mit `If-Match` an `…/kuerzel-folgen` | wie A9: 404/405, nichts geschrieben, **kein** `GET` schreibt | L2 roh | Sollte | grün |
| G19 | **Äquivalenz mit richtigem Stand (K4, Allquantor)** | SA | jede Zeile der Tabellen A, P, N, F, S, I, H, Z dieser Matrix, die einen Wechsel enthält, **doppelt**: ohne `If-Match` und mit dem richtigen Stand der Zielperson (bei 404-Zeilen: Stand irgendeiner Person) | Status, Rumpf (byte-gleich) und alle Zähler gleich — der Stand ändert nur dort etwas, wo er fremd ist; Mutant „Stand pflichtig“ (ohne Kopf → 412/400) → rot; Mutant „Stand ersetzt eine Prüfung“ → rot | L1, L2 | Muss (K4) | grün (trivial heute) |

### G20–G29 Reihenfolge und Recht (K5)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| G20 | **Reihenfolge mit fremdem Stand** (Allquantor: Zeilen der Tabelle, je Zeile Status und Code) | A0, PW, SK, MI, SA | `PUT` mit `If-Match: "person-4"` (fremd für `pk`) und je einem zweiten Fehler: (1) ohne Anmeldung · Passwortpflicht · Key · `mi` · fremde `Origin`; (2) falscher `Content-Type`; (3) 1-MiB-Körper; (4) `{"neu":5}`; (5) Pfad `zz`, `PK`, `pk%20`, abgelöstes Kürzel; (6) `neu` `PKO`, `pk` (unverändert), `entw` (vergeben); (7) `bestaetigt` fehlt oder `false`; (8) alles in Ordnung | (1) 401 `anmeldung.erforderlich` · 403 `passwort.wechsel-erforderlich` · 403 `anmeldung.sitzung-erforderlich` · 403 `recht.fehlt` · 403 `herkunft.unzulaessig` — **nie 412** · (2) 415 · (3) 413 · (4) 400 `anfrage.ungueltig` — Körper vor Stand (E8) · (5) **404 `person.unbekannt`** — Person vor Stand · (6) **412** — Stand vor Form, Unverändert, Vergabe · (7) **412** — Stand vor Bestätigung · (8) 412. Mit dem **richtigen** Stand dieselben Zeilen wie A5: (6) 400/400/409, (7) 400 `kuerzel.unbestaetigt`. Rechnung: Recht → Inhaltstyp → Größe → Körper → Person → Stand → neues Kürzel → Vergabe → Bestätigung | L1, L2 | Muss (K5) | (1)–(5) grün, (6)–(8) rot (400/409/400 statt 412) |
| G21 | Stand verrät Nicht-Superadmin nichts | MI, JB, SK | `PUT pk/kuerzel` mit richtigem Stand, mit fremdem Stand, ohne Kopf | alle drei Antworten **byte-gleich** (Status, Köpfe außer `Date`, Rumpf, Länge): 403 `recht.fehlt` bzw. `anmeldung.sitzung-erforderlich`; Abfragezähler 0; der Kopf wird für diese Akteure nicht ausgewertet (Mutant „Stand vor Recht“ → rot) | L1, L2 | Muss | grün (Regression) |
| G22 | Gestalt der 412 | SA | alle Ursachen aus G11–G15, G30, G31 | Status 412; `Content-Type: application/json`; Rumpf **genau** `{"fehler":"person.ausgetauscht"}`; **kein** `ETag`, kein `Location`; `Cache-Control: no-store`, `nosniff`; kein `Access-Control-Allow-*`; **byte-gleich** über alle Ursachen (kein Orakel, ob der Stand fremd, unlesbar oder die Person ausgetauscht war); kein Echo von Kürzel, Name, Id oder Stand | L2 | Muss | rot |
| G23 | Nach 412 bleibt nichts gesperrt | SA | 412 (G11), dann sofort `POST /api/personen` und `PUT entw/kuerzel`; 20 × 412 hintereinander | beide gelingen binnen 2 s; Zähler über alle Tabellen unverändert; die Transaktion ist zurückgenommen, Anlege-Sperre und Zeilensperre frei (`SET LOCK_TIMEOUT 0` aus zweiter Verbindung → kein 1222) | L1 | Muss | — |
| G24 | Stand ist kein Recht | MI | `If-Match` der Superadmin-Person `"person-1"` an `PUT sa/kuerzel`, `?superadmin=true`, `X-KanbanE-Wer: sa` | 403 wie A1/A7; ein Stand weist nichts aus | L2 | Muss | grün |

### G30–G39 Austausch und Sperre (K6; B0825)

Sicherheitsgewinn der Bindung: wer den Stand nennt, trifft nur die gewarnte Person — auch wenn ein künftiger Weg Personen wirklich löscht oder jemand die Datenbank bearbeitet. Die Probe stellt den Austausch her, wie er heute **nur** unter Umgehung der Anwendung entsteht (geprobt, siehe oben).

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| G30 | **Austausch nach der Warnung (K6)** | SA, OP | Folgen für `ax` (Stand `"person-9"`); per Test-SQL Registerzeile `ax` und Person `ax` löschen, neue Person `ax` anlegen (Auslöser trägt das Register ein, Id 10); `PUT ax/kuerzel` `{"neu":"ay","bestaetigt":true}` mit `"person-9"` | **412 `person.ausgetauscht`**; die neue Person heißt weiter `ax`; 0 abgelöste Kürzel, kein Ereignis; Kontrolle: mit `"person-10"` 200 (frische Welt); der Test **darf** `SET IDENTITY_INSERT`/`RESEED` nicht verwenden (sonst gleiche Id, siehe „Nicht abgedeckt“) | L1 | Muss (K6) | **rot: 200 auf die neue Person** |
| G31 | **Austausch im Fenster vor der Sperre** (Gegenstück zu B0828) | SA, OP | neuer Haken `VorDerSperre` im `KuerzelAendern` **vor** `SperreAnlagenAsync` (dem ersten Datenbankschritt; ein Vorprüfungsfenster hat der Personenweg sonst nicht — `Kuerzelwechselregel.Pruefe` ist rein). `PUT ax/kuerzel` mit `"person-9"` anhalten; Austausch wie G30; freigeben | **412**, nicht 404, nicht 200; Ersatzperson heißt weiter `ax`, 0 abgelöst. Varianten: nur entfernen (Registerzeile und Person, keine neue) → **404 `person.unbekannt`**; nichts austauschen → 200 | L1 (Haken, echte DB, RCSI) | Muss | 412-Zeile **rot (200)**; die anderen beiden grün |
| G32 | Vergleich unter derselben Sperre | SA, OP | Haken `VorDemSchreiben` (nach dem Vergleich) halten; aus zweiter Verbindung `UPDATE dbo.Person SET Name = Name WHERE Id = 3` und `DELETE` der Zeile mit `SET LOCK_TIMEOUT 0` | beide scheitern mit **1222** (Zeilensperre `UPDLOCK, HOLDLOCK` hält über Vergleich **und** Schreiben); nach Freigabe 200 an der gewarnten Person; Mutanten: Vergleich an einer **ungesperrten** Lesung (`LiesZielAsync`), Sperre vor dem Schreiben losgelassen, Vergleich **nach** dem Schreiben (Zustandsprobe: Person heißt trotz 412 neu → rot) | L1 (Haken) | Muss (R00085: „unter derselben Sperre“) | — |
| G33 | Zwei Wechsel, gleicher Stand | SA ×2 | `pk`→`a1` und `pk`→`a2`, beide mit `"person-3"`, Haken nach dem Vergleich | genau ein 200; der zweite **404 `person.unbekannt`** (das Kürzel `pk` ist weg) oder 409 — **nie 412** (die Person ist nicht ausgetauscht, nur umbenannt: die Meldung „andere Person“ wäre falsch); abgelöst genau `pk` | L1 (Haken) | Muss (Regression F6) | grün ohne Stand |
| G34 | Stand überlebt die Umbenennung (E6) | SA | Folgen `pk`→`pko`; anderer Weg ändert `pk`→`pkx`; `PUT pkx/kuerzel` `{"neu":"pq",…}` mit `"person-3"` | 200 (gleiche Person; der Stand bindet **nicht** an `neu` oder an die Zählung — das hält der Browser, N6) | L1 | Sollte | grün |
| G35 | Stilllegen tauscht nicht aus | SA | Folgen `jb`→`jbx` (Stand `"person-5"`); Benutzer `jb` löschen (Person stillgelegt); `POST /api/benutzer` mit Kürzel `jb` und `POST /api/personen` `jb`; `PUT jb/kuerzel` mit `"person-5"` | Anlegen je 409 (F1, auch frühere Kürzel bleiben vergeben); der Wechsel verhält sich **wie ohne Stand** (G19), nie 412 — Löschen eines Benutzers erzeugt keine andere Person | L2 | Muss (Regression) | grün |
| G36 | Ohne Stand im Fenster | SA, OP | G31 ohne `If-Match` | **200 auf die Ersatzperson** — ungebunden, bewusst (E9); die Zeile hält fest, dass nur die Bindung schützt; kein Fehler des Pakets | L1 | Sollte (Dokumentation) | 200 (wie erwartet) |

### G40–G49 Protokoll, Beschreibung

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| G40 | Protokoll ohne Stand und Kürzel | SA, MI | Marke `Marke228x` als `If-Match`-Wert (auch in Anführungszeichen), als `neu`, als Pfadkürzel, als Name der Person über 200, 400, 403, 404, 409, 412 | 412: Zeile `person.kuerzel-abgewiesen grund=ausgetauscht` (nur der Grund); 200: `person.kuerzel-geaendert personId=… benutzerId=…` unverändert; **nie** Marke, Stand, Kürzel, Name; Pfad als Vorlage `/api/personen/{kuerzel}`; Positivkontrolle: die Marke steht im gesendeten Request | L2 (Protokolldatei) | Muss | Grund `ausgetauscht` rot, sonst grün |
| G41 | Beschreibung des Weges | DEV | Beschreibungsprüfung (Schema der Endpunkte) | `PUT …/kuerzel` nennt `412 person.ausgetauscht` und den Kopf `If-Match`; `GET …/kuerzel-folgen` nennt den Kopf `ETag`; kein Beispielwert mit echter Id | L1 | Sollte | rot |

### G50–G59 Oberfläche (B0827, K7)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| G50 | **Meldung auf „Personen“** (K7) | SA (B) | Dialog für `pk`; Antwort der Folgen per Route so umschreiben, dass der `ETag` `"person-4"` trägt; bestätigen, „Kürzel ändern“ | **genau ein** `PUT` (Anfragezähler) mit `If-Match: "person-4"`; der Dialog sagt den Wortlaut aus dem PO-Entscheid, bietet **nur** „Liste neu laden“ (kein erneutes Senden, Enter im Feld sendet nichts, Doppelklick nichts), Meldung im Meldungsbereich mit Fokus; nach „Liste neu laden“ zeigt die Liste `pk`; Positivkontrolle ohne Umschreiben: derselbe Ablauf → 200, der `PUT` trägt `If-Match: "person-3"` | B | Muss (K7) | rot: Wechsel gelingt |
| G51 | Dieselbe Meldung in der Benutzerverwaltung | SA (B) | wie G50 an Benutzer `jb` (Stand `"person-5"`, umgeschrieben `"person-2"`) | gleicher Satz, gleicher Ablauf; Zeilenaktion ruft denselben Baustein (`oeffnePersonenkuerzel`) | B | Muss | rot |
| G52 | Satz je Ziel (Mutant im Baustein) | SA (B) | Anwendungen: Stand umgeschrieben → `anwendung.ausgetauscht`; Personen und Benutzerverwaltung: `person.ausgetauscht`; **Kreuz**: Antwort mit dem Code des anderen Namensraums per Route an den jeweils anderen Dialog | je der **eigene** Satz (Anwendungssatz „…eine andere Anwendung…“ nur an Anwendungen, Personensatz nur an Personen und Benutzerverwaltung); der fremde Code zeigt weder den einen noch den anderen Satz, sondern die allgemeine Abweisung (`zeigeOhneBekanntenCode`); Mutant „fester Satz im Baustein“ → rot; die Anwendungen-Dialogproben aus #212 bleiben unverändert grün (der Satz zieht in den Auftrag, Wortlaut gleich) | B | Muss | Anwendungssatz grün, aber **im Baustein** für jeden Auftrag (`kuerzel-aendern.js:14–18`: der Code `anwendung.ausgetauscht` zeigt ihn heute auch an einem Personen-Dialog); Personensatz fehlt → rot |
| G53 | Stand je Dialog | SA (B) | Dialog für `pk`: Folgen laden (Stand 3), schließen; Dialog für `entw` öffnen, Folgen laden, bestätigen, senden; ferner `neu` ändern nach geladenen Folgen (N6); nach 412 und „Liste neu laden“ erneut öffnen | der `PUT` trägt `"person-4"` (nie den Stand des vorigen Dialogs); nach `neu`-Änderung kein `PUT`, bis neue Folgen geladen sind; nach „Liste neu laden“ kein gemerkter Stand; Mutant „Stand im Modulzustand ohne Rücksetzen in `zeigeEingabe`“ → rot | B | Muss | grün (am Code: `zeigeEingabe` setzt `geprueftesStand = null`, `kuerzel-aendern.js:~76`; Test fehlt für Personen) |
| G54 | Fremdtext, Wortlaut | SA (B) | Name der Person `<img src=x onerror="window.__x=1">` und mit U+202E; Meldung G50 | die Meldung ist fester Text ohne Namen und Kürzel (`textContent`), `window.__x` undefiniert | B | Muss | — |
| G55 | **Kein Senden ohne Stand** | SA (B) | Folgen-Antwort per Route **ohne** `ETag` | Empfehlung E10: der Dialog sendet nicht ungebunden, sondern meldet die Folgenprüfung als fehlgeschlagen; heute sendet er **ohne** `If-Match` (am Code: nur wenn `geprueftesStand !== null`) — ein Serverfehler führte still in den ungebundenen Pfad | B | Sollte (Härtung) | ungebunden (am Code) |

## Mutanten-Vorschläge zu G (je einzeln, Suite muss rot werden; danach `git checkout HEAD -- <pfad>` + `touch`, erzwungener Neubau)

| Wächter | Mutant | fängt |
|---|---|---|
| Stand lesen | `If-Match` nicht gelesen (Zustand heute); `Headers.IfMatch.First()` statt des ganzen Wertes; `Contains`/`StartsWith`/`Trim`/`int.Parse` statt exakter Zeichenkette; `*` oder `W/` akzeptiert | G11, G12, G14, G15 |
| Stand bilden | Stand aus Kürzel oder Name; Stand ohne Präfix; Präfix `anwendung-` | G1, G2, G13 |
| Ort des Vergleichs | Vergleich an `LiesZielAsync` (ohne Sperre); Vergleich nach `SperreAnlagenAsync` fehlt; Vergleich nach dem Schreiben; Vergleich vor dem Recht | G21, G31, G32 |
| Reihenfolge | Stand vor dem Körper; Stand nach dem neuen Kürzel; Stand nach der Bestätigung | G20 |
| Antwort | `ETag` an der 412 oder an der 400/404; Stand im Rumpf; Kürzel im Rumpf | G3, G22 |
| Sperre | 412 ohne Rücknahme der Transaktion; Ausgang zwischen Sperre und Rückgabe verschluckt | G23 |
| Äquivalenz | Stand pflichtig; Stand ersetzt die Prüfung des neuen Kürzels | G19 |
| Oberfläche | fester Satz im Baustein; Stand im Modulzustand; ohne `ETag` trotzdem senden | G52, G53, G55 |
| Protokoll | Stand oder Kürzel im Grund | G40 |

## Mutanten-Vorschläge zu A–Z (je einzeln, Suite muss rot werden; danach `git checkout HEAD -- <pfad>` + `touch`, erzwungener Neubau)

| Wächter | Mutant | fängt |
|---|---|---|
| Recht | Superadmin-Prüfung entfernt; Prüfung nach der Personenabfrage; `.AuchMitKey()` am Weg; `.AuchBeiPasswortpflicht()` | A1, A2, A3, A5 |
| Bestätigung | `bestaetigt` als „wahr, wenn vorhanden“; `"true"` als Text akzeptiert; Prüfung nach dem Schreiben | N5 |
| Pfad | `Zielkuerzel.Aus` (Faltung) statt binär; Vergleich ohne `DATALENGTH`; `Trim()` | P1, P2, P3 |
| Eingang | Auflösung über aktuelle **und** abgelöste Kürzel am Eingang | P7, I3 |
| Sperre | Registerauslöser/Bedingung entfernt; Prüfung nur gegen `Person`; Prüfung gegen abgelöste ohne Sperre | F1, F2, F4, F5, S4 |
| Fehlerabbildung | neue Bedingung nicht in `Kuerzelverletzung` | F1 (500 statt 409) |
| Unverändert | „unverändert“ nicht geprüft | N2 |
| Superadmin | `benutzer.js` erkennt an `"sa"` | S2 |
| Historie | Ereigniswert `{"alt":"jb","neu":"jbx"}`; Paarung nach Zeitstempel; `Verlaufszusatz` ohne Sonderfall | H1, H2 |
| Zählung | Titel/Board-Namen in der Antwort; Texte in C# laden | Z1, Z5 |

## Entscheidungen (mit Empfehlung)

- **E1 — Code für Keys.** PO Z. 144 sagt „jeder Key: 403 `recht.fehlt`“; die Middleware antwortet ohne `.AuchMitKey()` mit 403 `anmeldung.sitzung-erforderlich` vor dem Endpunkt (wie I0108/I0110 A1). **Empfehlung: Middleware-Antwort** — beide sind 403 ohne Zahlen, sicherheitlich gleichwertig, und die Abweisung vor dem Endpunkt ist die stärkere (kein Code des Wegs läuft). K5 verlangt nur „403“. *An den product-owner zur Kenntnis, nicht blockierend.*
- **E2 — Pfadkürzel binär, ohne Faltung.** Die Benutzerverwaltung faltet `JB` → `jb` (`Zielkuerzel`); R00052 1.2 verlangt „binär auflösen, sonst 404“. **Empfehlung: binär**, `Zielkuerzel` nicht wiederverwenden; die Oberfläche sendet ohnehin das gespeicherte Kürzel.
- **E3 — Register statt Prüfen-dann-Handeln.** Geprobt: eine eigene Altkürzel-Tabelle mit Prüfung im Anlegeweg verliert „nie wieder frei“ unter RCSI im Wettlauf (F4). **Empfehlung: Register aller je vergebenen Kürzel** (`Kuerzel NVARCHAR(8) COLLATE Latin1_General_100_BIN2` als PK/UNIQUE-Constraint, `PersonId`, `VergebenAm`, `AbgeloestAm NULL`, `AbgeloestVonBenutzerId NULL`), gespeist von einem `AFTER INSERT, UPDATE`-Auslöser auf `dbo.Person` (Bestand in der Migration übernommen); dieselbe Tabelle trägt die Angaben der abgelösten Kürzel (R00052 „Tabelle der abgelösten Kürzel“) und löst Altformen auf. Damit gilt die Sperre für jeden Schreibweg ohne dessen Zutun (F7) und F2/F3/S4 ohne eigene Prüfung. Die Wahl liegt beim entwickler (R00052), bei Zweifel beim architekt; eine Lösung ohne Register muss F4 mit Haken bestehen.
- **E4 — Ereigniswert.** **Empfehlung**: `benutzer.kuerzel-geaendert` mit `{}` oder einem Verweis auf die Registerzeile; der Verlauf liest „alt → neu“ aus dem Register (Zeile des Ereignisses und ihr Nachfolger derselben Person) und zeigt für diese Art **keinen** Zahlenzusatz (H2).
- **E5 — Erwähnungsregel an den Rändern.** R00052: „ohne Unterscheidung von Groß- und Kleinschreibung; danach kein Kleinbuchstabe und keine Ziffer“ — `@pkX` zählt wörtlich, ist aber `@PKX` ohne Groß/Klein. **Empfehlung**: Vergleich auf `LOWER(text) COLLATE BIN2` (danach weder `[a-z0-9]`), d. h. `@pkX` zählt nicht, `@ｐｋ` nicht, `@pké` zählt; dieselbe Regel später für Schnelleingabe (I0095) und Filter (I0066). Nicht sicherheitsrelevant (nur Zahl für den Superadmin), deshalb Sollte. *An den planer/product-owner.*

### Entscheidungen zu G (mit Empfehlung)

- **E6 — Der Stand bindet die Person, nicht die Zählung und nicht `neu`.** R00085: „nur von der Person abhängt, nie von Kürzel oder Name“. Wer zwischen Warnung und Bestätigung eine Zuständigkeit hinzufügt, bekommt keine 412 (verworfene Alternative der Planung: mehr als die Karte verlangt). Dass `neu` zur Warnung passt, hält der Browser (N6), nicht der Server. **Empfehlung**: so lassen, G2/G34 halten es fest. *Zur Kenntnis, nicht blockierend.*
- **E7 — `If-Match` strikt als exakte Zeichenkette.** RFC 9110 kennt `*`, Listen und schwache Formen; der Vertrag der Anwendungen (#212) und R00085 K3 weichen bewusst ab: alles außer genau `"person-<Id>"` ist 412, auch eine Liste, die den richtigen Stand enthält, und doppelte Köpfe. Das ist die sichere Fehlrichtung (kein Fehlschreiben). **Empfehlung**: so, beide Verträge gleich; die Beschreibung des Weges sagt es (G41). *Zur Kenntnis.*
- **E8 — Ein gesetzter, leerer Kopf ist ein Stand.** `If-Match:` ohne Wert bindet an „nichts“ → 412, nicht „ungebunden“ (am Anwendungsweg: `Headers.IfMatch.Count > 0`). **Empfehlung**: gleich für Personen; ein Aufrufer, der binden wollte und den Wert verlor, wird nicht still ungebunden. Reihenfolge der Abweisungen (G20): Körper vor Person vor Stand — der Stand wird erst gelesen, wenn Recht, Inhaltstyp, Größe und Körper bestanden haben. *Zur Kenntnis.*
- **E9 — Ohne `If-Match` ungebunden, bewusst kein Zwang** (planer-Frage 3.6, PO #228). Wer ohne Kopf sendet, ist nur der Superadmin mit Sitzung (A1–A5, Herkunftsprüfung); ein Zwang bräche alle rohen Bestandsproben (G19) und brächte keinen Angriffsweg weniger. G36 hält fest, dass nur der gesendete Stand schützt. **Empfehlung**: so; die Härtung ist E10. *Zur Kenntnis.*
- **E10 — Oberfläche sendet nie ungebunden (Härtung, Sollte).** Fehlt der `ETag` an der Folgenantwort, sendet der Baustein heute ohne `If-Match` (G55). **Empfehlung**: Folgenprüfung als fehlgeschlagen melden statt still ungebunden zu senden; kein Muss, weil nur ein Serverfehler dorthin führt. *An den entwickler als Wahl, nicht blockierend.*
- **E11 — Stand im Klartext (Id), ohne Signatur.** Der Stand verrät nur dem Superadmin etwas (G4, G21) und trägt keine Zahl, die er nicht ohnehin sieht; eine Signatur schützte nichts, denn wer ihn fälscht, ist selbst Superadmin. **Empfehlung**: Klartext `"person-<Id>"`, nie in einer Abweisung (G3, G22). *Zur Kenntnis.*
- **E12 — Neuer Haken statt Umbau.** Der Personenweg hat kein Vorprüfungsfenster (reine Regel, dann Sperre); G31 braucht einen Haken `VorDerSperre` im `Kuerzelwechselhaken` (Vorbild `VorDemSchreiben`, `VorDemZaehlen`, Standard `Keiner`). **Empfehlung**: Haken ergänzen, Standard ohne Wirkung; kein Produktionspfad hängt daran. *An den entwickler.*

## Nicht abgedeckt

- **L3 Proxy**: keiner im Projekt.
- **`X-KanbanE-Wer`** mit altem Kürzel: gibt es erst mit I0032 (Notiz dort); gilt dann wie I3/P7 (400 bzw. 401/403, nie umgeleitet).
- **Kürzel einer Anwendung**: I0201, eigene Karte.
- **Reservierte Kürzel**: für Personen gibt es heute keine (nur Signale/Klassen); die neuen Unterwege kollidieren mit keinem gültigen Kürzel (`[a-z0-9]`, `personen-suche` hat einen Bindestrich).
- **Gespeicherte Filter, Lesezeichen**: speichert kanbanE nicht; nur als fester Satz in der Warnung.
- **Demo-Instanz**: nicht geprobt (Auftrag).

## Quellen

R00052 (K1–K6, Technische Überlegungen); WBS `Dokumentation/Planung/kanbane.md` I0199, I0200; `AI-Team/po-entscheidungen.md` Z. 42, 143–146; ADR-0049 (Folgen für #202, Z. 134–139); Berichte `202-planer-1`, `202-planer-2`, `201-security-reviewer-2` (Hinweis 4); Angriffsmatrix-I0196, -I0108 (`karte/108`), -I0110 (`karte/110`); Code `71f33b0`: `Migrationen/0004_person.sql`, `Personen/Kuerzelregel.cs`, `Personen/Kuerzelverletzung.cs`, `Personen/PersonenRepository.cs`, `Benutzer/BenutzerRepository.cs` (`:55`, `:267`), `Benutzer/BenutzerRepository.Stilllegung.cs:19`, `Benutzer/Anzeige/BenutzeranzeigeRepository.cs:16/31`, `Benutzer/Instanzrecht.cs`, `Benutzer/Superadmin.cs`, `Benutzer/Sitzung.cs`, `Benutzerverwaltung/Zielkuerzel.cs`, `Benutzerverwaltung/Verlauf/Verlaufszusatz.cs`, `KanbanE.Web/Personen/Personenendpunkt.cs`, `KanbanE.Web/Protokoll/Pfadfeld.cs`, `KanbanE.Web/Anmeldung/Sitzungscookie.cs`, `wwwroot/benutzer.js:10/296`; OWASP ASVS 4.0.3 V4.1/V4.2 (Zugriff), V5.1 (Eingabe), V11.1.6 (Nebenläufigkeit); CWE-367 (TOCTOU), CWE-178, CWE-1289, CWE-203 (Orakel).

### Nicht abgedeckt (Nachtrag #228)

- **Wiederverwendete Ids**: der Stand hält nur, solange `Person.Id` nie neu vergeben wird (Identity ohne `RESEED`, ohne `IDENTITY_INSERT`, ohne zurückgespielte Sicherung). Ein Test, der die Id der entfernten Person wieder einsetzt, misst nichts; kein Weg der Anwendung kann das. Ein Austausch **mit** gleicher Id wäre keine andere Person im Sinne des Vertrags.
- **Zeitverhalten des Vergleichs**: der Stand ist kein Geheimnis (E11); keine Zeitprobe.
- **Körperübertragung** (chunked, Tröpfeln, `Content-Length` widersprüchlich): der Körperpfad ist unverändert, abgedeckt durch N3/A5; G16 deckt nur die Länge des Kopfes.
- **L3 Proxy**: keiner im Projekt. Ein Proxy, der `If-Match` entfernt, macht den Aufruf ungebunden (E9) — kein neuer Weg.
- **Demo-Instanz**: nicht geprobt (Auftrag); „heute“ in G stammt aus dem Code (`Kuerzelendpunkt.cs`, `KuerzelAendern.cs` @ `3dcb61f8`) und der SQL-Probe oben, nicht aus einem Lauf des Programms (Rechnerlast nahe der Grenze, kein Build).

### Quellen (Nachtrag #228)

R00085 (K1–K7, Technische Überlegungen, Notizen); WBS `Dokumentation/Planung/kanbane.md` I0227 B0824–B0827; `.factory/laeufe/228-planer-1.md` (Frage 3), `228-product-owner-1.md`, `AI-Team/po-entscheidungen.md` Z. 187–188; Vorbild #212: `212-entwickler-5.md`, Angriffsmatrix-I0201 (Abschnitt G); Code `3dcb61f8`: `KanbanE.Web/Personen/Kuerzelendpunkt.cs`, `KanbanE.BL/Benutzerverwaltung/Kuerzelwechsel/KuerzelAendern.cs`, `Kuerzelwechselhaken.cs`, `Personen/Kuerzelwechsel/KuerzelwechselRepository.cs`, `Migrationen/0023_kuerzel_aenderbar.sql`, `wwwroot/kuerzel-aendern.js`, `personen.js`, `benutzer.js`; RFC 9110 §13.1.1 (`If-Match`, starker Vergleich), §15.5.13 (412); OWASP ASVS 4.0.3 V4.1/V4.2, V11.1.6 (Nebenläufigkeit); CWE-367 (TOCTOU), CWE-639 (Zugriff über benutzerkontrollierten Schlüssel).

## Änderungshistorie

| Datum | Änderung | Grund |
|---|---|---|
| 2026-12-03 | Verfasst (Lauf 202-security-reviewer-1) | Abnahme für den Bau von #202 |
| 2026-12-04 | Nachtrag Abschnitt G (G1–G55, KG1–KG3, E6–E12, Mutanten zu G): Stand an den Folgen, `If-Match` am Wechsel, 412 `person.ausgetauscht`, Reihenfolge, Austausch unter Sperre, Haken `VorDerSperre`, Protokoll, Oberfläche (Lauf 228-security-reviewer-1) | Abnahme für den Bau von I0227 (#228, R00085): Bestätigung an die Identität binden, Gleichstand mit I0201 |
