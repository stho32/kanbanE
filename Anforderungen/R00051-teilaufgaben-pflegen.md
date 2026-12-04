---
id: R00051
status: Neu
datum: 2026-12-02
---

# R00051: Teilaufgaben pflegen — anlegen, abhaken, bearbeiten und ordnen, im Aufgabenfenster und über die API

## Beschreibung

Eine Aufgabe trägt eine geordnete Liste von Teilaufgaben (Auftrag „Inhalt“). Im Aufgabenfenster legt man sie so schnell an, wie man tippt: Enter zeigt die Teilaufgabe sofort, und auch bei langsamem Server stehen am Ende alle in Tippreihenfolge. Teilaufgaben lassen sich abhaken und wieder öffnen, im Text ändern und per Ziehen wie per Tastatur ordnen; Links, fett, kursiv und Code innerhalb der Zeile werden sicher dargestellt (F15, Betreiber 2026-11-28). Pflegen darf, wer auf mindestens einem Board der Aufgabe `bearbeiten` hat, und der Superadmin; sehen darf sie jeder, der die Aufgabe sieht. Agenten pflegen Teilaufgaben über die API mit derselben Regel und einer Meldung je Board der Aufgabe.

Eine Teilaufgabe ist eine eigene Ressource der Aufgabe mit eigener Kennung und eigenem Stand; sie ändert den Stand der Aufgabe nicht (ADR-0048, Festlegung 4): wer gerade die Beschreibung bearbeitet, bekommt wegen eines Hakens keinen Konflikt. Verwiesen wird auf eine Teilaufgabe nur über ihre Kennung (Primärschlüssel), nie über ihre Position (Betreiber-Regel 2026-12-02, ADR-0049). Diese Anforderung deckt Karte #104 (I0104) ab.

Nicht Teil (Zielknoten in der WBS): Teilaufgabe entfernen (I0198), die erste offene Teilaufgabe auf der Karte (I0053), Filter über Teilaufgaben (I0066), Duplizieren mit offenen Teilaufgaben (I0097), Teilaufgaben beim endgültigen Löschen der Aufgabe (I0112), Anzeige im Verlauf (I0113), Änderungen live in anderen Sichten als dem offenen Fenster (I0070), API-Key und `X-KanbanE-Wer` an diesen Wegen (I0031, I0032), Aufgabe ohne Board (I0128).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (Weboberfläche und REST-API gleichberechtigt, jede Änderung sofort in allen offenen Sichten), Zielbild 4 (jede Aktion eine Transaktion, unveränderliche Historie), Zielbild 7 (vollständig per Tastatur, barrierefrei), Leitplanke 3 (Gestaltung vor dem Bau freigegeben), 6 (Mensch und Agent gleichberechtigt), 7 (Integrität) und 11 (nie Inhalte von Aufgaben im Protokoll).

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md) und [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md), [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md), [Stufe](../Dokumentation/Domaenenwissen/D00011-stufe.md) und [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md) und [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md), [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md) und [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md) und [Protokoll](../Dokumentation/Domaenenwissen/D00023-protokoll.md)
- Abgrenzung: [Umsortieren](../Dokumentation/Domaenenwissen/D00046-umsortieren.md) meint Karten in einer Spalte, nicht Teilaufgaben.

„Teilaufgabe“ hat noch keinen Glossareintrag (Offene Fragen).

## User Stories

„Eingerichtete Instanz“ wie in R00042 und R00043: Superadmin `sa`, `mi` („Mira Imhof“) mit `bearbeiten` auf „Entwicklung“ und ohne Recht auf „Personal“, `jb` („Jonas Bauer“) auf „Entwicklung“ eingeladen. `entwicklung#1` „Login reparieren“ liegt auf „Entwicklung“; die zweite Platzierung auf „Personal“ und „Gehalt prüfen“ nur auf „Personal“ stellt die Testumgebung her, bis I0129 den Weg über die Anwendung bietet. „Stand“ ist die Zahl `version` der Aufgabe bzw. der Teilaufgabe (R00043). „Langsamer Server“ heißt: jede Antwort kommt nach 2 s.

### US-1

**Teilaufgaben über die API pflegen**

Als Agent der Software Factory, der mit der Sitzung von `mi` arbeitet, möchte ich die Schritte meines Auftrags als Teilaufgaben anlegen, abhaken und ordnen, damit Menschen an der Aufgabe sehen, was erledigt ist und was noch fehlt.

**Szenario: Anlegen, abhaken, ändern, verschieben**
- **Gegeben** `entwicklung#1` in Stand 1 auf „Entwicklung“ und „Personal“ ohne Teilaufgaben
- **Wenn** `mi` „A“, „B“ und „C“ anlegt, „B“ abhakt, den Text von „C“ in „[Doku](https://x)“ ändert und „C“ an den Anfang verschiebt
- **Dann** hat die Aufgabe die Teilaufgaben „[Doku](https://x)“, „A“ und „B“ (erledigt), in dieser Reihenfolge
- **Und** die Aufgabe steht weiter in Stand 1, und „Entwicklung“ und „Personal“ bekommen je Änderung eine Meldung

**Szenario: Wiederholte Anlage**
- **Gegeben** `mi` hat „A“ mit einer selbst gewählten Kennung angelegt, die Antwort aber nicht erhalten
- **Wenn** `mi` dieselbe Anlage mit derselben Kennung wiederholt
- **Dann** steht „A“ genau einmal an der Aufgabe

### US-2

**Nur gültige Teilaufgaben, nur mit Recht**

Als Mitarbeiterin `mi` möchte ich, dass nur einzeilige, nicht leere Teilaufgaben angenommen werden und nur pflegt, wer an der Aufgabe arbeiten darf, damit die Liste lesbar und verlässlich bleibt.

**Szenario: Abweisung**
- **Gegeben** `entwicklung#1` mit der Teilaufgabe „A“
- **Wenn** `mi` eine Teilaufgabe aus drei Leerzeichen oder aus 501 Zeichen anlegen will
- **Dann** wird sie abgewiesen, und die Aufgabe hat weiter nur „A“

**Szenario: Veralteter Stand**
- **Gegeben** `mi` und der Superadmin haben „A“ in Stand 1 gelesen, und der Superadmin hat den Text in „A1“ geändert
- **Wenn** `mi` den Text mit Stand 1 in „A2“ ändern will
- **Dann** wird das als veraltet abgewiesen, und „A1“ bleibt

**Szenario: Eingeladen liest, pflegt aber nicht**
- **Gegeben** `jb` ist auf „Entwicklung“ eingeladen
- **Wenn** `jb` die Aufgabe liest und „A“ abhaken will
- **Dann** sieht `jb` „A“, aber das Abhaken wird mit „Recht fehlt“ abgewiesen

### US-3

**Schnell tippen, abhaken, bearbeiten**

Als Mitarbeiterin `mi` möchte ich im Fenster einer Aufgabe Teilaufgaben so schnell anlegen, wie ich tippe, sie abhaken und ihren Text korrigieren, damit ich einen Arbeitsplan festhalte, ohne auf den Server zu warten.

**Szenario: Drei schnell hintereinander**
- **Gegeben** das Fenster von `entwicklung#1` ohne Teilaufgaben und ein langsamer Server
- **Wenn** `mi` „A“, Enter, „B“, Enter, „C“, Enter ohne Pause tippt
- **Dann** stehen „A“, „B“, „C“ sofort in dieser Reihenfolge, und das Feld ist leer für die nächste
- **Und** wenn alle Antworten da sind und nach Neuladen stehen sie ebenso

**Szenario: Abhaken**
- **Gegeben** das Fenster von `entwicklung#1` mit „A“, „B“, „C“
- **Wenn** `mi` „B“ abhakt
- **Dann** ist „B“ erledigt, und der Abschnitt zeigt „1/3“

**Szenario: Link in einer Teilaufgabe**
- **Gegeben** das Fenster von `entwicklung#1` mit „A“
- **Wenn** `mi` den Text von „A“ in „siehe [Doku](https://x)“ ändert und Enter drückt
- **Dann** ist „Doku“ ein Link, der in einem neuen Tab öffnet, und ein Klick auf ihn hakt nichts ab

**Szenario: Nur lesen**
- **Gegeben** `jb` ist auf „Entwicklung“ eingeladen
- **Wenn** `jb` das Fenster von `entwicklung#1` öffnet
- **Dann** sieht `jb` die Teilaufgaben und ihren Zustand, aber nichts zum Abhaken, Bearbeiten, Ordnen oder Anlegen

### US-4

**Ordnen und gemeinsam arbeiten**

Als Mitarbeiterin `mi` möchte ich die Reihenfolge der Teilaufgaben mit der Maus wie mit der Tastatur ändern und dabei nichts verlieren, wenn ein Agent gleichzeitig an derselben Aufgabe arbeitet, damit die Liste meinen Plan zeigt.

**Szenario: Ziehen**
- **Gegeben** das Fenster von `entwicklung#1` mit „A“, „B“, „C“
- **Wenn** `mi` „C“ über „A“ zieht
- **Dann** stehen „C“, „A“, „B“, auch nach Neuladen

**Szenario: Tastatur**
- **Gegeben** das Fenster von `entwicklung#1` mit „A“, „B“, „C“ und dem Fokus bei „B“
- **Wenn** `mi` „B“ mit Alt+↑ am Griff um eine Stelle nach oben verschiebt
- **Dann** stehen „B“, „A“, „C“, der Fokus bleibt bei „B“, und eine Ansage nennt die neue Stelle

**Szenario: Fremde Änderung während des Bearbeitens**
- **Gegeben** `mi` ändert im Fenster von `entwicklung#1` den Text von „B“
- **Wenn** der Superadmin in einer zweiten Sitzung „A“ abhakt und „D“ anlegt
- **Dann** sieht `mi` „A“ erledigt und „D“ ohne Neuladen, und ihr Entwurf an „B“ bleibt Zeichen für Zeichen

## Funktionale Anforderungen

- Lesen: die Leseantwort der Aufgabe (`GET /api/aufgaben/{guid}`) trägt `teilaufgaben` in Reihenfolge, je `{id, text, erledigt, version}`; ohne Teilaufgaben `[]` (Empfehlung, Offene Fragen).
- Anlegen: `POST /api/aufgaben/{guid}/teilaufgaben` mit `{id?, text}` hängt eine offene Teilaufgabe ans Ende und antwortet 201 mit der Teilaufgabe; eine mitgeschickte Kennung (GUID) macht die Anlage wiederholbar: dieselbe Kennung mit demselben Text antwortet 200 ohne Änderung, mit anderem Text 409 `teilaufgabe.kennung-vergeben` (Empfehlung, Offene Fragen).
- Ändern: `PATCH /api/aufgaben/{guid}/teilaufgaben/{id}` mit `{text?, erledigt?, nach?, version?}`; fehlt ein Feld, bleibt es; `nach` ist die Kennung der Teilaufgabe, hinter der sie stehen soll, `null` heißt an den Anfang; eine Änderung ohne Wirkung antwortet 200 und schreibt nichts.
- Stand je Teilaufgabe: jede Änderung erhöht ihn um 1; mit `version` wird geprüft (409 `teilaufgabe.veraltet`), ohne gewinnt der letzte; der Stand der Aufgabe und „zuletzt geändert“ der Aufgabe bleiben unverändert.
- Text: eine Zeile mit 1 bis 500 Unicode-Codepunkten nach dem Trimmen, ohne Zeilenumbruch, Steuer- und Zeilentrennzeichen, U+0000, unpaarige Ersatzzeichen und Textrichtungsumschalter, nicht nur unsichtbare Zeichen — sonst 400 `teilaufgabe.ungueltig` (dieselbe Einzeilerregel wie Titel und Labels).
- Grenzen und Codes: höchstens 100 Teilaufgaben je Aufgabe (101. → 400 `teilaufgabe.zu-viele`); `nach` unbekannt, auf sich selbst oder auf eine Teilaufgabe einer anderen Aufgabe → 400 `nach.unbekannt`; falscher Typ → Code des Felds (`erledigt.ungueltig`, `nach.ungueltig`, `version.ungueltig`, `teilaufgabe.kennung-ungueltig`); leerer Körper oder unbekanntes Feld → 400 `anfrage.ungueltig`; Körper über 16 KiB → 413 `anfrage.zu-gross` vor dem Puffern; anderer Inhaltstyp → 415.
- Rechte wie R00043 (PO-Entscheidung 8-A): pflegen mit `bearbeiten` auf mindestens einem Board der Aufgabe oder als Superadmin, sonst 403 `recht.fehlt`; unsichtbar und unbekannt bekommen dieselbe 404 `aufgabe.nicht-gefunden`; eine unbekannte Teilaufgabe und eine Teilaufgabe einer anderen Aufgabe dieselbe 404 `teilaufgabe.nicht-gefunden`; Prüfung von `Origin` und `Sec-Fetch-Site` (A00027); API-Key 403 bis I0031; `DELETE` an einer Teilaufgabe → 405 bis I0198.
- Historie: je Änderung eine Zeile in der Historie der Aufgabe (angelegt, erledigt, wieder offen, Text mit alt und neu, verschoben) mit Kennung der Teilaufgabe, Person und Benutzer per Primärschlüssel; derselbe Wert erneut schreibt keine Zeile (Empfehlung, Offene Fragen).
- Nach dem Speichern genau eine Meldung `aufgabe.geaendert` je Board der Aufgabe, nur mit der Kennung der Aufgabe (Empfehlung, Offene Fragen); bei einer Abweisung und ohne Änderung keine.
- Im Fenster: Abschnitt „Teilaufgaben“ unter der Beschreibung mit Zähler erledigt/gesamt, je Zeile Kästchen, Text innerhalb der Zeile gerendert über die eine Senke (Links nur `http(s)` in neuem Tab, fett, kursiv, Code; Blockformen bleiben Text), Stift und Griff; Leerzustand; ohne Recht nur lesend, ohne Bedienelemente.
- Anlegen im Fenster: Enter im Feld zeigt die Teilaufgabe sofort, leert das Feld und lässt den Fokus darin; alle Aktionen an Teilaufgaben eines Fensters gehen strikt nacheinander in Bedienreihenfolge an den Server; die Reihe hält nur bei unbestätigtem Ausgang (5xx, Netz, Frist) mit Meldung an der Zeile an und setzt mit „Erneut versuchen“ in derselben Reihenfolge fort; abgewiesene Aktionen (400, 403, 404) verlassen die Reihe einzeln, die Folgeaktionen laufen weiter, abhängige entfallen; ein leeres Feld sendet nichts. Der Knopf „Anlegen“ rechts neben dem Feld ist immer sichtbar (Desktop und Touch), legt wie Enter genau eine Teilaufgabe an und ist bei voller Liste `aria-disabled`. Eine abgewiesene Anlage steht als eigene Zeile am Listenende nach den angelegten Zeilen, mit ihrem Text, der Meldung (`alert`) und „Verwerfen“ (Name „Abgewiesene Teilaufgabe <Text> verwerfen“); sie zählt nicht in erledigt/gesamt, nicht in die Grenze von 100 und nicht in `nach`, ihr einziger Weg ist „Verwerfen“, danach liegt der Fokus im Feld „Neue Teilaufgabe“; nach Neuladen oder Aufgabenwechsel ist sie weg (nie angelegt). Ein Verschieben hinter eine abgewiesene Anlage entfällt mit der Meldung „Das Verschieben wurde nicht gesendet, weil die Zeile, hinter die sie verschoben werden sollte, abgewiesen wurde.“ an der verschobenen Zeile (PO #104 Nacharbeit, Zeilen 201, 202 und 204 von `AI-Team/po-entscheidungen.md`).
- Bearbeiten im Fenster: Stift oder Klick auf den Text (nicht auf einen Link) öffnet den Rohtext; Enter oder „Speichern“ sendet, Esc verwirft ohne das Fenster zu schließen, eine abgewiesene Eingabe bleibt mit Meldung stehen; 409 liest nach und sendet ohne Rückfrage erneut, wenn der Text dieser Teilaufgabe seit Beginn des Entwurfs unverändert ist, sonst bleibt der Entwurf mit der Konfliktwahl wie bei „Felder“ (R00045); Speichern nur mit Enter oder „Speichern“; Tab, Klick außerhalb und Fokuswechsel senden nie und behalten den Entwurf; 403/404 und 4xx-Abweisungen in der Sendereihe mit den Wortlauten aus Zeile 143 von `AI-Team/po-entscheidungen.md`; ✕, Zurück-Taste und Aufgabenwechsel mit Entwurf oder ungesendeten Aktionen fragen „Entwurf verwerfen?“ wie die Beschreibung (R00043 K11), mit zweiter Zeile „Deine Änderungen sind noch nicht gespeichert.“ (nur Entwurf) bzw. „Ungesendete Änderungen gehen verloren.“ (mit ungesendeter Aktion).
- Ordnen im Fenster: Ziehen am Griff (Maus und Touch) auf die obere bzw. untere Hälfte einer Zeile; per Tastatur Alt+↑/Alt+↓ am Griff um eine Stelle, Fokus bleibt am Griff, Ansage „<Text> an Stelle n von m“; an der ersten/letzten Stelle in die gesperrte Richtung und beim Ablegen auf die eigene Stelle keine Anfrage. Ordnenmenü (ohne Ziehen, ohne Alt-Taste): Tipp, Klick oder Enter am Griff öffnet unter der Zeile „↑ nach oben“ und „↓ nach unten“ (Namen „Teilaufgabe B nach oben verschieben“ bzw. „… nach unten verschieben“, an der Grenze `aria-disabled`); ein Druck verschiebt um eine Stelle, der Fokus bleibt am gedrückten Knopf, Ansage „<Text> an Stelle n von m“; ein erneuter Tipp am Griff oder Esc schließt das Menü (Fokus am Griff, das Fenster bleibt offen); ein Ziehen öffnet es nicht. Ordnenhilfe unter der Liste (nur mit Recht und Zeilen): „Am Griff ziehen, den Griff antippen oder Alt+↑ / Alt+↓ drücken.“ (PO #104 Nacharbeit, Zeilen 201 und 203).
- Eine Änderung aus einer anderen Sitzung erscheint im offenen Fenster ohne Neuladen, berührt keinen Entwurf und keine ausstehende Zeile; die eigene steht genau einmal.

## Nicht-funktionale Anforderungen

- Sicherheit: ein neuer schreibender Weg mit Kennungen im Pfad und Fremdtext aus Agentenhand in einer neuen Darstellung; vor dem Bau entsteht `Dokumentation/Sicherheit/Angriffsmatrix-I0104.md` (security-reviewer) mit G3–G6, G9–G11 aus ADR-0048 auf diese Wege übertragen, dazu 20 gleichzeitige Anlagen, Teilaufgabe einer fremden Aufgabe im Pfad und ein Ereignis ohne Text.
- Datenmodell: jeder Verweis zeigt auf einen Primärschlüssel (Betreiber-Regel 2026-12-02, ADR-0049), auch Ereigniswerte (`teilaufgabeId`, `nach` als Kennung); die Schemaregel aus I0196 bleibt grün.
- Arbeit begrenzt: höchstens 100 Teilaufgaben je Aufgabe, Text höchstens 500 Codepunkte, Körper höchstens 16 KiB; das Lesen kostet eine feste Zahl von Abfragen bei 0, 1 und 100 Teilaufgaben; Meldungen werden am Meldeort gezählt. Antwortzeiten (p95 unter 300 ms, Leitplanke 12) in der Lastmessung, nicht im Gate.
- Protokoll: je Änderung Aufgabe, Teilaufgabe und Länge, nie der Text (Leitplanke 11).
- Darstellung: per Tastatur vollständig bedienbar; Fokus bleibt im Fenster (nie auf `BODY`; beim Senden am gedrückten Knopf; per Tastatur sichtbar markiert, nach Mausklick oder Tippen ohne erzwungenen Ring, PO #101 und #198); erledigt nicht nur über Farbe erkennbar, Kontrast 4,5:1 auch für erledigte Zeilen; Zielgrößen 24 px bzw. 44 px bei Touch für Kästchen, Stift und Griff, 48 px bei Touch für den Knopf „Anlegen“ und die Knöpfe des Ordnenmenüs (PO #104 Nacharbeit); hell, dunkel, 360 und 320 px ohne waagerechtes Scrollen, auch mit langer Adresse in einer Teilaufgabe; Meldungen je Zeile zugeordnet und als Ansage; Prüfliste Oberfläche aus `AI-Team/entwickler.md` (Senden, Fokus, veraltete Antworten, Fehlermeldungen; Adresse und Einmalwerte nicht anwendbar); Wortlaute und Gestalt aus dem Artboard D0011, Abschnitt „Teilaufgaben“ (freigegeben mit einer Wortlautänderung, PO #104; Wortlaute bindend laut `AI-Team/po-entscheidungen.md`, Zeile 143, für Knopf „Anlegen“, Ordnenmenü, abgewiesene Zeile, Verschieben-Satz und Ordnenhilfe Zeilen 201–204); Material 3 nur als Lesart.

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene; die endgültige nennt der entwickler im Bericht. Browser nur für den Hot Path (K4) und Browser-Eigenes (Tastatur, Ziehen, Fokus, Sendereihe, Fremdtext, zweite Sitzung). Alle Kriterien sind heute rot: auf `karte/104` (von `main` d09a37c) gibt es keinen Teilaufgabenweg, keine Tabelle und keinen Abschnitt „Teilaufgaben“ (geprüft: `Source/` nennt „Teilaufgabe“ nur in einem Kommentar von `aufgabe-fenster.js`; die Migrationen auf `main` enden bei `0020`; D0011 zeigt für Teilaufgaben nur die Platzhalterfläche).

### Über die API (F0015)

- [x] **K1** Gegeben `entwicklung#1` in Stand 1 auf „Entwicklung“ und „Personal“ ohne Teilaufgaben, wenn `mi` „A“, „B“ und „C“ anlegt, „B“ abhakt, den Text von „C“ mit dessen Stand 1 in „[Doku](https://x)“ ändert, „C“ an den Anfang verschiebt und danach „B“ noch einmal abhakt, dann liefert die Aufgabe genau „[Doku](https://x)“, „A“, „B“ (erledigt) mit drei verschiedenen Kennungen, die Aufgabe steht weiter in Stand 1 (ein Speichern der Beschreibung mit Stand 1 gelingt danach), die Historie hat genau sechs Zeilen zu den Teilaufgaben mit Kennung statt Position und Person per Primärschlüssel, und an „Entwicklung“ und „Personal“ gehen je sechs Meldungen nach dem Speichern. Rechenbeispiel: drei Anlagen + ein Haken + ein Text + ein Verschieben = 6 Änderungen × 2 Boards = 12 Meldungen; das zweite Abhaken von „B“ ändert nichts und meldet nichts. Eine Anlage mit selbst gewählter Kennung, zweimal gesendet, steht genau einmal da (zweite Antwort 200). (Integrationstest gegen SQL Server mit aufzeichnendem Verteiler; Akzeptanztest über den API-Treiber)
- [x] **K2** Gegeben `entwicklung#1` mit „A“ in Stand 1, wenn `mi` einzeln „“, „   “, „​“, „a\nb“, 501 Codepunkte, einen Text mit U+0000, `text: 5`, `erledigt: "ja"`, `nach` auf eine Teilaufgabe von „Gehalt prüfen“, den Text von „A“ mit Stand 2, einen Körper mit dem Feld `position` und einen Körper mit Content-Length 16 385 sendet und — bei schon 100 Teilaufgaben an einer zweiten Aufgabe — dort eine 101. anlegen will, dann ist jede Antwort 400 mit ihrem Code (`teilaufgabe.ungueltig` für die ersten sechs und die Zahl, `erledigt.ungueltig`, `nach.unbekannt`, `anfrage.ungueltig`, `teilaufgabe.zu-viele`), 409 `teilaufgabe.veraltet` bzw. 413; danach hat „entwicklung#1“ genau „A“ in Stand 1 und es ging keine Meldung; Positivkontrolle: „a“ und 500 × „😀“ → 201. (Akzeptanztest über den API-Treiber mit rohem Körper; Unit für die Textregel)
- [x] **K3** Gegeben „A“ an `entwicklung#1`, `jb` (eingeladen auf „Entwicklung“), „Gehalt prüfen“ mit „G“ nur auf „Personal“ und eine Kennung, die es nicht gibt, wenn sie gelesen und gepflegt werden, dann liest `jb` „A“, bekommt beim Abhaken aber 403 `recht.fehlt`; `mi` bekommt an „Gehalt prüfen“ und an der unbekannten Kennung je 404 `aufgabe.nicht-gefunden`, und am Weg von `entwicklung#1` mit der Kennung von „G“ wie mit einer unbekannten Teilaufgabe je 404 `teilaufgabe.nicht-gefunden`, jeweils mit gleichem Körper, gleichen Köpfen (außer Datum) und gleicher Länge; ohne Sitzung kommt 401, mit fremdem `Origin` 403; 20 gleichzeitige Anlagen ergeben 20 Teilaufgaben an den Stellen 2 bis 21 ohne Lücke; das Protokoll nennt Aufgabe, Teilaufgabe und Länge, nie den Text (Markenwort im Text; Positivkontrolle: die Marke steht im gesendeten Körper); die Zahl der Abfragen beim Lesen ist bei 0, 1 und 100 Teilaufgaben gleich. (Akzeptanztest über den API-Treiber; Integration für Gleichzeitigkeit, Protokoll und Abfragenzahl)

### Im Fenster (F0016)

- [x] **K4** Gegeben das Fenster von `entwicklung#1` ohne Teilaufgaben bei `mi` und ein Server, der 2 s je Antwort braucht, wenn `mi` „A“, Enter, „B“, Enter, „C“, Enter ohne Pause tippt und danach „B“ per Klick auf das Kästchen und „C“ per Leertaste abhakt, dann stehen „A“, „B“, „C“ sofort in dieser Reihenfolge, das Feld ist nach jedem Enter leer und behält den Fokus, der Server bekommt die fünf Aktionen nacheinander in dieser Reihenfolge und je genau einmal, und nach allen Antworten wie nach Neuladen stehen „A“, „B“ (erledigt), „C“ (erledigt) mit dem Zähler „2/3“; ein leeres Feld mit Enter sendet nichts; `jb` sieht dieselbe Liste ohne bedienbares Kästchen, Feld, Stift und Griff; ohne Teilaufgaben zeigt der Abschnitt den Leerzustand. Nacharbeit (PO #104, Zeilen 201 und 204): per Touch bei 320 und 360 px legt der Knopf „Anlegen“ (mindestens 48 × 48 px, innerhalb der Seitenbreite) „Neu per Touch“ ohne Enter mit genau einem Aufruf an, das Feld ist danach leer; weist der Server bei „A“, „B“, „C“ die zweite Anlage ab (101. Teilaufgabe), steht „B“ mit „Höchstens 100 Teilaufgaben. Die Liste ist voll.“ als abgewiesene Zeile sichtbar, „C“ wird angelegt, ein inzwischen getipptes „D“ bleibt im Feld, und gespeichert sind genau „A“, „C“; ein 403 beim Anlegen zeigt „Du darfst Teilaufgaben dieser Aufgabe nicht mehr ändern.“ an der Zeile mit dem getippten Text, nach genau einem Aufruf. (Browser mit verzögertem Server, Hot Path; Nacharbeit U4, U5, F8 in `TeilaufgabenNacharbeitImBrowserTests`)
- [x] **K5** Gegeben über die API angelegte Teilaufgaben `siehe [Doku](https://x) und **wichtig**`, `<img src=x onerror="window.__x=1">`, `[x](javascript:alert(1))`, `# x` und die Belegliste aus ADR-0030 (je Eintrag eine Teilaufgabe), wenn `mi` das Fenster öffnet und die erste bearbeitet, dann ist „Doku“ ein Link in neuem Tab mit `rel="noopener"` und „wichtig“ fett, alle anderen stehen als Text bzw. aus der festen Elementliste des Renderers innerhalb der Zeile, `window.__x` bleibt ungesetzt, es gibt kein `img`, kein Link liegt in einem Knopf oder einer Beschriftung, und Renderer-Ausgabe gelangt nur über die eine Senke in die Seite (Architekturtest der HTML-Senken; Mutant mit `innerHTML` im Teilaufgabenmodul → rot); ein Klick auf „Doku“ öffnet den Link, ohne abzuhaken oder zu bearbeiten; der Stift zeigt den Rohtext, „siehe [Doku](https://y)“ mit Enter steht danach gerendert mit dem Fokus auf dem Stift derselben Zeile; Esc verwirft einen Entwurf, ohne das Fenster zu schließen, Fokus auf dem Stift; ein leerer Text bleibt mit Meldung (zugeordnet und als Ansage) im Feld stehen, ohne zu senden. (Browser, DOM-Sicherheit; Architekturtest)
- [x] **K6** Gegeben das Fenster von `entwicklung#1` mit „A“, „B“, „C“ bei `mi`, wenn `mi` „C“ am Griff auf die obere Hälfte von „A“ zieht, danach „B“ mit Alt+↑ um eine Stelle nach oben schiebt, und wenn der Superadmin in einer zweiten Sitzung „A“ abhakt und „D“ anlegt, während `mi` den Text von „A“ bearbeitet, dann stehen nach dem Ziehen „C“, „A“, „B“, nach Alt+↑ „C“, „B“, „A“ mit dem Fokus am Griff von „B“ und der Ansage „B an Stelle 2 von 3“, beides auch nach Neuladen; die Änderungen des Superadmins erscheinen bei `mi` ohne Neuladen, ihr Entwurf an „A“ bleibt Zeichen für Zeichen, keine Zeile steht doppelt, und über dem Abschnitt steht „Die Teilaufgaben wurden inzwischen geändert. Dein Entwurf bleibt erhalten.“ (Entwurf offen); speichert `mi` dann, sendet das Fenster nach dem 409 ohne Rückfrage erneut (nur der Haken von „A“ änderte sich), hat der Superadmin den Text von „A“ geändert, bleibt der Entwurf mit der Konfliktwahl; antwortet der Server bei der zweiten von drei schnell getippten Anlagen mit 5xx, bleibt die Zeile mit Meldung und „Erneut versuchen“, die dritte wartet, und nach „Erneut versuchen“ stehen alle drei in Tippreihenfolge genau einmal; ✕ mit Entwurf oder wartender Aktion fragt „Entwurf verwerfen?“; nach dem Schließen zeichnet eine späte Antwort nichts. K4 und K6 prüfen außerdem die bindenden Wortlaute aus Zeile 143 von `AI-Team/po-entscheidungen.md` wörtlich (Sendereihe, Abweisung, Konflikt, Grenze). Nacharbeit (PO #104, Zeilen 201 und 202): per Touch bei 320 und 360 px öffnet ein Tipp am Griff von „B“ das Ordnenmenü; „Teilaufgabe B nach oben verschieben“ (mindestens 48 × 48 px) ergibt „B“, „A“, „C“ mit der Ansage „B an Stelle 1 von 3“, danach zweimal „Teilaufgabe B nach unten verschieben“ „A“, „C“, „B“, auch nach Neuladen, mit genau drei Aufrufen; nach einem Ziehen ist kein Ordnenmenü offen, ein Klick am Griff öffnet es, Esc schließt es, das Fenster bleibt offen und der Fokus liegt am Griff; wird die Anlage „B“ abgewiesen, nachdem „A“ per Alt+↓ dahinter verschoben und abgehakt wurde, entfällt das Verschieben mit der Meldung „Das Verschieben wurde nicht gesendet …“ an „A“, und an den Server gehen nur die Anlage und der Haken. (Browser mit verzögertem Server, zwei Sitzungen; Nacharbeit U6, B5 in `TeilaufgabenNacharbeitImBrowserTests`)

## Betroffene Verzeichnisstruktur

Schnitt nach ADR-0048, ADR-0049, A00098, A00099, A00100:

- Migration: `Source/KanbanE.BL/Migrationen/<nächste freie Nummer>_aufgabe_teilaufgabe.sql` (zum Bauzeitpunkt über alle Zweige prüfen; `0021` liegt auf `karte/108`, also frühestens `0022`).
- Topic `Aufgaben`: `Source/KanbanE.BL/Aufgaben/Teilaufgaben/` (Textregel über `Einzeilertext`, Anlegen, Ändern, Interactors); Sichtbarkeit und Bearbeitungsrecht aus `Aufgaben/` geteilt; Leseweg `Aufgaben/Lesen/` um die Liste erweitert.
- Host: `Source/KanbanE.Web/Aufgaben/` (Teilaufgabenwege, Anfrageleser, Leseantwort).
- Oberfläche: neues Modul `Source/KanbanE.Web/wwwroot/aufgabe-teilaufgaben.js` (+ `.css`) am Rahmen, Eintrag in `index.html`; Zeilenform der Senke in `markdown-senke.js`.
- Tests: `Source/KanbanE.BL.Tests/Aufgaben/Teilaufgaben/`, `Source/KanbanE.BL.IntegrationTests/Aufgaben/Teilaufgaben/`, `Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/` und `Testfaelle/Oberflaeche/` samt Testsprache und Treibern; neue Browser-Testklasse in `Werkzeuge/Testauswahl/zuordnung.toml` bei `markdown-senke.js` und `markdown.js` unter `direkt`.
- Wireframe: [D0011](../Dokumentation/Wireframes/D0011.dc.html), Abschnitt „Teilaufgaben“ — freigegeben (PO #104, Commit 5c1c48b mit einer Wortlautänderung); F0016 darf gebaut werden, F0015 ist ohne Artboard baubar. Nachzeichnung mit Knopf „Anlegen“, Ordnenmenü und abgewiesener Zeile (85cc1af7) frei mit zwei Wortlautänderungen (PO #104 Nacharbeit, Zeilen 201–203), Texte nachgezogen in bd8ba4ec.
- Sicherheit: `Dokumentation/Sicherheit/Angriffsmatrix-I0104.md` (vor dem Bau).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (F0015: B0596–B0604, F0016: B0605–B0613); welche Bubbles es beim Bauen werden, entscheidet der entwickler.

1. **Teilaufgaben über die API pflegen** (F0015)
   - 1.1 Migration `AufgabeTeilaufgabe` (B0596)
   - 1.2 Textregel (B0597); Anfragen lesen (B0598)
   - 1.3 Anlegen unter der Sperre der Aufgabe mit Obergrenze und wiederholbarer Kennung (B0599); Ändern mit Stand je Teilaufgabe und Umnummerieren (B0600)
   - 1.4 Interactors mit Meldung je Board und Protokoll (B0601); Liste in der Leseantwort (B0602); Wege (B0603); Testfälle K1–K3 (B0604)
2. **Teilaufgaben im Fenster pflegen** (F0016)
   - 2.1 Abschnitt lesend über die Zeilenform der Senke (B0605)
   - 2.2 Schreibreihe (B0606); schnell anlegen (B0607); abhaken (B0608); Text bearbeiten (B0609)
   - 2.3 Ordnen per Ziehen (B0610) und per Tastatur (B0611); fremde Änderungen (B0612); Testfälle K4–K6 (B0613)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** zwei neue Wege `POST /api/aufgaben/{guid}/teilaufgaben` und `PATCH …/teilaufgaben/{id}` neben dem Lese- und Änderungsweg der Aufgabe; die Leseantwort der Aufgabe (`AufgabeLesen`); der Rahmen `aufgabe-fenster.js` (neues Modul meldet sich an); die Senke `markdown-senke.js` (Zeilenform).

- `Teilaufgabentext` (DTO, immutable) — geprüfter, getrimmter Text einer Zeile.
- `Teilaufgabentextregel` (Operation, pur) — Grenze 500 über `Einzeilertext`.
  - `Teilaufgabentext? Pruefe(string? roh)`
- `Teilaufgabenanlage`, `Teilaufgabenaenderung` (DTOs) — die gelesenen Körper, Änderung mit drei Zuständen je Feld.
- `TeilaufgabenRepository` (Ressource) — anlegen, ändern, umnummerieren unter der Sperre der Aufgabe; Liste lesen.
- `TeilaufgabeAnlegen`, `TeilaufgabeAendern` (Integrationen) — Ausgänge wie in B0601.
  - `Task<Teilaufgabenergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, Teilaufgabenanlage anlage, CancellationToken ct)`
  - `Task<Teilaufgabenergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, Teilaufgabenkennung teilaufgabe, Teilaufgabenaenderung aenderung, CancellationToken ct)`
- `Teilaufgabenliste` (benannte Collection) — Teilaufgaben einer Aufgabe in Reihenfolge; beantwortet „erledigt/gesamt“.

### Änderungen an bestehenden Klassen

- `AufgabenaenderungTransaktion` bzw. die gemeinsame Prüfung von Sichtbarkeit und Recht: teilen statt kopieren (wie I0105).
- `AufgabeLesen`, `Aufgabenbild`, `Aufgabenleseantwort`: Feld `teilaufgaben`.
- `markdown-senke.js`: Zeilenform über `markdownInline`, in derselben Datei (die eine Senke bleibt eine).
- `aufgabe-fenster.js`: nichts außer der Anmeldung des Moduls; Fokusfalle, Esc-Rangfolge, Rückfrage und Nachlesen bei `aufgabe.geaendert` sind da.

## Tests

Nach Skill `test-pyramide`: Unit für die Textregel (500/501 auch außerhalb der Grundebene, unsichtbare Zeichen, Zeilenumbruch, Textrichtung); Integration gegen SQL Server für Migration (Schemaregel, eindeutige Position, Abbruch), Anlegen (Haken, Obergrenze, 20 gleichzeitige, wiederholte Kennung, Stand der Aufgabe unverändert), Ändern (Stand, `nach`, Umnummerieren, Abtastung der Ereigniswerte), Interactors mit aufzeichnendem Verteiler und Protokoll, Leseantwort (Abfragenzahl); Akzeptanz über den API-Treiber für K1–K3; Browser für K4 (Hot Path), K5 (Fremdtext, Senke, Bearbeiten) und K6 (Ziehen, Tastatur, zweite Sitzung, Konflikt, Sendereihe), Schließwege × Ausgangsklassen aus den Enums erzeugt.

## Abhängigkeiten

- Abhängig von: R00042 (I0099, Fenster und Leseweg; auf `main`), R00043 (I0102/I0103: `darfBearbeiten`, Meldung je Board, Körpergrenze, Senke, Fokusfalle, Esc-Rangfolge, Rückfrage „Entwurf verwerfen?“; auf `main`), R00045 (I0101: Konfliktwahl je Feld, drei Zustände je Feld, Fokusregel; auf `main`), I0196 (#201 Verweise per Primärschlüssel; auf `main`).
- Blockiert: I0053 (erste offene Teilaufgabe auf der Karte), I0198 (Teilaufgabe entfernen), I0066 (Filter über Teilaufgaben), I0097 (Duplizieren mit offenen Teilaufgaben), I0112 (endgültig löschen samt Teilaufgaben).

## Offene Fragen

- **architekt**: Liste in der Leseantwort (höchstens 100) statt eines eigenen Lesewegs; Kennung als GUID vom Client wählbar (wiederholbare Anlage); Ordnen über `nach` statt Index; eigener Stand je Teilaufgabe; Grenzen 500 Codepunkte, 100 je Aufgabe, 16 KiB? Empfehlung: ja. Bis zur Antwort gilt die Empfehlung.
- **architekt**: Historie je Änderung als Zeile `teilaufgabe.*` mit `teilaufgabeId`, Meldung `aufgabe.geaendert` je Board? Empfehlung: ja. Bis zur Antwort gilt die Empfehlung.
- **fachspezialist**: Glossareintrag „Teilaufgabe“ (WBS, Offene Fragen).

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute trägt eine Aufgabe in kanbanE nur Titel, Beschreibung und Felder; wer einen Arbeitsplan festhalten will, schreibt eine Liste in die Beschreibung und muss für jeden Haken den ganzen Text bearbeiten — mit Konfliktgefahr, sobald ein Agent dieselbe Beschreibung ändert. Wenn Teilaufgaben eigene Zeilen mit eigener Kennung und eigenem Stand sind, dann hakt ein Mensch eine ab, während ein Agent eine andere anlegt, ohne dass einer den anderen überschreibt, und die Beschreibung bleibt der Auftrag. Weil das Fenster Eingaben sofort zeigt und strikt in Bedienreihenfolge sendet, plant man in Tippgeschwindigkeit, und auch bei langsamem Server steht am Ende genau das, was man getippt hat. Ordnen per Tastatur hält das Fenster vollständig ohne Maus bedienbar, wie die Vision verlangt. Der Hebel liegt hier und nicht bei der Karte (I0053) oder beim Duplizieren (I0097), weil beide erst Teilaufgaben brauchen, die es gibt.

## Missing-Docs

- Glossar: Teilaufgabe.
- Reihenfolge per Tastatur in einer Liste (Tasten, Ansage): kein Vorbild im Projekt; das Umsortieren von Karten (I0063) ist noch nicht gebaut.

## Notizen

**Verworfene Alternativen** (Optionen nach Skill `optionen-vor-entscheidung`):

- *Teilaufgaben als Markdown-Kästchen in der Beschreibung (`- [ ]`, wie kanbanD)*: verworfen — jeder Haken änderte die Beschreibung samt Stand der Aufgabe und gäbe Konflikte mit jedem, der sie bearbeitet; keine Kennung, auf die eine Karte (I0053) oder die Historie verweisen kann.
- *Adressierung über die Position (`…/teilaufgaben/{i}`, wie kanbanD)*: verworfen — verletzt die Betreiber-Regel (Verweise per Primärschlüssel) und trifft bei gleichzeitigem Anlegen oder Verschieben die falsche Zeile.
- *Ein eigener Leseweg `GET …/teilaufgaben`*: verworfen als Empfehlung — ADR-0048 Entscheidung 2-A will ein Lesen je Aufgabe; mit höchstens 100 kurzen Zeilen bleibt die Antwort klein (anders als Kommentare, I0105).
- *Paralleles Senden mit Position im Körper*: verworfen — die Tippreihenfolge hinge vom Eintreffen der Anfragen ab; die Schreibreihe macht sie deterministisch und prüfbar.
- *Mehrere Teilaufgaben auf einmal (eingefügte Liste, Sammelweg wie kanbanD `…/mehrere`)*: nicht Teil — der Auftrag nennt es nur für Aufgaben; bei Bedarf eigene Interaction.

**Beantwortet (PO #104, `AI-Team/po-entscheidungen.md` Zeilen 143–147):** Entfernen ist gewollt (I0198 bleibt eigene Karte #211, #104 baut es nicht); Alt+↑/Alt+↓ am Griff und Speichern des Text-Entwurfs nur mit Enter oder „Speichern“ gelten wie empfohlen.

**Beantwortet (PO #104 Nacharbeit, `AI-Team/po-entscheidungen.md` Zeilen 201–204):** Knopf „Anlegen“, Ordnenmenü am Griff und abgewiesene Anlage als Zeile mit „Verwerfen“ frei; Verschieben-Satz präzisiert („hinter die sie verschoben werden sollte“, die abgewiesene Zeile steht am Listenende); Ordnenhilfe nennt den Tipp am Griff; abgewiesene Anlagen bleiben am Listenende und sind nach Neuladen weg. Keine User Story betroffen. Nicht durch einen Nacharbeit-Test belegt und deshalb nur unter „Funktionale Anforderungen“, ohne Kriterium: „Verwerfen“ samt Fokus im Feld, Enter am Griff, `aria-disabled` an Menügrenzen und am vollen „Anlegen“, die beiden neuen Wortlaute im vollen Satz.

**Gegenbeispiele (Drei Amigos, ohne Dialog nach Empfehlung):** 500 Codepunkte außerhalb der Grundebene aufgenommen (K2, Positivkontrolle); nur U+200B aufgenommen als ungültig (K2); zweites Abhaken derselben Teilaufgabe aufgenommen als „ohne Änderung, ohne Meldung“ (K1); wiederholte Anlage mit derselben Kennung aufgenommen (K1); 101. Teilaufgabe aufgenommen (K2, herstellbar über die API); gleichzeitige Anlagen aufgenommen (K3); Verschieben auf die eigene Stelle aufgenommen als „kein Aufruf“ (B0610, B0611), kein Kriterium; Abhaken einer noch ausstehenden Zeile aufgenommen als Aktion in der Reihe (B0608), kein Kriterium; Teilaufgaben an einer archivierten Aufgabe verworfen für diese Karte — Archiv kommt mit I0111.
