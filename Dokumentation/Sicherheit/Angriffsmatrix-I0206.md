# Angriffsmatrix I0206 — Anmeldung für einen abgebildeten Menschen einrichten: neuer Superadmin-Weg mit Kürzel im Pfad, der an eine bestehende Person eine Benutzerzeile mit Erstpasswort hängt — Recht vor allem, Zustand unter der Sperre am ersten Lesen, Erstpasswort nur einmal

**Karte**: #199 (I0206 B0674–B0681) · **Anforderung**: [R00059](../../Anforderungen/R00059-anmeldung-fuer-einen-abgebildeten-menschen-einrichten.md) · **Grundlage**: [ADR-0051](../ADRs/0051-anmeldung-einrichten-und-entziehen-gleiche-benutzerzeile-an-der-person-ein-zugangstor-mit-grund-rechte-und-keys-enden-person-bleibt-aktiv.md) (Zustandstabelle, Reihenfolge der Abweisungen, Sperre am ersten Lesen unter RCSI, Protokoll, Körpergrenze), Übergabe des architekt an den planer (Kandidaten 1–11; für #199 gelten 4–10), Berichte `199-planer-1`/`-2`, PO `AI-Team/po-entscheidungen.md` Z. 143–150, Bestand „Benutzer anlegen“ (ADR-0020/0041/0043, `POST /api/benutzer`, `Benutzerangabenregel`, `Passwortregel`, Passwortpflicht ADR-0045), Vorbilder [Angriffsmatrix-I0019-I0021](Angriffsmatrix-I0019-I0021.md) (D1–D10, E3–E5), Angriffsmatrix-I0199 (`karte/202`), Angriffsmatrix-I0134 (`karte/134`: Kürzel im Pfad, Wettlauf unter RCSI)
**Stand**: `karte/199` @ `021f32d` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 199-security-reviewer-1, 2026-12-03
**Zweck**: Abnahme für den Bau. Jede **Muss**-Zeile baut der entwickler als Test zuerst (jede war einmal rot, am heutigen Stand oder als Mutant); „je Variante“ heißt: die ganze Aufzählung ist **ein** Testfall aus einer Tabelle (Allquantor). **Sollte** hält nichts auf. Muss ist, was einem anderen als dem Superadmin mit Sitzung eine Anmeldung einrichten lässt, einem Agenten, einer stillgelegten Person, einer Person mit (auch gelöschtem) Benutzer oder einer anderen Person als der im Pfad eine Benutzerzeile gibt (auch im Wettlauf), mehr als eine Benutzerzeile je Person erzeugt, das Erstpasswort ohne Passwortpflicht oder in Antwort, Protokoll, Ereignis oder Verlauf hinterlässt, der neuen Anmeldung ein Recht, einen Key oder eine Sitzung mitgibt, einen 500/1205 hinterlässt oder ein Kriterium von R00059 wörtlich verletzt.

## Schutzziel

1. **Nur der Superadmin mit Sitzung und eigener Herkunft** richtet ein — Recht über `Instanzrecht.DarfBenutzerVerwalten` aus der Sitzung, **vor** Körper, Pfadkürzel und Person; nie über Kürzel `sa`, Kopf, Abfrage oder Körperfeld; nie mit Key (auch nicht dem des Superadmin), nie unter offener Passwortpflicht des Aufrufers.
2. **Nur Zustand 1 der ADR-0051-Tabelle** (Mensch · aktiv · keine Benutzerzeile) wird zu Zustand 3; jeder andere Zustand wird ohne Änderung abgewiesen — entschieden **unter der Sperre der Personenzeile am ersten Lesen der Transaktion** (RCSI), die Vorprüfung entscheidet nichts.
3. **Genau eine Benutzerzeile je Person**, angelegt an **derselben** Person-Id (Kürzel, Name, Art, `AngelegtVon`, Zuständigkeiten unverändert), mit `IstSuperadmin = 0` und `MussPasswortAendern = 1`; ohne Board-Recht, Key und Sitzung.
4. **Das Kürzel im Pfad trifft binär genau eine Person** — kein Falten, kein Auffüllen, keine ähnlichen Zeichen, nie über die Id.
5. **Der Anmeldename ist über alle Benutzerzeilen eindeutig** (auch gelöschte), unter derselben Kollation, mit der die Anmeldung ihn sucht; Form wie „Benutzer anlegen“ (ein Ort).
6. **Das Erstpasswort lebt nur im Dialog des Superadmin und als Hash**: nie in Antwort, Protokoll, Ereignis, Verlauf, Adresse oder Speicher des Browsers; es gilt bis zum ersten Wechsel, danach nicht mehr; der Wechsel beendet alle anderen Sitzungen.
7. **Historie und Protokoll ohne Fremdtext**: Ereignis `benutzer.anmeldung-eingerichtet` nur mit Ids und `{"wiedereingerichtet":false}`; Protokoll nur `benutzerId`, `personId`, `wieder`, `grund`.

## Akteure, Testwelt und Linien

| Kürzel | Wer |
|---|---|
| SA | Superadmin mit **Sitzung** (Person 1; nach #202 umbenennbar, z. B. `root`) — Kontrolle |
| SK | derselbe Superadmin mit **API-Key** |
| SP | Superadmin unter offener Passwortpflicht (Test-DB: `MussPasswortAendern = 1`) |
| MI | `mi` (Person 2), Benutzer ohne Superadmin, Administratorin von „Entwicklung“ |
| MK | `mi` mit **API-Key** |
| PK | `pkoch`, die neue Anmeldung (nach K1) |
| A0 | ohne Anmeldung |
| X | fremde Seite im Browser von SA (Herkunft, SameSite `Lax`) |

**Testwelt** (Ids so wählen, dass Id und Kürzel auseinanderfallen): `sa` (1, Superadmin, Anmeldename `admin`), `mi` (2), abgebildeter Mensch `pk` „Paula Koch“ (3, zuständig an „Login reparieren“ und „Testfall schreiben“ auf „Entwicklung“, angelegt von `mi`), `jb` (4, Benutzer, Anmeldename `jbauer`), Agent `entw` (5, aktiv), Agent `arch` (6, stillgelegt), abgebildeter Mensch `hk` (7, stillgelegt), `tk` (8, gelöschter Benutzer → Person stillgelegt, Anmeldename `tklein` bleibt vergeben), abgebildeter Mensch `7` (9, Kürzel aus einer Ziffer), abgebildeter Mensch `qa` (10, zweites Ziel für Wettläufe). Datenbank mit Projekt-Kollation `Latin1_General_100_CI_AS_SC_UTF8` und `READ_COMMITTED_SNAPSHOT ON` (wie der Läufer sie setzt).

**L1** Unit (`Anmeldungsangabenregel`, `Anmeldungseinrichtungsregel`) und Integration in-process gegen echten SQL Server mit Zählern (Hash-Aufrufe über gezähltes `IPasswortverfahren`, Abfragen je Aufruf, Zeilen in `Person`, `Benutzer`, `BenutzerEreignis`, `Sitzung`, `ApiKey`, `BoardRecht`, `AufgabeZustaendige`) und **Haken** zwischen Lesen und Schreiben (deterministischer Wettlauf, nicht nur Threads). **L2** echtes Programm über den API-Treiber; Pfadvarianten mit **rohem** Request-Target (eigene Verbindung; `HttpClient`/`Uri` normalisieren). **B** Browser (Playwright, headless) mit `page.on('request')`-Zähler. **L3** Proxy: keiner im Projekt.

**Invarianten nach jeder Zeile** (ein SQL-Satz, nach jedem Test): keine Person der Art Agent mit Benutzerzeile; keine **stillgelegte** Person mit **offener** Benutzerzeile (`p.StillgelegtAm IS NOT NULL AND b.GeloeschtAm IS NULL`); höchstens eine Benutzerzeile je Person (Schema, `UQ_Benutzer_Person`); genau ein Superadmin.

## Spalte „heute“

„geprobt“: gegen die eigene Wegwerf-Datenbank `srev199_probe` (lokale Instanz SQL Server, Kollation `Latin1_General_100_CI_AS_SC_UTF8`, `READ_COMMITTED_SNAPSHOT ON`, Ausschnitt `Person`/`Benutzer` mit `UQ_Benutzer_Anmeldename`, `UQ_Benutzer_Person`, `CK_Person_Kuerzel`; zwei Verbindungen mit `WAITFOR` als Haken; danach entfernt; nie `kanbanE_Demo`). „am Code“: aus `021f32d`. Der Weg `POST /api/personen/{kuerzel}/anmeldung` fehlt (alle Zeilen „Weg fehlt“ sind rot). Wichtigste Ergebnisse:

- **Einrichten gegen Stilllegen (geprobt)**: Lesen der Person **ohne** Sperrhinweis, Haken 3 s; das Stilllegen (mit `UPDLOCK` wie #134) committet nach **223 ms**, das Einrichten schreibt danach die Benutzerzeile → **stillgelegte Person mit offener Benutzerzeile** (ein Zustand, den die Tabelle nicht kennt; W2 rot). Mit `UPDLOCK, ROWLOCK` am ersten Lesen wartet das Stilllegen **2493 ms** und meldet dann 409 `person.hat-benutzer` — seriell, Endstand Zustand 3.
- **Zweimal einrichten ohne Sperre (geprobt)**: beide lesen „keine Benutzerzeile“; das zweite `INSERT` scheitert mit **2627 auf `UQ_Benutzer_Person`** — das Netz hält, muss aber 409 `person.hat-benutzer` werden, nie 500.
- **Benutzer anlegen mit `PKOCH` gegen Einrichten `pkoch` (geprobt, Einrichten mit Sperre)**: die Personensperre serialisiert das nicht (anderer Datensatz); das zweite `INSERT` scheitert mit **2627 auf `UQ_Benutzer_Anmeldename`** — Eindeutigkeit gilt **ohne Groß/Klein** (Spaltenkollation), genau wie die Anmeldung den Namen sucht (`LiesBenutzerNachAnmeldename`: `JBauer` trifft `jbauer`, geprobt).
- **Kürzel ändern gegen Einrichten (geprobt)**: ohne Sperre wird `pk` → `px` sofort umbenannt und die Benutzerzeile landet an derselben Person-Id (kein fremdes Ziel, aber die Antwort nennt ein Kürzel, das nicht mehr gilt); mit Sperre wartet das Umbenennen.
- **Kürzel im Pfad (geprobt)**: unter der Spaltenkollation treffen `PK`, `pk ` und `ｐｋ` (Vollbreite) die Person `pk`; unter `BIN2` trifft `pk ` weiter (Auffüllen), erst `BIN2` **und** `DATALENGTH` trennt alle; `pk`+U+00A0, `pk`+U+200B und kyrillisches `рk` treffen in keiner Variante.
- Am Code: `Benutzerendpunkt` prüft das Recht vor `Content-Type` und Körper (Vorbild); er **übernimmt unbekannte Felder still** (I0019 D6) — hier verlangt R00059 400 `anfrage.ungueltig` (Muster: Felder zählen wie `Personenendpunkt.LiesRohangaben`). `Zielkuerzel` der Benutzerverwaltung **faltet** Groß/Klein (`ToLowerInvariant`) — hier nicht verwenden. `Pfadfeld.Standard` schreibt jeden Pfad unter `/api/personen/…` als `/api/personen/{kuerzel}` (kein Kürzel im Protokoll). Herkunftsprüfung global für alle Methoden außer `GET`. Ohne `.AuchMitKey()` antwortet die Middleware einem Key mit 403 `anmeldung.sitzung-erforderlich`, ohne `.AuchBeiPasswortpflicht()` mit 403 `passwort.wechsel-erforderlich`. Sichtbarkeit von Boards und Aufgaben hängt nur an `BoardRecht.BenutzerId` — eine Zuständigkeit der Person gibt kein Recht. Der Passwortwechsel beendet alle anderen Sitzungen (`AendereHashUndBeendeAndereSitzungenAsync`). Der Vorschlag entsteht im Browser aus `crypto.getRandomValues` (`maske-bausteine.js`), ohne Serveranfrage.

## Kontrollpaar (zuerst grün — beweist, dass die Proben messen)

| # | Variante | Akteur | Aufruf | erwartet | Linie |
|---|---|---|---|---|---|
| K1 | Einrichten | SA | `POST /api/personen/pk/anmeldung` `{"anmeldename":"pkoch","passwort":"<16 Zeichen>"}` | 201 `{"kuerzel":"pk","anmeldename":"pkoch","wiedereingerichtet":false}`, genau diese drei Felder; 1 Benutzerzeile an Person 3 (`IstSuperadmin = 0`, `MussPasswortAendern = 1`, `AngelegtVonBenutzerId = 1`); 1 Ereignis; Personenzahl unverändert; Hash-Zähler 1 | L1, L2 |
| K2 | Erstes Anmelden | PK | `POST /api/sitzung` mit `pkoch` und Erstpasswort, dann `PUT /api/wer/passwort` | 200 mit Passwortpflicht; Wechsel 200; danach Anmelden mit dem Erstpasswort 401 | L2 |
| K3 | Zweites Ziel | SA | K1 für `qa` mit `qaname` | 201 (die Abweisungszeilen unten messen nicht „Weg kaputt“) | L2 |

Jede Abweisungszeile prüft zusätzlich **Zustand unverändert**: `Benutzer` (Zeilenzahl, Inhalt), `Person` (alle Spalten aller Zeilen), `BenutzerEreignis`, `Sitzung`, `ApiKey`, `BoardRecht` — gleich; Hash-Zähler 0, wo die Zeile es nennt.

## A — Recht, Reihenfolge, Ausweis (US-3, Kriterium „Recht, Form und Grenzen“) — Schwerpunkt

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| A1 | Nicht-Superadmin, je Ziel | MI | `POST …/{z}/anmeldung` mit gültigem Körper für `z` ∈ {`pk`, `jb`, `entw`, `hk`, `tk`, `sa`, `mi` (selbst), `zz` (unbekannt), `PK`, `pk%20`} | je **403 `recht.fehlt`, byte-gleich** über alle `z` (Status, Köpfe außer `Date`, Rumpf `{"fehler":"recht.fehlt"}`) — Recht **vor** Pfadkürzel, Person und Zustand: kein 404/409 für `mi`; Abfragezähler auf `Person`/`Benutzer` 0; Hash-Zähler 0 | L1, L2 | Muss | Weg fehlt (rot) |
| A2 | Recht vor Körper | MI | `Content-Length: 1048576` mit 1 MiB; 1 MiB `chunked`; `text/plain`; kaputtes JSON; leerer Körper | je 403 `recht.fehlt` byte-gleich zu A1 — nie 413/415/400; der Körper wird **nicht gelesen** (Lesezähler am Stream 0 bzw. Speicher wächst nicht um die Körpergröße) | L1, L2 roh | Muss | rot (Vorbild `Benutzerendpunkt` trägt die Reihenfolge) |
| A3 | Key, auch des Superadmin | SK, MK | K1 mit `Authorization: Bearer <key>` ohne Cookie; Cookie SA + Key MI; Cookie MI + Key SA | 403 `anmeldung.sitzung-erforderlich` für reine Key-Aufrufe, Abfragezähler 0; gemischt: nie 201 für MI; Abtasttest der Wege zählt den Weg als **Instanzweg nur mit Sitzung** (kein `.AuchMitKey()`) | L1, L2 | Muss | rot |
| A4 | Ohne Anmeldung | A0 | K1 ohne Cookie; Cookie leer, kaputt, abgelaufen, nach Abmelden; Cookie eines **gelöschten** Benutzers | 401 `anmeldung.erforderlich`, byte-gleich, Zähler 0 | L2 | Muss | rot |
| A5 | Passwortpflicht des Aufrufers | SP; PK vor dem Wechsel | K1 | 403 `passwort.wechsel-erforderlich` (kein `.AuchBeiPasswortpflicht()`); PK ist ohnehin kein Superadmin → nach dem Wechsel 403 `recht.fehlt` | L2 | Muss | rot |
| A6 | Fremde Herkunft (CSRF) | X | Cookie SA + `Origin: https://boese.example`; `Origin: null`; nur `Sec-Fetch-Site: cross-site`; Formular `text/plain` von fremder Seite; Kontrolle ohne `Origin` → 201 | 403 `herkunft.unzulaessig`, nichts geschrieben | L2 | Muss (Regression, global) | global vorhanden |
| A7 | Kopf, Abfrage, Körper sind kein Recht | MI | `?superadmin=true`, `X-Superadmin: 1`, `X-Forwarded-User: admin`, `X-KanbanE-Wer: sa`; Körper zusätzlich `"istSuperadmin":true` | 403 wie A1 (Recht vor Körper — das Körperfeld wird gar nicht gelesen) | L2 | Muss | rot |
| A8 | Superadmin nie am Kürzel | SA | nach #202: SA heißt `root`; `root` richtet für `pk` ein; ein Benutzer, dessen Kürzel `sa` lautet (nach Umbenennung frei), ruft | `root` → 201; der andere → 403; Mutant „Superadmin = Kürzel `sa`“ (Server **und** `personen.js`) → rot | L1, L2, B | Muss | — (nach #202) |
| A9 | Reihenfolge der Abweisungen | SA | je Paar zwei Fehler zugleich: `text/plain` + unbekanntes Kürzel; 16 385 Byte + `PK`; unbekanntes Feld + `jb`; `anmeldename` `p koch` + `entw`; Passwort 11 Zeichen + `tk`; gültig + `jb` mit Anmeldename `jbauer` | genau die Reihenfolge der ADR: 415 → 413 → 400 (`anfrage.ungueltig` vor `anmeldename.ungueltig` vor `passwort.*`) → 404 → 409 (Zustand vor `benutzer.anmeldename-vergeben`); Form **ohne** Datenbankabfrage (Zähler 0); Hash-Zähler 0 in jeder Zeile | L1, L2 | Muss | rot |
| A10 | Recht frisch je Aufruf | SA | Sitzung serverseitig gelöscht bzw. `IstSuperadmin` in der Test-DB umgehängt, dann K1 | 401 bzw. 403 ohne Neuanmeldung (Sitzung je Anfrage gelesen) | L1 | Sollte | am Code: Sitzung je Anfrage gelesen |
| A11 | Antwortköpfe und Rumpf | SA, MI | 201, 400, 403, 404, 409, 413, 415 | `Cache-Control: no-store`, `Content-Type: application/json`, `nosniff`; kein `Access-Control-Allow-*`; Fehlerrumpf genau `{"fehler":"<code>"}`, **kein Echo** von Pfad, Anmeldename oder Passwort; 201 ohne Id, ohne Name, ohne Passwort | L2 | Muss | global (am Code), Rumpf rot |
| A12 | Methode | SA, MI | an `…/pk/anmeldung`: `GET`, `HEAD`, `PUT`, `PATCH`, `DELETE` (vor #200); `POST` mit `X-HTTP-Method-Override: PUT`; `GET …/anmeldung?anmeldename=pkoch&passwort=…` | 405 bzw. 404, **nichts geschrieben**; kein `GET` schreibt (SameSite `Lax` sendet das Cookie bei Navigation, die Herkunftsprüfung lässt `GET` durch); `DELETE` wird erst mit #200 ein Weg | L2 roh | Muss | rot |

## P — Kürzel im Pfad (B0676, B0678)

Kestrel (geprobt in #108, nicht wiederholt): `%2F` bleibt kodiert, alles andere wird **einmal** dekodiert; Punktsegmente werden vor dem Routing aufgelöst; Route ohne Groß/Klein; `%00` → 400 von Kestrel.

| # | Variante | Akteur | Rohes Request-Target (nach `/api/personen/`) | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| P1 | Groß/Klein | SA | `PK/anmeldung`, `Pk/anmeldung`, `%50k/anmeldung` | **404 `person.unbekannt`**, nie Person 3 — binär, keine Faltung (`Zielkuerzel` nicht wiederverwenden) | L1, L2 roh | Muss (Kriterium) | Spaltenkollation trifft `PK` (geprobt) |
| P2 | Leerraum, Steuerzeichen | SA | `pk%20/…`, `%20pk/…`, `pk+/…`, `pk%09/…`, `pk%0A/…`, `pk%C2%A0/…`, `pk%E2%80%8B/…`, `pk%00/…` | 404 (bzw. 400 von Kestrel bei `%00`); Form `\A[a-z0-9]{1,8}\z` **vor** der Abfrage (Zähler 0), kein `Trim()`; SQL vergleicht `BIN2` **und** `DATALENGTH` | L1, L2 roh | Muss | `pk ` trifft unter `BIN2` (geprobt) |
| P3 | Ähnliche Zeichen | SA | `%EF%BD%90%EF%BD%8B` (Vollbreite), `%D1%80k` (kyrillisch р), `pk%CC%81` | 404, nie Person 3 | L1, L2 roh | Muss | Spaltenkollation trifft Vollbreite (geprobt) |
| P4 | Doppelt kodiert, Schrägstrich | SA | `p%256B/…`, `pk%2F/anmeldung`, `pk%2Fanmeldung`, `%2e%2e/…` | 404, kein zweites Dekodieren | L2 roh | Muss | — |
| P5 | Punktsegmente | SA | `zz/../pk/anmeldung`, `jb/../pk/anmeldung`, `pk/../jb/anmeldung` | Wirkung genau auf die Person der **aufgelösten** Route; Recht, Prüfung und Schreiben aus **derselben** Routenzerlegung (nie aus dem rohen Target) | L2 roh | Sollte | — |
| P6 | Länge, leer | SA | 8 Zeichen (vorhanden), 9 Zeichen, 1 000 Zeichen, `/anmeldung` (leeres Kürzel), `pk/anmeldung/`, `pk/anmeldung/x` | 201/404/404/404/201 oder 404 (fest, im Test benannt)/404; kein 500; keine Abfrage für ungültige Form | L1, L2 | Muss | — |
| P7 | Ziffern-Kürzel und Id | SA | `7/anmeldung` (Person 9), `3/anmeldung` (Id von `pk`, kein Kürzel `3`) | `7` → Person 9; `3` → 404, nie Auflösung über die Id | L1, L2 | Muss | — |
| P8 | Abgelöstes Kürzel (nach #202) | SA | `pk` → `px` gewechselt, dann `POST …/pk/anmeldung` | 404 wie unbekannt, nie umgeleitet; `px` gelingt | L2 | Muss (sobald #202 gemergt) | — |
| P9 | Byte-gleich ohne Orakel | SA | `zz`, `PK`, `pk%20`, 9 Zeichen | 404 für jede nicht auflösbare Form **byte-gleich** (keine Unterscheidung „Form falsch“/„nicht da“) | L2 | Muss | rot |

## K — Körper und Form (B0674, B0678; Kriterium „Recht, Form und Grenzen“)

| # | Variante | Akteur | Körper | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| K4 | Größe | SA | `Content-Length: 16385`; 1 MiB `chunked`; `Content-Length` 10, tatsächlich 20 000 Byte; genau 16 384 Byte gültiges JSON (Leerraum aufgefüllt) | 413 `anfrage.zu-gross` vor dem Puffern (Speicher wächst nicht um die Körpergröße); 16 384 → 201; widersprüchliche Länge → 400/413, nie 500; keine Zeile | L2 roh | Muss | `Jsonanfrage` vorhanden (Regression) |
| K5 | Art und Form | SA | `text/plain`; `application/json; charset=latin1`; kein JSON; `[]`; `null`; `"x"` | 415 `anfrage.kein-json` bzw. 400 `anfrage.ungueltig` | L2 | Muss (Regression) | `Jsonanfrage` vorhanden |
| K6 | Massenzuweisung, unbekannte Felder | SA | gültig plus je eines: `"istSuperadmin":true`, `"mussPasswortAendern":false`, `"kuerzel":"jb"`, `"personId":4`, `"name":"X"`, `"art":"agent"`, `"benutzerId":2`, `"wiedereingerichtet":true` | **400 `anfrage.ungueltig`** (genau zwei Felder), nichts geschrieben — anders als „Benutzer anlegen“, das unbekannte Felder still übernimmt (I0019 D6) | L1, L2 | Muss (Kriterium) | rot |
| K7 | Doppelte Schlüssel | SA | `{"anmeldename":"pkoch","anmeldename":"jbauer","passwort":"…"}`; dasselbe für `passwort` | 400 `anfrage.ungueltig` (Felder zählen: 3 ≠ 2) — nie „geprüft das eine, geschrieben das andere“ | L1, L2 | Muss | — |
| K8 | Typ | SA | `anmeldename`/`passwort` als Zahl, `true`, Array, Objekt, `null`, fehlend; einzelnes Surrogat `"\ud83d"` im Passwort | 400 `anfrage.ungueltig`, keine Abfrage, Hash-Zähler 0 | L1, L2 | Muss | — |
| K9 | Anmeldename-Form | SA | gültig: `pkoch`, `p.koch-2`, `P_Koch`, 1 Zeichen, 64 Zeichen; ungültig: `p koch`, ` pkoch`, `pkoch `, `-pkoch`, `pkoch.`, `.pkoch`, 65 Zeichen, leer, `pkoch\n`, `pköch`, `рkoch` (kyrillisch), `ｐkoch`, `pkoch%00`, `pkoch@x`, `p/koch`, `..` | gültige 201 (je eigener Lauf); ungültige **400 `anmeldename.ungueltig`** — dieselbe Regel wie `Benutzerangabenregel` (ein Ort, Abtasttest: beide Wege liefern für dieselbe Tabelle dasselbe Urteil) | L1 | Muss (Kriterium) | Regel vorhanden, Weg fehlt |
| K10 | Passwortgrenzen | SA | 11, 12, 128, 129 Zeichen; 12 × `😀` (12 Zeichen, 24 UTF-16-Einheiten); 128 × `😀`; 11 Zeichen + kombinierendes Zeichen; nur Leerzeichen (12); Steuerzeichen | 11 → `passwort.zu-kurz`, 12 und 128 → 201, 129 → `passwort.zu-lang`; Emoji zählen je **ein** Zeichen (Runes, wie `Passwortregel`); Hash-Zähler 0 bei 400 | L1 | Muss (Kriterium) | Regel vorhanden |
| K11 | Erster Fehler gewinnt | SA | Anmeldename ungültig **und** Passwort zu kurz | `anmeldename.ungueltig` (feste Reihenfolge, Unit) | L1 | Sollte | — |

## Z — Zustände der Person (B0675; Kriterium „Wer eine Anmeldung bekommt“, ADR-0051 Zustandstabelle)

Allquantor: **eine** Abtastung über alle Merkmalssätze (Art × stillgelegt × Benutzerstand `keiner`/`offen`/`geloescht`, dazu Superadmin), Erwartung je Zelle aus der Tabelle; ein Merkmalssatz außerhalb der Tabelle macht den Test rot. Dieselbe Regel gilt in der Vorprüfung **und** unter der Sperre.

| # | Variante | Akteur | Ziel | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| Z1 | Zustand 1 | SA | `pk` | 201 (K1) | L1, L2 | Muss | Weg fehlt |
| Z2 | Zustand 2: stillgelegt | SA | `hk` | 409 `person.stillgelegt` | L1, L2 | Muss | rot |
| Z3 | Zustand 3: hat Benutzer | SA | `jb`, `sa` (Superadmin selbst), `mi`, Benutzer unter Passwortpflicht, `pk` nach K1 | 409 `person.hat-benutzer` (auch der Superadmin, auch für sich selbst); **keine** zweite Zeile, Anmeldename und Hash von `jb` unverändert (kein „Überschreiben“ des Passworts eines Bestehenden) | L1, L2 | Muss | rot |
| Z4 | Zustand 6: gelöschter Benutzer | SA | `tk` (Person stillgelegt, Benutzer gelöscht) | **409 `benutzer.geloescht`** — nicht `person.stillgelegt` (gelöscht vor stillgelegt), nicht 201 (gelöscht ist endgültig) | L1, L2 | Muss (Kriterium) | rot |
| Z5 | Zustand 7: Agent | SA | `entw` (aktiv), `arch` (stillgelegt) | **409 `person.ist-agent`** für beide (Art vor stillgelegt) | L1, L2 | Muss | rot |
| Z6 | Unbekannt | SA | `zz`; Person zwischen Vorprüfung und Sperre umbenannt (W3) | 404 `person.unbekannt` | L1, L2 | Muss | rot |
| Z7 | Kein Hash bei Abweisung | SA | Z2–Z6 | Hash-Zähler **0** in jeder Zeile (Vorprüfung vor dem Hash); bei Z1 genau 1 | L1 | Muss (Kriterium) | — |
| Z8 | Byte-gleich je Code | SA | Z3 für `jb` und `sa`; Z5 für `entw` und `arch` | Antworten je Code byte-gleich (kein Hinweis „Superadmin“ oder „stillgelegt“ im Rumpf) | L2 | Sollte | — |
| Z9 | Nichts lebt an der Person auf | SA | K1 | `Person` 3: Kürzel, Name, Art, `AngelegtVon`, `StillgelegtAm` byte-gleich; `AufgabeZustaendige` unverändert (beide Aufgaben nennen Person 3); Personenzahl gleich | L1 | Muss (Kriterium) | — |

## W — Wettläufe (B0676, B0677; Kriterium „Eindeutigkeit“) — Schwerpunkt

Jede Zeile mit **Haken** zwischen dem Lesen unter Sperre und dem `INSERT` (deterministisch), 20 Wiederholungen mit wechselnder Seite, und einer **Positivkontrolle**: derselbe Test ohne Sperrhinweis am ersten Lesen wird rot. Nach jedem Lauf die Invarianten.

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| W1 | 20 × einrichten, verschiedene Anmeldenamen | SA ×20 | `pk` mit `pk01`…`pk20` | **1 × 201, 19 × 409 `person.hat-benutzer`** (1 + 19 = 20), genau eine Benutzerzeile für Person 3, genau ein Ereignis; die 19 Verlierer hinterlassen keinen Anmeldenamen; nie 500/1205; `UQ_Benutzer_Person` als Netz übersetzt (2627 → 409), jeder andere Schlüsselname → Ausnahme | L1 (Haken), L2 | Muss (Kriterium) | **geprobt**: ohne Sperre scheitert der zweite mit 2627 `UQ_Benutzer_Person` (heute kein Weg, der es übersetzt) |
| W2 | **Einrichten gegen Stilllegen** (#134) | SA ×2 | Haken im Einrichten nach dem Lesen von `pk`; währenddessen `PUT /api/personen/pk/zustand` `stillgelegt` | **seriell**: entweder 201 **und** das Stilllegen wartet und endet mit 409 `person.hat-benutzer`, oder Stilllegen zuerst **und** Einrichten 409 `person.stillgelegt`; **nie** eine stillgelegte Person mit offener Benutzerzeile (Invariante) | L1 (Haken, echte DB, RCSI) | Muss | **geprobt rot** ohne Sperre (Stilllegen nach 223 ms, Benutzerzeile danach geschrieben); mit `UPDLOCK, ROWLOCK` grün (Stilllegen wartet 2493 ms, dann 409) |
| W3 | Einrichten gegen Kürzel ändern (#202) | SA ×2 | Haken nach dem Lesen von `pk`; währenddessen `pk` → `px`; Gegenrichtung: Umbenennen hält die Sperre, Einrichten für `pk` kommt dazwischen | Benutzerzeile an Person 3 oder 404 — nie an einer anderen Person; das Kürzel der 201-Antwort ist das unter der Sperre gelesene und zum Commit gültige; nie 500/1205 | L1 (Haken) | Muss (sobald #202 gemergt) | geprobt: ohne Sperre landet die Zeile an Person 3, Antwort nennt veraltetes `pk`; mit Sperre seriell |
| W4 | Einrichten gegen „Benutzer anlegen“, gleicher Anmeldename | SA ×2 | `pk` mit `pkoch` gegen `POST /api/benutzer` mit `pkoch` (und Variante `PKOCH`) | genau einer gelingt; der andere **409 `benutzer.anmeldename-vergeben`**; verliert „Benutzer anlegen“, bleibt **keine** neue Person zurück (Rollback); nie 500/1205; Groß/Klein-Variante zählt als gleich | L1 (Haken), L2 | Muss (Kriterium) | **geprobt**: `PKOCH` gegen `pkoch` → 2627 `UQ_Benutzer_Anmeldename` (die Personensperre serialisiert das nicht — das Netz ist die Kontrolle) |
| W5 | Zwei Personen, gleicher Anmeldename | SA ×2 | `pk` und `qa` gleichzeitig mit `gemeinsam` | 1 × 201, 1 × 409 `benutzer.anmeldename-vergeben`; die Verliererin bleibt ohne Benutzer | L1 (Haken) | Muss | — |
| W6 | Vorprüfung entscheidet nichts | SA | Haken zwischen Vorprüfung und Transaktion: `pk` wird stillgelegt bzw. bekommt eine Benutzerzeile bzw. wird umbenannt | 409 `person.stillgelegt` / `person.hat-benutzer` / 404 aus der Prüfung **unter der Sperre**; Hash-Zähler 1 ist hier zulässig | L1 (Haken) | Muss | — |
| W7 | Sperrreihenfolge | SA, MI | 20 × Einrichten gemischt mit 20 × Stilllegen/Zurückholen anderer Personen und 20 × „Benutzer anlegen“ | 0 × 1205; Sperren immer `Person` vor `Benutzer` (wie `BenutzerLoeschen`, #134) | L1 | Sollte | — |
| W8 | Doppelklick | SA (B) | „Einrichten“ doppelt bei 2 s verzögertem Server | genau **eine** `POST`-Anfrage (Zähler); späte Antwort überschreibt keinen neueren Zustand | B | Muss (Kriterium) | — |

## E — Erstpasswort, Passwortpflicht, Sitzungen (US-2; Kriterium „Erstes Anmelden“)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| E1 | Passwortpflicht gesetzt | PK | nach K1 anmelden; dann je Weg abtasten: Boards lesen, Aufgabe anlegen, `GET /api/personen`, Key anlegen, `POST /api/personen/qa/anmeldung` | Anmelden 200 mit Passwortpflicht; jeder Weg außer den mit `.AuchBeiPasswortpflicht()` gekennzeichneten → **403 `passwort.wechsel-erforderlich`**; **kein Key** entsteht | L2 | Muss (Kriterium) | Bestand ADR-0045 (Regression), `MussPasswortAendern = 1` rot |
| E2 | Erstpasswort gilt nur einmal | PK, SA | K2; danach Anmelden mit Erstpasswort; eine **zweite** Sitzung, die vor dem Wechsel mit dem Erstpasswort eröffnet wurde (z. B. durch den Superadmin) | Erstpasswort 401 (wie falsches Passwort); die zweite Sitzung ist nach dem Wechsel 401 (`AendereHashUndBeendeAndereSitzungenAsync`) | L2 | Muss | Bestand (Regression) |
| E3 | Nichts mitgegeben | SA | K1 | für den neuen Benutzer **0** Sitzungen, **0** Keys, **0** `BoardRecht`; `IstSuperadmin = 0` | L1 | Muss | — |
| E4 | Zuständigkeit ist kein Recht | PK (nach Wechsel) | Board „Entwicklung“ lesen, ehe `mi` ein Recht vergibt; Aufgabe „Login reparieren“ direkt | 404 bzw. 403 wie für jeden ohne Recht — `pk` ist zuständig, sieht aber nichts; nach dem Recht von `mi` 200 (US-2) | L2 | Muss | Sichtbarkeit nur über `BoardRecht` (am Code) |
| E5 | Antwort ohne Passwort | SA | K1, alle 4xx aus A/K/Z/W | Rumpf enthält nie das Passwort, nie den Hash, nie `mussPasswortAendern`; 201 genau `kuerzel`, `anmeldename`, `wiedereingerichtet` | L2 | Muss | — |
| E6 | Bremse | A0, SA | vor K1 sechs Fehlversuche mit `pkoch` (unbekannter Name); dann K1; dann K2 | K1 setzt die Bremse für den neuen Benutzer zurück; K2 gelingt ohne Wartezeit; die Antwort für `pkoch` vor K1 ist byte- und zeitgleich zu jedem unbekannten Namen | L1, L2 | Sollte | Bremse vorhanden |
| E7 | Anmeldename ohne Groß/Klein | PK | Anmelden als `PKOCH` mit Erstpasswort | gleich wie `pkoch` (eine Identität, Spaltenkollation — geprobt); kein zweiter Bremszähler je Schreibweise | L2 | Sollte | geprobt: `JBauer` trifft `jbauer` |

## N — Anmeldename (B0674, B0676; Kriterium „Eindeutigkeit“)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| N1 | Vergeben | SA | `pk` mit `jbauer`, `JBAUER`, `JBauer` | 409 `benutzer.anmeldename-vergeben`; `pk` bleibt ohne Benutzer; Eingaben bleiben im Dialog (B) | L1, L2 | Muss (Kriterium) | geprobt: `JBAUER` → 2627 `UQ_Benutzer_Anmeldename` |
| N2 | Name eines Gelöschten | SA | `pk` mit `tklein` | 409 `benutzer.anmeldename-vergeben` (der Name bleibt vergeben, ADR-0043/0051) — nie 201, nie eine Übernahme der Zeile von `tk` | L1, L2 | Muss | UQ über alle Zeilen (am Schema) |
| N3 | Name des Superadmin | SA | `pk` mit `admin`, `ADMIN` | 409 wie N1 | L2 | Muss | — |
| N4 | Ähnliche ASCII-Namen | SA | `pkoch` vorhanden; `pk0ch`, `pkoch1`, `p.koch`, `p-koch` | 201 (verschiedene Namen; Entscheidung E4) | L1 | Sollte | — |
| N5 | Kein Orakel für andere | MI, MK, A0 | Anmeldenamen über diesen Weg raten | 403/401 vor jeder Prüfung (A1–A4) — nur der Superadmin, der die Benutzerliste ohnehin sieht, erfährt „vergeben“ | L2 | Muss | rot |
| N6 | Personenliste nennt keinen Anmeldenamen | MI, MK | `GET /api/personen` nach K1 | `pk` mit `mitBenutzer: true`, **ohne** `anmeldename`; Rumpf-Felder je Eintrag genau `kuerzel`, `name`, `art`, `mitBenutzer` | L2 | Muss | Bestand (Regression) |

## H — Historie und Protokoll (B0676, B0677, B0680)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| H1 | Ereignis per Id | SA | K1 | **genau eine** Zeile `benutzer.anmeldung-eingerichtet` in derselben Transaktion: `BetroffenerBenutzerId` = neue Id, `BenutzerId` = SA, `NeuerWert` genau `{"wiedereingerichtet":false}`; kein Kürzel, Anmeldename, Name, Hash in irgendeiner Spalte; Abtasttest der Ereigniswerte (ADR-0049) nennt die neue Schreibstelle | L1 | Muss (Kriterium) | — |
| H2 | Keine Spur bei Abweisung | SA, MI | alle Zeilen aus A, K, Z, N; Verlierer aus W | 0 zusätzliche Ereignisse (gezählt) | L1 | Muss | — |
| H3 | Markenwort | SA | Anmeldename `marke199anm`, Passwort `Marke-199-Passwort-x`, Person mit Name `Marke199 <img src=x onerror="window.__x=1">`; Ausgänge 201, 400, 404, 409, 413 | keine der drei Marken in Protokolldatei/Konsole, Antwort, `BenutzerEreignis`, Verlaufsantwort; Protokoll genau `benutzer.anmeldung-eingerichtet benutzerId=… personId=… wieder=false` bzw. `benutzer.anmeldung-abgewiesen grund=…`; Pfad als Vorlage; **Positivkontrolle**: Marken stehen in der Datenbank (Name, Anmeldename) | L2 (Protokolldatei) | Muss (Kriterium) | Pfad als Vorlage (am Code) |
| H4 | Verlauf | SA, MI | `GET` Verlauf von `pk` in der Benutzerverwaltung | SA: „Anmeldung eingerichtet“ mit Zeitpunkt und handelnder Person (aufgelöst per Id); MI: 403 wie bisher | L2, B | Muss (Kriterium) | — |
| H5 | Unveränderlich | OP | `UPDATE`/`DELETE` auf die neue Ereigniszeile | 50001 wie `TR_BenutzerEreignis_Unveraenderlich` | L1 | Sollte (Regression) | Auslöser vorhanden |

## O — Oberfläche (B0679, B0680)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | M/S | heute |
|---|---|---|---|---|---|---|---|
| O1 | Zeilenaktion nur mit Recht, abgetastet | SA, MI (B) | Seite „Personen“, **alle** Zeilen der Testwelt | SA: „Anmeldung einrichten“ **nur** bei `pk`, `7`, `qa` (aktiv, Mensch, ohne Benutzer) — nie bei `entw`, `arch`, `hk`, `tk`, `jb`, `sa`, `mi`; MI: bei keiner; Superadmin aus `istSuperadmin` (`GET /api/wer`), nie aus dem Kürzel; `POST`-Zähler 0 beim Öffnen | B | Muss (Kriterium) | rot |
| O2 | Fremdtext | SA (B) | Name `<img src=x onerror="window.__x=1">` im Dialogtitel, Erfolgs-Statuszeile, Fehlermeldung | nur `textContent`; `window.__x` undefiniert | B | Muss | — |
| O3 | Passwort nirgends (Browser) | SA (B) | Marke ins Erstpasswort, senden, 409, Schließen, erneut öffnen; Netzabbruch; 401/403 beim Senden; Zurück-Taste nach Erfolg | Marke nicht in Adresse, `localStorage`, `sessionStorage`, Verlauf, Konsole; Feld `autocomplete="new-password"`; nach Erfolg **und** nach Schließen geleert; Rückwärts-Cache zeigt es nicht (wie `benutzer.js`) | B | Muss | Muster in `benutzer.js` vorhanden |
| O4 | Vorschlag | SA (B) | „Vorschlag erzeugen“ 200 ×; `Math.random` durch Wurf ersetzt | Werte aus `crypto.getRandomValues` (Baustein `baueVorschlagsfeld`), Länge und Vorrat wie I0019 E4, **0** Serveranfragen | B | Sollte (Regression) | Baustein vorhanden |
| O5 | Pfadbau | SA (B) | Personenliste per Route-Fälschung mit Kürzel `"../benutzer/jb"`, `"a?b"`, `"%2e%2e"` | genau eine Anfrage an `/api/personen/<encodeURIComponent(kuerzel)>/anmeldung` | B | Sollte | — |
| O6 | Grenzen gleich auf beiden Seiten | SA (B) | Erstpasswort aus 128 × `😀` und aus 129 Zeichen; Anmeldename 64 und 65 Zeichen | der Browser lässt 128 Runes zu und schickt sie (kein `maxlength` in UTF-16-Einheiten, der 64 Emoji kappt); 129 → Meldung am Feld aus der 400-Antwort | B | Sollte | — |
| O7 | Ausweg ohne Orakel | SA (B) | „Benutzer anlegen“ mit Kürzel `pk`, `entw`, `jb` | dieselbe statische Meldung mit Ausweg für alle drei (kein Hinweis, welche Art das Kürzel trägt) | B | Sollte | — |

## Mutanten-Vorschläge (je einzeln, Suite muss rot werden; danach `git checkout HEAD -- <pfad>` + `touch`, erzwungener Neubau)

| Wächter | Mutant | fängt |
|---|---|---|
| Recht | Prüfung `DarfBenutzerVerwalten` entfernt; Recht nach dem Lesen des Körpers; Recht nach der Personenabfrage; Superadmin am Kürzel `sa`; `.AuchMitKey()` am Weg; `.AuchBeiPasswortpflicht()` am Weg | A1, A2, A3, A5, A8 |
| Reihenfolge | 404 vor 400; `anmeldename-vergeben` vor Zustand; Hash vor der Vorprüfung | A9, Z7 |
| Pfad | Vergleich in Spaltenkollation; `BIN2` ohne `DATALENGTH`; `Zielkuerzel` (Faltung) wiederverwendet; `Trim()` am Pfad; Auflösung über die Id | P1, P2, P3, P7 |
| Körper | unbekannte Felder still übernommen (wie `Benutzerendpunkt`); `IstSuperadmin` aus dem Körper; erstes statt einziges Feld | K6, K7 |
| Form | eigene Anmeldename-Regel statt `Benutzerangabenregel` (z. B. ohne `\z`); Passwort in UTF-16-Einheiten gezählt | K9, K10 |
| Zustand | stillgelegt vor gelöscht geprüft; stillgelegt vor Agent; gelöscht wie „keiner“ behandelt; Superadmin ausgenommen | Z4, Z5, Z3 |
| Sperre | `UPDLOCK` aus dem ersten Lesen; Entscheidung aus der Vorprüfung übernommen; `UQ_Benutzer_Person` → 500 statt 409; jeder Schlüsselname als „vergeben“ übersetzt | W1, W2, W6, W4 |
| Anlage | `MussPasswortAendern = 0`; `IstSuperadmin` aus Aufrufer kopiert; neue Person statt bestehender (Personenzahl +1) | E1, E3, Z9 |
| Historie | Ereigniswert mit Anmeldename/Kürzel; Ereignis auch bei Abweisung; Protokoll mit `anmeldename=` | H1, H2, H3 |
| Oberfläche | `innerHTML` für Name; Aktion für alle Menschen ohne Prüfung von stillgelegt; Passwortfeld nach Erfolg nicht geleert; kein Sperren beim Senden | O1, O2, O3, W8 |

## Entscheidungen (mit Empfehlung)

- **E1 — Recht vor allem (anders als I0134).** Das Recht hängt hier nicht an der Person, sondern nur am Aufrufer. **Empfehlung**: Reihenfolge der ADR (Recht → 415 → 413 → 400 → 404 → 409); für jeden Nicht-Superadmin ist die Antwort über alle Kürzel, Zustände und Körper byte-gleich 403 (A1, A2). *Zur Kenntnis an den entwickler.*
- **E2 — Kürzel im Pfad**: Form `\A[a-z0-9]{1,8}\z` vor der Abfrage **und** `Kuerzel COLLATE Latin1_General_100_BIN2 = @Kuerzel AND DATALENGTH(Kuerzel) = DATALENGTH(@Kuerzel)` im Sperr-Lesen; `Zielkuerzel` der Benutzerverwaltung faltet und passt nicht. Liegt `SperreNachKuerzelAsync` von #134 auf `main`, dessen binären Vergleich verwenden.
- **E3 — Sperre**: erstes Lesen der Transaktion `dbo.Person WITH (UPDLOCK, ROWLOCK)` per Kürzel, `LEFT JOIN dbo.Benutzer WITH (UPDLOCK, ROWLOCK)` (ADR-0051). Geprobt: genügt für W1–W3; für W4/W5 ist `UQ_Benutzer_Anmeldename` die Kontrolle (Personensperre serialisiert verschiedene Personen nicht) — Übersetzung nach **Schlüsselname**, jeder andere Name ist ein Fehler.
- **E4 — Ähnliche Anmeldenamen**: die ASCII-Regel schließt Leerraum, Steuer-, Vollbreit- und kyrillische Zeichen aus (K9); Verwechselbares innerhalb von ASCII (`0`/`o`, `l`/`1`, `rn`/`m`) bleibt erlaubt — der Superadmin wählt den Namen, ein Angreifer kann über diesen Weg keinen anlegen. **Empfehlung**: kein Schutz (N4 Sollte), keine Karte.
- **E5 — Untergeschobene Person (Kandidat 8)**: Jeder Angemeldete darf einen abgebildeten Menschen anlegen (ADR-0041) und ihn mit dem Namen eines Kollegen versehen; richtet der Superadmin dort ein, arbeitet der Kollege später an einer Person mit fremder Herkunft (`AngelegtVon`, vorher vergebene Zuständigkeiten). Der PO hat einen Code-Schutz verworfen (Z. 146). Die Matrix sichert nur, dass das Einrichten **nichts** an der Person ändert und keine Rechte mitgibt (Z9, E3, E4) — ein Angreifer gewinnt dadurch keinen Zugang, nur eine falsche Zuordnung, die der Superadmin in der Liste sieht. Bewusst ohne Code-Schutz.
- **E6 — Hash im Wettlauf**: ein Hash vor der Transaktion, auch wenn die Prüfung unter der Sperre danach abweist (W6), ist zulässig; ein Hash unter gehaltener Sperre ist es nicht (Sperrdauer). Nur der Superadmin kann Hashes auslösen — kein Verfügbarkeitsweg ohne Konto.
- **E7 — Antwort-Kürzel im Wettlauf mit #202**: das Kürzel der 201-Antwort kommt aus der gesperrten Zeile, nicht aus dem Pfad (W3).

## Nicht abgedeckt

- **L3 Proxy**: keiner im Projekt.
- **Wiedereinrichtung (Zustände 4, 5), Entziehen, Zugangstor, Abtasttest der Umbenennung** (Kandidaten 1–3, 11): Karte #200.
- **Erstpasswort-Übergabe an den Menschen** (Kanal außerhalb von kanbanE): organisatorisch; der Superadmin kennt das Erstpasswort bis zum ersten Wechsel — Schutz ist die Passwortpflicht (E1) und das Ende anderer Sitzungen (E2).
- **Rate des Einrichtens**: nur der Superadmin; keine Drosselung gefordert.
- **Demo-Instanz**: nicht geprobt (Auftrag).

## Quellen

R00059 (Kriterien, Technische Überlegungen, Entschieden); ADR-0051 (Zustandstabelle, Wege, Reihenfolge der Abweisungen, Einrichten 1–4, Protokoll, Körpergrenze, Pre-Mortem); WBS `Dokumentation/Planung/kanbane.md` I0206, B0674–B0681; `AI-Team/po-entscheidungen.md` Z. 143–150; Berichte `199-planer-1`, `199-planer-2`, Übergabe des architekt (Kandidaten 1–11); Angriffsmatrix-I0019-I0021 (D1–D10, E3–E5), Angriffsmatrix-I0134 (`karte/134` @ `918ded6`: A, P, W, E1–E3), Angriffsmatrix-I0199 (`karte/202` @ `43bf4f7`); Code `021f32d`: `KanbanE.BL/Benutzer/Anlegen/BenutzerAnlegen.cs`, `Benutzerangabenregel.cs`, `KanbanE.BL/Benutzer/Passwortregel.cs`, `Instanzrecht.cs`, `BenutzerRepository.cs` (`LegeBenutzerAn`, `LiesBenutzerNachAnmeldename`, Schlüsselverletzungen), `BenutzerRepository.Passwortaenderung.cs`, `Bremse/Zaehlschluessel.cs`, `KanbanE.BL/Benutzerverwaltung/Zielkuerzel.cs`, `KanbanE.Web/Benutzer/Benutzerendpunkt.cs`, `KanbanE.Web/Personen/Personenendpunkt.cs`, `KanbanE.Web/Jsonanfrage.cs`, `KanbanE.Web/Anmeldung/Herkunftspruefung.cs`, `Passwortpflicht.cs`, `KanbanE.Web/Protokoll/Pfadfeld.cs`, `wwwroot/maske-bausteine.js`, Migrationen `0002_benutzer_und_sitzung.sql` (`UQ_Benutzer_Anmeldename`), `0003_boards.sql` (`BoardRecht.BenutzerId`), `0004_person.sql` (`CK_Person_Kuerzel`, `UQ_Benutzer_Person`), `0008_benutzer_ereignis.sql` (`TR_BenutzerEreignis_Unveraenderlich`), `0016_benutzer_geloescht_person_stillgelegt.sql`; OWASP ASVS 4.0.3 V2.1/V2.5 (Erstpasswort, Wechselpflicht), V3.3 (Sitzungsende), V4.1/V4.2 (Zugriff), V5.1 (Eingabe), V7.1 (Protokollinhalt), V11.1.6 (Nebenläufigkeit); CWE-367 (TOCTOU), CWE-178, CWE-1289, CWE-915 (Massenzuweisung), CWE-203 (Orakel), CWE-640/CWE-521 (Erstpasswort).
