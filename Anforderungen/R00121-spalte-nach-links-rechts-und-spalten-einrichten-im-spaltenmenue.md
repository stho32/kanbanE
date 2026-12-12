---
id: R00121
status: Erledigt
datum: 2026-12-11
---

# R00121: Spalte nach links/rechts und Spalten einrichten im Spaltenmenü

## Beschreibung

Ein Administrator eines Boards (oder der Superadmin) ordnet eine Spalte direkt aus ihrem Spaltenmenü um eine Stelle nach links oder rechts und kommt von dort mit „Spalten einrichten“ auf die Seite „Einrichten · Spalten“. Wo ein Zug nicht geht — erste Spalte nach links, letzte nach rechts, eine Änderung läuft noch —, bleibt der Eintrag sichtbar, ist deaktiviert und nennt den Grund. Nach dem Zug bleibt der Fokus an der bewegten Spalte, die Sicht sagt die neue Stelle an, und wechselt dadurch die Abschlussspalte, sagt sie es danach. Alle offenen Sichten des Boards zeigen die neue Folge ohne Neuladen.

Zahlt ein auf: [Vision](R00000-vision.md) — das Board bildet den eigenen Ablauf ab (Spalten frei einrichtbar), Bedienung wie kanbanD (F01) ohne Maus und auf dem Telefon, Leitplanke 12 (Rechte an einer Stelle; das Menü ist Komfort, nie Schutz).

Nicht Umfang: „Alle n Karten archivieren“ (I0242); Spalten ziehen (ADR-0078); mehrere Stellen in einem Zug (dafür „Spalten einrichten“); eine Rückfrage oder Sperre vor dem Wechsel der Abschlussspalte (PO #271: Hinweis danach); die Abschlussspalte ausdrücklich wählen (I0080); neue Server-Wege — genutzt wird `PUT …/spalten/{id}/stelle` aus R00117.

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Spalte](../Dokumentation/Domaenenwissen/D00003-spalte.md)
- [Abschlussspalte](../Dokumentation/Domaenenwissen/D00004-abschlussspalte.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Stufe](../Dokumentation/Domaenenwissen/D00011-stufe.md)

Die Handlung heißt nach der Sprachregel PO #62 „ordnen“; die Menüeinträge heißen nach PO #271 „Spalte nach links“ und „Spalte nach rechts“.

## User Stories

Personen und Daten: Board „Entwicklung“ (Slug `entwicklung`) mit den Spalten „Offen“, „In Arbeit“, „Erledigt“ in dieser Folge, „Erledigt“ ist die Abschlussspalte (letzte Spalte); `mi` Mira Imhof (Administratorin von „Entwicklung“), `tk` Tom Kraus (Stufe bearbeiten), `jb` Jonas Bauer (eingeladen), dazu der Superadmin ohne eigenes Recht auf dem Board. Für Grenzfälle: Board „Solo“ mit der einzigen Spalte „Alles“, Board „Paar“ mit „A“, „B“.

### US-1

**Spalte aus dem Menü um eine Stelle ordnen** (F0085)

Als `mi`, die den Ablauf von „Entwicklung“ pflegt, möchte ich eine Spalte direkt in ihrem Menü nach links oder rechts schieben, damit ich die Folge ändere, ohne das Board zu verlassen — auch ohne Maus.

**Szenario: nach links**
- **Gegeben** `mi` sieht „Entwicklung“, `tk` hat „Entwicklung“ in einem zweiten Fenster offen
- **Wenn** `mi` im Menü von „In Arbeit“ „Spalte nach links“ wählt
- **Dann** lautet die Folge „In Arbeit“, „Offen“, „Erledigt“ bei `mi` und ohne Neuladen bei `tk`
- **Und** der Fokus liegt auf dem Menüknopf von „In Arbeit“, die Sicht sagt „In Arbeit an Stelle 1 von 3“

**Szenario: am Rand**
- **Gegeben** `mi` sieht „Entwicklung“
- **Wenn** sie das Menü von „Offen“ öffnet und auf „Spalte nach links“ Enter drückt
- **Dann** ist der Eintrag deaktiviert mit dem sichtbaren Grund „Schon die erste Spalte“, und die Folge bleibt „Offen“, „In Arbeit“, „Erledigt“
- **Und** im Menü von „Erledigt“ ist „Spalte nach rechts“ deaktiviert mit „Schon die letzte Spalte“

**Szenario: Abschlussspalte wechselt**
- **Gegeben** `mi` sieht „Entwicklung“ mit „Erledigt“ als Abschlussspalte
- **Wenn** sie im Menü von „Erledigt“ „Spalte nach links“ wählt
- **Dann** lautet die Folge „Offen“, „Erledigt“, „In Arbeit“, und die Sicht sagt „Abschlussspalte ist jetzt „In Arbeit“.“ — ohne Rückfrage davor

**Szenario: Spalte inzwischen entfernt**
- **Gegeben** `mi` hat das Menü von „In Arbeit“ offen, und die leere Spalte „In Arbeit“ wird währenddessen von einer zweiten Sitzung entfernt, bevor ihre Sicht den Weckruf erhält
- **Wenn** sie „Spalte nach links“ wählt
- **Dann** sagt die Sicht „Die Spalte gibt es nicht mehr. Die Sicht wurde aktualisiert.“ und zeigt „Offen“, „Erledigt“; der Fokus liegt auf dem Titel des Boards

### US-2

**Von der Spalte zur Einrichtung** (F0084)

Als `mi`, die mehr als eine Stelle umordnen oder eine Spalte umbenennen will, möchte ich aus dem Spaltenmenü direkt auf die Einrichtung der Spalten kommen, damit ich nicht erst den Weg über „Einrichten“ suchen muss.

**Szenario: Spalten einrichten**
- **Gegeben** `mi` sieht „Entwicklung“
- **Wenn** sie im Menü von „In Arbeit“ „Spalten einrichten“ wählt
- **Dann** ist „Einrichten · Spalten“ von „Entwicklung“ offen, der Fokus liegt auf der Überschrift „Spalten“
- **Und** „Zurück zum Board“ führt auf „Entwicklung“ zurück

### US-3

**Nur, wer einrichten darf**

Als `tk`, der auf „Entwicklung“ Karten bearbeitet, aber keine Spalten einrichten darf, möchte ich im Spaltenmenü nur sehen, was ich nutzen kann, damit das Menü kurz bleibt.

**Szenario: Bearbeiter und Eingeladener**
- **Gegeben** `tk` bzw. `jb` sieht „Entwicklung“
- **Wenn** `tk` das Menü von „In Arbeit“ öffnet bzw. `jb` den Kopf von „In Arbeit“ betrachtet
- **Dann** enthält das Menü von `tk` genau „Karte hinzufügen“, und `jb` hat keinen Menüknopf

**Szenario: Superadmin**
- **Gegeben** der Superadmin sieht „Entwicklung“
- **Wenn** er das Menü von „In Arbeit“ öffnet
- **Dann** enthält es dieselben Einträge wie bei `mi`

## Funktionale Anforderungen
- Das Spaltenmenü eines Administrators bzw. des Superadmins trägt in dieser Reihenfolge: „Karte hinzufügen“, „Spalte nach links“, „Spalte nach rechts“, „Spalten einrichten“ (Platz für „Alle n Karten archivieren“ aus I0242 nach „Karte hinzufügen“). Bearbeiter: nur „Karte hinzufügen“; Eingeladener: kein Menüknopf (unverändert aus R00114).
- „Spalte nach links“ ist deaktiviert mit dem Grund „Schon die erste Spalte“ in der ersten Spalte, „Spalte nach rechts“ mit „Schon die letzte Spalte“ in der letzten; bei einer einzigen Spalte beide mit je ihrem Grund; solange ein Zug dieser Sicht auf Antwort wartet, beide in jedem Spaltenmenü der Sicht mit „Eine Änderung läuft“ (dieser Grund geht dem Randgrund vor). „Spalten einrichten“ ist nie deaktiviert.
- Ein Zug ordnet die Spalte um genau eine Stelle über den bestehenden Ordnungsweg; die Zielstelle stammt aus der Folge, die die Sicht beim Wählen zeigt.
- Nach dem Zug liest die Sicht die Spalten nach, der Fokus liegt auf dem Menüknopf der bewegten Spalte, die Ansage lautet „<Name> an Stelle n von m“ (n ab 1); ein Weckruf, der nur den eigenen Zug spiegelt, überschreibt sie nicht. Fehlt die Spalte oder ihr Menüknopf danach, liegt der Fokus auf dem Titel des Boards.
- Ist die Abschlussspalte (die letzte Spalte) nach dem Zug eine andere als vorher, sagt die Sicht danach „Abschlussspalte ist jetzt „<Name>“.“ — sichtbar und in der Ansage; keine Rückfrage, keine Sperre.
- Antworten: 401 → Anmeldeseite; 403 → „Du darfst die Spalten dieses Boards nicht ordnen.“ (PO #271); 404 Spalte → „Die Spalte gibt es nicht mehr. Die Sicht wurde aktualisiert.“; 404 Board → bestehender Weg „Zugriff verloren“; Netzfehler, Zeitüberschreitung, 5xx → „Die Änderung konnte nicht bestätigt werden. Sie kann trotzdem erfolgt sein; die Sicht wird neu gelesen.“ Nach 403, 404 Spalte und Netz/5xx liest die Sicht neu; nichts wird selbsttätig wiederholt.
- „Spalten einrichten“ führt auf `#/board/<slug>/spalten` (Slug kodiert); das Menü gibt den Fokus vorher zurück.

## Nicht-funktionale Anforderungen
- Barrierefreiheit: deaktivierte Einträge bleiben fokussierbar (`aria-disabled="true"`), der Grund ist sichtbar und per `aria-describedby` zugeordnet; Meldungen in `role="alert"`, Ansagen in `role="status"`, nie nur als Farbe.
- Darstellung: bei 360 px liegt das Menü mit vier Einträgen und Gründen ganz im Fenster, jeder Eintrag ist mindestens 44 px hoch (48 px bei `pointer:coarse`), Gründe brechen um, kein waagerechtes Scrollen; bei geringer Fensterhöhe scrollt die Liste im Menü; hell und dunkel.
- Sicherheit: kein neuer Server-Weg (keine Angriffsmatrix, ADR-0075 Ergänzung #271 Entscheidung 8); die Rechteprüfung bleibt am Server (`PUT …/stelle`, R00117); Spaltennamen nur als Text.

## Akzeptanzkriterien

### Spalte nach links/rechts (F0085)
- [x] Gegeben „Offen“, „In Arbeit“, „Erledigt“ und `tk` mit „Entwicklung“ in einem zweiten Fenster, wenn `mi` „In Arbeit“ aus dem Menü nach links ordnet, dann lautet die Folge „In Arbeit“, „Offen“, „Erledigt“ bei beiden, ohne dass `tk` neu lädt — Ebene: Browser (Bedienung über das Menü und das zweite Fenster sind Browser-Eigenes; das Ordnen selbst prüft R00117 am Interactor).
- [x] Gegeben dieselbe Folge, wenn `mi` „In Arbeit“ nach rechts ordnet, dann lautet sie „Offen“, „Erledigt“, „In Arbeit“ (Zielstelle 2, gezählt ohne die bewegte Spalte) — Ebene: Modultest (in-process, Anfrage mitgezählt: genau eine mit Stelle 2).
- [x] Gegeben `mi` hat „In Arbeit“ nach links geordnet, wenn die Sicht nachgeladen ist, dann liegt der Fokus auf dem Menüknopf von „In Arbeit“ und die Ansage lautet „In Arbeit an Stelle 1 von 3“ — auch nachdem der Weckruf des eigenen Zuges eingetroffen ist — Ebene: Browser (Fokus und Ansage sind Browser-Eigenes).
- [x] Gegeben eine Ordnung durch eine andere Sitzung, während der Fokus von `mi` auf dem Menüknopf von „Erledigt“ liegt, wenn ihre Sicht nachlädt, dann liegt der Fokus wieder auf dem Menüknopf von „Erledigt“ — Ebene: Browser.
- [x] Gegeben die erste Spalte „Offen“, wenn `mi` ihr Menü öffnet, dann ist „Spalte nach links“ deaktiviert mit dem Grund „Schon die erste Spalte“, und Enter darauf ändert die Folge nicht (0 Anfragen; Positivkontrolle „Spalte nach rechts“ 1 Anfrage); bei der letzten Spalte „Erledigt“ gilt dasselbe für „Spalte nach rechts“ mit „Schon die letzte Spalte“ — Ebene: reine Funktion für die Tabelle aller Lagen, Browser für Grund und Enter.
- [x] Gegeben „Solo“ mit der einzigen Spalte „Alles“, wenn `mi` deren Menü öffnet, dann sind beide Einträge deaktiviert, „Spalte nach links“ mit „Schon die erste Spalte“, „Spalte nach rechts“ mit „Schon die letzte Spalte“ — Ebene: reine Funktion.
- [x] Gegeben ein Zug von `mi`, dessen Antwort noch aussteht, wenn sie das Menü einer beliebigen Spalte öffnet, dann sind beide Einträge deaktiviert mit „Eine Änderung läuft“, auch in der ersten Spalte, und ein weiterer Zug sendet nichts (insgesamt 1 Anfrage) — Ebene: Modultest (in-process, verzögert antwortender Fake).
- [x] Gegeben „Offen“, „In Arbeit“, „Erledigt“, wenn `mi` „Erledigt“ nach links ordnet, dann sagt die Sicht „Abschlussspalte ist jetzt „In Arbeit“.“; ordnet sie stattdessen „In Arbeit“ nach links, erscheint kein solcher Hinweis (die Ansage lautet genau „In Arbeit an Stelle 1 von 3“); auf „Paar“ macht „B nach links“ „A“ zur Abschlussspalte — Ebene: reine Funktion für die Regel, Browser für den einen Fall „Erledigt nach links“.
- [x] Gegeben `mi` hat das Menü von „In Arbeit“ geöffnet und ihr Recht wird danach auf bearbeiten gesenkt, wenn sie „Spalte nach links“ wählt, dann sagt die Sicht „Du darfst die Spalten dieses Boards nicht ordnen.“, die Folge ist unverändert, und nach dem Nachlesen hat ihr Menü nur noch „Karte hinzufügen“ — Ebene: Browser (Fehlerpfad durch die Oberfläche).
- [x] Gegeben `mi` hat das Menü von „In Arbeit“ geöffnet und die leere Spalte wurde danach über die API entfernt, bevor ihre Sicht nachlädt, wenn sie „Spalte nach links“ wählt, dann sagt die Sicht „Die Spalte gibt es nicht mehr. Die Sicht wurde aktualisiert.“, zeigt „Offen“, „Erledigt“, und der Fokus liegt auf dem Titel des Boards — Ebene: Browser.
- [x] Gegeben die Antwort auf einen Zug bleibt aus (Netzfehler) bzw. ist 500, wenn die Sicht das erfährt, dann sagt sie „Die Änderung konnte nicht bestätigt werden. Sie kann trotzdem erfolgt sein; die Sicht wird neu gelesen.“, liest neu und sendet den Zug nicht noch einmal (1 Anfrage); 401 führt auf die Anmeldeseite, 404 Board auf „Zugriff verloren“ — Ebene: Modultest (in-process, Fake je Antwort).

### Spalten einrichten (F0084)
- [x] Gegeben `mi` bzw. der Superadmin auf „Entwicklung“, wenn er im Menü von „In Arbeit“ „Spalten einrichten“ wählt (per Klick und per Enter), dann ist die Adresse `#/board/entwicklung/spalten`, „Einrichten · Spalten“ ist offen mit dem Fokus auf der Überschrift „Spalten“, und „Zurück zum Board“ führt auf „Entwicklung“ — Ebene: Browser (Adresswechsel und Fokus).
- [x] Gegeben ein Board mit dem Slug `qa-team`, wenn `mi` dort „Spalten einrichten“ wählt, dann ist die Adresse `#/board/qa-team/spalten` — Ebene: Browser (im selben Testfall wie oben, zweites Board).

### Rechte
- [x] Gegeben die mittlere Spalte „In Arbeit“, wenn das Menü geöffnet wird, dann enthält es bei `mi` und beim Superadmin genau „Karte hinzufügen“, „Spalte nach links“, „Spalte nach rechts“, „Spalten einrichten“ in dieser Folge, bei `tk` genau „Karte hinzufügen“, und `jb` hat keinen Menüknopf — Ebene: reine Funktion je Stufe × Lage (eingeladen, bearbeiten, administrator, unbekannt × erste, mittlere, letzte, einzige, läuft), dazu ein Browserfall je Person; der bisherige Browserfall „Administratorin → nur Karte hinzufügen“ wird ersetzt.

### Darstellung
- [x] Gegeben „Entwicklung“ bei 360 px, hell und dunkel, wenn `mi` das Menü der ersten, der mittleren und der letzten Spalte öffnet, dann liegt es jedes Mal ganz im Fenster, jeder Eintrag ist mindestens 44 px hoch, der Grund des deaktivierten Eintrags bricht um, und die Seite scrollt nicht waagerecht — Ebene: Browser (Abtastung aller drei Spalten).

## Betroffene Verzeichnisstruktur
Oberfläche in `Source/KanbanE.Web/wwwroot/`: `spalten-menue.js` (Eintragsfunktion und Aufrufer, A00124), `board-sicht.js` (`liesSpaltenstrukturNach`: Fokus-Merker und Ansage); kein Server-Code. Tests in `Source/KanbanE.AcceptanceTests/` (`Testfaelle/Boards/SpaltenmenueImBrowserTests.cs`, `Testsprache/Boards/Spaltenmenue.cs`, `Treiber/SpaltenmenueImBrowser.cs`, `Treiber/Menueprobe.cs`).

## Technische Überlegungen

### Ablauf
1. **Menü öffnen** (Auslöser aus R00114)
   - 1.1 Lage aus der Sicht lesen: Position der Spalte in `sicht.spalten`, Zahl der Spalten, läuft ein Zug
   - 1.2 `spaltenMenueEintraege(recht, spalte, lage)` → Einträge mit Gründen
2. **„Spalte nach links/rechts“ wählen**
   - 2.1 Menü schließt, Fokus am Menüknopf
   - 2.2 Zielstelle = Position ∓ 1 aus der Folge beim Wählen; Sendesperre setzen
   - 2.3 `PUT /api/boards/{slug}/spalten/{id}/stelle` mit `{index}`
   - 2.4 Antwort auswerten (200 nachlesen; Fehler melden und nachlesen bzw. Anmeldeseite, Zugriff verloren)
   - 2.5 Nachlesen: Spalten-Id des fokussierten Menüknopfs merken, Bahnen neu zeichnen, Fokus zurück, Ansage und ggf. Hinweis auf die neue Abschlussspalte
3. **„Spalten einrichten“ wählen** → Adresse `#/board/<slug>/spalten`

### Grobentwurf (Vorplanung — welche Bubbles es am Ende werden, entscheidet der entwickler)

**Wichtige Einstiegsstellen:** `spalten-menue.js` `spaltenMenueEintraege`, `fuegeSpaltenmenueAn`; `board-sicht.js` `liesSpaltenstrukturNach` (~423, schließt das Menü und zeichnet alle Bahnen neu — Lücke Fokus); Seite `board-spalten.js` (`kanbanE.boardSpalten.istRoute`).

Datenfluss aus der WBS:
- F0084 „Spalten einrichten“ aus dem Spaltenmenü
  - B1233 Eintrag in der Eintragsfunktion: `recht, spalte, lage` → Einträge (reine Funktion)
  - B1234 Aktion und Testfälle: Eintrag → Adresse `#/board/<slug>/spalten`
- F0085 „Spalte nach links/rechts“ aus dem Spaltenmenü
  - B1235 Einträge mit Rändern: `recht, spalte, lage {position, anzahlSpalten, laeuft}` → Einträge mit Gründen (reine Funktion)
  - B1236 Lage beim Öffnen aus der Sicht: Recht + Spalte + `sicht.spalten` + Sendezustand → Einträge
  - B1237 Verschieben senden und Antworten: Eintrag + `sicht.spalten` → `PUT …/stelle {index}` → Nachlesen bzw. Meldung
  - B1238 Fokus und Ansage nach dem Nachladen: Spalten-Id des Fokus + neue Struktur → Fokusziel, Ansage
  - B1239 Hinweis „Abschlussspalte ist jetzt …“: letzte Spalte vorher + nachher → Hinweis oder keiner
  - B1240 Testsprache, Treiber und Testfälle

Artboard: `Dokumentation/Wireframes/D0007.dc.html`, Abschnitt Spaltenmenü des Administrators (fünf Einträge mit I0242, Ränder mit Grund, „Eine Änderung läuft“, Hinweiszeile zur Abschlussspalte, 360 px, hell/dunkel) — zeichnet der gestalter parallel; Browser-Bubbles erst nach Freigabe durch den product-owner. Das Artboard ist Absicht, kein Kriterium.

### Änderungen an bestehenden Klassen
- `spalten-menue.js`: `spaltenMenueEintraege` bekommt die Lage; `fuegeSpaltenmenueAn` reicht sie beim Öffnen.
- `board-sicht.js`: `liesSpaltenstrukturNach` merkt und setzt den Fokus, unterscheidet die eigene Handlung von fremden Weckrufen für die Ansage.
- Tests: `Wenn_eine_Administratorin_das_Menue_oeffnet_dann_hat_es_nur_Karte_hinzufuegen` wird ersetzt; die Testdaten der Eintragsfunktion (B1155) für `administrator` werden geschärft.

## Tests
- **Reine Funktion** (Browser in-process, wie B1155): Eintragsfunktion je Stufe × Lage mit Positivkontrolle; Regel „Abschlussspalte wechselt“.
- **Modultest** (Treiber in-process, verzögert antwortender Fake): Zielstelle, Sendesperre, alle Antworten ohne Wiederholung.
- **Akzeptanz gegen das echte Programm** (Browser-Treiber): Zug mit zweitem Fenster, Fokus und Ansage, Ränder mit Enter, Abschlusshinweis, 403 und 404 mit Nachlesen, „Spalten einrichten“ mit Rückweg, Matrix je Person, 360 px.
- Begründung der Browser-Ebene: Fokus, Ansage, Tastatur und Darstellung sind Browser-Eigenes; es gibt keinen neuen Interactor am Server, das Ordnen selbst prüft R00117.

## Abhängigkeiten
- Abhängig von: F0079 Spalten über die API ordnen (gruen), F0081 Seite „Einrichten · Spalten“ und Nachladen offener Sichten (gruen), I0058 Spaltenmenü mit „Karte hinzufügen“ (gruen)
- Blockiert: keine Slices; I0242 fügt seinen Eintrag in dieselbe Eintragsfunktion

## Offene Fragen
- keine an den Betreiber. Entschieden ohne Rückfrage (Bericht 271-planer-1): „Eine Änderung läuft“ geht dem Randgrund vor (eine Folge, die sich gleich ändert, macht den Randgrund unzuverlässig).

## Manuelle Vorbereitungstätigkeiten
- Artboard D0007 (Spaltenmenü des Administrators) durch den gestalter, Freigabe durch den product-owner.

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist F01 aus kanbanD und der Befund des architekt an #58: „Spalte nach links/rechts“ und „Spalten einrichten“ fehlten im Spaltenmenü, weil ihr Ziel (I0075) noch nicht gebaut war. Jetzt ist der Ordnungsweg da (F0079) und die Seite (F0081). Wenn das Menü die beiden Ziele anbietet, dann ordnet ein Administrator die häufige kleine Korrektur — eine Spalte eine Stelle weiter — dort, wo er gerade arbeitet, per Tastatur und auf dem Telefon, statt die Seite „Einrichten · Spalten“ zu suchen; für größere Umbauten führt derselbe Ort auf die Seite. Weil der Fokus an der Spalte bleibt und die neue Stelle angesagt wird, kann er mehrere Züge hintereinander machen, ohne die Spalte wiederzusuchen; weil der Wechsel der Abschlussspalte danach gesagt wird, bleibt die Folge für Durchlaufzeiten sichtbar, ohne den Zug zu blockieren.

## Missing-Docs
- keine

## Notizen

### Verworfene Alternativen
- **Schnitt nach Vorlage „Einträge und Matrix“ / „Verschieben“**: ein Feature mit Einträgen ohne Aktion zeigte Bedienung, die nichts tut (ADR-0075 Entscheidung 2: Ziel fehlt → Eintrag fehlt); geschnitten nach Nutzen — „Spalten einrichten“ und „nach links/rechts“ sind je für sich auslieferbar.
- **Rückfrage vor dem Wechsel der Abschlussspalte**: zusätzlicher Dialog für einen umkehrbaren Zug (PO #271).
- **Deaktivierte Einträge ausblenden**: ein Grund erklärt, warum der Zug nicht geht; ein verschwindender Eintrag lässt suchen (ADR-0075 Entscheidung 2).

Umfang (Zählung der vorgeplanten Bubbles, Untergrenze 2 h je Bubble): F0084 2 Bubbles (2, 2-4) = 4–6 h; F0085 6 Bubbles (2, 2, 2-4, 2-4, 2, 2-4) = 12–18 h; zusammen 8 Bubbles = 16–24 h — Hypothese, nicht gemessen; vollständig bis Bubble geplant.
