---
id: R00096
status: Neu
datum: 2026-12-07
---

# R00096: Zuständige setzen — im Fenster, auf der Karte und über die API

## Beschreibung

Eine Aufgabe hat null bis 20 Zuständige: Personen der Instanz, Menschen mit oder ohne Anmeldung und Agenten. Wer auf mindestens einem Board der Aufgabe `bearbeiten` hat (und der Superadmin), macht im Aufgabenfenster eine Person zuständig und entfernt sie dort wieder; die Karte auf dem Board zeigt danach die neuen Zuständigen. Die Auswahl findet Personen über die Personensuche nach Kürzel oder Name (höchstens 20 Treffer), nie über die Liste aller Personen, und bietet stillgelegte Personen nicht an. Agenten tun dasselbe über je einen Weg zum Setzen und Entfernen einer einzelnen Person, mit Stand, Historie und einer Meldung je Board der Aufgabe.

Eine stillgelegte Person wird nie neu zuständig; war sie es schon vor dem Stilllegen, bleibt sie an der Aufgabe sichtbar, als stillgelegt gekennzeichnet, und lässt sich entfernen. Auch die letzte Zuständige lässt sich entfernen (ADR-0016: eine Aufgabe ohne Zuständige ist gültig). An der API steht das Kürzel, gespeichert und in der Historie verwiesen wird per Primärschlüssel der Person (Betreiber-Regel 2026-12-02, ADR-0049 Festlegung 2). Diese Anforderung deckt Karte #106 (I0106) ab.

Nicht Teil (Zielknoten in der WBS): Verlauf zeigen (I0113 — liest die neue Art `aufgabe.zustaendige`), Kürzelhilfe (I0162), Mehrfachauswahl (I0064), Schnelleingabe `@jb` (I0095), Kontextmenü der Karte (I0057), API-Key und `X-KanbanE-Wer` an diesen Wegen (I0031, I0032), Aufgaben ohne Board (I0128). Der Dialog „Neue Aufgabe“ (I0193) bleibt, wie er ist.

Zahlt ein auf: [Vision](R00000-vision.md) — Auftrag „Die Auswahl von Zuständigen sucht in den Personen, statt alle zu zeigen“, Zielbild 1 (Weboberfläche und REST-API gleichberechtigt), Zielbild 4 (unveränderliche Historie), Zielbild 7 (vollständig per Tastatur, barrierefrei), Leitplanke 3 (Gestaltung vor dem Bau freigegeben), 6 (Mensch und Agent gleichberechtigt), 7 (jede Aktion eine Transaktion), 8 (Mengengerüst) und 11 (nie Inhalte im Protokoll).

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md) und [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md)
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md), [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md), [Abgelöstes Kürzel](../Dokumentation/Domaenenwissen/D00056-abgeloestes-kuerzel.md), [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md) und [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md), [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md), [Stufe](../Dokumentation/Domaenenwissen/D00011-stufe.md) und [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md), [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md), [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md) und [Protokoll](../Dokumentation/Domaenenwissen/D00023-protokoll.md)

„Zuständige“ fehlt im Domänenwissen weiter (wie in R00009 und R00055 vermerkt).

## User Stories

„Eingerichtete Instanz“ wie in R00050: Superadmin `sa`, `mi` („Mira Imhof“) mit `bearbeiten` auf „Entwicklung“ und ohne Recht auf „Personal“, `jb` („Jonas Bauer“) auf „Entwicklung“ eingeladen. Dazu die Personen `entw` „Entwickler“ (Agent), `ck` „Clara Kentner“ (Mensch) und `vl` „Vincent Lohr“ (Mensch), angelegt über die Anwendung (I0133); stillgelegt wird über die Anwendung (I0134), Kürzel gewechselt ebenso (I0199). `entwicklung#1` „Login reparieren“ liegt auf „Entwicklung“ mit der Zuständigen `mi`; die zweite Platzierung auf „Personal“ und „Gehalt prüfen“ nur auf „Personal“ stellt die Testumgebung her (wie R00050). „300 Personen“ heißt: die genannten und so viele weitere, dass es 300 sind, außer `entw`, `ck` und `vl` keine mit „ent“ in Kürzel oder Name (Bestand über die Testumgebung wie R00055). „Stand“ ist die Zahl `version` der Aufgabe (R00043).

### US-1

**Zuständige über die API setzen und entfernen**

Als Agent der Software Factory, der mit der Sitzung von `mi` arbeitet, möchte ich einen anderen Agenten an einer Aufgabe zuständig machen und ihn wieder entfernen, sobald er fertig ist, damit auf dem Board sichtbar ist, wer gerade an der Aufgabe arbeitet.

**Szenario: Setzen, wiederholen, entfernen**
- **Gegeben** `entwicklung#1` in Stand 1 auf „Entwicklung“ und „Personal“, zuständig `mi`
- **Wenn** `mi` `entw` zuständig macht
- **Dann** hat die Aufgabe in Stand 2 die Zuständigen `mi` und `entw`, die Historie hat eine Zeile mit `mi` als Handelnder, und „Entwicklung“ und „Personal“ bekommen je eine Meldung
- **Und** derselbe Aufruf noch einmal ändert nichts; das Entfernen von `entw` führt zu Stand 3 mit nur `mi`

### US-2

**Nur wählbare Personen, Stillgelegte bleiben lesbar**

Als Superadmin `sa` möchte ich, dass niemand eine stillgelegte Person neu zuständig macht und dass eine Person, die ich stilllege, an ihren Aufgaben nicht still verschwindet, damit niemand Arbeit an jemanden vergibt, der nicht mehr da ist, und trotzdem jeder sieht, wer zuständig war.

**Szenario: Nicht wählbar**
- **Gegeben** `vl` ist stillgelegt, `xy` gibt es nicht
- **Wenn** `mi` `vl` oder `xy` an `entwicklung#1` zuständig machen will
- **Dann** wird jedes mit einem genauen Grund abgewiesen, und die Aufgabe bleibt in Stand 1 mit nur `mi`

**Szenario: Stillgelegt nach dem Setzen**
- **Gegeben** `entwicklung#1` hat die Zuständigen `mi` und `vl`
- **Wenn** der Superadmin `vl` stilllegt
- **Dann** nennt die Aufgabe `vl` weiter als Zuständige, gekennzeichnet als stillgelegt, und ihr Stand bleibt
- **Und** `mi` kann `vl` entfernen, danach aber nicht wieder zuständig machen

**Szenario: Die letzte Zuständige**
- **Gegeben** `entwicklung#1` hat nur `mi` als Zuständige
- **Wenn** `mi` sich selbst entfernt
- **Dann** hat die Aufgabe keine Zuständigen, und das Fenster zeigt „Niemand zuständig.“

### US-3

**Zuständige im Fenster finden und auf der Karte sehen**

Als Mitarbeiterin `mi` möchte ich beim Lesen einer Aufgabe im Fenster einen Namensteil tippen und die passende Person übernehmen, damit ich unter 300 Personen kein Kürzel nachschlagen muss und das Board sofort zeigt, wer die Aufgabe hat.

**Szenario: Treffer zu „ent“ und auf der Karte sehen**
- **Gegeben** 300 Personen, `vl` ist stillgelegt, und das Fenster von `entwicklung#1` über dem Board „Entwicklung“
- **Wenn** `mi` „ent“ in die Auswahl der Zuständigen tippt, „Entwickler“ übernimmt und das Fenster schließt
- **Dann** wurden „Entwickler · entw · Agent“ und „Clara Kentner · ck · Mensch“ angeboten und keine der übrigen Personen, „Entwickler“ steht im Abschnitt „Zuständige“, und die Karte `#1` trägt `mi` und `entw`, ohne dass das Board neu geladen wird

**Szenario: Schon zuständig**
- **Gegeben** das Fenster von `entwicklung#1` (zuständig `mi`)
- **Wenn** `mi` „mi“ tippt
- **Dann** steht „Mira Imhof“ mit dem Zusatz „schon zuständig“ in der Liste

**Szenario: Nur lesen**
- **Gegeben** `entwicklung#1` hat die Zuständigen `mi` und `entw`, `jb` ist auf „Entwicklung“ eingeladen
- **Wenn** `jb` das Fenster öffnet
- **Dann** sieht `jb` „Mira Imhof“ und „Entwickler“, aber keine Auswahl und kein „Entfernen“

### US-4

**Entfernen per Tastatur und fremde Änderungen**

Als Mitarbeiterin `mi` möchte ich eine Zuständige mit der Tastatur entfernen und sehen, wen andere inzwischen zuständig gemacht haben, damit die Zuständigen den Stand der Arbeit zeigen und nicht den von gestern.

**Szenario: Entfernen per Tastatur**
- **Gegeben** das Fenster von `entwicklung#1` mit `mi`, `entw` und `ck`
- **Wenn** `mi` `entw` per Tastatur entfernt
- **Dann** ist `entw` im Fenster und auf der Karte fort, und der Fokus steht sichtbar auf dem „Entfernen“ der in der Liste folgenden Zuständigen (gibt es keine, der vorigen)

**Szenario: Inzwischen stillgelegt**
- **Gegeben** das Fenster von `entwicklung#1` bietet `ck` an, der Superadmin hat `ck` gerade stillgelegt
- **Wenn** `mi` `ck` übernimmt
- **Dann** sagt eine Meldung am Feld, dass „Clara Kentner“ stillgelegt ist und nicht zuständig werden kann, und `ck` ist nicht zuständig

**Szenario: Fremde Änderung**
- **Gegeben** `mi` hat das Fenster von `entwicklung#1` offen und schreibt an der Beschreibung
- **Wenn** der Superadmin in einer zweiten Sitzung `ck` an derselben Aufgabe zuständig macht
- **Dann** zeigt das Fenster von `mi` auch `ck`, und ihr Entwurf bleibt Zeichen für Zeichen

## Funktionale Anforderungen

- Zwei Wege je Person: `PUT /api/aufgaben/{guid}/zustaendige/{kuerzel}` setzt, `DELETE` auf dieselbe Adresse entfernt (Elementwege nach ADR-0048, Entscheidung 3-A); beide wiederholbar, ein wiederholter Aufruf ändert nichts und antwortet 200; beide antworten mit der Leseantwort der Aufgabe; kein Körper, kein `version`, nur mit Sitzung.
- Reihenfolge der Prüfungen (A00099): Kürzelform vor Körper vor Datenbank → Aufgabe gesperrt lesen → sichtbar (sonst 404, byte-gleich für unbekannt und unsichtbar) → Recht (403) → Person auflösen → Regeln.
- Codes: `zustaendige.ungueltig` (Kürzelform, D00041: 1–8 Zeichen `a–z`, `0–9`; `MI` ist ungültig), `zustaendige.unbekannt` (keine Person mit diesem Kürzel, auch ein abgelöstes Kürzel — nicht umgeleitet), `zustaendige.stillgelegt` (nur beim Setzen einer noch nicht zuständigen Person), `zustaendige.zu-viele` (die 21. Person) — je 400; Körper mit Inhalt → 400 `anfrage.ungueltig`, zu großer Körper → 413 `anfrage.zu-gross` vor dem Puffern, zu langsamer → 408. Setzen einer schon zuständigen Person (auch einer inzwischen stillgelegten) und Entfernen einer nicht zuständigen antworten 200 ohne Änderung.
- Wählbar ist jede nicht stillgelegte Person der Instanz; ein Recht an der Person ist nicht nötig (Personen sind instanzweit, ADR-0044).
- Rechte, 401/403/404 und die Prüfung von `Origin` und `Sec-Fetch-Site` wie R00050: `bearbeiten` auf mindestens einem Board der Aufgabe oder Superadmin (8-A, PO #102); API-Key 403 bis I0031.
- Jede Änderung erhöht den Stand einmal und schreibt eine Zeile `aufgabe.zustaendige` in die Historie (Person per Primärschlüssel, im neuen Wert beim Setzen, im alten beim Entfernen; Handelnde per Primärschlüssel); nach dem Speichern genau eine Meldung `aufgabe.geaendert` je Board der Aufgabe; unverändert heißt kein Stand, keine Zeile, keine Meldung.
- Lesen nennt je Zuständige `{kuerzel, name, stillgelegt}`; `stillgelegt` ist neu und additiv.
- Im Fenster: Abschnitt „Zuständige“ mit den Zuständigen (Kürzel und Name; stillgelegte mit dem Zusatz „stillgelegt“ als Text); ohne Zuständige „Niemand zuständig.“ (auch ohne Recht). Darunter eine Auswahl mit der Personensuche wie im Dialog „Neue Aufgabe“ (Treffer „<Name> · <Kürzel> · <Art>“, höchstens 20, Statuszeile und Wortlaute der Suche aus R00055), jedoch je Wahl genau eine Person, die sofort gespeichert wird; das Feld leert sich danach. Schon zuständige Personen tragen in der Liste den Zusatz „schon zuständig“ und bleiben wählbar. Je Zuständige ein „Entfernen“ mit dem zugänglichen Namen „Entfernen: <Name>“, ohne Rückfrage. Ohne Recht entfallen Auswahl und „Entfernen“.
- Wortlaute (Vorschlag bis zur Freigabe des Abschnitts „Zuständige“ in D0011, dann gelten die freigegebenen): beim Senden als Status „Zuständige wird gesetzt …“ bzw. „Zuständige wird entfernt …“; bei Erfolg „„<Name>“ ist zuständig.“ bzw. „„<Name>“ ist nicht mehr zuständig.“; bei `zustaendige.stillgelegt` am Feld „<Name> ist stillgelegt und kann nicht zuständig werden.“; bei `zustaendige.unbekannt` „Diese Person gibt es unter diesem Kürzel nicht mehr.“; bei `zustaendige.zu-viele` „Höchstens 20 Zuständige.“; nach 5xx, Abbruch oder Frist mit abweichendem gelesenem Stand „Die Änderung der Zuständigen konnte nicht bestätigt werden.“, bei unlesbarem Nachlesen zusätzlich „Sie kann trotzdem gespeichert worden sein.“.
- Fokus: nach dem Setzen im Feld der Auswahl; nach dem Entfernen auf dem „Entfernen“ der in der Liste folgenden Zuständigen, gibt es keine folgende, auf dem der vorigen, gibt es keine mehr, im Feld der Auswahl.
- Nach `zustaendige.unbekannt`, `zustaendige.stillgelegt`, 403, 404, 5xx, Abbruch oder Frist liest das Fenster die Aufgabe nach; stimmt der gelesene Stand mit der Wahl, gilt sie als gespeichert. Eine Meldung zur eigenen Aufgabe überschreibt nie einen offenen Entwurf eines anderen Abschnitts und schließt keine offene Auswahl; das Fenster übernimmt den Stand aus jeder eigenen Antwort.
- Auf der Karte: die Zuständigen wie I0052 (Zeilenfolge PO #52); die eigene Sicht zeigt eine Änderung aus dem Fenster ohne Neuladen, andere Sichten über `aufgabe.geaendert` (I0070).
- Das Bauteil der Personenwahl bekommt einen Modus „einzeln“; der Dialog „Neue Aufgabe“ wählt weiter ins Kommafeld (R00055 unverändert).

## Nicht-funktionale Anforderungen

- Sicherheit: ein neuer schreibender Weg mit Fremdtext im Pfad und Namen von Personen als Fremdtext in Fenster, Trefferliste und Karte; vor dem Bau entsteht `Dokumentation/Sicherheit/Angriffsmatrix-I0106.md` (security-reviewer, Muster `Angriffsmatrix-I0110.md`): Reihenfolge Form/Sichtbarkeit/Recht ohne Orakel, Kürzel im Pfad genau einmal dekodiert, Groß-/Kleinschreibung und binärer Vergleich, 21. Person unter der Sperre, stillgelegt, Körper an Wegen ohne Körper, keine Namen im Protokoll.
- Datenmodell: Zuständige und Historie verweisen per Primärschlüssel auf die Person (ADR-0049); Kürzel nur an API und Oberfläche.
- Arbeit begrenzt: höchstens 20 Zuständige je Aufgabe, gezählt unter der Sperre der Aufgabe; ein Aufruf löst genau ein Kürzel auf; die Auswahl zeigt bei 300 Personen höchstens 20 Treffer (gezählt im DOM), nie die Personenliste; Lesen der Aufgabe kostet eine feste Zahl von Abfragen bei 0, 1 und 20 Zuständigen. Antwortzeiten (p95 unter 300 ms, Leitplanke 12) in der Lastmessung, nicht im Gate.
- Protokoll: je Änderung Aufgabe, Person per Id, Richtung und Stand, nie Name oder Kürzel (Leitplanke 11).
- Darstellung: per Tastatur vollständig bedienbar (Combobox nach WAI-ARIA wie R00055, Liste im Dialog selbst, nicht außerhalb von `showModal()`), Fokus bleibt im Fenster, hell, dunkel, 360 und 320 px ohne waagerechtes Scrollen, Text 4,5:1; Meldungen dem Feld zugeordnet und als Ansage; Prüfliste Oberfläche aus `AI-Team/entwickler.md`; Gestalt aus dem freigegebenen Abschnitt „Zuständige“ in D0011; Material 3 nur als Lesart.

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene; die endgültige nennt der entwickler im Bericht. Browser nur für den Hot Path (K4) und Browser-Eigenes (Tastatur, Fokus, Ansage, Sendesperre, Fremdtext). Alle Kriterien außer K6 sind heute rot: auf `karte/106` (5b578ee4) gibt es keinen Weg `…/zustaendige/{kuerzel}` (Suche nach `zustaendige/` in `Source/` ohne Treffer), kein `stillgelegt` in der Leseantwort (`Source/KanbanE.BL/Aufgaben/Lesen/` ohne Treffer), und das Fenster zeigt die Zuständigen nur lesend (`baueZustaendige` in `aufgabe-fenster.js`). K6 ist heute grün und muss es bleiben.

### Über die API (F0036)

- [ ] **K1** Gegeben `entwicklung#1` in Stand 1 auf „Entwicklung“ und „Personal“ mit der Zuständigen `mi`, wenn `mi` nacheinander `entw` setzt, `entw` noch einmal setzt, `ck` setzt, `entw` entfernt und `entw` noch einmal entfernt, dann antwortet jeder Aufruf 200 mit der Leseantwort, die Zuständigen sind nacheinander {`mi`, `entw`}, {`mi`, `entw`}, {`mi`, `entw`, `ck`}, {`mi`, `ck`}, {`mi`, `ck`} (je mit Name und `stillgelegt: false`), die Historie hat genau drei Zeilen `aufgabe.zustaendige` (zweimal gesetzt, einmal entfernt, je mit `personId`, ohne Kürzel, mit Benutzer und Person von `mi` per Primärschlüssel), und an „Entwicklung“ und „Personal“ gehen je drei Meldungen. Rechenbeispiel Stand: 1 → 2 (gesetzt) → 2 (wiederholt) → 3 (gesetzt) → 4 (entfernt) → 4 (wiederholt); drei Änderungen ergeben drei Zeilen und 3 × 2 = 6 Meldungen. (Integrationstest gegen SQL Server mit aufzeichnendem Verteiler; Akzeptanztest über den API-Treiber)
- [ ] **K2** Gegeben `entwicklung#1` in Stand 1, die stillgelegte `vl`, `jb` (eingeladen auf „Entwicklung“), „Gehalt prüfen“ nur auf „Personal“ und eine Kennung, die es nicht gibt, wenn `mi` an `entwicklung#1` einzeln `vl`, `xy`, `MI` und `abcdefghi` (9 Zeichen) setzen will, einen Körper `{"a":1}` mitschickt, `jb` `entw` setzen will und `mi` `entw` an „Gehalt prüfen“ und an der unbekannten Kennung setzen will, dann antwortet kanbanE 400 `zustaendige.stillgelegt` für `vl`, 400 `zustaendige.unbekannt` für `xy`, 400 `zustaendige.ungueltig` für `MI` und die 9 Zeichen, 400 `anfrage.ungueltig` für den Körper, 403 `recht.fehlt` für `jb` und 404 `aufgabe.nicht-gefunden` mit gleichem Körper, gleichen Köpfen (außer Datum) und gleicher Länge für die beiden letzten; in jedem Fall bleibt Stand 1, ohne Zeile und ohne Meldung; Positivkontrolle: der Superadmin setzt `entw` mit 200, und ein Kürzel aus 8 Zeichen, das es gibt, wird gesetzt. (Akzeptanztest über den API-Treiber; Unit für die Kürzelform)
- [ ] **K3** Gegeben `entwicklung#1` mit den Zuständigen `mi` und `vl` in Stand 2, wenn der Superadmin `vl` stilllegt, dann nennt die Leseantwort `vl` mit `stillgelegt: true` in unverändertem Stand 2, `vl` noch einmal setzen antwortet 200 ohne Änderung, `vl` entfernen gelingt (Stand 3), danach `vl` setzen → 400 `zustaendige.stillgelegt`, und `mi` entfernen gelingt als letzte (Stand 4, `zustaendige` ist `[]`); hat der Superadmin das Kürzel des Agenten `pk` in `pa` gewechselt, antwortet `pk` 400 `zustaendige.unbekannt` und `pa` 200; hat eine Aufgabe 20 Zuständige, antwortet die 21. Person 400 `zustaendige.zu-viele` ohne Änderung (Kontrollpaar: bei 19 gelingt die 20.). (Akzeptanztest über den API-Treiber; Integration für die 20er-Grenze unter der Sperre mit Haken zwischen Zählen und Einfügen)

### Im Fenster und auf der Karte (F0037)

- [ ] **K4** Gegeben 300 Personen, darunter die stillgelegte `vl` „Vincent Lohr“, und das Fenster von `entwicklung#1` (zuständig `mi`) bei `mi` über dem Board „Entwicklung“, wenn `mi` „ent“ in die Auswahl tippt und „Entwickler“ übernimmt, dann stehen vorher genau „Entwickler · entw · Agent“ und „Clara Kentner · ck · Mensch“ in der Liste (höchstens 20 Treffer im DOM, nie 300; „Vincent Lohr“ erscheint nicht), es geht genau eine Änderung an den Server, „Entwickler“ steht im Abschnitt „Zuständige“, die Karte `#1` trägt `mi` und `entw` ohne Neuladen des Boards, und nach Neuladen ebenso; tippt `mi` „mi“, steht „Mira Imhof“ mit „schon zuständig“; entfernt `mi` `entw` per Tastatur, ist es im Fenster und auf der Karte fort und der Fokus steht sichtbar auf dem „Entfernen“ von „Mira Imhof“; entfernt sie danach sich selbst, steht „Niemand zuständig.“ und der Fokus im Feld der Auswahl; `jb` sieht im Fenster derselben Aufgabe „Mira Imhof“ ohne Auswahl und ohne „Entfernen“; eine stillgelegte Zuständige steht mit „stillgelegt“ und lässt sich entfernen; ein Personenname `<img src=x onerror="window.__x=1">` steht als Text, `window.__x` bleibt ungesetzt. (Browser, Hot Path; DOM-Sicherheit)
- [ ] **K5** Gegeben das Fenster von `entwicklung#1` bei `mi` und ein Server, der 2 s braucht, wenn `mi` einen Treffer zweimal schnell hintereinander übernimmt, während des Sendens entfernen will oder das Fenster schließt, dann geht je Handlung genau eine Änderung an den Server, „Entfernen“ ist während des Sendens gesperrt, und eine späte Antwort nach dem Schließen zeigt nichts; hat der Superadmin `ck` inzwischen stillgelegt, steht beim Übernehmen von `ck` die Meldung zur Stilllegung am Feld (zugeordnet und als Ansage) und `ck` ist nicht zuständig; bei 5xx oder Abbruch liest das Fenster nach und zeigt den gelesenen Stand, abweichend von der Wahl mit „Die Änderung der Zuständigen konnte nicht bestätigt werden.“; macht der Superadmin in einer zweiten Sitzung `ck` zuständig, zeigt das Fenster von `mi` auch `ck`, ein offener Beschreibungsentwurf bleibt Zeichen für Zeichen, und eine folgende Änderung der Beschreibung von `mi` speichert ohne Konflikt. (Browser mit verzögertem Server, zwei Sitzungen)
- [ ] **K6** Gegeben 300 Personen und der Dialog „Neue Aufgabe“ auf „Entwicklung“ mit der Vorbelegung `mi`, wenn `mi` „, ent“ tippt, „Entwickler“ übernimmt und anlegt, dann stand „mi, entw“ im Feld und die neue Karte trägt `mi` und `entw` — alle Kriterien von R00055 bleiben grün. (Browser; bestehende Tests von I0193, heute grün)

## Betroffene Verzeichnisstruktur

Schnitt nach ADR-0048, ADR-0049, A00052, A00098, A00099, A00100:

- Topic `Aufgaben`: `Source/KanbanE.BL/Aufgaben/` (neuer Themenordner für Zuständige an der Aufgabe: Prüfen, Schreiben, Interactor `AufgabeZustaendigeAendern`), `Source/KanbanE.BL/Aufgaben/Lesen/` (`stillgelegt` je Zuständige); Historienzeile über `Ereignisse` (A00026); Kürzelauflösung über das Topic Personen (`LoeseKuerzelAufAsync`).
- Host: `Source/KanbanE.Web/Aufgaben/` (Wege der Zuständigen nach Muster `Aufgabensignalendpunkt`).
- Oberfläche: `personen-auswahl.js` (Modus „einzeln“), neues Modul `Source/KanbanE.Web/wwwroot/aufgabe-zustaendige.js` (+ `.css`) am Rahmen, `aufgabe-fenster.js` (Anmeldung des Moduls statt `baueZustaendige`), Eintrag in `index.html`.
- Tests: `Source/KanbanE.BL.Tests/Aufgaben/`, `Source/KanbanE.BL.IntegrationTests/Aufgaben/`, `Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/` und `Testfaelle/Oberflaeche/` samt Testsprache und Treibern.
- Wireframe: [D0011](../Dokumentation/Wireframes/D0011.dc.html), Abschnitt „Zuständige“ — fehlt noch (gestalter, Freigabe product-owner), vor dem Bau von F0037.
- Sicherheit: `Dokumentation/Sicherheit/Angriffsmatrix-I0106.md` — fehlt noch (security-reviewer), vor dem Bau.

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (F0036: B0937–B0943, F0037: B0944–B0948); welche Bubbles es beim Bauen werden, entscheidet der entwickler. F0036 ist ohne Artboard baubar.

1. **Zuständige über die API** (F0036)
   - 1.1 Kürzel prüfen und auflösen (B0937); Schreiben mit Stand und 20er-Grenze (B0938); Historienzeile (B0939)
   - 1.2 Interactor Setzen/Entfernen mit Meldung je Board (B0940)
   - 1.3 Leseantwort um `stillgelegt` (B0941, parallel zu 1.1/1.2 baubar); Wege (B0942); Testfälle K1–K3 (B0943)
2. **Zuständige im Fenster und auf der Karte** (F0037)
   - 2.1 Bauteil im Modus „einzeln“ (B0944, parallel zu F0036 baubar); Abschnitt lesend (B0945)
   - 2.2 Setzen und Entfernen im Fenster (B0946); Karte und fremde Änderung (B0947); Testfälle K4–K6 (B0948)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** zwei neue Wege `PUT`/`DELETE /api/aufgaben/{guid}/zustaendige/{kuerzel}`; `GET /api/aufgaben/{guid}` (Leseantwort); `GET /api/personen-suche` (unverändert); der Rahmen `aufgabe-fenster.js`; `kanbanE.personenAuswahl.binde`.

- `AufgabeZustaendigeAendern.AusfuehrenAsync(AngemeldeterBenutzer, Aufgabenkennung, string kuerzel, Zustaendigenrichtung, ct)` (Integration) — Ausgänge `ZustaendigeGeaendert`, `ZustaendigeUnveraendert`, `KuerzelUngueltig`, `PersonUnbekannt`, `PersonStillgelegt`, `ZuVieleZustaendige`, `NichtGefunden`, `OhneBearbeitungsrecht` (A00099).
- `AufgabenRepository` (Ressource) — Zuständige einfügen bzw. löschen samt Stand, Grenze unter Sperre.
- `Zustaendiger` (DTO) um `Stillgelegt` erweitert.

### Änderungen an bestehenden Klassen

- `EreignisRepository`: neue Art `aufgabe.zustaendige`.
- Lese-Repository der Aufgabe: `p.StillgelegtAm` lesen.
- `personen-auswahl.js`: Modus „einzeln“ mit `beiWahl(person)` und Kennzeichnung „schon zuständig“; Kommafeld-Modus unverändert.

## Tests

Nach Skill `test-pyramide`: Unit für die Kürzelform; Integration gegen SQL Server für Auflösung (stillgelegt, abgelöst), Schreiben mit Stand und 20er-Grenze (Haken zwischen Zählen und Einfügen), Historienzeile (Abtastung aller Arten ohne Kürzel), Interactor mit aufzeichnendem Verteiler und Protokoll, Leseantwort mit Zähler an den Lesestellen; Akzeptanz über den API-Treiber für K1–K3; Browser für K4 (Hot Path, Zählung der Treffer im DOM), K5 (Sendesperre, Fehler, zweite Sitzung) und K6 (Bestand von I0193).

## Abhängigkeiten

- Abhängig von: R00042 (I0099, Fenster und Leseweg), R00043 (I0102/I0103: Stand, Meldung je Board, `darfBearbeiten`, Fokusfalle und Esc-Rangfolge), R00044 (I0196, Verweise per Primärschlüssel), R00055 (I0193, Bauteil der Personenwahl), I0191 (Personensuche), I0133 (Person anlegen), I0134 (Stilllegen), I0199 (Kürzelwechsel) — alle grün.
- Blockiert: I0113 Verlauf (zeigt `aufgabe.zustaendige`), I0095 Schnelleingabe `@jb`, I0057 Kontextmenü der Karte, I0064 Mehrfachauswahl.

## Offene Fragen

Bis zur Antwort gilt jeweils die Empfehlung (WBS „Offene Fragen“).

- **product-owner**: Kennzeichnet die Trefferliste Personen, die schon zuständig sind? Empfehlung: ja, Zusatz „schon zuständig“, Wahl bleibt möglich und ändert nichts.
- **product-owner**: Ist die letzte Zuständige entfernbar? Empfehlung: ja, ohne Rückfrage (ADR-0016).
- **product-owner** (mit dem Artboard): Wortlaute der Meldungen und Status (Vorschläge unter „Funktionale Anforderungen“).
- **security-reviewer**: `MI` im Pfad — die Architektur nennt es „unbekannt“, diese Anforderung nach der Kürzelregel `zustaendige.ungueltig`. Empfehlung: ungültig (Form vor Datenbank, kein Datenbankzugriff für unmögliche Kürzel).
- **fachspezialist**: Glossareintrag „Zuständige“ (Person an einer Aufgabe, höchstens 20, stillgelegt sichtbar).

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute lassen sich Zuständige nur beim Anlegen einer Aufgabe festlegen; danach zeigt das Fenster sie nur lesend, und ein Agent, der eine Aufgabe an einen anderen Agenten weitergibt, hat keinen Weg dafür. Wenn Mensch und Agent über je einen Weg eine Person setzen und entfernen können, dann zeigt die Karte auf dem Board jederzeit, wer an der Aufgabe arbeitet. Weil jeder Weg nur eine Person ändert und unter der Sperre der Aufgabe wirkt, überschreiben zwei Agenten einander nicht. Weil die Auswahl über die Personensuche geht (höchstens 20 Treffer), bleibt sie bei 300 Personen bedienbar. Weil Zuständige per Primärschlüssel gespeichert und stillgelegte gekennzeichnet bleiben, verschwindet beim Stilllegen oder Kürzelwechsel niemand still von einer Aufgabe, und die Historie bleibt lesbar.

## Missing-Docs

- Glossar: Zuständige.
- Bauteil der Personenwahl mit zwei Modi (Kommafeld, einzeln): kein Vorbild im Projekt.

## Notizen

**Verworfene Alternativen** (Optionen nach Skill `optionen-vor-entscheidung`, aus 106-architekt-1):

- *Liste `zustaendige` im `PATCH`*: verworfen — zwei Schreiber überschreiben einander; die Version schützt nur den Menschen (ADR-0048 3-A).
- *Sammelweg `PUT …/zustaendige` mit der ganzen Menge*: verworfen — wie oben, dazu ein dritter Wegtyp.
- *Personenliste statt Suche in der Auswahl*: verworfen — Auftrag und Leitplanke 8 (300 Personen).

**Gegenbeispiele (Drei Amigos, ohne Dialog nach Empfehlung):** 8 Zeichen (Grenze der Kürzelform) als Positivkontrolle aufgenommen (K2); stillgelegte Person schon zuständig und erneut gesetzt → 200 ohne Änderung aufgenommen (K3); abgelöstes Kürzel aufgenommen (K3); Entfernen einer nie zuständigen Person → 200 ohne Änderung (Funktionale Anforderungen, B0938), kein eigenes Kriterium; gleichzeitiges Setzen der 20. Person durch zwei Agenten aufgenommen als Integration mit Haken (B0938, K3); Person zwischen Suche und Wahl stillgelegt aufgenommen (K5).
