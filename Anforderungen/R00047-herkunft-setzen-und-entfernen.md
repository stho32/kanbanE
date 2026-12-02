---
id: R00047
status: Neu
datum: 2026-12-02
---

# R00047: Herkunft setzen und entfernen — im Fenster mit „Rückgängig“ und über die API

## Beschreibung

Eine Aufgabe nennt, woher sie stammt: als Herkunft `kd:I0007` aus dem Kürzel einer registrierten Anwendung und einem Verweis, den kanbanE nie auflöst (Auftrag „Anwendungen“). Wer auf mindestens einem Board der Aufgabe `bearbeiten` hat (und der Superadmin), setzt und entfernt Herkünfte im Aufgabenfenster; eine Entfernung lässt sich über den Hinweis „Rückgängig“ zurückholen (Auftrag „Inhalt“). Agenten tun dasselbe über je einen Weg zum Setzen und Entfernen einer einzelnen Herkunft, mit Stand, Historie und einer Meldung je Board der Aufgabe.

Gespeichert wird der Verweis auf die Anwendung per Primärschlüssel, nicht per Kürzel (Betreiber-Regel 2026-12-02, ADR-0049): die Aufgabe zeigt immer das heutige Kürzel. Ein Kürzel, das nicht im Register steht, und eine Herkunft ohne Kürzel werden abgewiesen (Antworten des Betreibers zu F27 und F32, 2026-11-28). Diese Anforderung deckt Karte #108 (I0108) ab.

Nicht Teil (Zielknoten in der WBS): Herkunft auf der Karte (I0052), Filter `origin:` (I0066), Herkunft per Schnelleingabe beim Anlegen (I0095), Duplizieren (I0097), Verlauf zeigen (I0113), Änderungen live in anderen offenen Sichten (I0070), API-Key und `X-KanbanE-Wer` an diesen Wegen (I0031, I0032), Kürzel einer Anwendung ändern mit Folgenwarnung (#202), Bindung eines Boards an Anwendungen (I0078 — wird nicht gebraucht, geprüft wird nur das Register), Aufgaben ohne Board (I0128).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (Weboberfläche und REST-API gleichberechtigt), Zielbild 4 (unveränderliche Historie), Zielbild 7 (vollständig per Tastatur, barrierefrei), Leitplanke 3 (Gestaltung vor dem Bau freigegeben), 6 (Mensch und Agent gleichberechtigt), 7 (jede Aktion eine Transaktion) und 11 (nie Inhalte von Aufgaben im Protokoll).

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md) und [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md), [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md), [Stufe](../Dokumentation/Domaenenwissen/D00011-stufe.md) und [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md) und [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md) und [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md) und [Protokoll](../Dokumentation/Domaenenwissen/D00023-protokoll.md)

„Herkunft“ und „Anwendung“ haben noch keinen Glossareintrag; „Herkunft“ ist nicht die [Herkunftsbescheinigung](../Dokumentation/Domaenenwissen/D00051-herkunftsbescheinigung.md) eines Release (Offene Fragen).

## User Stories

„Eingerichtete Instanz“ wie in R00042 und R00045: Superadmin `sa`, `mi` („Mira Imhof“) mit `bearbeiten` auf „Entwicklung“ und ohne Recht auf „Personal“, `jb` („Jonas Bauer“) auf „Entwicklung“ eingeladen. Im Register stehen `kd` „kanbanD“ und `gw` „gitreviewA“ (I0024, über die Anwendung). `entwicklung#1` „Login reparieren“ liegt auf „Entwicklung“ ohne Herkunft; die zweite Platzierung auf „Personal“ und „Gehalt prüfen“ nur auf „Personal“ stellt die Testumgebung her, bis I0129 den Weg über die Anwendung bietet. „Stand“ ist die Zahl `version` der Aufgabe (R00043).

### US-1

**Herkunft über die API setzen und entfernen**

Als Agent der Software Factory, der mit der Sitzung von `mi` arbeitet, möchte ich an einer Aufgabe die Anforderung nennen, aus der sie entstanden ist, und eine falsche Herkunft wieder entfernen, damit jeder Mensch und jeder Agent von der Karte zur Planung zurückfindet.

**Szenario: Setzen, wiederholen, entfernen**
- **Gegeben** `entwicklung#1` in Stand 1 auf „Entwicklung“ und „Personal“
- **Wenn** `mi` die Herkunft `kd:I0007` setzt
- **Dann** nennt die Aufgabe `kd:I0007` in Stand 2, die Historie hat eine Zeile mit `mi`, und „Entwicklung“ und „Personal“ bekommen je eine Meldung
- **Und** derselbe Aufruf noch einmal ändert nichts; das Entfernen von `kd:I0007` führt zu Stand 3 ohne Herkunft

### US-2

**Nur registrierte Anwendungen, nie still verloren**

Als Superadmin `sa` möchte ich, dass eine Herkunft nur auf eine registrierte Anwendung zeigen kann und eine Anwendung, auf die Herkünfte zeigen, nicht verschwindet, damit kein Verweis ins Leere zeigt.

**Szenario: Unbekanntes Kürzel und fehlendes Kürzel**
- **Gegeben** `xx` steht nicht im Register
- **Wenn** `mi` die Herkunft `xx:I0007` oder `I0007` setzen will
- **Dann** wird jede mit einem genauen Grund abgewiesen, und die Aufgabe bleibt in Stand 1 ohne Herkunft

**Szenario: Anwendung in Gebrauch**
- **Gegeben** `kd` ist Herkunft von `entwicklung#1`
- **Wenn** der Superadmin `kd` aus dem Register entfernen will
- **Dann** wird das abgewiesen mit der Zahl der Aufgaben, die `kd` nennen, und `kd` bleibt im Register

### US-3

**Herkunft im Fenster hinzufügen**

Als Mitarbeiterin `mi` möchte ich im Fenster einer Aufgabe eine registrierte Anwendung wählen und den Verweis eintippen, damit ich die Herkunft beim Lesen der Aufgabe nachtragen kann.

**Szenario: Hinzufügen**
- **Gegeben** das Fenster von `entwicklung#1` ohne Herkunft
- **Wenn** `mi` `kd` wählt, `I0007` eingibt und Enter drückt
- **Dann** steht `kd:I0007` als Text im Abschnitt „Herkunft“, und nach Neuladen ebenso

**Szenario: Verweis mit Leerzeichen**
- **Gegeben** das Fenster von `entwicklung#1`
- **Wenn** `mi` `kd` wählt, `I 0007` eingibt und Enter drückt
- **Dann** bleibt `I 0007` mit einer Meldung im Feld stehen, und nichts wird gesendet

**Szenario: Nur lesen**
- **Gegeben** `entwicklung#1` hat die Herkunft `kd:I0007`, `jb` ist auf „Entwicklung“ eingeladen
- **Wenn** `jb` das Fenster öffnet
- **Dann** sieht `jb` `kd:I0007`, aber kein Bedienelement zum Hinzufügen oder Entfernen

### US-4

**Entfernen mit „Rückgängig“**

Als Mitarbeiterin `mi` möchte ich eine Herkunft mit einem Tastendruck entfernen und ein Versehen sofort zurücknehmen können, ohne nachzufragen, damit Aufräumen schnell geht und nichts verloren ist.

**Szenario: Entfernen und zurückholen**
- **Gegeben** das Fenster von `entwicklung#1` mit den Herkünften `kd:I0007` und `kd:R00014`
- **Wenn** `mi` `kd:I0007` entfernt
- **Dann** ist `kd:I0007` fort, und der Hinweis „Herkunft kd:I0007 entfernt.“ bietet „Rückgängig“ an
- **Und** wählt `mi` „Rückgängig“, steht `kd:I0007` wieder vor `kd:R00014`

**Szenario: Hinweis wartet**
- **Gegeben** der Hinweis zu `kd:I0007` steht
- **Wenn** eine Minute vergeht, ohne dass `mi` etwas tut
- **Dann** steht der Hinweis noch; er geht, wenn `mi` ihn schließt, eine weitere Herkunft entfernt oder das Fenster schließt

**Szenario: Fremde Änderung**
- **Gegeben** `mi` tippt einen Verweis ein
- **Wenn** der Superadmin in einer zweiten Sitzung `gw:9` an derselben Aufgabe setzt
- **Dann** zeigt das Fenster von `mi` auch `gw:9`, und ihr Entwurf bleibt Zeichen für Zeichen

## Funktionale Anforderungen

- Zwei Wege je Herkunft: `PUT /api/aufgaben/{guid}/herkunft/{kürzel}:{verweis}` setzt, `DELETE` auf dieselbe Adresse entfernt (Elementwege nach ADR-0048, Entscheidung 3-A); beide sind wiederholbar, ein wiederholter Aufruf ändert nichts und antwortet 200; beide antworten mit der Leseantwort der Aufgabe.
- Form: das Kürzel steht vor dem ersten Doppelpunkt und folgt der Kürzelregel des Registers (I0024), der Verweis danach ist 1–100 Codepunkte lang, ohne Leerraum, Steuer- und Formatzeichen; Kürzel und Verweis werden binär verglichen (`I0007` und `i0007` sind zwei Herkünfte).
- Codes: `herkunft.ungueltig` (Form, auch ohne Kürzel), `herkunft.anwendung-unbekannt` (Kürzel nicht im Register), `herkunft.zu-viele` (mehr als 20 Herkünfte an einer Aufgabe); Körper mit Inhalt → 400 `anfrage.ungueltig`.
- Die Herkunft verweist per Primärschlüssel auf die Anwendung; Lesen nennt `herkunft` als Liste `{anwendung, verweis}` mit dem heutigen Kürzel, sortiert nach Kürzel, dann Verweis.
- Rechte, 401/403/404 und die Prüfung von `Origin` und `Sec-Fetch-Site` (A00027) wie R00043: `bearbeiten` auf mindestens einem Board der Aufgabe oder Superadmin; unsichtbar und unbekannt bekommen dieselbe 404; API-Key 403 bis I0031.
- Jede Änderung erhöht den Stand einmal und schreibt eine Zeile `aufgabe.herkunft` in die Historie (Anwendung per Primärschlüssel und Verweis, Person per Primärschlüssel); nach dem Speichern genau eine Meldung `aufgabe.geaendert` je Board der Aufgabe; unverändert heißt kein Stand, keine Zeile, keine Meldung.
- Eine Anwendung, die Herkunft mindestens einer Aufgabe ist, lässt sich nicht aus dem Register entfernen: 409 `anwendung.verwendet` mit der Zahl der Aufgaben; Herkünfte werden nie mitgelöscht; die Einstellungen zeigen in der Zeile des Eintrags „Anwendung in Gebrauch“ und „<n> Aufgabe verwendet <name> als Herkunft. Entferne zuerst diese Herkunftsverweise.“ (Plural „<n> Aufgaben verwenden …“); der Eintrag bleibt, der Fokus kehrt auf sein „Entfernen“ zurück.
- Im Fenster: Abschnitt „Herkunft“ mit den Herkünften als Text (nie als Link), Hinzufügen über die Wahl einer registrierten Anwendung und einen Verweis (Enter oder „Hinzufügen“, Esc verwirft den Entwurf, ohne das Fenster zu schließen), Entfernen je Eintrag ohne Rückfrage; ohne Recht keine Bedienelemente. Ohne Recht zeigt der Abschnitt nur die Einträge als Text und bei keiner Herkunft „Keine Herkunft“.
- Hinweis „Rückgängig“: nach einer Entfernung erscheint im Fenster genau ein Hinweis „Herkunft <kürzel>:<verweis> entfernt.“ mit der Aktion „Rückgängig“, die dieselbe Herkunft wieder setzt; er hat keine Ablaufzeit und geht, wenn der Benutzer ihn schließt (✕ „Hinweis schließen“ oder Esc im Hinweis), eine weitere Herkunft entfernt (der neue ersetzt ihn) oder das Fenster schließt; er wird als Status angesagt, ohne den Fokus zu nehmen, und ist per Tab im Fenster erreichbar; nach „Rückgängig“ steht als Status „Herkunft wiederhergestellt.“.
- Fokus: nach dem Entfernen auf „Entfernen“ des nächsten Eintrags, beim letzten auf „Herkunft hinzufügen“; nach „Rückgängig“ auf dem zurückgeholten Eintrag; nach dem Hinzufügen im leeren Verweisfeld.
- Eine Meldung zur eigenen Aufgabe überschreibt nie einen offenen Verweis-Entwurf und nimmt keinen stehenden Hinweis weg; das Fenster übernimmt den Stand aus jeder eigenen Antwort.

## Nicht-funktionale Anforderungen

- Sicherheit: ein neuer schreibender Weg mit Fremdtext im Pfad und eine neue Fremdtext-Senke im Fenster; vor dem Bau entsteht `Dokumentation/Sicherheit/Angriffsmatrix-I0108.md` (security-reviewer) mit G3–G6, G8, G10, G11 aus ADR-0048 auf diese Wege übertragen, dazu Kodierung des Elements (`%2F`, `%3F`, `%23`, `%25`, doppelt kodiert) und Körper an einem Weg ohne Körper.
- Datenmodell: jeder neue Verweis zeigt auf einen Primärschlüssel (Betreiber-Regel 2026-12-02, ADR-0049); die Schemaregel aus I0196 bleibt grün.
- Arbeit begrenzt: höchstens 20 Herkünfte je Aufgabe, je höchstens 100 Codepunkte; das Lesen kostet eine feste Zahl von Abfragen bei 0, 1 und 20 Herkünften; Meldungen werden am Meldeort gezählt. Antwortzeiten (p95 unter 300 ms, Leitplanke 12) in der Lastmessung, nicht im Gate.
- Protokoll: je Änderung Aufgabe, Anwendung per Id, Richtung, Stand und Länge des Verweises, nie der Verweis (Leitplanke 11).
- Darstellung: per Tastatur vollständig bedienbar, Fokus bleibt im Fenster, hell, dunkel, 360 und 320 px ohne waagerechtes Scrollen; Meldungen je Feld zugeordnet und als Ansage; Prüfliste Oberfläche aus `AI-Team/entwickler.md` (Senden, Fokus, Fehlermeldungen, veraltete Antworten); Wortlaute und Gestalt wörtlich aus dem freigegebenen Abschnitt „Herkunft“ in D0011 und der Meldung „in Gebrauch“ in D0004 (PO #108, Protokollzeile „Artboard D0011 Abschnitt „Herkunft““); Material 3 nur als Lesart.

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene; die endgültige nennt der entwickler im Bericht. Browser nur für den Hot Path (K4) und Browser-Eigenes (Tastatur, Fokus, Ansage, Sendesperre, Fremdtext). Alle Kriterien sind heute rot: auf `karte/108` (von `main` 0554f54) gibt es keine Herkunftswege, keine Tabelle `AufgabeHerkunft`, kein Feld `herkunft` in der Leseantwort und keinen Abschnitt „Herkunft“ (geprüft: `Source/KanbanE.Web/Aufgaben/` hat nur Anlegen und Lesen; die Migrationen auf `main` enden bei `0016`; D0011 zeigt nur die Platzhalterfläche „Felder · Herkunft · Signale“).

### Über die API (F0007)

- [x] **K1** Gegeben `entwicklung#1` in Stand 1 auf „Entwicklung“ und „Personal“ und das Register mit `kd`, wenn `mi` nacheinander `kd:I0007` setzt, `kd:I0007` noch einmal setzt, `kd:R00014` setzt, `kd:I0007` entfernt und `kd:I0007` noch einmal entfernt, dann antwortet jeder Aufruf 200 mit der Leseantwort, `herkunft` ist nacheinander `[kd:I0007]`, `[kd:I0007]`, `[kd:I0007, kd:R00014]`, `[kd:R00014]`, `[kd:R00014]`, die Historie hat genau drei Zeilen `aufgabe.herkunft` (zweimal gesetzt, einmal entfernt, je mit `anwendungId` und Verweis, ohne Kürzel, mit Benutzer und Person von `mi` per Primärschlüssel), und an „Entwicklung“ und „Personal“ gehen je drei Meldungen. Rechenbeispiel Stand: 1 → 2 (gesetzt) → 2 (wiederholt) → 3 (gesetzt) → 4 (entfernt) → 4 (wiederholt); drei Änderungen ergeben drei Zeilen und 3 × 2 = 6 Meldungen. (Integrationstest gegen SQL Server mit aufzeichnendem Verteiler; Akzeptanztest über den API-Treiber)
- [x] **K2** Gegeben `entwicklung#1` in Stand 1, wenn `mi` einzeln `xx:I0007`, `I0007`, `:I0007`, `kd:`, `kd:I 0007`, `KD:I0007`, einen Verweis aus 101 Codepunkten, einen mit U+202E und — bei schon 20 Herkünften — eine 21. setzen will, dann ist jede Antwort 400, `xx:I0007` mit `herkunft.anwendung-unbekannt`, die 21. mit `herkunft.zu-viele`, alle übrigen mit `herkunft.ungueltig`; in jedem Fall bleibt der Stand, keine Zeile, keine Meldung; Positivkontrolle: `kd:a:b` (Verweis `a:b`), `kd:a%2Fb` (Verweis `a/b`), `kd:%2541` (Verweis `%41`, nicht `A`) und ein Verweis aus 100 × „😀“ → 200. (Akzeptanztest über den API-Treiber mit rohem Pfad; Unit für die Prüfregel)
- [x] **K3** Gegeben `kd:I0007` an `entwicklung#1`, `jb` (eingeladen auf „Entwicklung“), „Gehalt prüfen“ nur auf „Personal“ und eine Kennung, die es nicht gibt, wenn sie Herkunft setzen sollen und der Superadmin `kd` aus dem Register entfernen will, dann bekommt `jb` 403 `recht.fehlt`, `mi` an „Gehalt prüfen“ und an der unbekannten Kennung je 404 `aufgabe.nicht-gefunden` mit gleichem Körper, gleichen Köpfen (außer Datum) und gleicher Länge, der Superadmin beim Setzen 200, beim Entfernen von `kd` 409 `anwendung.verwendet` mit `aufgaben: 1`, `kd` bleibt im Register; nach dem Entfernen der Herkunft gelingt das Entfernen von `kd` (204); das Protokoll nennt Aufgabe, Anwendung per Id und Länge, aber nie den Verweis (Markenwort im Verweis; Positivkontrolle: die Marke steht im gesendeten Pfad). (Akzeptanztest über den API-Treiber; Integration für das Protokoll)

### Im Fenster (F0008)

- [x] **K4** Gegeben das Fenster von `entwicklung#1` ohne Herkunft bei `mi`, wenn `mi` „Herkunft hinzufügen“ wählt, `kd` wählt, `I0007` eingibt und Enter drückt, dann geht genau eine Änderung an den Server, `kd:I0007` steht als Text (kein Link) im Abschnitt „Herkunft“, das Verweisfeld ist leer mit dem Fokus darin, und nach Neuladen steht `kd:I0007` ebenso; mit `I 0007` bleibt die Eingabe mit Meldung (zugeordnet und als Ansage) stehen, ohne dass gesendet wird; `jb` sieht im Fenster derselben Aufgabe `kd:I0007` ohne Bedienelement; ein über die API gesetzter Verweis `<img src=x onerror="window.__x=1">` steht als Text, `window.__x` bleibt ungesetzt. (Browser, Hot Path; DOM-Sicherheit)
- [x] **K5** Gegeben das Fenster von `entwicklung#1` mit `kd:I0007` und `kd:R00014`, wenn `mi` per Tastatur „Entfernen“ an `kd:I0007` auslöst, dann geht genau eine Entfernung an den Server, `kd:I0007` ist fort, der Fokus steht sichtbar auf „Entfernen“ an `kd:R00014`, der Hinweis „Herkunft kd:I0007 entfernt.“ mit „Rückgängig“ wird als Status angesagt und steht nach 60 s gestellter Zeit noch; Tab erreicht „Rückgängig“ im Fenster, Enter darauf setzt `kd:I0007` wieder (genau eine Änderung), sie steht vor `kd:R00014`, der Fokus auf ihr, der Hinweis ist fort; Esc mit Fokus im Hinweis schließt nur den Hinweis, das Fenster bleibt offen; ein zweites Entfernen ersetzt den Hinweis; nach dem Entfernen der letzten Herkunft steht der Fokus auf „Herkunft hinzufügen“. (Browser mit gestellter Uhr; Tastatur und Ansage)
- [x] **K6** Gegeben das Fenster von `entwicklung#1` bei `mi` und ein Server, der 2 s braucht, wenn `mi` zweimal Enter beim Hinzufügen drückt, während des Sendens „Rückgängig“ wählt oder das Fenster schließt, dann geht je Handlung genau eine Änderung an den Server, „Rückgängig“ und „Entfernen“ sind während des Sendens gesperrt, und eine späte Antwort nach dem Schließen zeigt nichts; antwortet der Server beim Entfernen mit 403, 404, 5xx oder bricht ab, steht eine Meldung und danach der nachgelesene Stand; setzt der Superadmin in einer zweiten Sitzung `gw:9`, zeigt das Fenster von `mi` beide Herkünfte, ein offener Verweis-Entwurf bleibt Zeichen für Zeichen, und eine folgende Titeländerung von `mi` speichert ohne Konflikt. (Browser mit verzögertem Server, zwei Sitzungen)

## Betroffene Verzeichnisstruktur

Schnitt nach ADR-0048, ADR-0049, A00089, A00098, A00099, A00100:

- Migration: `Source/KanbanE.BL/Migrationen/<nächste freie Nummer>_aufgabe_herkunft.sql` (zum Bauzeitpunkt über alle Zweige prüfen; `0019` liegt auf `karte/101`, also frühestens `0020`).
- Topic `Aufgaben`: `Source/KanbanE.BL/Aufgaben/Aufgabenherkunft/` (Prüfregel, Schreiben, Interactor), `Source/KanbanE.BL/Aufgaben/Lesen/` (Herkunft in der Leseantwort); Historienzeilen über `Ereignisse` (A00026).
- Topic `Anwendungsregister`: `Source/KanbanE.BL/Anwendungsregister/` (Frage „welche Id hat dieses Kürzel“, Entfernen mit `Verwendet`).
- Host: `Source/KanbanE.Web/Aufgaben/` (Herkunftswege), `Source/KanbanE.Web/Anwendungsregister/` (409).
- Oberfläche: neues Modul `Source/KanbanE.Web/wwwroot/aufgabe-herkunft.js` (+ `.css`) am Rahmen, Abschnitt Anwendungen der Einstellungen (Meldung), Eintrag in `index.html`.
- Tests: `Source/KanbanE.BL.Tests/Aufgaben/`, `Source/KanbanE.BL.IntegrationTests/Aufgaben/` und `…/Anwendungsregister/`, `Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/` und `Testfaelle/Oberflaeche/` samt Testsprache und Treibern.
- Wireframe: [D0011](../Dokumentation/Wireframes/D0011.dc.html), Abschnitt „Herkunft“ — freigegeben (PO #108, Commit 04dae8d); [D0004](../Dokumentation/Wireframes/D0004.dc.html), Abschnitt Anwendungen — Meldung „in Gebrauch“ ebenso freigegeben (PO #108, Commit 04dae8d).
- Sicherheit: `Dokumentation/Sicherheit/Angriffsmatrix-I0108.md` (vor dem Bau).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (F0007: B0533–B0541, F0008: B0542–B0546); welche Bubbles es beim Bauen werden, entscheidet der entwickler. F0007 ist ohne Artboard baubar.

1. **Herkunft über die API** (F0007)
   - 1.1 Migration `AufgabeHerkunft` (B0533)
   - 1.2 Prüfregel des Elements (B0534); Schreiben mit Stand und Obergrenze (B0535); Historienzeile (B0536)
   - 1.3 Interactor Setzen/Entfernen mit Kürzel → Id, Meldung je Board (B0537)
   - 1.4 Leseantwort um `herkunft` (B0538); Anwendung in Gebrauch nicht entfernen (B0539)
   - 1.5 Herkunftswege (B0540); Testfälle K1–K3 (B0541)
2. **Herkunft im Fenster** (F0008)
   - 2.1 Abschnitt lesend (B0542); Hinzufügen (B0543)
   - 2.2 Entfernen mit Hinweis „Rückgängig“ (B0544); Stand und fremde Änderung (B0545); Testfälle K4–K6 (B0546)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** zwei neue Wege `PUT`/`DELETE /api/aufgaben/{guid}/herkunft/{element}` neben `PATCH`; `GET /api/aufgaben/{guid}` (Leseantwort); `DELETE /api/anwendungen/{kuerzel}` (neuer Ausgang); der Rahmen `aufgabe-fenster.js` (neues Modul meldet sich an).

- `Aufgabenherkunftsverweis`, `Aufgabenherkunft` (DTOs, immutable) — geprüfter Verweis; Kürzel und Verweis zusammen.
- `Aufgabenherkunftspruefung` (Operation, pur) — Element zerlegen und prüfen.
  - `Aufgabenherkunftspruefergebnis Pruefe(string roh)`
- `Anwendungsauskunft.IdFuerKuerzelAsync(Anwendungskuerzel)` (Ressource, Topic Anwendungsregister) → `AnwendungId` oder unbekannt.
- `AufgabenRepository` (Ressource) — Herkunft hinzufügen bzw. entfernen samt Stand, Obergrenze unter Sperre.
- `AufgabenherkunftAendern` (Integration) — Ausgänge `Geaendert | Unveraendert | Ungueltig | AnwendungUnbekannt | ZuViele | NichtGefunden | OhneBearbeitungsrecht`.

### Änderungen an bestehenden Klassen

- `AnwendungEntfernen`: neuer Ausgang `Verwendet(int aufgaben)`.
- `EreignisRepository`: neue Art `aufgabe.herkunft`.
- Lese-Repository der Aufgabe: `herkunft` mit Join auf `Anwendung`.
- `aufgabe-fenster.js`: nichts außer der Anmeldung des Moduls; Fokusfalle, Esc-Rangfolge und Rückfrage kommen aus F0004.

Benennung: „Herkunft“ heißt im Code schon die Herkunft einer Anfrage (`Origin`, `Herkunftsregel`, `FremdeHerkunft`, A00027); die neuen Bezeichner tragen deshalb `Aufgabenherkunft…`.

## Tests

Nach Skill `test-pyramide`: Unit für die Prüfregel (Grenzen 100/101 auch außerhalb der Grundebene, Leerraum, erster Doppelpunkt, Kürzelform); Integration gegen SQL Server für Migration (Schemaregel, Abbruch), Schreiben mit Stand und Obergrenze (Haken), Historienzeile (Abtastung aller Arten ohne Kürzel), Interactor mit aufzeichnendem Verteiler und Protokoll, Leseantwort mit umgeschriebenem Kürzel, Entfernen einer verwendeten Anwendung; Akzeptanz über den API-Treiber für K1–K3; Browser für K4 (Hot Path), K5 (Tastatur, Fokus, Ansage, gestellte Uhr) und K6 (Sendesperre, Fehler, zweite Sitzung), Schließwege × Ausgangsklassen aus den Enums erzeugt.

## Abhängigkeiten

- Abhängig von: R00042 (I0099, Fenster und Leseweg; gebaut, auf `main`), R00032 (I0024, Register; grün), I0196 (#201 Verweise per Primärschlüssel: `Anwendung.Id`; auf `karte/201` im Review), R00043 (I0102/I0103: Stand, Meldung je Board, `darfBearbeiten`, Fokusfalle und Esc-Rangfolge im Fenster; auf `karte/102`, Nacharbeit).
- Blockiert: I0052 Karte zeigen (Herkunft auf der Karte), I0066 Filter `origin:`, I0095 Schnelleingabe (`kd:I0007` im Titel), I0097 Duplizieren (kopiert die Herkunft), I0113 Verlauf (zeigt `aufgabe.herkunft`), #202 (Kürzel einer Anwendung ändern: Herkunft zeigt das neue Kürzel).

## Offene Fragen

- **architekt**: Element im Pfad (ein Segment, genau einmal dekodiert, `%2F` erlaubt) wie ADR-0048 3-A, oder `PUT …/herkunft` mit Körper `{anwendung, verweis}`? Empfehlung: Pfad wie die ADR. Bis zur Antwort gilt die Empfehlung.
- **architekt**: Verweisregel 1–100 Codepunkte ohne Leerraum, Steuer- und Formatzeichen, binär verglichen, höchstens 20 je Aufgabe? Empfehlung: ja. Bis zur Antwort gilt die Empfehlung.
- Entfernen einer Anwendung, die Herkunft ist: entschieden (PO #108, `AI-Team/po-entscheidungen.md`, Zeile „Eine Anwendung entfernen, die Herkunft von Aufgaben ist“): 409 `anwendung.verwendet`, kein Mitlöschen.
- Hinweis „Rückgängig“ ohne Ablaufzeit, Wortlaute des Abschnitts „Herkunft“ und der Meldung „in Gebrauch“: entschieden (PO #108, `AI-Team/po-entscheidungen.md`, Zeilen „Hinweis „Herkunft kd:I0007 entfernt.“ …“; Artboard und Wortlaute: Zeile „Artboard D0011 Abschnitt „Herkunft““).
- **fachspezialist**: Glossareinträge „Herkunft (einer Aufgabe)“ mit Abgrenzung zu D00051 und „Anwendung“ (WBS, Offene Fragen).

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute kann eine Aufgabe in kanbanE nicht nennen, aus welcher Anforderung oder welchem Planungsknoten sie entstanden ist; in kanbanD führt die Factory jede Karte mit einer Herkunft wie `ke:I0108`, und ohne dieses Feld bliebe für sie nur die Beschreibung, wo weder Karte noch Filter es finden. Wenn Agenten und Menschen die Herkunft als eigenes Feld mit registriertem Kürzel setzen, dann kann jede Karte zu ihrer Planung zurückverfolgt werden, ein Tippfehler im Kürzel fällt sofort mit 400 auf statt still einen toten Verweis zu speichern, und die Karte (I0052) und der Filter `origin:` (I0066) bekommen ein Feld, das sie zeigen und durchsuchen können. Weil die Herkunft per Primärschlüssel auf die Anwendung zeigt, bleibt sie gültig, wenn das Kürzel später geändert wird, und das Register verliert keine Anwendung, auf die noch Aufgaben zeigen. Der Hinweis „Rückgängig“ macht das Entfernen ohne Rückfrage sicher: Aufräumen geht mit einem Tastendruck, ein Versehen kostet einen zweiten. Der Hebel liegt hier und nicht bei der Karte, weil die Karte ohne gespeicherte Herkunft nichts zu zeigen hat.

## Missing-Docs

- Glossar: Herkunft (einer Aufgabe), Anwendung.
- Dekodierung von `%2F` in einem Pfadsegment unter ASP.NET Core (Routing lässt `%2F` kodiert): kein Vorbild im Projekt.
- Hinweis mit Aktion innerhalb eines modalen `<dialog>` (Fokusfalle, Ansage als Status): kein Vorbild im Projekt.

## Notizen

**Verworfene Alternativen** (Optionen nach Skill `optionen-vor-entscheidung`):

- *Herkunft als Liste im `PATCH`* (`herkunft: ["kd:I0007"]`): verworfen — ADR-0048 3-A legt Elementwege für Mengen fest, die mehrere Handelnde unabhängig ändern; zwei Agenten, die je eine Herkunft setzen, überschrieben einander.
- *Entfernen mit Rückfrage statt „Rückgängig“*: verworfen — der Auftrag sagt „entfernbar mit Rückgängig“; eine Rückfrage kostet jedes Mal einen Schritt, „Rückgängig“ nur beim Versehen.
- *Hinweis mit 10 s Ablaufzeit*: als offene Frage geführt; verworfen als Empfehlung, weil M3 eine Snackbar mit Aktion stehen lässt und eine Ablaufzeit Tastatur- und Bildschirmleser-Nutzer benachteiligt (WCAG 2.2.1).
- *Herkunft nur aus den an das Board gebundenen Anwendungen* (I0078): verworfen — F27 verlangt nur die Registrierung; eine Aufgabe auf mehreren Boards hätte sonst je Board andere zulässige Herkünfte.

**Gegenbeispiele (Drei Amigos, ohne Dialog nach Empfehlung):** `kd:a:b` aufgenommen (am ersten Doppelpunkt getrennt, K2); doppelt kodiertes `%2541` aufgenommen (K2); Groß-/Kleinschreibung des Verweises aufgenommen als zwei Herkünfte (Funktionale Anforderungen); 21. Herkunft aufgenommen (K2); „Rückgängig“ nach einer fremden Wiederherstellung aufgenommen als 200 ohne Dublette (B0545), kein eigenes Kriterium; Rückgängig nach Schließen und Wiederöffnen des Fensters verworfen (der Hinweis geht mit dem Fenster, Herkunft neu setzen ist ein Schritt).
