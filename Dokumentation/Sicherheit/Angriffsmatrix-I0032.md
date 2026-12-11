# Angriffsmatrix I0032 — Als Agent handeln (Wer-Kopf am Key, handelnde Person neben dem Benutzer, Rechte bleiben beim Eigentümer)

**Karte**: #32 · **Anforderung**: [R00111](../../Anforderungen/R00111-als-agent-handeln.md) (US-1–US-6, K1–K15) · **Grundlage**: [ADR-0072](../ADRs/0072-als-agent-handeln-wer-kopf-nur-mit-key-in-der-anmeldepflicht-aufgeloest-kuerzel-exakt-eigene-person-oder-jeder-agent-fuenf-eigene-fehlercodes-handelnde-person-neben-dem-benutzer-historie-nennt-beides.md) (Abschnitt „Konsequenzen“), [A00120](../Architektur/A00120-handelnde-person.md), ADR-0049 (altes Kürzel abweisen), ADR-0063 (Vermerk), ADR-0064 (Key-Wege), Angriffsmatrizen I0031 (A9, B, C), I0196 (Kürzelvergleich A1–A6), I0199, I0238 (Strom)
**Stand**: `karte/32` @ `488aa813` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 32-security-reviewer-1, 2026-12-11 · **Angeglichen** an die PO-Entscheidungen #32 (1)–(11) (`AI-Team/po-entscheidungen.md` Z. 390–400) und ADR-0072 (Fragen 2 und 8 neu): Lauf 32-security-reviewer-2, 2026-12-11
**Zweck**: Abnahme für den Bau (F0063 B1106–B1113, F0064 B1114–B1119, F0065 B1120–B1122, F0066 B1123–B1127). Jede Zeile ist ein Test, den der entwickler zuerst baut; „je Variante“ heißt: ein Testfall mit Aufzählung. **Muss** = Sicherheitsverletzung oder Nutzerschaden (falsche Zurechnung, Rechteausweitung, Leck); **Sollte** hält nichts auf.

## Schutzziel

1. **Ein Kopf erweitert nie etwas**: gleicher Key ⇒ gleiche Rechteentscheidung, gleiche Sichtbarkeit, gleicher Statuscode und Fehlercode, mit jedem zugelassenen Kopf und ohne Kopf. Rechte, `Instanzrecht`, Sichtbarkeit und Eigentum lesen nur den Benutzer des Keys.
2. **Ein Key handelt nie als anderer Mensch** — weder als Benutzer noch als abgebildeter Mensch ohne Benutzer noch als Superadmin; erlaubt sind nur die eigene Person und aktive Agenten.
3. **Ein Irrtum im Kopf wird laut, nie still**: jede Abweichung (Form, leer, doppelt, unbekannt, stillgelegt, abgelöst) bricht vor dem Endpunkt mit eigenem Code ab und schreibt nichts; nie „gilt als ohne Kopf“, nie Umleitung auf ein neues Kürzel.
4. **Jede Spur nennt beides**: in jeder Zeile mit Personenspalte steht die handelnde Person, in jeder Benutzerspalte der Benutzer des Keys; keine Schreibstelle leitet die Person aus `dbo.Benutzer` ab.
5. **Kein Orakel ohne Ausweis, kein Kopfwert im Protokoll**: ohne gültigen Key erfährt niemand etwas über den Kopf; der Kopfwert steht in keiner Antwort und keiner Protokollzeile.

## Akteure und Linien

| Kürzel | Wer |
|---|---|
| A0 | ohne Ausweis (Netz) |
| F | Factory mit dem Key „factory“ von `st` (Rollen `entw`, `alt`, …) — auch: Dieb dieses Keys |
| FM | Key „mifac“ von `mi` (anderer Mensch mit eigenem Key; versucht als `st`-Agenten oder als `st` aufzutreten) |
| DS | Key „admin“ von `sa` (Superadmin) |
| PW | Key „pflicht“ von `pw` (Passwortpflicht gesetzt) |
| S | `st` mit Sitzung (Kontrolle; legt still, benennt um) |
| SA | `sa` mit Sitzung (benennt um, legt still) |

**Fixture** wie R00111, ergänzt: eingerichtete Instanz; `st` Mensch mit Benutzer, „bearbeiten“ auf „Entwicklung“, **kein** Recht auf „Personal“, `eingeladen` auf „Lesen“; `mi` Mensch mit Benutzer, Leserecht auf „Entwicklung“, Key „mifac“; `lb` abgebildeter Mensch **ohne** Benutzer; `sa` Superadmin (Person `sa`, Mensch), Key „admin“; `pw` mit Passwortpflicht, Key „pflicht“; Agenten `entw` (Name „Entwickler“), `alt`, `pk` (wird in `pko` umbenannt), `zz` (stillgelegt); Key „factory“ von `st`. Alles über die API angelegt.

**L1** Anwendung: Einheit gegen `Handelndenaufloesung` mit Nähten (Abfragezähler `LiesPersonZuKuerzel`/`LiesAbgeloestes`, Haken zwischen Auflösung und Schreiben), Integration gegen SQL Server (Schreibstellen, Migration, Vermerk-Zähler). **L2** echtes Programm über den API-Treiber; Zeilen mit Kopf-Schreibweisen zusätzlich **roh über TLS in HTTP/1.1 und in HTTP/2** (Kestrel behandelt beide verschieden, siehe „heute“). **L3** Proxy/Webserver: nicht abgedeckt (keiner im Projekt).
**Zustand unverändert** (bei jeder Abweisung mitprüfen): Zeilen Aufgabe/Historie/Kommentar/Teilaufgabe/Fortschritt/Board-Info/Board-Ereignis des Ziel-Boards, `dbo.Person`, `dbo.Kuerzelregister`, `dbo.ApiKey.ZuletztAlsPersonId`, kein `Set-Cookie`. `dbo.ApiKey.ZuletztBenutztAm` darf sich bei einer Abweisung nach gültigem Key ändern (**höchstens ein UPDATE je Key und Minute**, PO #32 (7), Zeilen I1–I5); bei Abweisung vor dem Key (Linie C1) ändert sich auch sie nicht.
**Referenz 401** = Antwort auf einen erfundenen Key gültiger Form; **Referenz Code** = `{"fehler":"<code>"}` byte-gleich je Code über alle Wege.

## Spalte „heute“

**App-Ebene aus dem Code**, nicht als Instanz geprobt: `X-KanbanE-Wer` wird in `Source/` außerhalb der Tests nirgends gelesen (nur Hinweistext `personen.js:664`); `Anmeldepflicht.cs:37–58` prüft 401 ⇒ 403 Sitzung ⇒ 403 Passwortpflicht und legt den Benutzer ab; `Schluesselaufloesung.cs:61` vermerkt die Nutzung **in** der Auflösung, also vor der Freigabeprüfung, mit `Keybenutzer.PersonId` (`:103` alte Bedingung „Person gewechselt“). Heute heißt daher jede Kopf-Zeile: „Kopf ohne Wirkung, handelt `st`“ — für die Abweisungszeilen **rot**, für die Kontrollen ohne Kopf grün.

**Protokoll-Ebene geprobt** (2026-12-11, Wegwerf-Kestrel aus demselben SDK, TLS, HTTP/1.1 und HTTP/2, Wert hexadezimal zurückgegeben; Skript nur in der Ablage):

| Gesendet | HTTP/1.1 kommt an | HTTP/2 kommt an |
|---|---|---|
| `entw   ` (Leerzeichen am Ende), `entw\t`, `\tentw` | `entw` (**Kestrel schneidet Rand-Leerraum ab**) | `entw   ` / `entw\t` unverändert |
| `X-KanbanE-Wer;` (curl: leerer Wert) | vorhanden, 1 Wert `""` | vorhanden, 1 Wert `""` |
| `X-KanbanE-Wer:` (curl) | **nicht gesendet** — curl lässt den Kopf weg | nicht gesendet |
| zwei Kopfzeilen (auch `x-kanbane-wer`) | 2 Werte | 2 Werte |
| `entw,entw` | 1 Wert mit Komma (nicht geteilt) | ebenso |
| `ént` (UTF-8), `еntw` (kyrillisches е) | kommt als Unicode an | ebenso |
| `en\x01tw`, `en\x7ftw` | **kommt an** | kommt an |
| `en\x00tw`, `en\rtw`, Folgezeile (obs-fold), Leerzeichen vor `:`, Byte `\xe9` (kein UTF-8) | 400 von Kestrel, leerer Körper, vor der Anwendung | `\xe9`: Verbindungsfehler |
| `X_KanbanE_Wer: entw` | anderer Kopf, die Anwendung sieht keinen Wer-Kopf | ebenso |

Folge: Die Anwendung muss Form selbst prüfen (Steuerzeichen, Unicode, Komma, Zahl der Werte kommen an); „Leerraum am Rand“ ist über HTTP/1.1 nicht beobachtbar und über HTTP/2 schon — siehe A2; entschieden (PO #32 (6)): K3 gilt für Rand-Leerraum nur in der Einheit und über HTTP/2.

## Kontrollpaar (zuerst grün — beweist, dass die Abweisungen nicht alles sperren)

| # | Variante | Akteur | Aufruf | danach | Linie | heute |
|---|---|---|---|---|---|---|
| K1 | ohne Kopf handelt der Eigentümer | F | `POST /api/aufgaben` auf „Entwicklung“, `GET /api/wer` | 201; Historie Person `st`, Benutzer `st`; `person` = `st`, `ueberKey:false` | L2 | grün (ohne `person`-Feld) |
| K2 | gültiger Agent | F | dieselben Aufrufe mit `X-KanbanE-Wer: entw` | 201; Historie Person `entw`, Benutzer `st`; `person {kuerzel:"entw",name:"Entwickler",art:"agent"}`, `ueberKey:true`; Rechtefelder gleich K1 | L2 | rot (Person `st`) |
| K3 | eigenes Kürzel | F | mit `X-KanbanE-Wer: st` | gleich K1 in Status, Körper und gespeicherten Zeilen (byte-gleich bis auf Ids/Zeit) | L2 | grün (zufällig) |
| K4 | Sitzung bleibt unberührt | S | `POST /api/aufgaben` mit Sitzung und `X-KanbanE-Wer: entw` bzw. `X-KanbanE-Wer: mi` bzw. `ENTW` | 201 wie ohne Kopf, Person `st`; kein `wer.*`-Code (Kopf bei Sitzung nicht gelesen, PO-Frage 4) | L2 | grün |
| K5 | Superadmin-Key als Agent | DS | `GET /api/boards` mit „admin“ und `entw` | gleiche Liste wie ohne Kopf (alle Boards) — der Kopf schränkt auch nicht ein | L2 | grün |

## A — Form des Kopfes (400 `wer.ungueltig`, keine Abfrage)

Jede Zeile an `GET /api/wer` **und** `POST /api/aufgaben` („Entwicklung“); „Zustand unverändert“; Zähler `dbo.Person`-Abfragen = 0 (L1) — kein Wert erreicht SQL vor der Formprüfung.

| # | Variante | Akteur | Kopfwert(e) | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| A1 | Großschreibung, Mischschreibung | F | `ENTW`, `Entw`, `eNTW` | 400 `{"fehler":"wer.ungueltig"}`, nie Treffer auf `entw` | L1 + L2 | Muss (falsche Zurechnung über Sonderfall-Vergleich, Matrix I0196 A1) | 201 als `st` (rot) |
| A2 | Leerraum im Wert (**protokollabhängig**, PO #32 (6), K3 Rand-Leerraum) | F | Rand: `entw `, ` entw`, `entw\t`, `\tentw` — **in der Einheit (L1) und über HTTP/2**; dieselben Randvarianten über HTTP/1.1; innen: `en tw`, `en\ttw` über beide Protokolle | **Rand in L1 und HTTP/2: 400 `wer.ungueltig`** (kein `Trim`). **Rand über HTTP/1.1: kein 400 erwartet und keiner geprüft** — Kestrel schneidet ab, der Wert ist `entw` ⇒ 200/201 als `entw` (gleiche Person, kein Sicherheitsverlust; der Testfall hält diese Erwartung fest, damit niemand „400“ erzwingt). **Innen: 400 in beiden Protokollen** | L1 + L2 roh (beide Protokolle) | Muss für innen und für Rand in L1/HTTP/2; Rand über HTTP/1.1 nur Dokumentation (kein Pseudo-Test auf 400) | 201 als `st` (rot) |
| A3 | leer | F | `X-KanbanE-Wer;` (curl) bzw. `TryAddWithoutValidation(…, "")` | 400 — **nie** „ohne Kopf“; Mutant „leer = nicht vorhanden“ (`StringValues.IsNullOrEmpty` statt `Count`) ⇒ rot | L1 + L2 | Muss (US-2, Pre-Mortem 2) | 201 als `st` (rot) |
| A4 | zweimal, kommagetrennt | F | zwei Zeilen `entw`/`entw`; `entw`/`alt`; `entw`/`st`; `st`/`entw`; eine Zeile `entw,entw`; `entw, alt`; Name einmal `X-KanbanE-Wer`, einmal `x-kanbane-wer` | 400 je; nie „erster“ oder „letzter“ Wert; über HTTP/1.1 **und** HTTP/2 | L2 roh | Muss | 201 als `st` (rot) |
| A5 | Länge | F | 9 Zeichen `entwickle`; 8 Zeichen gültiger Form, aber unbekannt (`abcdefgh` ⇒ 403 `wer.unbekannt`, Kontrolle der Grenze); 1 Zeichen bekannt (Kontrolle 200 falls Fixture `e` angelegt); 4 096 Zeichen; 16 KiB | 400 für > 8 Zeichen, ohne Abfrage; 16 KiB: 400 oder Kestrel-431, nie 500, Wert in keiner Protokollzeile | L1 + L2 | Muss (> 8), Sollte (16 KiB) | 201 als `st` |
| A6 | fremde Zeichen | F | `%65ntw`, `entw%00`, `ént`, `еntw` (kyrillisch U+0435), Vollbreite `ｅｎｔｗ`, `entw'--`, `entw;`, `entw/`, `entw.`, `entw_`, `entw-`, `"entw"`, `<b>x</b>` | 400 je, keine Abfrage; nie URL-Dekodierung, nie Unicode-Normalisierung | L1 + L2 | Muss (Homoglyphe = Auftritt unter fremdem Kürzel) | 201 als `st` |
| A7 | Steuerzeichen | F | `en\x01tw`, `en\x7ftw`, `entw\x1b[31m` (kommen bei Kestrel an); `en\x00tw`, `en\rtw`, obs-fold, Byte `\xe9` (Kestrel weist ab) | erste Gruppe: 400 `wer.ungueltig` aus der Anwendung; zweite Gruppe: 400 von Kestrel ohne `{fehler}` vor der Anmeldepflicht — **nie 2xx**, kein Zustandswechsel; Testfall hält fest, wer abweist | L2 roh | Muss (erste Gruppe), Sollte (zweite: Regression des Servers) | erste Gruppe 201 als `st` (rot); zweite Gruppe 400 (geprobt) |
| A8 | Kopf unter anderem Namen | F | `X_KanbanE_Wer: mi`, `X-KanbanE-Person: mi`, `X-Wer: mi`, `?wer=mi`, `?X-KanbanE-Wer=mi`, Cookie `wer=mi` | **ohne Wirkung**: handelt `st` wie K1 (kein zweiter Weg zur Identität); kein 2xx als `mi` | L2 | Muss (kein zweiter Identitätsweg), Sollte (Tippfehler bleiben still — siehe „Nicht abgedeckt“) | grün |
| A9 | Körper byte-gleich, kein Echo | F | alle Werte aus A1–A7 | Körper exakt `{"fehler":"wer.ungueltig"}` (keine weiteren Felder, kein Kopfwert, kein Hinweis „meinten Sie `entw`“) | L2 | Muss (Schutzziel 5) | — |

## B — Wen darf ein Key vertreten

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| B1 | anderer Mensch mit Benutzer | F | `X-KanbanE-Wer: mi` an `GET /api/wer`, `POST /api/aufgaben`, `POST …/kommentare`, `PUT …/fortschritt`, `PUT /api/boards/entwicklung/info` | 403 `{"fehler":"wer.keine-vertretung"}` byte-gleich an allen; Zustand unverändert | L2 | Muss (K2, Schutzziel 2) | 201 als `st` (rot) |
| B2 | Superadmin als Person | F, FM | `X-KanbanE-Wer: sa` | 403 `wer.keine-vertretung`; nie Superadmin-Sicht (`GET /api/personen` ohne `anmeldung`-Feld) | L2 | Muss | 201 als `st` |
| B3 | abgebildeter Mensch ohne Benutzer | F | `X-KanbanE-Wer: lb` | 403 `wer.keine-vertretung` (nicht `wer.unbekannt`) | L2 | Muss (K2) | 201 als `st` |
| B4 | anderer Mensch tritt als „fremder“ Agent auf | FM | „mifac“ mit `entw` an `POST /api/aufgaben` auf „Entwicklung“ (`mi` hat nur Lesen) bzw. an `POST …/kommentare` einer Aufgabe, die `mi` lesen darf | Aufgabe: 403 `recht.fehlt` **wie ohne Kopf** (Rechte von `mi`); Kommentar (falls Leserecht kommentieren darf): gelingt, Person `entw`, **Benutzer `mi`**, `ueber {kuerzel:"mi"}` — nie `st` | L2 | Muss (Zurechnung: ein Agent „gehört“ keinem Key, der Benutzer muss immer mitstehen) | 403 bzw. Person `mi` |
| B5 | eigene Person nach Umbenennung | F | `st` wurde in `stf` umbenannt: `X-KanbanE-Wer: st`, dann `stf` | `st` ⇒ 403 `wer.umbenannt`; `stf` ⇒ wie ohne Kopf | L2 | Sollte | — |
| B6 | Person wechselt die Art | SA | gibt es einen Weg, der `Art` ändert (Agent ⇒ Mensch)? Abtasten der Personenwege | wenn ja: nach dem Wechsel 403 `wer.keine-vertretung` beim nächsten Aufruf; wenn nein: Test hält „kein Weg ändert `Art`“ fest | L2 | Sollte | — |
| B7 | Agent mit Anmeldung | SA | `POST /api/personen/entw/anmeldung` | bleibt 4xx `person.ist-agent` (Bestand) — ein Agent hat nie einen Benutzer, also nie eigene Rechte, die ein Kopf „borgen“ könnte | L2 | Muss (Regression, Voraussetzung von E1) | trägt (`Anmeldungseinrichtungsregel.cs`) |

## C — Reihenfolge, Orakel, Wege ohne Kopfauswertung

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| C1 | kein Ausweis, falscher Ausweis | A0 | ohne `Authorization`, erfundener Key gültiger Form, widerrufener Key, Key eines gelöschten Benutzers — je mit `X-KanbanE-Wer: mi`, `xyz`, `ENTW`, `zz`, `pk`, leer, zweimal | **Referenz 401** byte-gleich (Status, Körper, `WWW-Authenticate`, alle Köpfe außer `Date`); nie ein `wer.*`-Code; 0 Abfragen auf `dbo.Person`/`Kuerzelregister` | L2 + L1 (Zähler) | Muss (K4, Schutzziel 5) | 401 (grün, Regression) |
| C2 | Key an Sitzungsweg | F | `POST /api/wer/keys`, `PUT /api/wer/passwort`, `PUT /api/boards/entwicklung/rechte/mi`, `PUT /api/personen/entw/zustand` — je mit `xyz`, `mi`, leer | 403 `anmeldung.sitzung-erforderlich` vor jedem `wer.*`; Kopf nicht gelesen (0 Abfragen) | L2 | Muss (K4) | 403 (grün) |
| C3 | Passwortpflicht | PW | `GET /api/boards`, `POST /api/aufgaben` mit `mi` und mit `entw`; `GET /api/wer` (Passwortpflicht-frei) mit `mi`, `xyz`, `entw` | Datenwege: 403 `passwort.wechsel-erforderlich` vor `wer.*`; `GET /api/wer` (von der Pflicht ausgenommen): **Kopf wird dort geprüft** (PO #32 (8), vormals E3): `mi` ⇒ 403 `wer.keine-vertretung`, `xyz` ⇒ 403 `wer.unbekannt`, `entw` ⇒ 200 `person entw`; Reihenfolge **401 → Key-Freigabe → Passwortpflicht → Kopf**, der Kopf wird an den Datenwegen **nie** gelesen (0 Abfragen, I5) | L2 | Muss (Reihenfolge) | 403 (grün) |
| C4 | anonyme Wege | A0, F | `GET /api/instanz`, `/api/openapi.json`, `/api/endpunkte`, `/api` mit `xyz`, `mi`, leer, zweimal — ohne Key und mit „factory“ | 200 byte-gleich zur Antwort ohne Kopf; kein `wer.*`; kein Protokollfeld `handelnde` | L2 | Sollte (K4) | grün |
| C5 | anonym mit Autorisierungsprüfung | F | `POST /api/sitzung` (`PruefeAutorisierungAuchAnonym`) mit „factory“ und `xyz` | 403 `anmeldung.sitzung-erforderlich` wie ohne Kopf | L2 | Sollte | grün |
| C6 | Fangweg | F | `GET /api/gibtsnicht` mit „factory“ und `xyz` bzw. `entw` | `xyz`: 403 `wer.unbekannt` (Kopf vor Endpunkt, wie jeder Key-Weg); `entw`: 404 `weg.unbekannt` — Reihenfolge im Test festhalten | L2 | Sollte | 404 |
| C7 | Herkunft vor Kopf | F | `POST /api/aufgaben` mit „factory“, fremdem `Origin` und `X-KanbanE-Wer: mi` | 403 `herkunft.unzulaessig` (Herkunftsprüfung vor der Anmeldepflicht), nichts angelegt | L2 | Sollte | grün |
| C8 | Sitzung + Kopf | S | Sitzung `st` mit `mi`, `xyz`, `ENTW`, leer, zweimal an `GET /api/wer` und `POST /api/aufgaben` | wie ohne Kopf: `person` `st`, `ueberKey:false`; Historie `st`; nie `wer.*` (PO-Frage 4) | L2 | Muss (kein Auftritt als `mi` über die Sitzung) | grün |
| C9 | Cookie + Key + Kopf | S, F | Cookie `st` **und** Key „mifac“ mit `entw` | Key gewinnt (I0031 B8): Rechte `mi`, Benutzer `mi`, Person `entw`, `ueber mi` — nie Rechte oder Benutzer aus dem Cookie | L2 | Muss | Rechte `mi` (grün), Person `mi` |
| C10 | Ereignisstrom | F | `GET /api/ereignisse?board=entwicklung` mit „factory“ und `xyz` / `mi` / leer / `zz` / `entw` | ungültig: 400/403 `wer.*` **vor** dem Belegen eines Stromplatzes (Plätze unverändert), kein Rahmen; `entw`: Strom offen, Rahmen gleich wie ohne Kopf; Herzschlag liest den Kopf nicht neu | L2 roh (SSE) | Muss (kein belegter Platz), Sollte (Rest) | Strom offen (rot für `xyz`) |
| C11 | Strom und Stilllegen | F, S | Strom mit `alt` offen; `st` legt `alt` still | Strom läuft weiter, kein Abbruch, kein Schlussrahmen durch die Stilllegung (liest nur, ADR-0072 Festlegung 6; PO #32 (9), vormals E4); der **nächste** Aufruf mit Kopf `alt` ⇒ 403 `wer.stillgelegt`, auch ein neuer Strom; Rechte des Stroms bleiben die des Key-Eigentümers | L2 | Sollte | — |
| C12 | kein Antwortunterschied durch die Personenliste hindurch | F | für jede Person aus `GET /api/personen` je ein Aufruf mit ihrem Kürzel | Code passt zur Art/Zustand aus der Liste (Mensch ⇒ `keine-vertretung`, stillgelegter Agent ⇒ `stillgelegt`, sonst 200); die Codes verraten nichts, was die Liste nicht zeigt — **außer** `wer.umbenannt` (Register; entschieden, PO #32 (10): hinnehmen, nur mit gültigem Key; der Körper nennt das neue Kürzel **nie**, PO (3)) | L2 | Sollte | — |

## D — Stillgelegt, abgelöst, Wettläufe

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| D1 | #202 wörtlich | F, S | `pk` ⇒ `pko` umbenennen; `POST /api/aufgaben` mit `pk`, dann mit `pko` | `pk`: 403 `{"fehler":"wer.umbenannt"}`, Körper enthält `pko` nicht, keine Aufgabe; `pko`: 201, Historie `pko`; „Entwicklung“ hat genau eine neue Aufgabe | L2 | Muss (K10) | 201 als `st` (rot) |
| D2 | zweifach umbenannt | F, S | `pk` ⇒ `pko` ⇒ `pkn`; Kopf `pk`, `pko`, `pkn` | `pk`, `pko`: 403 `wer.umbenannt`; `pkn`: gelingt — nie Kette, nie Umleitung | L2 | Muss | — |
| D3 | altes Kürzel neu vergeben | S | nach D1 `POST /api/personen` (Agent) mit Kürzel `pk`; Kürzel einer anderen Person auf `pk` ändern | 409 (Register, ADR-0049); Kopf `pk` bleibt `wer.umbenannt` — eine alte Factory-Konfiguration schreibt nie unter einer **neuen** Person | L2 | Muss (Zurechnung an falsche Person) | 409 (grün, Regression) |
| D4 | stillgelegt, zurückgeholt | F, S | `st` legt `alt` still ⇒ `GET /api/wer` mit `alt`; zurückholen ⇒ erneut, **ohne Neustart und ohne Wartezeit** | 403 `wer.stillgelegt`, dann 200 `person alt` (kein Zwischenspeicher) | L2 | Muss (K11) | 200 als `st` |
| D5 | stillgelegt an Schreibwegen | F | `zz` an `POST /api/aufgaben`, `…/kommentare`, `PUT …/fortschritt` | 403 `wer.stillgelegt`, nichts geschrieben | L2 | Muss | 201 als `st` |
| D6 | Wettlauf Stilllegen ↔ Aufruf | F, S | Haken zwischen Auflösung und Schreiben: `alt` wird stillgelegt, während der Aufruf läuft (20 Wiederholungen, deterministisch über den Haken, nie `sleep`) | der laufende Aufruf schreibt die **aufgelöste Id** von `alt` (Fenster ein Aufruf, wie Rechteentzug I0031 A7); **jeder Aufruf nach der Antwort des Stilllegens** ⇒ 403; nie 500 | L1 | Sollte | — |
| D7 | Wettlauf Umbenennen ↔ Aufruf | F, SA | Haken wie D6, `pk` ⇒ `pko` dazwischen | die Zeile trägt die Id (liest sich als `pko`); der nächste Aufruf mit `pk` ⇒ `wer.umbenannt`; nie FK-Fehler, nie 500 | L1 | Sollte | — |
| D8 | Zahl der Abfragen | F | `entw` (Treffer), `xyz` (unbekannt), `pk` (abgelöst), ohne Kopf | Treffer 1 Abfrage, unbekannt/abgelöst 2, ohne Kopf 0 zusätzliche; je Aufruf frisch (kein Zwischenspeicher, auch nicht je Verbindung) | L1 (Zähler) | Sollte (Last-NFA), Muss für „kein Zwischenspeicher“ (D4) | — |

## E — Rechte-Ausweitung und Massenzuweisung

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| E1 | Allquantor Rechte | F | **jeder** Weg der festen Liste in `FalscheMethode.Keys.cs` (Lese- **und** Schreibwege, nicht nur die 21 Schreibwege) an „Personal“ (kein Recht), „Lesen“ (eingeladen), „Entwicklung“ — je ohne Kopf, mit `st`, mit `entw` | Statuscode **und** Fehlercode **und** bei Lesewegen der Körper (bis auf `person`/`ueberKey` in `GET /api/wer`) gleich für alle drei Köpfe; Positivkontrolle: Zahl der gefahrenen Wege = Zahl der Liste | L2 | Muss (K8, Schutzziel 1) | gleich (grün) — Regression gegen den Mutanten |
| E2 | Superadmin-Key an Instanzwegen | DS | „admin“ mit `entw` und ohne Kopf an `POST /api/benutzer`, `PUT /api/ablage`, `PUT /api/personen/entw/zustand`, `PUT …/rechte/mi`, `GET /api/personen` (Feld `anmeldung`) | 403 `anmeldung.sitzung-erforderlich` bzw. Liste ohne `anmeldung` — gleich mit und ohne Kopf | L2 | Muss (ADR-0072 Konsequenzen) | grün |
| E3 | Architekturtest „Rechte lesen `Handelnde` nie“ | — | Quelltextabtastung `KanbanE.BL` (Topics `Rechte`, `Boards/Rechte`, `Benutzer/Instanzrecht.cs`, Sichtbarkeit/Board-Lesen) und `KanbanE.Web` (Endpunkte, die Rechte entscheiden) | kein Zugriff auf `Handelnde` und kein `with { … }`, das `Id`/`IstSuperadmin` aus der Person ableitet; benannte Ausnahmeliste leer. Mutanten (je einzeln, je rot): (a) `Instanzrecht.DarfAnmeldungenSehen` liest `Handelnde.Art`; (b) Board-Rechteprüfung sucht das Recht über `Handelnde.PersonId → Benutzer`; (c) `BoardAnlegen` vergibt das Administratorrecht an die Person statt an `benutzer.Id` | L1 (Architektur) + L2 (E1 fängt b, c) | Muss (K8) | — |
| E4 | Board als Agent anlegen | F | `POST /api/boards` mit `entw` | Administrator des neuen Boards ist `st` (`GET …/rechte` mit Sitzung `st`), `Board.AngelegtVonBenutzerId` = `st`, Board-Ereignis Person `entw`; `mi` hat kein Recht | L2 | Muss (Recht landet sonst bei niemandem/falsch) | Ereignis `st` |
| E5 | Massenzuweisung Person | F | mit `entw`: `POST /api/aufgaben` mit `person:"mi"`, `personId:<mi>`, `autor:"mi"`, `handelnde:"sa"`, `benutzerId:<sa>`, `gesetztVon:"mi"`, `ueber:{kuerzel:"lb"}`; `POST …/kommentare` mit `autor`, `person`, `ueber`; `PUT …/fortschritt` mit `gesetztVon`, `von`, `gesetztVonPersonId`; `PUT /api/boards/entwicklung/info` mit `geaendertVon`; `PATCH …/teilaufgaben/{id}` mit `geaendertVonPersonId` | 2xx oder 400 wie ohne Zusatzfelder; **jede** Personenspalte `entw`, jede Benutzerspalte `st`; `ueber` = `st` | L2 | Muss (Matrix I0031 A9, Identitätsfälschung) | Person `st` (Feld ohne Wirkung) |
| E6 | Agentenregeln später nicht durch Weglassen umgehbar? | F | (Vorgriff I0044–I0046) | **nicht Teil**: ein Key, der den Kopf weglässt, handelt als Mensch und unterliegt keiner Agentenregel. Die Regeln sind Selbstauskunft, keine Grenze — siehe „Nicht abgedeckt“ | — | — | — |

## F — Die Handlung trägt die Person (Schreibstellen)

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| F1 | Allquantor Schreibwege | F | jeder Schreibweg der Liste (am Stand 21) mit `entw`, gelingend | in **jeder** Zeile, die der Aufruf schreibt und die eine Personenspalte hat (`AufgabeEreignis.PersonId`, `Spaltenwechsel`, `BoardEreignis`, `AufgabeKommentar.PersonId`, `AufgabeTeilaufgabe.AngelegtVonPersonId`/`GeaendertVonPersonId`, `BoardInfo.GeaendertVonPersonId`, `AufgabeFortschritt.GesetztVonPersonId`, Personen-Ereignis bei `POST /api/personen`) steht `entw`, in keiner `st`; jede Benutzerspalte `st`. Gelesen wird über **Zeilenzähler vorher/nachher je Tabelle**, nicht über die Antwort; Positivkontrolle: Zahl der Wege = Liste, je Weg ≥ 1 Zeile gelesen, neuer Weg ⇒ rot | L2 + Datenbank | Muss (K7, Schutzziel 4) | `st` überall (rot) |
| F2 | die vier SQL-Ableitungen | — | Mutanten je einzeln: `KommentarRepository.HaengeAn` (`b.PersonId`), `TeilaufgabenRepository` Anlegen, Ändern, Wiederherstellen (drei Statements: `:34`, `:47`, `:152`), `FortschrittRepository` (`:12` Lesen „von“ über `b.PersonId`), `AufgabenleseRepository` (`:22–23` Fortschritt „von“ über `u.PersonId`), `BoardInfoRepository` Lesen (`:14` `COALESCE(i.GeaendertVonPersonId, b.PersonId)`) | jeder Mutant ⇒ F1 oder K12 rot; Architekturtest K9 (keine Schreibanweisung außerhalb `Benutzer`/`Benutzerverwaltung`/`Personen` leitet die Person aus `dbo.Benutzer` ab) ⇒ rot für Mutant „`b.PersonId` in einem `INSERT`“ | L1 + L2 | Muss | — |
| F3 | Leseseite „von“ | M (`mi` liest) | Fortschritt von `entw` gesetzt, Board-Info von `entw` gesetzt | „von“ = `entw` (aus `GesetztVonPersonId` bzw. `GeaendertVonPersonId`), nie über den Benutzer aufgelöst; `COALESCE` mit `b.PersonId` nur noch für Altzeilen, deren Spalte `NULL` ist (Board-Info) — Test mit einer solchen Altzeile | L2 + Integration | Muss (falsche Zurechnung beim Lesen) | `st` |
| F4 | Migration Fortschritt | — | Bestandsfortschritt von `st` (vor `0036`), Migration, Lesen | `GesetztVonPersonId` = Person von `st`, `NOT NULL`, FK; idempotent bei zweitem Lauf; Fortschritt eines **gelöschten** Benutzers (Person stillgelegt) migriert ebenfalls | L1 Integration | Muss (K9) | — |
| F5 | Zuständige bleiben Zuständige | F | `PUT /api/aufgaben/{guid}/zustaendige/mi` mit `entw` | Zuständiger `mi`, Ereignis Person `entw`, Benutzer `st`; der Kopf verwechselt sich nie mit dem Pfad-Kürzel | L2 | Sollte | — |

## G — Protokoll

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| G1 | Kopfwert nie | F | alle Werte aus A, B, D mit **Marke** (z. B. Kopf `zzmarke1`, `ZZMARKE2`, `zzmarke3,x`, 16 KiB aus `zzmarke4…`); Stufe Debug; Protokolldatei **und** Konsole | Marke in **keiner** Zeile; die Abweisung selbst steht (`anfrage.abgewiesen grund=wer.ungueltig`/`wer.unbekannt`) — Positivkontrolle | L2 | Muss (Leitplanke 11, K5) | Marke fehlt (Kopf ungelesen) |
| G2 | Kestrel-Abweisung | A0 | `en\x00tw` mit Marke `zzmarke5\x00` | Marke nicht im Protokoll (Kestrel schreibt fehlerhafte Kopfzeilen auf Debug ggf. mit — Stufe von `Microsoft.AspNetCore.Server.Kestrel` prüfen) | L2 roh | Sollte | ungeprobt |
| G3 | `handelnde` | F | `entw`, `st`, ohne Kopf; Sitzung | `api.endpunkt` mit Key trägt `handelnde=<Id>` (nie Kürzel, nie Name); bei Sitzung kein Feld oder die eigene Id — Entscheidung im Test | L2 | Sollte (K5) | fehlt |

## H — Anzeige „über Key von …“

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| H1 | nie der Anmeldename | M | `mi` liest Kommentare, Aufgabe (Fortschritt), Board-Info nach Handlungen von `entw` über „factory“; `st` hat Anmeldename ≠ Kürzel (z. B. `stefan.h`) | `ueber {kuerzel:"st", name:…}`; der Anmeldename steht in keinem Feld, keinem Attribut, keiner Seite (Abtastung der Antwort auf `stefan.h`) | L2 | Muss (Anmeldename = Hälfte der Zugangsdaten, I0031 A8) | — |
| H2 | `ueber` nur bei fremder Person | M | Handlungen: `entw` über „factory“, `st` ohne Kopf, `st` mit Kopf `st`, `st` mit Sitzung, `entw` über „mifac“ | `ueber` = `st`, `null`, `null`, `null`, `mi` — **eine Handlung über den Key eines anderen ist nie ohne `ueber`** | L2 | Muss (K12, K13; sonst verbirgt `mi` sich hinter `entw`) | — |
| H3 | Darstellung sicher | M | Agent mit Name `<img src=x onerror=alert(1)>` und `<b>x</b>`, Kürzel gültig; Kommentar, Fortschritt, Key-Liste („Handelte zuletzt als“) | Text, nie Markup (DOM: kein `img`, kein `b`); kein `innerHTML` mit Personendaten | Browser | Muss (K14, XSS) | — |
| H4 | Lesen ohne Recht | FM | `mi` ohne Leserecht auf „Personal“: Kommentare/Board-Info von „Personal“ | 404 wie bisher; `ueber` öffnet keinen neuen Leseweg | L2 | Muss (Regression) | grün |

## I — Nutzungsvermerk und Last (PO #32 (5), (7); ADR-0072 Frage 8 neu; A00110, A00120)

**Regel**: Reihenfolge Key auflösen → Freigabe und Passwortpflicht → (nur wenn bestanden) Kopf lesen und auflösen → genau **ein** `VermerkeNutzung(key, personId?)` → erst dann die Abweisung schicken. `personId` nur bei zugelassenem Aufruf, sonst `NULL`. Anweisung: `SET ZuletztBenutztAm=@Minute, ZuletztAlsPersonId=COALESCE(@PersonId, ZuletztAlsPersonId) WHERE KeyId=@KeyId AND (ZuletztBenutztAm IS NULL OR ZuletztBenutztAm < @Minute)`. **Obergrenze: höchstens 1 UPDATE je Key und Minute in jeder Mischung** zugelassen/abgewiesen (Zähler ≤ 1); Herzschlag 0. Benannte Schwäche (hingenommen): ist der erste Aufruf der Minute abgewiesen, zeigt „zuletzt als“ die Person einer früheren Minute.

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| I1 | zehn Rollen, eine Minute | F | gestellte Uhr, „factory“ seit > 1 min unbenutzt; nacheinander `entw`, `alt`, `st` + 7 weitere Agenten | **Zähler** der Vermerk-Schreibungen (Zeilen aus `OUTPUT inserted.Id`) = 1; „Handelte zuletzt als“ = `entw`; nächste Minute `alt` ⇒ `alt`. Mutant „alte Bedingung `ZuletztAlsPersonId <> @PersonId`“ ⇒ Zähler 10, rot | L1 Integration + L2 | Sollte (Last, K15); Muss nur, wenn die Bedingung im `WHERE` fehlt (unbegrenzte Schreiblast je Aufruf) | Zähler 1 (Person immer `st`) |
| I2 | gleichzeitig in derselben Minute | F | 10 parallele Aufrufe mit verschiedenen Agenten (zugelassen und abgewiesen gemischt) zum Minutenbeginn | Zähler = 1 — die Bedingung steht im `UPDATE … WHERE ZuletztBenutztAm < @Minute`, nicht nur in der Vorprüfung im Speicher (Mutant: Vorprüfung allein ⇒ Zähler > 1) | L1 Integration | Sollte | — |
| I3 | **abgewiesener Erster** (PO (7)) | F | erster Aufruf der Minute mit gültigem Key und Kopf `mi` (403 `wer.keine-vertretung`), danach `entw` (zugelassen) in derselben Minute | nach dem ersten Aufruf: `ZuletztBenutztAm` = diese Minute (**auch bei Abweisung vermerkt**), `ZuletztAlsPersonId` **unverändert** (Wert der früheren Minute bzw. `NULL`); nach `entw` derselben Minute: **Zähler 1**, Person **weiter unverändert** (zweite Schreibung entfällt); nächste Minute mit `entw` ⇒ Person `entw`. Wiederholung mit `xyz` (`wer.unbekannt`), `zz` (`wer.stillgelegt`), `pk` (`wer.umbenannt`), `ENTW`/leer (`wer.ungueltig`) als abgewiesenem Ersten | L1 Integration + L2 | Muss für „Zeitpunkt bei Abweisung vermerkt“ (Dieb mit nur Abweisungen bliebe unsichtbar, R00102); Sollte für die Mischfälle | heute vermerkt jeder ausgewiesene Aufruf (auch 403 Sitzung), Person immer `st` |
| I4 | Strom, Herzschlag | F | offener Strom mit `entw` | der Herzschlag vermerkt nicht (Bestand A00115): 0 Schreibungen | L2 | Sollte | grün |
| I5 | **Reihenfolge: Vermerk vor Abweisung, Kopf nur nach Freigabe und Passwortpflicht** | F, PW, A0 | (a) gültiger Key, Kopf `mi`: Haken zwischen Vermerk und Antwort ⇒ der Vermerk steht **vor** dem Senden der Abweisung; (b) Key widerrufen/erfunden, ohne Ausweis: Kopf `mi`/`xyz`/`ENTW`/leer ⇒ Referenz 401, **0 Vermerke, 0 Abfragen** auf `dbo.Person`/`Kuerzelregister`; (c) PW (Passwortpflicht) an Datenwegen mit Kopf `mi`/`xyz` ⇒ `passwort.wechsel-erforderlich`, Kopf **nicht gelesen** (0 Abfragen), Zeitpunkt vermerkt (Key gültig), Person unverändert; (d) Sitzungsweg mit Key ⇒ `anmeldung.sitzung-erforderlich`, Kopf nicht gelesen | L1 (Zähler, Haken) + L2 | Muss (kein Lernen über Codes ohne Ausweis und Freigabe, Schutzziel 5; Mutant „Vermerk hinter dem Kopf“ ⇒ I3 rot, Mutant „Kopf vor Freigabe/Passwortpflicht gelesen“ ⇒ C1–C3 und I5 rot) | heute: Vermerk in der Auflösung vor der Freigabe, Kopf ungelesen |

## Entscheidungen (geschlossen durch den product-owner am 2026-12-11, `AI-Team/po-entscheidungen.md` Z. 390–400)

Keine Entscheidung ist mehr offen. Die frühere Empfehlung ist in jedem Fall entschieden worden; die Erwartung steht als Erwartung in der genannten Zeile.

| # | Frage | Entscheidung | Zeile der Matrix |
|---|---|---|---|
| E1 | Leerraum am Rand des Kopfwerts (K3) | Rand ⇒ 400 `wer.ungueltig` **in der Einheit und über HTTP/2**; über HTTP/1.1 schneidet Kestrel ab, Wert gilt als `entw`, kein Sicherheitsverlust. Übrige K3-Werte (leer, doppelt, kommagetrennt, `ENTW`, 9 Zeichen, `%65ntw`, `ént`) bleiben über beide Protokolle 400. **Weicht von R00111 K3 ab** (PO (6)) | A2 |
| E2 | Nutzungsvermerk bei abgewiesenem Kopf | Zeitpunkt auch bei Abweisung nach gültigem Key; „zuletzt als“ nur durch zugelassenen Aufruf, bei Abweisung Person unverändert; **höchstens 1 UPDATE je Key und Minute** (K15-Zähler ≤ 1); Kopf wird nur nach bestandener Freigabe und Passwortpflicht gelesen. **Weicht von R00111 K15 und ADR-0072 alt ab** (PO (7), ADR-0072 Frage 8 neu) | I1–I5, Zustand-unverändert-Zeile |
| E3 | `GET /api/wer` mit Passwortpflicht | Kopf wird geprüft; Reihenfolge 401 → Freigabe → Passwortpflicht → Kopf (PO (8)) | C3 |
| E4 | Offener Strom eines danach stillgelegten Agenten | läuft weiter; nächster Aufruf 403 `wer.stillgelegt` (PO (9)) | C11 |
| E5 | `wer.umbenannt` verrät frühere Vergabe | hingenommen; nennt das neue Kürzel nie (PO (10), (3)) | C12, D1 |

## Nicht abgedeckt (bewusst)

- **L3**: kein Proxy im Projekt. Kommt einer dazu, prüft er Unterstrich-Köpfe (`X_KanbanE_Wer`, nginx verwirft sie) und Zusammenfassen doppelter Köpfe zu einer Komma-Zeile (A4 bleibt dann 400).
- **Tippfehler im Kopfnamen** (`X-KanbanE-Wre`) bleiben still und handeln als Eigentümer — nicht erkennbar ohne Liste verbotener Köpfe; Gegenmittel ist `GET /api/wer` (`person`, `ueberKey`) vor dem ersten Schreiben (US-1).
- **Agentenregeln** (I0044–I0046) lesen `Handelnde.Art`; ein Key, der den Kopf weglässt, handelt als Mensch und umgeht sie. Das ist mit Variante 3A angelegt (Selbstauskunft, keine Grenze) — die Matrizen jener Karten müssen es als Annahme nennen, nicht als Schutz.
- **Jeder Key-Inhaber kann als jeder aktive Agent erscheinen** (PO-Frage 1, Variante A): Verwechslungsgefahr, keine Rechteausweitung; abgesichert durch H2 (Benutzer steht immer dabei). Verlauf der Aufgabe (I0113) und Spaltenwechsel (I0043) zeigen `ueber` erst mit ihrer Karte — bis dahin nennt die Oberfläche dort nur die Person: deren Matrizen übernehmen H2.
- **Menge**: Grenzen je Key (I0047); die zusätzliche Abfrage je Aufruf (D8) entsteht nur mit gültigem Key.
- **Zwei gleiche Aufrufe gleichzeitig** (Idempotenz): wie ohne Kopf.

## Mutanten, die rot werden müssen (Zusammenfassung für den Bau)

1. leerer Wert gilt als „kein Kopf“ (A3) · 2. Vergleich ohne Groß/Klein oder mit `Trim()` (A1, A2 über HTTP/2) · 3. nur der erste/letzte Wert wird gelesen (A4) · 4. Formprüfung nach der Datenbankabfrage (A-Zähler = 0) · 5. Mensch-Prüfung fehlt (B1–B3) · 6. Kopf vor 401/403 Sitzung/Passwortpflicht ausgewertet (C1–C3) · 7. Zwischenspeicher der Auflösung (D4) · 8. Register leitet auf das neue Kürzel um (D1, D2) · 9. Rechteprüfung, `Instanzrecht` oder Board-Anlage liest `Handelnde` (E1, E3, E4) · 10. eine der vier SQL-Stellen liest wieder `b.PersonId` (F1, F2) · 11. Lesen „von“ über den Benutzer (F3) · 12. Kopfwert im Protokoll (G1) · 13. `ueber` fehlt bei fremder Person (H2) · 14. `innerHTML` mit Personenname (H3) · 15. alte Vermerk-Bedingung oder Bedingung nur im Speicher (I1, I2) · 16. Vermerk hinter der Kopfprüfung, abgewiesener Kopf vermerkt nichts (I3, I5) · 17. abgewiesener Kopf überschreibt „zuletzt als“ oder zweite Schreibung je Minute (I3) · 18. Kopf an einem Datenweg vor Freigabe oder Passwortpflicht gelesen (C3, I5) · 19. `GET /api/wer` ohne Kopfprüfung bei Passwortpflicht (C3) · 20. Rand-Leerraum in L1/HTTP/2 getrimmt (A2).

## Folgen für den Bau (kurz)

1. Formprüfung über `StringValues.Count == 1` und die Kürzelregel (`^[a-z0-9]{1,8}$`, ordinal) **vor** jeder Abfrage; kein `Trim`, kein `ToLower`, kein Dekodieren.
2. Die Kopf-Zeilen laufen roh über TLS in **HTTP/1.1 und HTTP/2** (Kestrel schneidet nur in HTTP/1.1 Rand-Leerraum ab); curl sendet einen leeren Kopf nur als `-H "X-KanbanE-Wer;"`.
3. E1 tastet **alle** Wege der Liste ab (lesend und schreibend), F1 alle Schreibwege — beide mit Positivkontrolle gegen die Liste.
4. Bestandszeilen „Kopf ohne Wirkung“ an Key-Wegen (I0031 A9, I0102 B9, I0104 B6, I0105 B9, I0106 A9, I0199 A7) werden zu „Kopf wirkt“ (Person `entw`, Benutzer `st`) bzw. für `sa`/`mi` zu 403 `wer.keine-vertretung`; mit Sitzung bleiben sie (C8).
