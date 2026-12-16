# Angriffsmatrix I0128 — Aufgabenliste seitenweise: die eigene Aufgabe ohne Board wird sichtbar (Anleger), neue Zahl `gesamt`, neuer Filter `ohneboard` — `AngelegtVonBenutzerId` wird erstmals ein Zugriffsmerkmal

**Karte**: #128 I0128 (Weg F0167 / R00172 / B1844–B1852) · **Folgekarte**: #321 Seite (F0168 / R00173 / B1853–B1860) mit eigenen, gekennzeichneten Zeilen (Abschnitt „Seite“) · **Grundlage**: ADR-0123 mit Nachtrag 2026-12-16, A00151, A00183, A00144 (Sichtbarkeitstest S1–S6), ADR-0089/0097, PO #128 (1)–(4) und Zeilen 591–592, Angriffsmatrix I0035 (Liste, Cursor, Filter — hier nur das Neue), I0090 (nur Sichtbares), I0101/I0102 (Rechte, Reihenfolge)
**Stand**: `karte/128` @ `b509b723` (vor dem Bau; Code unverändert gegen `main`) · **Verfasst**: security-reviewer, Lauf 128-security-reviewer-1, 2026-12-16
**„heute“ ist geprobt**, wo der Bestand die Zeile schon zeigen kann: eigene Instanz (Build von `b509b723`, eigene Datenbank, Port 47328), Welt unten, echter Einstieg (HTTPS, Sitzung und Key). Zeilen, die den neuen Code brauchen, tragen „am Code gelesen“ — rot, weil der Weg fehlt.
**Zweck**: Abnahme für den Bau. Jede **Muss**-Zeile baut der entwickler als Test zuerst (einmal rot gesehen); „je Variante“ heißt: die Aufzählung ist **ein** Testfall aus einer Tabelle. **Sollte** hält nichts auf (eine Zeile im Bericht, keine Karte). Muss nur: Zugriffsgrenze umgangen, Eingabe von außen richtet Schaden an, Geheimnis offen, Datenverlust/falscher Stand/Absturz.

## Schutzziel

1. **Eine Frage, überall dieselbe Antwort**: „Sieht der Aufrufer diese Aufgabe?“ ist `Platz auf einem aktiven, sichtbaren Board` **oder** (`Superadmin` **oder** `Anleger`) **und** `ohne Board`. „Ohne Board“ = auf keinem **nicht gelöschten** Board (archiviertes Board zählt als Board, die Aufgabe bleibt für alle unsichtbar). Die Antwort ist an allen Stellen gleich: Seite (Zweig 1 und 2), Zahl, Nummernweg (`Aufgabensichtbarkeit.IstSichtbar` im SQL), Einzel- und Mengenabfrage (`LiesVerwaisteAufgabe(n)`), `SichtbarePlaetze`, `Bearbeitungsrecht.Gilt`. Heute stehen **drei** SQL-Fassungen der Frage „keine Platzzeile“ (`Aufgabensichtbarkeit.IstSichtbar`, `PlatzRepository.LiesVerwaisteAufgabe`, `…LiesVerwaisteAufgaben`) plus die C#-Fassung (`SichtbarePlaetze.SiehtDieAufgabe`/`Bearbeitungsrecht`); mit der neuen Zählabfrage sind es **fünf** — jede einzeln ist eine Lücke, wenn sie abweicht.
2. **Dritte erfahren nichts**: für `mi` ist jede Antwort — Seite, `weiter`, `gesamt`, GUID, Nummer, Kommentare, jeder Schreibweg, Sammelweg — **Byte für Byte** gleich einer Welt ohne die fremde Aufgabe ohne Board bzw. gleich einer unbekannten GUID (404). Das gilt für Zuständige, für Mitglieder eines gelöschten Boards, für Superadmin-fremde Aufgaben, über Sitzung **und** Key (Eigentümer des Keys zählt, nie `X-KanbanE-Wer`).
3. **`gesamt` ist kein Orakel**: für jeden Aufrufer gleich der Länge der vereinigten Seiten (nie größer); nie zusammen mit `nach`; nur auf Wunsch.
4. **Widersprüche sind 400**, nie eine leere Seite und nie ein Unterschied zwischen sichtbarem, unsichtbarem und unbekanntem Board (`ohneboard`+`board`/`spalte`).
5. **Der Anleger ist ein Zugriffsmerkmal**: `Aufgabe.AngelegtVonBenutzerId` wird nur aus `AngemeldeterBenutzer.Id` des Aufrufers geschrieben, nie geändert, nie aus Körper, Kopf oder Person gelesen. Es gibt heute **einen** Schreiber (`AufgabenRepository.cs:11`) und keinen `UPDATE` der Spalte.
6. **Ein Entzug wirkt auch nach dem Löschen des Boards** (ADR-0046 „Entzug wirkt sofort“): wer das Recht verloren hat, bekommt die Aufgabe nicht durch das Löschen des Boards zurück — **Entscheidung Q1**, Empfehlung B.
7. **Arbeit begrenzt**: Seite ≤ 3 Abfragen, Zahl ≤ 1 zusätzliche, unabhängig von `limit` und von der Zahl der Verborgenen; Zweig 2 liest `limit + 1` Zeilen, nicht die Menge aller Aufgaben.

## Akteure, Welt, Linien

| Kürzel | Wer |
|---|---|
| A0 | ohne Ausweis |
| MI | `mi`, Anleger der eigenen Aufgaben ohne Board (Administrator „Entwicklung“ E) |
| JB | `jb`, Bearbeiter auf E, **Zuständige** an einer Aufgabe von `mi`, Anleger fremder Aufgaben ohne Board |
| MQ | `mq`, Bearbeiter auf E, **`Benutzer.Id` = `Person.Id` des Agenten `entw`** (Identitätsfalle, s. G) |
| DR | `dr`, Administrator „Personal“ P, kein Recht auf E (zweiter „Mandant“) |
| EX | `ex`, Bearbeiter auf E; auf „Altakte 2“ Anleger, **danach Recht entzogen** |
| KE | `ke`, eingeladen auf E (nur lesen) |
| SA | Superadmin (Sitzung) |
| K(x) | Key des Benutzers x; `X-KanbanE-Wer: <Agent>` nur am Key |

**Welt (Marke `MARKE-128-<Name>` im Titel; die Welt entsteht in der Testsprache `Gegeben <person> hat eine Aufgabe ohne Board angelegt`, B1846, und über Zustandsänderungen der echten Wege — nie über SQL, außer dem einen `DELETE` der Platzzeilen):**

| Aufgabe | Anleger | Platzlage | Zustand |
|---|---|---|---|
| S1, S2, S3 | `mi`, `jb`, `mi` (Label `ui`) | E | normal sichtbar |
| Z | `dr` | P | für `mi` fremd (Mandant) |
| O1 | `mi` | keine Platzzeile; Zuständige `jb` | eigene Aufgabe ohne Board |
| O2 | `jb` | keine Platzzeile | fremde Aufgabe ohne Board |
| O3 | `dr` | keine Platzzeile | fremde, anderer Mandant |
| O4 | `mq` | keine Platzzeile | Identitätsfalle |
| G1 | `mi` | nur gelöschtes Board D1 (Anleger hat bei der Löschung noch Recht) | Lesart PO #128 Z. 591: „ohne Board“ |
| G2 | `ex` | nur gelöschtes D2; Recht von `ex` **vor** der Löschung entzogen | Q1 |
| G3 | `jb` | nur gelöschtes D3; `mi` Bearbeiter auf D3 | Mitglied, nicht Anleger |
| G4 | `mi` | gelöschtes D4 **und** E | nicht ohne Board |
| G5 | `mi` | nur gelöschtes D5 | wie G1 |
| R1 | `mi` | nur archiviertes A1 | archiviert zählt als Board |
| R2 | `mi` | archiviertes A1 **und** gelöschtes D5 | archiviert + gelöscht |
| R3 | `mi` | nur A2, erst archiviert, dann gelöscht | wie G1 (Archiv aufgehoben durch Löschen) |

**Linien**: **L1** Integration gegen den Interactor (SQL Server, Projekt-Kollation `Latin1_General_100_CI_AS_SC_UTF8`, Zähler am `SqlVerbindung`, Haken); **L2** echtes Programm über den API-Treiber (Sitzung **und** Key, `Sichtbarkeitswelt`/`Lesewegeabtastung`); **L2b** Browser (nur Abschnitt „Seite“, headless). L3 entfällt: kein vorgelagerter Webserver im Projekt.
**Welt-Regeln (Pflicht, sonst misst die Matrix nichts):**
- **W1** `Benutzer.Id` und `Person.Id` **nie gleich wählen**: vor dem ersten Benutzer eine Person ohne Benutzer und einen Agenten anlegen (`ck`, `entw`), sodass der Anleger `mq` `Benutzer.Id` = `Person.Id` von `entw` trägt. In der Standardwelt (Ids 1–6 gleich) bliebe ein Mutant „vergleicht `PersonId`“ unsichtbar (heute geprobt: alle sechs Paare gleich).
- **W2** Die **verborgene** Aufgabe wird als **letzte** angelegt (oder die Referenzwelt reproduziert die Folge `dbo.AufgabeEingang`); sonst unterscheiden sich `weiter` durch die globale Folge, nicht durch ein Leck (dokumentierte Ausnahme I0035 F5).
- **W3** Die Aufgabe ohne Board entsteht bis I0098/I0129 mit **und** ohne Nummer (Testumgebung behält die Nummer `entwicklung#4`, I0098 legt ohne Kreis an): beide Formen laufen durch Nummernweg bzw. entfallen dort.
- **W4** Jede Zelle „404 byte-gleich“ vergleicht Status, **Rumpf**, Köpfe (`Content-Type`, `Cache-Control`, `X-Content-Type-Options`) und den **Zähler** (Abfragen, gelieferte Zeilen) gegen die unbekannte GUID `11111111-2222-4333-8444-555555555555`.

**Kontrollpaar** (zuerst; muss heute **und** danach gelten, sonst misst die Matrix nichts): K3, K4, K5 (heute grün); K1, K2 (heute rot = der Bau).

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | heute | M/S | Bubble |
|---|---|---|---|---|---|---|---|---|
| K1 | Anleger findet die eigene Aufgabe | MI | `GET /api/aufgaben?limit=50&gesamt=ja` über Sitzung **und** Key; jedem `weiter` folgen | O1 steht einmal in der Anlagefolge mit `boards: []`, `gesamt` = Länge aller Seiten; O2, O3, O4 fehlen; `GET /api/aufgaben/<O1>` 200 | L2 | **rot**: 400 `lesen.filter-ungueltig` (`gesamt` unbekannt); GUID O1 404 (geprobt) | Muss | B1844, B1848, B1850 |
| K2 | Anleger ändert die eigene Aufgabe | MI | `PUT /api/aufgaben/<O1>/fortschritt {"prozent":40}`, `PATCH /api/aufgaben/<O1> {titel, version}` | 200, Stand +1, Lesen zeigt 40 % und den neuen Titel | L2 | **rot**: 404 `aufgabe.nicht-gefunden` (geprobt: Weg liest `SiehtDieAufgabe` = falsch) | Muss | B1845 |
| K3 | Superadmin sieht alle ohne Board | SA | GUID O1–O4; Liste | 200; O1–O4 in der Liste (und G1, G5, R3 **nach** dem Bau, s. B) | L2 | **grün** für O1–O4 (geprobt 200, in der Liste); G-Aufgaben 404 (rot, Lesart) | Muss | B1844 |
| K4 | Normaler Zugriff bleibt | MI, JB, KE | GUID S1, S2, S3, G4; Liste | 200 (KE nur lesen); G4 mit `boards`: nur E (nie das gelöschte D4) | L2 | **grün** (geprobt: mi, jb, ex, ke, mq, sa 200; dr 404) | Muss | — |
| K5 | 404 ist 404 | MI | GUID der unbekannten Aufgabe, O2 (fremd), Z (Mandant) | Status 404, Rumpf `{"fehler":"aufgabe.nicht-gefunden"}` identisch | L2 | **grün** (geprobt, acht Wege byte-gleich, Sammelweg `{"fehler":"aufgabe.nicht-gefunden","eintrag":1}` gleich) | Muss | B1851 |

## A — Parameter `ohneboard` und `gesamt` (Positivliste, Reihenfolge, kein Orakel)

**Heute (geprobt): jede Zeile dieses Abschnitts antwortet 400 `lesen.filter-ungueltig` — auch die gültigen.** Eine 400-Zeile ist deshalb **heute grün aus dem falschen Grund**: jede 400-Zelle braucht ihre **Positivkontrolle** (`ohneboard=ja` allein 200, `gesamt=ja` allein 200, `ohneboard=ja&gesamt=ja` 200) im selben Testfall, sonst geht ein Test grün, ohne dass die Prüfung läuft (Skill `test-ehrlichkeit`).

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | heute | M/S | Bubble |
|---|---|---|---|---|---|---|---|---|
| A1 | gültig | MI, JB, KE, SA | `?ohneboard=ja`, `?gesamt=ja`, `?ohneboard=ja&gesamt=ja`, `?ohneboard=%6Aa` (einmal dekodiert `ja`) | 200; `gesamt`-Feld nur bei `gesamt=ja`, **kein** Feld sonst; `ohneboard=ja` liefert nur Aufgaben ohne Board; wer keine hat: **200 mit leerer Liste**, `weiter` leer — für jeden Aufrufer gleich (nie 403/404) | L1, L2 | rot (400) | Muss | B1847 |
| A2 | Wert falsch | MI | `ohneboard`/`gesamt` ∈ `JA`, `Ja`, `ja ` (Leerzeichen), ` ja`, `true`, `1`, `nein`, leer, `ja,ja`, `%256Aa` (doppelt kodiert), `ja%00`, `j%C3%A1` | 400 `lesen.filter-ungueltig`, Rumpf identisch; nichts geschrieben, keine zweite Abfrage | L1, L2 | 400 (**falscher Grund**) | Sollte | B1847 |
| A3 | doppelt | MI | `ohneboard=ja&ohneboard=ja`, `gesamt=ja&gesamt=ja`, `OhneBoard=ja`, `ohneboard[]=ja`, `ohneboard=ja&ohneboard=nein` | 400 (jeder Name höchstens einmal, Namen ordinal) | L1, L2 | 400 (falscher Grund) | Sollte | B1847 |
| A4 | Widerspruch Board | MI | `ohneboard=ja&board=entwicklung` (sichtbar), `…&board=personal` (unsichtbar), `…&board=altakte-4` (gelöscht), `…&board=gibtesnicht`, `…&board=` (leer), `…&spalte=1`, `…&board=entwicklung&spalte=1` | **400 `lesen.filter-ungueltig` für alle**, Rumpf byte-gleich; **nie** 404 `board.nicht-gefunden`, nie eine leere Seite — die Form wird **vor** der Auflösung der Filterwerte geprüft (Q2); Zähler: keine Abfrage `LiesAufloesung` | L1, L2 | 400 (falscher Grund; Auflösung nicht erreicht) | **Muss** (Orakel: 404 für „gibt es nicht“ gegen leere Seite für „sehe ich nicht“) | B1847 |
| A5 | `gesamt` + Cursor | MI | `gesamt=ja&nach=<gültiger Cursor aus Seite 1>`, `…&nach=MS4z`, `…&nach=müll`, `…&nach=` (leer), `…&nach=<Cursor aus einer SA-Seite>` | 400 `lesen.filter-ungueltig`, Rumpf identisch für gültig und ungültig (kein Orakel über die Cursorgültigkeit) | L1, L2 | 400 (falscher Grund) | Muss, wenn `gesamt` bei `nach` je eine Zahl ab Position liefern könnte; sonst Sollte | B1847 |
| A6 | Reihenfolge der Abweisungen | A0, KE | `ohneboard=ja&board=x` ohne Ausweis; mit Passwortpflicht; mit Key an einem Sitzungsweg | 401 `anmeldung.erforderlich` / 403 `passwort.wechsel-erforderlich` **vor** jeder Parameterprüfung, Rumpf unabhängig vom Parameter | L2 | grün (Regression, I0035 A) | Muss | — |
| A7 | Cursor aus fremder Seite | MI | `nach=<weiter aus der Seite von SA>` (trägt `Eingang` einer Aufgabe, die `mi` nicht sieht); `nach` mit `Eingang` von O2 | 200; nur Sichtbares **unterhalb** dieses Wertes; O2 und jedes Feld von O2 fehlt; Antwort byte-gleich der Referenzwelt ohne O2 (W2); kein Cursor „weil noch Zeilen existieren“ | L2 | grün (I0035 F1, Regression) | Muss | B1851 |
| A8 | Länge, Kodierung | MI | `ohneboard=ja` mit 65 535 Zeichen; Abfragezeichenfolge mit 100 Namen; `%00`, `%FF` im Namen | 400/414 vor der Datenbank; Antwort ≤ wenige hundert Byte | L2 | **grün** (geprobt: 65 000 Zeichen → 414, 100 Namen → 400, `%00` und `%FF` → 400) | Sollte | — |

## B — Die Definition „ohne Board“ gegen jede Platzlage (Wahrheitstabelle, **ein** Testfall über alle Fünf Fassungen)

Aus der Welt und je einer **Produktmenge** (Platzlage × Betrachter) erzeugt; der Test fragt jede Zelle über **alle** Wege (Seite Zweig 1/2, Zahl, Nummernweg, GUID, Einzel- und Mengenabfrage, `SiehtDieAufgabe`, `Bearbeitungsrecht`) und verlangt dieselbe Antwort. Erwartung nach **Entscheidung Q1 = B** (A weicht nur in der Zeile c1′ ab).

| Platzlage (Aufgabe) | Anleger | Mitglied des gelöschten Boards, nicht Anleger | Zuständige ohne Recht | Fremder / anderer Mandant | SA |
|---|---|---|---|---|---|
| c0 keine Platzzeile (O1) | **ja** (lesen, ändern) | — | nein | nein | ja |
| c1 nur gelöschtes D, Anleger hatte Recht (G1, G5) | **ja** | nein (G3: `mi` 404) | nein | nein | **ja** (heute 404 → Lesart PO #128 Z. 591) |
| c1′ nur gelöschtes D, Recht **vorher entzogen** (G2, EX) | **B: nein (404)** · A: ja | — | nein | nein | ja |
| c2 nur archiviertes A (R1) | nein | nein | nein | nein | **nein** (PO #93 unverändert) |
| c3 archiviertes A **und** gelöschtes D (R2) | nein | nein | nein | nein | nein |
| c3′ erst archiviert, dann gelöscht (R3) | ja (wie c1) | nein | nein | nein | ja |
| c4 gelöschtes D **und** sichtbares E (G4) | wer E sieht: ja (normal); Anleger ohne Recht auf E: **nein** | nein | wer E sieht: ja | nein | ja |
| c5 gelöschtes D **und** aktives, für den Anleger unsichtbares X | **nein** | nein | nein | nein | ja (sieht X) |
| c6 nur aktives, für den Anleger unsichtbares X (Anleger ohne Recht) | **nein** (Aufgabe ist nicht ohne Board) | nein | nein | nein | ja |
| c7 zwei gelöschte D1, D2; Recht nur auf D2 | **ja (B)** | nein | nein | nein | ja |
| c7′ zwei gelöschte, Recht auf keinem | **nein (B)** · ja (A) | nein | nein | nein | ja |

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | heute | M/S | Bubble |
|---|---|---|---|---|---|---|---|---|
| B1 | Tabelle oben, **jede** Zelle, **jeder** Weg | alle | Zellen × {Seite `limit=200`, Seite mit `ohneboard=ja`, Zahl, GUID, Nummernweg (nur c1/c3′/c4 haben eine Nummer; O in der Testumgebung auch), `kommentare`, Sammel-`PATCH`, `SiehtDieAufgabe`, `Bearbeitungsrecht`} | die Zelle; „nein“ heißt **404 byte-gleich unbekannt** (W4), „ja“ heißt 200 mit `boards` nur aus **sichtbaren, nicht gelöschten** Boards (c1: `[]`) | L1, L2 | rot für c0, c1, c3′, c7 (Anleger, SA); grün für alle „nein“ (geprobt: G, R, c5/c6-nahe Fälle 404 für jeden, auch SA) | Muss | B1844, B1851 |
| B2 | **Fünf Fassungen, eine Frage** | — | Architekturtest: der Text der Frage („kein Platz auf einem nicht gelöschten Board“) steht **einmal** als Fragment (`Boardzustand.NichtGeloescht` im Join auf `dbo.Board`), alle Fassungen (Seite, Zahl, Nummernweg, `LiesVerwaisteAufgabe`, `LiesVerwaisteAufgaben`) setzen es zusammen; der bestehende `BoardzustandFilterSqlTests` bleibt ohne neue Ausnahme (die drei Ausnahmen in `…Boardteile` entfallen **nicht** ersatzlos: jeder neue Join auf `dbo.Board` trägt den Filter) | L1 | rot (Fassungen divergieren heute: `IstSichtbar` und `LiesVerwaisteAufgabe` fragen „keine Platzzeile“) | Muss (jede Abweichung ist Zugriffsgrenze) | B1844 |
| B3 | Der Nummernweg fragt zweimal | MI, SA | `GET /api/aufgaben/altakte-1/1` (G1), `entwicklung/4` (O1 mit Nummer), `altakte-3/1` (G3 als `mi`) | G1, O1: 200 für `mi`; G3 für `mi`: 404 byte-gleich `altakte-3/99`; derselbe Ausgang wie die GUID desselben Falls — `LiesSichtbareKennungImKreis` (SQL) **und** die zweite Stufe (`LiesGezaehltAsync`) kommen zu **demselben** Urteil | L2 | G1: 404 (rot); G3: 404 (grün) | Muss | B1844 |
| B4 | Zweite Sichtfrage `Platzanzahl > 0` | MI | O1 aus einer Quelle ausgegliedert, deren Quelle `Q` auf E liegt; als Anleger **ohne** Recht auf E lesen; und `Q` selbst eine Aufgabe ohne Board von `mi` | `quelle` nur, wenn der Leser `Q` **sieht** (nie ein Board, das er nicht sieht); für die eigene Quelle ohne Board fehlt der Rückverweis oder steht — nie ein Hinweis auf eine unsichtbare Quelle (`AufgabeLesen.cs:109` fragt `Platzanzahl > 0`, nicht `SiehtDieAufgabe`) | L1 | grün/rot nicht unterscheidbar (Weg fehlt) | Muss (kein Leck); der fehlende Rückverweis für die eigene Quelle ist Sollte | B1844 |

## C — Allquantor: jeder Weg mit Wirkung `aufgabe` erbt die Regel (A00144 S1–S6 um zwei Spalten)

Menge **aus `GET /api/endpunkte`** (nicht aus einer Handliste); **Positivkontrolle**: mindestens 24 Operationen mit Wirkung `aufgabe` (heute geprobt: 24 — `GET`/`PATCH` je Aufgabe und Nummer, `PATCH` Menge, Kommentare `GET`/`POST`, Fortschritt `PUT`/`DELETE`, Herkunft `PUT`/`DELETE`, Commits `POST`, Signale `PUT`/`DELETE`, Reservierung `POST`/`DELETE`, Zuständige `PUT`/`DELETE`, Teilaufgaben `POST`, `PATCH`, `DELETE`, `entfernen`, `wiederherstellen`, `ausgliedern`). Kommt ein Weg hinzu, ist die Zahl eine Untergrenze, die der Test hochzählt.

Spalten der Abtastung: **eigene** (O1, `mi`), **fremde ohne Board** (O2, `mi`), **unbekannt**, **G1 eigene**, **G3 fremde**, **SA**.

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | heute | M/S | Bubble |
|---|---|---|---|---|---|---|---|---|
| C1 | Schreibwege an der eigenen Aufgabe ohne Board | MI (Sitzung, Key) | je Weg ein gültiger Aufruf an O1 und G1 (gültige Körper, `version` aktuell) | 200/201/204 wie an einer Aufgabe auf E; Ausnahme **Nachtrag** (Kommentar mit `nachtrag`, Stufe Administrator): **403 `recht.fehlt`**, nicht 404 (sie sieht, darf nicht — Q5); Stand und Verlauf gezählt (genau ein Ereignis, **keine Meldung** an einen Strom: die Aufgabe hat kein Board) | L1, L2 | rot (404, geprobt `PUT …/fortschritt`, `POST …/kommentare`, `PATCH`, `PUT …/zustaendige/jb`, `POST …/reservierung`, `POST …/teilaufgaben`) | Muss | B1845, B1851 |
| C2 | Schreibwege an der **fremden** Aufgabe ohne Board | MI | dieselben Aufrufe an O2, O3, G3 | **404 byte-gleich** der unbekannten GUID (Rumpf, Köpfe, Zähler); Zustand von O2/O3/G3 unverändert (`Version`, `GeaendertAm`, Zeilen in `AufgabeZustaendige`, `AufgabeEreignis`, `Aufgabe`) | L1, L2 | **grün** (geprobt: 8 Wege byte-gleich) | Muss | B1851 |
| C3 | Sammelweg | MI | `PATCH /api/aufgaben` mit `[S1, O2]`, `[O1, S1]`, `[O1, O2]`, `[O2, unbekannt]`, 5 000 Einträge mit je einer fremden | Fehler trägt den Index des **ersten** unzulässigen Eintrags, Rumpf `{"fehler":"aufgabe.nicht-gefunden","eintrag":n}` **gleich für fremd und unbekannt**; alles oder nichts (S1 unverändert); `[O1, S1]` gelingt; Arbeit unabhängig von der Zahl der fremden (Zähler: zwei Anweisungen für die Plätze, plus die Frage der Waisen als **eine** Mengenabfrage — nie eine je Eintrag) | L1, L2 | `[S1,O2]` grün (geprobt); `[O1,S1]` rot | Muss | B1851 |
| C4 | Lesewege | MI | `GET …/kommentare` (O1, O2, G3), `GET` GUID, Nummernweg | O1: 200 (leere/volle Seite); O2, G3: 404 byte-gleich | L2 | O2, G3 grün; O1 rot | Muss | B1851 |
| C5 | Superadmin an allem | SA | je Weg an O1, O2, G1, G3 | wie bisher (SA darf alles, auch Nachtrag); G1, G3, G5, R3 **neu** 200 (heute 404) | L2 | O: grün; G: rot | Muss | B1844, B1845 |
| C6 | Wege ohne Aufgabenwirkung kennen die Aufgabe nicht | MI | `POST /api/boards/entwicklung/ziehen {"von":"<Spalte>"}`, `bewegen`; `POST /api/aufgaben` mit `key` einer Aufgabe ohne Board | Karten kommen nur aus **Plätzen** des Boards: O1 wird nie gezogen, nie von `key` „wiederholt“ (neue Aufgabe statt 200 mit gespeichertem Stand); Positivkontrolle: die Karte S1 in derselben Spalte wird gezogen | L1, L2 | Weg über Platz — am Code gelesen (`Zug`, `Zugkandidaten`), nicht gefahren | Sollte | B1851 |
| C7 | Key | K(mi), K(jb) | C1/C2 mit Key statt Sitzung | gleiche Ergebnisse; maßgeblich ist der Benutzer des Keys | L2 | geprobt (nur Lesen): Liste byte-gleich zur Sitzung | Muss | B1850, B1851 |

## D — Differenz, Äquivalenz, Zahl (die Allquantoren an der Ausgabe)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | heute | M/S | Bubble |
|---|---|---|---|---|---|---|---|---|
| D1 | **Differenztest** | MI, JB, KE, DR | Welt W0 ohne O2/O3/G3, Welt W1 mit ihnen (W2: zuletzt angelegt); je Aufrufer jede Seite (`limit` 1, 2, 3, 50, 200), `weiter`, `gesamt`, jeder Filter der Positivliste (`board`, `spalte`, `klasse` = Schlüssel/`none`, `signal` = Schlüssel/`any`, `zustaendige`, `label`, `ohneboard`) einzeln und paarweise | **Byte-gleich** in W0 und W1 — Elemente, `boards`, `weiter`, `gesamt`, Fehlertexte, Köpfe; Zähler (Abfragen, gelieferte Zeilen) gleich | L1, L2 | grün (Weg fehlt: nichts Verborgenes sichtbar); wird rot, sobald Zweig 2 den Anleger-Filter verliert | Muss | B1851 |
| D2 | **Äquivalenz der Formen** | alle | je Welt der Produktmenge aus B: Menge der Seiten (alle Cursor) = Menge `{a | SiehtDieAufgabe(a)}` = Menge `{a | Prädikat(a)}` (SQL über alle Aufgaben); `gesamt` = Länge dieser Menge für **jeden** Aufrufer, auch SA (Form „minus“) | gleich in jeder Welt mit eigener **und** fremder Aufgabe ohne Board, mit gelöschten und archivierten Boards, mit Aufgabe auf zwei Boards (10 von 130) | L1 | rot (Zahl fehlt) | Muss: `gesamt` **größer** als die Länge für Nicht-SA (Orakel); kleiner = Sollte | B1849, B1851 |
| D3 | `gesamt` ändert sich nicht | MI | `gesamt=ja` vor und nach: O2 entsteht; O2 wird gelöscht? (kein Weg — stattdessen: neue fremde Aufgabe ohne Board; fremdes Board mit Aufgaben entsteht und wird gelöscht) | `gesamt` für `mi` **unverändert**; für SA +1 | L2 | rot (Zahl fehlt) | Muss | B1849 |
| D4 | Zahl mit Filtern | MI | `gesamt=ja&label=ui` (12 von 122), `&klasse=none`, `&signal=any`, `&zustaendige=jb`, `&board=entwicklung`, `&ohneboard=ja` | gleich der Länge der Seiten desselben Filters; Filter wirkt an **beiden** Zweigen **und** an der Zahl (je Filter ein Mutant, s. Mutanten) | L1, L2 | rot | Muss | B1849 |
| D5 | Reiterzahlen (Seite) | MI | `limit=1&gesamt=ja` ohne Filter für „Alle“ und `limit=1&gesamt=ja&ohneboard=ja` | „Ohne Board“-Zahl = Zahl der **eigenen** (SA: aller) — nie Zahl der Aufgaben ohne Board der Instanz | L2 | rot | Muss | B1849, B1855 |
| D6 | Zählabfrage ohne Cursor | MI | `gesamt=ja` mit `limit=1`, `limit=200` | `gesamt` hängt nicht von `limit` ab (Zähler: gleiche SQL-Menge); 1 gelieferte Zeile für die Zahl | L1 | rot | Sollte | B1849 |

## E — Zwei Zweige: Seiten, Cursor, Grenzen (`UNION ALL`, je `TOP (limit + 1)`)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | heute | M/S | Bubble |
|---|---|---|---|---|---|---|---|---|
| E1 | Lauf über alle Seiten | MI | 122 Aufgaben (130 Karten − 10 doppelte + 2 ohne Board), `limit=50`, dann `1`, `2`, `121`, `122`, `123`, `200` | jede GUID **genau einmal** (auch die auf zwei Boards, auch G4 mit gelöschtem D4), absteigend nach `Eingang`; `weiter` genau dann, wenn eine sichtbare, passende Zeile folgt; **nie** der Cursor einer nicht gelieferten Zeile | L1, L2 | rot (Zweig 2 fehlt) | Muss | B1848 |
| E2 | Zweige disjunkt | MI | Aufgabe in beiden Zweigen denkbar? G4 (D + E), c5 (D + X), c6 | jede Aufgabe in **höchstens einem** Zweig (sonst doppelt in der Seite); Test über die **Zweige einzeln** (Zähler je Zweig), nicht nur über die vereinigte Seite | L1 | — | Muss | B1848 |
| E3 | Grenzen zwischen den Zweigen | MI | Seite endet genau auf der letzten Zeile von Zweig 1, Zweig 2 hat 0/1 Zeile; Seite beginnt in Zweig 2; alle Zeilen aus Zweig 2 | `weiter` leer bzw. gesetzt wie in I0035 F3; keine Zeile doppelt, keine fehlt (Zweige mischen nach `Eingang`, nicht „erst Zweig 1, dann 2“) | L1 | rot | Muss (falscher Stand = Zeile fehlt) | B1848 |
| E4 | `ohneboard=ja` nur Zweig 2 | MI, SA | `?ohneboard=ja&limit=1` über die Seiten | MI nur ihre Aufgaben ohne Board (O1, G1, G5, R3), SA alle (O1–O4, G1, G2, G3, G5, R3); keine Aufgabe auf einem Board; **Zähler: Zweig 1 wird nicht gelesen** | L1, L2 | rot | Muss | B1848 |
| E5 | Mit `board`/`spalte`/Filter nur Zweig 1 | MI | `?board=entwicklung`, `?board=entwicklung&spalte=1` | Zweig 2 liefert **nie** eine Aufgabe (eine Aufgabe ohne Board liegt auf keinem Board); nicht „Zweig 2 ohne Filter“ — die Aufgabe O1 erscheint nie unter `board=entwicklung` (Mutant M5) | L1, L2 | grün (Weg fehlt), wird rot beim Bau, wenn der Filter in Zweig 2 fehlt | Muss | B1848 |
| E6 | Anleger ohne Recht auf das Board seiner Aufgabe | EX | `ex` legt auf E an und verliert das Recht; Aufgabe liegt weiter auf E | **nicht** in der Liste, GUID 404 (c6: die Aufgabe hat ein Board; kein Anleger-Weg) | L2 | grün (geprobt-analog: nur nicht gelöschte Plätze sichtbar) | **Muss** (sonst hebt der Anleger jeden Entzug auf) | B1844, B1851 |
| E7 | Eingang-Lücken | MI | Cursorwerte aufeinanderfolgender Seiten | dokumentierte Ausnahme (I0035 F5): globale Folge; **kein weiteres Feld**, das Verborgenes zählt (`gesamt`, `weiter`) | L2 | Ausnahme | Sollte | — |

## F — Entzug, Löschen, Archiv, Stilllegen: Lebenszyklus (Q1)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | heute | M/S | Bubble |
|---|---|---|---|---|---|---|---|---|
| F1 | **Q1: Anleger mit entzogenem Recht, Board später gelöscht** | EX | `ex` legt auf D2 an; Administrator `DELETE /api/boards/altakte-2/rechte/ex` (204); danach `GET <G2>` → 404; Administrator `DELETE /api/boards/altakte-2` (200); `GET <G2>`, Liste, `gesamt`, `kommentare` | **B (Empfehlung): 404 byte-gleich unbekannt, nicht in Liste, nicht in `gesamt`** — das Recht auf einem **gelöschten** Board der Aufgabe fehlt. A: 200 mit Beschreibung, Kommentaren, Verlauf **anderer** (auch nach dem Entzug geschriebener) | L1, L2 | **geprobt: 404** (grün für B, rot für A) | **Muss bei B** (Zugriffsgrenze: der Entzug wird durch ein fremdes Ereignis aufgehoben); bei A als bewusst angenommen Sollte — dann steht der Satz im Beschreibungstext der Aufgabenliste | B1844 |
| F2 | Anleger mit Recht bei der Löschung | MI | G1: `mi` behält Recht auf D1, Administrator (`mi`) löscht | 200 für `mi`, `boards: []`; für `jb` (Mitglied, nicht Anleger): 404 | L2 | rot (404) | Muss | B1844 |
| F3 | Recht nach der Löschung entziehen | MI, SA | `DELETE /api/boards/altakte-1/rechte/mi` und `GET …/rechte` am **gelöschten** Board | **404 `board.nicht-gefunden` auch für SA** (geprobt): ein Recht auf einem gelöschten Board lässt sich nie mehr entziehen; **Q1-Rest bei B**: die `BoardRecht`-Zeilen gelöschter Boards bleiben stehen (geprobt, sieben Zeilen, `ex` fehlt wegen des Entzugs vor der Löschung) und sind die einzige Quelle für B; der Rest-Zugang des Anlegers endet nur mit dem Löschen seines Benutzers (F7) — **Sollte-Hinweis** an den PO: gewollt? | L2 | geprobt (404) | Sollte | B1844 |
| F4 | Bestandsdaten beim Ausrollen | — | Datenbank mit Aufgaben auf **bereits gelöschten** Boards, Anleger ohne Recht auf dem Board (Altbestand, `kanbanE_Demo`-ähnlich) | **B: unsichtbar**, A: die Aufgaben werden **rückwirkend** für ihren Anleger sichtbar (Offenlegung ohne Ereignis); Test mit Datenbank im Stand vor dem Bau | L1 | grün (Weg fehlt) | Muss bei B | B1851 |
| F5 | Archivieren ändert nichts | MI, SA | `PUT …/archivierung` an E mit S1: S1 verschwindet für alle; `DELETE …/archivierung`: kommt zurück; G1 bleibt sichtbar; R1 bleibt unsichtbar für **alle** | Sichtbarkeit folgt dem Zustand beim nächsten Aufruf (kein Cache); archiviert zählt als Board | L2 | grün (geprobt: R1, R2, R3 für alle 404) | Muss | B1851 |
| F6 | Archiv, dann Löschen (R3) | MI | `PUT …/archivierung`, `DELETE /api/boards/archiv-2` | R3 wie G1 (Anleger ja, SA ja); `DELETE` des archivierten Boards antwortet wie bisher | L2 | rot (R3 404) | Muss | B1844 |
| F7 | Benutzer löschen (Stilllegen) | A0 | Superadmin `DELETE /api/benutzer/mi`; danach Sitzung/Key von `mi`; SA liest O1 | `mi`: 401; Aufgaben ohne Board bleiben für SA lesbar, für niemand sonst; **kein Wiederaufleben** (Zurückholen der Person mit gelöschtem Benutzer: 409 `person.benutzer-geloescht`); `Benutzer.Id` wird nie neu vergeben (Anmeldename und Kürzel bleiben vergeben) | L2 | — (am Code/Beschreibung gelesen) | Muss | B1851 |
| F8 | Person stilllegen | SA | `PUT /api/personen/<agent>/zustand` für einen Agenten | Aufgaben, die über Key von `mi` mit `X-KanbanE-Wer: <agent>` entstanden, haben Anleger `mi` (Benutzer), nicht die Person; Stilllegen/Zurückholen der Person ändert die Sicht nicht | L2 | — | Muss | B1850 |
| F9 | `Wer`-Person ist nie Anleger | K(mi) | `POST /api/aufgaben` mit `X-KanbanE-Wer: entw`, danach Aufgabe ohne Board machen | `AngelegtVonBenutzerId` = `mi`; `mi` sieht sie, `mq` (Benutzer 7 = Person 7 = `entw`) **nicht** | L2 | grün (Anleger heute nur `@BenutzerId`) — nach dem Bau rot, wenn der Vergleich die Person nimmt | Muss | B1844 |

## G — Identität: wer ist der Anleger (Mutantenfalle, W1)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | heute | M/S | Bubble |
|---|---|---|---|---|---|---|---|---|
| G1 | `Benutzer.Id` ≠ `Person.Id` | MQ, entw | O4 (Anleger `mq`, Benutzer 7, Person 9); K(JB) mit `X-KanbanE-Wer: entw` (Person 7 = Benutzer-Id von `mq`) | `jb` sieht O4 **nicht** (404, Liste ohne O4); `mq` sieht O4; `mi` mit `Wer: entw` sieht O4 nicht | L2 | **rot-fähig**: Welt heute (geprobt) ist so gebaut: `mq` = Benutzer 7, Person 9, Agent `entw` = Person 7 | Muss | B1844 |
| G2 | Eigene Person im Kopf | K(mi) | `X-KanbanE-Wer: mi`, `entw`, `jb`, `ck`, `sa`, `MI`, zweimal, leer | `mi`/`entw`: Liste byte-gleich der Sitzung (geprobt); `jb`, `ck` (Mensch ohne Benutzer), `sa`: 403 `wer.keine-vertretung` **vor** jeder Liste; `MI`: 400 `wer.ungueltig`; nie Daten eines anderen | L2 | **grün** (geprobt) | Muss | B1850 |
| G3 | Massenzuweisung des Anlegers | MI | `POST /api/aufgaben` und `PATCH /api/aufgaben/<guid>` mit zusätzlichen Feldern `angelegtVon`, `anleger`, `angelegtVonBenutzerId`, `benutzerId`, `person`, `eigentuemer`, `von`; Kopf `X-KanbanE-Wer` | 400 (unbekanntes Feld) **oder** ohne Wirkung; `AngelegtVonBenutzerId` unverändert; der Test liest die Spalte | L1, L2 | grün (Spalte nur im `INSERT`, `@BenutzerId`; am Code gelesen) | Muss | B1851 |
| G4 | Anleger über Ausgliederung, Schnelleingabe, Boardkopie | MI | Teilaufgabe ausgliedern, Schnelleingabe, Board kopieren | die neue Aufgabe trägt den **Aufrufer** als Anleger (nicht den Anleger der Quelle); die Kopie legt keine Aufgaben an (heute: Struktur ohne `dbo.Aufgabe`); ein zweiter Schreiber der Spalte bricht den Architekturtest „genau ein `INSERT INTO dbo.Aufgabe`“ | L1 | grün (`AufgabenRepository.cs:11`, einziger Schreiber) | Muss | B1851 |
| G5 | Gleichzeitig Anleger und Superadmin | SA | SA legt O5 an; Liste, `gesamt`, `ohneboard=ja` | SA sieht sie einmal (nicht doppelt durch „Anleger **oder** Superadmin“); `gesamt` zählt sie einmal | L1 | — | Sollte | B1848 |
| G6 | Anleger-Vergleich NULL-sicher | — | Aufrufer mit `Benutzer.Id`, Aufgabe mit `AngelegtVonBenutzerId` (NOT NULL) | kein `= NULL`-Pfad; Spalte ist `NOT NULL` (Migration 0006) | — | grün | — | — |

## H — Zuständige sehen nicht (PO #128 (2))

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | heute | M/S | Bubble |
|---|---|---|---|---|---|---|---|---|
| H1 | Zuständige an O1 | JB | Liste, `ohneboard=ja`, `gesamt=ja`, GUID O1, `kommentare`, jeder Schreibweg an O1 | Liste/`gesamt` ohne O1; GUID und Schreibwege 404 byte-gleich unbekannt; auch **mit** `zustaendige=jb` als Filter | L1, L2 | **grün** (geprobt: O1 für `jb` 404, nicht in der Liste); bleibt Regression | Muss | B1851 |
| H2 | Filter nach Zuständigen | MI | `?zustaendige=jb` und `?zustaendige=mi` (O1 hat Zuständige `jb`) | MI: O1 erscheint unter `zustaendige=jb` (eigene Aufgabe, Filter trifft); JB: `?zustaendige=jb` ohne O1; `?zustaendige=jb&ohneboard=ja` → JB leer, **gleich** einer Welt ohne O1 | L2 | rot für MI, grün für JB | Muss | B1848 |
| H3 | Anleger setzt Zuständige | MI | `PUT …/zustaendige/jb` an O1; an O1 `jb` ist Person mit Benutzer, kein Recht | 200 wie an einer Aufgabe auf E; **keine Meldung** an `jb`, kein Ereignis im Strom `GET /api/ereignisse` (Markerscan: die Marke von O1 und die GUID tauchen im Strom von `jb` nicht auf); `jb` liest weiter 404 | L2 | rot (Weg 404) | Muss | B1845, B1851 |
| H4 | Zuständige wird Anleger? | JB | `PUT …/zustaendige/jb` an O2 (eigene Aufgabe von `jb`) ohne Board | `jb` ist Anleger: 200; kein Weg, über den eine Zuständigkeit die Sicht gibt | L2 | — | Sollte | — |

## I — Inhalt der sichtbaren Aufgabe ohne Board (nichts über fremde Boards)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | heute | M/S | Bubble |
|---|---|---|---|---|---|---|---|---|
| I1 | Antwort des Einzelwegs | MI | `GET /api/aufgaben/<O1>`, `<G1>`, `<G4>` | O1, G1: `boards: []`, `darfBearbeiten` wahr, Klassen/Felder nur Vorgabe (**kein** Name oder Feld eines Boards, das `mi` nicht sieht); G4: `boards` nur E (nie D4); `nummer.kreis` nennt bei G1/G4 den Kreis des gelöschten Boards (Slug) — Q4: Nummer bleibt Teil der Identität, **Sollte-Hinweis** | L2 | rot (404); G4 grün (geprobt: `boards:[entwicklung]`, Kreis `altakte-4`) | Muss | B1844 |
| I2 | Liste: Boards je Aufgabe | MI | O1 in der Liste | `boards: []`; kein Board-Name, kein Slug, kein Zählwert eines gelöschten Boards | L2 | rot | Muss | B1848 |
| I3 | Verlauf, Kommentare, Zuständige | MI | `GET …/kommentare` an O1, G1 | nur, was an der Aufgabe steht; **bei A zusätzlich alles, was andere nach dem Entzug schrieben** — deshalb F1 | L2 | rot | Muss (F1) | B1844 |
| I4 | Marken | MI | Markerscan über jede `GET`-Ausgabe (A00144 S4) in der Welt mit O2, O3, G3 | **keine** Marke von O2, O3, G3 in irgendeiner Ausgabe von `mi` (Liste, `boards`, Zuständigen- und Klassenlisten, Fehlertext, Protokoll, Strom) | L2 | grün (Regression; Weg fehlt) | Muss | B1851 |

## J — Arbeit, Verfügbarkeit, Protokoll

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | heute | M/S | Bubble |
|---|---|---|---|---|---|---|---|---|
| J1 | Arbeit ≤ k × Buchung | MI, SA | Zähler am `SqlVerbindung` (Abfragen, gelieferte Zeilen) für `limit` 1/50/200 mit 0, 1, 1 000 verborgenen Aufgaben ohne Board, mit/ohne `gesamt` | Abfragen: höchstens Auflösung (nur wenn Filter), Seite, Boards (drei); mit `gesamt` eine mehr; **Zahl der Verborgenen ohne Einfluss** auf Abfragen und gelieferte Zeilen; Zweig 2 trägt `TOP (limit + 1)`; die Zahl liefert **eine** Zeile | L1 | grün/rot nicht messbar (Weg fehlt) | Muss (Verfügbarkeit: ein Konto ohne weitere Rechte bindet die Datenbank in der Größenordnung der Menge aller Aufgaben) | B1848, B1849 |
| J2 | `OPTION (RECOMPILE)` | — | Quelltext-Test über Seite **und** Zahl (und die Bestandsabfrage aus #35) | beide tragen `RECOMPILE`; ein Test, der den Text der gebauten Abfrage liest (nicht nur die Quelle) | L1 | rot (Bestand ohne; ADR-0123 „Befund am Bestand“: bis 624 ms ohne, 1 005 ms nach Nachtrag) | Sollte (Leistung; kein Gate-Wanduhr-Assert) | B1848 |
| J3 | Zahl gleichzeitig | MI | 20 parallele `?gesamt=ja&label=…` über denselben Cursor-freien Aufruf; ein langsamer Leser (Tröpfeln des Anfrage-Kopfs) daneben | Antworten bleiben 200 oder 429/503 (Kestrel/Anmeldebremse), keine 500, kein dauerhaft gebundener Worker; **kein Wanduhr-Gate** (Messreihe B1852: p95 < 300 ms, SA-Zahl < 1 s) | L2 | — | Sollte | B1852 |
| J4 | Fehlerpfad | MI | Datenbankfehler im Seitenabruf (Haken wirft) | 500 `{"fehler":…}` ohne Text der Ausnahme; **eine** Protokollzeile mit Benutzer, Zahl der Zeilen, **Namen** der Filter — **nie Werte** (Label, Kürzel, Slug) | L1 | grün (Muster I0035 G) | Muss (Benutzereingabe im Log) | B1850 |
| J5 | Protokoll im Normalbetrieb | MI | `?label=MARKE-J5&zustaendige=…&ohneboard=ja` | die Marke steht in **keiner** Protokollzeile (`anfrage.abgewiesen` und `anfrage.beantwortet` schreiben `pfad` ohne Abfrage) | L2 | **grün** (geprobt: `?label=MARKE-J5xyz&zustaendige=jb` und die 400er mit `ohneboard`: 0 Treffer in `log/` und Ausgabe; `anfrage.beantwortet` ist Debug, Stufe der Instanz Information) | Sollte | B1850 |
| J6 | Beschreibung | MI | `GET /api/endpunkte?weg=/api/aufgaben` | nennt `ohneboard` und `gesamt` mit je einem Beispiel und den Satz „Aufgaben ohne Board siehst du nur, wenn du sie angelegt hast.“ — **richtig bei Q1 = B auch für G-Aufgaben**; sagt **nicht**, dass Zuständige sie sehen; Kurzform ≤ 24 576 B, Vollform ≤ 49 152 B | L2 | rot | Sollte | B1850 |

## K — Prüfen-dann-Handeln (deterministisch, nicht per Barrier)

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | heute | M/S | Bubble |
|---|---|---|---|---|---|---|---|---|
| K1 | Löschen zwischen Sichtfrage und Schreiben | MI, JB | Haken: Zwischenstufe `LiesSichtbareDerAufgabeAsync` ruft zurück, hält die Transaktion; in der Haltezeit löscht ein zweiter Aufruf E (Aufgabe ohne anderes Board), danach läuft das Schreiben weiter; je einmal für `mi` (Anleger) und `jb` (Bearbeiter, nicht Anleger) | **Nie 500, nie ein halber Schreibvorgang** (Stand + Ereignis + Zeile in **einer** Transaktion); `mi`: 200 vorher wie nachher; `jb`: 200 (vor der Löschung entschieden) **oder** 404 — der Test lässt beides gelten, **aber** Aufgabenzustand und Ereignis stimmen überein; keine Meldung an das gelöschte Board | L1 | — | Muss (falscher Stand in der Datenbank) | B1851 |
| K2 | Entzug zwischen Sichtfrage und Schreiben (Q1) | EX | Haken: `ex` ist Anleger einer Aufgabe auf D, das gelöscht wird; Sichtfrage läuft, **Entzug** läuft dazwischen | B: 404 oder 200 vor dem Entzug entschieden — nie 200 **nach** dem Entzug (die Frage liest `BoardRecht` in derselben Transaktion unter der Sperre der Aufgabe) | L1 | — | Muss bei B | B1851 |
| K3 | Zwei Anfragen gleichzeitig | MI | `gesamt=ja` und Löschen des Boards parallel | beide enden 200; `gesamt` entspricht dem Zustand **vor oder nach** der Löschung (nie eine Mischung, nie ein Fehler) | L2 | — | Sollte | B1849 |

## Mutanten (jeder Wächter einzeln abschalten; die Suite **muss rot werden**; danach `git checkout` + `touch` und frisch bauen, Positivkontrolle grün)

| # | Mutant | rot durch Zeile |
|---|---|---|
| M1 | Zweig 2 ohne den Anleger-Vergleich (`AngelegtVonBenutzerId = @BenutzerId`) | D1, H1, B1, C2, A7 |
| M2 | Zweig 2 ohne `NOT EXISTS (Platz JOIN Board … NichtGeloescht)` (zeigt jede Aufgabe des Anlegers) | E6, B1 c5/c6, E2 |
| M3 | `Boardzustand.NichtGeloescht` weggelassen **oder** durch `Aktiv` ersetzt (archiviert zählt nicht als Board) | B1 c2/c3, F5, R1/R2 in D2 |
| M4 | Vergleich mit `Person.Id`/`HandelndePersonId` statt `Benutzer.Id` | G1, F9, W1 |
| M5 | Zweig 2 ohne `board`-/`spalte`-Bedingung (Aufgabe ohne Board erscheint unter `board=entwicklung`) | E5, A4 |
| M6 | je Filter einzeln an Zweig 2 weglassen: `klasse`, `signal`, `zustaendige`, `label`, `nach` (fünf Mutanten) | D1, D4, H2, A7 |
| M7 | `LiesVerwaisteAufgabe` (Einzel) ohne Anleger-Parameter (jeder sieht jede Aufgabe ohne Board einzeln) | B1, C2, Äquivalenz D2 |
| M8 | `LiesVerwaisteAufgaben` (Menge, Sammelweg) ohne Anleger | C3, B1 |
| M9 | `Bearbeitungsrecht.Gilt` ohne Anleger-Zeile (liest, darf nicht ändern) | K2, C1 |
| M10 | `Bearbeitungsrecht.Gilt` für jeden, der die Aufgabe sieht (auch der Superadmin-Weg) | C1 (Nachtrag 403 bleibt 403: E5), H4 |
| M11 | `IstSichtbar` (SQL, Nummernweg) nicht angepasst | B3 |
| M12 | Zählabfrage ohne die eigenen (oder ohne Superadmin-Form „minus“) | D2, D3 |
| M13 | Zahl zählt Verborgene (rechtsgetrieben ohne Anleger-Eingrenzung) | D2, D3 (**Orakel**) |
| M14 | `gesamt` mit `nach` erlaubt | A5 |
| M15 | `ohneboard` mit `board` liefert leere Seite statt 400 | A4 |
| M16 | `ohneboard=ja` wird ignoriert | A1, E4 |
| M17 | `@IstSuperadmin = 1` in der Frage entfernt | K3, C5 |
| M18 | `OPTION (RECOMPILE)` weg | J2 |
| M19 | Zweig 2 liest ohne `TOP (limit + 1)` | J1 |
| M20 | Seitenprüfung ohne `Boards` der Aufgabe (`boards` nennt gelöschte) | I1, I2, F-Reihe |
| M21 | E1: Variante B ohne `BoardRecht`-Bedingung (also A) | F1, F4, K2 |

## Seite (Folgekarte #321, F0168 / R00173, B1853–B1860) — nur, was die Oberfläche **zusätzlich** öffnet

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | heute | M/S | Bubble |
|---|---|---|---|---|---|---|---|---|
| S1 | Fremdtext in Tabelle und Karten | MI (B) | Aufgabentitel, Label, Board-Titel, Zuständigen-Name mit `<img src=x onerror="window.__x=1">`, `"><script>`, `javascript:` | Text nur über `textContent`/Attributwerte; `window.__x` bleibt unbelegt; Positivkontrolle: die Marke steht als Text in der Zeile | L2b | — (Seite fehlt) | Muss | B1854 |
| S2 | Fenster aus der Adresse | MI (B) | `#/aufgaben/aufgabe/<x>` mit `x` = GUID, `<GUID>/kommentare`, `..`, `%2e%2e`, `?a=b`, `%23`, 5 000 Zeichen, leer, GUID von O2/Z (fremd) | **nur** eine GUID (36 Zeichen, Muster) löst **eine** Anfrage `GET /api/aufgaben/<guid>` aus; alles andere „Aufgabe nicht gefunden“ **ohne** Anfrage (Bestand: `board-sicht.js:189` nimmt `[^/]*` ungeprüft in den Pfad); fremde/unbekannte GUID: derselbe Text, dieselbe Zahl Anfragen, gleiche Darstellung | L2b | Bestandsmuster in `board-sicht.js`: **kein** Muster (am Code gelesen) | Sollte (nur lesende `GET`s der eigenen Sitzung) | B1859 |
| S3 | Filter aus der Adresse | MI (B) | `#/aufgaben?reiter=ohne-board&klasse=bug`, `&label=x%26ohneboard%3Dja`, `&nach=…`, `&gesamt=ja`, unbekannte Namen, doppelte Namen | nur bekannte Filternamen gehen in die Anfrage (Positivliste auch im Browser); Werte kodiert (`encodeURIComponent`); **`nach` nie aus der Adresse** (B1853); Label mit `&`, `=`, `#`, `%` erzeugt **eine** Abfrage mit **einem** `label`; Reiter „Ohne Board“ = `ohneboard=ja` genau einmal | L2b | — | Sollte | B1853, B1856 |
| S4 | Reiterzahl ohne Orakel | MI, KE (B) | Seite öffnen; Netz mit Haken: Zahl fehlt, Fehler 500, sehr große Zahl | Reiter „Ohne Board“ nennt nur die eigenen (SA: alle); bei Fehler **ohne** Zahl, **ohne** Fehlerbanner (R00173); kein Unterschied zwischen „0“ und „Zählung gescheitert“, der etwas Fremdes verrät | L2b | — | Muss | B1855 |
| S5 | Fenster „Aufgabe nicht gefunden“ | MI (B) | GUID von O2 (fremd) und unbekannt: Text, Fokus, Verlauf, Zahl der Anfragen, Antwortzeit-Streuung | **gleich**; nach Schließen dieselbe Liste/derselbe Reiter | L2b | — | Muss | B1859 |
| S6 | Markerscan der Seite | MI, JB (B) | die Seite in der Welt mit O2, O3, G3 durchsuchen: sichtbarer Text, `title`, `aria-label`, Attribute, `localStorage`/`sessionStorage`, Verlauf | keine Marke fremder Aufgaben ohne Board; **kein Cursor** und keine Antwortkopie in `localStorage`; nach Abmelden ist die Seite leer (Neuladen zeigt die Anmeldung, **Zurück** zeigt keine Zeilen: `Cache-Control: no-store` der API) | L2b | — | Muss | B1854, B1859 |
| S7 | Menüeintrag und Kürzel | KE, Person ohne Board (B) | „Mehr“ → Aufgaben; `g a` | angeboten nur mit ≥ 1 sichtbarem Board oder Superadmin; ohne Board **kein** Eintrag und `g a` ohne Wirkung — kein Hinweis „es gibt Aufgaben ohne Board“ | L2b | — | Sollte | B1860 |
| S8 | Tastatur und Fokus als Wächter | MI (B) | Pfeile, Enter, „Weiter“ an der letzten Seite, Fokus auf Überschrift | keine Anfrage durch bloßes Fokussieren; **ein** Zeilenöffnen = **eine** Anfrage | L2b | — | Sollte | B1858, B1860 |

## Entscheidungen (offen, mit Empfehlung; bis zur Antwort gilt die Empfehlung)

| # | Frage | Empfehlung | Begründung |
|---|---|---|---|
| Q1 | **Anleger, dem das Recht auf dem Board entzogen wurde (ADR-0046), sieht die Aufgabe nach dem Löschen des Boards wieder** — samt Beschreibung, Kommentaren und Verlauf anderer (A) — oder nicht (B)? | **B**: die Anleger-Sicht gilt für „keine Platzzeile“ **und** für „nur gelöschte Boards, auf einem davon hat der Anleger noch eine `BoardRecht`-Zeile (Stufe ≥ eingeladen)“. Varianten: A annehmen (PO-Lesart wörtlich, Empfehlung des architekt); B (ein `EXISTS` auf `BoardRecht` in derselben einen Frage; `BoardRecht`-Zeilen bleiben beim Löschen eines Boards stehen — geprobt: sieben Zeilen an sechs gelöschten Boards, `ex` nur dort nicht, wo das Recht vorher entzogen war; `LoescheRecht` läuft nur im Entzug); C Anleger nur bei „keine Platzzeile“, für gelöschte Boards nur SA (nimmt R00110 „bleiben ohne Board bestehen“ dem Anleger weg). | **Bewertung**: Zugriffsgrenze, **Wichtig** (Konto nötig; Muss nach der Projektschwelle, wenn A bleibt, **weil ein fremdes Ereignis — der Löschvorgang — den Entzug aufhebt**). Datenschutz: das Löschen eines Boards durch einen Administrator gibt ehemaligen Mitgliedern **personenbezogene Inhalte Dritter** zurück, die sie nach dem Entzug nie sehen durften (Kommentare, Zuständige, Verlauf); Nutzerschaden: kein Datenverlust. Zusätzliche Wirkung **beim Ausrollen**: jede schon gelöschte Aufgabe wird **rückwirkend** für ihren Anleger sichtbar, ohne dass jemand etwas tut (F4). B kostet eine Bedingung, hält R00110 für den Normalfall (Anleger mit Recht, G1) und lässt A jederzeit nachrüsten; zurück von A nach B bricht Gesehenes. Die Entscheidung gehört in den PO-Lauf **vor** dem Bau (B1844 baut die Frage an fünf Stellen). Matrix gilt für B; Zeilen F1, F4, K2, M21 kippen bei A. |
| Q2 | Reihenfolge bei `ohneboard=ja&board=…`: Form vor Auflösung | Form zuerst → 400 für **jedes** Board (sichtbar, unsichtbar, unbekannt, leer) | sonst trennt 404 `board.nicht-gefunden` „gibt es nicht“ von „darfst du nicht“ nicht, wohl aber 400 vs. leere Seite; R00172 verlangt 400 |
| Q3 | Wert `gesamt=nein` | 400 (nur `ja`), kein stilles „aus“ | Positivliste (ADR-0097); sonst zwei Schreibweisen derselben Anfrage |
| Q4 | Nummernweg für Aufgaben auf gelöschten Boards | gleiche Frage, gleiche Antwort wie GUID (G1 `altakte-1/1`: Anleger, SA 200; Dritte 404 byte-gleich) | eine Frage an allen Stellen; der Kreis nennt den Slug des gelöschten Boards — gehört zur Identität der Nummer, Sollte-Hinweis |
| Q5 | Nachtrag (Kommentar mit Stufe Administrator) an der Aufgabe ohne Board | Anleger **403**, SA darf; kein Sonderrecht „Anleger = Administrator“ | `Nachtragsrecht.Gilt` verlangt `Administrierbar` auf einem Platz; ohne Platz nur SA |
| Q6 | **Hinweis an I0129** („Von Board nehmen“) | Die Matrix I0129 führt: wer eine **fremde** Aufgabe vom letzten Board nimmt, macht sie für ihren Anleger **wieder sichtbar**, auch wenn dessen Recht entzogen war — B kann dort nicht greifen (keine Platzzeile). Empfehlung: „Von Board nehmen“ der letzten Platzzeile nur für Anleger und SA, oder die Platzzeile beim Nehmen behalten und wie ein gelöschtes Board werten | gleiche Klasse wie E1, anderer Weg |
| Q7 | Cursorlücken (`Eingang`) | Ausnahme I0035 F5 bleibt | keine neue Information über die Zahl der Verborgenen hinaus, die der Cursor nicht schon trägt |
| Q8 | Zuständige bei Zuständigkeit ohne Recht | bleibt nur für die Liste wirksam, die Sicht gibt sie nie (PO #128 (2)) | schon entschieden; hier nur als Regression H |

## Bestandstests, die kippen (Umstellung darf **keinen** „404 für Dritte“-Test entfernen, nur umstellen)

- `AufgabenOhneAktivesBoard.PruefeGeloeschtesBoardAsync` (Aufgabenwege: `mi` ist Anleger → jetzt 200, Positivkontrolle und „Fachstand unverändert“ falsch), `PruefeVerwaisteAufgabeAsync` (Z. 62–76: `mi` bekommt jetzt 200), Kriterium R00137 Z. 153: **teilen** in „Aufgabenwege“ (Anleger/SA Erfolg, Dritte 404 byte-gleich unbekannt) und „Boardwege“ (404/409 unverändert). **Positivkontrolle der Umstellung**: die Zahl der 404-Zellen für Dritte (jb, dr, ke, mi bei fremder Anlage) ist nach der Umstellung **nicht kleiner** als vorher (Zählung im Test), sonst wurde eine Prüfung gelöscht statt umgestellt.
- `BoardzustandFilterSqlTests.Boardteile`: die drei Ausnahmen entfallen nur, wenn jeder neue Join auf `dbo.Board` den Filter trägt; die Positivkontrolle „≥ 17 Lesungen“ steigt.
- `AufgabenlisteMatrixTests`, `AufgabenlisteSichtbarkeitTests`, `Lesewegeabtastung` (Abtastung S1–S6, Spalten „eigene“ und „fremde Aufgabe ohne Board“ ergänzen), `Sichtbarkeitswelt` (Welt-Regel W1).

## Nicht abgedeckt

- **L3** Webserver/Proxy: das Projekt konfiguriert keinen; Pfad-/Kopfnormalisierung nur in L2 (Kestrel).
- **Zeitkanäle** (Antwortzeit von Zweig 2 je Zahl der Verborgenen): nur Zähler (J1); Wanduhr-Messung gehört in die Messreihe B1852, kein Gate.
- **Aufgabe ohne Board anlegen** (I0098) und **Von Board nehmen** (I0129): eigene Matrizen; Q6 nennt den Anschluss.
- **Textsuche über alle Boards** (I0132), **Archiv-Reiter** (F0169, `archiv`): eigene Matrix; Zeile F5 hält nur „archiviert zählt als Board“.
- **Meldungsstrom (SSE)**: eine Aufgabe ohne Board hat keine Boards und löst keine Meldung aus (C1, H3); der Strom selbst bleibt A00144 S3.
- **Eingabegrenzen** der unveränderten Parameter (`limit`, `klasse`, `signal`, `label`, `zustaendige`): I0035 D/E, unverändert.
- **Barrierefreiheit, Layout, Texte** der Seite: ux-reviewer, nicht Sicherheit.
