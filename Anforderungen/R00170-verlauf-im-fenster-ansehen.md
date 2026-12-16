---
id: R00170
status: Neu
datum: 2026-12-16
---

# R00170: Verlauf einer Aufgabe im Fenster ansehen

## Beschreibung

Die Ansicht „Verlauf“ im Aufgabenfenster zeigt die Spur der Aufgabe als Liste, neueste zuerst: je Eintrag Person, Zeit und ein Satz, was geschah. Ältere Einträge lädt der Betrachter auf Wunsch nach, und eine Änderung aus einer anderen Sitzung erscheint ohne Neuladen. Der Platzhalter „Der Verlauf wird noch nicht angezeigt.“ entfällt.

Diese Anforderung klammert das Feature F0161 der Interaction I0113 (Karte #113); sie liest den Weg aus F0160 (R00169). Wortlaute und Sätze je Art sind bindend nach PO #113 (`AI-Team/po-entscheidungen.md`, Zeilen 583–585); die Gestaltung zeichnet der gestalter im Artboard D0011 „Verlauf“ vor dem Bau. Nicht Umfang: Kommentare und Fortschritt (eigene Ansicht bzw. keine Historienzeile), der frühere Wortlaut einer Beschreibung, Archivieren und Zurückholen (Sätze stehen in der Tabelle, herstellbar erst mit I0111).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 4 (Verlauf aus dem vollständigen Archiv), Zielbild 7 (vollständig per Tastatur, barrierefrei), Leitplanke 5 (Ortszeit mit Versatz).

### Domänenbezug
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md)
- [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)
- [Nachtragen](../Dokumentation/Domaenenwissen/D00017-nachtragen.md)
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)

„Verlauf“ fehlt im Glossar (Missing-Docs).

## User Stories

### US-1
**Den Verlauf im Fenster lesen**

Als Mitarbeiterin `mi` möchte ich im Fenster einer Aufgabe sehen, wer wann was an ihr getan hat, damit ich ihren Stand verstehe, ohne die API zu befragen.

**Szenario: Liste**
- **Gegeben** `entwicklung#1` aus R00169 US-1 (angelegt „Login“, umbenannt, zweimal bewegt)
- **Wenn** `mi` das Fenster öffnet und „Verlauf“ wählt
- **Dann** steht „Verlauf lädt …“ bis zur Antwort, danach 4 Einträge, oben „Auf Board „Entwicklung“ von „In Arbeit“ nach „Erledigt“ bewegt.“, unten „Aufgabe angelegt.“
- **Und** jeder Eintrag nennt `mi` mit Name und die Zeit als „TT.MM.JJJJ, HH:MM Uhr“

**Szenario: Nachgetragen und über Key**
- **Gegeben** `entwicklung#2`, mit dem Zeitpunkt 01.03.2026, 09:00 Uhr nachgetragen angelegt und danach vom Agenten `entw` mit dem Key von `mi` umbenannt
- **Wenn** `mi` den Verlauf von `entwicklung#2` öffnet
- **Dann** trägt „Aufgabe angelegt.“ die Marke „nachgetragen“ neben „01.03.2026, 09:00 Uhr“ und „Geschrieben am <heute>“
- **Und** die Umbenennung nennt „entw · über Key von mi“ (mit Namen)

**Szenario: Ältere laden**
- **Gegeben** eine Aufgabe mit 53 Einträgen
- **Wenn** `mi` den Verlauf öffnet und „Ältere laden“ wählt
- **Dann** stehen erst 50 Einträge, danach 53, die Meldung „3 ältere Einträge geladen.“, und „Ältere laden“ ist weg

**Szenario: Fehler**
- **Gegeben** das Fenster von `entwicklung#1` ist offen, und das Programm ist nicht mehr erreichbar
- **Wenn** `mi` „Verlauf“ wählt
- **Dann** steht im Bereich der Ansicht „Der Verlauf konnte nicht geladen werden.“ mit „Erneut versuchen“; nach dem Neustart zeigt „Erneut versuchen“ die Liste

### US-2
**Verborgenes bleibt verborgen**

Als eingeladener Mitarbeiter `jb` (kein Recht auf „Personal“) möchte ich sehen, dass eine Aufgabe anderswo bewegt wurde, ohne den Ort zu erfahren, damit die Liste lückenlos ist.

**Szenario: Anonyme Bewegung**
- **Gegeben** `entwicklung#1` wurde auf „Personal“ gezogen und dort bewegt
- **Wenn** `jb` den Verlauf öffnet
- **Dann** stehen oben zweimal „Auf einem anderen Board bewegt.“ mit Person und Zeit, und „Personal“ steht nirgends in der Ansicht

### US-3
**Der Verlauf bleibt aktuell**

Als Mitarbeiterin `mi` möchte ich, dass der offene Verlauf neue Einträge ohne Neuladen zeigt, damit ich bei der Arbeit zu zweit nicht auf einen alten Stand schaue.

**Szenario: Bewegung aus einer zweiten Sitzung**
- **Gegeben** `mi` hat den Verlauf von `entwicklung#1` offen und den Fokus auf „Ältere laden“
- **Wenn** `sa` in einer zweiten Sitzung `entwicklung#1` nach „In Arbeit“ bewegt
- **Dann** steht oben ohne Neuladen „Auf Board „Entwicklung“ von „Erledigt“ nach „In Arbeit“ bewegt.“, ohne Ansage, und der Fokus bleibt, wo er war

## Funktionale Anforderungen

- Die Ansicht „Verlauf“ liest beim Wählen die erste Seite des Wegs aus R00169 und zeigt sie als Liste („Verlauf“ als Name für Hilfstechnik, kein eigener Titel).
- Je Eintrag Person (Kürzel und Name, stillgelegt gekennzeichnet wie bei Kommentaren; „<Person> · über Key von <Eigentümer>“ nur bei `ueber`), Zeit „TT.MM.JJJJ, HH:MM Uhr“ (Ortszeit) und der Satz seiner Art nach PO-Zeile 585; die Person steht nie im Satz; der Name der Art steht nie im Text, eine unbekannte Art heißt „Aufgabe geändert.“.
- Nachgetragen: Marke „nachgetragen“ neben dem fachlichen Zeitpunkt und „Geschrieben am <TT.MM.JJJJ, HH:MM Uhr>“, nie „nachgetragen von <Person> am …“.
- Änderungen zeigen „alt → neu“, der Zugänglichkeitsname sagt „von … zu …“; ein leerer Wert heißt „keine“; Titel über 200 Zeichen enden mit „…“.
- Zustände nach PO-Zeile 583 wörtlich: „Verlauf lädt …“, „Noch keine Einträge.“, „Der Verlauf konnte nicht geladen werden.“ mit „Erneut versuchen“ (nur im Bereich der Ansicht), „Ältere laden“ mit „Ältere Einträge laden …“, „<n> ältere Einträge geladen.“ (bei 1 „1 älterer Eintrag geladen.“) und „Ältere Einträge konnten nicht geladen werden.“ mit „Erneut versuchen“.
- Live: eine Meldung der offenen Aufgabe liest die erste Seite neu, ohne Ansage und ohne Fokusbewegung; geladene ältere Seiten fallen weg.

## Nicht-funktionale Anforderungen

- Sicherheit: jeder Name und Text nur als Text dargestellt, nie als Markup (X00013).
- Benutzerfreundlichkeit: 360 px ohne waagerechtes Scrollen, lange Texte umbrochen; hell und dunkel; Kontrast ≥ 4,5:1; Bedienelemente mindestens 48 px hoch; Fehler mit `role="alert"`, Nachladen in einer Statusregion.

## Akzeptanzkriterien

### Liste
- [ ] **K1** Gegeben `entwicklung#1` aus R00169 K1, wenn `mi` im Fenster „Verlauf“ wählt, dann steht bis zur Antwort „Verlauf lädt …“, danach in dieser Folge „Auf Board „Entwicklung“ von „In Arbeit“ nach „Erledigt“ bewegt.“, „Auf Board „Entwicklung“ von „Zu erledigen“ nach „In Arbeit“ bewegt.“, „Titel geändert: „Login“ → „Login reparieren““ und „Aufgabe angelegt.“ mit „Titel: „Login““ und „Board: „Entwicklung“, Spalte: „Zu erledigen““, je mit `mi` und Name und einer Zeit „TT.MM.JJJJ, HH:MM Uhr“; der Satz „Der Verlauf wird noch nicht angezeigt.“ steht nirgends. (Browser gegen das echte Programm)
- [ ] **K2** Gegeben `entwicklung#2` aus US-1 „Nachgetragen und über Key“, wenn `mi` den Verlauf öffnet, dann trägt „Aufgabe angelegt.“ die Marke „nachgetragen“ neben „01.03.2026, 09:00 Uhr“ und „Geschrieben am <TT.MM.JJJJ, HH:MM Uhr>“ der Schreibzeit, die Wörter „nachgetragen von“ stehen nirgends, und die Umbenennung nennt „entw“ mit Name „· über Key von“ „mi“ mit Name; die Einträge von `mi` nennen kein „über Key“. (Browser)
- [ ] **K3** Gegeben `entwicklung#1` mit der Beschreibung auf 1 234 Zeichen gesetzt und danach geleert, der Fälligkeit von leer auf 24.12.2026 gesetzt und der Teilaufgabe „B“ als Aufgabe ausgegliedert, die nur auf „Personal“ liegt, wenn `jb` den Verlauf öffnet, dann stehen „Beschreibung entfernt.“, „Beschreibung geändert (1 234 Zeichen).“ (mit geschütztem Leerzeichen), „Fälligkeit geändert: keine → 24.12.2026“ und „Teilaufgabe „B“ ausgegliedert.“ ohne Nummer und ohne Verweis (PO-Zeile 588); derselbe Eintrag heißt bei `mi` „Teilaufgabe „B“ als Aufgabe <Nummer> ausgegliedert.“ mit der Nummer der neuen Aufgabe so, wie sie in deren Kopf steht (`neueAufgabeNummer`), als Verweis, der die neue Aufgabe öffnet. (Browser, abgetastet über die Sätze aller herstellbaren Arten)

### Sichtbarkeit und Fremdtext
- [ ] **K4** Gegeben `entwicklung#1` wurde auf „Personal“ gezogen und dort bewegt, und ihr Titel ist `<img src=x onerror="window.__x=1">` mit 250 Zeichen Länge, wenn `jb` den Verlauf öffnet, dann stehen oben zweimal „Auf einem anderen Board bewegt.“ mit Person und Zeit, „Personal“ steht nirgends in der Ansicht, der Titel erscheint als Text, auf 200 Zeichen gekürzt mit „…“, und `window.__x` ist nicht gesetzt. (Browser, Markerscan der Ansicht)

### Seiten, Fehler, Live
- [ ] **K5** Gegeben eine Aufgabe mit 53 Einträgen, wenn `mi` den Verlauf öffnet und „Ältere laden“ wählt, dann stehen erst 50 Einträge und „Ältere laden“, während des Ladens „Ältere Einträge laden …“ bei Fokus am Knopf, danach 53 Einträge, „3 ältere Einträge geladen.“ und kein „Ältere laden“ mehr, und der Fokus steht auf dem ersten neu angehängten Eintrag (dem 51.) (PO-Zeile 587); mit 51 Einträgen heißt die Meldung „1 älterer Eintrag geladen.“. Rechenbeispiel: 53 − 50 (Vorgabe `limit`) = 3. (Browser)
- [ ] **K6** Gegeben das Fenster von `entwicklung#1` ist offen und das Programm beendet, wenn `mi` „Verlauf“ wählt, dann steht nur im Bereich der Ansicht „Der Verlauf konnte nicht geladen werden.“ mit „Erneut versuchen“, Kopf und Ansichtsmenü bleiben bedienbar; nach dem Neustart zeigt „Erneut versuchen“ die 4 Einträge aus K1; bricht das Programm erst vor „Ältere laden“ weg, steht „Ältere Einträge konnten nicht geladen werden.“ mit „Erneut versuchen“, und die 50 Einträge bleiben stehen. (Browser gegen das echte Programm)
- [ ] **K7** Gegeben `mi` hat den Verlauf einer Aufgabe mit 53 Einträgen offen, alle 53 geladen und den Fokus auf dem Reiter „Verlauf“, wenn `sa` in einer zweiten Sitzung diese Aufgabe bewegt, dann steht ohne Neuladen oben der neue Eintrag, die Liste zeigt wieder die erste Seite (50 Einträge, „Ältere laden“ ist wieder da), es gibt keine Ansage, und der Fokus bleibt auf dem Reiter; eine Bewegung einer anderen Aufgabe ändert nichts. Rechenbeispiel: 54 Einträge, erste Seite 50, 4 hinter „Ältere laden“. (Browser, zwei Sitzungen)

### Zuordnung zur Angriffsmatrix

Die Proben stehen wörtlich in `Dokumentation/Sicherheit/Angriffsmatrix-I0113.md`; die Regeln der Liste (Sicht, Positivliste, Cursor) trägt R00169.

| Kriterium | Muss-Zeilen der Matrix |
|---|---|
| K3 | G1, G2, J5 |
| K4 | J1 |
| nur Bubble | A10 (B1820) · J6 (B1818, B1820) |

## Betroffene Verzeichnisstruktur

- Oberfläche: neue Dateien `Source/KanbanE.Web/wwwroot/aufgabe-verlauf.js` und `aufgabe-verlauf.css`, eingebunden in `index.html` nach `aufgabe-ansichten.js`; in `aufgabe-ansichten.js` entfällt der Platzhalter des Verlaufs.
- Tests: Browser-Tests der Oberfläche neben denen der Kommentare; Akzeptanztests unter `Testfaelle/Verlauf/`.

## Technische Überlegungen

### Ablauf
1. **Anmelden am Rahmen** — `kanbanE.aufgabenfenster.ansicht({name: "verlauf", titel: "Verlauf", zeige})` (A00100, A00181)
2. **Erste Seite lesen** beim Wählen — Zustand lädt; Antwort gehört zur Kennung der Aufgabe (späte Antwort einer anderen zeichnet nichts)
3. **Einträge zeichnen** — Satz je Art aus einer Tabelle, Zeile mit Person, Zeit, Marke
4. **Ältere laden** — `nach=<weiter>`, anhängen, Statusmeldung
5. **Live** — `Strom.beiEreignis` für die offene Aufgabe; mehrere Meldungen während einer Lesung zu einer

### Grobentwurf (Vorplanung — welche Bubbles es wirklich werden, entscheidet der entwickler)

Bubbles F0161 (WBS): B1814 Eintrag → Satz · B1815 Eintrag + Satz → Listenelement · B1816 Ansicht laden und Zustände · B1817 Ältere laden · B1818 Live · B1819 Stil · B1820 Testsprache.

**Wichtige Einstiegsstellen:** Rahmen des Fensters (`aufgabe-fenster.js`, unverändert), Modul der Ansicht (`aufgabe-ansichten.js`), Strom-Anschluss (A00084).

**Artboard:** `Dokumentation/Wireframes/D0011.dc.html`, Abschnitt „Verlauf“ (heute `#ansichten-verlauf`, Platzhalter) — der gestalter zeichnet Liste, lädt, leer, Fehler, Ältere laden, nachgetragen, über Key, anonyme Bewegung, Fremdtext, 360 px, hell und dunkel; das Bild ist die Vorgabe, kein Kriterium.

**Klassen-Entwurf** (JavaScript, Modul ohne öffentliche API außer der Anmeldung):
- `satzDerArt(eintrag)` (rein) — Satz und Teile alt/neu je Art, unbekannt → „Aufgabe geändert.“
- `zeichneEintrag(eintrag)` — Listenelement mit Person, `<time>`, Marke, Satz; nur `textContent`
- `verlaufsansicht` — lädt, zeichnet Zustände, hängt Seiten an, liest live neu

## Tests

**Unit (Browser-Modul ohne Server):** `satzDerArt` abgetastet über alle Arten der PO-Zeile, auch unbekannt und leer (B1814).
**Integration:** die Regeln der Liste laufen über R00169 gegen den Interactor.
**E2E:** Browser gegen das echte Programm für K1–K7 (Darstellung, Zustände, Tastatur, Fokus, Statusregion, Fremdtext, zwei Sitzungen); verzögert antwortender Fake für Laden und Nachladen.

## Abhängigkeiten

- Abhängig von: F0160 / R00169 (rot), I0100 Ansichten (gruen, R00048), I0099 Fenster (gruen), Artboard D0011 „Verlauf“ (freigegeben ohne Änderung, PO-Zeile 587).
- Blockiert: nichts hart.

## Offene Fragen

- keine. Die Nummer der neuen Aufgabe ist entschieden (PO-Zeile 588, Feld `neueAufgabeNummer` nach A00180 Nachtrag, K3), der Fokus nach der letzten Seite ebenso (PO-Zeile 587, K5).

## Manuelle Vorbereitungstätigkeiten

- keine mehr: Artboard D0011 „Verlauf“ gezeichnet (gestalter) und freigegeben (PO-Zeile 587).

## Manuelle Nachbereitungstätigkeiten

- Testaufgabe im Demo-Board „Zum Test“ (sichtbare Änderung).

## Warum löst diese Anforderung das Problem? (Pflicht)

Der Reiter „Verlauf“ ist seit I0100 da, zeigt aber nur „Der Verlauf wird noch nicht angezeigt.“ — wer wissen will, warum eine Karte in „Erledigt“ steht oder wer sie umbenannt hat, muss fragen. Wenn die Ansicht den Weg aus R00169 liest und je Eintrag Person, Zeit und einen Satz in Alltagssprache zeigt, dann beantwortet das Fenster diese Fragen selbst, und zwar mit denselben Daten, die ein Agent liest. Die Sätze je Art statt roher Felder halten innere Namen, Schlüssel und Fremdmarkup aus der Oberfläche; die anonyme Bewegung zeigt eine lückenlose Spur, ohne „Personal“ zu verraten. „Ältere laden“ und das Live-Nachlesen machen die Liste auch bei langen Spuren und bei der Arbeit zu zweit brauchbar, ohne beim Öffnen alles zu laden.

## Missing-Docs

- Glossar: „Verlauf“.

## Notizen

Verworfene Alternativen:
- alle Einträge beim Öffnen laden — die Spur wächst ohne Ende (Leitplanke 7), Seiten mit „Ältere laden“ halten den ersten Aufruf klein.
- Live-Einträge oben einfügen statt die erste Seite neu zu lesen — Cursor und Zählung liefen auseinander (ADR-0121 Festlegung 10).
- Kriterien aus dem Artboard — das Bild bleibt Vorgabe, die Kriterien stehen in den PO-Wortlauten.

**Drei Amigos (still, Empfehlung übernommen):** Leerzustand „Noch keine Einträge.“ → Bubble B1816 statt Kriterium (über die Anwendung nicht herstellbar: jede lesbare Aufgabe hat ihr Anlegen); unbekannte Art → Bubble B1814; Grenze 51 Einträge („1 älterer Eintrag“) → aufgenommen (K5); zwei schnelle Wechsel zwischen Aufgaben mit später Antwort → Bubble B1816 (verzögerter Fake); Doppelklick auf „Ältere laden“ → Bubble B1817.

**Umfang** (gezählt aus der WBS): F0161 7 Bubbles, Aufwand-Untergrenze 14 (7 × 2, Hypothese je Bubble), mit `2-4` bis 16 (1 × 4 + 6 × 2).

**Nachtrag 2026-12-16** (Karte #113, Lauf 113-planer-2, über `/anforderung review`; Grundlage PO `AI-Team/po-entscheidungen.md` Zeilen 587–588, Angriffsmatrix-I0113, A00180 Nachtrag): K3 nennt den Satz des Ausgliederns mit Nummer (`neueAufgabeNummer`) bei Sicht und ohne Nummer, Verweis und Id ohne Sicht; K5 nennt den Fokus auf dem ersten neu angehängten Eintrag, wenn „Ältere laden“ entfällt; Abschnitt „Zuordnung zur Angriffsmatrix“ neu; Offene Fragen, Abhängigkeiten und Vorbereitung (Artboard freigegeben) nachgezogen. Keine User Story geändert.
