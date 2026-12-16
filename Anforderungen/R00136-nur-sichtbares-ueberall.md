---
id: R00136
status: Neu
datum: 2026-12-13
---

# R00136: Nur Sichtbares, überall

## Beschreibung

Wer kein Recht auf ein Board hat, erfährt von ihm nichts — nicht über Umschalter, Suche, Boardübersicht, Archiv, Aufgabenfenster, Berichte, Ereignisstrom oder API, nicht über Zähler und Seitenangaben, und eine direkte Adresse des Boards oder einer seiner Aufgaben bekommt dieselbe Antwort wie eine Adresse, die es nicht gibt. Jeder lesende Weg der API nennt dafür seine Wirkung als Pflichtangabe (wie die Schreibwege seit R00133); ein Weg ohne sie lässt das Programm nicht starten, und ein Test liest jede Ausgabe aller lesenden Wege nach einem Marker des verborgenen Boards und vergleicht sie mit einer Welt, in der es das Board nicht gibt. Die Oberfläche wird in jeder Sicht, die das verborgene Board berühren könnte, nach demselben Marker abgesucht.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielgruppe („jeder sieht nur, was ihn angeht“), Zielbild 2 (Benutzer mit Rechten je Board; API-Keys erben die Rechte ihres Benutzers), Leitplanke 3 (Oberfläche und Agenten über dieselbe REST-API) und Leitplanke 6 (ein Agent darf nie mehr als sein Benutzer).

Nicht Umfang: Sperren für Eingeladene an Schreibwegen (R00133, I0089); Rechte an Aufgaben auf mehreren Boards beim Ändern und Löschen (I0091); verdeckte Verweise im Verlauf und bei „wartet auf“ (I0092); die Seitenkanäle der festen Ausnahmeliste (PO #90 Frage 2, E3, E4, Termin-Id, Kommentar-Id und Spalten-Id, Cursor `Eingang` — PO #35 Zeile 546, Cursor des Verlaufs und anonyme Bewegung — PO #113 Zeilen 579–580); der instanzweite Zähler der Klassenschlüssel beim Anlegen einer Klasse (`klasse.schluessel-erschoepft`, Schreibweg, R00123/I0077 — PO #90 „Hinweis Klassenschlüssel“: keine neue Zeile der Liste; ein Weg, der den Inhalt eines fremden Schlüssels preisgibt, ist ein Muss der Schreibwege-Karte).

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Slug](../Dokumentation/Domaenenwissen/D00002-slug.md)
- [Nummernkreis](../Dokumentation/Domaenenwissen/D00005-nummernkreis.md)
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Stufe](../Dokumentation/Domaenenwissen/D00011-stufe.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Zuletzt benutztes Board](../Dokumentation/Domaenenwissen/D00020-zuletzt-benutztes-board.md)
- [Anfrage-Kennung](../Dokumentation/Domaenenwissen/D00027-anfrage-kennung.md)
- [Instanzrecht](../Dokumentation/Domaenenwissen/D00044-instanzrecht.md)
- [Weg (API)](../Dokumentation/Domaenenwissen/D00052-weg-api.md)
- [API-Beschreibung](../Dokumentation/Domaenenwissen/D00053-api-beschreibung.md)

„Wirkung (eines Wegs)“, „Mindeststufe“ und „Marker“ fehlen im Glossar — Eintrag durch den fachspezialisten (Definitionen: A00143, A00144).

## User Stories

Personen und Daten: `mi` „Mira Imhof“ ist Administratorin von „Entwicklung“ und „Personal“; `jb` „Jonas Bauer“ ist auf „Entwicklung“ eingeladen, hat auf „Personal“ kein Recht und hat einen API-Key. „Personal“ (Slug `zqx7personal`, eigener Nummernkreis `zqx7personal`) trägt in jedem Textfeld, das ihm gehört, den Marker `zqx7personal` (im Kürzelformat `ZQX`): Titel, Spalten, Aufgaben nur auf „Personal“ mit Beschreibungen, Kommentaren, Labels, Teilaufgaben und Herkunftsverweis, Info-Text, Transkriptwerte, Name eines Termins, Bezeichnung einer Klasse des Boards, eine archivierte Aufgabe; „Rechnen ab“, „Erledigt heißt“ und die Fever-Einstellungen von „Personal“ weichen von der Vorgabe ab. Die Aufgabe `zqx7personal#1` liegt nur auf „Personal“. Die Aufgabe `entwicklung#3` liegt auf „Entwicklung“ und auf „Personal“; ihre Felder gehören der Aufgabe, sind für beide Boards sichtbar (ADR-0048 8-A) und tragen **keinen** Marker; sie trägt die Klasse `vertraulich`, die nur „Personal“ führt (Bezeichnung mit Marker, Farbe `rot`), „Entwicklung“ führt den Schlüssel nicht — ebenso wenig die instanzweiten Verzeichnisse (Personen, Klassen-Vorgabe, Signale, Anwendungen, Remotes). Welt-Regel E1 der Angriffsmatrix: Marker nur in Feldern, die „Personal“ gehören. Zum Vergleich gibt es eine zweite Welt mit denselben Inhalten ohne „Personal“; dort trägt `entwicklung#3` denselben Schlüssel `vertraulich`, den kein Board führt (Schlüssel ohne Eintrag).

### US-1

**Nichts von „Personal“ in Listen, Zählern und Strom**

Als `mi`, die „Personal“ nur für sich und die Personalabteilung führt, möchte ich, dass `jb` in keiner Antwort und keinem Ereignis etwas von „Personal“ erfährt, damit ein Board, auf das jemand kein Recht hat, für ihn nicht existiert.

**Szenario: Suche nach dem Marker**
- **Gegeben** die Welt mit „Personal“
- **Wenn** `jb` die Boards nach `zqx7personal` sucht
- **Dann** ist die Trefferliste leer und meldet keine weiteren Seiten
- **Und** dieselbe Suche als `mi` liefert genau einen Treffer „Personal“

**Szenario: Zähler wie ohne „Personal“**
- **Gegeben** beide Welten
- **Wenn** `jb` Boardliste, Boardübersicht und Archiv mit jeder Seitengröße und Sortierung liest
- **Dann** sind Länge der Liste, „weitere vorhanden“, Kartenzahl je Board und Archivzahl in beiden Welten gleich

**Szenario: Ereignisstrom**
- **Gegeben** `jb` hält den Ereignisstrom von „Entwicklung“ offen
- **Wenn** `mi` auf „Personal“ eine Aufgabe anlegt, kommentiert, ein Recht ändert, einen Termin setzt und eine Klasse des Boards anlegt
- **Dann** erreicht `jb` kein Ereignis
- **Und** legt `mi` danach eine Aufgabe auf „Entwicklung“ an, erreicht ihn genau ein Ereignis

### US-2

**Direkte Adresse wie nicht vorhanden**

Als `mi` möchte ich, dass `jb` mit der Adresse von „Personal“ dieselbe Antwort bekommt wie mit einer Adresse, die es nicht gibt, damit er nicht einmal erfährt, dass das Board existiert.

**Szenario: Board und Aufgabe, mit Sitzung und mit Key**
- **Gegeben** die Adressen `zqx7personal`, die Guid von `zqx7personal#1` und die Kreisadresse `zqx7personal#1`, daneben `gibt-es-nicht`, eine frische Guid und die Kreisadressen `entwicklung#999` (Nummer gibt es nicht) und `gibt-es-nicht#1` (Kreis gibt es nicht)
- **Wenn** `jb` jeden lesenden Board- und Aufgabenweg mit beiden Adressen aufruft, mit Sitzung und mit seinem Key
- **Dann** sind Status, Fehlercode, Rumpf und Köpfe je Weg gleich, bis auf Datum und Anfrage-Kennung
- **Und** keine der Antworten ist 403 „Recht fehlt“
- **Und** dieselben Adressen von „Personal“ liefern als `mi` 200 mit dem Marker (Positivkontrolle: die Adresse trifft wirklich etwas)

Eine Adresse ohne gültige Form (etwa `ZQX-1`: kein `#`, keine Guid) bekommt für beide Seiten dieselbe 400 und belegt deshalb nichts; sie zählt nicht als Probe.

**Szenario: Aufgabe auf zwei Boards**
- **Gegeben** `entwicklung#3` liegt auch auf „Personal“
- **Wenn** `jb` sie liest
- **Dann** sieht er sie mit „Entwicklung“ als einzigem Board, mit ihren eigenen Feldern und ohne Marker
- **Und** ihre Klasse erscheint nur als Schlüssel `vertraulich`, als Text ohne Bezeichnung und ohne Farbe — wie ein Schlüssel, den kein Board führt

### US-3

**Entzug wirkt sofort**

Als `mi` möchte ich, dass `jb` nach dem Entzug seines Rechts auf „Personal“ sofort nichts mehr davon sieht, damit ein Entzug nicht erst nach einer Neuanmeldung gilt.

**Szenario: offener Strom und offene Sicht**
- **Gegeben** `jb` darf „Personal“ bearbeiten und hat das Board in der Oberfläche offen
- **Wenn** `mi` ihm das Recht entzieht
- **Dann** endet sein Ereignisstrom spätestens 1 s nach der Antwort auf den Entzug, die Sicht meldet „Zugriff verloren“, „Personal“ verschwindet aus dem Umschalter, und kein sichtbarer Teil der Seite trägt mehr den Marker
- **Und** sein nächster Aufruf von „Personal“ bekommt dieselbe Antwort wie für ein Board, das es nicht gibt

### US-4

**Die Oberfläche verrät nichts**

Als `jb` möchte ich in keiner Sicht einen Titel, eine Aufgabe oder einen Hinweis von „Personal“ sehen, damit ich nur arbeite mit dem, was mich angeht.

**Szenario: jede Sicht abgesucht**
- **Gegeben** die Welt mit „Personal“
- **Wenn** `jb` Umschalter (mit Suche nach dem Marker), Boardübersicht, Archiv (Reiter „Archiviert“), Board „Entwicklung“, das Aufgabenfenster von `entwicklung#3` und die Adressen des Boards und einer Aufgabe von „Personal“ öffnet
- **Dann** steht der Marker in keinem Text, Titel, Hilfstext, Wert, Datenattribut und keinem Schlüssel des Browser-Speichers
- **Und** die Adresse von „Personal“ zeigt dieselbe Seite wie die Adresse eines Boards, das es nicht gibt

**Szenario: Gegenprobe als Administratorin**
- **Gegeben** dieselben Sichten ohne die beiden Adressen
- **Wenn** `mi` sie öffnet
- **Dann** findet die Suche in jeder Sicht den Marker mindestens einmal

## Funktionale Anforderungen

- Jeder Weg der API trägt genau eine Wirkung, auch jeder lesende; für `GET` gelten `board` und `aufgabe` (Mindeststufe `eingeladen`, für Rechte und Löschfolgen `administrator`), `sichtbare` (Menge aus den sichtbaren Boards), `instanz`, `eigen`, `offen`, `anonym`.
- Ein lesender Weg ohne Wirkung lässt das Programm nicht starten; die Meldung nennt den Weg. Fangweg und Dateiausgabe sind ausgenommen.
- Die API-Beschreibung nennt die Wirkung auch für lesende Wege; die Wege mit `offen`, `eigen`, `anonym` bilden eine feste Liste mit Grund je Weg (A00144).
- Ein Board oder eine Aufgabe, die der Aufrufer nicht sieht, bekommt dieselbe Antwort wie ein Ziel, das es nicht gibt — je Weg mit dessen Fehlercode (`board.nicht-gefunden`, `aufgabe.nicht-gefunden`, `board.unbekannt`), nie 403 „Recht fehlt“; 403 „Recht fehlt“ bleibt dem, der das Ziel sieht und zu wenig Stufe hat.
- Die Klasse einer sichtbaren Aufgabe, deren Schlüssel nur ein unsichtbares Board führt, erscheint als Schlüssel ohne Eintrag: nur der Schlüssel als Text, ohne Bezeichnung, Farbe oder Hinweis auf das andere Board; sie ist nicht neu wählbar, bleibt beim Speichern anderer Felder unverändert und gilt dabei als zulässig (kein 409); eine andere Klasse oder „keine“ ersetzt sie (PO #90 „Hinweis Aufgabe auf zwei Boards“, #77 (1), (4)).
- Bewusst nicht erfasst sind nur die zehn Zeilen der festen Ausnahmeliste (PO #90 Frage 2, E3, E4, Termin-Id, Kommentar-Id und Spalten-Id; Zeile 8 PO #35, `AI-Team/po-entscheidungen.md` Zeile 546; Zeilen 9 und 10 PO #113, Zeilen 579–580): (1) Ereignisnummer im Strom, (2) Nummer in einem boardübergreifenden Nummernkreis, (3) instanzweite Verzeichnisse (Personen, Benutzer-Suche, Klassen, Signale, Anwendungen, Remotes, Transkriptvorgabe), (4) Löschfolgen: `nurHier` von `GET /api/boards/{slug}/loeschfolgen` zählt Aufgaben auf unsichtbaren Boards, (5) Spaltennummer (`spalte`/`vonSpalte`) eines fremden Boards im Strom bei einer gemeinsamen Aufgabe, (6) Termin-Id: die laufende Nummer eines Termins in `GET /api/boards/{slug}/termine` stammt aus einer instanzweiten Folge; eine Lücke zeigt nur, dass irgendwo ein Termin angelegt wurde; nur die Zahl, nie Name, Datum, Farbe, Linie, Stärke oder Board; (7) Kommentar-Id und Spalten-Id: die laufende Nummer eines Kommentars oder einer Spalte in den Antworten der lesenden Wege stammt aus einer instanzweiten Folge; eine Lücke zeigt nur, dass irgendwo ein Kommentar oder eine Spalte angelegt wurde; nur die Zahl, nie Text, Autor, Zeitpunkt, Name, Reihenfolge oder Board; Zeile (5) bleibt davon unberührt; (8) Cursor `Eingang`: die Anlagefolge `Eingang` steht als Zahl nur in den Feldern `weiter` und `nach` von `GET /api/aufgaben`; eine Lücke zeigt nur, dass irgendwo eine Aufgabe angelegt wurde; nur die Zahl, nie Titel, Text, Board oder Person, und in keinem anderen Feld (nicht im Element, nicht in `boards`, nicht im Direktweg); (9) Cursor des Verlaufs: die Ereignisnummer steht als Zahl nur in den Feldern `weiter` und `nach` von `GET /api/aufgaben/{guid}/verlauf`, in keinem anderen Feld; (10) anonyme Bewegung: im Verlauf einer Aufgabe steht je Bewegung oder Zugang auf einem Board, das der Betrachter nicht sehen darf, ein Eintrag „Auf einem anderen Board bewegt.“ mit Art, Zeitpunkt, Nachtrag und Person, nie Board, Slug, Titel, Id oder Spalte, Bewegen und Zugang gleich; er zählt in `anzahl` und im Cursor; je Zeile nur die Zahl, nie Titel, Text, Slug, Name oder Benutzer — **ausgenommen Zeile 10**, die Art, Zeitpunkt und Person nennt, nie den Ort. Eine Erweiterung braucht eine eigene Entscheidung des product-owners.

## Nicht-funktionale Anforderungen

- Sicherheit: kein Existenzorakel — Antworten für „nicht sichtbar“ und „nicht vorhanden“ sind je Weg nicht zu unterscheiden; nachgewiesen über alle lesenden Wege der Beschreibung, nicht über Beispiele.
- Wartbarkeit: ein neuer lesender Weg scheitert am Start, bis er seine Wirkung nennt; ein neuer Weg mit `offen`, `eigen` oder `anonym` ist ein sichtbarer Diff der festen Liste; ein neues Textfeld ohne Marker in der Welt macht den Test rot.
- Performance: keine Anforderung — keine neue Abfrage im Lesepfad; Metadatum und Startprüfung laufen einmal beim Start. Die Grenze „spätestens 1 s“ beim Stromende ist ein Zustellbudget des Bestands (ADR-0046), gewartet wird ereignisgenau.

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige nennt der entwickler im Bericht. Die Abtastung läuft über den API-Treiber gegen das echte Programm (Allquantor, kein Hot Path), Metadatum und Startprüfung als Unit- bzw. Integrationstest, die Oberfläche im Browser, weil DOM-Inhalt, Browser-Speicher und Live-Aktualisierung Browser-Eigenes sind. Die Angriffsmatrix I0090 des security-reviewers (`Dokumentation/Sicherheit/Angriffsmatrix-I0090.md`) ergänzt diese Kriterien: ihre Muss-Zeilen gelten mit ihrer Abnahme-Probe zusätzlich (Zeilen S1–S12 aus `.factory/laeufe/90-architekt-1.md` sind hier schon enthalten). Mengenfelder nennen die Kriterien so, wie sie im Antwortdokument stehen; der Test zieht sie aus dem Antwortdokument der Beschreibung, nicht aus diesem Text.

### Nichts von „Personal“ über die API (F0103)

Fertig-Kriterium (wörtlich): Gegeben `jb` hat kein Recht auf „Personal“, in dem in jedem Textfeld ein Marker steht, und sieht „Entwicklung“, wenn er jeden lesenden Weg der API-Beschreibung mit Sitzung und mit seinem Key aufruft und den Ereignisstrom von „Entwicklung“ offen hält, während auf „Personal“ gearbeitet wird, dann steht in keiner Antwort und keiner Stromzeile der Marker, Zähler und Seitenangaben sind dieselben wie in einer Welt ohne „Personal“ (bis auf die feste Ausnahmeliste), jede Adresse von „Personal“ bekommt dieselbe Antwort wie eine Adresse, die es nicht gibt, dieselben Aufrufe der Administratorin `mi` zeigen den Marker, und ein lesender Weg ohne Wirkungsangabe lässt das Programm nicht starten.

- [x] **Erster Test** (API-Treiber): Gegeben die Welt mit „Personal“, wenn `jb` die Boards nach `zqx7personal` sucht, dann ist `boards` leer und `weiter` false, und als `mi` enthält `boards` genau einen Eintrag „Personal“; wenn `jb` `zqx7personal` direkt liest, dann ist die Antwort gleich der für `gibt-es-nicht` bis auf Datum und Anfrage-Kennung. Heute rot, weil die Beschreibung für lesende Wege noch keine Wirkung nennt und der Test seine Menge daraus zieht.
- [x] Gegeben jeder lesende Weg mit Wirkung `board` oder `aufgabe` (heute 12: 10 `board`, 2 `aufgabe`; darunter `termine`, `berichtsbasis`, `fever`), wenn `jb` ihn mit der Adresse von „Personal“ (Slug `zqx7personal`, Guid von `zqx7personal#1`, Kreisadresse `zqx7personal%231`) und mit einer nicht vorhandenen Adresse derselben Form (`gibt-es-nicht`, frische Guid, `entwicklung%23999`, `gibt-es-nicht%231`) aufruft — mit Sitzung, mit Key, mit gültigen und ungültigen Zusatzangaben (Spalte 999999, Seite hinter dem Ende, Suchtext = Marker) —, dann sind Status, Fehlercode, Rumpf und Köpfe je Weg gleich bis auf Datum und Anfrage-Kennung, und keine Antwort ist 403 „Recht fehlt“; dieselben Adressen von „Personal“ liefern als `mi` 200 (Positivkontrolle, sonst misst das Paar nichts); ein Key an einem Weg nur mit Sitzung bekommt für beide Adressen 403 `anmeldung.sitzung-erforderlich`. (API-Treiber)
- [x] Gegeben die Aufgabe `entwicklung#3` auf beiden Boards, wenn `jb` sie und ihre Kommentare liest, dann 200, ihr einziges Board in `boards` ist „Entwicklung“, ihre eigenen Felder (Titel, Beschreibung, Kommentare, Herkunft, Labels, Teilaufgaben) sind sichtbar, Rückverweis und Herkunft nennen „Personal“ nicht, kein Marker. (API-Treiber)
- [x] Gegeben `entwicklung#3` trägt die Klasse `vertraulich`, die nur „Personal“ führt, wenn `jb` die Aufgabe und das Board „Entwicklung“ liest, dann nennt die Klasse der Aufgabe nur den Schlüssel `vertraulich` ohne Bezeichnung und ohne Farbe, `vertraulich` fehlt unter den wählbaren Klassen, und beide Antworten sind byte-gleich denen der Welt ohne „Personal“, in der `vertraulich` ein Schlüssel ohne Eintrag ist (bis auf Datum und Anfrage-Kennung); ändert `jb` danach nur den Titel, antwortet die API 200 und die Klasse ist weiter `vertraulich`; setzt er „keine“, ist sie entfernt. Als `mi` nennt dieselbe Aufgabe die Bezeichnung mit Marker (Positivkontrolle). (API-Treiber)
- [x] Gegeben jeder lesende Weg mit Wirkung `sichtbare` (heute 3), wenn `jb` ihn ohne Suchtext, mit dem Marker, einem Teilwort des Markers und in anderer Groß-/Kleinschreibung, mit jeder angebotenen Seitengröße und Sortierung, aktiv und archiviert und hinter der letzten Seite liest, dann steht kein Marker im Rumpf, und die Mengenfelder des Antwortdokuments sind dieselben wie in der Welt ohne „Personal“, Position der Einträge eingeschlossen: `GET /api/boards` — Länge von `boards`, `weiter`, `archivierte` (falls geliefert); `GET /api/board-uebersicht` — Länge von `boards`, `boards[].karten`, `weiter`, `archivierte`; `GET /api/archivierte-boards` — Länge von `boards`, `weiter`. Ein Feldname, den das Antwortdokument nicht kennt, lässt den Test scheitern, statt leer grün zu sein. Rechenbeispiel: Welt mit 2 Boards, `jb` sieht 1 → `boards` hat Länge 1 und `weiter` ist false in beiden Welten, auch mit `proSeite=1`. (API-Treiber)
- [x] Gegeben `jb` öffnet den Strom von „Personal“, dann bekommt er dieselbe Antwort wie für `board=gibt-es-nicht` und keinen Strom; gegeben er hält den Strom von „Entwicklung“ offen, wenn `mi` auf „Personal“ je eine Handlung jeder Ereignisart des Boards ausführt (Aufgabe anlegen, kommentieren, Recht ändern, Termin setzen, Klasse des Boards anlegen, „Erledigt heißt“ setzen, Fever-Einstellung ändern), dann erreicht ihn keine Zeile, und dieselbe Anlage auf „Entwicklung“ erreicht ihn genau einmal; eine Handlung über „Personal“ an `entwicklung#3` erreicht ihn (ADR-0048 8-A) ohne Marker, ihre Spaltennummer von „Personal“ ist Zeile 5 der festen Liste. (API-Treiber)
- [x] Gegeben `jb` darf „Personal“ bearbeiten und hält dessen Strom offen, wenn `mi` ihm das Recht entzieht, dann endet der Strom mit `zugriff.beendet` spätestens 1 s nach der Antwort auf den Entzug, und sein nächster Aufruf von „Personal“ bekommt die Antwort für ein Board, das es nicht gibt — ohne Neuanmeldung. (API-Treiber)
- [x] Gegeben **alle** lesenden Wege der Beschreibung, unabhängig von ihrer Wirkung, wenn `jb` jeden mit gültigen Zielen aus „Entwicklung“ aufruft, dann steht kein Marker in Rumpf und Köpfen, und die Rümpfe sind in beiden Welten gleich bis auf Zeitstempel, Guids, Anfrage-Kennung und die zehn Zeilen der festen Ausnahmeliste (Ereignisnummer, Nummer in einem boardübergreifenden Kreis, instanzweite Verzeichnisse, `nurHier` der Löschfolgen — sichtbar für einen Administrator von „Entwicklung“ ohne Recht auf „Personal“ —, Spaltennummer eines fremden Boards im Strom, Termin-Id — nur das Feld `id` der Einträge von `GET /api/boards/{slug}/termine`, an keinem anderen Weg —, Kommentar-Id und Spalten-Id — nur die laufende Nummer eines Kommentars oder einer Spalte in den Antworten der lesenden Wege, kein anderes Feld von Kommentar oder Spalte —, Cursor `Eingang` — nur `weiter` und `nach` von `GET /api/aufgaben`, kein anderes Feld und kein anderer Weg —, Cursor des Verlaufs — nur `weiter` und `nach` von `GET /api/aufgaben/{guid}/verlauf` —, anonyme Bewegung — nur Zahl und Stellen der Einträge `aufgabe.bewegt-anonym` dieses Wegs, ohne Board- oder Spaltenbezug); sonst ist kein Feld ausgenommen; legt der Welt-Bauer einen Termin auf „Personal“ vor dem ersten Termin von „Entwicklung“ an, weicht nur dieses Feld ab (Positivkontrolle der Ausnahme: dieselbe Abweichung an einem anderen Feld oder Weg lässt den Test scheitern); ein Probeweg mit Wirkung `offen`, der den Titel von „Personal“ ausgibt, lässt den Test mit Weg und Fundstelle scheitern. (API-Treiber)
- [x] Gegeben die Wege mit Wirkung `instanz` (u. a. Nummernkreise, Kürzelfolgen, Benutzerverlauf), wenn `jb` sie mit Sitzung oder Key aufruft, dann bekommt er jedes Mal 403. (API-Treiber)
- [x] Gegeben die Beschreibung nennt weniger als 12 Board- und Aufgabenwege, weniger als 3 Mengenwege oder weniger lesende Wege mit Wirkung als lesende Wege, dann scheitert der Test, statt leer grün zu sein. (API-Treiber)
- [x] Gegeben die Welt, dann trägt jedes Textfeld der Feldliste des Welt-Bauers, das „Personal“ gehört, den Marker, und die Felder von `entwicklung#3` und der instanzweiten Verzeichnisse tragen keinen (Feldliste mit Besitzer, Welt-Regel E1); ein Feld von „Personal“ ohne Marker lässt den Test mit seinem Namen scheitern. (Integration)
- [x] Gegeben eine Sichtbarkeitsentscheidung ist abgeschaltet (je Fundstelle in A00144 einzeln, darunter der Filter der Boardsuche) oder „nicht sichtbar“ antwortet 403 statt 404, dann scheitert mindestens ein Test mit dem betroffenen Weg; mit allen Entscheidungen ist er grün. (Mutationsprobe, Ergebnisliste im Bericht)
- [x] Gegeben ein lesender Weg ohne Wirkung, wenn das Programm startet, dann verweigert es den Start und nennt den Weg; mit Wirkung startet es. (Integration)
- [x] Gegeben die Beschreibung, dann trägt jeder lesende Weg eine Wirkung nach dem Inventar A00144 (heute 38 = 10 `board` + 2 `aufgabe` + 3 `sichtbare` + 6 `instanz` + 9 `offen` + 2 `eigen` + 6 `anonym`), `GET /api/boards/{slug}/rechte` und `/loeschfolgen` mit Mindeststufe `administrator`, die übrigen Board- und Aufgabenwege mit `eingeladen`; die Beschreibungsseite zeigt die Wirkung auch für lesende Wege. (API-Treiber)
- [x] Gegeben die lesenden Wege mit `offen`, `eigen`, `anonym`, dann sind es genau die der festen Liste in A00144, je mit Grund; ein zusätzlicher Weg mit `offen` lässt den Test mit seinem Namen scheitern; kein Weg mit Board-Adresse, Aufgaben-Guid oder Board-Abfrage trägt `offen`, `eigen`, `anonym` oder `instanz`. (Integration)

### Nichts von „Personal“ in der Oberfläche (F0104)

Fertig-Kriterium (wörtlich): Gegeben `jb` hat kein Recht auf „Personal“, in dem in jedem Textfeld ein Marker steht, wenn er Umschalter, Suche, Boardübersicht, Archiv, das Aufgabenfenster einer Aufgabe auf „Entwicklung“ und „Personal“ sowie die direkten Adressen eines Boards und einer Aufgabe von „Personal“ öffnet, dann steht der Marker in keinem sichtbaren Text, Titel, Hilfstext, Wert, Datenattribut und keinem Schlüssel des Browser-Speichers, die direkten Adressen zeigen dieselbe Seite wie eine Adresse, die es nicht gibt, und wird `jb` ein Recht auf „Personal“ bei geöffneter Sicht entzogen, verschwindet „Personal“ ohne Neuladen; dieselben Sichten als Administratorin `mi` zeigen den Marker.

- [x] Gegeben `jb`, wenn er die acht Sichten öffnet (Umschalter mit Suche nach dem Marker, Boardübersicht, Archiv — Reiter „Archiviert“ der Boardübersicht, Adresse `#/archiv` (R00128) —, Board „Entwicklung“, Aufgabenfenster `entwicklung#3` mit allen Abschnitten, Adresse des Boards „Personal“, Adresse einer Aufgabe von „Personal“), dann findet die Suche nach dem Marker in Text, Seitentitel, Hilfstexten, Werten, Datenattributen und Schlüsseln des Browser-Speichers 0 Funde. (Browser)
- [x] Gegeben die Adresse von „Personal“ und die eines Boards `gibt-es-nicht`, wenn `jb` beide öffnet, dann zeigen beide denselben Hinweis mit derselben Überschrift. (Browser)
- [x] Gegeben `mi`, wenn sie dieselben Sichten ohne die beiden Adressen öffnet, dann findet die Suche in jeder Sicht mindestens einen Marker. (Browser, Positivkontrolle)
- [x] Gegeben eine Probesicht mit dem Marker nur in einem versteckten Datenattribut, dann meldet die Suche 1 Fund mit Element und Attribut; ohne Marker 0. (Browser, Probe der Suche)
- [x] Gegeben `jb` darf „Personal“ bearbeiten, hat das Board offen und den Umschalter einmal geöffnet, wenn `mi` ihm das Recht entzieht, dann meldet die Sicht ohne Neuladen „Zugriff verloren“, „Personal“ fehlt im Umschalter, und die Suche findet im sichtbaren Teil 0 Marker. (Browser)
- [x] Gegeben die Suche, dann nennt ihr Ergebnis die Zahl der abgesuchten Sichten (8) und je Sicht die Zahl der gelesenen Elemente größer 0. (Browser)

## Betroffene Verzeichnisstruktur

- Metadatum und Startprüfung: `Source/KanbanE.Web/Api/` (`Wegmetadaten.cs`, `Wegliste.cs`, `Wegwirkung` aus R00133); Eintrag je lesendem Weg an den Endpunkten in `Source/KanbanE.Web/`.
- Beschreibung: das Dokument von `GET /api/endpunkte` und die Beschreibungsseite (A00062), die Beschreibungsprüfung (A00063).
- Sichtbarkeit selbst unverändert in `Source/KanbanE.BL/Boards/Rechte/` und den Interactors; geändert wird dort nur, was ein Test als Loch zeigt.
- Tests: `Source/KanbanE.AcceptanceTests/Testsprache/` (Thema „Nur Sichtbares“: Marker-Welt, API- und Browser-Treiber), Testfälle unter `Testfaelle/Boards/Rechte/`; Startprüfung über `Treiber/Startverweigerung.cs`; feste Liste neben der aus R00133.

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (F0103: B1366–B1374, F0104: B1375–B1377); welche Bubbles es am Ende werden, entscheidet der entwickler. Beide Features sind parallel baubar; F0103 setzt auf den Mechanismus aus R00133 auf.

1. **Marker-Welt zuerst** (B1366) — ein Welt-Bauer, zwei Welten (mit und ohne „Personal“), Feldliste mit Marker-Prüfung
2. **Erster Test rot** — Suche nach dem Marker und direkte Adresse (Kriterium „Erster Test“)
3. **Wirkung für Lesewege** (B1367, B1368) — `Wegwirkung` um `Sichtbare` und Lesestufe erweitern, Ausnahme für `GET` in der Startprüfung streichen, 38 Zuordnungen nach A00144 (Stand `main` 18b8cbf4)
4. **Feste Liste und Pfadregel** (B1369) — samt Ausnahmeliste des Differenzvergleichs an einer Stelle
5. **Abtastung** — 5.1 Adresse wie nicht vorhanden (B1370), 5.2 Mengen und Zähler (B1371), 5.3 Strom und Entzug (B1372), 5.4 Markerscan und Differenz über alle `GET` (B1373)
6. **Mutationsprobe** (B1374) — je Sichtbarkeitsentscheidung einzeln, zurück per `git checkout` + `touch`, erzwungener Neubau
7. **Oberfläche** — 7.1 Markerscan einer Seite (B1375), 7.2 alle Sichten (B1376), 7.3 Entzug bei offener Sicht (B1377)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** die Endpunkt-Registrierung in `KanbanE.Web` (ein `.Wirkung(…)` je `GET`), die Startprüfung aus R00133, das Dokument der API-Beschreibung. Keine Migration, keine Konfiguration, kein neuer Weg, kein neues Element der Oberfläche.

- `Wegwirkung` (bestehend aus R00133, erweitert) — zusätzlich `static Wegwirkung Sichtbare`; `Board`/`Aufgabe` mit Mindeststufe `Eingeladen` für lesende Wege.
- `Wegmetadaten.PruefeWirkungen` (bestehend aus R00133, geändert) — prüft auch `GET`; Fangweg und Dateiausgabe ausgenommen.
- Marker-Welt (Testsprache) — `Gegeben Personal ist für jb verborgen`, liefert Welt 1 und Welt 2, Feldliste und Marker.
- Sichtbarkeitsprüfung (Testsprache, API) — Wegliste der Beschreibung → Antworten je Weg und Ausweis → Marker-Funde, Differenzen, Antwortpaare.
- Markerscan (Browser-Treiber) — Seite + Marker → Fundliste (Element, Attribut oder Speicherschlüssel).

### Änderungen an bestehenden Klassen

- alle Endpunkt-Klassen mit lesenden Wegen in `KanbanE.Web` — je Weg ein `.Wirkung(…)`.
- Dokument der API-Beschreibung und Beschreibungsseite — Wirkung auch für lesende Wege.
- Interactors und Repositories der Sichtbarkeit (A00144) — nur, wenn ein Test ein Loch zeigt.

## Tests

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- `Wegwirkung` — Formen und Stufen ohne Seiteneffekte.
- Startprüfung über eine Liste von Endpunkten — reine Auswahl der Wege ohne Wirkung.
- Vergleich zweier Antworten bis auf die Ausnahmeliste — reine Funktion über zwei Rümpfe.

**Integration:** Programmstart mit Probeweg; feste Liste und Pfadregel über die Wegliste; Marker an jedem Feld der Welt.
**E2E:** API-Treiber für Adressen, Mengen, Strom, Markerscan und Differenz (US-1 bis US-3); Browser für die Sichten und den Entzug bei offener Sicht (US-3, US-4).

## Abhängigkeiten
- Abhängig von: R00133 (I0089 Eingeladen heißt nur sehen, rot, Zweig `karte/89`) — `Wegwirkung`, Startprüfung und Feld `wirkung` in der Beschreibung entstehen dort; R00040 (I0087 Rechte vergeben und entziehen, gruen) — Rechte und Entzug. Reihenfolge der Merges: #287 (R00134 Endpunkte als Kurzform) → #89 (R00133) → #90; die Kurzform trägt `wirkung` und `mindeststufe` je Weg, die Grenzen aus R00134 gelten unverändert (bestehende Wachstumswache, kein eigenes Kriterium): Kurzform höchstens 24 576 Byte (Schwelle 22 118 Byte) und höchstens halb so groß wie die Vollform, Vollform höchstens 49 152 Byte, jede Einzelheiten-Antwort (`?weg=`) höchstens 16 384 Byte; der Bericht des entwicklers nennt die Messung von Kurz- und Vollform nach dem Eintrag der Wirkung an allen 38 Lesewegen.
- Blockiert: keine (kein Slice nennt I0090 in `Braucht`); I0092 Verdeckte Verweise kann die Marker-Welt wiederverwenden.

## Offene Fragen
- keine offenen; die Fragen der ADR-0089 und der Angriffsmatrix (E3, E4) sind vom product-owner entschieden (PO #90, `AI-Team/po-entscheidungen.md`, die Zeilen „#90 I0090“).
- entschieden (PO #90 „Frage Termin-Id“): die Termin-Id ist die 6. Zeile der festen Ausnahmeliste; keine Id je Board, keine Migration.

## Manuelle Vorbereitungstätigkeiten
- Angriffsmatrix I0090 durch den security-reviewer vor dem Bau (ADR-0089, Zeilen S1–S12) — erledigt, abgelegt unter `Dokumentation/Sicherheit/Angriffsmatrix-I0090.md`; Probenadressen, Mengenfelder, Welt-Regel E1 und die feste Liste (E3, E4) sind über `/anforderung review` nachgezogen.

## Manuelle Nachbereitungstätigkeiten
- Klassen je Board (#77), Termine (#79), Berichtsbasis (#80) und Fever (#81) sind auf `main` und hier eingerechnet. Noch offen: Anwendungen im Boardlesen (#78, Feld `anwendungen` in `GET /api/boards/{slug}`, kein neuer Weg) und Transkripte je Board (#82): wer nach I0090 merged, trägt Wirkung und Marker der eigenen Textfelder nach, sonst verweigert der Start bzw. wird der Test rot.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist, dass alle fünfzehn Wege mit Boardinhalt (Stand `main` 18b8cbf4: 12 Board- und Aufgabenwege, 3 Mengenwege) die Sichtbarkeit heute richtig entscheiden, das aber nirgends bewiesen ist (X00002 nennt den „Test je Route“, gebaut ist er nicht), während sechs Zweige neue Lesewege bringen und das Kriterium ein Existenzorakel (403) verlangt hätte. Wenn jeder lesende Weg seine Wirkung als Pflichtangabe trägt, kennt die API-Beschreibung die vollständige Menge der Lesewege, und ein vergessener Weg scheitert am Start. Weil der Test seine Menge aus dieser Beschreibung zieht und **jede** Ausgabe — Rumpf, Köpfe, Zähler, Stromzeilen, Seite im Browser — nach dem Marker absucht und mit einer Welt ohne das Board vergleicht, wird auch ein falsch deklarierter Weg oder ein verräterischer Zähler rot, ohne dass jemand eine Liste pflegt. Die Mutationsprobe zeigt, dass jede einzelne Sichtbarkeitsentscheidung wirklich geprüft wird. Der Hebel liegt an der Ausgabe und nicht an einem zentralen Filter, weil Mengen, Zähler, Aufgabenregel und Rückverweis in den Abfragen stecken, die kein Filter vor dem Endpunkt sieht (ADR-0089, Variante A).

## Missing-Docs
- Wie der Test für Wege mit Pfadparametern (Kürzel, Guid, Spalte) gültige Ziele aus der Welt ableitet, ist in A00062 nicht beschrieben.

## Notizen

**Verworfene Alternativen** (ADR-0089):
- A — zentraler Filter in der Web-Pipeline: sieht Mengen, Zähler, Aufgabenregel und Rückverweis nicht; Datenzugriff im Adapter.
- C — SQL-Abtasttest je Lesung: Lesen nach geprüfter Id ist der Normalfall, die Ausnahmeliste wäre länger als die Regel.
- D — Zeilenschutz in der Datenbank: zweite Wahrheit der Regel, Kontext je Verbindung.

**Schnitt**: zwei Features nach Schnittstellen (API mit Strom, Oberfläche) wie bei I0089. Die Wirkung der Lesewege ist kein eigener Slice, weil der Test seine Menge aus ihr zieht und beide nur nacheinander gingen; „Entzug“ ist kein eigener Slice, sondern je ein Fall der beiden Schnittstellen.

**Drei Amigos (still, Empfehlung übernommen)**: Leerfall „Beschreibung nennt keine Lesewege“ → aufgenommen (Untergrenzen 9, 3, Gleichheit der Zahlen); Fehlfall „ungültige Zusatzangabe an der Adresse von Personal“ → aufgenommen (nie 400 statt Antwort für nicht vorhanden, verglichen mit derselben Anfrage an eine nicht vorhandene Adresse); Grenzfall „Teilwort und Groß-/Kleinschreibung im Suchtext“ → aufgenommen; „Zeitorakel (Antwortzeit verrät Existenz)“ → verworfen als Kriterium, Härtung (Angriffsmatrix S5, nur bei geringer Last messbar); „Name einer Person nur auf Personal im Personenverzeichnis“ → verworfen, feste Ausnahmeliste (PO #90 Frage 2).

**Nachtrag 2026-12-14** (Karte #90, Lauf 90-planer-5; PO `AI-Team/po-entscheidungen.md` Zeile 529, Bericht 90-product-owner-4): feste Ausnahmeliste von sechs auf sieben Zeilen — Zeile (7) Kommentar-Id und Spalten-Id wörtlich nach PO in „Nicht Umfang“, im Satz der festen Liste (Funktionale Anforderungen) und im Fertig-Kriterium der lesenden Wege nachgezogen; keine Programmänderung, User Story keine betroffen; den Sichtbarkeitstest (B1369) zieht der entwickler nach.

**Nachtrag 2026-12-14** (Karte #35, Lauf 35-planer-2; PO `AI-Team/po-entscheidungen.md` Zeile 546, Bericht 35-product-owner-2; A00144 Zeile 8; Angriffsmatrix-I0035 F5): feste Ausnahmeliste von sieben auf acht Zeilen — Zeile (8) Cursor `Eingang` wörtlich nach PO in „Nicht Umfang“, im Satz der festen Liste (Funktionale Anforderungen) und im Kriterium der lesenden Wege nachgezogen; Abhaken unverändert, keine Programmänderung an R00136, User Story keine betroffen; die Ausnahme im Differenzvergleich (B1369) baut der entwickler mit `GET /api/aufgaben` auf Karte #35 (R00143).

**Umfang** (`/planung zaehlen I0090`, gezählt aus der WBS): 12 Bubbles — 4 Standard (2 h), 8 unklar (2–4 h); Rest 8 h klar + 16–32 h unklar (Richtwerte, ungemessen).

**Nachtrag 2026-12-16** (Karte #113, Lauf 113-planer-1, über `/anforderung review`; PO `AI-Team/po-entscheidungen.md` Zeilen 579–580, ADR-0121 Festlegungen 8 und 14, A00144 Zeilen 9 und 10): feste Ausnahmeliste von acht auf zehn Zeilen — Zeile (9) Cursor des Verlaufs und Zeile (10) anonyme Bewegung (die einzige Zeile mit Inhalt) in „Nicht Umfang“, im Satz der festen Liste (Funktionale Anforderungen) und im Kriterium der lesenden Wege nachgezogen; Abhaken unverändert, keine Programmänderung an R00136, User Story keine betroffen; die Ausnahmen im Differenzvergleich (B1369) baut der entwickler mit dem Weg des Verlaufs (B1812, R00169 K6).
