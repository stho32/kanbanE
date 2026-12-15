# ADR-0104: Schnelleingabe mit Kürzeln — die Regel lebt einmal auf dem Server, die Vorschau ist der Trockenlauf desselben Interactors, die API bekommt strukturierte Felder und ein Flag, Unbekanntes bleibt Text, je gesetztes Feld eine Zeile der Änderungswege

**Status**: Akzeptiert — Wahl durch Bestand belegt (Schreibkern `Aufgabenanlegeschritt`, ADR-0056 Festlegung 6; Auskünfte der Topics Personen, Klassen, Anwendungsregister; Vorgänger kanbanD R00028). Die Leistungsannahme der Vorschau (Entscheidung 6) wird im Bau als Abnahme-Probe gemessen, nicht vorab gebaut. Zwei Fragen an den product-owner (Zeitzone, Beschreibung im Dialog), bis zur Antwort gilt die Empfehlung.
**Geändert**: 2026-12-15 (Lauf 95-architekt-2) — Grammatik `due:TT.MM.`: `29.02.` ohne Schaltjahr ist Text, nicht „das nächste Schaltjahr“ (PO #95 Zusatz zu (7)); Fragen 1 und 2 vom PO beantwortet (Server-Zone bestätigt, Beschreibung als eigener Knoten I0256, Karte #304). Keine neue ADR, Entscheidung sonst unverändert.
**Datum**: 2026-12-15
**Entscheider**: Claude (autonom, architekt, Karte #95, Lauf 95-architekt-1)
**Kontext-Anforderung**: — (WBS I0095 „Schnelleingabe mit Kürzeln“, D0010; kein Requirement; Vision Leitplanken 3, 7, 11, 12; Auftrag Abschnitt „Anlegen“ Z. 327–330; Vorgänger kanbanD R00028)
**Erprobt durch**: — (Entwurf am Bestand gelesen; Abnahme-Probe zur Vorschau-Last und Abfragezahl im Bau)
**Ergänzt**: ADR-0016 (Anlegen), ADR-0049 (Verweise per Primärschlüssel), ADR-0052 (Texteingaben an der Grenze), ADR-0056 (Anlegeschritt), ADR-0089 (nicht sichtbar heißt 404), ADR-0090 (Grenzen der Endpunkte-Beschreibung); Nachbarn auf anderen Zweigen: ADR-0098 (`karte/36`), ADR-0100 (`karte/39`)

## Kontext

Fertig-Kriterium I0095: „Gegeben der Titel `Login reparieren @jb class:bug label:ui due:morgen kd:I0007`, wenn angelegt wird, dann zeigt die Vorschau vorher die erkannten Felder, und die Aufgabe heißt ‚Login reparieren‘ mit `jb` als einzigem Zuständigen, Klasse `bug`, Label `ui`, Fälligkeit morgen und Herkunft `kd:I0007`.“ WBS-Notiz: „F19: `@kürzel` ersetzt die Vorbelegung“. Planlücke aus dem Kartenkommentar (PO-Suche 2026-12-01, Fund 8): der Auftrag (Z. 327) nennt einen Dialog „mit allen Feldern“, der Dialog hat nur Titel und Zuständige.

Bestand (gelesen, `karte/95` = `main` 77e730e6):

- **Anlegen heute**: `POST /api/aufgaben` mit `{titel, board, zustaendige?, spalte?, zeitpunkt?}` (`Aufgabenendpunkt.cs`), Körper höchstens 16 KiB vor dem Puffern (`Jsonanfrage.HoechstgroesseInByte`), 413 `anfrage.zu-gross`. `AufgabeAnlegen` prüft Form, dann Recht vor Wert (Board sichtbar, `bearbeiten`, Nachtragsrecht), dann **eine** Transaktion über den gemeinsamen Schreibkern `Aufgabenanlegeschritt` (Aufgabe, Zuständige, Platz oben, `aufgabe.angelegt`, Zugang; Nummer zuletzt). Der Dialog sendet `zustaendige: [<eigenes Kürzel>]` ausdrücklich (F19); die API setzt keine Zuständigen von selbst (`aufgabe-neu.js`, `A00033`).
- **Felder, die es schon gibt, aber nicht beim Anlegen**: Klasse, Labels, Fälligkeit über `PATCH` (`Aendern`, R00045; Fälligkeit `JJJJ-MM-TT` über `Faelligkeitsregel`, Labels über `Labelregel` höchstens 20 je 1–50 Codepunkte), Herkunft über `PUT /api/aufgaben/{guid}/herkunft/{kuerzel:verweis}` (`Aufgabenherkunftspruefung`: Anwendungskürzel `^[a-z0-9]{1,8}$` aus dem Register, Verweis 1–100 Codepunkte ohne Leerraum; höchstens 20). Der Schreibkern kennt aus ADR-0056 Festlegung 6 schon `SchreibeUebernahmeAsync` (Klasse, Labels, Beschreibung; Stand bleibt 1) und hängt je übernommenem Feld die Historienzeile des Änderungsweges an.
- **Auskünfte**: Personen sind jedem angemeldeten Aufrufer lesbar (A00094), `LoeseKuerzelAufAsync` unterscheidet unbekannt und stillgelegt; das Anwendungsregister liest jeder (`GET /api/anwendungen`, `Anwendungsauskunft`); Klassen eines Boards lesen alle mit Zugang zum Board (`KlassenAuskunft.KlasseFuerBoardsAsync`). Kürzel und Klassenschlüssel sind Kleinbuchstabenformen und werden binär verglichen (R00052).
- **Vorgänger kanbanD (R00028)**: reine JS-Funktion `schnelleingabe(text, {personen, klassen}, heute)`; unbekannte `@…`, unbekannte Klasse und unlesbares Datum bleiben im Titel; die API nimmt strukturierte Felder. In kanbanE trägt das nicht ohne Weiteres: 300 Personen (Leitplanke 12) lassen sich nicht vorladen, Klassen hängen am Board, Boards haben Rechte, und Agenten haben keinen Browser.
- Es gibt **keine Instanz-Zeitzone** (I0141 entscheidet die Tageszone der Berichte noch); `Fälligkeit` ist ein Kalendertag ohne Zone.

Qualitätsszenarien, die den Schnitt treiben:

1. **Änderbarkeit (eine Regel)** — Kommt ein Schlüsselwort oder eine Datumsform dazu, ändert sich genau eine Stelle; Vorschau und Anlage können nicht verschieden deuten.
2. **Kein Orakel** — Wer das Board nicht bearbeiten darf, erfährt über die Vorschau nichts über Personen, Klassen oder Anwendungen, das er nicht ohnehin lesen darf; Vorschau und Anlage antworten ohne Recht byte-gleich (ADR-0089).
3. **Bedienung** — Strg+Enter legt jederzeit an, auch wenn die Vorschau noch nicht geantwortet hat oder ausgefallen ist; die Vorschau zeigt nie etwas anderes, als die Anlage tut.
4. **Last** — Tippen im Dialog erzeugt bei 20 Menschen keine Last über dem Profil: je Vorschau eine feste, kleine Zahl von Abfragen, unabhängig von der Zahl der Token (grobe Schranke, p95 < 300 ms).
5. **Agententauglichkeit** — Ein Agent kann alle Felder beim Anlegen setzen, ohne Text zu bauen, und ein Titel mit `@`, `due:` oder `kd:` bleibt für ihn wörtlich, solange er die Schnelleingabe nicht verlangt.

## Optionen

### Entscheidung 1: Wo lebt die Regel — und in wie vielen Laufzeiten?

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Eine Fassung auf dem Server; die Vorschau ruft denselben Interactor als Trockenlauf; der Browser zerlegt nichts** | Szenario 1 per Konstruktion; Auflösung (Personen, Klassen, Anwendungen) braucht den Server ohnehin; Agenten und `#96` nutzen dieselbe Regel; die Regel ist mit Integrationstest ohne Browser prüfbar | die Vorschau kostet einen Round-Trip (entprellt); ohne Netz keine Vorschau (die Anlage geht trotzdem) |
| B | Zwei Fassungen (C# für die Anlage, JS für die Vorschau) nach Muster `eine-regel-zwei-laufzeiten`, Existenz erst bei der Anlage | sofortige Vorschau der Form | zwei Regeln mit Wächter über den ganzen Wertebereich und Differenzprobe (Unicode, Datumsformen); die Vorschau kann das, was der Mensch wissen will („wirkt `@jbb`?“), nicht sagen; Auflösung braucht trotzdem den Server |
| C | Wie kanbanD: Browser zerlegt und löst auf (Listen vorgeladen), die API nimmt nur strukturierte Felder | der Server bleibt ohne Parser | 300 Personen und Klassen je Board im Browser; Agenten und `#96` bekommen die Schnelleingabe nicht; die Regel ist nur mit Browser-Tests prüfbar |
| D | A, aber `POST /api/aufgaben` parst den Titel **immer** | kein Flag | bricht jeden Agenten, dessen Titel `@`, `due:` oder `x:y` wörtlich enthält (Szenario 5) |

### Entscheidung 2: API-Vertrag

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **`POST /api/aufgaben` bekommt strukturierte Felder `klasse`, `labels`, `faellig`, `herkunft` (immer) und das Flag `schnelleingabe: true` (Titel ist Rohtext); dazu der Trockenlauf `POST /api/aufgaben/schnelleingabe` {`text`, `board`} nur mit Sitzung** | ein Anlegeweg; Agenten setzen Felder ohne Text; Schnelleingabe bleibt ausdrückliche Wahl; die Felder braucht auch `#97` | zwei neue Eingabeformen an einem Weg (Flag und Felder gleichzeitig: Regel unten); ein neuer Weg in der Endpunkte-Beschreibung |
| B | Anlegen nur strukturiert; die Vorschau liefert die Felder, der Browser sendet sie | die Anlage kennt keinen Rohtext | Strg+Enter muss auf die Vorschau warten oder sie wiederholen (Szenario 3 verletzt); Race zwischen Vorschau und Anlage |
| C | Zweiter Anlegeweg `POST /api/aufgaben/schnell` | Flag entfällt | zwei Wege für dieselbe Handlung (ADR-0016 Entscheidung 3 C); doppelte Beschreibung, Rechte, Tests |

### Entscheidung 3: Unbekanntes und Zweifelhaftes

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Form passt, Bezug existiert nicht (unbekannte Person, Klasse des Boards, Anwendung; unlesbares Datum): das Wort bleibt Text im Titel. Bezug existiert, ist aber unzulässig (stillgelegte Person, Zahlgrenze, Verweis ungültig): 400 mit dem Code des Einzelweges. Die Vorschau zeigt beides vor dem Anlegen** | E-Mail-Adressen, Handles, `Fehler:Login`, URLs bleiben unberührt; Tippfehler sind in der Vorschau sichtbar; nie wird jemand stillschweigend zugewiesen, der stillgelegt ist | ein Tippfehler legt, wenn der Mensch die Vorschau übergeht, eine Karte mit `@jbb` im Titel an |
| B | Jedes erkannte Muster mit unbekanntem Bezug ist ein 400 | Tippfehler fallen auf | `x:y` im Titel ist unmöglich ohne Escape; Agenten mit freiem Text scheitern |
| C | Zwei Modi (streng, nachsichtig) per Feld | beide Lager bedient | eine zweite Regel, Tests verdoppelt; nicht verlangt |

### Entscheidung 4: Was heißt „heute“?

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Der Server rechnet mit dem lokalen Kalendertag seiner Zeitzone über einen Provider an einer Stelle; die Vorschau nennt das Datum ausgeschrieben** | keine Eingabe vom Client, kein Betrug, ein Test mit festem Provider; I0141 tauscht die Zone an einer Stelle | ein Mensch in anderer Zone sieht um Mitternacht „morgen“ um einen Tag verschoben; die Vorschau macht es sichtbar |
| B | Der Browser sendet `heute` (JJJJ-MM-TT seiner Uhr) | trifft die Zone des Menschen | zusätzliche, ungeprüfbare Eingabe; Agenten brauchen sie auch; zwei Quellen für dasselbe |
| C | Nur absolute Daten (`JJJJ-MM-TT`, `TT.MM.`), keine Wörter | keine Zonenfrage | verfehlt das Kriterium (`due:morgen`) |

### Entscheidung 5: Historie und Version der neuen Felder

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Je gesetztes Feld die Historienzeile des Änderungsweges (`aufgabe.klasse`, `aufgabe.labels`, `aufgabe.faellig`, `aufgabe.herkunft`) in der Transaktion des Anlegens; Stand bleibt 1; eine Meldung `aufgabe.angelegt` nach dem Commit** | wie die Ausgliederung (ADR-0056 Festlegung 6, 8): der Verlauf (I0113) liest eine Form; keine Migration | mehr Zeilen je Anlage (höchstens vier plus je Herkunft eine) |
| B | Die Felder stehen im Wert von `aufgabe.angelegt` | eine Zeile | zweite Form im Verlauf; ältere Leser kennen sie nicht |

### Entscheidung 6: Vorschau — Recht, Orakel, Last

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Wie die Anlage: Sitzung, Board sichtbar und `bearbeiten` vor jedem Wert (404/403 byte-gleich), Auflösung nur gegen das, was derselbe Aufrufer lesen darf; höchstens vier Abfragen je Aufruf; Client entprellt und verwirft veraltete Antworten** | kein neues Orakel (Personen, Anwendungen sind ohnehin lesbar; Klassen nur die des Anlageboards); Last fest | ein Weg mehr an der Grenze (Angriffsmatrix) |
| B | Nur Form, keine Auflösung in der Vorschau | kein Orakel | die Vorschau sagt nicht, ob `@jb` wirkt — der Hauptnutzen fehlt |
| C | Vorschau auch für Keys | Agenten könnten testen | Orakel über Key-Missbrauch ohne Nutzen; nicht verlangt |

## Pre-Mortem der Wahl 1 A + 2 A + 3 A + 4 A + 5 A + 6 A

1. **Vorschau und Anlage laufen auseinander** (Früh-Indikator: ein Test findet einen Titel, bei dem beide Antworten verschieden sind). Gegenmaßnahme: beide rufen dieselbe Zerlegung und dieselbe Auflösung; ein Differenztest fährt Vorschau und Anlage über dasselbe Fallbuch und vergleicht Titel und Felder.
2. **Die Vorschau wird zur Last oder zum Orakel** (Indikator: Abfragezahl wächst mit der Tokenzahl; Antwort ohne Recht unterscheidet sich von der Anlage). Gegenmaßnahme: Zähler am Abfrageort (1, 10, 30 Token), Recht vor Wert mit Byte-Gleichheit gegen den Anlegeweg.
3. **Die Grammatik frisst Titel** (Indikator: Beschwerden über verschwundene Wörter; Titel wie `Mail an hans@firma.de`, `Fehler:Login`, `Review due:Freitag`). Gegenmaßnahme: nur eigenständige Wörter sind Token, Unbekanntes bleibt Text, Rückstrich-Escape, die Vorschau zeigt den Resttitel; das Fallbuch hat diese Titel.
4. **Eine zweite Zerlegung schleicht sich ein** (Indikator: `grep` auf `class:` oder `due:` außerhalb des Bausteins). Gegenmaßnahme: Architekturprüfung „Schlüsselwörter nur im Baustein“ mit Positivkontrolle; der Browser kennt kein Schlüsselwort.

## Entscheidung

**Gewählt: 1 A, 2 A, 3 A, 4 A, 5 A, 6 A.**

**1. Baustein.** Neu A00159 Schnelleingabe (`KanbanE.BL/Aufgaben/Schnelleingabe`, Kind von A00031). Er schreibt nichts und besitzt keine Daten: `Schnelleingabezerlegung` (rein: Rohtext → Resttitel und Kandidaten, kennt nur die Form), `Faelligkeitswort` (rein: Datumswort und `heute` → Kalendertag), `Schnelleingabeaufloesung` (fragt Personen, Klassen, Anwendungsregister über deren Auskünfte, nie ihre Tabellen) und der Interactor `SchnelleingabeVorschau` (Trockenlauf). `AufgabeAnlegen` ruft bei gesetztem Flag **dieselbe** Zerlegung und Auflösung in seiner Transaktion vor dem Schreiben. Das Bild der Auflösung ist die Eingabe des Schreibkerns, nie eine zweite Anlegelogik. Auflösung nimmt eine **Liste** von Zerlegungen (für `#96`: Abfragezahl bleibt konstant).

**2. Grammatik** (ein Wort ist, was zwischen Unicode-`White_Space` steht; der Rohtext hat höchstens **2 000 Codepunkte**, mehr ist 400 `schnelleingabe.zu-lang` vor jeder Abfrage; er läuft zuerst durch die Einzeilerregel, danach NFC):

| Wort | Wirkung |
|---|---|
| `@<kürzel>` | Zuständige(r); Form `^[a-z0-9]{1,8}$`, binär (`@JB` ist Text). Mehrere möglich, Dubletten zählen einmal. Erkannte `@` **ersetzen** die gesendeten `zustaendige` (F19); gibt es keine erkannte, bleibt das Feld |
| `class:<schlüssel>` | Klasse; Schlüsselform der Klassen, auflösbar gegen die wirksamen Klassen des **Anlageboards**; `class:none` ist Text |
| `label:<text>` oder `label:"<text mit Leerzeichen>"` | Label; Regel `Labelregel`; mehrere möglich, höchstens 20 |
| `due:<wert>` | Fälligkeit: `heute`, `morgen`, `übermorgen` (auch `uebermorgen`), `+N` (1–3650 Tage), `JJJJ-MM-TT`, `TT.MM.JJJJ`, `TT.MM.` (nächstes Vorkommen ab heute; gibt es das Datum im nächsten Vorkommen nicht, etwa `29.02.` ohne Schaltjahr, bleibt es Text); ungültig (`31.02.`, `+0`) ist Text |
| `<kürzel>:<verweis>` | Herkunft; das Kürzel steht im Anwendungsregister, der Verweis besteht `Aufgabenherkunftspruefung`; mehrere möglich, höchstens 20 |
| `\` vor einem Wort, das ohne ihn Token der Formen oben wäre (Form, ohne Existenzprüfung) | das Wort bleibt Text, der Rückstrich entfällt |

Regeln: Schlüsselwörter (`class`, `label`, `due`) und Datumswörter ohne Unterscheidung von Groß- und Kleinschreibung (ordinal-invariant, nie kulturabhängig); alle Bezüge binär. Die Schlüsselwörter haben Vorrang vor einem gleichnamigen Anwendungskürzel (`class:x` fällt nie auf Herkunft zurück). Ein zweites `class:` oder `due:` bleibt Text (das erste erkannte gewinnt). Reihenfolge der Wörter ist beliebig. Der Resttitel behält die Reihenfolge der übrigen Wörter, Leerraumläufe um entfernte Wörter werden ein Leerzeichen, danach `Titelregel` (1–200 Codepunkte; ein Titel, der nur aus Token bestand, ist `titel.ungueltig`). Mehr als 20 Zuständige, Labels oder Herkünfte sind 400 mit dem Code des Einzelweges (`zustaendige.ungueltig`, `labels.ungueltig`, `herkunft.zu-viele`), stillgelegte Zuständige `zustaendige.stillgelegt` wie heute; keine dieser Fehler bleibt Text. Kein Regex mit Rückverfolgung über den Rohtext — ein Scanner, linear in der Länge.

**3. API.** (a) `POST /api/aufgaben` nimmt zusätzlich `klasse` (Schlüssel), `labels` (Liste), `faellig` (`JJJJ-MM-TT`), `herkunft` (Liste von Elementen `kürzel:verweis`) und `schnelleingabe` (Wahrheitswert; sonst 400 `anfrage.ungueltig`). Strukturierte Felder sind Grundlage, Wörter im Titel überschreiben je Feld nach der Regel für `@` (Menge ersetzt, Einzelwert ersetzt; `labels` und `herkunft` ergänzen sich um erkannte Wörter). Ohne Flag ist der Titel wörtlich. Die Prüfung der strukturierten Felder ist die der Einzelwege (`Labelregel`, `Faelligkeitsregel`, `Aufgabenherkunftspruefung`, Klasse gegen die Klassen des Anlageboards: unbekannt 400 `klasse.unbekannt` wie beim Ändern). (b) `POST /api/aufgaben/schnelleingabe` mit `{text, board}`: nur Sitzung, Wirkung `BoardBearbeiten`, Körper 16 KiB (Bestand) — Antwort 200 `{titel, zustaendige: [{kuerzel, name}], klasse: {schluessel, bezeichnung}|null, labels, faellig, herkunft: [{anwendung, verweis}], text: [<Wörter, die Text blieben>], fehler: [{feld, code}]}`; ein Fehler der Anlage (stillgelegt, Zahlgrenze, Titel leer) steht in `fehler`, **nicht** als Statuscode — Statuscodes gelten nur für Tür, Recht und Größe (400 `anfrage.ungueltig`, `board.fehlt`, `schnelleingabe.zu-lang`; 401; 403 `recht.fehlt`; 404 `board.nicht-gefunden`; 413; 415). Beide Wege kennen die Zeitangabe `zeitpunkt` unverändert (Nachtrag); die Vorschau ignoriert sie.

**4. Ablauf in der einen Transaktion von `AufgabeAnlegen`.** Reihenfolge der Hausregeln bleibt: Form des Körpers, Recht vor Wert, Nachtragsrecht, dann in der Transaktion Anlageort → bei Flag Zerlegung (rein, schon vorher möglich) und Auflösung gegen Personen, Klassen, Anwendungen → Aufgabe, Zuständige, Platz oben, `aufgabe.angelegt`, Zugang → je gesetztem Feld Klasse, Labels, Fälligkeit, Herkunft über `Aufgabenanlegeschritt` (Erweiterung von `SchreibeUebernahmeAsync` um `Fälligkeit` und `Herkunft`; eine Parameterklasse `Aufgabenfelder`) mit der Historienzeile des Änderungsweges, Stand 1 → Nummer zuletzt. Die Sperre der Anwendungszeile (`AnwendungRepository.SperreAsync`) liegt vor dem Einfügen der Herkunft, in der Reihenfolge des Einzelweges; Zähler bleibt zuletzt. Nach dem Commit eine Meldung `aufgabe.angelegt` je Board. **Keine Migration**: alle Tabellen und Historienarten bestehen.

**5. Heute.** Ein Provider `Kalendertag` an einer Stelle (`TimeProvider` mit der lokalen Zone des Servers); I0141 ersetzt die Zone dort. Die Vorschau zeigt „Fällig Mittwoch, 16.12.2026“ ausgeschrieben, damit eine Abweichung der Zone sichtbar wird.

**6. Vorschau.** Der Interactor löst mit **höchstens vier Abfragen** auf (Recht/Board, Personen als eine Mengenabfrage, Klasse eine Abfrage, Anwendungen als eine Mengenabfrage), unabhängig von der Tokenzahl. Wer das Board nicht sieht oder nicht bearbeiten darf, bekommt 404 bzw. 403 byte-gleich zur Anlage, **bevor** der Text zerlegt wird. Die Vorschau nennt Namen nur zu Kürzeln, die das Verzeichnis (A00094) jedem Angemeldeten gibt, und Klassen nur aus dem Anlageboard. Das Protokoll nennt Benutzer, Board und Zahlen (Wörter, erkannte, Text gebliebene), nie den Text oder ein Wort im Wortlaut.

**7. Oberfläche.** Neu A00160 (`wwwroot/aufgabe-neu-vorschau.js`): entprellt (300 ms), schickt nur, wenn sich der Text seit der letzten Antwort geändert hat, eine Anfrage zugleich, verwirft veraltete Antworten (Muster `nachlesen-latest-wins`), zeigt Plaketten und Resttitel (`role=status`, Fehler mit Text und Farbe), kennt **kein** Schlüsselwort. Strg+Enter legt immer an (mit `schnelleingabe: true`), unabhängig vom Stand der Vorschau; fällt die Vorschau aus, zeigt der Dialog „Vorschau nicht verfügbar“ und legt trotzdem an. Der Dialog bekommt die Felder Klasse, Labels, Fälligkeit und Herkunft als strukturierte Eingaben neben Zuständige (gleiche Plaketten; Auswahl der Klasse aus den Klassen des Boards). **Artboard D0010 wird vor dem Bau durch den gestalter ergänzt** (Vorschau mit Plaketten, Resttitel, Fehler und Text gebliebene Wörter, die Felder, Handy 360 px).

## Konsequenzen

- **Neu**: A00159 Schnelleingabe (BL und Web-Adapter), A00160 Vorschau der Oberfläche; Änderungen an A00031 (Schnittstelle, Datenhoheit unverändert: Aufgaben schreibt allein `Aufgabe*`), A00033 (Dialog), X00014 (Rohtext der Schnelleingabe).
- **Datenhoheit unverändert**: Schnelleingabe liest über die Auskünfte von A00052, A00088/A00133, A00089 und schreibt nichts; Klasse, Labels, Fälligkeit, Herkunft schreibt weiter allein das Topic Aufgaben.
- **Durchsetzung** (Makro, X00014, X00007): (a) Fallbuch-Test der Zerlegung (ohne Infrastruktur) mit Unicode-Fällen (`＠jb`, U+202E, `dUe:`, `DİE:`, Surrogate, Rückstrich vor jedem Wortart, `mail@x.de`, `Fehler:Login`, 2 000/2 001 Codepunkte, 20/21 Wörter je Art); (b) Differenztest Vorschau gegen Anlage über dasselbe Fallbuch (Titel und Felder gleich); (c) Zähler am Abfrageort: Abfragen je Vorschau ≤ 4 bei 1, 10, 30 Wörtern; (d) Byte-Gleichheit der Antwort ohne Recht gegen den Anlegeweg (Board unsichtbar, ohne `bearbeiten`); (e) Architekturprüfung „Schlüsselwörter nur im Baustein“ mit Positivkontrolle (der Browser kennt keine); (f) Abtasttest der Ereigniswerte `EreignisinhalteTests` für die Zeilen der neuen Felder; (g) Beschreibungsprüfung (`BeschreibungspruefungTests`): die Beispiele des neuen Wegs und der neuen Felder.
- **Betrieb**: keine Konfiguration, kein Start, keine Migration; Fehlerpfad: Datenbankfehler → 500 mit Zeile; die Vorschau gibt nie 500 für Eingaben (Einzeilerfehler und Zahlgrenzen sind 400 oder `fehler`). Beobachtbar über `schnelleingabe.vorschau benutzerId boardId woerter erkannt text` (Information, nur Zahlen).
- **Grenzen der Beschreibung**: neuer Weg und fünf neue Felder erhöhen Kurz- und Vollform. Messzeile vorher/nachher je Form im Bau; Beschreibung des Weges höchstens 600 Byte Freitext, Fehlerliste auf Codes beschränkt; Schwelle Kurzform 22 118 Byte (90 % von 24 576), Vollform 49 152 Byte; bei Erreichen Frage an den product-owner, **die Grenze wird nicht angehoben**.
- **Körpergrenze** (Lehre #12): beide Wege bleiben bei den 16 KiB des Bestands (`Jsonanfrage.HoechstgroesseInByte`) vor dem Puffern, Ablehnung 413 `anfrage.zu-gross`; Grenzprobe fürs Gate: `Content-Length: 16385` und chunked 1 MiB, je auf beiden Wegen. Der Rohtext (2 000 Codepunkte, höchstens 8 000 Byte) liegt weit darunter. *Notiz für I0256 (Beschreibung im Anlegedialog, Karte #304; dort entschieden, hier nur Vorschlag)*: Der Weg mit Beschreibung bekommt eine eigene, höhere Körpergrenze (Vorschlag 256 KiB wie bei `PATCH` der Beschreibung; 20 000 Codepunkte × 12 B JSON-Escape = 240 000 B). Sie darf nicht am Bestandsweg hängen: die Grenze wird vor dem Puffern aus der Form des Weges gewählt (eigener Endpunkt oder eigene Grenze je Route, nie global angehoben), der Weg ohne Beschreibung puffert weiter höchstens 16 KiB. Grenzprobe je Weg: `Content-Length` und chunked jeweils eins über der Grenze, plus 16 385 B auf dem Bestandsweg (413 `anfrage.zu-gross`).
- **Sicherheit**: **Angriffsmatrix nötig**, Label `sicherheit` — neuer Weg an einer Zugriffsgrenze, Fremdtext mit Mustern, neue Existenzantwort. Mindestens: D1 Orakel ohne Recht und mit Recht ohne Sicht (Byte-Gleichheit gegen Anlage); D2 `class:` mit Schlüssel einer Klasse eines anderen Boards verhält sich wie unbekannt; D3 Stilllegung zwischen Vorschau und Anlage (die Anlage entscheidet, nie die Vorschau); D4 Wettlauf Klasse oder Anwendung entfernt zwischen Auflösung und Schreiben (nie 500; Sperre vor dem Einfügen); D5 Unicode (Homoglyphen, Steuer- und Richtungszeichen, Surrogate, ordinal statt kulturabhängig); D6 Last (2 000 Codepunkte aus lauter Wörtern, 20/21 je Art, Abfragezähler); D7 Protokoll ohne Wortlaut; D8 Flag mit nicht-boolschem Wert; D9 Vorschau mit Key → 401/403; D10 `schnelleingabe: true` zusammen mit `key` (#39): die Wiederholung liest nur.
- **Oberfläche**: betroffen, Label `oberflaeche`; Artboard D0010 ergänzen **vor** dem Bau (gestalter).
- **Nachbarn**: *#39 (ADR-0100, baubereit)*: Der Schlüsselabgleich kommt **vor** der Auflösung; ein Treffer liest nur und ignoriert Titel und Felder der Wiederholung (ADR-0100 Entscheidung 3 A) — die rein formale Zerlegung darf vorher laufen, die Auflösung nicht; sonst bricht eine Wiederholung nach Stilllegung oder Entfernen der Klasse mit 400. *#96 Mehrere Aufgaben aus einer Liste*: ruft die Zerlegung je Zeile und die Auflösung **einmal** über alle Zeilen (darum nimmt sie eine Liste); der Schreibkern ist derselbe, die Fehler einer Zeile brechen alle ab. *#97 Duplizieren*: kopiert Klasse, Zuständige, Labels, Fälligkeit und Herkunft über dieselbe Erweiterung des Schreibkerns (`Aufgabenfelder`); #95 liefert sie zuerst. *#98 Nummer aus dem Nummernkreis*: wird `board` optional, bleibt die Vorschau board-pflichtig (Klassen hängen am Board); ohne Board ist `class:` Text. *#36 Sammelanfragen*: keine Berührung; gleiche Fehlerform (`feld`, `code`) wird nicht erzwungen. *Nummern*: ADR-0104 und A00159/A00160 sind die nächsten über `main` und alle `karte/*` (zuletzt ADR-0103 und A00158 auf `karte/76`); keine Migration, daher keine Kollision mit 0049/0050.
- **Folgeaufgaben**: siehe Bericht (Vorschläge für Anforderungen).
- **Akzeptierte Schwächen**: (1) kein Vorschau-Ergebnis ohne Server; (2) ein Tippfehler bleibt Text, wenn die Vorschau übergangen wird; (3) `heute` ist die Zone des Servers, nicht die des Menschen, bis I0141 sie festlegt; (4) `TT.MM.` ist „nächstes Vorkommen“, nicht „dieses Jahr“; (5) die Regel Erwähnung (R00052, `@pk,` zählt als Erwähnung im Fließtext) und die Regel Wort (hier, nur eigenständige Wörter) sind verschieden — die Folgenwarnung zählt weiter Erwähnungen, die Schnelleingabe nur eigenständige Wörter; (6) `label:` mit Anführungszeichen im Text ist nur über das Feld `labels` möglich.

## Erprobt

Nichts gebaut. Gelesen: `AufgabeAnlegen.cs`, `Aufgabenanlegeschritt.cs`, `AufgabenRepository.cs` (`SchreibeUebernahmeAsync`, Herkunft), `AufgabenherkunftTransaktion.cs`, `Aufgabenherkunftspruefung.cs`, `Faelligkeitsregel.cs`, `Labelregel.cs`, `Kuerzelregel.cs`, `Klassenwerte.cs`, `Aufgabenendpunkt.cs`, `aufgabe-neu.js`; kanbanD `R00028`. Die Leistungsannahme (≤ 4 Abfragen, p95 < 300 ms bei 20 tippenden Menschen) ist eine Abnahme-Probe des Baus; ihr Zähler ist Durchsetzung (c).

## Offene Fragen

1. **An den product-owner — Zeitzone**: Reicht die Zone des Servers für `due:morgen` bis I0141 die Tageszone festlegt? Empfehlung: ja; die Vorschau nennt das Datum ausgeschrieben, eine Abweichung ist sichtbar. Alternative: der Browser sendet `heute` (Entscheidung 4 B).
2. **An den product-owner — Beschreibung im Dialog**: Der Auftrag nennt „alle Felder“. Empfehlung: in dieser Karte Klasse, Labels, Fälligkeit, Herkunft; die Beschreibung als eigener Knoten, weil sie 20 000 Codepunkte tragen darf und dafür die 16-KiB-Körpergrenze des Anlegens eigens angehoben und gemessen werden müsste (Lehre #12).
