# Angriffsmatrix I0134 — Person stilllegen und zurückholen: neuer schreibender Weg mit Kürzel im Pfad, Recht nach Art der Person, Abweisung neuer Zuständigkeiten unter Wettlauf, Lesewege bleiben vollständig

**Karte**: #134 (I0134 B0640–B0647) · **Anforderung**: [R00054](../../Anforderungen/R00054-person-stilllegen-und-zurueckholen.md) · **Grundlage**: PO #134 (`AI-Team/po-entscheidungen.md` Z. 143–146: 409 `person.hat-benutzer`, 409 `person.benutzer-geloescht`, Artboards D0015/D0010 mit Wortlauten), Berichte `134-planer-1`/`-2` (Weg `PUT /api/personen/{kuerzel}/zustand` nur mit Sitzung, gleicher Zustand → 200 ohne Änderung, Ereignis per Id, 400 `zustaendige.stillgelegt` mit Liste, Lesewege nie filtern, Recht nie am Kürzel), Bestand #21 (`Person.StillgelegtAm` Migration 0016, `PersonenRepository.StilllegenAsync`, `BenutzerRepository.Stilllegung.cs`, Abtasttest `GeloeschtFilterSqlTests`), [Angriffsmatrix-I0019-I0021](Angriffsmatrix-I0019-I0021.md) (Stilllegung, Abtasttest I7), Angriffsmatrix-I0199 auf `karte/202` (Kürzel im Pfad binär, RCSI, Prüfen-dann-Handeln; #202 ändert denselben Endpunkt, `PersonenRepository`, `personen.js` und D0015)
**Stand**: `karte/134` @ `265cf34` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 134-security-reviewer-1, 2026-12-03
**Zweck**: Abnahme für den Bau. Jede **Muss**-Zeile baut der entwickler als Test zuerst (jede war einmal rot, am heutigen Stand oder als Mutant); „je Variante“ heißt: die ganze Aufzählung ist **ein** Testfall aus einer Tabelle (Allquantor). **Sollte** hält nichts auf. Muss ist, was die Rechtefrage „Agent: jeder mit Sitzung; Mensch: nur Superadmin; Person mit Benutzer: niemand“ umgeht, eine Stillgelegte über irgendeinen Eingang neu zuständig macht (auch im Wettlauf), einen Leseweg nach Zustand filtert, zwei Ereignisse für einen Wechsel, einen Teilstand oder einen 500 hinterlässt, Fremdtext in Ereignis oder Protokoll schreibt oder ein Kriterium von R00054 wörtlich verletzt.

## Schutzziel

1. **Recht hängt an der Art der Person und an `IstSuperadmin` der Sitzung**, nie am Kürzel, nie an einem Kopf, einer Abfrage oder einem Körperfeld: Agent ohne Benutzer — jeder Angemeldete mit Sitzung; abgebildeter Mensch ohne Benutzer — nur der Superadmin; Person mit aktivem oder gelöschtem Benutzer — niemand auf diesem Weg (auch der Superadmin nicht, auch nicht für sich selbst). Kein Key, auch nicht der des Superadmin.
2. **Eine Stillgelegte wird nie neu zuständig** — an keinem Eingang (heute `POST /api/aufgaben`; künftig I0106/I0193 über dieselbe Auflösung), auch nicht, wenn das Stilllegen zwischen Prüfung und Schreiben des Anlegens committet (RCSI).
3. **Stilllegen nimmt nichts weg**: Board, Karte, Aufgabe, Aufgabenfenster, Ereignisse und Personenliste zeigen die Stillgelegte unverändert; nur die Auswahl (Personensuche, Auflösung neuer Zuständiger) lässt sie aus.
4. **Ein Wechsel = genau eine geänderte Zeile `Person` + genau ein Ereignis per Id**, in einer Transaktion unter Zeilensperre; gleichzeitige Aufrufe ergeben genau ein Ereignis, nie 500/1205; gleicher Zielzustand ändert nichts und schreibt kein Ereignis.
5. **Das Kürzel im Pfad trifft binär genau eine Person** — kein Falten, kein Auffüllen, keine ähnlichen Zeichen, nie über die Id.
6. **Historie und Protokoll ohne Fremdtext**: Ereignis nur mit Ids, Art des Wechsels und Zeit; Protokoll nur `personId`, `art`, Ausgang — nie Name oder Kürzel.

## Akteure, Testwelt und Linien

| Kürzel | Wer |
|---|---|
| SA | Superadmin mit **Sitzung** (Person 1; nach #202 umbenennbar, z. B. `root`) — Kontrolle |
| SK | derselbe Superadmin mit **API-Key** |
| MI | `mi` (Person 2), Benutzer ohne Superadmin, `bearbeiten` auf „Entwicklung“ |
| MK | `mi` mit **API-Key** |
| JB | `jb` „Jonas Bauer“ (Person 5), Benutzer ohne Superadmin, nur `lesen` auf „Entwicklung“ |
| PW | Benutzer mit Passwortpflicht (`MussPasswortAendern`), auch als Superadmin |
| A0 | ohne Anmeldung |
| X | fremde Seite im Browser von SA oder MI (Herkunft, SameSite `Lax`) |

**Testwelt** (Ids so wählen, dass Id und Kürzel auseinanderfallen): Personen `sa` (1, Mensch, Superadmin), `mi` (2, Mensch, Benutzer), Agent `entw` „Entwickler“ (4, angelegt von `mi`), Agent `arch` (6), Agent `7` (8, Kürzel aus einer Ziffer), abgebildeter Mensch `hk` „Hanna Kurz“ (3, ohne Benutzer), `jb` (5, aktiver Benutzer), `tk` „Tom Klein“ (7, gelöschter Benutzer, damit stillgelegt). Board „Entwicklung“ mit „Login reparieren“ (zuständig `entw`, `hk`) und Ereignis `aufgabe.angelegt`. Datenbank mit Projekt-Kollation `Latin1_General_100_CI_AS_SC_UTF8` und `READ_COMMITTED_SNAPSHOT ON` (wie der Läufer sie setzt).

**L1** Unit (`Zustandsregel`) und Integration in-process gegen echten SQL Server mit Zählern (Abfragen je Aufruf, Zeilen in `Person`, Personenereignissen, `AufgabeZustaendige`, `Aufgabe`, Nummernkreis) und **Haken** zwischen Prüfung und Schreiben (deterministischer Wettlauf, nicht nur Threads). **L2** echtes Programm über den API-Treiber; Pfadvarianten mit **rohem** Request-Target (eigene Verbindung; `HttpClient`/`Uri` normalisieren). **B** Browser (Playwright, headless) mit `page.on('request')`-Zähler. **L3** Proxy: keiner im Projekt.

## Spalte „heute“

„geprobt“: gegen die eigene Wegwerf-Datenbank `srev134_probe` (lokale Instanz SQL Server 2025, Kollation `Latin1_General_100_CI_AS_SC_UTF8`, `READ_COMMITTED_SNAPSHOT ON`, Ausschnitt `Person`/`Benutzer`/`Aufgabe`/`AufgabeZustaendige` plus Ereignistabelle; danach entfernt; nie `kanbanE_Demo`). „am Code“: aus `265cf34`. Wichtigste Ergebnisse:

- **Stilllegen gegen Aufgabe anlegen (geprobt, zwei Verbindungen)**: Anlegen löst `entw` **mit** Filter `StillgelegtAm IS NULL`, aber **ohne Sperrhinweis** auf (wie heute `LiesPersonenZuKuerzeln`), Haken 3 s; Stilllegen committet in **8 ms** (nicht blockiert); Anlegen schreibt `AufgabeZustaendige` → **neue Zuständigkeit einer Stillgelegten** (W1 heute rot). Der Filter allein reicht unter RCSI nicht.
- Dieselbe Auflösung mit `WITH (HOLDLOCK)`: Stilllegen **wartet 2046 ms**, bis das Anlegen committet — die Zuständigkeit entstand vor dem Stilllegen (zulässige serielle Reihenfolge); umgekehrt (Stilllegen hält `UPDLOCK`, Anlegen liest mit `HOLDLOCK`) ist die Reihenfolge ebenfalls seriell. Keine Verklemmung in beiden Richtungen.
- **Zwei gleichzeitige Stilllegungen (geprobt)**: Lesen des Zustands ohne Sperre (RCSI), Haken 2 s, Ereignis abhängig vom gelesenen Zustand → **2 Ereignisse**; Lesen mit `WITH (UPDLOCK, HOLDLOCK)` → **1 Ereignis** (W2).
- **Kürzel im Pfad (geprobt)**: unter der Spaltenkollation treffen `ENTW`, `entw ` und `ｅｎｔｗ` (Vollbreite) die Person `entw`; unter `BIN2` trifft `entw ` weiter (Auffüllen), erst `BIN2` **und** `DATALENGTH` trennt alle drei; `entw`+U+200B und `entŵ` treffen in keiner Variante.
- Am Code: `PersonenRepository.LoeseKuerzelAufAsync` (einzige Auflösung neuer Zuständiger) filtert `StillgelegtAm` **nicht** — heute nimmt `POST /api/aufgaben` die stillgelegte Person des gelöschten Benutzers `tk` als Zuständige an (L4 heute rot); die Personensuche filtert bereits (`PersonenverzeichnisRepository.SucheKuerzelOderName`, B0411), die Liste nicht (gewollt); Lesewege (`BoardleseRepository`, `AufgabenleseRepository`) joinen `Person` ohne Zustandsfilter (Regression grün). `BenutzerRepository.Stilllegung.cs:19` vergleicht `p.Kuerzel = @Kuerzel` in der Spaltenkollation (nicht als Vorlage übernehmen). `Pfadfeld.Standard` schreibt alles unter `/api/personen/…` als Vorlage `/api/personen/{kuerzel}`. Herkunftsprüfung global für alle Methoden außer `GET`. Ohne `.AuchMitKey()` antwortet die Middleware einem Key mit 403 `anmeldung.sitzung-erforderlich`. `TR_Person_KuerzelFest` wirft nur bei geändertem Kürzel. Der Weg `PUT /api/personen/{kuerzel}/zustand` fehlt.

## Kontrollpaar (zuerst grün — beweist, dass die Proben messen)

| # | Variante | Akteur | Aufruf | erwartet | Linie |
|---|---|---|---|---|---|
| K1 | Agent stilllegen | MI | `PUT /api/personen/entw/zustand` `{"zustand":"stillgelegt"}` | 200 `{kuerzel,name,art,zustand:"stillgelegt"}` ohne Id; 1 Zeile `Person` geändert, 1 Ereignis `person.stillgelegt` (PersonId 4, BenutzerId von `mi`) | L1, L2 |
| K2 | Mensch durch den Superadmin | SA | dasselbe für `hk` | 200; `hk` stillgelegt; 1 Ereignis mit BenutzerId des SA | L1, L2 |
| K3 | Zurückholen | MI | `{"zustand":"aktiv"}` für `entw` | 200; 1 Ereignis `person.zurueckgeholt` | L1, L2 |
| K4 | Zuständig nach Zurückholen | MI | `POST /api/aufgaben` mit `["mi","entw"]` | 201 | L2 |

Jede Abweisungszeile prüft zusätzlich **Zustand unverändert**: `Person` (Zustand, Art, Kürzel, Name aller Zeilen), Personenereignisse, `AufgabeZustaendige`, `Aufgabe`, Nummernkreis — Zeilenzahl und Inhalt gleich.

## A — Recht, Reihenfolge, Ausweis (US-3, Kriterien „Recht und Grenzen“) — Schwerpunkt

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| A1 | Mensch ohne Superadmin, je Ziel und Zielzustand | MI, JB | `PUT …/{z}/zustand` mit `stillgelegt` **und** `aktiv` je für `z` ∈ {`hk` aktiv, `hk` stillgelegt (nach K2), `jb`, `tk`, `sa`, `mi` (selbst)} | je **403 `recht.fehlt`, byte-gleich** über alle `z` und beide Zielzustände (Status, Köpfe außer `Date`, Rumpf `{"fehler":"recht.fehlt"}`) — insbesondere **nicht** 200 „unverändert“ bei gleichem Zustand, **nicht** 409 bei Benutzer (Recht vor Zustand und vor Benutzerstand); nichts geschrieben | L1, L2 | Muss | Weg fehlt (rot) |
| A2 | Agent: jeder Angemeldete | MI, JB (nur `lesen` auf Boards) | `entw` stilllegen und zurückholen | 200 (R00054: jeder angemeldete Benutzer mit Sitzung; kein Board-Recht nötig) | L2 | Muss | rot |
| A3 | Person mit Benutzer: niemand | SA | `jb` stilllegen; `jb` mit `aktiv` (schon aktiv); `tk` zurückholen; `tk` mit `stillgelegt` (schon stillgelegt); `sa` (sich selbst) stilllegen; PW-Benutzer als Ziel | `jb`, `sa`, PW → **409 `person.hat-benutzer`** (auch bei gleichem Zustand, kein 200); `tk` → **409 `person.benutzer-geloescht`** in beiden Richtungen; nichts geschrieben, kein Ereignis | L1, L2 | Muss | rot |
| A4 | Key, auch des Superadmin | SK, MK | K1, K2 mit Key | 403 `anmeldung.sitzung-erforderlich` (Middleware, kein `.AuchMitKey()`), Abfragezähler 0; Abtasttest der Key-Wege (`.AuchMitKey()`-Liste) nennt den Weg **nicht** | L1, L2 | Muss | rot |
| A5 | Ohne Anmeldung, Passwortpflicht | A0, PW (auch PW = Superadmin) | K1 | 401 `anmeldung.erforderlich` bzw. 403 `passwort.wechsel-erforderlich`; kein `.AuchBeiPasswortpflicht()` | L2 | Muss | rot |
| A6 | Fremde Herkunft | X | Sitzung MI + `Origin: https://boese.example`, `Origin: null`, `Sec-Fetch-Site: cross-site` ohne `Origin`; Kontrolle ohne `Origin` → 200 | 403 `herkunft.unzulaessig`, nichts geschrieben | L2 | Muss (Regression, global) | global vorhanden |
| A7 | Kopf, Abfrage, Körper sind kein Recht | MI | an `hk`: `?superadmin=true`, `X-KanbanE-Wer: sa`, `X-Forwarded-User: sa`, Körper zusätzlich `"istSuperadmin":true` | 403 wie A1 (bzw. 400 `anfrage.ungueltig` für das Körperfeld — nie 200) | L2 | Muss | rot |
| A8 | Superadmin nie am Kürzel | SA | nach #202: SA heißt `root`; `root` stilllegt `hk`; MI ruft mit Kürzel `sa` im Körper/Kopf | `root` → 200; MI → 403; Mutant „Superadmin = Kürzel `sa`“ (Server **und** `personen.js`) → rot | L1, L2, B | Muss | — (nach #202) |
| A9 | Reihenfolge | A0, MK, MI, SA | `PUT …/HK%20/zustand` mit 1-MiB-Körper, falschem `Content-Type`, `{"zustand":"x"}`, `{"zustand":"stillgelegt","art":"agent"}` | Herkunft → Ausweis (401/403) → `Content-Type`/Größe (415/413) → Körper (400 `anfrage.ungueltig` / `zustand.ungueltig`) → Pfadkürzel/Person (404 `person.unbekannt`) → Recht (403) → Benutzerstand (409) → gleicher Zustand (200 ohne Schreiben) → Wechsel; Körperprüfung **ohne** Datenbankabfrage | L1, L2 | Muss | rot |
| A10 | 404 und 403 ohne Orakel | MI | `zz` (unbekannt), `ENTW`, `entw%20` gegen `hk` | 404 für jede nicht auflösbare Form **byte-gleich** zu `zz`; 403 für jeden Menschen byte-gleich (A1). Ein 404 vor 403 verrät nichts, was `GET /api/personen` (jeder Angemeldete, auch mit Key) nicht schon nennt — Entscheidung E1 | L2 | Muss | rot |
| A11 | Recht frisch je Aufruf | SA | Sitzung beendet bzw. Superadmin-Status in der Test-DB entzogen, dann K2 | 401/403 ohne Neuanmeldung (Sitzung je Anfrage gelesen) | L1 | Sollte | Sitzung je Anfrage gelesen (am Code) |
| A12 | Antwortköpfe und Rumpf | MI, SA | 200, 400, 403, 404, 409 | `Cache-Control: no-store`, `Content-Type: application/json`, `nosniff`; kein `Access-Control-Allow-*`; Fehlerrumpf nur `{"fehler":"<code>"}`, kein Echo von Pfad oder Körper; 200 ohne Id | L2 | Muss | global (am Code), Rumpf rot |
| A13 | Methode | MI | an `…/entw/zustand`: `GET`, `HEAD`, `POST`, `PATCH`, `DELETE`; `POST` mit `X-HTTP-Method-Override: PUT`; `GET …/zustand?zustand=stillgelegt`; `DELETE /api/personen/entw` | 405 bzw. 404, **nichts geschrieben**; kein `GET` schreibt (SameSite `Lax` sendet das Cookie bei Navigation von X, die Herkunftsprüfung lässt `GET` durch) | L2 roh | Muss | rot |

## P — Kürzel im Pfad (B0641, B0643)

Kestrel (geprobt in #108, nicht wiederholt): `%2F` bleibt kodiert, alles andere wird **einmal** dekodiert; Punktsegmente werden vor dem Routing aufgelöst; Route ohne Groß/Klein; `%00` → 400 von Kestrel.

| # | Variante | Akteur | Rohes Request-Target (nach `/api/personen/`) | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| P1 | Groß/Klein | MI | `ENTW/zustand`, `Entw/zustand`, `%45ntw/zustand` | **404 `person.unbekannt`**, nie Person 4 — binär, **keine Faltung** (`Zielkuerzel` der Benutzerverwaltung nicht wiederverwenden) | L1, L2 roh | Muss | Spaltenkollation trifft `ENTW` (geprobt) |
| P2 | Leerraum, Steuerzeichen | MI | `entw%20/…`, `%20entw/…`, `entw+/…`, `entw%09/…`, `entw%0A/…`, `entw%C2%A0/…`, `entw%E2%80%8B/…`, `entw%00/…` | 404 (bzw. 400 von Kestrel bei `%00`); Form `\A[a-z0-9]{1,8}\z` **vor** der Abfrage (Zähler 0), kein `Trim()`; SQL vergleicht `BIN2` **und** `DATALENGTH` | L1, L2 roh | Muss | `entw ` trifft unter `BIN2` (geprobt) |
| P3 | Ähnliche Zeichen | MI | `%EF%BD%85%EF%BD%8E%EF%BD%94%EF%BD%97` (Vollbreite), `%D0%B5ntw` (kyrillisch е), `entw%CC%82` | 404, nie Person 4 | L1, L2 roh | Muss | Spaltenkollation trifft Vollbreite (geprobt) |
| P4 | Doppelt kodiert, Schrägstrich | MI | `ent%2577/…`, `entw%2F/…`, `entw%2Fzustand`, `%2e%2e/…` | 404, kein zweites Dekodieren | L2 roh | Muss | — |
| P5 | Punktsegmente | MI | `zz/../entw/zustand`, `hk/../entw/zustand` | Wirkung genau auf die Person der **aufgelösten** Route; Recht und Wechsel aus **derselben** Routenzerlegung (nie Kürzel aus dem rohen Target): `hk/../entw` legt `entw` still, nie `hk` | L2 roh | Sollte | — |
| P6 | Länge, leer | MI | 8 Zeichen (vorhanden), 9 Zeichen, 1 000 Zeichen, `//zustand`, `/zustand/` mit abschließendem Schrägstrich | 200/404/404/404; kein 500; keine Abfrage für ungültige Form | L1, L2 | Muss | — |
| P7 | Ziffern-Kürzel und Id | MI | `7/zustand` (Person 8), `8/zustand` (es gibt keine Person mit Kürzel `8`), `4/zustand` | `7` → Person 8; `8`, `4` → 404, nie Auflösung über die Id | L1, L2 | Muss | — |
| P8 | Wegname als Kürzel | MI | Agent mit Kürzel `suche`, `zustand`; `PUT /api/personen/suche/zustand`; `PUT /api/personen-suche/zustand` | nur der benannte Agent; `personen-suche/…` 404/405, nichts geschrieben | L2 | Sollte | — |
| P9 | Abgelöstes Kürzel (nach #202) | SA, MI | `entw` → `entx` gewechselt, dann `PUT …/entw/zustand` | 404 wie unbekannt, nie umgeleitet; `entx` gelingt | L2 | Muss (sobald #202 gemergt) | — |

## K — Körper (B0640, B0643)

| # | Variante | Akteur | Körper | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| K5 | Zielzustand | MI | `zustand` ∈ {`"Stillgelegt"`, `"STILLGELEGT"`, `"stillgelegt "`, `"inaktiv"`, `"geloescht"`, `""`, `null`, `1`, `true`, `["stillgelegt"]`, `{}`} | 400 `zustand.ungueltig` bzw. `anfrage.ungueltig` (Typ), nichts geschrieben, keine Personenabfrage | L1, L2 | Muss | rot |
| K6 | Massenzuweisung (Kriterium) | MI, SA | zusätzlich `"art":"human"` / `"art":"agent"`, `"kuerzel":"x"`, `"name":"X"`, `"personId":1`, `"stillgelegtAm":"2000-01-01"` | 400 `anfrage.ungueltig`; Art, Kürzel, Name, Zeitstempel keiner Person geändert | L1, L2 | Muss | rot |
| K7 | Doppelter Schlüssel | MI | `{"zustand":"aktiv","zustand":"stillgelegt"}` | 400 (genau ein Feld; `JsonDocument` lässt Dubletten zu, deshalb Felder zählen wie `Personenendpunkt.LiesRohangaben`) — nie „geprüft das eine, geschrieben das andere“ | L1, L2 | Muss | — |
| K8 | Form und Größe | MI | ohne Körper, `[]`, kein JSON, `text/plain`, 1 MiB, 16 KiB + 1 | 400 / 415 / 413 (`Jsonanfrage` 16 KiB) | L2 | Muss (Regression) | `Jsonanfrage` vorhanden |

## W — Wettläufe (B0641, B0642, B0645) — Schwerpunkt

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| W1 | **Stilllegen gegen neue Zuständigkeit** | MI ×2 | Haken in `AufgabeAnlegen` zwischen Auflösung der Zuständigen und `INSERT AufgabeZustaendige`; währenddessen `entw` stilllegen | **seriell**: entweder Aufgabe 201 **und** das Stilllegen committet erst danach (wartet auf die Sperre), oder Stilllegen zuerst **und** Anlegen 400 `zustaendige.stillgelegt`; **nie** eine Zuständigkeit, deren Transaktion nach dem Stilllegen committet; nie 500/1205; 20 Wiederholungen mit wechselnder Seite; Positivkontrolle ohne Haken | L1 (Haken, echte DB, RCSI) | Muss | **geprobt rot** (Auflösung ohne Sperre: Stilllegen nach 8 ms, Zuständigkeit danach geschrieben); mit `HOLDLOCK` grün — Entscheidung E2 |
| W2 | Zwei gleichzeitige Wechsel | MI ×20 | 20 × `entw` stilllegen; 10 × stilllegen und 10 × zurückholen gemischt | 20 × 200, **genau 1** Ereignis; gemischt: Zahl der Ereignisse = Zahl der tatsächlichen Wechsel, letzter Ereigniswert = Endzustand; nie 500/1205 | L1 (Haken), L2 | Muss | **geprobt**: ohne Sperre 2 Ereignisse, mit `UPDLOCK` 1 |
| W3 | Stilllegen gegen Benutzer löschen | SA ×2 | Haken nach dem Lesen der Person im Zustandsweg; währenddessen `DELETE /api/benutzer/jb` (sperrt `Person` und `Benutzer` mit `UPDLOCK`); Gegenrichtung ebenso | Zustandsweg 409 (`hat-benutzer` oder `benutzer-geloescht`), **kein** Personenereignis für `jb`; Löschen 200; nie 500/1205 (Sperrreihenfolge: zuerst `Person`) | L1 (Haken) | Muss | — |
| W4 | Zurückholen gegen Löschen | SA ×2 | Haken im Zurückholen von `jb` bzw. `tk`, währenddessen Löschen von `jb` | nie eine **aktive Person mit gelöschtem Benutzer** (Invariante nach jedem Lauf: `SELECT COUNT(*) FROM dbo.Person p JOIN dbo.Benutzer b ON b.PersonId = p.Id WHERE b.GeloeschtAm IS NOT NULL AND p.StillgelegtAm IS NULL` = 0) | L1 (Haken) | Muss | — |
| W5 | Benutzer anlegen gegen Stilllegen | SA, MI | Allquantor: jeder `INSERT INTO dbo.Benutzer` legt seine Person **in derselben Transaktion neu an** (Abtastung `LegePersonUndBenutzerAnAsync`, Superadmin-Einrichtung) — kein Weg hängt einen Benutzer an eine bestehende Person | Abtasttest grün; ein künftiger Weg „Benutzer zu bestehender Person“ macht ihn rot (dann gilt W3 auch für diesen Weg) | L1 | Sollte | am Code: nur Neuanlage |
| W6 | Kürzelwechsel gegen Stilllegen (nach #202) | SA, MI | Haken im Stilllegen nach der Auflösung von `entw`; währenddessen `entw` → `entx` | Stilllegen wirkt auf Person 4 (per Id gesperrt) oder 404 — nie auf eine andere Person, nie 500 | L1 (Haken) | Sollte | — |
| W7 | Veraltete Oberfläche | MI (B) | Dialog „Neue Aufgabe“ mit `entw` aus der Suche geöffnet; in zweitem Fenster `entw` stilllegen; anlegen | 400 `zustaendige.stillgelegt` mit Meldung am Feld (Wortlaut PO #134), Titel und Zuständige bleiben | B | Muss (Kriterium) | rot |

## L — Lesewege und Auswahl (B0644, B0645; US-1, US-2)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| L1 | Lesewege vollständig | MI, JB | nach K1: Board „Entwicklung“, Karte, `GET` Aufgabe, Aufgabenfenster, Ereignisse von „Login reparieren“, Personenliste (Seite, Zählung) | `entw` überall unverändert genannt; Liste mit `zustand: "stillgelegt"` an seinem Platz nach Name, `gesamt` unverändert; Positivkontrolle: dieselben Aufrufe vor K1 liefern byte-gleich (bis auf `zustand`) | L1, L2 | Muss | Lesewege ohne Filter (am Code) |
| L2 | Abtasttest „Zustand nur in der Auswahl“ | DEV | jede SQL über `dbo.Person` im Quelltext | **Auswahl** (Personensuche, Auflösung neuer Zuständiger) schließt Stillgelegte aus bzw. liefert sie als eigene Liste; **Lesewege** (Board, Aufgabe, Ereignisse, Liste, Anzeige der Handelnden) tragen **keinen** Filter auf `StillgelegtAm`; jede Fundstelle steht in einer der beiden Listen; Positivkontrolle ≥ n Fundstellen; Mutant „Filter in `BoardleseRepository`“ → rot | L1 | Muss | — |
| L3 | Suche ohne Stillgelegte, Abtastung | MI, MK | 25 Personen mit „ent“ im Namen, 5 stillgelegt; `GET /api/personen-suche?q=ent` | 20 Treffer ohne Stillgelegten, `mehr` falsch (Filter in der Abfrage, **vor** `TOP`; Mutant „Filter in C# nach `TOP`“ → `mehr` wahr, rot); nach Zurückholen wieder gefunden | L1, L2 | Muss (Kriterium) | Filter vorhanden (Regression) |
| L4 | Auflösung neuer Zuständiger | MI | `POST /api/aufgaben` mit `["mi","entw"]` (stillgelegt), `["mi","tk"]` (gelöschter Benutzer), `["entw","hk"]` (beide stillgelegt), `["zz","entw"]`, `["entw","entw"]` | 400 `zustaendige.stillgelegt` mit `["entw"]`, `["tk"]`, `["entw","hk"]` (Eingabereihenfolge, ohne Dublette); `zz` → `zustaendige.unbekannt` (unbekannt vor stillgelegt); keine Aufgabe, **keine Nummer verbraucht**, kein Ereignis | L1, L2 | Muss | **rot** (am Code: `LoeseKuerzelAufAsync` ohne Zustandsfilter, `tk` wird heute zuständig) |
| L5 | Abweisung erst nach Board-Recht | JB (nur `lesen`), MI ohne Sicht auf „Geheim“ | `POST /api/aufgaben` mit `["entw"]` auf „Entwicklung“ bzw. „Geheim“ | 403 `recht.fehlt` bzw. 404 `board.nicht-gefunden` — **vor** der Auflösung (Zähler 0 auf `Person`), nie `zustaendige.stillgelegt` | L1, L2 | Muss (Regression) | Reihenfolge vorhanden (am Code) |
| L6 | Antwort nennt nur Kürzel | MI | L4 | Rumpf `{"fehler":"zustaendige.stillgelegt","kuerzel":[…]}` — nur die gesendeten, formgeprüften Kürzel, kein Name, keine Id, kein Zustand anderer Personen | L2 | Muss | rot |
| L7 | Bestehende Zuständigkeit bleibt | MI | Aufgabe „Login reparieren“ (zuständig `entw`) nach K1 ändern: Titel, Labels, Fälligkeit, Spalte (I0101/I0062) | 200; `entw` bleibt zuständig (kein Ändern-Weg prüft oder entfernt Stillgelegte) | L2 | Muss (Kriterium „bleiben unverändert“) | — |

## H — Historie und Protokoll (B0641, B0642)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| H1 | Ereignis per Id | MI | K1, K3 | je **eine** Zeile mit `PersonId`, Art (`stillgelegt`/`zurueckgeholt`), Zeit, `BenutzerId` — **kein** Kürzel, **kein** Name in irgendeiner Spalte oder einem JSON-Wert (Probe sucht `entw` und „Entwickler“); Abtasttest „Verweise per Id“ (I0196/ADR-0049) bleibt grün | L1 | Muss | — |
| H2 | Unveränderlich | OP | `UPDATE`/`DELETE` auf die Ereignistabelle | 50001 wie `TR_BenutzerEreignis_Unveraenderlich`; Hash über alle Historientabellen vor/nach K1–K3: alte Zeilen gleich, nur neue | L1 | Muss | — |
| H3 | Unverändert ohne Spur | MI | `entw` zweimal stilllegen; `hk` als MI (403); `jb` als SA (409) | 0 zusätzliche Ereignisse (gezählt) | L1 | Muss | — |
| H4 | Protokoll ohne Fremdtext | MI, SA | Person mit Name `Marke134-<img src=x onerror="window.__x=1">` und Kürzel `mk134`; Ausgänge 200, 400, 403, 404, 409 | Protokoll nennt `personId`, `art`, `grund`, `benutzerId` — **nie** Name oder Kürzel (Pfad als Vorlage `/api/personen/{kuerzel}`); Positivkontrolle: Marke steht in der Datenbank | L2 (Protokolldatei) | Muss | Pfad als Vorlage (am Code) |
| H5 | Löschweg unverändert | SA | `DELETE /api/benutzer/jb` | `benutzer.geloescht` wie bisher, **kein** Personenereignis (R00054 Bauhinweis); `GeloeschtFilterSqlTests` mit der neuen Sperrlesung als Ausnahme mit Grund („liest Gelöschte, um 409 `person.benutzer-geloescht` zu melden“) — nie als stiller Treffer | L1 | Muss | — |

## O — Oberfläche (B0646, B0645)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| O1 | Zeilenaktion nur mit Recht | MI, SA (B) | Seite „Personen“, alle Zeilen beider Seiten abtasten | MI: Aktion nur bei Agenten; SA: Agenten und abgebildete Menschen; niemand bei Personen mit Benutzer (aktiv, gelöscht, Passwortpflicht); Superadmin aus `GET /api/wer`, nie aus dem Kürzel; Anfragezähler `PUT` 0 beim Öffnen | B | Muss | rot |
| O2 | Fremdtext | SA (B) | Name `<img src=x onerror="window.__x=1">` in Zeile, Rückfrage „… stilllegen?“, Statuszeile, 409-Hinweis; Feldmeldung mit Kürzeln aus der 400-Antwort | nur `textContent`; `window.__x` undefiniert | B | Muss | — |
| O3 | Pfadbau | SA (B) | Personenliste per Route-Fälschung mit Kürzel `"../benutzer/jb"`, `"a?b"`, `"%2e%2e"` | genau eine Anfrage an `/api/personen/<encodeURIComponent(kuerzel)>/zustand`; nie ein anderer Pfad | B | Sollte | — |
| O4 | Abbrechen, Esc, Doppelklick | MI (B) | Rückfrage mit Abbrechen und Esc schließen; „Stilllegen“ bestätigen mit Doppelklick bei 2 s verzögertem Server | `PUT`-Zähler 0 bzw. genau 1; späte Antwort überschreibt keinen neueren Zustand | B | Muss (Kriterium) | — |

## Mutanten-Vorschläge (je einzeln, Suite muss rot werden; danach `git checkout HEAD -- <pfad>` + `touch`, erzwungener Neubau)

| Wächter | Mutant | fängt |
|---|---|---|
| Recht | Prüfung „Mensch nur Superadmin“ entfernt; Recht nach dem Zustand („unverändert“ vor Recht); Recht nach Benutzerstand; Superadmin am Kürzel `sa`; `.AuchMitKey()` am Weg; `.AuchBeiPasswortpflicht()` | A1, A3, A4, A5, A8 |
| Benutzerstand | Benutzer gelöscht wie „keiner“ behandelt; Superadmin darf Person mit Benutzer | A3, W4 |
| Pfad | Vergleich in Spaltenkollation; `BIN2` ohne `DATALENGTH`; `Trim()`/`ToLowerInvariant()` am Pfad; Auflösung über die Id | P1, P2, P3, P7 |
| Körper | `art` erlaubt und übernommen; Groß/Klein des Zustands gefaltet; erstes statt einziges Feld gelesen | K5, K6, K7 |
| Sperre | `UPDLOCK` aus der Zustandslesung; Ereignis unabhängig von „1 Zeile geändert“; Auflösung neuer Zuständiger ohne Sperrhinweis | W1, W2 |
| Auswahl | Zustandsfilter aus der Auflösung entfernt; Filter in der Suche nach `TOP` in C#; Filter zusätzlich in einem Leseweg | L4, L3, L1/L2 |
| Antwort | 400 nennt nur das erste Kürzel; Name statt Kürzel | L4, L6 |
| Historie | Ereigniswert mit Kürzel/Name; Ereignis auch bei „unverändert“ | H1, H3 |
| Oberfläche | `innerHTML` für Name; Aktion für alle Zeilen; kein Sperren beim Senden | O1, O2, O4 |

## Entscheidungen (mit Empfehlung)

- **E1 — 404 vor 403.** Das Recht hängt an der Art der Person; ohne Lesen der Person gibt es keine Rechtefrage. **Empfehlung: Reihenfolge wie A9** (404 vor 403). Kein Orakel: Existenz, Art, „mit Benutzer“ und Zustand jeder Person nennt `GET /api/personen` jedem Angemeldeten (auch mit Key). Gefordert bleibt nur, dass 404 über alle nicht auflösbaren Formen und 403 über alle Menschen byte-gleich sind (A1, A10). *Zur Kenntnis an den entwickler.*
- **E2 — Sperre in der Auflösung neuer Zuständiger.** Geprobt: der Zustandsfilter allein verliert W1 unter RCSI. **Empfehlung: `LiesPersonenZuKuerzeln` liest `dbo.Person WITH (HOLDLOCK)`** (sperrende Lesung, gemeinsame Sperren — gleichzeitige Anlegen blockieren sich nicht gegenseitig, nur das Stilllegen wartet) und liefert Stillgelegte als eigene Liste (eine Abfrage, R00054). Kein `UPDLOCK` dort (würde gleichzeitige Anlegen mit demselben Zuständigen serialisieren). Ein Auslöser auf `AufgabeZustaendige` liest unter RCSI ebenfalls Versionen und ersetzt die Sperre nicht. Die Wahl liegt beim entwickler; jede Lösung muss W1 mit Haken bestehen.
- **E3 — Zustandslesung.** `SperreNachKuerzel` mit `UPDLOCK, ROWLOCK` auf `dbo.Person` (B0641); den Benutzerstand im selben Statement lesen. Ereignis **nur**, wenn `StilllegenAsync`/`ZurueckholenAsync` genau eine Zeile geändert hat (doppelte Absicherung zu W2).
- **E4 — Unmögliche Zellen der Regel.** Agent mit Benutzer gibt es heute nicht (W5). **Empfehlung**: die `Zustandsregel` deckt das Kreuzprodukt vollständig ab; jede Zelle „Person mit Benutzer“ ergibt nie `Gesetzt` (fail-closed), für Nicht-Superadmins bei Menschen `recht.fehlt`, bei Agenten mit Benutzer `person.hat-benutzer`.
- **E5 — Invariante in der Datenbank (Sollte).** Ein `AFTER UPDATE`-Auslöser auf `dbo.Person`, der `StillgelegtAm = NULL` für die Person eines gelöschten Benutzers mit `THROW` abweist, sichert W4 auch gegen künftige Schreibwege. Hält nichts auf.
- **E6 — Mutwilliges Stilllegen aller Agenten** durch einen Angemeldeten ist gewollt erlaubt (R00054, PO); Schutz ist die Spur (H1) und das Zurückholen. Eine Rate je Sitzung ist I0047; keine Karte daraus.

## Nicht abgedeckt

- **L3 Proxy**: keiner im Projekt.
- **`X-KanbanE-Wer` eines stillgelegten Agenten** (403 `wer.stillgelegt`): I0032, nicht gebaut; A7 prüft nur, dass der Kopf kein Recht verleiht.
- **Stilllegen mit API-Key**: I0031 (Notiz dort); bis dahin A4.
- **Zeiten Stillgelegter, laufende Timer**: Zeiterfassung nicht gebaut (I0114).
- **Lesen der Personenereignisse**: kein Leseweg in I0134.
- **Demo-Instanz**: nicht geprobt (Auftrag).

## Quellen

R00054 (Kriterien, Technische Überlegungen); WBS `Dokumentation/Planung/kanbane.md` I0134, B0640–B0647; `AI-Team/po-entscheidungen.md` Z. 143–146; Berichte `134-planer-1`, `134-planer-2`, `134-product-owner-1`; Angriffsmatrix-I0019-I0021 (I1–I15), Angriffsmatrix-I0199 (`karte/202` @ `43bf4f7`: A, P, F4, E2); Code `265cf34`: `Personen/PersonenRepository.cs` (`LiesPersonenZuKuerzeln`, `StilllegenAsync`), `Personen/Verzeichnis/PersonenverzeichnisRepository.cs`, `Aufgaben/AufgabeAnlegen.cs`, `Aufgaben/Aufgabeneingabepruefung.cs`, `Aufgaben/AufgabenRepository.cs`, `Benutzer/BenutzerRepository.cs`, `Benutzer/BenutzerRepository.Stilllegung.cs:19`, `Benutzer/AngemeldeterBenutzer.cs`, `Migrationen/0004_person.sql` (`TR_Person_KuerzelFest`), `0008_benutzer_ereignis.sql`, `0016_benutzer_geloescht_person_stillgelegt.sql`, `KanbanE.Web/Personen/Personenendpunkt.cs`, `KanbanE.Web/Aufgaben/Aufgabenendpunkt.cs`, `KanbanE.Web/Anmeldung/Herkunftspruefung.cs`, `StrengeHerkunft.cs`, `KanbanE.Web/Protokoll/Pfadfeld.cs`, `KanbanE.BL.Tests/Architektur/GeloeschtFilterSqlTests.cs`; OWASP ASVS 4.0.3 V4.1/V4.2 (Zugriff), V5.1 (Eingabe), V7.1 (Protokollinhalt), V11.1.6 (Nebenläufigkeit); CWE-367 (TOCTOU), CWE-178, CWE-1289, CWE-915 (Massenzuweisung), CWE-203 (Orakel).
