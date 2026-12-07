---
id: R00088
status: Neu
datum: 2026-12-05
---

# R00088: Teilaufgabe als Aufgabe ausgliedern

## Beschreibung

Wer an einer Aufgabe `bearbeiten` hat, macht aus einer ihrer Teilaufgaben mit einer Handlung eine eigene Aufgabe auf einem Board der Aufgabe: der Text wird Titel (bei mehr als 200 Codepunkten gekürzt, der volle Text wird Beschreibung), Klasse und Labels kommen von der Quelle, sonst nichts; die neue Aufgabe steht oben in der ersten Spalte. Die Teilaufgabe verschwindet aus der Liste, die Historie der Quelle nennt sie mit der neuen Aufgabe, und die neue Aufgabe verweist auf ihre Quelle. Anlegen und Entfernen geschehen in einer Transaktion oder gar nicht; es gibt kein „Rückgängig“ (Betreiber-Auftrag 2026-12-04, Karte #234; PO #234).

Diese Anforderung deckt Karte #234 (I0229) ab: F0028 „Teilaufgabe über die API ausgliedern“, F0029 „Rückverweis auf die Quelle“ und F0030 „Teilaufgabe im Fenster ausgliedern“. F0028 baut auf dem Entfernen-Kern aus I0198 „Teilaufgabe entfernen“ (Karte #211, ADR-0055) auf.

Nicht Teil (Zielknoten in der WBS): die Verlaufsansicht, in der die Spur als „Teilaufgabe „<Text>“ als Aufgabe … ausgegliedert“ zu lesen ist (I0113), ein Board außerhalb der Quelle als Ziel (nicht beauftragt), „Aufgabe löschen“ als Rückgängig (PO #234: nicht beauftragt; Endgültig löschen ist I0112), eine Auswahl der Zielspalte im Fenster, die neue Karte live in der Boardsicht anderer Sitzungen (I0070), Ausgliedern mit API-Key (I0031).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (Weboberfläche und REST-API gleichberechtigt, jede Änderung sofort in allen offenen Sichten), Zielbild 2 (Rechte je Board), Zielbild 4 (jede Aktion eine Transaktion, unveränderliche Historie), Zielbild 7 (vollständig per Tastatur, barrierefrei), Leitplanke 3 (Gestaltung vor dem Bau freigegeben), 6 (Mensch und Agent gleichberechtigt), 7 (Integrität) und 11 (nie Inhalte von Aufgaben im Protokoll). Kein Widerspruch zur Vision; „kein Rückgängig“ folgt Leitplanke 7 (Nummern und Historie bleiben), der Fehlgriff ist über Archivieren (I0111) heilbar (PO #234, Zeile 222).

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md), [Board](../Dokumentation/Domaenenwissen/D00001-board.md), [Spalte](../Dokumentation/Domaenenwissen/D00003-spalte.md), [Platz](../Dokumentation/Domaenenwissen/D00022-platz.md), [Nummernkreis](../Dokumentation/Domaenenwissen/D00005-nummernkreis.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md), [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md), [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md), [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md), [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md), [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md), [Protokoll](../Dokumentation/Domaenenwissen/D00023-protokoll.md), [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)

„Teilaufgabe“ und „ausgliedern“ haben noch keinen Glossareintrag (WBS, Offene Fragen „Begriff „Teilaufgabe““, „Begriff „ausgliedern““).

## User Stories

„Eingerichtete Instanz“ wie in R00051: Superadmin `sa`, `mi` („Mira Imhof“) mit `bearbeiten` auf „Entwicklung“ (Spalten „Zu erledigen“, „In Arbeit“) und ohne Recht auf „Personal“, `jb` („Jonas Bauer“) auf „Entwicklung“ eingeladen. `entwicklung#1` „Login reparieren“ mit Klasse `bug` und den Labels „ui“ und „Team Web“ liegt auf „Entwicklung“ und „Personal“ (die zweite Platzierung stellt die Testumgebung her, bis I0129 den Weg bietet), `entwicklung#2` „Logout prüfen“ auf „Entwicklung“, „Gehalt prüfen“ nur auf „Personal“. Die nächste Nummer auf „Entwicklung“ ist also `entwicklung#3`. „Stand“ ist die Zahl `version` einer Teilaufgabe (R00051). „Langsamer Server“ heißt: jede Antwort kommt nach 2 s.

### US-1

**Eine Teilaufgabe zur eigenen Aufgabe machen**

Als Mitarbeiterin `mi` möchte ich eine Teilaufgabe, die sich als eigene Arbeit herausstellt, mit einer Handlung zur Aufgabe auf dem Board machen, damit sie eigene Zuständige, eigene Spalte und eigene Zeiten bekommen kann, ohne dass ich den Text abtippe oder an der Quelle etwas doppelt stehen bleibt.

**Szenario: Ausgliedern**
- **Gegeben** das Fenster von `entwicklung#1` über „Entwicklung“ mit den Teilaufgaben „A“, „B“, „C“
- **Wenn** `mi` „B“ als Aufgabe ausgliedert
- **Dann** stehen an `entwicklung#1` „A“ und „C“, und der Hinweis „Als Aufgabe entwicklung#3 ausgegliedert.“ führt zur neuen Aufgabe und bietet kein „Rückgängig“
- **Und** auf „Entwicklung“ steht oben in „Zu erledigen“ `entwicklung#3` „B“ mit Klasse `bug`, den Labels „ui“ und „Team Web“ und ohne Zuständige

**Szenario: Lange Teilaufgabe**
- **Gegeben** an `entwicklung#1` eine Teilaufgabe mit 500 Zeichen
- **Wenn** `mi` sie als Aufgabe ausgliedert
- **Dann** ist der Titel der neuen Aufgabe ihr Anfang aus 199 Zeichen und „…“, und ihre Beschreibung ist der volle Text

**Szenario: Ohne Recht**
- **Gegeben** `jb` ist auf „Entwicklung“ eingeladen, `entwicklung#1` hat „A“ und „B“
- **Wenn** `jb` das Fenster von `entwicklung#1` öffnet
- **Dann** bietet es `jb` kein „Als Aufgabe ausgliedern“, und ein Ausgliedern über die API wird mit „Recht fehlt“ abgewiesen

### US-2

**Nichts halb, nichts doppelt**

Als Agent der Software Factory, der mit der Sitzung von `mi` arbeitet, möchte ich eine Teilaufgabe mit dem gelesenen Stand ausgliedern und sicher sein, dass entweder die Aufgabe entsteht und die Teilaufgabe verschwindet oder nichts geschieht, damit Menschen und Agenten an derselben Aufgabe keinen Text verlieren und keine Arbeit doppelt sehen.

**Szenario: Inzwischen geändert**
- **Gegeben** `mi` hat „B“ in Stand 2 gelesen, und der Superadmin hat den Text von „B“ danach in „B2“ geändert
- **Wenn** `mi` „B“ mit Stand 2 ausgliedert
- **Dann** wird das als veraltet abgewiesen, „A“, „B2“, „C“ bleiben, und auf „Entwicklung“ ist keine Aufgabe dazugekommen

**Szenario: Zweimal zugleich**
- **Gegeben** `mi` und der Superadmin haben „B“ in Stand 2 gelesen
- **Wenn** beide „B“ gleichzeitig ausgliedern
- **Dann** gelingt es genau einmal, und es gibt genau eine neue Aufgabe „B“

**Szenario: Fremdes Board als Ziel**
- **Gegeben** `mi` hat `bearbeiten` auf „Entwicklung“ und auf einem Board „Vertrieb“, auf dem `entwicklung#1` nicht liegt
- **Wenn** `mi` „B“ nach „Vertrieb“ ausgliedern will
- **Dann** antwortet kanbanE, das Board gebe es nicht, genauso wie bei einem unbekannten Board, und nichts ist verändert

### US-3

**Woher kommt diese Aufgabe?**

Als Mitarbeiterin `mi` möchte ich an einer ausgegliederten Aufgabe sehen, aus welcher Aufgabe sie stammt, und dorthin gelangen, damit der Zusammenhang nicht verloren geht, auch wenn die Teilaufgabe an der Quelle verschwunden ist.

**Szenario: Rückverweis**
- **Gegeben** `entwicklung#3` „B“ wurde aus `entwicklung#1` „Login reparieren“ ausgegliedert
- **Wenn** `mi` das Fenster von `entwicklung#3` öffnet
- **Dann** steht dort „Ausgegliedert aus entwicklung#1 Login reparieren“, und der Verweis öffnet `entwicklung#1`

**Szenario: Quelle umbenannt**
- **Gegeben** `mi` hat `entwicklung#1` danach in „Login absichern“ umbenannt
- **Wenn** `mi` das Fenster von `entwicklung#3` öffnet
- **Dann** steht dort „Ausgegliedert aus entwicklung#1 Login absichern“

### US-4

**Andere sehen es sofort**

Als Superadmin `sa`, der das Fenster derselben Aufgabe offen hat, möchte ich sehen, dass eine Teilaufgabe ausgegliedert wurde, ohne dass mein Entwurf verloren geht, damit ich nicht an einer Teilaufgabe weiterarbeite, die es nicht mehr gibt.

**Szenario: Zweite Sitzung**
- **Gegeben** `sa` hat das Fenster von `entwicklung#1` offen und schreibt an einem Text-Entwurf an „A“
- **Wenn** `mi` „B“ als Aufgabe ausgliedert
- **Dann** verschwindet „B“ bei `sa` ohne Neuladen, und sein Entwurf an „A“ bleibt Zeichen für Zeichen

## Funktionale Anforderungen

- Weg: `POST /api/aufgaben/{guid}/teilaufgaben/{id}/ausgliedern` mit `{board, version, spalte?}`, nur mit Sitzung; Antwort 201 mit der Antwort von `POST /api/aufgaben` (ADR-0056 Festlegung 1).
- Ziel: ein Board der Quelle, das der Aufrufer sieht und auf dem er `bearbeiten` hat; ohne `spalte` die erste Spalte, Platz oben, wie beim Anlegen; `spalte` muss zum Zielboard gehören (PO #234, Zeile 221).
- Prüfreihenfolge in einer Transaktion unter der Sperre der Quelle: Quelle sichtbar → Zielboard unter den sichtbaren Boards der Quelle → Recht am Zielboard → Spalte → Teilaufgabe gehört zur Quelle → Stand → anlegen → entfernen → Commit → Meldungen (ADR-0056 Festlegung 3).
- Titel: der Text; über 200 Codepunkte die ersten 199 ohne Rand-Leerraum und ohne getrenntes Ersatzpaar plus „…“, Beschreibung der volle Text; bis 200 Codepunkte keine Beschreibung (PO #234, Zeile 219).
- Übernahme: Klasse und Labels der Quelle; keine Zuständigen, Signale, Herkunft, Fälligkeit; Stand 1; je übernommenem Feld eine Historienzeile (PO #234, Zeile 220).
- Spur: die Teilaufgabe verschwindet (Stellen rücken auf, sie zählt nicht mehr); Historie der Quelle `teilaufgabe.entfernt` mit Text und `neueAufgabeId`; neue Aufgabe `aufgabe.angelegt` und `aufgabe.ausgegliedert`; die Kennung der Teilaufgabe bleibt vergeben und ist nicht wiederherstellbar (409 `teilaufgabe.ausgegliedert`) (PO #234, Zeile 223; ADR-0056 Festlegung 5).
- Rückverweis: `ausgegliedertAus {id, nummer, titel}` in der Leseantwort der neuen Aufgabe, nur wenn der Leser ein Board der Quelle sieht (Superadmin immer), sonst fehlt das Feld; Titel und Nummer folgen der Quelle; gespeichert per Primärschlüssel (ADR-0056 Festlegung 7).
- Meldungen nach dem Commit: je Board der Quelle genau eine `aufgabe.geaendert`, für das Zielboard genau eine `aufgabe.angelegt`; bei jeder Abweisung keine.
- Fenster: im Zeilenmenü jeder Teilaufgabe „Als Aufgabe ausgliedern“, nur mit Recht und nur an der Adresse eines Boards der Aufgabe, ohne Rückfrage; danach genau ein Hinweis „Als Aufgabe <Nummer> ausgegliedert.“ mit Verweis auf die neue Aufgabe und „Hinweis schließen“, ohne „Rückgängig“, ein Hinweis ersetzt den vorigen; Fokus auf die nachrückende Zeile, sonst die vorige, sonst das Feld „Neue Teilaufgabe“, nie `BODY`; bei 409 liest das Fenster nach und zeigt den neuen Stand ohne Rückfrage (PO #234, Zeile 222; ADR-0056 Festlegung 9).
- Die neue Aufgabe zeigt im Fenster „Ausgegliedert aus <Nummer> <Titel>“ mit Verweis, wenn `ausgegliedertAus` da ist.

## Nicht-funktionale Anforderungen

- Sicherheit: neuer zerstörender Schreibweg mit Kennungen und Board-Slug im Körper, Rechte an zwei Grenzen (Quelle, Zielboard), ein Lesewert, der von der Sichtbarkeit einer anderen Aufgabe abhängt, und Text, der zum Titel wird. Vor dem Bau entsteht `Dokumentation/Sicherheit/Angriffsmatrix-I0229.md` (security-reviewer): Rechte vor Kennungsprüfung, Quelle als Orakel, fremde Teilaufgabenkennung, Zielboard außerhalb der Quelle, Doppelanlage nach Abbruch und Wiederholung, Wettlauf, Körpergrenze, Text als Titel und Beschreibung (nur über die eine Senke).
- Arbeit begrenzt: Körper höchstens 1 KiB vor dem Puffern (benannte Konstante am Endpunkt); je Ausgliedern höchstens „Zahl der Boards der Quelle + 1“ Meldungen, am Meldeort gezählt; der Rückverweis kostet beim Lesen keine Abfrage je Aufgabe mehr als ohne.
- Protokoll: `teilaufgabe.ausgegliedert` mit Kennungen von Aufgabe, Teilaufgabe, neuer Aufgabe, Board und Benutzer; Abweisungen mit Grund; nie Text oder Titel (Leitplanke 11).
- Datenmodell: Verweise nur per Primärschlüssel (Tabelle `AufgabeAusgliederung`, Ereigniswerte), nie per Nummer, Kürzel oder Titel (ADR-0049; gemeinsam „DB-Verweise per Primärschlüssel“).
- Darstellung: per Tastatur vollständig bedienbar; Zielgrößen wie R00051 (24 px, bei Touch 44 px); hell, dunkel, 360 und 320 px ohne waagerechtes Scrollen; Wortlaute und Gestalt aus dem Artboard D0011 nach Ergänzung durch den gestalter und Freigabe durch den product-owner; Material 3 nur als Lesart.

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene; die endgültige nennt der entwickler im Bericht. Die Kriterien des Weges laufen als Integrationstest gegen den Interactor `TeilaufgabeAusgliedern` und über den API-Treiber; Browser nur für Browser-Eigenes (Menü, Fokus, Hinweis, Tastatur, zweite Sitzung). Kein Ablauf dieser Anforderung steht im Hot Path der Projekt-Konfiguration. P1–P13 sind die Abnahme-Proben der Architektur-Übergabe (`arch-234/uebergabe-planer.md`). Heute rot (am Code von `main` f9ec06b2 gelesen, nicht gefahren): es gibt keinen Weg `…/ausgliedern`, keine Tabelle `AufgabeAusgliederung`, keinen Lesewert `ausgegliedertAus`, und das Teilaufgabenmodul `aufgabe-teilaufgaben.js` hat kein Zeilenmenü.

### Teilaufgabe über die API ausgliedern (F0028)

- [x] **K1** (P1, P10) Gegeben `entwicklung#1` mit Klasse `bug`, Labels „ui“, „Team Web“ und den Teilaufgaben „A“, „B“ (Stand 2), „C“, wenn `mi` „B“ mit `{board: "entwicklung", version: 2}` ausgliedert, dann antwortet kanbanE nach genau einer Anfrage 201 mit `entwicklung#3` „B“ in „Zu erledigen“ an Platz 1, Klasse `bug`, Labels „ui“, „Team Web“, ohne Zuständige, Signale, Herkunft und Fälligkeit, Stand 1; `entwicklung#1` hat „A“, „C“ an Stelle 1, 2 und behält ihren eigenen Stand; die Historie von `entwicklung#1` hat genau eine Zeile `teilaufgabe.entfernt` mit Text „B“ und der Kennung von `entwicklung#3`, die von `entwicklung#3` neben den Zeilen des Anlegens (`aufgabe.angelegt`, Zugang) `aufgabe.ausgegliedert` und je eine Zeile für Klasse und Labels, keine für die Beschreibung; am Meldeort zählen genau drei Meldungen: `aufgabe.geaendert` an „Entwicklung“ und an „Personal“, `aufgabe.angelegt` an „Entwicklung“ (2 Boards der Quelle + 1 = 3); mit `spalte` = „In Arbeit“ steht sie dort oben. Hat die Quelle weder Klasse noch Labels, hat die neue Aufgabe keine und keine Historienzeile dafür. (Integrationstest gegen SQL Server; Akzeptanztest über den API-Treiber)
- [x] **K2** (P2) Gegeben wie K1, wenn das Speichern nach dem Anlegen und vor dem Entfernen scheitert, dann steht der Ausgangsstand: „A“, „B“, „C“ an `entwicklung#1`, keine neue Aufgabe, keine Zeile `AufgabeAusgliederung`, keine Historienzeile, keine Meldung, und die nächste Anlage auf „Entwicklung“ bekommt `entwicklung#3` (keine Lücke); dasselbe, wenn es nach dem Entfernen und vor dem Commit scheitert; Positivkontrolle: ohne Störung ist alles da. (Integrationstest mit Haken)
- [x] **K3** (P3) Gegeben „B“ in Stand 2, wenn der Superadmin den Text von „B“ in „B2“ ändert und `mi` danach mit Stand 2 ausgliedert, dann antwortet kanbanE 409 `teilaufgabe.veraltet`, nichts ist angelegt oder entfernt, keine Meldung; gliedern `mi` und `sa` „B“ gleichzeitig aus (Haken zwischen Prüfung und Schreiben), dann antwortet genau eine Anfrage 201 und die andere 404 `teilaufgabe.nicht-gefunden` oder 409 `teilaufgabe.veraltet`, und es gibt genau eine neue Aufgabe; eine Wiederholung nach erfolgreichem Ausgliedern antwortet 404 `teilaufgabe.nicht-gefunden` und legt keine zweite Aufgabe an. (Integrationstest mit Haken, nicht mit Threads)
- [x] **K4** (P4) Gegeben `entwicklung#1` mit „B“, wenn `jb` (eingeladen) ausgliedert, dann 403 `recht.fehlt` und nichts verändert; ohne Sitzung 401; mit API-Key 403 `anmeldung.sitzung-erforderlich`; mit fremdem `Origin` bzw. `Sec-Fetch-Site: cross-site` 403; `mi` an „Gehalt prüfen“ und an einer unbekannten Aufgabe je 404 `aufgabe.nicht-gefunden` mit gleichem Körper, gleichen Köpfen (außer Datum) und gleicher Länge, in jeder Körpervariante (gültig, Board „gibt-es-nicht“, Stand 99; ein Körper, der die Formprüfung nicht besteht, bekommt vorher seine 400); die Kennung einer Teilaufgabe von „Gehalt prüfen“ im Pfad von `entwicklung#1` ergibt dieselbe 404 `teilaufgabe.nicht-gefunden` wie eine unbekannte Kennung; danach ist nichts verändert. (Akzeptanztest über den API-Treiber)
- [x] **K5** (P5) Gegeben `mi` hat zusätzlich `bearbeiten` auf „Vertrieb“, auf dem `entwicklung#1` nicht liegt, wenn `mi` „B“ nach „vertrieb“, nach „personal“ (kein Recht, für `mi` unsichtbar) und nach „gibt-es-nicht“ ausgliedern will, dann antwortet kanbanE jeweils dieselbe 404 `board.nicht-gefunden` (Körper, Köpfe außer Datum, Länge gleich) und legt nichts an; ist `mi` auf „Personal“ nur eingeladen, ergibt das Ziel „personal“ 403 `recht.fehlt`, nichts angelegt; eine Spalte von „Personal“ mit Ziel „entwicklung“ ergibt 400 `spalte.ungueltig`. (Integrationstest; Akzeptanztest über den API-Treiber)
- [x] **K6** (P7) Gegeben eine Teilaufgabe aus 500 Codepunkten, wenn `mi` sie ausgliedert, dann hat die neue Aufgabe einen Titel aus 200 Codepunkten (die ersten 199 ohne Rand-Leerraum + „…“, 199 + 1 = 200) und als Beschreibung den vollen Text (500 Codepunkte) mit einer Historienzeile dafür; liegt ein Ersatzpaar (😀) an Stelle 199/200, wird es nie getrennt; ein Text aus genau 200 Codepunkten wird der Titel unverändert, ohne Beschreibung; ein Text `<img src=x onerror="window.__x=1"> **fett**` steht in Titel und Fenster als Text bzw. über die eine Senke gerendert, `window.__x` bleibt ungesetzt (`HtmlSenkenTests` grün). (Unit für die Kürzung; Integrationstest; Browser nur für die Darstellung)
- [x] **K7** (P8) Gegeben `entwicklung#1` mit „B“, wenn `mi` einen Körper ohne `version`, mit `version: "2"`, ohne `board`, mit unbekanntem Feld, mit anderem Inhaltstyp, mit ungültigem Unicode oder mit Content-Length 1 025 (und 1 MiB per chunked) sendet, dann antwortet kanbanE 400 `version.ungueltig`, 400 `version.ungueltig`, 400 `board.fehlt`, 400 `anfrage.ungueltig`, 415, 400 bzw. 413 `anfrage.zu-gross` vor dem Puffern (nach höchstens 1 KiB gelesenem Körper), jeweils ohne Lesen der Datenbank und ohne Änderung; Positivkontrolle: ein gültiger Körper von 1 024 Byte wird angenommen. (Akzeptanztest über den API-Treiber mit rohem Körper)
- [x] **K8** (P9) Gegeben „B“ wurde als `entwicklung#3` ausgegliedert, wenn `mi` „B“ wiederherstellen will, dann antwortet kanbanE 409 `teilaufgabe.ausgegliedert`, und nichts ist geschrieben; eine Anlage mit der Kennung von „B“ ergibt 409 `teilaufgabe.kennung-vergeben`; Positivkontrolle: eine nur entfernte Teilaufgabe wird wiederhergestellt. (Integrationstest; Akzeptanztest über den API-Treiber)
- [x] **K9** (P11) Gegeben „Entwicklung“ mit 20 Aufgaben mit je einer Teilaufgabe, wenn gleichzeitig 20 Ausgliederungen verschiedener Teilaufgaben, 20 Anlagen über `POST /api/aufgaben` und 20 Bewegungen auf „Entwicklung“ laufen, dann antwortet keine Anfrage mit 5xx, es gibt keinen Deadlock (1205), und die 40 neuen Nummern sind lückenlos und eindeutig. (Akzeptanztest gegen die echte Instanz)
- [x] **K10** (P13, P10) Gegeben die Migration, wenn die Schemaregel ADR-0049 und der Architekturtest R6 laufen, dann sind beide grün (`AufgabeAusgliederung` verweist nur per Primärschlüssel; `Ausgliedern` hängt von `Teilaufgaben`, `Aendern`, `Lesen` und dem Anlegeschritt ab, keine Rückkante); ein Mutant, der die Meldungen vor dem Commit sendet, macht K1 oder K2 rot; bei 400, 403, 404, 409 und 413 zählt der Meldeort keine Meldung; die Ereigniswerte tragen nur Kennungen, Zahlen und Text (Abtasttest ADR-0049 Festlegung 5), und das Protokoll nennt Kennungen, nie den Text (Markenwort im Text; Positivkontrolle: die Marke steht im gesendeten Körper). (Integrationstest; Architekturtest)

### Rückverweis auf die Quelle (F0029)

- [x] **K11** (P6, P12) Gegeben `entwicklung#3` „B“, ausgegliedert aus `entwicklung#1` „Login reparieren“, wenn `mi` `entwicklung#3` liest, dann nennt die Leseantwort `ausgegliedertAus` mit der Kennung von `entwicklung#1`, der Nummer `entwicklung#1` und dem Titel „Login reparieren“, und das Fenster zeigt „Ausgegliedert aus entwicklung#1 Login reparieren“ mit einem Verweis, der `entwicklung#1` öffnet; nach Umbenennen der Quelle in „Login absichern“ zeigt beides den neuen Titel. Gegeben eine Aufgabe, ausgegliedert aus „Gehalt prüfen“ (nur auf „Personal“), die zusätzlich auf „Entwicklung“ liegt (Testumgebung, bis I0129 den Weg bietet), wenn `mi` sie liest, dann fehlt `ausgegliedertAus`, die Antwort ist bis auf Kennung, Nummer und Titel byte-gleich zu der einer nie ausgegliederten Aufgabe, und das Fenster zeigt keinen Rückverweis; der Superadmin sieht ihn. Ein Titel der Quelle `<img src=x onerror=…>` steht als Text. (Integrationstest für den Lesewert; Browser für die Zeile)

### Teilaufgabe im Fenster ausgliedern (F0030)

- [x] **K12** (P12) Gegeben das Fenster von `entwicklung#1` an `#/board/entwicklung/aufgabe/<guid>` bei `mi` mit „A“, „B“, „C“ und langsamem Server, wenn `mi` im Zeilenmenü von „B“ „Als Aufgabe ausgliedern“ wählt (per Maus und ebenso per Tastatur), dann kommt keine Rückfrage, genau eine Anfrage geht an den Server, nach der Antwort ist „B“ fort, der Zähler zeigt „0/2“, der Fokus liegt auf der Zeile „C“, und der Hinweis „Als Aufgabe entwicklung#3 ausgegliedert.“ mit Verweis auf `entwicklung#3` und „Hinweis schließen“ wird als Status angesagt, ohne „Rückgängig“; ein zweites Ausgliedern ersetzt ihn; beim Ausgliedern der letzten Zeile liegt der Fokus auf der vorigen, ohne Zeile im Feld „Neue Teilaufgabe“, nie auf `BODY`; `jb` (eingeladen) und eine noch ausstehende Zeile haben den Eintrag nicht. (Browser mit verzögertem Server)
- [x] **K13** (P3, P12) Gegeben das Fenster von `entwicklung#1` bei `mi` mit „B“ in Stand 2, wenn der Superadmin den Text von „B“ in „B2“ ändert, bevor `mi` „B“ ausgliedert, dann wird nichts ausgegliedert, das Fenster zeigt ohne Rückfrage „B2“ und keine Konfliktwahl, und ein erneutes Ausgliedern legt `entwicklung#3` „B2“ an; verliert `mi` vorher das Recht, steht „Du darfst Teilaufgaben dieser Aufgabe nicht mehr ändern.“ an der Zeile, und „B“ bleibt; bei einem unbestätigten Ausgang (5xx, Netz, Frist) hält die Schreibreihe mit „Erneut versuchen“, und „Erneut versuchen“ legt höchstens eine Aufgabe an. (Browser, zwei Sitzungen)
- [x] **K14** (P10) Gegeben `sa` hat das Fenster von `entwicklung#1` offen und einen Text-Entwurf an „A“, wenn `mi` „B“ als Aufgabe ausgliedert, dann verschwindet „B“ bei `sa` ohne Neuladen, sein Entwurf bleibt Zeichen für Zeichen, und je Board ging genau eine Meldung `aufgabe.geaendert`. (Browser, zwei Sitzungen; Meldungen am Meldeort gezählt)

## Betroffene Verzeichnisstruktur

Schnitt nach ADR-0056, A00104, A00100:

- Logik: neue Komponente `Source/KanbanE.BL/Aufgaben/Ausgliedern/` (Interactor `TeilaufgabeAusgliedern`, Textbildung, Übernahme, Rückverweis-Schreiben); der Anlegeschritt im Topic `Aufgaben` neben `AufgabeAnlegen.cs`; der Entfernen-Schritt in `Source/KanbanE.BL/Aufgaben/Teilaufgaben/` (aus I0198); der Lesewert in `Source/KanbanE.BL/Aufgaben/Lesen/`.
- Migration: `Source/KanbanE.BL/Migrationen/<nächste freie Nummer>_aufgabe_ausgliederung.sql` (heute frühestens `0028`, Nummer zum Bauzeitpunkt über alle Zweige prüfen).
- Weg: `Source/KanbanE.Web/Aufgaben/Teilaufgabenausgliederungsendpunkt.cs` (+ Anfrageleser), `Aufgabenleseantwort.cs` um `ausgegliedertAus`.
- Oberfläche: `Source/KanbanE.Web/wwwroot/aufgabe-teilaufgaben.js` (+ `.css`) um Zeilenmenü, Aktion und Hinweis; der Rückverweis am Rahmen (`aufgabe-fenster.js` oder eigenes Modul).
- Tests: `Source/KanbanE.BL.IntegrationTests/Aufgaben/Ausgliedern/`; `Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/` und `Testfaelle/Oberflaeche/` samt Testsprache und Treibern; neue Testklassen in `Werkzeuge/Testauswahl/zuordnung.toml`.
- Wireframe: [D0011](../Dokumentation/Wireframes/D0011.dc.html), Abschnitt „Teilaufgaben“ — Zeilenmenü mit „Als Aufgabe ausgliedern“, Hinweis ohne „Rückgängig“, Zeile „Ausgegliedert aus …“ fehlen noch (gestalter vor dem Bau von F0029/F0030, Freigabe product-owner).
- Sicherheit: `Dokumentation/Sicherheit/Angriffsmatrix-I0229.md` (vor dem Bau).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (F0028: B0853–B0861, F0029: B0862–B0864, F0030: B0865–B0869); welche Bubbles es beim Bauen werden, entscheidet der entwickler.

1. **Teilaufgabe über die API ausgliedern** (F0028, Braucht I0198 auf `main` und F0015)
   - 1.1 Anlegeschritt herauslösen (B0853): `SqlTransaktion` + Anlageort + Titel + Personenkennungen → `AngelegteAufgabe`; `AufgabeAnlegen` unverändert im Verhalten
   - 1.2 Migration `AufgabeAusgliederung` (B0854)
   - 1.3 Titel und Beschreibung aus dem Text (B0855): `Teilaufgabentext` → `Ausgliederungstext`
   - 1.4 Anfrage lesen (B0856): Körper ≤ 1 KiB → `Ausgliederungsanfrage`
   - 1.5 Übernahme schreiben (B0857): Klasse, Labels, Beschreibung, Historie, `AufgabeAusgliederung`, `aufgabe.ausgegliedert`
   - 1.6 Interactor (B0858): Sperre → Prüfungen (a)–(g) → 1.1 → 1.5 → Entfernen-Schritt (I0198) → Commit → Meldungen
   - 1.7 Wiederherstellen weigert (B0859, gehört nach ADR-0056 zum Kern von #211)
   - 1.8 Endpunkt (B0860), 1.9 Testfälle K1–K10 (B0861)
2. **Rückverweis auf die Quelle** (F0029, Braucht F0028)
   - 2.1 Lesewert (B0862), 2.2 Zeile im Fenster (B0863), 2.3 Testfälle K11 (B0864)
3. **Teilaufgabe im Fenster ausgliedern** (F0030, Braucht F0028, F0016)
   - 3.1 Zeilenmenü (B0865), 3.2 Aktion in der Schreibreihe (B0866), 3.3 Hinweis (B0867), 3.4 Abweisungen und fremdes Ausgliedern (B0868), 3.5 Testfälle K12–K14 (B0869)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `AufgabeAnlegen.SpeichereAsync` (wird Schritt), die Prüfstelle von `Teilaufgabentransaktion` (Sperre, Sichtbarkeit vor Recht), der Entfernen-Schritt aus I0198, `AufgabeLesen`/`Aufgabenleseantwort`, das Teilaufgabenmodul `aufgabe-teilaufgaben.js` (Schreibreihe, Fokusziel, Hinweisort).

- `TeilaufgabeAusgliedern` (Interactor, Integration) — führt die Prüfungen und Schritte in einer Transaktion aus und meldet nach dem Commit.
  - `Task<Ausgliederungsergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung aufgabe, Teilaufgabenkennung teilaufgabe, Ausgliederungsanfrage anfrage, CancellationToken ct)`
- `Ausgliederungsanfrage` (DTO, immutable) — Zielboard-Slug, Stand, Spalte (optional).
- `Ausgliederungsergebnis` (geschlossene Ergebnisfamilie) — `Ausgegliedert(AngelegteAufgabe)`, `AufgabeNichtGefunden`, `BoardNichtGefunden`, `OhneBearbeitungsrecht`, `UnzulaessigeSpalte`, `TeilaufgabeNichtGefunden`, `Veraltet`, `TextUngueltig`.
- `Ausgliederungstext` (Operation, pur) — bildet Titel und optionale Beschreibung aus dem Teilaufgabentext.
  - `static Ausgliederungstext Aus(Teilaufgabentext text)`
- Anlegeschritt (Operation/Ressource, Name beim Bau) — schreibt eine Aufgabe in einer übergebenen Transaktion.
- `AusgliederungRepository` (Ressourcenzugriff) — schreibt die Zeile `AufgabeAusgliederung`; der Lesewert liegt in `Lesen` (eigener Lesezugriff, kein Typ aus `Ausgliedern`).

### Änderungen an bestehenden Klassen

- `AufgabeAnlegen`: ruft den Anlegeschritt mit eigener Transaktion.
- `AufgabeLesen`, `Aufgabenbild`, `Aufgabenleseantwort`: Rückverweis nur bei sichtbarer Quelle.
- Wiederherstellen aus I0198: weigert eine Zeile `teilaufgabe.entfernt` mit `neueAufgabeId`.
- `aufgabe-teilaufgaben.js`: Zeilenmenü, Aktion „ausgliedern“ in der Schreibreihe, Hinweis.

## Tests

Nach Skill `test-pyramide`: Unit für die Textbildung (pure Funktion, K6); Integration gegen SQL Server für Interactor, Anlegeschritt, Übernahme, Rückverweis, Atomarität (Haken), Wettlauf (Haken, nicht Threads) und Meldungszahl (K1–K3, K5, K8, K10, K11); Akzeptanz über den API-Treiber für Weg, Rechte, Grenzen und Sperrfolge (K1, K4, K5, K7–K9); Browser für Menü, Tastatur, Fokus, Hinweis, verzögerten Server und zweite Sitzung (K12–K14, K11 Zeile). Jeder neue Test war einmal rot; Abwesenheit (keine Aufgabe, keine Meldung, keine Historienzeile, kein Rückverweis) wird gezählt, mit Positivkontrolle.

## Abhängigkeiten

- Abhängig von: I0198 Teilaufgabe entfernen (Karte #211, rot, noch ohne Anforderung; Entfernen-Schritt mit `SqlTransaktion` und `neueAufgabeId`, Wiederherstellen nach ADR-0055) für F0028; R00051 (I0104 Teilaufgaben pflegen, F0015/F0016, gruen) für F0028 und F0030; F0004 (Fokusfalle, Esc) für F0029.
- Blockiert: —

## Offene Fragen

- **Director / planer #211**: nimmt I0198 den Entfernen-Schritt mit `SqlTransaktion` und optionaler `neueAufgabeId` und die Weigerung beim Wiederherstellen auf (ADR-0056 Festlegung 11)? Empfehlung: ja. Sonst baut F0028 sie selbst (B0859; Doppelbau-Risiko). Bis zur Antwort gilt die Empfehlung.
- **gestalter / product-owner**: Nummer im Hinweis und im Rückverweis als volle Anzeige („Als Aufgabe entwicklung#3 ausgegliedert.“, „Ausgegliedert aus entwicklung#1 Login reparieren“) statt „#<n>“? Empfehlung: ja, wie im Kopf des Fensters. Bis zur Antwort gilt die Empfehlung.
- **architekt**: Ziel des Rückverweises ist das Board, über dem das Fenster liegt (heute immer ein Board der Quelle)? Empfehlung: ja; I0129 ergänzt bei Bedarf einen Slug im Lesewert. Bis zur Antwort gilt die Empfehlung.
- **gestalter**: Eintrag „Als Aufgabe ausgliedern“ an einer Zeile, an der der Ausgliedernde selbst einen offenen Text-Entwurf hat? Empfehlung: nicht angeboten, bis der Entwurf endet (wie das Entfernen in I0198). Bis zur Antwort gilt die Empfehlung.
- **fachspezialist**: Glossareinträge „Teilaufgabe“ und „ausgliedern“.

## Manuelle Vorbereitungstätigkeiten

- Artboard D0011, Abschnitt „Teilaufgaben“, um das Zeilenmenü „Als Aufgabe ausgliedern“, den Hinweis ohne „Rückgängig“ und den Zustand „Rückverweis“ an der neuen Aufgabe ergänzen (gestalter) und freigeben (product-owner), bevor F0029 und F0030 gebaut werden.
- Angriffsmatrix-I0229 durch den security-reviewer vor dem Bau.

## Warum löst diese Anforderung das Problem? (Pflicht)

Der Betreiber sieht beim Arbeiten mit Agenten, dass eine Teilaufgabe oft eigene Arbeit ist — sie braucht Zuständige, eine eigene Spalte und Zeiten, die eine Zeile in der Liste nicht hat; heute müsste er eine Aufgabe von Hand anlegen, den Text abtippen und die Teilaufgabe streichen, und dazwischen steht dieselbe Arbeit doppelt oder halb. Wenn eine Handlung an der Teilaufgabe Anlegen und Entfernen in einer Transaktion erledigt, dann gibt es nie beides und nie nichts, der Text geht nicht verloren (Titel und Beschreibung, Historie der Quelle), und Klasse und Labels der Quelle ordnen die neue Aufgabe gleich richtig ein. Weil die neue Aufgabe per Primärschlüssel auf ihre Quelle verweist und die Historie der Quelle die neue Aufgabe nennt, bleibt der Zusammenhang in beide Richtungen lesbar, ohne eine Verweiszeile, die in der Liste wie eine Teilaufgabe zählen würde. Der Hebel liegt am Weg der Teilaufgabe und nicht an „Aufgabe anlegen“ oder an zwei Aufrufen der Oberfläche, weil nur dort die Version der Teilaufgabe, die Rechte an Quelle und Zielboard und die Atomarität an einer Stelle zusammenkommen.

## Missing-Docs

- Glossar: Teilaufgabe, ausgliedern.
- Kürzung an Codepunkten ohne getrenntes Ersatzpaar: im Projekt gibt es `Einzeilertext.Pruefe`, aber kein Vorbild für das Kürzen; Graphem-Cluster (z. B. Emoji mit Hautton) werden nach der PO-Regel an Codepunkten, nicht an Graphemen geschnitten.

## Notizen

**Verworfene Alternativen** (Optionen nach Skill `optionen-vor-entscheidung`, Schnitt der WBS):

- *Vier Features F-a bis F-d wie in der Architektur-Übergabe*: verworfen als Steuerungsebene — F-a (Anlegeschritt herauslösen, ohne Verhaltensänderung) und F-b (Migration, Lesewert) sind für sich nicht von außen prüfbar, der Rückverweis ist vor F-c nicht über die Anwendung herstellbar; sie stehen als erste Bubbles von F0028 bzw. als Lesefeature F0029.
- *Ein Feature für Weg und Fenster*: verworfen — 17 Bubbles in einem Slice; Weg und Fenster sind getrennt fertig und prüfbar wie bei I0104 (F0015/F0016).
- *Gewählt: eine Interaction I0229 mit drei Features*, F0028 nach dem Kern aus I0198, F0029 und F0030 danach parallel.
- *Zwei Aufrufe der Oberfläche*, *Feld `ausgliederung` an `POST /api/aufgaben`*, *Herkunft als Rückverweis*, *Verweiszeile an der Quelle*, *Rückgängig über „Aufgabe löschen“*: verworfen durch ADR-0056 und PO #234 (Zeilen 219–223).

**Gegenbeispiele (Drei Amigos, ohne Dialog nach Empfehlung):** genau 200 und 201 Codepunkte aufgenommen (K6); Ersatzpaar an der Schnittstelle aufgenommen (K6); Quelle ohne Klasse und Labels aufgenommen (K1); letzte Zeile ausgegliedert aufgenommen (K12); Wiederholung nach Erfolg aufgenommen (K3); Zielspalte eines fremden Boards aufgenommen (K5); Quelle unsichtbar aufgenommen (K11, über die Testumgebung); Teilaufgabe mit offenem Text-Entwurf des Ausgliedernden selbst — offene Frage an den gestalter mit dem Artboard (Empfehlung: Eintrag nur ohne offenen Entwurf an derselben Zeile, wie das Entfernen in I0198).

**Umfang** (`/planung zaehlen I0229`, gezählt, Richtwerte ungemessen): Teilaufgabe als Aufgabe ausgliedern (I0229) = 17 Bubbles: 11 Standard (~2h), 6 unklar (2–4h). Rest: 22h klar + 12–24h unklar · Richtwerte (ungemessen).
