# Angriffsmatrix I0260 — Wer das Board eines Kreises nicht sieht, bekommt weder dessen Namen noch einen Weg, ihn zu erraten

Karte #309 · I0260 Kreis nur für den, der sein Board sieht · R00158 · B1637–B1643 · ADR-0112 · A00144, A00025 · Label sicherheit · Herkunft: Entscheidung 2 der Angriffsmatrix-I0043 (Zeile C3).
Stand: `karte/309` (Kopf `027fddb1`). „heute" ist **am Bestand geprobt**: eigene Kopie des Standes, echte Instanz und echte Test-Datenbank über den API-Treiber der Akzeptanztests, Welt von R00136 (`Sichtbarkeitswelt`) plus `zqx7personal#2` (auf Personal angelegt, auf Entwicklung geteilt), `#3` (nach Entwicklung verschoben) und eine aus `#2` ausgegliederte Aufgabe `Q` (Rohprotokoll: `Probe-heute-I0260.txt`). „(Quelltext)" heißt: nur gelesen, nicht gefahren.

Schutzziel: der Slug eines Boards (frei gewählt, kann `kuendigung-meier` heißen), das ein Leser nicht sieht, steht in keiner Antwort an ihn, und kein Weg bestätigt ihm einen geratenen Slug.
Akteure: A1 `jb` (Eingeladener von Entwicklung, ohne Recht auf Personal; je mit Sitzung **und** mit Key) · A1w `ae` (Administrator von Entwicklung, ohne Recht auf Personal; für Schreibwege) · A2 `fr` ohne Recht auf beide (nur für Zeile B12) · A3 `mi` (sieht beide; Kontrolle) · SA Superadmin ohne Rechtezeile · A0 ohne Konto (Kontrolle: 401 wie heute, nicht Gegenstand).
Linien: L1 Integration gegen die echte Test-Datenbank (Prädikat je Leser und Kreisart, Abfragezähler) · L2 API-Treiber gegen die echte Instanz (Sitzung und Key) · L3 entfällt (kein vorgelagerter Server; Kestrel liefert selbst aus).
Kontrollpaar (muss heute **und** danach gelten, sonst misst die Matrix nichts): **K1** `mi` liest `zqx7personal#2`, `#3` und `Q.quelle` auf allen Wegen mit Nummer (Positivkontrolle des Markers); **K2** `jb` liest `entwicklung#1` und `entwicklung#3` mit Nummer und über Kreisadresse 200; **K3** `jb` bekommt dieselben Aufgaben `#2`/`#3`/`Q` über ihre Guid mit **200** und allen übrigen Feldern wie `mi` (außer `nummer`, `quelle.nummer`, `boards` nach Sicht); **K4** Globaler Kreis `NUM#1` bleibt für `jb` mit Nummer (Welt-Zusatz, herstellbar durch den Superadmin).
Marker: `zqx7personal` (Slug und Textmarker, Welt R00136); gesucht wird in Rumpf **und** Köpfen jeder Antwort.

## A — Ausgabe der Nummer (Lesen)

| # | Variante | Akteur | Anfrage | Erwartet (L2) | heute | M/S | Bubble |
|---|---|---|---|---|---|---|---|
| A1 | Aufgabe über Guid, geteilt (`#2`) | A1 Sitzung, A1 Key | `GET /api/aufgaben/{guid #2}` | 200, `nummer: null`, `zqx7personal` in keinem Rumpf und Kopf | **rot:** `nummer.kreis = "zqx7personal"`, `anzeige = "zqx7personal#2"` | Muss | B1639 |
| A2 | Aufgabe über Guid, verschoben (`#3`; liegt **nicht mehr** auf Personal) | A1 beide | `GET /api/aufgaben/{guid #3}` | 200, `nummer: null` (der Kreis bleibt für immer der erste Slug, ADR-0108) | **rot:** Kreis genannt | Muss | B1638, B1639 |
| A3 | Quelle einer ausgegliederten Aufgabe | A1 beide | `GET /api/aufgaben/{guid Q}` | 200; `quelle` da (Quelle `#2` ist über Entwicklung sichtbar) mit `nummer: null`, Titel und Id unverändert; `Q.nummer` (`entwicklung#4`) bleibt | **rot:** `quelle.nummer.kreis = "zqx7personal"` (Marker im Rumpf) | Muss | B1639 |
| A4 | Karten der Boardsicht und Nachlesen | A1 beide | `GET /api/boards/entwicklung`, `GET …/spalten/{id}/karten`, mit `limit` 1 und über die Fortsetzung | `nummer: null` an `#2` und `#3`, in **jeder** Seite; `entwicklung#1` behält sie | **rot** (Marker in `karten`, `boardsicht`) | Muss | B1639 |
| A5 | Aufgabenliste und ihre Filter | A1 beide | `GET /api/aufgaben`, `?board=entwicklung`, `?label=…`, `?klasse=`, `?zustaendige=`, `?limit=1` + `nach=<weiter>` | `nummer: null` an `#2`/`#3` in jeder Seite; der Cursor trägt weiter nur `Version.Eingang` (Base64 von `1.<n>`), nie Kreis oder Nummer | **rot** (Marker in `liste`, `liste board`); Cursor und Filter geprobt/Quelltext: kein Filter, keine Sortierung und kein Cursor hängt am Kreis (`ORDER BY a.Eingang`) → kein zweiter Kanal | Muss | B1639 |
| A6 | Alle lesenden Wege der Beschreibung (Menge aus `GET /api/endpunkte`) | A1 beide | jeder `GET`-Weg mit gültigen Zielen aus Entwicklung (Guid `#2`, `#3`, `Q`, Spalte, Board, Kreisadresse `entwicklung/1`) | `zqx7personal` in keinem Rumpf, keinem Kopf; Antwort gleicht der Welt ohne die geteilten Aufgaben, **bis auf** die Felder `nummer`/`quelle.nummer` | **rot** | Muss | B1639 |
| A7 | Ereignisstrom und Nachladen nach Zug einer geteilten Aufgabe | A1 | `GET /api/ereignisse?board=entwicklung`, offen, während `mi` `#2` ändert, kommentiert, zieht; danach Boardsicht neu | Rahmen nennen nur Ids (`nummer` im Rahmen ist die **Ereignisnummer**, nicht die Aufgabennummer); keine Aufgabennummer; das Nachladen der Boardsicht ist A4 | Quelltext: `EreignisRepository` kennt keine Aufgabennummer (ADR-0049); im Probefenster kam kein Rahmen an (0 B) → **nicht gefahren**; die Zeile bleibt als Regression im Markerscan A6 | Sollte | B1639 |
| A8 | Teil-NULL (Wirkung eines halben Fixes) | A1 | Boardsicht, Karten, Liste | die Abfrage liefert `Kennung`, `Nummer` **und** `Art` zusammen `NULL`; der Leser der Karte prüft nur `Nummer` (`BoardleseRepository.LiesPlatz`: `hatNummer = !IsDBNull(+4)`, danach `GetString(+3)`): wer nur `Kennung` auf `NULL` setzt, lässt **die Boardsicht von Entwicklung mit 500 abstürzen** | Quelltext (Falle im Bau, kein Befund am Bestand) | **Muss** (Programm nicht bedienbar) | B1639 |
| A9 | Das Leben mit `null`: Karte und Fenster ohne Nummer | A1 | Boardsicht im Browser, Aufgabenfenster `#2` | nichts angezeigt, kein Platzhalter, kein Fehler (`board-sicht.js` `!== null`, `aufgabe-fenster.js`); Zeile ohne Nummer bleibt bedienbar (Fenster öffnen, ziehen) | Quelltext: UI behandelt `null`; PO #309 Frage 2 | Sollte | B1639 |

## B — Die Kreisadresse: **zwei** Wege, ein Orakel

Der Auftrag und R00158 nennen `GET /api/aufgaben/{kreis}/{nummer}`. **Es gibt einen zweiten Direktweg**, der im Befund fehlt: `GET /api/aufgaben/{slug}%23{nr}` (`AufgabeLesen.AusfuehrenAsync` → `EigeneAufgabenadresse` → `LiesKennungImEigenenKreis`, **ohne** Sichtbarkeit in der Auflösung; die Sichtbarkeit der *Aufgabe* kommt erst danach). Auch er sagt `jb` heute 200 mit `zqx7personal#2`. Beide Wege brauchen das Prädikat.

| # | Variante | Akteur | Anfrage | Erwartet (L2) | heute | M/S | Bubble |
|---|---|---|---|---|---|---|---|
| B1 | Kreisadresse `{kreis}/{nummer}`, geteilte Aufgabe | A1 beide | `zqx7personal/2` gegen Kontrolle `gibt-es-nicht/2` | 404 `aufgabe.nicht-gefunden`, **Rumpf und Köpfe gleich** (bis Datum und Anfragekennung); zugleich `GET /api/aufgaben/{guid #2}` 200 | **rot:** 200 mit Aufgabe | Muss | B1640 |
| B2 | dieselbe für `#3` (verschoben) | A1 beide | `zqx7personal/3` | wie B1 | **rot:** 200 | Muss | B1640 |
| B3 | **Rautenform** `slug#nr` (zweiter Weg) | A1 beide | `GET /api/aufgaben/zqx7personal%232` und `%233` gegen `gibt-es-nicht%232` | wie B1 (404, gleich) | **rot:** 200 `zqx7personal#2` (Marker im Rumpf), mit Sitzung **und** Key | Muss | B1640 |
| B4 | Schreibvarianten des Kreises, die **dasselbe** Zeichen meinen | A1 | `zqx7persona%6C/2`, `%7A%71x7personal/2`, `zqx7personal/%32`, `zqx7personal/2/`, `zqx7personal/2?x=1`; für die Raute: `zqx7personal%232/`, `zqx7personal%23%32` | **je Variante** dieselbe Variante des Unbekannten (`gibt-es-nich%74/2`, `gibt-es-nicht/%32` …) als Kontrolle: 404 gleich | **rot:** alle 200 (Marker) | Muss | B1640 |
| B5 | Schreibvarianten, die **nicht** dasselbe Zeichen sind | A1 | `ZQX7PERSONAL/2`, `zqx7personal/02`, `zqx7personal/2%20`, `zqx7personal/-1`, `zqx7personal%2F2`, `zqx7personal%00/2`, `zqx7personal%E2%80%8B/2` (Nullbreite-Raum), `ZQX7PERSONAL%232`, `zqx7personal%2302` | jede gleich der **gleichen Form** mit unbekanntem Kreis (die Form hängt nur am Wert, nie an Recht oder Sichtbarkeit): 400 `aufgabe.ungueltig` hier wie dort | geprobt: alle 400 (30 B wie die Kontrolle `GIBT-ES-NICHT/2`; `%00` 400 mit leerem Rumpf, **die Kontrolle mit `%00` fehlt noch** — der Test fährt sie paarweise) → **grün, bleibt Regression** | Muss (Regression) | B1640 |
| B6 | Unicode-Normalisierung (NFC/NFD) | A1 | Slug mit kombinierendem Zeichen | 400 (Alphabet `[a-z0-9-]`, ASCII) — keine Normalisierung, die auf einen Slug fällt | Quelltext: `Nummernadresse` und `Boardslug` strikt ASCII; Vergleich in SQL `Latin1_General_100_BIN2` (Kreisadresse), **`=` in Standard-Kollation** (Rautenform, `LiesKennungImEigenenKreis`) — für ASCII-Kleinbuchstaben ohne Wirkung, nach Prädikat nicht ändern | Sollte | B1640 |
| B7 | Nummer außerhalb | A1 | `zqx7personal/9999` | 404 gleich (Kreis da, Nummer nicht = Kreis unbekannt) | geprobt: 404 gleich → **grün**, bleibt | Muss (Regression) | B1640 |
| B8 | Mit Key statt Sitzung | A1 Key | B1–B3 | wie mit Sitzung | rot wie B1/B3 | Muss | B1640 |
| B9 | Kontrolle: sichtbare Kreisadresse | A1 | `entwicklung/1`, `entwicklung%231`, `NUM/1` | 200 mit Aufgabe | geprobt `entwicklung/1`, `entwicklung%231`: 200 → grün; `NUM/1` über den Welt-Zusatz | Muss (K2/K4) | B1640 |
| B10 | Kontrolle: `mi` | A3 | `zqx7personal/2`, `zqx7personal%232` | 200 | grün | Muss (K1) | B1640 |
| B11 | **Dieselbe Abfragezahl** für verborgen und unbekannt | A1 | Lesemaß (`abfragen=` im Protokoll / Abfragezähler) für `zqx7personal/2`, `gibt-es-nicht/2`, `zqx7personal%232`, `gibt-es-nicht%232` | je Weg gleich viele Abfragen für verborgenen und unbekannten Kreis (Auflösung **und** Sichtbarkeit in einer Abfrage). Heute zählt die Raute 1 Abfrage (unbekannter Kreis) gegen mehrere (Kreis da, Aufgabe unsichtbar), der Pfad `{kreis}/{nummer}` schon eine | Quelltext: Raute zweistufig (`LiesKennungAsync`, dann `LiesSichtbareDerAufgabe`) → **rot** als Zähler (Zeitorakel im Mikrobereich, ohne Kontopfe nicht ausnutzbar) | Sollte | B1641 |
| B12 | Kein Recht auf irgendein Board | A2 `fr` | B1–B3 | 404 gleich wie unbekannt (nicht 403) | grün (R00136) | Muss (Regression) | B1640 |

## C — Schreibantworten tragen das Aufgabenbild

Alle Schreibwege, die die Aufgabe zurückgeben, lesen über denselben Kopf wie `GET {guid}` (`Aufgabenleseantwort.Aus`): `PATCH /api/aufgaben/{guid}`, `PUT …/zustaendige/{kürzel}`, `PUT …/herkunft/{element}`, `PUT …/signale/{schluessel}`, `…/commits`. Ein Angreifer mit Schreibrecht auf **einem** Board der geteilten Aufgabe (`ae`) bekommt sonst die Nummer auf dem Weg, auf dem er sie nicht lesen soll.

| # | Variante | Akteur | Anfrage | Erwartet | heute | M/S | Bubble |
|---|---|---|---|---|---|---|---|
| C1 | `PATCH` an `#2` | A1w `ae` | `{beschreibung}` | 200, `nummer: null` | **rot:** `kreis: zqx7personal` | Muss | B1639 |
| C2 | `PUT …/zustaendige/ae` an `#2` | A1w | — | 200, `nummer: null` | **rot** | Muss | B1639 |
| C3 | `PUT …/herkunft/kd:abc` an `#2` | A1w | — | 200, kein Marker | **rot** (Marker im Rumpf) | Muss | B1639 |
| C4 | `PUT …/signale`, `…/commits` | A1w | gültiges Signal | 200, kein Marker (dieselbe Kopfabfrage) | Quelltext: derselbe Pfad; Probe mit unbekanntem Signal gab 400 → mit gültigem Signal fahren | Muss | B1639 |
| C5 | Idempotente Wiederholung und Neuanlage | A1w | `POST /api/aufgaben` mit `key`; Wiederholung (200) | `nummer` = Kreis des **Anlageorts** (Entwicklung), nie der eines anderen Boards | geprobt: `entwicklung#6`, Wiederholung 200 gleich → grün (Kreis hängt am Anlageort) | Muss (Regression) | B1639 |
| C6 | `POST …/teilaufgaben/{id}/ausgliedern` aus `#2` | A1w | `{board: entwicklung, version}` | 201, Antwort nennt **nur** die neue Aufgabe mit Kreis des Anlageorts (`entwicklung#5`), keine Quelle | geprobt grün | Muss (Regression) | B1639 |
| C7 | Anlegen auf Personal | A1w | `POST /api/aufgaben` `board: zqx7personal` | 404 `board.nicht-gefunden` (nicht 403) | geprobt grün | Muss (Regression) | — |
| C8 | Rautenform an Schreibwegen | A1w | `PATCH`, `GET …/kommentare`, `PUT …/zustaendige` mit `zqx7personal%232` | 400 (nehmen nur Guid) — kein Treffer, der den Kreis bestätigt | geprobt: 400 → grün | Muss (Regression) | B1640 |

## D — Zustand: Recht, Archiv, Superadmin, Zeit

Das Prädikat wertet jedes Mal neu aus (kein Zwischenspeicher: `Cache-Control: no-store`, SQL je Anfrage). Die Zeilen prüfen den Wechsel **zwischen zwei Anfragen derselben Sitzung/desselben Keys**.

| # | Variante | Akteur | Schritte | Erwartet | heute | M/S | Bubble |
|---|---|---|---|---|---|---|---|
| D1 | Recht erhalten, dann entzogen (offene Sitzung) | A1 | `mi` setzt `jb` auf „eingeladen" bei Personal; `jb` liest `#2` mit Nummer; Entzug; `jb` liest erneut (gleiche Sitzung, gleicher Key) | davor `nummer` da, danach `null`; Kreisadresse davor 200, danach 404 | geprobt: davor und danach Marker → danach **rot** | Muss | B1638 |
| D2 | Recht erst hochgestuft | A1 | Stufe „eingeladen" reicht („ab eingeladen", wie `BoardBIstSichtbar`); „keine Rechtezeile" reicht nicht | wie D1 | Quelltext | Muss | B1637 |
| D3 | Board archiviert | A1, A3 `mi` | `PUT /api/boards/zqx7personal/archivierung`, dann lesen | `jb`: `null`; `mi`: `null` (R00158: „ein archiviertes oder gelöschtes Board sieht kein anderer Leser"); Zurückholen (`DELETE …/archivierung`) bringt die Nummer zurück | geprobt: danach jb und mi **weiter Marker** → rot | Muss (jb) / Sollte (mi) — siehe Entscheidung 1 | B1637 |
| D4 | Board gelöscht (`GeloeschtAm`) | A1 | Board löschen, lesen | `null`, Kreisadresse 404 | Quelltext: `Boardzustand.Aktiv` schließt gelöscht aus | Muss | B1637 |
| D5 | Superadmin ohne Rechtezeile | SA | `#2` über Guid, Kreisadresse, Liste; **auch** nach D3/D4 | sieht die Nummer (R00158: „der Superadmin sieht jedes Board") | geprobt: sieht heute alles → bleibt | Muss (K1-Klasse: falscher Stand = Nutzerschaden) | B1637 |
| D6 | Zwei gleichzeitig (Prüfen-dann-Handeln) | A1 | Entzug in der Datenbank zwischen Auflösung und Lesen der Kreisadresse | entweder 404 oder ganze Aufgabe **ohne** Marker; nie Aufgabe **mit** Nummer nach Entzug | Auflösung und Sichtbarkeit stehen in einer Abfrage, der Kopf in der zweiten → die zweite entscheidet die **Nummer** (Prädikat im Kopf, nicht nur in der Auflösung): Mutant W2/W3 deckt es; deterministisch durch den Haken `nachDemAufloesen`, falls der Entwickler einen setzt | Sollte | B1641 |
| D7 | Slug nie neu vergeben | A1w | Board `zqx7personal` löschen, `ae` legt Board `zqx7personal` an | 409/Ablehnung (`UQ_Board_Slug` zählt gelöschte mit); sonst würde das neue Board die Nummern des alten Kreises „sichtbar" machen | Quelltext: `UQ_Board_Slug` ohne Filter → grün; **Regression**: ein Test, der es festhält | Muss (Regression) | B1638 |

## E — Kosten und Klasse

| # | Variante | Erwartet | heute | M/S | Bubble |
|---|---|---|---|---|---|
| E1 | Abfragezahl je Lesen, Kartenseite (30 Karten mit 0, 1, 10, 30 verborgenem Kreis), Liste (Seite), Aufgabe, Kreisadresse | jedes Mal dieselbe Zahl wie am Bestand; kein Aufruf je Zeile (Zähler am einzigen Lesepunkt, `Abfragenzaehler`) | Zähler vorhanden (`Abfragenzaehler.cs`), noch keine Probe mit verborgenem Kreis | Sollte (Kosten); wird Muss, wenn die Seite wegen n+1 hängt | B1641 |
| E2 | Prädikat an **einer** Stelle | ein Baustein `Kreissichtbarkeit.IstSichtbar`, eingesetzt an allen sechs Stellen (Wächter W1–W6); ein siebter Ort mit `n.Kennung`/`Nummer` im Lesesatz macht den Markerscan A6 rot | Quelltext: heute vier Selects mit `Kennung`/`Nummer` (Kopf, Quelle, Karten, Liste) + zwei Auflösungen | Sollte | B1642 |
| E3 | Beschreibung | der Satz „nur für Leser, die das Board des Kreises sehen" steht an `GET /api/aufgaben/{kreis}/{nummer}`, **an `GET /api/aufgaben/{guid}`** (nimmt die Rautenform) und am Feld `nummer` | Quelltext: R00158 nennt nur den ersten Weg und das Feld | Sollte | B1640 |
| E4 | Protokoll | nach allen Anfragen aus A–C steht `zqx7personal` im Protokoll **nicht** als Ergebnis einer Anfrage von `jb` (Eingabe des Angreifers nur als Vorlage `/api/aufgaben/{kreis}/{nummer}`; Rautenform: Pfad im Protokoll als `{guid}`-Vorlage prüfen — ein roher Pfadanteil `zqx7personal#2` ist Eigeneingabe, kein Leck, aber nach „Benutzereingaben im Log nur als Länge oder Kennung" zu prüfen) | Quelltext: `Pfadfeld` hat die Vorlage für `{kreis}/{nummer}`, **nicht** für die Rautenform; Log `Gelesen` nennt nur Guid | Sollte | B1640 |

## F — Mutanten je Wächter (B1643: fünf sind zu wenig, acht)

Jeder Mutant schaltet **genau eine** Stelle ab (committeter Stand, Kopie in der Ablage, danach `git checkout` + `touch` + erzwungener Neubau). Mindestens ein Test der Zeile muss rot werden; die Spalte sagt welcher.

| # | Wächter (Stelle) | Mutant | muss rot werden | Zeile |
|---|---|---|---|---|
| W1 | `AufgabenleseRepository.LiesKopf`, Hauptauswahl (`n.Kennung, a.Nummer, n.Art`) | Prädikat entfernt | A1, A2, C1–C4, D1 | A1 |
| W2 | `LiesKopf`, `OUTER APPLY quelle` (`qn.Kennung`, `q.Nummer`, `qn.Art`) | Prädikat nur an der Quelle entfernt | A3 | A3 |
| W3 | `BoardleseRepository.Kartenprojektion` (Boardsicht und Nachlesen, **beide** Pfade) | Prädikat entfernt | A4 | A4 |
| W4 | `AufgabenlisteRepository`-Seitenauswahl | Prädikat entfernt | A5 | A5 |
| W5 | `LiesSichtbareKennungImKreis` (`{kreis}/{nummer}`) | Prädikat entfernt | B1, B2, B4, B8 | B1 |
| W6 | **`LiesKennungImEigenenKreis` (Rautenform)** | Prädikat entfernt | B3, B4 (Raute), B8 | B3 |
| W7 | Prädikat, Teil „global ist immer sichtbar" | Zweig entfernt → `NUM#1` verschwindet | K4 (Kontrolle!), B9 | B9 |
| W8 | Prädikat, Teile „aktives Board" und „Superadmin" | je einzeln entfernt (zwei Mutanten) | D3 / D4 bzw. D5 | D3, D5 |
| W9 | Prädikat, Teil „Stufe ab eingeladen" | durch „hat Rechtezeile" ersetzt, durch „Administrator" ersetzt (zwei Mutanten) | D1/D2 bzw. K2 | D2 |
| W10 | Teil-NULL | `Kennung` allein auf `NULL`, `Nummer` bleibt | A8 (Boardsicht 200, kein 500) | A8 |
| W11 | Prädikat ohne `Art`-Vergleich | Slug-Vergleich ohne `n.Art = 'eigen'` | K4/B9 (globaler `NUM`-Kreis gegen Board `num`) | B9 |

Das Kontrollpaar jedes Mutanten: der Mutant lässt K1–K4 grün und macht nur seine Zeile rot — sonst ist es ein Abbruch, kein Wächter. W7 und W11 sind **Mutanten gegen Aussperren des Berechtigten**.

## Entscheidungen (offen, mit Empfehlung)

1. **Superadmin und archiviertes/gelöschtes Board** (R00158 sagt „der Superadmin sieht jedes Board"; `Aufgabensichtbarkeit` nimmt `Aktiv` für alle). **Empfehlung:** Prädikat = „global ODER Superadmin ODER (Board mit diesem Slug aktiv UND Recht ab eingeladen)". Der Superadmin sieht die Nummer auch bei archiviertem Board (er kennt alle Slugs ohnehin); `mi` als Administratorin des archivierten Boards verliert die Nummer bis zum Zurückholen (Wortlaut R00158; PO #86 E4). Sollte-Hinweis: Das ist für `mi` überraschend — ändert nichts an der Sicherheit.
2. **Zweiter Direktweg (Rautenform)** gehört in Umfang, Kriterien und Beschreibung von R00158 und in B1640. **Empfehlung:** beide Auflösungen bekommen **dasselbe** Prädikat in **derselben** Abfrage (Auflösung + Sichtbarkeit, eine Abfrage für unbekannt und verborgen, so wie `{kreis}/{nummer}` es heute schon tut). Das schließt auch B11. Ohne diese Zeile bleibt das Orakel nach dem Bau offen, obwohl alle Kriterien von R00158 grün sind.
3. **Welt-Zusatz** (B1638): `zqx7personal#2`, `#3` und die ausgegliederte Aufgabe so legen, wie die Probe es getan hat (Anlegen auf Personal, zweiter Platz per `NEXT VALUE FOR dbo.PlatzOben`; `Zweitplatz.PlatziereAuchAsync` kollidiert beim Zweitplatz mit `PK_Platz`, sobald Entwicklung schon einen Platz hat — der Entwickler legt den Platz über die Folge). **Empfehlung:** Welt 1 only, wie der Planer entschieden hat.
4. **`null` hat zwei Gründe** (unplatziert / verborgen): akzeptiert (ADR-0112); keine Zeile.

## Nicht abgedeckt

- Ereignisstrom mit echten Rahmen (A7): im Probefenster kam kein Rahmen an; Quelltext und Markerscan A6 stehen dafür ein.
- Timing als Messung: bewusst nicht; B11 ersetzt sie durch den deterministischen Abfragezähler (Lehre „Grenzen, die Arbeit begrenzen", „Timing nur mit Kontrollpaar").
- A0 ohne Konto: 401 unverändert (kein Kreis im Rumpf), nicht Gegenstand.
- Boardlisten, Suche, `GET /api/nummernkreise` (nur Superadmin): nennen Boards, nicht Aufgabennummern — keine Zeile (A00025).
- Das Raten des Slugs über **Boardanlegen** (`409` bei vergebenem Slug) — vermutlich ein Orakel derselben Klasse („Slug eines unsichtbaren Boards"), **nicht geprobt**, nicht dieses Pakets (Anmerkung für eine eigene Prüfung).
