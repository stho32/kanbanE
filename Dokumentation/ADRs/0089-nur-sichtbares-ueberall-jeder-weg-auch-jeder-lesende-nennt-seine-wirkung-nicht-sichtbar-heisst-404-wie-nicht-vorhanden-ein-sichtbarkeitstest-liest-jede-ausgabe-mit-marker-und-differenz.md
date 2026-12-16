# ADR-0089: Nur Sichtbares, überall — jeder Weg, auch jeder lesende, nennt seine Wirkung; nicht sichtbar heißt 404 wie nicht vorhanden (nie 403); ein Sichtbarkeitstest liest jede Ausgabe mit Marker und Differenz

**Status**: Akzeptiert — Fragen 1 und 2 vom PO nach Empfehlung entschieden (2026-12-12); Seitenkanal-Liste später auf sechs (2026-12-13) und sieben Zeilen (2026-12-14) erweitert, siehe Nachtrag
**Datum**: 2026-12-12
**Entscheider**: Claude (autonom, architekt, Karte #90 I0090, Lauf 90-architekt-1)
**Kontext-Anforderung**: — (WBS I0090 Nur Sichtbares, überall, Fertig-Kriterium: „hat `jb` kein Recht auf ‚Personal‘, erscheint bei Umschalter, Suche, Berichte, Ereignisstrom und API nichts von ‚Personal‘, und ein direkter Aufruf eines Boards oder einer Aufgabe von ‚Personal‘ bekommt 403“; Vision Leitplanken 3, 6, 11, 12)
**Erprobt durch**: — (Bestand per Lesen belegt; jede Festlegung ist als Test prüfbar, keine Annahme braucht eine Wegwerf-Probe)
**Ergänzt**: ADR-0088 (Wirkung als Pflichtangabe: hier auf lesende Wege ausgedehnt), ADR-0007 (Sichtbarkeit an einer Stelle: Durchsetzung „Test je Route“ für das Lesen), ADR-0015 und ADR-0021 (404 für nicht sichtbar), ADR-0046 und ADR-0068 (Strom prüft die Sichtbarkeit ohne Zwischenspeicher)

## Kontext

**Bestand (Code im Zweig `karte/90` = `main` 8475fe4e, gelesen 2026-12-12; ADR-Nummern über `main` und alle `karte/*`: höchste 0088 in `karte/89`, A-Nummern: höchste A00143 in `karte/89`)**:

- **35 `MapGet` in `KanbanE.Web`** (`grep MapGet(`). Die Frage „sieht dieser Benutzer das?“ entscheidet wie beim Schreiben **je Interactor oder Repository**, nicht zentral; die Zugangsgrenze (anonym | auch-key | sitzung) setzen `Anmeldepflicht`/`Wegtransformer` zentral (ADR-0064). Die vollständige Tabelle mit Fundstelle je Weg steht in [A00144](../Architektur/A00144-sichtbarkeit-der-lesewege.md). Gruppen: 7 Wege mit Board im Pfad oder in der Abfrage, 2 Aufgabenwege, 3 Mengenwege über die sichtbaren Boards (`GET /api/boards`, `/api/board-uebersicht`, `/api/archivierte-boards`), 6 Wege nur für den Superadmin, 9 instanzweite Verzeichnisse für jeden Angemeldeten ohne Boardinhalt, 2 eigene Daten, 6 anonym.
- **Befund Server: kein Loch im Code gefunden, aber nirgends bewiesen.** Alle 12 Wege mit Boardinhalt entscheiden die Sichtbarkeit als **erste** Abfrage und antworten für „nicht sichtbar“ wie für „nicht vorhanden“: Board über `RechteRepository.FindeSichtbaresAsync` (`Sichtbarkeitsfilter.Parameter`, `RechteRepository.cs:128`; Aufrufer `BoardAnsehen.cs:21`, `KartenSeiteLesen.cs:29`, `BoardInfoLesen.cs:13`, `BoardTranskriptLesen.cs:22`, `RechteLesen.cs:14`, `BoardstromAbonnieren.cs:27`), Aufgabe über `PlatzRepository.LiesSichtbareDerAufgabeAsync` (`AufgabeLesen.cs:50`, `KommentareLesen.cs:45`), Mengen über die Quellen `Sichtbarkeitsfilter.QuelleFuerSuperadmin|QuelleMitBoardrecht|QuelleArchivierteVerwaltbar` (`BoardsuchRepository.cs:32-33`, `BoarduebersichtRepository.cs:82-84`, `ArchivierteBoardsRepository.cs:14`, `BoardarchivAnzahlRepository.cs:10`). Der Rückverweis einer ausgegliederten Aufgabe nennt die Quelle nur, wenn der Leser ein Board der Quelle sieht (`AufgabeLesen.cs:75`, ADR-0056 Festlegung 7). Der Strom meldet je Board und ohne Inhalt und prüft beim Verbinden, beim Herzschlag und sofort bei `recht.*` und `board.archiviert` (A00081).
- **Was es an Tests gibt**: je Interactor einzelne Tests; ein SQL-Abtasttest für den Boardzustand (`BoardzustandFilterSqlTests`: jede Lesung von `dbo.Board` ist gefiltert oder begründet); ein Äquivalenztest der beiden Formen des Sichtbarkeitsfilters (ADR-0021). **Nichts**, das alle Lesewege und alle Ausgabekanäle gegen ein verborgenes Board abtastet; X00002 nennt den „Test je Route mit Board-Bezug“ als Durchsetzung, er ist nicht gebaut.
- **Vergessens-Szenario ist real**: sechs Zweige lieferten neue Lesewege (`karte/77` Klassen des Boards, `/78` Anwendungen je Board im Kopf der Sicht, `/79` Termine, `/80` und `/81` Berichte, `/82` Transkripte; Stand 2026-12-13: 77, 79, 80, 81 sind auf `main`, 78 und 82 offen). Jeder davon liest Boardinhalt; keiner wird von einem Test erfasst, der die Menge nicht selbst zieht.
- **Der Widerspruch zum Kriterium**: das Fertig-Kriterium verlangt für den direkten Aufruf „403“. Im Bestand antwortet jeder Weg für ein nicht sichtbares Board 404 `board.nicht-gefunden` und für eine nicht sichtbare Aufgabe 404 `aufgabe.nicht-gefunden`, im Rumpf gleich dem für ein nicht vorhandenes Ziel (ADR-0015, ADR-0021; A00081 „404 … derselbe Rumpf“; Angriffsmatrix I0089 E5 und O1–O4 auf `karte/89`). 403 `recht.fehlt` bekommt nur, wer das Board **sieht** und für die Handlung zu wenig Stufe hat (Eingeladener auf Verwaltungswegen, `RechteLesen.cs:20`, `Boardloeschzugang.cs:66`).
- **Seitenkanäle, die der Bestand hat**: die Ereignisnummer `data.id` des Stroms kommt aus der globalen Sequenz `dbo.EreignisNr` (`0003_boards.sql:74`, `Strommeldung.cs:67`) — Lücken in den Nummern eines sichtbaren Boards zeigen, dass anderswo Ereignisse geschrieben wurden; die Nummern eines **globalen** Nummernkreises (R00100) laufen über alle Boards des Kreises, Lücken zeigen Aufgaben fremder Boards. Beide tragen keinen Inhalt, nur eine Zahl.

**Qualitätsszenarien, die den Schnitt treiben**:

1. **Neuen Lese-Weg vergessen** — ein Entwickler fügt einen `GET` mit Boardinhalt hinzu und vergisst die Sichtbarkeit: der Start verweigert den Weg, bis er seine Wirkung nennt; der Sichtbarkeitstest wird rot, sobald ein Marker aus „Personal“ in der Antwort steht. Maß: 0 Wege ohne Angabe, 0 Marker in 100 % der Antworten.
2. **Nichts von „Personal“** — `jb` ohne Recht: in jeder Antwort und jedem Ausgabekanal (Liste, Suche, Übersicht, Archiv, Strom, Aufgabenfenster, Fehlertexte, Zähler, Seitenzahlen) ist das Ergebnis dasselbe wie in einer Instanz, in der „Personal“ nicht existiert. Maß: Differenz 0 bis auf die feste Ausnahmeliste.
3. **Kein Existenzorakel** — eine Anfrage an „Personal“ und eine an eine nicht vorhandene Adresse sind für `jb` nicht zu unterscheiden (Status, Fehlercode, Rumpf, Köpfe). Maß: byte-gleich bis auf Datum und Anfragekennung.
4. **Entzug wirkt sofort** (ADR-0046) — wird `jb` das Recht entzogen, bekommt sein nächster Aufruf 404, ein offener Strom endet in unter 1 s ohne Zwischenspeicher.

## Optionen

### Variante A — Zentral in der Web-Pipeline: ein Filter löst Board und Aufgabe aus dem Pfad auf und prüft die Sichtbarkeit vor dem Endpunkt

| | |
|---|---|
| Stärke | eine Stelle; ein vergessener Weg ist zu |
| Schwäche | `KanbanE.Web` liest Rechte und löst Boards auf (Datenzugriff im Adapter, X00002 R2/R4); der Filter sieht nur den Pfad, nicht die Mengen (Liste, Suche, Zähler, Übersicht: die Sichtbarkeit steckt in der Abfrage); er sieht weder die Aufgabenregel (Sicht über **ein** Board von mehreren) noch den Rückverweis; er verdoppelt die Sperre-Frage (ADR-0046 Wettlauf) |

### Variante B — Sichtbarkeit bleibt je Interactor; jeder Weg (auch `GET`) **nennt** seine Wirkung als Pflichtangabe; der Start verweigert Wege ohne sie; ein Sichtbarkeitstest zieht seine Menge aus der Beschreibung und liest jede Ausgabe nach Marker und Differenz

| | |
|---|---|
| Stärke | kein Umbau der Interactors; dieselbe Pflichtangabe wie ADR-0088 (`wirkung` in `GET /api/endpunkte`, ein Mechanismus für Schreiben und Lesen); der Test prüft die **Ausgabe**, nicht den Weg dorthin — er fängt auch einen Zähler oder einen Fehlertext, die kein Filter sieht; neue Wege der Zweige 77–82 sind beim Merge verpflichtet |
| Schwäche | die Angabe ist eine Deklaration (sagt ein Entwickler `offen`, obwohl der Weg Boardinhalt liest, entgeht er der Menge „Board“): Gegenmittel ist der **Markerscan über alle** `GET` unabhängig von der Angabe, nicht nur über die deklarierten; ein Test mit Marker beweist nur, was die Welt enthält — ein Feld, das der Marker nicht befüllt, bleibt unbeprobt (Gegenmittel: Marker in **jedem** Textfeld der Welt, Liste der Felder aus dem Schema des Welt-Bauers) |

### Variante C — Architekturtest über das SQL: jede Lesung von `dbo.Platz`, `dbo.Aufgabe*`, `dbo.Spalte`, `dbo.BoardInfo` in der Fachlogik trägt `Sichtbarkeitsfilter` oder eine begründete Ausnahme (Muster `BoardzustandFilterSqlTests`)

| | |
|---|---|
| Stärke | rot beim Schreiben der Abfrage, nicht erst beim Test mit Welt; billig |
| Schwäche | Lesen nach geprüfter Id ist der Normalfall (`AufgabenleseRepository` liest nach `AufgabeId`, **nach** der Sichtbarkeitsprüfung des Interactors); die Ausnahmeliste wäre länger als die Regel (`KindAusnahmen` hat heute 31 Zeilen) und beweist nur, dass jemand eine Zeile begründet hat, nicht dass der Interactor davor prüft |

### Variante D — Datenbank als zweite Linie: Lesen nur über eine Sicht oder Tabellenfunktion der sichtbaren Boards, bzw. Row-Level-Security mit `SESSION_CONTEXT`

| | |
|---|---|
| Stärke | nicht durch einen vergessenen Weg zu umgehen; Tiefenverteidigung (in ADR-0007 als Rückfallebene genannt) |
| Schwäche | jede Verbindung müsste den Benutzer in den Kontext setzen (Migrationen, Verteiler, Nutzungsvermerke laufen ohne); die Regeln „Sicht über ein Board von mehreren“ und „Rückverweis nur bei sichtbarer Quelle“ sind keine Prädikate einer Tabelle; zweiter Ort für dieselbe Regel (Vision Leitplanke 12); Testdatenbank (A00075) müsste den Kontext liefern |

## Entscheidung

**Gewählt: Variante B**, mit der **404-Regel** als Festlegung 4. Die Entscheidung bleibt dort, wo sie liegt (Interactor, unter der Sperre); was sich ändert: die Menge der Lesewege und ihre Wirkung sind **bekannt, pflichtig und an der Ausgabe geprüft**. Die Schwäche (Deklaration, Marker deckt nur die Welt) nehme ich in Kauf, weil die Gegenmittel billig sind: der Scan läuft über **alle** `GET`, nicht über die deklarierten, und die Welt wird aus der Schemaliste der Textfelder gebaut. A scheitert an Mengen und Aufgabenregel, C an der Ausnahmeliste, D an der Wahrheit der Regel; C bleibt für den Boardzustand, wo es steht, und D bleibt die Rückfallebene aus ADR-0007.

**Festlegungen**

1. **Wirkung für jeden Weg.** ADR-0088 Festlegung 1 gilt ab jetzt für **jede** Methode; für `GET` kommen die Werte `board` (Slug im Pfad oder Abfrage `board`), `aufgabe` (Kennung im Pfad), `sichtbare` (eine Menge, die aus den sichtbaren Boards entsteht: Liste, Suche, Übersicht, Archiv, Zähler), dazu wie dort `instanz`, `eigen`, `offen` (jeder Angemeldete, keine Boardinhalte), `anonym`. Die Mindeststufe zum Lesen ist `eingeladen`; `administrator` tragen `rechte` und `loeschfolgen`. **Ein** Mechanismus (`Wegmetadaten`, Startprüfung, Feld in `GET /api/endpunkte` — nach ADR-0090 in der Kurzform: `wirkung` und `mindeststufe` sind statisch je Weg, nur wo belegt, nie `null`, mit Wertevorrat in `Kurzformfelder.Vorrat`): wer von #89 und #90 zuerst baut, legt ihn an, der zweite erweitert die Werte — Empfehlung an den Director: #89 zuerst (Braucht-Kette), #90 hängt sich an.
2. **Der Start verweigert** jeden Weg ohne Wirkung (`StartVerweigertException`), Fangweg und Dateiausgabe ausgenommen.
3. **Sichtbarkeitstest** (Acceptance, echtes Programm, Treiber über die HTTP-Grenze). Welt: „Personal“ mit einem **Marker in jedem Textfeld** (Titel, Slug, Spaltenname, Kartentitel und -beschreibung, Kommentar, Label, Teilaufgabe, Info-Text, Transkriptwert, Herkunftsverweis, Boardkürzel des eigenen Kreises, Bezeichnung der Klasse des Boards, Termin-Name) und **Sentinelwerten** in Feldern ohne Text (Fever-Zahlen und -Zieltermin, „Rechnen ab“, Termin-Datum, -Farbe, -Linie, -Stärke; E9); die Reihenfolge der Anlage ist fest (E8: alle Zeilen von „Entwicklung“ in beiden Welten zuerst und gleich, die von „Personal“ danach, bis auf einen Termin von „Personal“ vor dem ersten von „Entwicklung“); die Aufgabe auf beiden Boards trägt eine Klasse, die nur „Personal“ führt (geerbte Klasse, R00136: für `jb` nur der Schlüssel, ohne Bezeichnung und Farbe, byte-gleich einem Schlüssel ohne Eintrag) und ein sichtbares Board „Entwicklung“ mit einer Aufgabe, die auch auf „Personal“ steht; `jb` sieht nur „Entwicklung“, `mi` ist Administratorin beider. Die Menge ist **`GET /api/endpunkte` gefiltert auf `GET`**, nicht eine Liste im Test. Proben:
   - **S1 Adresse**: je Weg `board` und `aufgabe`: Anfrage mit der Adresse von „Personal“ als `jb` (Sitzung, wo erlaubt auch Key) ⇒ Status, Fehlercode, Rumpf und Köpfe gleich der Antwort für eine nicht vorhandene Adresse; Positivkontrolle: dieselbe Anfrage als `mi` ⇒ 200 mit Marker.
   - **S2 Mengen**: je Weg `sichtbare`: ohne und mit `q` = Marker, jede Seitengröße, `zustand` aktiv und archiviert, Seite hinter dem Ende ⇒ kein Marker im Rumpf; `gesamt`, Kartenzahl und Archivzahl gleich der Welt ohne „Personal“ (Differenz).
   - **S3 Strom**: Öffnen für „Personal“ ⇒ 404 ohne Strom; auf „Entwicklung“ geöffnet erzeugen Aktionen auf „Personal“ (Karte anlegen, kommentieren, Recht ändern) **keine** Zeile; Positivkontrolle: dieselbe Aktion auf „Entwicklung“ erzeugt eine.
   - **S4 Alle übrigen `GET`**: Markerscan über jeden Rumpf; `instanz`-Wege ⇒ 403 für `jb`; `offen`, `eigen`, `anonym` stehen in einer festen Liste mit Begründung (Neuzugang bricht den Test).
   - **S5 Differenz**: die Rümpfe aller `GET` für `jb` in der Welt **mit** „Personal“ sind gleich denen in der Welt **ohne**, bis auf die feste Ausnahmeliste (Zeitstempel, Guids, die Ereignisnummer, die Nummern eines globalen Kreises; Festlegung 6).
   - **S6 Entzug**: `jb` bearbeiten auf „Personal“, danach Entzug ⇒ nächster `GET` 404, offener Strom endet mit `zugriff.beendet` in unter 1 s (Regression von ADR-0046).
4. **Nicht sichtbar heißt 404, nie 403.** Ein 403 für „Personal“ unterschiede ein vorhandenes von einem nicht vorhandenen Board und verletzte „nichts von ‚Personal‘ erscheint“ (Szenario 3). 403 `recht.fehlt` bleibt dem, der das Ziel sieht. Die Antwort ist die des Bestands, je Weg mit seinem Code (`board.nicht-gefunden` und `aufgabe.nicht-gefunden` beim Lesen, `board.unbekannt` auf den Verwaltungswegen; verglichen wird je Weg mit dem nicht vorhandenen Ziel, nicht über Wege hinweg), gleiche Rümpfe; die Reihenfolge bleibt 401, dann Zugangsgrenze (Key an Sitzungsweg ⇒ 403 `anmeldung.sitzung-erforderlich`, gleich für vorhanden und nicht vorhanden), dann Pfadform, dann Sichtbarkeit, dann Recht, dann Körper. **Das Fertig-Kriterium ist damit wörtlich nicht erfüllbar**; Frage 1 an den PO.
5. **Oberfläche**: kein neues Element, kein Artboard. Browserprobe nach Festlegung 6 aus ADR-0088 (nur sichtbare Elemente per `checkVisibility()`), erweitert um den **Markerscan der Seite** in Umschalter, Suche, Boardübersicht, Archiv (Reiter „Archiviert“, auch `#/archiv`), Aufgabenfenster (Aufgabe auf zwei Boards: genannt wird nur das sichtbare), Fehlerseite der direkten Adresse (`/b/personal`, Aufgabenadresse): `innerText`, `document.title`, `aria-label`, `title`, `alt`, `value`, `data-*` und die Schlüssel von `localStorage`; plus Entzug bei geöffneter Sicht (Umschalter, Strom endet) — danach kein Marker mehr im sichtbaren Teil.
6. **Bewusst nicht erfasste Seitenkanäle** (feste, geschlossene Liste in A00144, sieben Zeilen; PO #90 Frage 2, E3, E4, Termin-Id, Kommentar-Id und Spalten-Id): (1) die Ereignisnummer im Strom (globale Sequenz), (2) die Nummer in einem **globalen** Nummernkreis (R00100), (3) die instanzweiten Verzeichnisse (Personen, Benutzer-Suche, Klassen-Vorgabe, Signale, Anwendungen, Remotes, Transkriptvorgabe: Name einer Person, die nur auf „Personal“ arbeitet, steht im Verzeichnis, ohne Bezug zum Board), (4) `nurHier` der Löschfolgen, (5) die Spaltennummer eines fremden Boards im Strom bei gemeinsamer Aufgabe, (6) die Termin-Id, nur `id` der Einträge von `GET /api/boards/{slug}/termine` (enge Ausnahme, E10), (7) Kommentar-Id und Spalten-Id, nur die Zahl in den Antworten der lesenden Wege (Nachtrag 2026-12-14). Jede Zeile trägt eine Begründung und ist an Weg und Feld gebunden; der Differenztest nimmt genau diese Felder aus. Eine Erweiterung braucht eine eigene PO-Zeile. (Zeilen 8 bis 10 seit #35 und #113: siehe Nachtrag 2026-12-16.)

## Konsequenzen

**Positiv:**
- Ein neuer `GET` ohne Wirkung startet nicht; ein neuer Lese-Weg, der Boardinhalt ausgibt, macht den Marker- oder den Differenztest rot — ohne Review als einzige Linie.
- X00002 bekommt seine Durchsetzung „Test je Route“ für das Lesen, aus der Beschreibung gezogen und nicht gepflegt.
- Der Test fängt, was kein Filter sieht: Zähler, Seitenzahlen, Fehlertexte, Strom, Rückverweise.
- Kein Eingriff in die Sperrfolge, keine neue Abhängigkeit, kein neuer Zyklus.

**Negativ / in Kauf zu nehmen:**
- Rund 35 Zeilen Metadatum (mechanisch) und eine Welt mit Markern in jedem Feld, die mit jedem neuen Textfeld mitwachsen muss (Gegenmittel: Feldliste aus dem Schema des Welt-Bauers; ein Test, dass jedes Textfeld einen Marker trägt).
- Die Angabe kann falsch sein (Deklaration); eingegrenzt durch Markerscan über **alle** `GET`.
- Der Differenztest braucht zwei Welten (mit und ohne „Personal“) und eine Ausnahmeliste, die ehrlich bleiben muss.
- Die Ereignisnummer und die Nummern globaler Kreise bleiben ein Seitenkanal (kein Inhalt, nur Lücken in einer Zahl).
- Wege der Zweige 78 und 82 tragen die Angabe erst nach ihrem Merge nach; wer zuerst mergt, nimmt sie auf (Hinweis an den Director). Termine, Berichtsbasis und Fever (77 bis 81 auf `main`) sind im Bau der Karte eingerechnet.

**Durchsetzung (Makro, X00002):** der Start (Pflichtangabe), der Sichtbarkeitstest (S1–S6), die feste Liste (Ausnahmen), die Browserprobe (Festlegung 5). Review-Punkt der Rolle `architektur-reviewer`: ein neuer `GET` mit Wirkung `offen`, `eigen` oder `anonym` braucht eine Begründung im Diff der festen Liste; ein neues Textfeld im Datenmodell trägt einen Marker in der Welt.

**Folgeentscheidungen / Aufgaben** (Vorschläge für Anforderungen, nicht Code dieser Karte):
- [ ] Interaction I0090 Bau: `wirkung` für `GET`, Startprüfung, Sichtbarkeitstest S1–S6 (Ziel, Bausteine A00144, A00143, Abnahme: siehe Bericht).
- [ ] Angriffsmatrix I0090 (security-reviewer, vor dem Bau): Zeilen S1–S12 siehe Bericht.
- [ ] Browserprobe (Festlegung 5) als eigene Interaction oder Feature, nach dem Test auf API-Ebene.

## Pre-Mortem

1. **Die Welt hat ein Feld vergessen.** Ein neues Textfeld ohne Marker bleibt unbeprobt und läuft aus. Früh-Indikator: ein Datenmodell-Diff ohne Änderung der Welt. Gegenmittel: Feldliste aus dem Schema des Welt-Bauers, Test „jedes Textfeld trägt einen Marker“.
2. **Die Ausnahmeliste wächst.** Jeder grüne Test ist ein Eintrag mehr (sie ist von drei auf sieben Zeilen gewachsen, je mit PO-Zeile). Früh-Indikator: mehr als etwa zehn Zeilen, ab der achten prüft der architekt eine Gruppierung oder eine Zeile ohne Begründung. Gegenmittel: Review-Punkt, jede Zeile nennt ihre Frage an den PO (Festlegung 6).
3. **404 und 403 laufen wieder auseinander.** Ein neuer Weg antwortet für „nicht sichtbar“ mit 403, weil der Entwickler das Kriterium wörtlich liest. Früh-Indikator: S1 rot. Gegenmittel: S1 prüft **Gleichheit mit dem nicht vorhandenen Ziel**, nicht einen festen Statuscode; das Kriterium wird in der WBS umformuliert (Frage 1).

## Fragen an den PO — beantwortet am 2026-12-12 nach Empfehlung (`AI-Team/po-entscheidungen.md`)

1. **403 oder 404 für den direkten Aufruf von „Personal“?** Das Kriterium sagt 403; der Bestand und ADR-0015, -0021, -0046, -0088 antworten 404, damit niemand ein vorhandenes von einem nicht vorhandenen Board unterscheiden kann. **Empfehlung: 404, das Kriterium lautet künftig „bekommt dieselbe Antwort wie für ein Board, das es nicht gibt“** (der planer ändert die Zeile in der WBS und die Anforderung). Wer 403 will, müsste die Antwort für „nicht vorhanden“ auch auf 403 stellen: dann verrät jede Adresse nichts mehr, aber jeder Tippfehler hieße „Kein Recht“ — das ist die Alternative, nicht der Bestand.
2. **Zahlen als Seitenkanal**: bleibt die Ereignisnummer im Strom (globale Sequenz) und die Nummer in einem boardübergreifenden Kreis ein bekannter, unschädlicher Seitenkanal (nur Lücken, kein Inhalt)? **Empfehlung: ja, akzeptieren**, in der festen Liste mit Begründung; ein Strom-Zähler je Board wäre ein Umbau von Strom und Fortsetzung (`Last-Event-ID`) ohne Gegenwert, solange kein Szenario ihn fordert.

## Nachtrag 2026-12-13 (Karte #90, Lauf 90-architekt-2)

Gegen den Stand `main` und die Berichte 90-planer-3, 90-planer-4, 90-security-reviewer-2 geprüft; berichtigt wurde nur, was nicht mehr stimmt (Status, Fragen, Festlegungen 1, 3, 5, 6, Folgen, Pre-Mortem 2). Unverändert gültig: Entscheidung (Variante B), 404-Regel, Mindeststufen, die 12 Wege mit Boardinhalt (jetzt 10 `board` und 2 `aufgabe` statt 9 zur Basis 8475fe4e) und die Gegenmittel. Der Kontext nennt weiter die Basis 8475fe4e mit 35 `MapGet`; Stand `main` sind 38 (Termine #79, Berichtsbasis #80, Fever #81, je Wirkung `board`, 404 `board.nicht-gefunden`), Inventar in A00144. Neu seit der Entscheidung: Liste auf sechs Zeilen (PO E3, E4, Termin-Id), geerbte Klasse als Welt-Regel und Probe (PO-Zeile „Aufgabe auf zwei Boards“), Welt-Regeln E8 bis E10 der Angriffsmatrix, Kurzform nach ADR-0090.


## Nachtrag 2026-12-14 (Karte #90, Lauf 90-architekt-3)

PO-Entscheidung (`AI-Team/po-entscheidungen.md`, Zeile 529): Festlegung 6 erhält Zeile 7, Option (a), keine Programmänderung. Wortlaut: „(7) Kommentar-Id und Spalten-Id: die laufende Nummer eines Kommentars oder einer Spalte in den Antworten der lesenden Wege stammt aus einer instanzweiten Folge; eine Lücke zeigt nur, dass irgendwo ein Kommentar oder eine Spalte angelegt wurde.“ Nur die Zahl, nie Text, Autor, Zeitpunkt, Name, Reihenfolge oder Board; der Sichtbarkeitstest nimmt genau diese beiden Felder vom Differenzvergleich aus. Zeile 5 unberührt, Liste bleibt geschlossen. Risiko 2: Stand sieben von etwa zehn. Id je Board wäre ein Datenformat-Umbau im Bestand ohne Inhaltsgewinn.

## Nachtrag 2026-12-16 (Karte #113, Lauf 113-architekt-2)

Zur Festlegung 6, die Liste hat nach den PO-Zeilen zehn Zeilen (Einzelheiten in A00144): Zeile 8 `Eingang` (Cursor von `GET /api/aufgaben`, #35, 2026-12-14, bisher nur in A00144), **Zeile 9** die Ereignisnummer im Cursor des Verlaufs (nur `weiter` und `nach` von `GET /api/aufgaben/{guid}/verlauf`; PO #113 Frage 2, 2026-12-16) und **Zeile 10** die **anonyme Bewegung** (PO #113 Frage 1, 2026-12-16, B eng; ADR-0121 Festlegung 14). Zeile 10 ist die erste Ausnahme **mit Inhalt**: ein Eintrag „Auf einem anderen Board bewegt.“ mit Art, Zeitpunkt, Person (`wer`, `ueber`) und Nachtrag, für Bewegen und Zugang gleich, ohne Board, Slug, Titel, Id und Spalte, nur im Verlauf einer Aufgabe und in der Board-Folge von I0043 (dieselbe Sichtfunktion). Der Differenztest S5 nimmt genau diese Einträge aus (die Zeile 10 ist an Weg und Feldmenge gebunden; ein Feld mit Boardbezug darin, ein Eintrag anderer Art oder ein Unterschied zwischen Bewegen und Zugang macht ihn rot); Feldänderungen und `aufgabe.board-entfernt` verborgener Boards bleiben strikt weg. Der Satz „nichts von ‚Personal‘ erscheint“ (Szenario 3) gilt damit für alles außer diesen Zeilen: Dasein, Zeit und Handelnder einer Bewegung sind sichtbar, nie ihr Ort. Datierte Ergänzung; die Festlegung 6 selbst und ihre Zeilen 1 bis 7 bleiben wie beschlossen.

## Quellen / Bezüge

- Code: `Source/KanbanE.BL/Boards/Rechte/Sichtbarkeitsfilter.cs`, `RechteRepository.cs:128`, `Boards/Ansicht/BoardAnsehen.cs:21`, `KartenSeiteLesen.cs:29`, `SichtbareBoardsLesen.cs`, `Boards/Suche/BoardsuchRepository.cs:32`, `Boards/Uebersicht/BoarduebersichtRepository.cs:82`, `Boards/Archivierung/ArchivierteBoardsRepository.cs:14`, `Boards/Info/BoardInfoLesen.cs:13`, `Boards/Rechte/Verwaltung/RechteLesen.cs:14`, `Boards/Loeschung/Boardloeschzugang.cs:66`, `Transkripterfassung/BoardTranskriptLesen.cs:22`, `Aufgaben/Lesen/AufgabeLesen.cs:50,75,82`, `Aufgaben/Kommentare/KommentareLesen.cs:45`, `Boards/Platzierung/PlatzRepository.cs:148,208`, `Boards/Strom/BoardstromAbonnieren.cs:27`, `Ereignisse/Strommeldung.cs:67`, `Migrationen/0003_boards.sql:74`; Tests `KanbanE.BL.Tests/Architektur/BoardzustandFilterSqlTests.cs`.
- Zweige: `karte/89` (ADR-0088, A00143, Angriffsmatrix I0089 mit E5 und O1–O4 — Mechanismus und 404-Regel), `karte/77` bis `karte/82` (neue Lesewege, noch nicht auf `main`).
- Dokumente: A00144, A00015, A00053, A00081, A00131, X00002; ADR-0007, -0015, -0021, -0046, -0048, -0056, -0064, -0068, -0069, -0081, -0088.
