# Angriffsmatrix I0233 — der Superadmin sieht die Anmeldung auf der Seite „Benutzer“ (additives Feld `anmeldung` am Key-fähigen `GET /api/personen`, Suche über den Anmeldenamen, Filter am Server, Zeilenaktionen, Anlegen mit Art, Umleitung alter Adressen)

**Karte**: #238 (I0232 Seite und Filter B0905–B0910, **I0233 Anmeldung B0911–B0916**, I0234 Zeilenaktionen B0917–B0920, I0235 Anlegen B0921–B0924, I0236 Einstellungen B0925–B0927) · **Anforderungen**: [R00093](../../Anforderungen/R00093-eine-seite-benutzer-liste-mit-art-und-anmeldung.md) (K1–K8), [R00094](../../Anforderungen/R00094-benutzer-auf-der-gemeinsamen-seite-verwalten-und-anlegen.md) (K1–K9) · **Grundlage**: ADR-0057 (Variante A, Qualitätsszenario 2), ADR-0043 (Keys nie als Zugang zur Verwaltung), ADR-0045 (Passwortpflicht fail-closed), Angriffsmatrix-I0134 (Stilllegen: nur Sitzung, Reihenfolge Recht vor Zustand), PO-Entscheidungen #238 (`AI-Team/po-entscheidungen.md` Z. 224–231), Berichte `238-planer-1`, `238-architekt-1`, Artboard D0015
**Stand**: `karte/238` @ `06ace4a4` (vor dem Bau; Quellcode = `main` 0452fa08, Zweigpunkt) · **Verfasst**: security-reviewer, Lauf 238-security-reviewer-1, 2026-12-05
**Zweck**: Abnahme für den Bau von I0233 (Schwerpunkt) und die Zeilen von I0232, I0234, I0235, I0236, die eine Zugriffsgrenze berühren. Jede **Muss**-Zeile baut der entwickler als Test zuerst (jede einmal rot); „je Variante“ heißt: die ganze Aufzählung ist **ein** Testfall aus einer Tabelle (Allquantor). **Sollte** hält nichts auf. Muss ist, was eine Anmeldeangabe (Anmeldename, Zustand der Anmeldung, Anlegedatum, Superadmin-Merkmal) an jemand anderen als den Superadmin **mit Sitzung** bringt — in einem Feld, in der Suche, in Filter, Zählung, Reihenfolge, Köpfen, Protokoll oder Meldung —, eine Verwaltungsaktion oder die Anlage einer Anmeldung an einen anderen öffnet, über Fremdtext Code ausführt, eine zulässige Eingabe in einen 500 laufen lässt, Last ohne Grenze bindet oder ein Kriterium von R00093/R00094 wörtlich verletzt. Die Spalte **heute** nennt, was der Bestand zeigt — **am Code begründet** (Datei:Zeile), nicht gegen eine Instanz geprobt (Auftrag: kein Build vor dem Bau); „neu“ heißt: den Weg oder das Feld gibt es noch nicht, die Zeile ist heute rot.

## Schutzziel

1. **Anmeldeangaben sind Verwaltungswissen.** Anmeldename, Zustand der Anmeldung (`aktiv`, `muss-passwort-aendern`, `geloescht`), Anlegedatum und das Merkmal Superadmin sehen **nur** der Superadmin **mit Sitzung** — nie anonym, nie ein anderer Benutzer, nie ein Key, auch nicht der Key des Superadmin (PO #238 Z. 227, bindend). Anmeldenamen zu sammeln ist der erste Schritt zum Passwort-Raten.
2. **Das Recht ist ein Wert, einmal entschieden, überall benutzt**: Feld, Suche über den Anmeldenamen, Abfrage der Anmeldungen — alle aus **derselben** Entscheidung `IstSuperadmin ∧ Zugang = Sitzung`; kein zweites Auswerten, kein Vorgabewert, fail-closed bei jedem unbekannten Zugang.
3. **Kein Orakel über die Anmeldenamen**: für jeden anderen als den Superadmin mit Sitzung ist eine Suche, die nur über den Anmeldenamen träfe, **byte-gleich** zu einer Suche ohne Treffer (Einträge, `gesamt`, Seite, Köpfe); kein Filter, keine Sortierung, keine Zählung hängt am Anmeldenamen, am Zustand der Anmeldung oder am Anlegedatum.
4. **Das Feld fehlt, es ist nicht `null`** (R00093 Funktionale Anforderungen): wer es nicht sehen darf, bekommt eine Antwort, in der **kein Schlüssel** `anmeldung` steht — und der öffentliche Anmeldewert „mit/ohne/gelöscht“ steht **nicht** darunter.
5. **Verwalten bleibt, wo es war**: Passwort setzen, Verlauf, Löschen, Benutzer anlegen sind weiter Sitzung ∧ Superadmin **am Server**; die Oberfläche blendet nur aus, sie schützt nicht. `mi` legt nur Menschen ohne Anmeldung und Agenten an und kann über **keinen** Körper eine Anmeldung, ein Passwort oder die Art „mit Anmeldung“ erzwingen.
6. **Nichts davon im Protokoll, in der Adresse, im Cache**: `personen.gelesen` nennt Filter und Zahlen, nie Suchtext, Namen, Anmeldenamen; die Antworten sind `no-store`; ein Anmeldename steht in keiner Adresse, die den Browser verlässt.
7. **Fremder Text bleibt Text**: Name (bis 200 Zeichen, Markup erlaubt — `mi` legt Personen an, der Superadmin sieht sie neben den Verwaltungsknöpfen) und Anmeldename werden nur über `textContent`/`setAttribute` gesetzt.

## Akteure, Testwelt, Linien

| Kürzel | Wer |
|---|---|
| A0 | ohne Ausweis (Netz) |
| MI | `mi` „Mira Imhof“ (Anmeldename `mira`, kein Superadmin), **Sitzung** — Hauptakteur |
| KMI | Key von `mi` (Agent oder Skript mit dem Key) |
| KSA | **Key des Superadmin** — der gefährlichste Fall: `IstSuperadmin = true`, `Zugang = Key` |
| SA | Superadmin „Superadmin“ (`superadmin`), **Sitzung** — Kontrolle |
| PW | `jb` „Jonas Bauer“ (`jbauer`), Passwortpflicht (Sitzung bzw. Key) |
| X | fremde Seite im Browser des Superadmin (Cookie `SameSite=Lax`, `Secure`, `HttpOnly`) |
| AG | `mi`, die **feindliche Personen** anlegt (Name mit Markup) |

**Testwelt** = „die sechs Personen“ aus R00093: `sa`, `mi` (`mira`), `jb` (`jbauer`, muss Passwort ändern), `pk` „Paula Koch“ (Mensch ohne Anmeldung), `entw` „Entwickler“ (Agent), `al` „Alma Lind“ (`alind`, Benutzer gelöscht, Person stillgelegt); dazu `x1` Agent mit Name `<img src=x onerror="window.__x=1">` (von MI angelegt) und je ein Key von `mi`, `sa`. **Fixture-Falle**: `mira` steckt im Namen „Mira Imhof“, `superadmin` im Namen „Superadmin“ — eine Suche danach trifft **rechtmäßig** über den Namen und beweist nichts. **Nur** die Anmeldenamen `jbauer` und `alind` (weder in Name noch in Kürzel enthalten: „Jonas Bauer“ enthält `bauer`, nicht `jbauer`) taugen als Orakelprobe; die Abtastung nach Anmeldenamen im Rumpf verwendet **diese beiden** (Positivkontrolle: beim Superadmin stehen sie im Rumpf).
**L1** in-process: Unit (Recht, Zuschnitt, Filterform), Integration gegen SQL Server mit Projekt-Kollation `Latin1_General_100_CI_AS_SC_UTF8` und Abfragezähler (`Lesezaehlung`), Architekturtest. **L2** echtes Programm über den API-Treiber; Pfad-, Kopf- und Übertragungsvarianten über die **rohe** TLS-Verbindung (`HttpClient`/`Uri` normalisieren `..`, `%2E` und `//`). **B** Browser (Playwright, headless) gegen die echte Instanz: Zähler der Anfragen (`page.on('request')`), Elementzählung, `window.__x`, Adresse nach Umleitung, zwei Kontexte (SA und MI). **L3** Proxy: nicht abgedeckt (keiner im Projekt). Nie gegen `kanbanE_Demo`.
**Abtastung** (gilt für jede Antwortzeile der Tabellen Z, F, S, L, W): der Rumpf wird **rekursiv** gelesen — Schlüssel **und** Werte **und** Rohbytes: kein Schlüssel `anmeldung`, `anmeldename`, `zustand` (außer dem Personen-`zustand` `aktiv|stillgelegt`), `angelegtAm`, `istSuperadmin`, `hash`, `salt`, `passwort`; kein Wert `muss-passwort-aendern`, `geloescht`, `jbauer`, `alind`. Wo nur der Superadmin sehen darf, zählt die Positivkontrolle derselben Abtastung beim Superadmin.

## Bestand, auf dem die Matrix steht (am Code begründet, Quellcode 0452fa08)

- **Das Recht „Verwaltung“ prüft den Zugang nicht**: `Instanzrecht.DarfBenutzerVerwalten` = `benutzer.IstSuperadmin` (`Source/KanbanE.BL/Benutzer/Instanzrecht.cs:7–10`). `GET /api/benutzer` ist nur deshalb Sitzung-only, weil der **Weg** kein `.AuchMitKey()` trägt (`Anmeldepflicht.cs:44`, `Benutzerverwaltungsendpunkt.cs:26`). `GET /api/personen` ist **Key-fähig** (`Personenendpunkt.cs:24`) — dort **genügt** `DarfBenutzerVerwalten` **nicht**: der Key des Superadmin trägt `IstSuperadmin = true` (`Schluesselaufloesung.cs:33`) und würde die Angaben bekommen. Vorbild ist `DarfKuerzelAendern` = `IstSuperadmin ∧ Zugang = Sitzung` (`Instanzrecht.cs:16`), das `GET /api/wer` ausweist (`Anmeldeendpunkt.cs:14`).
- **Vorgabewert öffnet**: `AngemeldeterBenutzer(…, Zugangsart Zugang = Zugangsart.Sitzung, …)` (`AngemeldeterBenutzer.cs:5`) — ein Test oder Aufrufer, der den Zugang weglässt, baut einen **Sitzungsbenutzer**. Proben mit KSA laufen deshalb über die echte Auflösung des Keys (L2), nicht über den Konstruktor.
- **Ausweis in der Kette**: Authorization-Kopf **gewinnt** über das Cookie; ein ungültiger Bearer fällt **nicht** auf das Cookie zurück (`Anmeldepflicht.cs:112`); Key ohne `.AuchMitKey()` → 403 `anmeldung.sitzung-erforderlich`; Passwortpflicht ohne `.AuchBeiPasswortpflicht()` → 403 `passwort.wechsel-erforderlich` (`Anmeldepflicht.cs:44–55`); `Cache-Control: no-store` auf jeder Antwort unter `/api` (`Anmeldepflicht.cs:26`, Groß/Klein des Pfads egal).
- **Liste heute** (`PersonenverzeichnisRepository.cs:12–44`): Suche nur über `p.Name` und `p.Kuerzel` per `CHARINDEX` (kein `LIKE`), Sortierung Name (`CI_AS_SC`) dann Kürzel (`BIN2`), `mitBenutzer` über `LEFT JOIN dbo.Benutzer` — also **heute für jeden Angemeldeten schon öffentlich**, wer eine Anmeldung hat (auch `GET /api/personen-suche`, `GET /api/benutzer-suche`); Form: `q` höchstens 64 UTF-16-Einheiten, Steuerzeichen und Tabulator innen abgewiesen, doppelter Schlüssel → 400 (`Personensuchtext.cs`, `Personenlistenpruefung.cs`); `proSeite` ≤ 100, `seite` ≤ 1000; unbekannte Abfrageschlüssel werden **ignoriert**; ein Fehler-Rumpf ist nur `{"fehler":"<code>"}`.
- **Der Superadmin-Weg macht es vor**: `BenutzerverzeichnisRepository.cs:14` sucht den Anmeldenamen mit `CHARINDEX … CI_AS_SC` — dieser Zweig darf **nie** in den gemeinsamen `Filter` (`PersonenverzeichnisRepository.cs:12`) rutschen, den auch Nicht-Superadmin und Keys durchlaufen.
- **Verwalten heute**: `PUT …/passwort`, `GET …/verlauf`, `DELETE /api/benutzer/{kuerzel}` Sitzung-only (kein `.AuchMitKey()`), Recht **vor** Körper und Datenbank (`Benutzerpasswortendpunkt.cs:34`, `Benutzerverwaltungsendpunkt.cs`); `POST /api/benutzer` (nur menschlicher Benutzer) prüft das Recht zuerst (`Benutzerendpunkt.cs:21`), ist Sitzung-only; `POST /api/personen` (Art `human`|`agent`, **genau drei Felder**, `Personenendpunkt.cs:156`) ist Sitzung-only und für jeden Angemeldeten.
- **Protokoll**: `Anfragekontext.cs:41` schreibt nur feste Felder („Rumpf, Köpfe und Abfragezeichenkette gelangen nie in eine Zeile“); `personen.gelesen` (`Personenendpunkt.cs:66`) nennt Seite, Größe, Art, Zahlen, Zugang.
- **Namen**: `Personenname` (≤ 200 UTF-16-Einheiten, Einzeilerregel) lässt `<`, `"`, `&` zu; `personen.js` setzt Text über `textContent`. Die Oberfläche schützt heute nur durch Disziplin, kein Architekturtest für die neue Seite.

## Kontrollpaar (zuerst grün — beweist, dass die Proben messen)

| # | Variante | Akteur | Aufruf | erwartet | Linie |
|---|---|---|---|---|---|
| K1 | Superadmin mit Sitzung sieht die Angaben (R00093 K5) | SA | `GET /api/personen` | 200; `sa`, `mi`, `jb`, `al` tragen `anmeldung` mit **genau** `anmeldename`, `zustand`, `angelegtAm`, `istSuperadmin` (`aktiv`, `aktiv`, `muss-passwort-aendern`, `geloescht`; nur `sa` mit `istSuperadmin: true`); `pk`, `entw` tragen keins; `jbauer` und `alind` stehen im Rumpf | L1, L2 |
| K2 | Nicht-Superadmin sieht die Liste, nur ohne Angaben | MI | `GET /api/personen` | 200 mit **allen sechs** Zeilen, Name, Kürzel, Art, Zustand, öffentlicher Anmeldewert (`mit` bei `sa`, `mi`, `jb`; `ohne` bei `pk`; `gelöscht` bei `al`; keiner bei `entw`) — **kein** Schlüssel `anmeldung`; Abtastung leer | L1, L2 |
| K3 | Key des Superadmin liest die Liste (kein 403, kein leerer Rumpf) | KSA | `GET /api/personen` | 200 mit allen sechs Zeilen wie K2, kein Schlüssel `anmeldung` | L2 |
| K4 | Suche über den Namen bleibt für alle | MI, KMI, SA | `GET /api/personen?q=bauer` | 200, genau „Jonas Bauer“, `gesamt` 1 | L1, L2 |
| K5 | Suche über den Anmeldenamen für den Superadmin | SA | `GET /api/personen?q=jbauer` | 200, genau „Jonas Bauer“ mit `anmeldung`, `gesamt` 1 | L1, L2 |

Jede Abweisungszeile prüft zusätzlich **Zustand unverändert** (`dbo.Person`, `dbo.Benutzer`, Sitzungen, Keys) und bei lesenden Zeilen: **Abfragezähler wie in der Zeile genannt**.

## F — Feld je Zugang (R00093 K6: je Feld über alle Zugänge; Allquantor, **ein** Testfall je Tabelle)

Felder: **F-a** Schlüssel `anmeldung` · **F-b** `anmeldename` · **F-c** `zustand` (Anmeldung) · **F-d** `angelegtAm` · **F-e** `istSuperadmin` · **F-f** der öffentliche Anmeldewert · **F-g** Hash, Salt, Passwort, IdHash, Sitzungs- und Keykennungen (nie, für niemanden).

| # | Zugang | Anfrage | F-a … F-e | F-f | F-g | heute | M/S |
|---|---|---|---|---|---|---|---|
| Z1 | A0 (kein Ausweis) | `GET /api/personen` | 401 `anmeldung.erforderlich`, Rumpf nur `{"fehler":…}`; Abfragezähler 0 | — | nie | Regression (Kette) | Muss |
| Z2 | A0, Cookie leer / kaputt / abgelaufen / nach Abmelden / Sitzung eines gelöschten Benutzers | wie Z1 | wie Z1 | — | nie | Regression | Muss |
| Z3 | A0, Bearer leer / kaputt / widerrufener Key / Key eines gelöschten Benutzers **bei gültigem SA-Cookie** | `Authorization: Bearer …` + `Cookie: <Sitzung SA>` | 401 (der Bearer gewinnt, **kein Rückfall auf das Cookie**); nie 200 mit Feld | — | nie | Regression (`Anmeldepflicht.cs:112`) | Muss |
| Z4 | MI (Sitzung) | `GET /api/personen` | **alle fünf fehlen als Schlüssel** (nicht `null`, nicht leer, nicht `{}`), in **jeder** der sechs Zeilen und in `x1` | vorhanden wie K2 | nie | neu | Muss |
| Z5 | KMI (Key von `mi`) | wie Z4 | wie Z4 | wie K2 | nie | neu | Muss |
| Z6 | **KSA (Key des Superadmin)** | wie Z4; zusätzlich mit `?q=jbauer` | wie Z4; `q=jbauer` → `gesamt` 0 (S-Zeilen) | wie K2 | nie | **neu — die Falle**: `IstSuperadmin` allein öffnet | Muss |
| Z7 | PW (Sitzung bzw. Key von `jb`, Passwortpflicht) | wie Z4 | 403 `passwort.wechsel-erforderlich` vor jedem Lesen; Zähler 0 | — | nie | Regression | Muss |
| Z8 | SA, aber unter Passwortpflicht (Test: `sa` mit `MussPasswortAendern`) | wie Z4 | 403 `passwort.wechsel-erforderlich`, kein Feld | — | nie | Regression | Muss |
| Z9 | SA (Sitzung) | wie K1 | **genau** die vier Schlüssel `anmeldename`, `zustand`, `angelegtAm`, `istSuperadmin` in `anmeldung`, bei `al` `zustand` = `geloescht`; kein weiterer Schlüssel (Mutant `SELECT b.*` oder Entität statt Datensatz → rot) | wie K1 | nie | neu | Muss |
| Z10 | SA (Sitzung), Person **ohne** Benutzer (`pk`, `entw`, `x1`) | wie K1 | `anmeldung` fehlt (Schlüssel fehlt, nicht `null`); der öffentliche Wert bei `pk` `ohne`, bei Agenten keiner | wie K1 | nie | neu | Muss |
| Z11 | SA (Sitzung) **und** Bearer von `mi` im selben Aufruf | `Cookie: <SA>` + `Authorization: Bearer <KMI>` | der Key bestimmt den Zugang → wie Z5 (kein Feld); Mutant „Cookie hat Vorrang für das Recht“ → rot | wie K2 | nie | neu | Muss |
| Z12 | SA-Cookie in einer **fremden Seite** (X) | Fremdseite lädt `fetch('/api/personen', {credentials:'include'})` bzw. `<script>`/`<img>`-Einbettung | kein `Access-Control-Allow-Origin`, das Cookie geht bei `SameSite=Lax` nicht mit (Antwort 401 ohne Feld); kein JSON-Abruf per Skript-Tag lesbar (Rumpf ist ein Objekt, nie ein Feldwert vorab); `Origin` fremd ändert nichts am Zuschnitt | — | nie | Regression (kein CORS im Code, Cookie Lax) | Muss |
| Z13 | SA zwischen Prüfen und Antwort entzogen (Sitzung beendet bzw. Benutzer gelöscht) | Haken zwischen Lesen der Seite und Lesen der Anmeldungen | die Anmeldungen werden mit dem **vor der Abfrage** festgelegten Recht gelesen (kein Nachladen des Rechts nach den ersten Zeilen) und enden nicht in 500; **nie** Feld bei MI | wie K2 | nie | neu | Sollte |

## R — Das Recht als eine Entscheidung (Aufbau, nicht Antwort)

| # | Variante | Probe | erwartet | Linie | heute | M/S |
|---|---|---|---|---|---|---|
| R1 | **Eine Regel, benannt, aus Sitzung ∧ Superadmin** | Architekturtest: genau **eine** Stelle (`Instanzrecht`, Vorbild `DarfKuerzelAendern`) entscheidet „darf Anmeldungen sehen“; Feld, Suchtext und Anmeldungs-Abfrage lesen **denselben** Wert, ausgewertet **einmal je Aufruf** | Mutanten: (a) nur `IstSuperadmin` (`DarfBenutzerVerwalten` wiederverwendet) → KSA bekommt das Feld → Z6 rot; (b) nur `Zugang = Sitzung` → MI bekommt das Feld → Z4 rot; (c) Suchtext und Zuschnitt werten **getrennt** aus und ein Haken ändert dazwischen den Wert → S-Zeilen rot | L1 | neu | Muss |
| R2 | **Fail-closed bei unbekanntem Zugang** | `Zugangsart` um einen Wert erweitert (Test über eine vierte Art) bzw. `Zugang` nicht gesetzt | ohne Feld, ohne Anmeldename-Suche; kein `default`-Zweig, der auf Sitzung fällt (`switch` ohne Vorgabe, wirft bei Unbekanntem, wie `Anmeldepflicht.Zugangstext`) | L1 | neu (Vorgabewert am Record) | Muss |
| R3 | **Zwei Typen statt eines Feldes mit `null`** | Der Antwort-Datensatz für Nicht-Superadmin **hat die Eigenschaft nicht**; der des Superadmin trägt sie. Mutant „ein Typ, `anmeldung` null, globale Serializer-Option `WhenWritingNull`“ → fällt bei einer anderen Stelle der API still auf `null` (Z4 liest den Schlüssel) | Z4–Z6 grün **und** der Serializer-Test: keine globale `DefaultIgnoreCondition` nötig | L1, L2 | neu | Muss |
| R4 | **Daten werden nicht gelesen, die nicht gesendet werden dürfen** | Abfragezähler (`Lesezaehlung`) bei 1, 40, 100 je Seite: MI/KMI/KSA/A0-nach-401: **2** Abfragen (Seite, Zahl) und **keine** Berührung von `Anmeldename`/`MussPasswortAendern`/`AngelegtAm` (SQL-Text-Abtastung); SA: **höchstens 3**, die dritte ein Mal je Seite per `PersonId`-Liste aus der ersten Abfrage (nie aus der Anfrage) | Abfragen unabhängig von der Seitengröße (R00093 NFR); Mutante „Anmeldungen immer lesen, Zuschnitt verwirft“ → Zähler MI = 3 → rot | L1 (Zähler) | neu | Muss |
| R5 | Anmeldungs-Abfrage parametrisiert | `PersonId`-Liste als Tabellenparameter oder `@p1…` (nie verketteter Text); Seitengröße 100 → ein Aufruf | keine SQL-Verkettung der Liste; keine 2100-Parametergrenze bei 100 Zeilen | L1 (SQL Server) | neu | Muss |
| R6 | Konsistenz der Zeile | Haken zwischen Seite und Anmeldungen: Benutzer wird angelegt/gelöscht | `anmeldung` und öffentlicher Anmeldewert derselben Zeile widersprechen sich nicht (keine Zeile „ohne“ mit `anmeldung`, keine Zeile „mit“ ohne `anmeldung` beim Superadmin); Empfehlung: die Anmeldung kommt in **derselben** Abfrage oder die Zeile folgt der zweiten | L1 (Haken) | neu | Sollte |

## S — Suche über den Anmeldenamen und Orakel (R00093 K7, US-3)

Eine Probe ist stets das **Paar** „Suchtext T über den Anmeldenamen“ gegen „Suchtext U gleicher Länge ohne Treffer“; erwartet wird **byte-gleich** (Status, Köpfe außer `Date`, Rumpf, **Abfragezahl**). T ∈ {`jbauer`, `alind`}; U z. B. `qqqqqq`/`qqqqq`.

| # | Variante | Akteur | Aufruf | erwartet | Linie | heute | M/S |
|---|---|---|---|---|---|---|---|
| S1 | **Anmeldename gesucht, kein Superadmin** | MI, KMI, **KSA** | `?q=jbauer` und `?q=alind` | 200, `eintraege: []`, `gesamt: 0`, `seite`, `proSeite` — **byte-gleich** zu U (R00093 US-3: „keine Personen gefunden“); Positivkontrolle SA: `gesamt` 1 | L1 (SQL Server), L2 | neu (Name/Kürzel-Suche nur) | Muss |
| S2 | Teilstücke und Schreibweisen | MI, KMI, KSA | `jbau`, `bauer`*, `JBAUER`, `ＪＢＡＵＥＲ`, `jbauer ` (Leerraum), `jbaüer`, `jbauer\t`, `jb` | `jbau`, `JBAUER`, `ＪＢＡＵＥＲ`, `jbauer ` → 0 (kein Namens-/Kürzeltreffer); `bauer`* und `jb` finden „Jonas Bauer“ **rechtmäßig** über Name bzw. Kürzel (Gesamtzahl wie K4), nie mehr; `Tab` innen → 400 `lesen.suche-ungueltig` wie heute; Mutant „Anmeldename-Zweig im gemeinsamen Filter, `@MitAnmeldename = 0` übersehen“ → rot | L1, L2 | neu | Muss |
| S3 | **`gesamt` und Seitenzahl als Orakel** | MI, KSA | `?q=jbauer&seite=1`, `&seite=2`, `&proSeite=1`; `?q=alind&filter=stillgelegte` | Eintragszahl, `gesamt`, `seite`, `proSeite` byte-gleich zu U; „Seite gibt es nicht“-Fall identisch (kein Unterschied zwischen „0 Treffer“ und „0 Treffer, weil nicht berechtigt“) | L1, L2 | neu | Muss |
| S4 | Zählung der Zeilen im Protokoll / Zähler | MI | S1 | `eintraege=0 zeilen=0 abfragen=2` wie U | L1 | neu | Muss |
| S5 | **Reihenfolge verrät nichts** | MI | `?q=` leer, drei Personen gleichen Namens (Name „Jonas Bauer“, Kürzel `jb`, `jb2`, `jb3`, Anmeldenamen in umgekehrter Reihenfolge) | Reihenfolge nur Name (`CI_AS_SC`), dann Kürzel (`BIN2`) — nie Anmeldename, Zustand, Anlegedatum; Mutant `ORDER BY … b.Anmeldename` → rot | L1 (SQL Server) | Regression (`PersonenverzeichnisRepository.cs:36`) | Sollte |
| S6 | Superadmin findet über den Anmeldenamen und sieht **warum** | SA | `?q=jbauer`, `?q=JBAUER`, `?q=ｊｂａｕｅｒ`, `?q=ALIND` | 200, genau die Person, mit `anmeldung.anmeldename` (kein Treffer „aus dem Nichts“); `?q=%`, `?q=_`, `?q=[` sind **gewöhnliche Zeichen** (kein `LIKE`, `CHARINDEX`), also kein Alle-Treffer | L1, L2 | neu | Muss |
| S7 | **Suche in `GET /api/personen-suche` und `GET /api/benutzer-suche`** | MI, KMI, KSA, **SA** | `?q=jbauer`, `?q=alind` | 200, 0 Treffer — **auch für SA** (E2): beide Wege sind Key-fähig, dienen der Auswahl (#106) und kennen heute nur Name und Kürzel; Treffer ohne Feld `anmeldung`; `mitBenutzer` bleibt wie heute; Mutant „gemeinsame Suchfunktion mit Flag“ → rot | L1, L2 | Regression (`SucheKuerzelOderName`) | Muss |
| S8 | Mehrfach- und Überlängen-`q` | MI, SA | `?q=a&q=b`, `?q=` mit 65 Einheiten, mit `\n`, mit Ersatzzeichen allein | 400 `lesen.suche-ungueltig` **vor** der Datenbank (Zähler 0), für alle Akteure gleich (kein Unterschied zwischen SA und MI) | L1, L2 | Regression | Muss |
| S9 | Arbeitsgrenzen beider Seiten der Suche | SA | `q` 64 Einheiten gegen Anmeldenamen längster zulässiger Länge; 1 000 Personen | die gesuchte Seite ist durch 64 Einheiten begrenzt (Bestand); die durchsuchte Seite ist durch die Spaltenlänge begrenzt — **eine** Abfrage, ein Lauf, `OFFSET` ≤ 99 900; kein Anmeldename-Teilstück vergrößert die Arbeit je Anfrage über das Vorhandene | L1 | neu | Sollte |

## L — Filter am Server und Zählung (R00093 K1: 6 = 3 + 1 + 1 + 1)

| # | Variante | Akteur | Aufruf | erwartet | Linie | heute | M/S |
|---|---|---|---|---|---|---|---|
| L1 | Zerlegung der Menge | MI, SA | `filter=` leer / `alle` / `mit` / `ohne` / `agenten` / `stillgelegte` (Wortlaute legt der entwickler fest; **eine** Tabelle) | Einträge 6 / 6 / 3 / 1 / 1 / 1; jede Person in genau einem der vier; `gesamt` je Filter wie die Einträge; für MI wie für SA **dieselben** Zeilen | L1 (SQL Server), L2 | neu | Muss |
| L2 | **Filter hängen nie am Anmeldenamen, Zustand oder Anlegedatum** | MI, KMI, KSA | `filter=…` × `q=jbauer`; jede Filterart gegen `jb` (`muss-passwort-aendern`) und `sa` | `jb` steht bei `mit` wie `mi` (kein Unterschied zwischen „aktiv“ und „muss Passwort ändern“); es gibt **keinen** Filter oder Wert, der Personen nach Passwortpflicht, Anlegedatum oder Anmeldename trennt (Mutant `filter=muss-passwort-aendern` / `zustand=…` → ignoriert oder 400, **nie** wirksam) | L1, L2 | neu | Muss |
| L3 | Öffentlicher Wert gleich für alle | MI, KSA, SA | Zeile `al` | `gelöscht` als **öffentlicher** Wert und `stillgelegt` für alle (PO Z. 225); der Superadmin trägt zusätzlich `anmeldung.zustand = geloescht`; kein Unterschied zwischen „gelöscht“ und „stillgelegt“, der etwas anderes verrät | L1, L2 | neu | Muss |
| L4 | Unbekannter / doppelter / widersprüchlicher Filter | MI, SA | `filter=x`, `filter=mit&filter=ohne`, `filter=mit&art=agent`, `filter=Mit`, `filter=%00`, `Filter=mit` | 400 `lesen.filter-ungueltig` (nach dem Ausweis, **vor** der Datenbank, Zähler 0; für MI und SA gleich); `Filter=mit` (Groß/Klein des Schlüssels) wirkt wie `filter=mit` — nie ein zweites Lesen mit Vorgabe; `art` allein bleibt wie heute (`human`, `agent`, sonst 400 `lesen.art-ungueltig`) | L1, L2 | neu | Muss |
| L5 | Unbekannte Schlüssel wirken nie | MI, KSA | `?anmeldung=1`, `?mitAnmeldung=true`, `?fields=anmeldung`, `?include=anmeldung`, `?superadmin=true`, `?zugang=sitzung`, `?admin=1`, `?callback=f` | Antwort **byte-gleich** zur Anfrage ohne Zusatz (kein Feld, kein 500, kein JSONP) | L2 | Regression (Schlüssel werden ignoriert) | Muss |
| L6 | Seite und Größe | MI, SA | `seite=0`, `1001`, `-1`, `1e2`, `proSeite=0`, `101`, `abc`, doppelt | 400 `lesen.seite-ungueltig` bzw. `lesen.pro-seite-ungueltig`, vor der Datenbank | L1, L2 | Regression | Muss |

## W — Wege, Methoden, Pfade, Köpfe (L2 roh)

| # | Variante | Akteur | Rohes Request-Target / Anfrage | erwartet | heute | M/S |
|---|---|---|---|---|---|---|
| W1 | Pfadvarianten desselben Wegs | MI, KSA | `/API/PERSONEN`, `/api/personen/`, `/api/personen?`, `/api/personen%3Fq=x`, `/api//personen` | dieselbe Regel wie `/api/personen` (Zuschnitt aus dem **Zugang**, nie aus der Schreibweise): kein Feld; `/api//personen` → 404 `weg.unbekannt` ohne Feld | Regression (Pfad ohne Groß/Klein) | Muss |
| W2 | **Punktsegmente auf den Superadmin-Weg** | MI, KMI, KSA | `/api/personen/../benutzer`, `/api/personen/%2e%2e/benutzer`, `/api/personen/..%2fbenutzer`, `/api/personen/./../benutzer-suche?q=jbauer` | Kestrel löst `..` auf (I0108, geprobt): `/api/benutzer` mit MI → 403 `recht.fehlt`; mit KMI/KSA → 403 `anmeldung.sitzung-erforderlich`; **nie** 200; `…%2f…` → 404; die Antwort trägt **nie** einen Anmeldenamen | Regression (Weg ohne `.AuchMitKey()`) | Muss |
| W3 | Methoden | MI, SA | `HEAD`, `OPTIONS`, `POST`, `PUT`, `PATCH`, `DELETE /api/personen`; `POST` mit `X-HTTP-Method-Override: GET`, `?_method=GET` | `HEAD`/`OPTIONS` ohne Rumpf und ohne Feld; `POST` nur der bekannte Anlegeweg (nie Lesen); Override ohne Wirkung; `GET` mit Rumpf ignoriert den Rumpf | Regression | Muss |
| W4 | Kopfzeilen | MI, KSA | `Accept: text/csv`, `application/xml`, `text/html`; `Accept-Encoding: gzip, br`; `Range: bytes=0-10`; `If-None-Match: *`, `If-Modified-Since`; `X-Forwarded-User: sa`, `X-KanbanE-Wer: sa`, `X-Forwarded-For`, `Host` fremd | immer JSON ohne Feld; kein `Content-Range`/`206` auf einem Teil, der das Feld nach vorn zöge; kein `304`; die Köpfe ändern **nie** den Zugang | Regression | Muss |
| W5 | **Antwortköpfe** (Cache und gemischte Sichten) | A0, MI, KSA, SA | 200, 400, 401, 403 | `Cache-Control: no-store` auf **jeder** Antwort des Wegs (auch 401/403/400); **kein** `ETag`, `Last-Modified`, `Vary: Cookie`-abhängiger Cache; `Content-Type: application/json`, `nosniff`; zwei Antworten **derselben Adresse** für SA und MI sind nie austauschbar (zwei Kontexte, zwischen den Aufrufen derselbe Browser-Cache: der zweite Aufruf holt vom Server) | Regression (`Anmeldepflicht.cs:26`); ein neuer `Vary`/`ETag` wäre neu | Muss |
| W6 | `GET /api/wer` und die Aktionsflags | MI, KMI, KSA, SA | `GET /api/wer` | ein neues Flag für **Verwaltungsaktionen der Seite** (Passwort, Verlauf, Löschen, Benutzer mit Anmeldung anlegen) ist **nur** für SA mit Sitzung wahr; für KSA `false` (wie `darfKuerzelAendern`); die Seite zeigt die **Aktionen** nur nach diesem Flag, die **Spalten** nur, wenn die Antwort `anmeldung` trägt (nie nach dem Flag allein, nie leer: R00093 K8, R00094 K1) | neu | Muss |
| W7 | Bestehende Wege unverändert (R00093 Funktionale, R00094 K9) | MI, KMI, KSA, SA | `GET /api/benutzer`, `GET /api/benutzer-suche?q=jbauer` | `GET /api/benutzer`: MI 403 `recht.fehlt`, KMI/KSA 403 `anmeldung.sitzung-erforderlich`, SA 200 (Regression, Bytes unverändert gegenüber `main`); `benutzer-suche` kennt den Anmeldenamen **nicht** (kein Treffer, auch für SA) | Regression | Muss |
| W8 | Fehlerrumpf ohne Echo | MI | 400, 401, 403, 404 dieses Wegs | `{"fehler":"<code>"}`; kein Echo von `q`, Filter, Anmeldename, Kürzel | Regression | Muss |

## A — Zeilenaktionen (I0234: Passwort setzen, Verlauf, Löschen) — Server, nicht Oberfläche

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | heute | M/S |
|---|---|---|---|---|---|---|---|
| A1 | **Aktionen ohne Recht, direkt am Weg** | MI | `PUT /api/benutzer/jb/passwort` `{"passwort":"…"}`, `DELETE /api/benutzer/jb`, `GET /api/benutzer/jb/verlauf`, `…/pk/verlauf`, `…/entw/verlauf`, `…/x1/verlauf` | alle 403 `recht.fehlt` **vor** Körper, Kürzel und Datenbank (kein Unterschied zwischen bekannten und unbekannten Kürzeln: **kein** 404 `benutzer.unbekannt` für MI); Passwort, Sitzungen, Keys, Person unverändert | L1, L2 | Regression | Muss |
| A2 | Aktionen mit Key | KMI, **KSA** | dieselben drei Wege | 403 `anmeldung.sitzung-erforderlich` **vor** jeder Prüfung; nichts geändert (auch der Key des Superadmin ändert kein Passwort und löscht nichts) | L2 | Regression (kein `.AuchMitKey()`) | Muss |
| A3 | Aktionen ohne Ausweis / unter Passwortpflicht | A0, PW | dieselben | 401 bzw. 403 `passwort.wechsel-erforderlich`, nichts geändert | L2 | Regression | Muss |
| A4 | **Ziele, die die Oberfläche nicht anbietet** | SA | `PUT …/sa/passwort`, `DELETE /api/benutzer/sa`, `DELETE …/al` (schon gelöscht), `PUT …/al/passwort`, `PUT …/pk/passwort`, `DELETE …/pk` | 409 `benutzer.superadmin-nur-notweg` / `benutzer.superadmin-nicht-loeschbar` / `benutzer.geloescht`; bei `pk`, `entw`, `x1` 404 `benutzer.unbekannt`; **erkannt am Merkmal Superadmin, nie am Kürzel** (R00094): ein Superadmin mit Kürzel `xx` und ein Mensch mit Kürzel `sa` — die Prüfung folgt dem Benutzer, nicht dem Text | L1, L2 | Regression | Muss |
| A5 | Oberfläche ist kein Schutz | MI (B) | Seite „Benutzer“ von MI, Zeilen aller sechs, Tastatur und Skriptaufruf (`fetch` aus der Konsole) | in keiner Zeile ein Knopf „Passwort setzen“, „Löschen“, „Verlauf“ (auch nicht `disabled`, nicht `hidden` im DOM: **Elementzählung 0**); die Anfragen aus A1 scheitern am Server; SA: Knöpfe nur bei `mi`, `jb` (Passwort, Löschen) und `sa`, `mi`, `jb`, `al` (Verlauf) — R00094 K1, Tabelle aller sechs Zeilen in beiden Sichten | B | neu | Muss |
| A6 | Aktion auf der falschen Zeile (Wettlauf zwischen Zeilen) | SA (B) | Passwort bei `jb` öffnen, Liste lädt neu (sortiert anders), Senden | das Ziel ist die **Kennung der Zeile beim Öffnen** (Kürzel `jb`), nicht die Stelle in der Liste; **genau eine** Anfrage (Doppelklick, 2 s langsamer Server); der Dialog nennt Name **und** Kürzel | B | neu | Muss |
| A7 | Gelöschter Benutzer: Verlauf bleibt, Aktionen gehen nicht | SA | `GET …/al/verlauf` | 200; `PUT …/al/passwort` und `DELETE …/al` 409 `benutzer.geloescht` | L2 | Regression | Muss |
| A8 | Name als Angriffsfläche in den Dialogen | SA (B) | `x1` (Name mit Markup, von MI) in der Zeile, im Dialog „Löschen“ („Benutzer „…“ löschen?“), in `aria-label`, in Meldungen nach der Aktion | **0** `img`-Elemente aus dem Namen, `window.__x` ungesetzt; Text steht wörtlich; Positivkontrolle: der Name steht nachweislich im Rumpf | B | Regression-Muster (`personen.js` `textContent`) | Muss |

## N — Anlegen mit Art (I0235): `+ Benutzer`

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | heute | M/S |
|---|---|---|---|---|---|---|---|
| N1 | **`mi` legt „Mensch mit Anmeldung“ an** | MI | `POST /api/benutzer` mit `{anmeldename, kuerzel, name, passwort}` | 403 `recht.fehlt` vor Körper und Datenbank; keine Person, kein Benutzer, kein Verlauf | L1, L2 | Regression (`Benutzerendpunkt.cs:21`) | Muss |
| N2 | Key legt eine Anmeldung an | KMI, **KSA** | wie N1 | 403 `anmeldung.sitzung-erforderlich`; nichts angelegt | L2 | Regression | Muss |
| N3 | **Massenzuweisung der Art / des Anmeldenamens über den Personenweg** | MI | `POST /api/personen` mit `{kuerzel, name, art}` plus `anmeldename`, `passwort`, `benutzer`, `istSuperadmin`, `istsuperadmin`, `mussPasswortAendern`, `zustand`; `art`: `human`, `mensch`, `benutzer`, `admin`, `Human`, `human ` , `["agent"]`, `null`, `5`; **doppelte Felder** `{"kuerzel":"a","name":"b","art":"agent","art":"human"}` | genau **drei** Felder, `art` genau `human`|`agent` (Bestand: Anzahl der Felder = 3, `Personenendpunkt.cs:156`): jede Abweichung 400 `anfrage.ungueltig` bzw. `art.ungueltig`, **nichts** geschrieben; keine Person mit Benutzer, kein Superadmin-Merkmal; ein neuer Weg für die Art „mit Anmeldung“ nimmt `mi` **nicht** an | L1, L2 | Regression | Muss |
| N4 | Der Dialog schickt „mit Anmeldung“ nie an den Personenweg und umgekehrt | B | je Art genau **eine** Anfrage an den **passenden** Weg (`POST /api/benutzer` nur bei SA und „mit“); Wechsel der Art im offenen Dialog sendet nichts; Doppelklick und 2 s langsamer Server → eine Anfrage | B | neu | Muss |
| N5 | Bestehende Person per „mit Anmeldung“ überschreiben (R00094 K7) | SA | `POST /api/benutzer` mit Kürzel `pk` (Mensch ohne Anmeldung), mit Kürzel `entw`, mit Kürzel `al`, mit Kürzel `sa`, Anmeldename `jbauer` bzw. `JBAUER`/`ｊｂａｕｅｒ` | 409 `benutzer.kuerzel-vergeben` bzw. `benutzer.anmeldename-vergeben`; **kein** Benutzer `pkurz` (keine Teilanlage: Person **und** Benutzer in einer Transaktion), `pk` bleibt ohne Anmeldung; 409 sagt nur „vergeben“, nie wessen | L1 (SQL Server), L2 | Regression | Muss |
| N6 | Vergebene Namen als Orakel — nur für den, der es ohnehin weiß | MI | `POST /api/benutzer` (403, N1) bzw. `POST /api/personen` mit Kürzel von `jb` | MI erfährt über `POST /api/benutzer` **nie** „Anmeldename vergeben“ (403 vor der Prüfung); `POST /api/personen` nennt nur „Kürzel vergeben“ (`person.kuerzel-vergeben`, öffentlich, das Kürzel steht in der Liste) | L2 | Regression | Muss |
| N7 | Erstpasswort | SA | 11 und 129 Zeichen, nur Leerraum, 128 × `a`; `passwort` als Zahl | 400 `passwort.zu-kurz`/`zu-lang`/`anfrage.ungueltig`, nie 500; der Antwortrumpf und das Protokoll nennen das Passwort **nie** (Abtastung; `benutzer.angelegt kuerzel=…` ohne Anmeldename, wie heute); neuer Benutzer hat `MussPasswortAendern` | L1, L2 | Regression | Muss |
| N8 | Anlegen einer Person unter der Grenze | MI | 1 001. Person, viele gleichzeitig | 409 `person.zu-viele`, Zählung unter Sperre (Bestand); nie 500 | L1 | Regression | Sollte |
| N9 | Fremdtext im Namen beim Anlegen | MI | Name 200 Einheiten, `<`, `"`, `&`, `'`, `{{x}}`, `javascript:`; Name 201 | gespeichert wörtlich (200) bzw. 400 `name.ungueltig` (201); Cc/Zl/Zp/Cf an jeder Stelle → 400 | L1, L2 | Regression | Muss |

## U — Umleitung alter Adressen (R00093 K3, R00094 K8, PO Z. 229)

Beides ist reine Oberfläche (`window.location.hash`, `history.replaceState` mit festem Pfad und Abfrage der **eigenen** Seite, `personen.js:220`, `benutzer.js:148`); eine Serverumleitung gibt es nicht — die Zeilen sichern ab, dass es so bleibt.

| # | Variante | Akteur | Alte Adresse (Hash) | erwartet | Linie | heute | M/S |
|---|---|---|---|---|---|---|---|
| U1 | Feste Abbildung, keine offene Weiterleitung | MI, SA (B) | `#/personen?art=agent`, `#/personen?art=human`, `#/instanz/benutzer?q=bauer&seite=2`, `#/instanz/benutzer` | Ziel immer `#/benutzer?…` **derselben Seite** (Ursprung und Pfad unverändert; Zähler der Navigationen zu anderen Ursprüngen 0); `art=agent` → Filter Agenten, `art=human` → Alle, `q` bleibt, Seite 1, Filter Alle; **keine** zusätzliche Anfrage außer dem Lesen | B | neu | Muss |
| U2 | Parameter werden nicht „durchgereicht“ | MI, SA (B) | `#/instanz/benutzer?q=a%26filter%3Dmit&seite=2&proSeite=100000&anmeldung=1&next=//evil.example`; `#/personen?art=agent&art=human`; `#/personen?q=<img src=x onerror=…>`; `#/personen?q=%0A`; `#/personen?q=` mit 65 Einheiten | Zielabfrage wird **aus erlaubten Teilen neu gebaut** (`URLSearchParams`), nie aus der alten Zeichenkette verkettet: `q` bleibt **ein** Wert (`&filter=mit` im Wert wird kodiert, wirkt nicht als Filter), unbekannte Schlüssel (`next`, `anmeldung`, `proSeite`) fallen weg; Überlänge/Steuerzeichen → Seite zeigt den Fehlerzustand der Suche (400 `lesen.suche-ungueltig`), nie ein Skript; Markup im `q` erscheint nur als Text im Suchfeld | B | neu | Muss |
| U3 | Sicht nach der Umleitung | MI (B) | `#/instanz/benutzer` als `mi` | dieselbe Seite „Benutzer“ ohne Anmeldespalten; **keine** Anfrage an `GET /api/benutzer` (kein 403-Kreislauf, kein Hinweis, der Anmeldenamen andeutet); die Einstellungen führen Nicht-Superadmin wie heute nicht dorthin | B | neu | Muss |
| U4 | Suchtext in der Adresse | SA (B) | Suche nach `jbauer`, dann Link kopieren | der Anmeldename steht **nur im Hash** (nie im Pfad oder in einer Abfrage, die zum Server geht); `Referer` einer ausgehenden Navigation trägt keinen Hash; kein `<a href>` mit dem Anmeldenamen im Pfad | B | Regression (Hash) | Sollte |
| U5 | Mehrfach-Umleitung / Schleife | SA, MI (B) | `#/personen?q=x` → `#/benutzer?q=x` → Hashwechsel durch Zurück-Taste | genau eine Verlaufszeile (`replaceState`, kein `pushState`, kein Zusatz im Verlauf der Benutzer, R00094 K8); keine Schleife | B | neu | Sollte |

## P — Protokoll, Meldung, Ereignis

| # | Variante | Akteur | Aufruf | erwartet | Linie | heute | M/S |
|---|---|---|---|---|---|---|---|
| P1 | **Kein Suchtext, Name, Anmeldename im Protokoll** | MI, SA, KSA | `?q=jbauer`, `?q=Bauer`, `?filter=mit`, Fehler `?q=a%0Ab`; Positivkontrolle: der Marker steht in der **Anfrage** | die aufgezeichneten Zeilen (alle Stufen, Sink-Abtastung) enthalten `jbauer`, `alind`, den Namen, `q=` **nie**; `personen.gelesen` nennt Seite, Größe, Filter (Wortlaut-Code), Zahlen, Zugang (Bestand + `filter`) — **nie** `q`, `zugang` bleibt `sitzung`/`key`; `anfrage.beantwortet` nur Pfad (Bestand) | L1 (Sink) | Regression (`Anfragekontext.cs:41`) + neu (Filter) | Muss |
| P2 | Aktionen: nur Kürzel | SA | Passwort setzen, Löschen, Anlegen mit Art | Protokoll `benutzer.passwort-gesetzt kuerzel=…`, `benutzer.geloescht kuerzel=…`, `benutzer.angelegt kuerzel=…`: kein Anmeldename, kein Passwort, kein Hash (Bestand, Matrix I13) | L1 (Sink) | Regression | Muss |
| P3 | Ereignisse und Ereignisstrom | SA, MI | Lesen der Liste | Lesen erzeugt **kein** Ereignis und keine Meldung; Passwort/Löschen/Anlegen erzeugen nur, was heute entsteht — der Anmeldename steht in **keinem** Ereigniswert, der an `mi` geht | L1 | Regression | Muss |
| P4 | Fehlerprotokoll | MI | 400-Fälle mit Anmeldename im Suchtext | `Fehlerprotokoll` nennt Methode, Pfad, Länge, Ausnahmetyp — nie die Abfrage (Bestand) | L1 | Regression | Muss |

## D — Darstellung und Fremdtext (B)

| # | Variante | Akteur | Anlass | erwartet | Linie | heute | M/S |
|---|---|---|---|---|---|---|---|
| D1 | **Spalten je Sicht** (R00093 K8) | MI, KSA-Sicht nicht vorhanden, SA | Seite „Benutzer“ | SA: Spalten Anmeldename, Zustand, Anlegedatum nur in den vier Zeilen mit Benutzer, „—“ mit „Kein Wert“ in den anderen; **MI: die Spalten gibt es nicht**, auch nicht leer, nicht `hidden`, nicht in der Tabellenkopfzeile, nicht für Hilfsmittel (Zählung der `columnheader`/`cell`-Elemente MI = 4 Spalten, SA = 7) | B | neu | Muss |
| D2 | **Anmeldename, Name, Zustand nur als Text** | SA (B) | `x1` (Name `<img src=x onerror="window.__x=1">`, von MI), Name 200 Zeichen mit `"`, `&`, `{{ }}`, `${x}`; ein Benutzer mit Anmeldename am Rand der Regel | **0** `img`/`script`/`on*`-Attribute aus Fremdtext, `window.__x` ungesetzt, kein `innerHTML` mit Fremdtext (Architekturtest `HtmlSenkenTests`-Muster auf die neue Seite: jede `innerHTML`-Zeile benannt); `aria-label` und `title` über `setAttribute` | B, L1 | Regression-Muster | Muss |
| D3 | Zustand nach Zugang schlägt nicht durch | SA, dann MI im **selben Browser** | SA meldet sich ab, MI an, Seite „Benutzer“ ohne Neuladen des Skripts | **keine** Anmeldedaten im DOM, im Zustand des Moduls, in `sessionStorage`/`localStorage`, in der Adresse oder im Verlauf (Abtastung von `jbauer`/`alind` nach Abmelden); der Zähler der API-Anfragen zeigt die **neue** Anfrage | B | neu | Muss |
| D4 | Wiederholtes Lesen, anderer Zugang | SA (B) | Anmeldedaten geladen, Sitzung läuft ab, 401 beim Nachladen | die Seite verwirft **alle** Anmeldedaten und zeigt den Anmeldeweg (wie Bestand), kein Rest im DOM | B | neu | Sollte |
| D5 | Lade- und Fehlerzustand | MI, SA | Server antwortet 500, 403, 401, langsam | Fehlertext des Artboards „Die Benutzerliste konnte nicht geladen werden.“; kein Rumpf, kein Code, kein Anmeldename in der Meldung | B | neu | Sollte |

## V — Verfügbarkeit und Arbeitsgrenze

| # | Variante | Akteur | Aufruf | erwartet | Linie | heute | M/S |
|---|---|---|---|---|---|---|---|
| V1 | Lesen ist begrenzt | A0, MI, SA | `GET` mit `proSeite=100`, `seite=1000`, 64-Einheiten-`q` | höchstens **3** Abfragen (SA) bzw. 2 (andere), höchstens 100 Zeilen, nie unbegrenzte Auflistung; ohne Ausweis wird **nichts** gelesen (Zähler 0) | L1 (Zähler) | Regression | Muss |
| V2 | Tröpfeln und `Connection`-Halten ohne Ausweis | A0 | Kopf 1 Byte je 2 s, 50 parallel auf `GET /api/personen` | kein dauerhaft gebundener Worker über die Kopfzeit des Servers hinaus (Bestand der Kette); das neue Feld ändert nichts | L2 roh | Muster I0102 | Sollte |
| V3 | Anmeldungen-Abfrage bei vielen Zeilen | SA | 100 Zeilen, 1 000 Personen, alle mit Benutzer | eine Abfrage, kein N+1 (Zähler 3 bei 1, 40, 100 je Seite — gleich), kein Ablauf über 2 100 Parameter | L1 (SQL Server) | neu | Muss |

## Mutanten (jeder muss genau die genannte Zeile rot machen)

| Mutant | rot in |
|---|---|
| Recht = `IstSuperadmin` (`DarfBenutzerVerwalten` wiederverwendet) | Z6, R1(a), S1 (KSA), W6 |
| Recht = `Zugang = Sitzung` | Z4, R1(b), S1 (MI) |
| Zwei Auswertungen des Rechts (Zuschnitt und Suche) | R1(c), S-Zeilen mit Haken |
| Vorgabewert `Zugang = Sitzung` im Record bleibt wirksam bei unbekannter Art | R2 |
| `anmeldung: null` für Nicht-Superadmin | Z4, Z5, Z6, R3 |
| Anmeldename-Zweig im gemeinsamen `Filter`, `@MitAnmeldename` ignoriert | S1, S2, S3 |
| gemeinsame Suchfunktion mit Flag auch für `personen-suche` | S7 |
| `ORDER BY … b.Anmeldename` | S5 |
| Filter nach `MussPasswortAendern` | L2 |
| Anmeldungen immer lesen, Zuschnitt verwirft | R4 |
| `SELECT b.*` oder Entität statt Datensatz | Z9, Abtastung |
| Cookie hat Vorrang vor dem Bearer für das Recht | Z3, Z11 |
| `Vary`/`ETag`/`Cache-Control` abgeschwächt auf der neuen Antwort | W5 |
| `q` im Protokoll (`personen.gelesen`) | P1 |
| Umleitung durch Verkettung der alten Abfrage | U2 |
| Spalten per `hidden`/`display:none` statt nicht erzeugt | D1, A5 |
| Aktionen am Kürzel `sa` statt am Merkmal | A4 |
| `innerHTML` mit Namen/Anmeldenamen | D2, A8 |

## Entscheidungen (mit Empfehlung; bis zur Antwort gilt die Empfehlung)

- **E1 — Key des Superadmin.** Entschieden (PO #238 Z. 227): kein Feld, keine Suche über den Anmeldenamen. Die Matrix folgt; die Empfehlung der Matrix ist, den **Zugang** (nicht die Rolle) zur Grenze zu machen (R1).
- **E2 — `GET /api/personen-suche` und `GET /api/benutzer-suche` bleiben ohne Anmeldename, auch für den Superadmin mit Sitzung.** Empfehlung: ja. Beide sind Key-fähig, dienen der Auswahl (#106 Zuständige) und wirken für **jeden** Angemeldeten; ein Flag in der gemeinsamen Suchfunktion wäre die nächste Variante derselben Lücke. Wer den Anmeldenamen sucht, nutzt die Seite. *An den architekt, PO unbetroffen.*
- **E3 — Der öffentliche Anmeldewert (`mit`/`ohne`/`gelöscht`/keiner) trägt einen eigenen Feldnamen, nie unter `anmeldung`.** Empfehlung: z. B. `anmeldungsstand` mit Codes `mit|ohne|geloescht`, beim Agenten fehlend. Sonst ist „das Feld `anmeldung` fehlt“ (R00093) nicht zu prüfen, und die Oberfläche entscheidet die Spalten an einem Feld, das mal da, mal weg ist. *An planer/entwickler.*
- **E4 — Ein Recht für diese Grenze.** Empfehlung: `Instanzrecht.DarfAnmeldungenSehen(benutzer) = IstSuperadmin ∧ Zugang = Sitzung` (Vorbild `DarfKuerzelAendern`), **nicht** `DarfBenutzerVerwalten` (dessen Schutz am Weg ohne `.AuchMitKey()` hängt, der hier fehlt). Das Flag zeigt `GET /api/wer` aus (W6). *An den entwickler.*
- **E5 — Reihenfolge der Abweisungen** am Lesen: Ausweis (401/403) → Form des Filters und `q` (400, vor der Datenbank, für alle Zugänge gleich) → Lesen → Zuschnitt. Empfehlung: so; ein 400 verrät nichts über Anmeldedaten, solange es für SA und MI gleich ausfällt (L4, S8).
- **E6 — `Zugangsart`-Vorgabe.** Empfehlung: der Record verliert den Vorgabewert `Zugangsart.Sitzung` (jede Auflösung nennt den Zugang ausdrücklich, wie es die Passwortpflicht bereits tut, `AngemeldeterBenutzer.cs:4`); falls das nicht gewollt ist, sichert R2 den Fall. *An den architekt.*
- **E7 — Zustand „gelöscht“ für alle.** Entschieden (PO Z. 225): `mi` sieht „gelöscht“ bei `al`. Die Matrix hält fest, dass der Zustandscode `geloescht` nur im Feld `anmeldung` des Superadmin steht und der öffentliche Wert dieselbe Information trägt, die `stillgelegt` schon verrät (L3).
- **E8 — Boards und Keys je Benutzer** (ADR-0057 Festlegung 2): nicht Teil dieser Karte (PO Z. 228). Beim ersten Wunsch ist es ein **zweites** Feld unter `anmeldung`; **dann** wird diese Matrix um die Spalte „Keys eines anderen Benutzers sehen“ (Keys sind Zugang) erweitert — nicht vorher.

## Hinweise an den entwickler (aus der Matrix)

1. **Zuerst K1–K5**, dann die Muss-Zeilen als Tests zuerst (je Zeile einmal rot; Mutanten aus der Tabelle). Die Zeilen Z4–Z6 und S1 laufen als **eine** Tabelle über **alle** Zugänge × **alle** Felder (Allquantor, Abtastung rekursiv).
2. **Recht**: eine benannte Stelle (E4), einmal je Aufruf in einen Wert gegossen (`Anmeldesicht`-Wertetyp o. Ä.), der Feld, Suchtext und Abfrage der Anmeldungen steuert; `switch` über `Zugangsart` ohne `default` auf Sitzung.
3. **Zwei Datensätze** der Antwort (R3), nie `null` + Serializer-Option; Abfragezähler testet R4 für beide Zweige.
4. **SQL**: der Anmeldename-Zweig steht **nur** in der Abfrage des Superadmin (eigene Konstante); `CHARINDEX`, nie `LIKE`; `SELECT` mit benannten Spalten (`sql-stil`); `PersonId`-Liste als Tabellenparameter.
5. **Oberfläche**: Spalten nur, wenn die Antwort `anmeldung` trägt, **nie** erzeugt-und-versteckt; Aktionen nach dem Flag aus `GET /api/wer`; `textContent`/`setAttribute`; Umleitung baut die Abfrage mit `URLSearchParams` aus einer Liste erlaubter Schlüssel.
6. **Proben mit KSA nicht über den Konstruktor** (`AngemeldeterBenutzer(…)` mit Vorgabe), sondern durch einen echten Key über die Auflösung (L2).
7. **Fixture**: Anmeldenamen so wählen, dass sie in keinem Namen und Kürzel stecken (`jbauer`, `alind`) — sonst misst S1 nichts.
8. **I0232 ist kein Freibrief**: sobald die Seite lebt, aber `anmeldung` noch fehlt (Reihenfolge I0232 → I0233), gilt Z4–Z6 trivial; die Zeilen Z1–Z8 und L1–L6 gehören **schon zu I0232** (Filter, Ausweis, Form), die Zeilen R, S, Z9–Z11, D1 zu I0233, A zu I0234, N zu I0235, U zu I0232/I0236.

## Nicht abgedeckt

- **L3 Proxy**: keiner im Projekt.
- **Passwort-Raten über den Anmeldeweg** (`POST /api/sitzung`, Bremse, Prüfplatz): eigene Grenze, Matrix der Anmeldung; hier nur, dass die Liste die **Vorstufe** (Anmeldenamen) nicht liefert.
- **Keys anderer Benutzer sehen/widerrufen** auf der Seite: nicht im Umfang (PO Z. 228).
- **Datenschutz** der Namen und Anmeldenamen (DSGVO): Sammelkarte „Ohne Mensch nicht lösbar“.
- **Täuschende Namen** (Agent nennt sich wie ein Superadmin): Gestaltung/Fachfrage, kein Grenzbruch; die Spalte Anmeldename ist eine eigene Spalte (D1).
- **Zeit als Gate**: Wanduhr nur als Hinweis; verbindlich sind Zähler, Haken, Zeilen und Bytes.
- **Probe gegen eine Instanz**: nicht gefahren (Auftrag: Matrix **vor** dem Bau, kein Build); die Spalte „heute“ ist am Code begründet. Die Zeilen mit „Regression“ gegen `main` bei Baubeginn einmal laufen lassen — jede, die dort nicht wie behauptet antwortet, ist ein Befund.

## Änderungshistorie

| Datum | Änderung | Grund |
|---|---|---|
| 2026-12-05 | Matrix verfasst (Lauf 238-security-reviewer-1) | Angriffsmatrix vor dem Bau I0233 |

## Quellen

R00093 (K1–K8, Funktionale und Nicht-funktionale Anforderungen), R00094 (K1–K9); ADR-0057; ADR-0043; ADR-0045; PO-Entscheidungen #238 (Z. 224–231); WBS I0232–I0236 (B0905–B0927); Berichte `238-planer-1`, `238-architekt-1`; Artboard D0015; Angriffsmatrix-I0134, -I0104, -I0108; Code: `Instanzrecht.cs`, `AngemeldeterBenutzer.cs`, `Anmeldepflicht.cs`, `Schluesselaufloesung.cs`, `Personenendpunkt.cs`, `PersonenverzeichnisRepository.cs`, `BenutzerverzeichnisRepository.cs`, `Benutzerverwaltungsendpunkt.cs`, `Benutzerendpunkt.cs`, `Benutzerpasswortendpunkt.cs`, `Anfragekontext.cs`, `Herkunftsregel.cs`, `Sitzungscookie.cs`, `personen.js`, `benutzer.js` (Stand 0452fa08); OWASP ASVS 4.0.3 V4 (Access Control), V8 (Data Protection); WSTG 4.5; CWE-200, CWE-639, CWE-862, CWE-204 (Antwortunterschied als Orakel).
