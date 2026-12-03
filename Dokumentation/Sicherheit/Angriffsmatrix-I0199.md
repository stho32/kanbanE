# Angriffsmatrix I0199 — Kürzel einer Person ändern, mit Folgenwarnung (I0199) und in der Benutzerverwaltung (I0200): neuer schreibender Weg mit Kürzel im Pfad, Zählung über alle Boards, „nie wieder frei“ unter Wettlauf, Superadmin ohne festes `sa`

**Karte**: #202 (I0199 B0614–B0622, I0200 B0623–B0626) · **Anforderung**: [R00052](../../Anforderungen/R00052-kuerzel-aendern-mit-folgenwarnung.md) (K1–K6) · **Grundlage**: [ADR-0049](../ADRs/0049-verweise-per-primaerschluessel-zustaendige-per-person-id-anwendung-mit-surrogat-id-ereignisse-neu-per-id-altform-bleibt-schemaregel-als-architekturtest.md) (Folgen für #202: Altkürzel-Tabelle, Altform-Auflösung, Wer-Kopf mit altem Kürzel abweisen, `istSuperadmin` statt `sa`), [Angriffsmatrix-I0196](Angriffsmatrix-I0196.md) (Kürzelauflösung, Kollation, Leerraum, ähnliche Zeichen, Ereigniswerte per Id — gilt weiter, hier nur, was der Wechsel hinzufügt), Angriffsmatrix-I0108/-I0110 (auf `karte/108`, `karte/110`: Element im Pfad, Kestrel-Dekodierung, Reihenfolge der Abweisungen), PO #202 (`AI-Team/po-entscheidungen.md` Z. 143–146: nur Superadmin mit Sitzung, Keys 403 ohne Zahlen, nie wieder frei ohne Ausnahme, bindende Wortlaute), Berichte `202-planer-1` (Wege, Register-Variante, binäre Lesestellen), `201-security-reviewer-2` (Hinweis 4: `BenutzerRepository.Stilllegung.cs:19`, `BenutzeranzeigeRepository.cs:16/31`)
**Stand**: `karte/202` @ `71f33b0` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 202-security-reviewer-1, 2026-12-03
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

## Mutanten-Vorschläge (je einzeln, Suite muss rot werden; danach `git checkout HEAD -- <pfad>` + `touch`, erzwungener Neubau)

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

## Nicht abgedeckt

- **L3 Proxy**: keiner im Projekt.
- **`X-KanbanE-Wer`** mit altem Kürzel: gibt es erst mit I0032 (Notiz dort); gilt dann wie I3/P7 (400 bzw. 401/403, nie umgeleitet).
- **Kürzel einer Anwendung**: I0201, eigene Karte.
- **Reservierte Kürzel**: für Personen gibt es heute keine (nur Signale/Klassen); die neuen Unterwege kollidieren mit keinem gültigen Kürzel (`[a-z0-9]`, `personen-suche` hat einen Bindestrich).
- **Gespeicherte Filter, Lesezeichen**: speichert kanbanE nicht; nur als fester Satz in der Warnung.
- **Demo-Instanz**: nicht geprobt (Auftrag).

## Quellen

R00052 (K1–K6, Technische Überlegungen); WBS `Dokumentation/Planung/kanbane.md` I0199, I0200; `AI-Team/po-entscheidungen.md` Z. 42, 143–146; ADR-0049 (Folgen für #202, Z. 134–139); Berichte `202-planer-1`, `202-planer-2`, `201-security-reviewer-2` (Hinweis 4); Angriffsmatrix-I0196, -I0108 (`karte/108`), -I0110 (`karte/110`); Code `71f33b0`: `Migrationen/0004_person.sql`, `Personen/Kuerzelregel.cs`, `Personen/Kuerzelverletzung.cs`, `Personen/PersonenRepository.cs`, `Benutzer/BenutzerRepository.cs` (`:55`, `:267`), `Benutzer/BenutzerRepository.Stilllegung.cs:19`, `Benutzer/Anzeige/BenutzeranzeigeRepository.cs:16/31`, `Benutzer/Instanzrecht.cs`, `Benutzer/Superadmin.cs`, `Benutzer/Sitzung.cs`, `Benutzerverwaltung/Zielkuerzel.cs`, `Benutzerverwaltung/Verlauf/Verlaufszusatz.cs`, `KanbanE.Web/Personen/Personenendpunkt.cs`, `KanbanE.Web/Protokoll/Pfadfeld.cs`, `KanbanE.Web/Anmeldung/Sitzungscookie.cs`, `wwwroot/benutzer.js:10/296`; OWASP ASVS 4.0.3 V4.1/V4.2 (Zugriff), V5.1 (Eingabe), V11.1.6 (Nebenläufigkeit); CWE-367 (TOCTOU), CWE-178, CWE-1289, CWE-203 (Orakel).
