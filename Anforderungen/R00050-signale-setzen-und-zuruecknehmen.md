---
id: R00050
status: Neu
datum: 2026-12-02
---

# R00050: Signale setzen und zurücknehmen — im Fenster, auf der Karte und über die API

## Beschreibung

Eine Aufgabe trägt null bis viele der Signale, die der Superadmin in der Instanz eingerichtet hat, etwa „Ich habe Fragen“ (Auftrag „Signale“). Wer auf mindestens einem Board der Aufgabe `bearbeiten` hat (und der Superadmin), setzt ein eingerichtetes Signal im Aufgabenfenster und nimmt es dort wieder zurück; die Karte auf dem Board zeigt danach das Signalzeichen mit dem Namen des Signals. Agenten tun dasselbe über je einen Weg zum Setzen und Zurücknehmen eines einzelnen Signals, mit Stand, Historie und einer Meldung je Board der Aufgabe.

Gesetzt werden kann nur ein eingerichtetes Signal; das eingebaute `due` („Fällig“) folgt der Fälligkeit und lässt sich weder setzen noch zurücknehmen. Entfernt der Superadmin ein Signal, bleibt es an den Aufgaben, die es tragen, als Text ohne Farbe stehen und lässt sich dort zurücknehmen (PO-Entscheidung #22). Gespeichert wird der Verweis auf das Signal per Primärschlüssel, nicht per Schlüssel (Betreiber-Regel 2026-12-02, ADR-0049); damit entfällt die befristete Ausnahme `Signal.Schluessel` der Schemaregel. Diese Anforderung deckt Karte #110 (I0110) ab.

Nicht Teil (Zielknoten in der WBS): Pulsieren, Kartenfläche in Signalfarbe, Zahl im Spaltenkopf, `due` auf der Karte, „Signale oben“ und reduzierte Bewegung (I0069), Filter `signal:` (I0067, I0035), „Signal setzen“ im Kontextmenü der Karte (I0057), Kürzel im Fenster (I0162), Mehrfachauswahl (I0064), Duplizieren (I0097), Verlauf zeigen (I0113), Änderungen live in anderen offenen Sichten (I0070), API-Key und `X-KanbanE-Wer` an diesen Wegen (I0031, I0032), Aufgaben ohne Board (I0128).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (Weboberfläche und REST-API gleichberechtigt), Zielbild 4 (unveränderliche Historie), Zielbild 7 (vollständig per Tastatur, barrierefrei), Leitplanke 3 (Gestaltung vor dem Bau freigegeben), 6 (Mensch und Agent gleichberechtigt), 7 (jede Aktion eine Transaktion) und 11 (nie Inhalte von Aufgaben im Protokoll).

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md) und [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md), [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md), [Stufe](../Dokumentation/Domaenenwissen/D00011-stufe.md) und [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md) und [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md) und [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md) und [Protokoll](../Dokumentation/Domaenenwissen/D00023-protokoll.md)

„Signal“ hat noch keinen Glossareintrag (Offene Fragen).

## User Stories

„Eingerichtete Instanz“ wie in R00042 und R00047: Superadmin `sa`, `mi` („Mira Imhof“) mit `bearbeiten` auf „Entwicklung“ und ohne Recht auf „Personal“, `jb` („Jonas Bauer“) auf „Entwicklung“ eingeladen. Eingerichtet sind `fragen` („Ich habe Fragen“, `violet`) und `wartet` („Wartet auf Systemressourcen“, `grey`), über die Anwendung (I0022). `entwicklung#1` „Login reparieren“ und `entwicklung#2` liegen auf „Entwicklung“ ohne Signal; die zweite Platzierung von `entwicklung#1` auf „Personal“ und „Gehalt prüfen“ nur auf „Personal“ stellt die Testumgebung her, bis I0129 den Weg über die Anwendung bietet. „Stand“ ist die Zahl `version` der Aufgabe (R00043).

### US-1

**Signal über die API setzen und zurücknehmen**

Als Agent der Software Factory, der mit der Sitzung von `mi` arbeitet, möchte ich an einer Aufgabe das Signal „Ich habe Fragen“ setzen und es zurücknehmen, sobald die Frage beantwortet ist, damit ein Mensch auf dem Board sieht, wo er gebraucht wird.

**Szenario: Setzen, wiederholen, zurücknehmen**
- **Gegeben** `entwicklung#1` in Stand 1 auf „Entwicklung“ und „Personal“
- **Wenn** `mi` das Signal `fragen` setzt
- **Dann** trägt die Aufgabe `fragen` mit „Ich habe Fragen“ und `violet` in Stand 2, die Historie hat eine Zeile mit `mi`, und „Entwicklung“ und „Personal“ bekommen je eine Meldung
- **Und** derselbe Aufruf noch einmal ändert nichts; das Zurücknehmen von `fragen` führt zu Stand 3 ohne Signal

### US-2

**Nur eingerichtete Signale, entfernte bleiben lesbar**

Als Superadmin `sa` möchte ich, dass nur die Signale gesetzt werden, die ich eingerichtet habe, und dass ein Signal, das ich entferne, an den Aufgaben nicht still verschwindet, damit jedes Board dieselben Signale zeigt und keine Aufgabe ohne Spur verändert wird.

**Szenario: Nicht eingerichtet und eingebaut**
- **Gegeben** `xyz` ist nicht eingerichtet
- **Wenn** `mi` `xyz` oder `due` an `entwicklung#1` setzen will
- **Dann** wird jedes mit einem genauen Grund abgewiesen, und die Aufgabe bleibt in Stand 1 ohne Signal

**Szenario: Entferntes Signal**
- **Gegeben** `entwicklung#1` und `entwicklung#2` tragen `fragen`
- **Wenn** der Superadmin `fragen` in den Einstellungen der Instanz entfernt
- **Dann** tragen beide Aufgaben `fragen` weiter, ohne Bezeichnung und Farbe, und ihr Stand bleibt
- **Und** `mi` kann `fragen` an `entwicklung#1` zurücknehmen, aber an keiner Aufgabe neu setzen

### US-3

**Signal im Fenster setzen und auf der Karte sehen**

Als Mitarbeiterin `mi` möchte ich beim Lesen einer Aufgabe im Fenster „Ich habe Fragen“ wählen, damit die Karte auf dem Board zeigt, dass hier jemand eine Antwort braucht.

**Szenario: Setzen und auf der Karte sehen**
- **Gegeben** das Fenster von `entwicklung#1` ohne Signal über dem Board „Entwicklung“
- **Wenn** `mi` „Ich habe Fragen“ wählt und das Fenster schließt
- **Dann** steht „Ich habe Fragen“ im Abschnitt „Signale“ in der Farbe von `violet`, und die Karte `#1` trägt das Signalzeichen mit dem sichtbaren Namen „Ich habe Fragen“ und dem zugänglichen Namen „Signal: Ich habe Fragen“, ohne dass das Board neu geladen wird

**Szenario: „Fällig“ wird nicht angeboten**
- **Gegeben** das Fenster von `entwicklung#1`
- **Wenn** `mi` ein Signal wählen will
- **Dann** werden genau „Ich habe Fragen“ und „Wartet auf Systemressourcen“ angeboten, nie „Fällig“

**Szenario: Nur lesen**
- **Gegeben** `entwicklung#1` trägt `fragen`, `jb` ist auf „Entwicklung“ eingeladen
- **Wenn** `jb` das Fenster öffnet
- **Dann** sieht `jb` „Ich habe Fragen“, aber kein Bedienelement zum Setzen oder Zurücknehmen

### US-4

**Zurücknehmen und fremde Änderungen**

Als Mitarbeiterin `mi` möchte ich ein Signal mit einem Tastendruck zurücknehmen und sehen, was andere inzwischen gesetzt haben, damit die Signale den Stand der Arbeit zeigen und nicht den von gestern.

**Szenario: Zurücknehmen per Tastatur**
- **Gegeben** das Fenster von `entwicklung#1` mit `fragen` und `wartet`
- **Wenn** `mi` `fragen` per Tastatur zurücknimmt
- **Dann** ist `fragen` im Fenster und auf der Karte fort, und der Fokus steht sichtbar auf dem Zurücknehmen von `wartet`

**Szenario: Signal inzwischen entfernt**
- **Gegeben** das Fenster von `entwicklung#1` bietet `fragen` an, der Superadmin hat `fragen` gerade entfernt
- **Wenn** `mi` `fragen` wählt
- **Dann** sagt die Meldung „Dieses Signal ist nicht mehr eingerichtet.“, dass `fragen` nicht mehr eingerichtet ist, und `fragen` wird danach nicht mehr angeboten

**Szenario: Fremde Änderung**
- **Gegeben** `mi` hat das Fenster von `entwicklung#1` offen und schreibt an der Beschreibung
- **Wenn** der Superadmin in einer zweiten Sitzung `wartet` an derselben Aufgabe setzt
- **Dann** zeigt das Fenster von `mi` auch `wartet`, und ihr Entwurf bleibt Zeichen für Zeichen

## Funktionale Anforderungen

- Zwei Wege je Signal: `PUT /api/aufgaben/{guid}/signale/{schlüssel}` setzt, `DELETE` auf dieselbe Adresse nimmt zurück (Elementwege nach ADR-0048, Entscheidung 3-A); beide sind wiederholbar, ein wiederholter Aufruf ändert nichts und antwortet 200; beide antworten mit der Leseantwort der Aufgabe.
- Codes: `signal.schluessel-ungueltig` (Form des Schlüssels wie I0022), `signal.unbekannt` (beim Setzen: nicht eingerichtet, auch ein entferntes Signal und `any`), `signal.eingebaut` (`due`, beim Setzen und Zurücknehmen), `signal.zu-viele` (mehr als 50 Signale an einer Aufgabe) — je 400; Körper mit Inhalt → 400 `anfrage.ungueltig`. Zurücknehmen eines Signals, das die Aufgabe nicht trägt, antwortet 200 ohne Änderung.
- Das Signal an einer Aufgabe verweist per Primärschlüssel auf eine Identität des Signals, die nie gelöscht wird; Entfernen eines Signals durch den Superadmin löscht nur seine Einrichtung (Bezeichnung, Farbe, Platz in der Reihenfolge) und ändert keine Aufgabe; wird derselbe Schlüssel neu eingerichtet, gilt er wieder für die Aufgaben, die ihn tragen.
- Lesen nennt `signale` als Liste `{schluessel, bezeichnung, farbe}`: eingerichtete in Anlegereihenfolge, entfernte danach mit `bezeichnung` und `farbe` `null`, nach Schlüssel; nie `due`. Die Board-Antwort nennt je Karte die Schlüssel ihrer Signale und einmal die eingerichteten Signale.
- Rechte, 401/403/404 und die Prüfung von `Origin` und `Sec-Fetch-Site` (A00027) wie R00043: `bearbeiten` auf mindestens einem Board der Aufgabe oder Superadmin (8-A, PO #102); unsichtbar und unbekannt bekommen dieselbe 404; API-Key 403 bis I0031.
- Jede Änderung erhöht den Stand einmal und schreibt eine Zeile `aufgabe.signal` in die Historie (Signal und Person per Primärschlüssel); nach dem Speichern genau eine Meldung `aufgabe.geaendert` je Board der Aufgabe; unverändert heißt kein Stand, keine Zeile, keine Meldung.
- Im Fenster: Abschnitt „Signale“ mit den Signalen der Aufgabe, eingerichtete mit Bezeichnung in ihrer Farbe, entfernte als Schlüssel in Festschrift mit dem Zusatz „nicht mehr eingerichtet“, ohne Farbe; bei keinem Signal steht „Noch keine Signale.“ (auch ohne Recht). Setzen über den Einstieg „Signal setzen“ (▾ nur Zierde), ein Menü der eingerichteten Signale, die die Aufgabe noch nicht trägt, in Anlegereihenfolge (nie „Fällig“), gespeichert mit der bestätigten Wahl wie die Klasse (PO #101). Zurücknehmen je Signal über „Zurücknehmen“ mit dem zugänglichen Namen „Zurücknehmen: <Bezeichnung oder Schlüssel>“, ohne Rückfrage. Ist keine Wahl möglich, steht „Alle eingerichteten Signale sind gesetzt.“ bzw. „Keine Signale eingerichtet.“, der Einstieg bleibt fokussierbar mit `aria-disabled` und ist nicht auslösbar. Ohne Recht entfällt der Einstieg, und es stehen nur die Signale als Text. Beim Senden steht als Status „Signal wird gesetzt …“ bzw. „Signal wird zurückgenommen …“, bei Erfolg als Status „Signal „<Bezeichnung oder Schlüssel>“ gesetzt.“ bzw. „Signal „<Bezeichnung oder Schlüssel>“ zurückgenommen.“. Wurde das gewählte Signal inzwischen entfernt, lautet der Alert, dem Einstieg zugeordnet, „Dieses Signal ist nicht mehr eingerichtet.“, und das Angebot wird danach aktualisiert. Ändert jemand anderes die Aufgabe, während ein Entwurf offen ist, steht „Die Aufgabe wurde inzwischen geändert. Dein Entwurf bleibt erhalten.“; ohne offenen Entwurf steht keine Meldung, nur die Liste wird nachgeführt. (Wortlaute bindend, PO #110)
- Auf der Karte: eine ruhende Fackel in der Farbe des ersten Signals (entfernte ohne Farbe) mit den ausgeschriebenen Namen daneben; die sichtbaren Namen füllen höchstens zwei Zeilen und enden bei Überlänge mit „…“, der zugängliche Name nennt alle: „Signal: <Bezeichnung>“ bzw. „Signale: <Bezeichnung>, <Bezeichnung>“ (entfernte mit ihrem Schlüssel); ohne Signal keine Zeile und kein Zeichen; die eigene Sicht zeigt eine Änderung aus dem Fenster ohne Neuladen.
- Fokus: nach dem Setzen auf dem Einstieg zum Setzen; nach dem Zurücknehmen auf dem Zurücknehmen des nächsten Signals, beim letzten auf dem Einstieg zum Setzen.
- Nach 5xx, Netzabbruch oder Frist liest das Fenster die Aufgabe nach; stimmt der gelesene Stand mit der Wahl überein, gilt sie als gespeichert (PO #101); weicht der gelesene Stand ab, lautet die Meldung „Die Signaländerung konnte nicht bestätigt werden.“, und scheitert auch das Nachlesen, folgt der zweite Satz „Sie kann trotzdem gespeichert worden sein.“. Eine Meldung zur eigenen Aufgabe überschreibt nie einen offenen Entwurf eines anderen Abschnitts und schließt keine offene Auswahl; das Fenster übernimmt den Stand aus jeder eigenen Antwort.

## Nicht-funktionale Anforderungen

- Sicherheit: ein neuer schreibender Weg mit Fremdtext im Pfad und die Bezeichnung eines Signals als Fremdtext in Fenster und Karte; vor dem Bau entsteht `Dokumentation/Sicherheit/Angriffsmatrix-I0110.md` (security-reviewer) mit G3–G6, G8, G10, G11 aus ADR-0048 auf diese Wege übertragen, dazu Kodierung des Elements und Körper an einem Weg ohne Körper.
- Datenmodell: jeder neue Verweis zeigt auf einen Primärschlüssel (Betreiber-Regel 2026-12-02, ADR-0049); nach dieser Karte hat die Schemaregel keine Ausnahme `Signal.Schluessel` mehr.
- Arbeit begrenzt: höchstens 50 Signale je Aufgabe; Lesen der Aufgabe kostet eine feste Zahl von Abfragen bei 0, 1 und 50 Signalen, die Board-Antwort bei 1 und 50 Karten; Meldungen werden am Meldeort gezählt. Antwortzeiten (p95 unter 300 ms, Leitplanke 12) in der Lastmessung, nicht im Gate.
- Protokoll: je Änderung Aufgabe, Signal per Id, Richtung und Stand, nie die Bezeichnung (Leitplanke 11).
- Darstellung: per Tastatur vollständig bedienbar, Fokus bleibt im Fenster, hell, dunkel, 360 und 320 px ohne waagerechtes Scrollen; die Bezeichnung steht immer als Text neben der Farbe (Farbe nie allein); Text im Abschnitt 4,5:1, Signalzeichen 3:1 gegen die Kartenfläche, abgetastet über alle 16 Palettenfarben in beiden Themen; Meldungen je Feld zugeordnet und als Ansage; Prüfliste Oberfläche aus `AI-Team/entwickler.md` (Senden, Fokus, Fehlermeldungen, veraltete Antworten); Wortlaute und Gestalt aus dem freigegebenen Abschnitt „Signale“ in D0011 und der Nachzeichnung der Karte in D0007; Material 3 nur als Lesart.

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene; die endgültige nennt der entwickler im Bericht. Browser nur für den Hot Path (K4) und Browser-Eigenes (Tastatur, Fokus, Ansage, Sendesperre, Fremdtext, Kontrast). Alle Kriterien sind heute rot: auf `karte/110` (von `main` 5d4df45) gibt es keine Signalwege an der Aufgabe, keine Tabelle `AufgabeSignal`, kein Feld `signale` in Lese- und Board-Antwort, kein Signalzeichen auf der Karte und keinen Abschnitt „Signale“ (geprüft: `Source/KanbanE.Web/Aufgaben/` und `Source/KanbanE.BL/Aufgaben/Lesen/` nennen kein Signal; `SchemaregelTests` erwartet die Ausnahme `pk-fachlich:Signal.Schluessel`; D0011 zeigt nur die Platzhalterfläche „Felder · Herkunft · Signale“).

### Über die API (F0013)

- [x] **K1** Gegeben `entwicklung#1` in Stand 1 auf „Entwicklung“ und „Personal“, wenn `mi` nacheinander `fragen` setzt, `fragen` noch einmal setzt, `wartet` setzt, `fragen` zurücknimmt und `fragen` noch einmal zurücknimmt, dann antwortet jeder Aufruf 200 mit der Leseantwort, `signale` ist nacheinander `[fragen]`, `[fragen]`, `[fragen, wartet]`, `[wartet]`, `[wartet]` (je mit Bezeichnung und Farbe), die Historie hat genau drei Zeilen `aufgabe.signal` (zweimal gesetzt, einmal zurückgenommen, je mit `signalId`, ohne Schlüssel, mit Benutzer und Person von `mi` per Primärschlüssel), und an „Entwicklung“ und „Personal“ gehen je drei Meldungen. Rechenbeispiel Stand: 1 → 2 (gesetzt) → 2 (wiederholt) → 3 (gesetzt) → 4 (zurückgenommen) → 4 (wiederholt); drei Änderungen ergeben drei Zeilen und 3 × 2 = 6 Meldungen. (Integrationstest gegen SQL Server mit aufzeichnendem Verteiler; Akzeptanztest über den API-Treiber) — Beleg: `SignaleUeberDieApiTests.K1_S1_H1_H2_H3_B4_S7_…`, `AufgabensignalAendernTests.K1_S1_H1_…` (grün, karte/110)
- [x] **K2** Gegeben `entwicklung#1` in Stand 1, `jb` (eingeladen auf „Entwicklung“), „Gehalt prüfen“ nur auf „Personal“ und eine Kennung, die es nicht gibt, wenn `mi` an `entwicklung#1` einzeln `xyz` (nie eingerichtet), `due`, `Fragen` und einen Schlüssel aus 25 Zeichen setzen und `due` zurücknehmen will, `jb` `fragen` an `entwicklung#1` setzen will und `mi` `fragen` an „Gehalt prüfen“ und an der unbekannten Kennung setzen will, dann antwortet kanbanE 400 `signal.unbekannt` für `xyz`, 400 `signal.eingebaut` für beide Versuche mit `due`, 400 `signal.schluessel-ungueltig` für `Fragen` und die 25 Zeichen, 403 `recht.fehlt` für `jb` und 404 `aufgabe.nicht-gefunden` mit gleichem Körper, gleichen Köpfen (außer Datum) und gleicher Länge für die beiden letzten; in jedem Fall bleibt Stand 1, ohne Zeile und ohne Meldung; Positivkontrolle: der Superadmin setzt `fragen` an `entwicklung#1` mit 200, und ein Schlüssel aus 24 Zeichen, der eingerichtet ist, wird gesetzt. (Akzeptanztest über den API-Treiber; Unit für die Auflösung) — Beleg: `SignaleUeberDieApiTests.K2_P1_…_E6_…`, `SignaleUeberDieApiTests.K2_B1_B2_B3_B6_…`, `AufgabensignalpruefungTests`, `AufgabensignalAendernTests.K2_…` (grün, karte/110)
- [x] **K3** Gegeben `fragen` an `entwicklung#1` (Stand 2) und an `entwicklung#2`, wenn der Superadmin `fragen` entfernt, dann nennen die Leseantworten beider Aufgaben `fragen` weiter mit `bezeichnung` und `farbe` `null`, `entwicklung#1` bleibt in Stand 2, `mi` bekommt beim Setzen von `fragen` an „Login prüfen“ (`entwicklung#3`, ohne Signal) 400 `signal.unbekannt`, und das Zurücknehmen von `fragen` an `entwicklung#1` gelingt mit 200 (Stand 3); richtet der Superadmin danach `fragen` als „Fragen offen“ mit `blue` neu ein, nennt `entwicklung#2` `fragen` mit „Fragen offen“ und `blue` in unverändertem Stand; nach allen Migrationen meldet die Schemaregel keinen Befund an `Signal` und hat keine Ausnahme `Signal.Schluessel` mehr. (Integrationstest gegen SQL Server für Migration, Pflege und Schemaregel; Akzeptanztest über den API-Treiber) — Beleg: `SignaleUeberDieApiTests.K3_E4_E5_M3_M9_…`, `AufgabensignalAendernTests.K3_E4_M3_M9_…`, `SignalIdentitaetMigrationTests`, `SignalIdentitaetPflegeTests`, `SchemaregelTests` (grün, karte/110)

### Im Fenster und auf der Karte (F0014)

- [x] **K4** Gegeben das Fenster von `entwicklung#1` ohne Signal bei `mi` über dem Board „Entwicklung“, wenn `mi` „Ich habe Fragen“ wählt, dann werden vorher genau „Ich habe Fragen“ und „Wartet auf Systemressourcen“ angeboten (nie „Fällig“), es geht genau eine Änderung an den Server, „Ich habe Fragen“ steht in der Farbe von `violet` (Mischton aus Palettenlinie und Textfarbe, Kontrast ≥ 4,5:1, Bezeichnung als Text) im Abschnitt „Signale“, und nach Neuladen ebenso; nimmt `mi` es per Tastatur zurück, ist es fort und der Fokus steht sichtbar auf dem Einstieg zum Setzen; `jb` sieht im Fenster derselben Aufgabe mit gesetztem `fragen` „Ich habe Fragen“ ohne Bedienelement; ein entferntes `alt` steht als `alt` ohne Farbe mit „nicht mehr eingerichtet“; eine vom Superadmin angelegte Bezeichnung `<img src=x onerror="window.__x=1">` steht als Text, `window.__x` bleibt ungesetzt. (Browser, Hot Path; DOM-Sicherheit) — Beleg: `SignaleImBrowserTests.K4_O1_O5_O6_…`, `K4_US4_…`, `K4_Wenn_keine_Signale_eingerichtet_…` (grün, karte/110)
- [x] **K5** Gegeben das Board „Entwicklung“ mit der Karte `#1`, wenn `mi` im Fenster „Ich habe Fragen“ setzt und das Fenster schließt, dann trägt die Karte `#1` ohne Neuladen des Boards das Signalzeichen in der Farbe von `violet` (Mischton aus Palettenlinie und Textfarbe, Kontrast ≥ 4,5:1, Bezeichnung als Text) mit dem sichtbaren Namen „Ich habe Fragen“ und dem zugänglichen Namen „Signal: Ich habe Fragen“, das nicht pulsiert; mit `fragen` und `wartet` heißt es „Signale: Ich habe Fragen, Wartet auf Systemressourcen“, mit nur dem entfernten `alt` steht das Zeichen ohne Farbe mit „Signal: alt“, ohne Signal steht keines; eine Bezeichnung `<b>x</b>` steht als Text im Namen; bei drei Signalen mit je 50 Zeichen Bezeichnung füllen die sichtbaren Namen höchstens zwei Zeilen und enden mit „…“, der zugängliche Name nennt alle drei vollständig; die Board-Antwort braucht für 1 Karte und für 50 Karten mit je 3 Signalen gleich viele Abfragen. (Browser; Integration mit Zähler an den Lesestellen) — Beleg: `SignaleImBrowserTests.K5_O1_Wenn_mi_…`, `K5_O1_O8_…`, `K5_B0591_…` (hell, dunkel), `KartensignaleTests.W2_…` (grün, karte/110)
- [x] **K6** Gegeben das Fenster von `entwicklung#1` bei `mi` und ein Server, der 2 s braucht, wenn `mi` ein Signal zweimal schnell hintereinander wählt, während des Sendens zurücknehmen will oder das Fenster schließt, dann geht je Handlung genau eine Änderung an den Server, das Zurücknehmen ist während des Sendens gesperrt, und eine späte Antwort nach dem Schließen zeigt nichts; hat der Superadmin `fragen` inzwischen entfernt, steht beim Setzen die Meldung „Dieses Signal ist nicht mehr eingerichtet.“ (zugeordnet und als Ansage) und `fragen` wird danach nicht mehr angeboten; bei 5xx oder Abbruch liest das Fenster nach und zeigt den gelesenen Stand, abweichend von der Wahl mit „Die Signaländerung konnte nicht bestätigt werden.“, bei unlesbarem Nachlesen zusätzlich mit „Sie kann trotzdem gespeichert worden sein.“; setzt der Superadmin in einer zweiten Sitzung `wartet`, zeigt das Fenster von `mi` beide Signale, ein offener Beschreibungsentwurf bleibt Zeichen für Zeichen, und eine folgende Änderung der Beschreibung von `mi` speichert ohne Konflikt. (Browser mit verzögertem Server, zwei Sitzungen) — Beleg: `SignaleImBrowserTests.K6_O5_…`, `K6_O6_…`, `K6_Wenn_das_Setzen_scheitert_…` (4 Fälle), `K6_B0593_…`, `B0593_…`, `B0592_…` (Schließwege × Ausgangsklassen) (grün, karte/110)

## Betroffene Verzeichnisstruktur

Schnitt nach ADR-0048, ADR-0049, A00087, A00098, A00099, A00100:

- Migration: `Source/KanbanE.BL/Migrationen/<nächste freie Nummer>_signal_identitaet.sql` (zum Bauzeitpunkt über alle Zweige prüfen; `0020` liegt auf `karte/101`, `0021` auf `karte/108`, also frühestens `0022`).
- Topic `Signale`: `Source/KanbanE.BL/Signale/` (Identität, Einrichtung, Pflege, Auskunft „welche Id hat dieses Signal“).
- Topic `Aufgaben`: `Source/KanbanE.BL/Aufgaben/` (neuer Themenordner für Signale an der Aufgabe: Schreiben, Interactor), `Source/KanbanE.BL/Aufgaben/Lesen/` (Signale in der Leseantwort); Historienzeilen über `Ereignisse` (A00026); Board-Antwort in `Source/KanbanE.BL/Boards/Ansicht/`.
- Host: `Source/KanbanE.Web/Aufgaben/` (Signalwege).
- Oberfläche: neues Modul `Source/KanbanE.Web/wwwroot/aufgabe-signale.js` (+ `.css`) am Rahmen, `board-sicht.js` (Signalzeichen), Eintrag in `index.html`.
- Tests: `Source/KanbanE.BL.Tests/Aufgaben/`, `Source/KanbanE.BL.IntegrationTests/Aufgaben/`, `…/Signale/` und `…/Migrationen/` (Schemaregel), `Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/` und `Testfaelle/Oberflaeche/` samt Testsprache und Treibern.
- Wireframe: [D0011](../Dokumentation/Wireframes/D0011.dc.html), Abschnitt „Signale“, und [D0007](../Dokumentation/Wireframes/D0007.dc.html), Signalzeichen auf der Karte (`#signale-karte`): freigegeben (product-owner, 2026-12-02).
- Sicherheit: `Dokumentation/Sicherheit/Angriffsmatrix-I0110.md` (vor dem Bau).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (F0013: B0582–B0590, F0014: B0591–B0595); welche Bubbles es beim Bauen werden, entscheidet der entwickler. F0013 ist ohne Artboard baubar.

1. **Signale über die API** (F0013)
   - 1.1 Migration Signal-Identität, Einrichtung und `AufgabeSignal` (B0582); Signalpflege auf die Identität (B0583)
   - 1.2 Auflösen des Elements (B0584); Schreiben mit Stand und Obergrenze (B0585); Historienzeile (B0586)
   - 1.3 Interactor Setzen/Zurücknehmen mit Meldung je Board (B0587)
   - 1.4 Leseantwort um `signale` (B0588); Signalwege (B0589); Testfälle K1–K3 (B0590)
2. **Signale im Fenster und auf der Karte** (F0014)
   - 2.1 Abschnitt lesend (B0591); Setzen und Zurücknehmen (B0592); Stand und fremde Änderung (B0593)
   - 2.2 Signalzeichen auf der Karte (B0594); Testfälle K4–K6 (B0595)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** zwei neue Wege `PUT`/`DELETE /api/aufgaben/{guid}/signale/{schlüssel}` neben `PATCH`; `GET /api/aufgaben/{guid}` (Leseantwort); `GET /api/boards/{slug}` (Board-Antwort); `POST`/`DELETE /api/signale` (Pflege auf der Identität); der Rahmen `aufgabe-fenster.js` (neues Modul meldet sich an); `board-sicht.js` (`baueKarte`).

- `SignalAuskunft.IdFuerAsync(Signalschluessel, Richtung)` (Ressource, Topic Signale) → `SignalId`, unbekannt, nicht getragen oder eingebaut.
- `AufgabenRepository` (Ressource) — Signal hinzufügen bzw. entfernen samt Stand, Obergrenze unter Sperre.
- `AufgabensignalAendern` (Integration) — Ausgänge `Geaendert | Unveraendert | Ungueltig | Unbekannt | Eingebaut | ZuViele | NichtGefunden | OhneBearbeitungsrecht`.
- `Aufgabensignal` (DTO, immutable) — Schlüssel, Bezeichnung oder leer, Farbe oder leer; `Aufgabensignale` (benannte Collection) in der Leseantwort.

### Änderungen an bestehenden Klassen

- `SignalRepository`, `SignalePflegen`: Identität finden oder anlegen, Entfernen löscht nur die Einrichtung; Sperrhinweis `INDEX(PK_Signal)` auf die Einrichtung.
- `EreignisRepository`: neue Art `aufgabe.signal`.
- Lese-Repository der Aufgabe und `BoardleseRepository`: `signale` mit Join auf Identität und Einrichtung.
- `SchemaregelTests`: Ausnahme `Signal.Schluessel` entfällt (Ausnahme ohne Befund wäre rot).
- `aufgabe-fenster.js`: nichts außer der Anmeldung des Moduls; Fokusfalle, Esc-Rangfolge und Rückfrage kommen aus F0004.

## Tests

Nach Skill `test-pyramide`: Unit für die Auflösung des Elements (Form, `due`, `any`, Richtung); Integration gegen SQL Server für Migration (Liste vorher gleich nachher, Schemaregel, Abbruch), Pflege auf der Identität (R00030 bleibt grün, Wiederanlegen mit gleicher Id), Schreiben mit Stand und Obergrenze (Haken), Historienzeile (Abtastung aller Arten ohne Schlüssel), Interactor mit aufzeichnendem Verteiler und Protokoll, Lese- und Board-Antwort mit Zähler an den Lesestellen; Akzeptanz über den API-Treiber für K1–K3; Browser für K4 (Hot Path), K5 (Karte, Kontrast-Abtastung) und K6 (Sendesperre, Fehler, zweite Sitzung), Schließwege × Ausgangsklassen der Auswahl aus den Enums erzeugt.

## Abhängigkeiten

- Abhängig von: R00042 (I0099, Fenster und Leseweg; auf `main`), R00030 (I0022, Signale der Instanz; grün), R00044 (I0196, Verweise per Primärschlüssel und Schemaregel; auf `main`), R00043 (I0102/I0103: Stand, Meldung je Board, `darfBearbeiten`, Fokusfalle und Esc-Rangfolge im Fenster; auf `main`).
- Blockiert: I0069 Signale auf dem Board (Pulsieren, Kartenfarbe, Zahl im Spaltenkopf, `due`), I0067 Filter `signal:`, I0035 Filter der Aufgabenliste, I0057 Kontextmenü der Karte („Signal setzen“), I0097 Duplizieren, I0113 Verlauf (zeigt `aufgabe.signal`), I0162 Kürzel im Fenster.

## Offene Fragen

Bis zur Antwort gilt jeweils die Empfehlung (WBS „Offene Fragen“). Die Fragen des product-owner (Neueinrichtung, ruhendes Zeichen, Bedienform, Wireframe) sind beantwortet: `AI-Team/po-entscheidungen.md`, Zeilen 137–142.

- **architekt**: Identität der Signale nach dem Muster `dbo.Klasse` (Identität nie gelöscht, Einrichtung daneben) oder `Signal.Id` mit Merkmal „entfernt“ und gefilterten Indizes? Empfehlung: Klasse-Muster.
- **architekt**: Codes an den Signalwegen — 400 `signal.unbekannt` beim Setzen eines nicht eingerichteten Signals, 400 `signal.eingebaut` für `due`, Zurücknehmen eines nicht getragenen Signals 200 ohne Änderung, höchstens 50 je Aufgabe? Empfehlung: ja.
- **fachspezialist**: Glossareintrag „Signal“ (eingerichtet, eingebaut `due`, entfernt an einer Aufgabe).

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute kann der Superadmin Signale wie „Ich habe Fragen“ einrichten (I0022), aber niemand kann sie an eine Aufgabe hängen; ein Agent, der auf eine Antwort wartet, hat keinen Weg, das auf dem Board sichtbar zu machen, außer einem Kommentar, den keiner sieht. Wenn Agenten über die API und Menschen im Fenster ein eingerichtetes Signal setzen und zurücknehmen, dann trägt die Karte das Signalzeichen, und wer über das Board schaut, sieht ohne Öffnen einer Karte, wo er gebraucht wird. Weil nur eingerichtete Signale gesetzt werden können und `due` aus der Fälligkeit folgt, bleiben die Signale auf allen Boards gleich und die Filtersprache `signal:` (I0067) bekommt eine feste Grundlage. Weil das Signal per Primärschlüssel an der Aufgabe hängt und seine Identität nie gelöscht wird, verändert das Entfernen durch den Superadmin keine Aufgabe und die Historie bleibt lesbar — und die letzte befristete Ausnahme der Schemaregel für Signale fällt. Der Hebel liegt hier und nicht bei I0069, weil Pulsieren und Spaltenzahl ohne gespeicherte Signale nichts zu zeigen hätten.

## Missing-Docs

- Glossar: Signal (eingerichtet, eingebaut, entfernt).
- Identität und Einrichtung nebeneinander mit `Position IDENTITY` umbauen: einziges Vorbild `0020_klasse_faellig_labels.sql` auf `karte/101`, noch nicht auf `main`.
- Zugänglicher Name eines Zeichens mit mehreren Bezeichnungen auf einer Karte, die selbst ein Link ist (Karte als Link, PO #99): kein Vorbild im Projekt.

## Notizen

**Verworfene Alternativen** (Optionen nach Skill `optionen-vor-entscheidung`):

- *Signale als Liste im `PATCH`* (`signale: ["fragen"]`, wie kanbanD): verworfen — ADR-0048 3-A legt Elementwege für Mengen fest, die mehrere Handelnde unabhängig ändern; zwei Agenten, die je ein Signal setzen, überschrieben einander.
- *Signal-Id mit Merkmal „entfernt“* (Soft-Delete an `dbo.Signal`): als Frage an den architekt geführt; verworfen als Empfehlung, weil die eindeutigen Indizes für Schlüssel und Bezeichnung dann gefiltert werden müssten und Klasse und Signal zwei Formen für dieselbe Lage hätten.
- *Schlüssel als Wert an der Aufgabe ohne Fremdschlüssel*: verworfen — verletzt die Betreiber-Regel vom 2026-12-02 (ADR-0049) und hielte die Ausnahme der Schemaregel offen.
- *Signale nur im Fenster, die Karte erst mit I0069*: verworfen — ein Signal, das auf dem Board niemand sieht, erfüllt seinen Zweck nicht; das ruhende Zeichen ist der kleinste Teil, der ihn erfüllt.
- *Signal setzen mit Rückfrage oder Hinweis „Rückgängig“*: verworfen — Setzen und Zurücknehmen sind je ein Schritt und heben einander auf; der Auftrag verlangt „Rückgängig“ nur für Herkunftsverweise.

**Gegenbeispiele (Drei Amigos, ohne Dialog nach Empfehlung):** 24 Zeichen (Grenze der Schlüsselform) aufgenommen als Positivkontrolle (K2); `any` aufgenommen als `signal.unbekannt` (Funktionale Anforderungen, B0584), kein eigenes Kriterium; Zurücknehmen eines nie getragenen Signals aufgenommen als 200 ohne Änderung (Funktionale Anforderungen); 51. Signal an einer Aufgabe aufgenommen als `signal.zu-viele` (Integration B0585), kein Kriterium, weil es erst mit mehr als 50 Identitäten herstellbar ist; Setzen, während der Superadmin dasselbe Signal entfernt, verworfen als Fehlerfall (die Aufgabe trägt danach ein entferntes Signal wie nach Setzen und Entfernen).
