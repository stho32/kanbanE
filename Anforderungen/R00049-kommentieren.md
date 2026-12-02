---
id: R00049
status: Neu
datum: 2026-12-02
---

# R00049: Kommentieren — im Aufgabenfenster und über die API, ohne Ändern und Löschen

## Beschreibung

An eine Aufgabe lassen sich Kommentare anhängen (Auftrag „Inhalt“). Jeder Kommentar steht mit Person und Zeitpunkt unter den früheren und bleibt so, wie er geschrieben wurde: es gibt keinen Weg, ihn zu ändern oder zu löschen. Ein Kommentar, der nur aus Leerraum besteht, wird abgewiesen. Kommentieren darf, wer auf mindestens einem Board der Aufgabe `bearbeiten` hat, und der Superadmin; lesen darf jeder, der die Aufgabe sieht. Menschen kommentieren im Aufgabenfenster, Agenten über die API, mit derselben Regel und einer Meldung je Board der Aufgabe.

Ein Kommentar ist eine eigene Ressource der Aufgabe und ändert ihren Stand nicht (ADR-0048, Festlegung 4): wer gerade die Beschreibung bearbeitet, bekommt wegen eines Kommentars keinen Konflikt. Person und Benutzer stehen per Primärschlüssel am Kommentar, nie als Kürzel (Betreiber-Regel 2026-12-02, ADR-0049). Der Text wird als Markdown über dieselbe Senke gezeigt wie die Beschreibung (PO-Entscheidung, Protokollzeile 138 in `AI-Team/po-entscheidungen.md`). Diese Anforderung deckt Karte #105 (I0105) ab.

Nicht Teil (Zielknoten in der WBS): Kommentieren mit früherem Zeitpunkt (I0041), API-Key und `X-KanbanE-Wer` an diesen Wegen samt der Angabe „über Key von …“ (I0031, I0032), Filter über Kommentartexte (I0066), Duplizieren ohne Kommentare (I0097), Kommentare beim endgültigen Löschen der Aufgabe (I0112), Änderungen live in anderen Sichten als dem offenen Fenster (I0070), Kommentare ohne Board (I0128).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (Weboberfläche und REST-API gleichberechtigt, jede Änderung sofort in allen offenen Sichten), Zielbild 4 (unveränderliche Historie), Zielbild 7 (vollständig per Tastatur, barrierefrei), Leitplanke 3 (Gestaltung vor dem Bau freigegeben), 6 (Mensch und Agent gleichberechtigt), 7 (jede Aktion eine Transaktion) und 11 (nie Inhalte von Aufgaben im Protokoll).

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md) und [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md), [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md), [Stufe](../Dokumentation/Domaenenwissen/D00011-stufe.md) und [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md) und [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md), [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md) und [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md) und [Protokoll](../Dokumentation/Domaenenwissen/D00023-protokoll.md)

„Kommentar“ hat noch keinen Glossareintrag (Offene Fragen).

## User Stories

„Eingerichtete Instanz“ wie in R00042 und R00043: Superadmin `sa`, `mi` („Mira Imhof“) mit `bearbeiten` auf „Entwicklung“ und ohne Recht auf „Personal“, `jb` („Jonas Bauer“) auf „Entwicklung“ eingeladen. `entwicklung#1` „Login reparieren“ liegt auf „Entwicklung“; die zweite Platzierung auf „Personal“ und „Gehalt prüfen“ nur auf „Personal“ stellt die Testumgebung her, bis I0129 den Weg über die Anwendung bietet. „Stand“ ist die Zahl `version` der Aufgabe (R00043).

### US-1

**Kommentar über die API anhängen**

Als Agent der Software Factory, der mit der Sitzung von `mi` arbeitet, möchte ich meinen Bericht als Kommentar an die Aufgabe hängen, damit Menschen und die nächste Rolle an der Karte lesen, was ich getan habe und warum.

**Szenario: Zwei Kommentare nacheinander**
- **Gegeben** `entwicklung#1` in Stand 1 auf „Entwicklung“ und „Personal“ ohne Kommentar
- **Wenn** `mi` um 10:00 „Erster“ anhängt und der Superadmin um 10:01 „Zweiter“
- **Dann** liefert die Aufgabe „Erster“ (`mi`, 10:00) vor „Zweiter“ (`sa`, 10:01)
- **Und** die Aufgabe steht weiter in Stand 1, und „Entwicklung“ und „Personal“ bekommen je Kommentar eine Meldung

**Szenario: Nur Leerraum**
- **Gegeben** `entwicklung#1` ohne Kommentar
- **Wenn** `mi` einen Kommentar aus drei Leerzeichen anhängen will
- **Dann** wird er als leer abgewiesen, und die Aufgabe hat weiter keinen Kommentar

### US-2

**Was geschrieben ist, bleibt**

Als Mitarbeiterin `mi` möchte ich mich darauf verlassen, dass ein Kommentar so bleibt, wie ihn jemand geschrieben hat, und dass nur kommentiert, wer an der Aufgabe arbeiten darf, damit die Kommentare ein verlässliches Protokoll der Arbeit sind.

**Szenario: Kein Ändern, kein Löschen**
- **Gegeben** `entwicklung#1` mit dem Kommentar „Erster“ von `mi`
- **Wenn** `mi` oder der Superadmin ihn ändern oder löschen will
- **Dann** gibt es dafür keinen Weg, und „Erster“ steht unverändert da

**Szenario: Eingeladen liest, kommentiert aber nicht**
- **Gegeben** `jb` ist auf „Entwicklung“ eingeladen
- **Wenn** `jb` die Kommentare von `entwicklung#1` liest und einen anhängen will
- **Dann** sieht `jb` „Erster“, aber sein Kommentar wird mit „Recht fehlt“ abgewiesen

### US-3

**Im Fenster kommentieren**

Als Mitarbeiterin `mi` möchte ich im Fenster einer Aufgabe unter den Kommentaren einen eigenen schreiben und mit Strg+Enter absenden, damit ich eine Rückfrage oder einen Stand festhalte, ohne das Fenster zu verlassen.

**Szenario: Kommentieren**
- **Gegeben** das Fenster von `entwicklung#1` mit den Kommentaren „Erster“ und „Zweiter“
- **Wenn** `mi` „Erledigt, **siehe** Verlauf“ schreibt und Strg+Enter drückt
- **Dann** steht der Kommentar mit „Mira Imhof“ und Zeitpunkt unter „Zweiter“, „siehe“ fett, und das Feld ist leer für den nächsten
- **Und** nach Neuladen steht er ebenso

**Szenario: Nur Leerzeichen**
- **Gegeben** das Fenster von `entwicklung#1`
- **Wenn** `mi` drei Leerzeichen schreibt und Strg+Enter drückt
- **Dann** bleibt die Eingabe mit einer Meldung stehen, und nichts wird gesendet

**Szenario: Nur lesen**
- **Gegeben** `jb` ist auf „Entwicklung“ eingeladen
- **Wenn** `jb` das Fenster von `entwicklung#1` öffnet
- **Dann** sieht `jb` die Kommentare, aber kein Feld zum Kommentieren

### US-4

**Entwurf und fremde Kommentare**

Als Mitarbeiterin `mi` möchte ich, dass ein halb geschriebener Kommentar weder durch einen fremden Kommentar noch durch ein versehentliches Schließen verloren geht, damit ich in Ruhe schreiben kann, während ein Agent an derselben Aufgabe berichtet.

**Szenario: Fremder Kommentar während des Schreibens**
- **Gegeben** `mi` schreibt im Fenster von `entwicklung#1` einen Kommentar
- **Wenn** der Superadmin in einer zweiten Sitzung „Bitte prüfen“ anhängt
- **Dann** erscheint „Bitte prüfen“ bei `mi` ohne Neuladen in der Liste, und ihr Entwurf bleibt Zeichen für Zeichen

**Szenario: Esc und Schließen**
- **Gegeben** `mi` hat einen Entwurf im Kommentarfeld
- **Wenn** `mi` Esc drückt
- **Dann** ist der Entwurf verworfen, und das Fenster bleibt offen
- **Und** schließt `mi` das Fenster mit Entwurf über ✕, fragt das Fenster „Entwurf verwerfen?“

## Funktionale Anforderungen

- Zwei Wege an der Aufgabe: `POST /api/aufgaben/{guid}/kommentare` mit `{text}` hängt an und antwortet 201 mit `{id, text, person: {kuerzel, name}, zeitpunkt}`; `GET /api/aufgaben/{guid}/kommentare` liest seitenweise `{anzahl, kommentare, frueher}` (Empfehlung des Wegs, Offene Fragen).
- Seiten: ohne Cursor die neuesten `limit` Kommentare (Vorgabe 50, 1 bis 200), aufsteigend sortiert; `frueher` ist der Cursor für die Seite davor oder fehlt auf der ältesten Seite. Reihenfolge ist die Eingangsreihenfolge, auch bei gleichem Zeitpunkt.
- Ändern und Löschen gibt es nicht: kein Weg nimmt `PATCH`, `PUT` oder `DELETE` an einem Kommentar oder an der Liste an; die Datenbank weist ein Ändern einer Kommentarzeile ab.
- Text: höchstens 20 000 Unicode-Codepunkte, Zeilenenden als `\n` gespeichert, kein U+0000, keine unpaarigen Ersatzzeichen; leer heißt nur Leerraum und Formatzeichen (`""`, Leerzeichen, Tab, Zeilenumbruch, U+00A0, U+3000, U+200B) und wird mit `kommentar.leer` abgewiesen; Einrückungen und Leerzeilen im Text bleiben erhalten.
- Codes: `kommentar.leer`, `kommentar.zu-lang`, `kommentar.ungueltig`; unbekanntes Feld oder kein JSON-Objekt → 400 `anfrage.ungueltig`; Körper über 256 KiB → 413 `anfrage.zu-gross` vor dem Puffern; anderer Inhaltstyp → 415.
- Rechte wie R00043 (PO-Entscheidung 8-A): kommentieren mit `bearbeiten` auf mindestens einem Board der Aufgabe oder als Superadmin, sonst 403 `recht.fehlt`; lesen, wer ein Board der Aufgabe sieht; unsichtbar und unbekannt bekommen dieselbe 404 `aufgabe.nicht-gefunden`; Prüfung von `Origin` und `Sec-Fetch-Site` beim Anhängen (A00027); API-Key 403 bis I0031.
- Ein Kommentar trägt Text, Zeitpunkt, Person und Benutzer (beide per Primärschlüssel); die Antwort nennt das heutige Kürzel und den Namen der Person. Ein Kommentar ändert weder Stand noch „zuletzt geändert“ der Aufgabe.
- Nach dem Speichern genau eine Meldung je Board der Aufgabe (Empfehlung: eigene Art `aufgabe.kommentiert`, Offene Fragen), nur mit der Kennung der Aufgabe; bei einer Abweisung keine.
- Im Fenster: Abschnitt „Kommentare“ mit der neuesten Seite aufsteigend, je Kommentar Person (Kürzel und Name) und Zeitpunkt im deutschen Format in Ortszeit, Text gerendert über die eine Senke; Leerzustand ohne Kommentar; „Frühere Kommentare zeigen“ lädt die Seite davor über die Liste.
- Mit Bearbeitungsrecht steht unter der Liste ein mehrzeiliges Feld: Enter beginnt eine neue Zeile, Strg+Enter oder „Kommentieren“ sendet, Esc verwirft den Entwurf, ohne das Fenster zu schließen; eine abgewiesene Eingabe bleibt mit Meldung stehen; ✕, Zurück-Taste und Aufgabenwechsel mit Entwurf fragen „Entwurf verwerfen?“ wie die Beschreibung (R00043 K11) (Zeile 2 der Rückfrage: „Dein Kommentar ist noch nicht gesendet.“); ohne Recht kein Feld.
- Wortlaute: bindend die Wortlaute des freigegebenen Abschnitts „Kommentare“ in D0011 mit den Änderungen der PO-Entscheidung #105 (Protokollzeile 137): Rückfrage „Dein Kommentar ist noch nicht gesendet.“; unbestätigtes Senden „Das Senden konnte nicht bestätigt werden. Dein Entwurf bleibt erhalten. Prüfe in der Liste, ob der Kommentar schon angekommen ist, bevor du erneut sendest.“; 403 „Du darfst diese Aufgabe nicht mehr kommentieren. Dein Entwurf bleibt erhalten.“; 404 „Die Aufgabe ist nicht mehr verfügbar. Dein Entwurf bleibt erhalten.“; Fehler am Feld „Gib einen Kommentar ein.“, „Der Kommentar darf höchstens 20 000 Zeichen haben.“, „Der Text enthält ein ungültiges Zeichen. Prüfe deine Eingabe.“
- Ein fremder Kommentar erscheint im offenen Fenster ohne Neuladen und berührt keinen Entwurf; der eigene steht genau einmal.

## Nicht-funktionale Anforderungen

- Sicherheit: ein neuer schreibender Weg und fremder Text aus Agentenhand in einer neuen Darstellung; vor dem Bau entsteht `Dokumentation/Sicherheit/Angriffsmatrix-I0105.md` (security-reviewer) mit G3–G6, G10, G11 aus ADR-0048 auf diese Wege übertragen, dazu 20 gleichzeitige Anhänge und ein Ereignis ohne Text.
- Datenmodell: jeder neue Verweis zeigt auf einen Primärschlüssel (Betreiber-Regel 2026-12-02, ADR-0049); die Schemaregel aus I0196 bleibt grün.
- Arbeit begrenzt: Text höchstens 20 000 Codepunkte, Körper höchstens 256 KiB, Seiten höchstens 200 Kommentare; das Lesen einer Seite kostet eine feste Zahl von Abfragen bei 1 und 120 Kommentaren; Meldungen werden am Meldeort gezählt. Antwortzeiten (p95 unter 300 ms, Leitplanke 12) in der Lastmessung, nicht im Gate.
- Protokoll: je Kommentar Aufgabe, Kommentar-Id und Länge, nie der Text (Leitplanke 11).
- Darstellung: per Tastatur vollständig bedienbar, Fokus bleibt im Fenster, hell, dunkel, 360 und 320 px ohne waagerechtes Scrollen; Meldungen je Feld zugeordnet und als Ansage; Prüfliste Oberfläche aus `AI-Team/entwickler.md` (Senden, Fokus, Fehlermeldungen, veraltete Antworten); Wortlaute und Gestalt aus dem freigegebenen Abschnitt „Kommentare“ in D0011; Material 3 nur als Lesart.

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene; die endgültige nennt der entwickler im Bericht. Browser nur für den Hot Path (K4) und Browser-Eigenes (Tastatur, Fokus, Sendesperre, Fremdtext, zweite Sitzung). Alle Kriterien sind heute rot: auf `karte/105` (von `main` 5d4df45) gibt es keinen Kommentarweg, keine Tabelle für Kommentare und keinen Abschnitt „Kommentare“ (geprüft: `Source/KanbanE.Web/Aufgaben/` hat nur Anlegen, Lesen und Ändern; die Migrationen auf `main` enden bei `0019`; D0011 zeigt für Kommentare nur die Platzhalterfläche).

### Über die API (F0011)

- [ ] **K1** Gegeben `entwicklung#1` in Stand 1 auf „Entwicklung“ und „Personal“ ohne Kommentar und die Uhr auf 10:00, wenn `mi` „Erster“ anhängt, die Uhr auf 10:01 springt und der Superadmin „Zweiter **fett**“ anhängt, dann antwortet jeder Aufruf 201 mit Kennung, Text, Person und Zeitpunkt, die Kommentare der Aufgabe sind genau „Erster“ (`mi`, 10:00) und danach „Zweiter **fett**“ (`sa`, 10:01) mit Anzahl 2, die Aufgabe steht weiter in Stand 1 (ein Speichern der Beschreibung mit Stand 1 gelingt danach), die Kommentarzeilen nennen Person und Benutzer per Primärschlüssel ohne Kürzel, und an „Entwicklung“ und „Personal“ gehen je zwei Meldungen nach dem Speichern. Rechenbeispiel: zwei Kommentare × zwei Boards = 4 Meldungen; zwei Kommentare mit demselben Zeitpunkt stehen in der Reihenfolge, in der sie ankamen. (Integrationstest gegen SQL Server mit aufzeichnendem Verteiler und gestellter Uhr; Akzeptanztest über den API-Treiber)
- [ ] **K2** Gegeben `entwicklung#1` mit dem Kommentar „Erster“, wenn `mi` einzeln `""`, „   “, „\n\t “, „ 　“, „​“, einen Körper ohne `text`, `text: null`, `text: 5`, 20 001 Codepunkte, einen Text mit U+0000, einen mit einem einzelnen `\ud83d`, einen Körper mit dem Feld `zeitpunkt` und einen Körper mit Content-Length 262 145 sendet und danach `PATCH`, `PUT` und `DELETE` auf den Kommentar „Erster“ und auf die Liste versucht, dann ist jede Antwort 400 (`kommentar.leer` für die ersten sieben, `kommentar.ungueltig` für die Zahl und beide Zeichenfehler, `kommentar.zu-lang`, `anfrage.ungueltig` für `zeitpunkt`) bzw. 413 und für die drei Methoden 404 oder 405; danach hat die Aufgabe genau den einen Kommentar „Erster“ unverändert und es ging keine Meldung; Positivkontrolle: „.“, „    code“ (Einrückung bleibt) und 20 000 × „😀“ → 201. (Akzeptanztest über den API-Treiber mit rohem Körper; Unit für die Prüfregel)
- [ ] **K3** Gegeben `entwicklung#1` mit 120 Kommentaren, `jb` (eingeladen auf „Entwicklung“), „Gehalt prüfen“ nur auf „Personal“ und eine Kennung, die es nicht gibt, wenn sie gelesen und kommentiert werden, dann liefert die erste Seite mit Limit 50 die Kommentare 71–120 aufsteigend mit Anzahl 120, die nächste 21–70, die letzte 1–20 ohne Cursor für frühere (Rechenbeispiel: 120 = 50 + 50 + 20); `jb` liest dieselben Seiten, bekommt beim Anhängen aber 403 `recht.fehlt`; `mi` bekommt an „Gehalt prüfen“ und an der unbekannten Kennung beim Lesen wie beim Anhängen je 404 `aufgabe.nicht-gefunden` mit gleichem Körper, gleichen Köpfen (außer Datum) und gleicher Länge; ohne Sitzung kommt 401, mit fremdem `Origin` beim Anhängen 403; das Protokoll nennt Aufgabe, Kommentar-Id und Länge, nie den Text (Markenwort im Text; Positivkontrolle: die Marke steht im gesendeten Körper); die Zahl der Abfragen je Seite ist bei 1 und 120 Kommentaren gleich. (Akzeptanztest über den API-Treiber; Integration für Protokoll und Abfragenzahl)

### Im Fenster (F0012)

- [ ] **K4** Gegeben das Fenster von `entwicklung#1` mit „Erster“ und „Zweiter“ bei `mi`, wenn `mi` im Kommentarfeld „Erledigt,“, Enter, „**siehe** Verlauf“ schreibt und Strg+Enter drückt, dann geht genau ein Kommentar an den Server, er steht zweizeilig unter „Zweiter“ mit „Mira Imhof“ und dem Zeitpunkt im deutschen Format, „siehe“ fett, das Feld ist leer und hat sichtbar den Fokus, und nach Neuladen steht die Liste ebenso; mit drei Leerzeichen bleibt die Eingabe mit der Meldung „Gib einen Kommentar ein.“ (zugeordnet und als Ansage) stehen, ohne dass gesendet wird; `jb` sieht dieselben Kommentare ohne Feld zum Kommentieren; ohne Kommentar zeigt der Abschnitt den Leerzustand. (Browser, Hot Path)
- [ ] **K5** Gegeben über die API angehängte Kommentare `<img src=x onerror="window.__x=1">`, `[x](javascript:alert(1))`, `![b](https://x.example/y.png)` und die Belegliste aus ADR-0030 sowie eine Person mit dem Namen `<b>x</b>`, die kommentiert hat, wenn `mi` das Fenster öffnet, dann steht jeder Kommentar als Text bzw. aus der festen Elementliste des Renderers, `window.__x` bleibt ungesetzt, es gibt kein `img` und jeder Link ist `http(s)` mit `rel="noopener"`, der Name steht als Text, und Renderer-Ausgabe gelangt nur über die eine Senke in die Seite (Architekturtest der HTML-Senken unverändert; Mutant mit `innerHTML` im Kommentarmodul → rot); bei 120 Kommentaren stehen 71–120, und „Frühere Kommentare zeigen“ lädt 21–70 darüber, mit dem Fokus auf dem ersten neu geladenen. (Browser, DOM-Sicherheit; Architekturtest)
- [ ] **K6** Gegeben das Fenster von `entwicklung#1` bei `mi` und ein Server, der 2 s braucht, wenn `mi` zweimal Strg+Enter drückt, während des Sendens das Fenster schließt, mit einem Entwurf Esc drückt und mit einem Entwurf ✕ wählt, und wenn der Superadmin in einer zweiten Sitzung „Bitte prüfen“ anhängt, während `mi` einen Entwurf hat, dann geht je Senden genau ein Kommentar an den Server und Feld und Knopf sind währenddessen gesperrt, eine späte Antwort nach dem Schließen zeigt nichts, Esc verwirft den Entwurf ohne Aufruf und lässt das Fenster offen (ein zweites Esc schließt es), ✕ fragt „Entwurf verwerfen?“ mit der Zeile „Dein Kommentar ist noch nicht gesendet.“ und dem Fokus auf „Weiter bearbeiten“, „Bitte prüfen“ erscheint bei `mi` ohne Neuladen genau einmal unten in der Liste und ihr Entwurf bleibt Zeichen für Zeichen; antwortet der Server mit 5xx oder bricht ab, bleibt der Entwurf mit der Meldung „Das Senden konnte nicht bestätigt werden. Dein Entwurf bleibt erhalten. Prüfe in der Liste, ob der Kommentar schon angekommen ist, bevor du erneut sendest.“, und erneutes Senden gelingt; bei 403 bleibt der Entwurf mit „Du darfst diese Aufgabe nicht mehr kommentieren. Dein Entwurf bleibt erhalten.“, bei 404 mit „Die Aufgabe ist nicht mehr verfügbar. Dein Entwurf bleibt erhalten.“ (je Ausgang eine Browser-Probe). (Browser mit verzögertem Server, zwei Sitzungen)

## Betroffene Verzeichnisstruktur

Schnitt nach ADR-0048, ADR-0049, A00098, A00099, A00100:

- Migration: `Source/KanbanE.BL/Migrationen/<nächste freie Nummer>_aufgabe_kommentar.sql` (zum Bauzeitpunkt über alle Zweige prüfen; `0020` liegt auf `karte/101`, also frühestens `0021`).
- Topic `Aufgaben`: `Source/KanbanE.BL/Aufgaben/Kommentare/` (Prüfregel, Anhängen, Lesen, Interactors); Sichtbarkeit und Bearbeitungsrecht aus `Aufgaben/` geteilt.
- Host: `Source/KanbanE.Web/Aufgaben/` (Kommentarwege, Anfrageleser, Antwort).
- Oberfläche: neues Modul `Source/KanbanE.Web/wwwroot/aufgabe-kommentare.js` (+ `.css`) am Rahmen, Eintrag in `index.html`; Zuhörer in `strom.js`, falls die Meldung eine eigene Art bekommt.
- Tests: `Source/KanbanE.BL.Tests/Aufgaben/Kommentare/`, `Source/KanbanE.BL.IntegrationTests/Aufgaben/Kommentare/`, `Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/` und `Testfaelle/Oberflaeche/` samt Testsprache und Treibern; neue Browser-Testklasse in `Werkzeuge/Testauswahl/zuordnung.toml` bei `markdown-senke.js` und `markdown.js` unter `direkt`.
- Wireframe: [D0011](../Dokumentation/Wireframes/D0011.dc.html), Abschnitt „Kommentare“ — freigegeben (product-owner, Commit ecbb5a3, Protokollzeile 137); F0011 ist ohne Artboard baubar.
- Sicherheit: `Dokumentation/Sicherheit/Angriffsmatrix-I0105.md` (vor dem Bau).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (F0011: B0570–B0577, F0012: B0578–B0581); welche Bubbles es beim Bauen werden, entscheidet der entwickler.

1. **Kommentieren über die API** (F0011)
   - 1.1 Migration `AufgabeKommentar` (B0570)
   - 1.2 Prüfregel des Texts (B0571); Anfrage lesen (B0572)
   - 1.3 Anhängen in einer Transaktion, Stand unverändert (B0573); Interactor mit Meldung je Board und Protokoll (B0574)
   - 1.4 Lesen seitenweise rückwärts (B0575); Wege (B0576); Testfälle K1–K3 (B0577)
2. **Kommentare im Fenster** (F0012)
   - 2.1 Abschnitt lesend mit früheren Seiten (B0578)
   - 2.2 Schreiben und Senden (B0579); Entwurf und fremde Kommentare (B0580); Testfälle K4–K6 (B0581)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** zwei neue Wege `POST`/`GET /api/aufgaben/{guid}/kommentare` neben dem Lese- und Änderungsweg der Aufgabe; der Rahmen `aufgabe-fenster.js` (neues Modul meldet sich an); der Strom-Anschluss `strom.js`.

- `Kommentartext` (DTO, immutable) — geprüfter, normalisierter Text samt Länge in Codepunkten.
- `Kommentarpruefung` (Operation, pur) — Länge, Zeichen, leer.
  - `Kommentarpruefergebnis Pruefe(string roh)`
- `Kommentaranfrage` (DTO) — der gelesene Körper.
- `KommentarRepository` (Ressource) — anhängen unter der Sperre der Aufgabe, Seite lesen.
- `Kommentieren` (Integration) — Ausgänge `Angehaengt`, `Ungueltig`, `NichtGefunden`, `OhneBearbeitungsrecht`.
  - `Task<Kommentarergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, Kommentaranfrage anfrage, CancellationToken ct)`
- `KommentareLesen` (Integration) — Seite oder `NichtGefunden`.
- `Kommentarseite` (benannte Collection) — Kommentare einer Seite, Anzahl, Cursor für frühere.

### Änderungen an bestehenden Klassen

- `AufgabenaenderungTransaktion` bzw. die gemeinsame Prüfung von Sichtbarkeit und Recht: herauslösen, damit Kommentieren sie teilt statt kopiert.
- `strom.js`: Zuhörer für die Meldungsart der Kommentare (falls eigene Art).
- `aufgabe-fenster.js`: nichts außer der Anmeldung des Moduls; Fokusfalle, Esc-Rangfolge und Rückfrage kommen aus F0004.

## Tests

Nach Skill `test-pyramide`: Unit für die Prüfregel (20 000/20 001 auch außerhalb der Grundebene, Leerraum- und Formatzeichen, Zeilenenden, Einrückung); Integration gegen SQL Server für Migration (Schemaregel, Trigger, Abbruch), Anhängen (Haken, 20 gleichzeitige, Stand unverändert), Interactor mit aufzeichnendem Verteiler und Protokoll, Lesen (Seiten, Abfragenzahl); Akzeptanz über den API-Treiber für K1–K3; Browser für K4 (Hot Path), K5 (Fremdtext, Senke, frühere Seiten) und K6 (Sendesperre, Fehler, Esc, Rückfrage, zweite Sitzung), Schließwege × Ausgangsklassen aus den Enums erzeugt.

## Abhängigkeiten

- Abhängig von: R00042 (I0099, Fenster und Leseweg; auf `main`), R00043 (I0102/I0103: Bearbeitungsrecht `darfBearbeiten`, Meldung je Board, Körpergrenze, Senke, Fokusfalle, Esc-Rangfolge und Rückfrage „Entwurf verwerfen?“; auf `main`), I0196 (#201 Verweise per Primärschlüssel, Person per Id; auf `main`).
- Blockiert: I0041 (Kommentieren mit früherem Zeitpunkt), I0066 (Filter über Kommentartexte), I0097 (Duplizieren ohne Kommentare), I0112 (Kommentare beim endgültigen Löschen), I0032 (Kommentar unter der Rolle eines Agenten, „über Key von …“).

## Offene Fragen

- **architekt**: Weg und Seitenform — `POST`/`GET /api/aufgaben/{guid}/kommentare`, ohne Cursor die neuesten `limit` (Vorgabe 50, höchstens 200) aufsteigend, Cursor `frueher` für die Seite davor; die Leseantwort der Aufgabe bleibt ohne Kommentare? Empfehlung: ja. Bis zur Antwort gilt die Empfehlung.
- **architekt**: Meldungsart — eigene Art `aufgabe.kommentiert` (das Fenster lädt nur die Kommentare nach, das Board bleibt unberührt) oder `aufgabe.geaendert`? Empfehlung: eigene Art. Bis zur Antwort gilt die Empfehlung.
- **architekt**: Unveränderlichkeit per Trigger `INSTEAD OF UPDATE`, `DELETE` erst mit I0112? Empfehlung: ja. Bis zur Antwort gilt die Empfehlung.
- **fachspezialist**: Glossareintrag „Kommentar“ (WBS, Offene Fragen).

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute kann an einer Aufgabe in kanbanE niemand festhalten, was geschehen ist: es gibt nur Titel, Beschreibung und Zuständige, und eine Rückfrage oder ein Bericht müsste die Beschreibung überschreiben, die der nächste dann als Auftrag liest. Die Software Factory hängt in kanbanD nach jedem Rollenlauf einen Bericht als Kommentar an; ohne Kommentare in kanbanE fehlt ihr der Ort, an dem Menschen und die nächste Rolle diese Berichte finden. Wenn Kommentare angehängt, aber nie geändert werden können, dann entsteht an jeder Aufgabe ein Protokoll in Eingangsreihenfolge mit Person und Zeitpunkt, auf das sich ein Mensch beim Nachvollziehen verlassen kann. Weil ein Kommentar den Stand der Aufgabe nicht ändert, stört ein berichtender Agent niemanden, der gleichzeitig die Beschreibung bearbeitet, und weil das Fenster fremde Kommentare live nachlädt, ohne den Entwurf zu berühren, geht beim Schreiben nichts verloren. Der Hebel liegt hier und nicht beim Filter oder Duplizieren, weil beide erst Kommentare brauchen, die es gibt.

## Missing-Docs

- Glossar: Kommentar.
- Seitenweise Liste rückwärts mit Cursor (neueste Seite zuerst, aufsteigend sortiert): kein Vorbild im Projekt; die Kartenseite blättert vorwärts.

## Notizen

**Verworfene Alternativen** (Optionen nach Skill `optionen-vor-entscheidung`):

- *Kommentare in der Leseantwort der Aufgabe*: verworfen — eine Aufgabe der Factory sammelt Dutzende Berichte; die Leseantwort wüchse unbegrenzt, und der Auftrag verlangt Listen seitenweise.
- *Kommentar als Zeile `AufgabeEreignis` statt eigener Tabelle*: verworfen — der Verlauf (I0113) zeigt Änderungen der Aufgabe, nicht ihre Kommentare (Auftrag „Verlauf“); ein Kommentar ist eine eigene Ressource (ADR-0048 Festlegung 4), und eine eigene Tabelle trägt Index und Seiten.
- *Kommentare als reiner Text ohne Markdown*: als offene Frage geführt; verworfen als Empfehlung, weil Agentenberichte Listen, Code und Links tragen und dieselbe Senke samt Belegliste schon geprüft ist.
- *Ändern eigener Kommentare innerhalb weniger Minuten*: verworfen — das Fertig-Kriterium schließt Ändern und Löschen aus.

**Gegenbeispiele (Drei Amigos, ohne Dialog nach Empfehlung):** nur Formatzeichen (U+200B) aufgenommen als leer (K2); Einrückung am Anfang aufgenommen als erhalten (K2, Positivkontrolle); gleicher Zeitpunkt zweier Kommentare aufgenommen als Eingangsreihenfolge (K1); 20 000 Codepunkte außerhalb der Grundebene aufgenommen (K2); doppeltes Senden durch einen Agenten nach Zeitüberschreitung (Idempotenzschlüssel) verworfen — der Auftrag verlangt keinen, eine Dublette ist sichtbar und harmlos; Kommentar an einer archivierten Aufgabe verworfen für diese Karte — Archiv kommt mit I0111.
