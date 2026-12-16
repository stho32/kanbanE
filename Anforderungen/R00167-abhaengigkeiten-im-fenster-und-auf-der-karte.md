---
id: R00167
status: Neu
datum: 2026-12-16
---

# R00167: Abhängigkeiten im Fenster und auf der Karte

## Beschreibung

Auf dem Board sieht jeder an der Karte, dass sie auf eine andere Aufgabe wartet („wartet auf #3“). Im Aufgabenfenster steht im Kopf, auf welche offenen Vorgänger die Aufgabe wartet, und die Ansicht „Details“ bekommt den Abschnitt „Abhängigkeiten“ mit „Braucht“, „Wird gebraucht von“ und „Verwandt mit“, in dem man Aufgaben eingibt und entfernt.

Diese Anforderung klammert das Feature F0155 (Karte K2 von I0109). Sie baut auf den Wegen und Lesefeldern aus R00166 (F0154) auf und ändert an ihnen nichts.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (vollständige Oberfläche, Mensch und Agent gleichberechtigt), Zielbild 3 (Abhängigkeiten als eigene Beziehung).

### Domänenbezug
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md), [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md), [Board](../Dokumentation/Domaenenwissen/D00001-board.md), [Abschlussspalte](../Dokumentation/Domaenenwissen/D00004-abschlussspalte.md), [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)

Begriffe und Wortlaute sind bindend (PO #109 (6)–(8)); Zeichen, Symbol, Farbe und Anordnung zeichnet der gestalter (Artboards D0011 und D0007).

## User Stories

### US-1
**Sehen, worauf eine Karte wartet**

Als Entwicklerin `mi` auf dem Board „Entwicklung“ möchte ich an der Karte sehen, auf welche offenen Aufgaben sie wartet, damit ich keine Karte anfange, deren Voraussetzung fehlt.

**Szenario: Zeichen an der Karte**
- **Gegeben** `#1` braucht `#3`, `#5` und `#8`, alle offen
- **Wenn** `mi` das Board „Entwicklung“ öffnet
- **Dann** trägt die Karte `#1` „wartet auf #3, #5, #8“ ohne Titel

**Szenario: Vorgänger erledigt**
- **Gegeben** `#1` braucht nur `#3`, `#3` liegt in der Erledigt-Spalte
- **Wenn** `mi` das Board öffnet
- **Dann** trägt `#1` kein Zeichen

### US-2
**Abhängigkeiten im Fenster pflegen**

Als Entwicklerin `mi` mit `bearbeiten` auf „Entwicklung“ möchte ich im Fenster von `#1` Vorgänger, Nachfolger und verwandte Aufgaben eingeben und entfernen, damit ich die Reihenfolge ohne API festhalten kann.

**Szenario: Vorgänger eingeben**
- **Gegeben** das Fenster von `#1` ist in der Ansicht „Details“ offen
- **Wenn** `mi` unter „Braucht“ „Login“ tippt und `#3 Login reparieren` wählt
- **Dann** steht `#3 Login reparieren` unter „Braucht“, der Kopf zeigt „wartet auf #3 Login reparieren“ und die Karte `#1` „wartet auf #3“

**Szenario: Kreis abgewiesen**
- **Gegeben** `#3` braucht schon `#1`
- **Wenn** `mi` unter „Braucht“ von `#1` `#3` wählt
- **Dann** steht an der Eingabe „#3 braucht schon (direkt oder über andere Aufgaben) #1. Das ergäbe einen Kreis.“, die Eingabe bleibt stehen, nichts ist geändert

### US-3
**Eingeladene lesen nur**

Als `jb`, eingeladen auf „Entwicklung“, möchte ich die Abhängigkeiten einer Aufgabe sehen, ohne sie ändern zu können, damit ich verstehe, worauf gewartet wird.

**Szenario: ohne Bedienelemente**
- **Gegeben** `#1` braucht `#3`
- **Wenn** `jb` das Fenster von `#1` öffnet
- **Dann** sieht er den Abschnitt „Abhängigkeiten“ mit `#3`, aber kein Eingabefeld und kein Entfernen

## Funktionale Anforderungen

- Karte: „wartet auf“ mit höchstens drei Nummern aufsteigend, ab vier Vorgängern „und n weitere“; ohne offenen Vorgänger kein Zeichen.
- Fensterkopf: in jeder Ansicht je offenen sichtbaren Vorgänger „wartet auf #n <Titel>“ als Verweis auf dessen Fenster.
- Abschnitt „Abhängigkeiten“ in „Details“ mit drei Gruppen, Hilfesatz, Eingeben (Suche nach Nummer oder Titel, nur Sichtbares) und Entfernen.
- Eingeben unter „Wird gebraucht von“ setzt, dass die gewählte Aufgabe die offene braucht; das Recht gilt an der gewählten.
- Jede Abweisung erscheint als Meldung an der Eingabe, die Eingabe bleibt.
- Wortlaute zusätzlich zu PO #109 (6)–(9): fehlendes Recht an der gewählten Aufgabe „Du darfst Aufgabe #<n> nicht bearbeiten.“ (PO (10)); verwandt mit sich selbst „Eine Aufgabe kann nicht mit sich selbst verwandt sein.“ (PO (12)); Überlast (503) „Gerade zu viel los, versuche es gleich noch einmal. Nichts wurde geändert.“ (PO (13)).
- Ort und Form (PO (12), (13)): jede Meldung als `role="alert"` an der Eingabe der Gruppe (Braucht, Wird gebraucht von, Verwandt mit), beim Entfernen in der Meldungsstelle der Gruppe; die Eingabe bleibt stehen und ist sofort wieder bedienbar, der Fokus wird nicht verschoben; nach einer Überlast kein selbsttätiges Wiederholen, kein Zähler, keine Zahl im Text.

## Nicht-funktionale Anforderungen

- Benutzerfreundlichkeit: Tastatur, 320 px bis Desktop, hell und dunkel, Kontrast nach A0001; Meldungen als `role="alert"`.
- Sicherheit: Titel fremder Aufgaben nur als Text, an jeder Stelle (Kopf, Gruppen, Trefferliste, Meldungen); Meldungen nur aus festen Texten und den Nummern, die der Nutzer gewählt hat, nie aus dem Antwortkörper des Servers; unsichtbare Aufgaben erscheinen weder in der Suche noch an Karte oder Fenster.

## Akzeptanzkriterien

**Abnahme aus der Angriffsmatrix** (`Dokumentation/Sicherheit/Angriffsmatrix-I0109.md`, Gruppe G8): jede Muss-Zeile gehört mit ihrer Abnahme-Probe im Wortlaut der Matrix zur Abnahme; die Matrix bleibt der eine Ort der Probe. Zuordnung: K1, K3, K4, K5 — Z90 (Titel als Text, gezählt mit Positivkontrolle) · K7 — Z91 (Meldung nie aus dem Antwortkörper) · K5 — Z92 (Suche nur Sichtbares) · K8 — Z93 (Eingeladener; der direkte API-Aufruf bleibt 403) · K4 — Z95 (Hilfesatz fest). Sollte: Z94.

### Karte
- [ ] **K1** Gegeben `#1` braucht die offenen `#8`, `#3`, `#5`, wenn das Board angesehen wird, dann trägt die Karte „wartet auf #3, #5, #8“; mit fünf offenen Vorgängern „wartet auf #3, #5, #8“ und sichtbar „+2“ mit dem zugänglichen Namen „wartet auf #3, #5, #8 und 2 weitere“; ohne offenen Vorgänger kein Zeichen; nie ein Titel (Browser)
- [ ] **K2** Gegeben `#1` braucht nur `personal#5`, das `mi` nicht sieht, wenn `mi` das Board ansieht, dann trägt `#1` kein Zeichen und keine Nummer (Browser)

### Fenster
- [ ] **K3** Gegeben `#1` braucht die offene `#3 Login reparieren` und die erledigte `#4`, wenn `mi` das Fenster von `#1` in einer beliebigen Ansicht öffnet, dann steht im Kopf genau „wartet auf #3 Login reparieren“, und Folgen öffnet das Fenster von `#3` (Browser)
- [ ] **K4** Gegeben dieselbe Lage, wenn `mi` die Ansicht „Details“ öffnet, dann zeigt der Abschnitt „Abhängigkeiten“ die Gruppen „Braucht“, „Wird gebraucht von“, „Verwandt mit“ in dieser Reihenfolge, `#4` gedämpft als „#4 erledigt“ und den Satz „Eine Aufgabe gilt als erledigt, wenn sie auf jedem ihrer Boards in der Erledigt-Spalte steht oder archiviert ist.“ (Browser)

### Pflegen
- [ ] **K5** Gegeben das Fenster von `#1`, wenn `mi` unter „Braucht“ nach „Login“ oder „3“ sucht, dann bietet die Auswahl nur Aufgaben, die `mi` sieht, und nie `#1` selbst; die Wahl von `#3` setzt die Kante, Entfernen löst sie; Abschnitt, Kopf und Karte zeigen den neuen Stand ohne Neuladen (Browser)
- [ ] **K6** Gegeben das Fenster von `#3`, wenn `mi` unter „Wird gebraucht von“ `#1` wählt, dann braucht danach `#1` `#3`; hat `mi` an `#1` kein `bearbeiten`, steht an der Eingabe „Du darfst Aufgabe #1 nicht bearbeiten.“ (die Nummer aus ihrer Wahl, nie aus der Antwort des Servers), und nichts ist geändert (Browser)
- [ ] **K7** Gegeben eine Abweisung (Kreis, 21. Vorgänger, Nachfolger voll, zu verzweigt, nicht gefunden, mit sich selbst verwandt), wenn `mi` die Aufgabe wählt, dann steht die Meldung im Wortlaut von R00166 (K1, K4, K8, K9) an der Eingabe, die Eingabe bleibt stehen und nichts ist geändert; antwortet der Server 503 `abhaengigkeit.beschaeftigt`, steht beim Eingeben an der Eingabe der Gruppe und beim Entfernen in der Meldungsstelle der Gruppe „Gerade zu viel los, versuche es gleich noch einmal. Nichts wurde geändert.“, und das Fenster sendet keinen weiteren Aufruf von selbst (Zähler gesendeter Aufrufe = 1) (Browser)

### Rechte und fremde Änderung
- [ ] **K8** Gegeben `jb` eingeladen und `mi` mit offenem Fenster von `#1`, wenn `jb` das Fenster öffnet, dann sieht er den Abschnitt ohne Eingabe und ohne Entfernen; wenn ein Agent mit Key „factory“ `#1` braucht `#3` setzt, zeigt das offene Fenster von `mi` und die Karte `#1` den neuen Stand ohne Neuladen, und ein ungespeicherter Titelentwurf im Fenster bleibt gültig (Browser)

## Betroffene Verzeichnisstruktur

Oberfläche in `Source/KanbanE.Web/wwwroot/` (Fenster der Aufgabe, `board-sicht.js` für die Karte); kein neuer Weg, keine Migration; Tests in den Browser- und Akzeptanztests des Fensters und des Boards.

## Technische Überlegungen

Vorplanung (WBS F0155, B1794–B1799): Kartenzeichen → Fensterkopf → Abschnitt lesend → Eingeben und Entfernen → Stand und fremde Änderung → Testfälle. Artboards: `Dokumentation/Wireframes/D0011.dc.html` (Abschnitt „Abhängigkeiten“ in „Details“ und Kopfzeile) und `Dokumentation/Wireframes/D0007.dc.html` (Kartenzeichen) — der gestalter zeichnet sie vor dem Bau mit allen Zuständen, 320 px, hell und dunkel; das Bild ist Vorgabe, kein Kriterium.

### Ablauf
1. Board-Antwort `wartet` → Kartenzeichen.
2. Leseantwort `abhaengigkeiten` + `darfBearbeiten` → Kopfzeilen und Abschnitt.
3. Eingabe → Suche (nur Sichtbares) → `PUT`/`DELETE` des Elementwegs → Stand aus der Antwort oder Meldung.
4. Meldung `aufgabe.geaendert` der eigenen Aufgabe → Nachlesen.

### Grobentwurf
Abschnitt als Teil der Ansicht `details` (keine neue Ansicht, `Ansichtenliste` unberührt); Suche wie die Auswahl der Zuständigen; Fremdtext nur über Textknoten.

### Änderungen an bestehenden Klassen
Fenster der Aufgabe (Kopf, Ansicht „Details“), `baueKarte` in `board-sicht.js`.

## Tests

Browser-Tests mit verzögertem Fake (2 s) für Eingeben und Entfernen, zwei Sitzungen für die fremde Änderung; Hot Path: setzen und entfernen im Fenster, Zeichen auf der Karte. Ereignisgenau warten, nicht im Raster pollen.

## Abhängigkeiten
- Abhängig von: R00166 (F0154, rot), I0099 (gruen), I0103 (Fenster, Stand, `darfBearbeiten`)
- Blockiert: R00168 (F0156)

## Umfang
F0155: 6 Bubbles, Aufwand je 2 bzw. 2-4 (gezählt aus der WBS).

## Offene Fragen
- keine (erledigt 2026-12-16: K6-Wortlaut PO #109 (10))

## Manuelle Vorbereitungstätigkeiten
- Artboards D0011 und D0007 (gestalter), Freigabe durch den product-owner.

## Manuelle Nachbereitungstätigkeiten
- Testaufgabe im Demo-Board „Zum Test“ (Director).

## Warum löst diese Anforderung das Problem? (Pflicht)

Mit R00166 wissen API und Agenten, worauf eine Aufgabe wartet, Menschen auf dem Board aber nicht. Wenn die Karte „wartet auf #3“ trägt und das Fenster die Abhängigkeiten zeigt und pflegen lässt, dann sieht ein Mensch beim Blick aufs Board, welche Karte er noch nicht anfangen soll, und kann die Reihenfolge ohne API festhalten. Das erfüllt den Betreiberauftrag „eingeben und verwalten“ für Menschen genauso wie für Agenten (Zielbild 1). Der Hebel ist die Oberfläche, weil das Verhalten darunter mit R00166 schon steht.

## Missing-Docs
- keine

## Notizen

Verworfen: eigene Ansicht „Abhängigkeiten“ im Fenster (ändert die Ansichtenliste, ADR-0120 Oberfläche); Titel auf der Karte (kein Platz, Fremdtext bleibt im Fenster). Nicht Umfang: „#3 archiviert“ (F0157), Nummer unsichtbarer Vorgänger (I0092), Weckruf bei Zustandswechsel des Vorgängers (R00168).

Nachtrag 2026-12-16 (planer, Lauf 109-planer-2) nach der Angriffsmatrix I0109 (Muss-Zeilen Z90–Z93, Z95 als Abnahme, Zuordnung oben) und PO #109 (10), (12), (13): Wortlaute mit Ort und Form in den Funktionalen Anforderungen, K6 auf den Sollwortlaut, K7 um „mit sich selbst verwandt“ und Überlast erweitert, Nicht-funktionale Anforderung Sicherheit geschärft; Offene Frage erledigt. Die Nachzeichnung von D0011 (zwei neue Meldungen) macht der gestalter ohne neue Freigabe (PO (12), (13)); Umfang unverändert (F0155: 6 Bubbles).
