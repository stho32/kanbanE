---
id: R00109
status: Erledigt
datum: 2026-12-09
---

# R00109: Gleiche Boardtitel unterscheidbar machen

## Beschreibung

Seit R00104 dürfen zwei Boards denselben Titel tragen; die Adresse (Slug) bleibt dann das Einzige, was sie unterscheidet. Stehen in einer Liste der Oberfläche zwei Boards mit gleichem Titel, zeigt die Liste unter beiden die Adresse als Nebenzeile — im Board-Umschalter (zuletzt benutzt und Suchtreffer), in den Sätzen zu Boards ohne Administrator und bei den anderen Boards einer Aufgabe im Aufgabenfenster. Ein Board mit einmaligem Titel bleibt einzeilig; Reihenfolge, Fokus und Tastatur ändern sich nicht.

Zahlt ein auf: [Vision](R00000-vision.md) — schneller, sicherer Wechsel zwischen Boards ohne Verwechslung.

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Slug](../Dokumentation/Domaenenwissen/D00002-slug.md) (in der Oberfläche „Adresse“)
- [Zuletzt benutztes Board](../Dokumentation/Domaenenwissen/D00020-zuletzt-benutztes-board.md)
- [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Platz](../Dokumentation/Domaenenwissen/D00022-platz.md)

## User Stories

### US-1
**Gleichnamige Boards in jeder Liste unterscheiden**

Als Administratorin `mi`, die zwei Boards „Bau“ betreut, möchte ich in jeder Liste sehen, welches „Bau“ welches ist, damit ich nicht im falschen Board arbeite oder das falsche Board verwalte.

**Szenario: Umschalter mit zwei „Bau“**
- **Gegeben** `mi` sieht die Boards „Bau“ (`entwicklung`), „Bau“ (`personal`) und „Test“ (`test`), alle drei zuletzt benutzt
- **Wenn** sie den Umschalter öffnet
- **Dann** steht unter dem ersten „Bau“ die Adresse `entwicklung`, unter dem zweiten `personal`, unter „Test“ keine Adresse
- **Und** die Reihenfolge ist dieselbe wie ohne Nebenzeile

**Szenario: Boards ohne Administrator**
- **Gegeben** `jb` ist einziger Administrator von „Bau“ (`entwicklung`), „Bau“ (`personal`) und „Test“
- **Wenn** der Superadmin `jb` löscht
- **Dann** nennen die Statuszeile und die Zeile von `jb` je drei Sätze „Board „…“ verwaltest du, bis ein Admin benannt ist.“, die beiden „Bau“-Sätze mit Adresse `entwicklung` bzw. `personal`, der Satz zu „Test“ ohne

**Szenario: Aufgabenfenster**
- **Gegeben** die Aufgabe `entwicklung#1` liegt auf „Bau“ (`entwicklung`) und auf „Bau“ (`personal`) in „Zu erledigen“
- **Wenn** `mi` sie unter `#/board/entwicklung/aufgabe/…` öffnet
- **Dann** nennt das Fenster die andere Platzierung als „Bau“ mit Adresse `personal` und Spalte „Zu erledigen“

### US-2
**Fast gleiche Titel gelten als gleich**

Als `mi` möchte ich, dass „Bau“ und „bau“ als gleich erkannt werden, damit mich Groß-/Kleinschreibung oder Leerraum nicht täuschen.

**Szenario: Schreibweisen**
- **Gegeben** die sichtbaren Boards „Bau“ (`entwicklung`) und „bau“ (`personal`) und „Baum“ (`baum`)
- **Wenn** `mi` nach „bau“ sucht
- **Dann** zeigen „Bau“ und „bau“ die Adresse, „Baum“ nicht

### US-3
**Nachgeladene Treffer zählen mit**

Als `mi` möchte ich, dass ein gleichnamiges Board, das erst mit „Weitere Treffer“ erscheint, beide Einträge unterscheidbar macht, damit ich nicht das zuerst gezeigte für das einzige halte.

**Szenario: Zwilling auf Seite 2**
- **Gegeben** die Suche „lager“ liefert 21 Treffer: auf Seite 1 „Halle“ (`lager-halle`) und „Lager 01“ bis „Lager 19“, auf Seite 2 „Halle“ (`nord-lager`)
- **Wenn** `mi` „Weitere Treffer“ wählt
- **Dann** zeigen beide „Halle“ die Adresse; vor dem Nachladen zeigte „Halle“ (`lager-halle`) keine

### US-4
**Unsichtbares verrät nichts**

Als `jb`, Administrator eines Boards „Bau“, das `mi` nicht sieht, möchte ich, dass `mi` aus ihrer Liste nicht ablesen kann, dass es mein Board gibt, damit Sichtbarkeit nur über Rechte entsteht.

**Szenario: Zwilling ohne Recht**
- **Gegeben** `mi` sieht „Bau“ (`entwicklung`), `jb` hat „Bau“ (`baustelle`, angelegt als „Baustelle“, umbenannt), auf dem `mi` kein Recht hat
- **Wenn** `mi` nach „bau“ sucht
- **Dann** zeigt ihr einziger Treffer „Bau“ keine Adresse

### US-5
**Hilfstechnik und Fremdtext**

Als `mi` mit Bildschirmleser möchte ich die Adresse mit vorgelesen bekommen, damit ich gleichnamige Boards auch ohne Bild unterscheide.

**Szenario: Name der Option**
- **Gegeben** die zwei Boards „Bau“ aus US-1
- **Wenn** `mi` im Umschalter per ↓ die zweite Option erreicht
- **Dann** lautet ihr zugänglicher Name „Bau, Adresse personal“

**Szenario: Titel mit Markup**
- **Gegeben** zwei sichtbare Boards mit dem Titel `<img src=x onerror=alert(1)>`
- **Wenn** `mi` den Umschalter öffnet
- **Dann** stehen beide Titel wörtlich als Text da, je mit Adresse, und kein Bild wird geladen

## Funktionale Anforderungen
- Eine Liste von Boards zeigt die Adresse eines Eintrags genau dann, wenn ein anderer Eintrag derselben gezeigten Liste denselben Vergleichsschlüssel trägt.
- Vergleichsschlüssel: Titel nach Unicode-NFKC, Leerraumfolgen zu einem Leerzeichen, ohne Leerraum am Rand, kleingeschrieben (deutsch).
- Betroffen: Umschalter (zuletzt benutzt, Suchtreffer samt „Weitere Treffer“), Sätze zu Boards ohne Administrator (Zeile der gelöschten Person und Statuszeile), andere Platzierungen im Aufgabenfenster.
- Im Aufgabenfenster zählen alle Boards der Aufgabe zur Vergleichsmenge, auch das Board der Fensteradresse; die Adresse steht an den übrigen Platzierungen.
- Nummernkreise und Archivseite zeigen die Adresse weiter immer; keine andere Liste ändert sich.
- Eine Adresse, die die Slug-Regel verletzt, wird nie gezeigt; der Titel bleibt.

## Nicht-funktionale Anforderungen
- Sicherheit: Gleichheit nur über die gezeigte Liste (kein Auskunftskanal über unsichtbare Boards, ADR-0021); Titel nur als Text.
- Barrierefreiheit: Name aus dem Inhalt („Bau, Adresse entwicklung“), kein überschreibendes `aria-label`; Nebenzeile nicht nur über Farbe unterschieden, Kontrast ≥ 4,5:1 hell und dunkel.
- Darstellung: bei 360 px Breite scrollt nichts quer; eine Adresse mit 40 Zeichen bricht um, statt abgeschnitten zu werden.

## Akzeptanzkriterien

Testebene je Kriterium in Klammern: Einheit = reine Funktion im Browser ohne Server; Browser = Akzeptanztest gegen das echte Programm (Darstellung, Name, DOM-Sicherheit, Tastatur).

### Wann die Adresse erscheint
- [x] K1 (Browser) Gegeben die für `mi` sichtbaren, zuletzt benutzten Boards „Bau“ (`entwicklung`), „Bau“ (`personal`) und „Test“, wenn sie den Umschalter öffnet, dann zeigen beide „Bau“ ihre Adresse und „Test“ keine.
- [x] K2 (Browser) Gegeben dieselben Boards, wenn `mi` nach „bau“ sucht, dann zeigen beide Treffer „Bau“ ihre Adresse.
- [x] K3 (Browser) Gegeben `mi` hat nur „Bau“ (`entwicklung`) zuletzt benutzt, „Bau“ (`personal`) nie, wenn sie den Umschalter öffnet, dann zeigt „Bau“ in „Zuletzt benutzt“ keine Adresse (die Liste enthält nur ein „Bau“); sucht sie dann nach „bau“, zeigen beide Treffer die Adresse.
- [x] K4 (Browser) Gegeben `jb` ist einziger Administrator von „Bau“ (`entwicklung`), „Bau“ (`personal`) und „Test“, wenn der Superadmin `jb` löscht, dann tragen in der Statuszeile und in der Zeile von `jb` die beiden „Bau“-Sätze die Adresse und der „Test“-Satz keine, in der Reihenfolge der Antwort.
- [x] K5 (Browser) Gegeben `entwicklung#1` liegt auf „Bau“ (`entwicklung`) und „Bau“ (`personal`), wenn `mi` das Fenster unter der Adresse von `entwicklung` öffnet, dann zeigt die andere Platzierung „Bau“, Adresse `personal`, Spalte „Zu erledigen“; liegt die Aufgabe stattdessen auf „Bau“ und „Test“, zeigt „Test“ keine Adresse.
- [x] K6 (Browser) Gegeben ein einziges sichtbares Board „Bau“, wenn `mi` Umschalter und Suche „bau“ öffnet, dann zeigt „Bau“ in beiden keine Adresse.

### Vergleich
- [x] K7 (Einheit) Gegeben die Einträge „Bau“ (`entwicklung`), „bau “ (`personal`), „Test“ (`test`), wenn markiert wird, dann ergibt das [ja, ja, nein].
- [x] K8 (Einheit) Gegeben „Ｂａｕ“ (Vollbreite) und „Bau“, dann gleich; „Bau  Team“ (zwei Leerzeichen) und „bau team“, dann gleich; „Bau“ und „Baum“, dann ungleich.
- [x] K9 (Einheit) Gegeben eine leere Liste, dann ergibt das eine leere Antwort; ein einzelner Eintrag ergibt [nein]; ein Eintrag ohne Titel ergibt nein ohne Fehler.

### Sichtbarkeit und Nachladen
- [x] K10 (Browser) Gegeben `mi` sieht „Bau“ (`entwicklung`), `jb` hat „Bau“ (`baustelle`) ohne Recht für `mi`, wenn `mi` nach „bau“ sucht, dann zeigt ihr einziger Treffer keine Adresse.
- [x] K11 (Browser) Gegeben die Suche „lager“ mit 21 Treffern zu 20 je Seite — Seite 1: „Halle“ (`lager-halle`, angelegt als „Lager Halle“) und „Lager 01“ bis „Lager 19“ (Anfangstreffer), Seite 2: „Halle“ (`nord-lager`, angelegt als „Nord Lager“, Treffer nur im Slug) —, wenn `mi` „Weitere Treffer“ wählt, dann zeigen beide „Halle“ die Adresse; vorher zeigte „Halle“ auf Seite 1 keine.

### Unverändertes Verhalten
- [x] K12 (Browser) Gegeben die Suche „bau“ mit „Bau“ (`entwicklung`, zuerst angelegt), „Bau“ (`personal`), „Baum“, wenn `mi` ↓ und Enter drückt, dann öffnet sich `#/board/personal`; die Reihenfolge der Treffer ist dieselbe wie mit eindeutigen Titeln, die aktive Option bleibt beim Durchlaufen mit ↓ bis zum Ende ganz sichtbar.
- [x] K13 (Browser) Gegeben das Nachladen aus K11, dann sind Fokus und aktive Option dieselben wie beim gleichen Nachladen mit eindeutigen Titeln (heute: Fokus bleibt, wo er war; aktive Option ist die erste) — die Nebenzeile ändert daran nichts.

### Zugänglichkeit, Fremdtext, Darstellung
- [x] K14 (Browser) Gegeben die zwei „Bau“ aus K1, dann lautet der zugängliche Name der zweiten Option „Bau, Adresse personal“ und der von „Test“ „Test“.
- [x] K15 (Browser) Gegeben zwei sichtbare Boards mit dem Titel `<img src=x onerror=alert(1)>`, wenn `mi` den Umschalter öffnet, dann stehen beide Titel wörtlich als Text da, je mit Adresse, und das Dokument enthält kein von ihnen erzeugtes `img`.
- [x] K16 (Browser) Gegeben eine Breite von 360 px und zwei Boards „Bau“, eines mit einer Adresse aus 40 Zeichen, wenn `mi` den Umschalter öffnet, dann scrollt nichts quer und die Adresse ist vollständig lesbar (umgebrochen); hell und dunkel mit Kontrast ≥ 4,5:1.

## Betroffene Verzeichnisstruktur
Baustein in `Source/KanbanE.Web/wwwroot/board-eintrag.js` (neu, A00118) samt Einbindung in `index.html`; Aufrufer in `board-wechsel.js`, `personen-anmeldung.js`, `personen.js`, `aufgabe-felder.js`; Stil der Nebenzeile im CSS des Umschalters bzw. gemeinsam. Tests unter `Source/KanbanE.AcceptanceTests/Testfaelle/Boards/` (Browser) mit Treibern in `Treiber/`.

## Technische Überlegungen

### Ablauf
1. **Liste geladen** (Umschalter, Löschantwort, Aufgabe)
   - 1.1 `kanbanE.boardEintrag.markiereGleichnamige(eintraege)` → je Eintrag ja/nein
   - 1.2 je Eintrag `kanbanE.boardEintrag.baue(eintrag, { mitAdresse })`
2. **„Weitere Treffer“** hängt die Seite an und rechnet 1.1 über die ganze geladene Liste neu, dann Neuzeichnen ohne Fokuswechsel.

### Grobentwurf (Vorplanung — welche Bubbles es am Ende werden, entscheidet der Entwickler)

Datenfluss nach WBS I0240:
- B1082 `[{slug, titel}]` → `bool[]` (`markiereGleichnamige`, pur) — erster Test
- B1083 `{slug, titel}` + `{mitAdresse}` → Element (`baue`, Titel in `bdi`, Nebenzeile in `code` mit nur für Hilfstechnik sichtbarem „Adresse“)
- B1084 Umschalter: `boards` → markieren → `bildeOption` mit `baue`
- B1085 „Weitere Treffer“: geladene Liste → neu markieren → neu zeichnen
- B1086 Boards ohne Administrator: `verwaisteBoards` → markieren → Sätze
- B1087 Aufgabenfenster: `aufgabe.boards` → markieren über alle → Zeilen der übrigen
- B1088 Testsprache, Treiber, Testfälle

Artboards: `Dokumentation/Wireframes/D0007.dc.html` (Umschalter, zweizeilige Option — Nachtrag nötig), `D0008.dc.html` (Notiz „Optional bei Namensgleichheit“ wird feste Regel), `D0015.dc.html` (Boards ohne Administrator — Nachtrag), `D0011.dc.html` (Aufgabenfenster, andere Boards — Nachtrag).

**Wichtige Einstiegsstellen:** `zeichneOptionen`/`bildeOption` in `board-wechsel.js`; `verwaisteSaetze`/`verwaistesBoardsatz` in `personen-anmeldung.js`; `zeigeVerwaltungserfolg` in `personen.js`; `baueSpalte` in `aufgabe-felder.js`.

- `kanbanE.boardEintrag` (Modul, A00118) — Regel und Zeichnung eines Board-Eintrags
  - `markiereGleichnamige(eintraege) → boolean[]`
  - `baue(eintrag, { mitAdresse }) → Element`

### Änderungen an bestehenden Klassen
- `board-wechsel.js`: `zeichneOptionen` markiert, `bildeOption` nutzt `baue`; `role`, `id`, Klick, `aria-selected` bleiben im Aufrufer.
- `personen-anmeldung.js`: `verwaistesBoardsatz` nimmt den Eintrag statt nur des Titels; `personen.js` reicht die Liste.
- `aufgabe-felder.js`: Zeilen der anderen Platzierungen über `baue`.

## Tests
- **Einheit** (im Browser, ohne Server, über `page.EvaluateAsync` wie bei `kanbanE.aufgabeTeilaufgaben.pruefeText`): K7–K9, dazu `baue` (Name, Fremdtext, ungültiger Slug).
- **Integration**: entfällt — kein Server-Anteil, kein Interactor (reine Anzeigeregel im Client).
- **Browser-E2E**: K1–K6, K10–K16 gegen das echte Programm; begründet durch Darstellung, Zugänglichkeitsname, DOM-Sicherheit und Tastatur; der Umschalter liegt im Hot Path. Je Modul mindestens ein Test mit verzögert antwortendem Fake (Nachladen).
- **Gegeben**: zwei „Bau“ über Anlegen und Umbenennen (R00104; der Server speichert Titel getrimmt, Leerraum-Varianten also nur in der Einheit); Aufgabe auf zwei Boards über den Testweg `Zweitplatz` (es gibt noch keinen Weg über Oberfläche oder API).

## Abhängigkeiten
- Abhängig von: I0083 Board umbenennen (R00104, grün) — erst damit gibt es gleiche Titel.
- Blockiert: —

## Offene Fragen
Alle entschieden (product-owner #265 2026-12-09, `AI-Team/po-entscheidungen.md`, gleich der Empfehlung, nicht richtungsweisend):
- Adresse nur bei Gleichheit oder immer (Frage 1 aus 265-architekt-1): **entschieden** nur bei gleichem Titel in derselben sichtbaren Liste, nach dem Nachladen über die ganze geladene Liste neu gerechnet.
- Aufgabenfenster und Boards ohne Administrator im Umfang (Frage 2): **entschieden** ja; Nummernkreise und Archiv bleiben unverändert.
- Nachladeknopf der Umschalter-Suche (Frage 3): **entschieden** „Weitere Treffer“ bleibt (Bestand, R00013); US-3, Funktionale Anforderungen, K11 und Technische Überlegungen hier berichtigt.
- Artboard-Nachträge D0007, D0011, D0015, D0008 (Frage 4): **entschieden** freigegeben mit der Änderung „Weitere Boards“ → „Weitere Treffer“ in D0007.
- Aufgabenfenster: Board der Fensteradresse in der Vergleichsmenge (Frage 5, vorher Annahme): **entschieden** ja; es trägt selbst keine Adresse, nur die übrigen Platzierungen.

## Manuelle Vorbereitungstätigkeiten
- Artboard-Nachträge D0007, D0015, D0011 durch den gestalter, Freigabe product-owner, vor B1084.

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist R00104: ein Administrator kann „Entwicklung“ in „Bau“ umbenennen, obwohl schon ein „Bau“ existiert, und ab dann zeigt der Umschalter zweimal dasselbe Wort. Wer schnell wechselt, wählt nach dem Titel — trifft er das falsche Board, legt er Aufgaben dort an oder verwaltet nach dem Löschen einer Person das falsche Board. Zeigt jede Liste bei Gleichheit die Adresse, dann trägt jeder Eintrag wieder ein eindeutiges Merkmal, und die Wahl ist ohne Öffnen sicher. Der Hebel liegt in der Anzeige und nicht beim Umbenennen selbst, weil gleiche Titel erlaubt bleiben sollen (R00104) und die Adresse in jeder Antwort schon mitkommt. Nur bei Gleichheit statt immer, damit der Umschalter im Normalfall einzeilig bleibt und so viele Boards zeigt wie heute.

## Missing-Docs
- Keine Glossarzeile, dass „Adresse“ in der Oberfläche den Slug meint, außer dem Synonym in D00002.

## Notizen

**Verworfene Alternativen** (A00118, Entscheidung 1):
- Adresse immer: halbiert im Umschalter die sichtbaren Zeilen und stört den schnellen Wechsel; vom product-owner verworfen (Frage 1, 2026-12-09).
- Server liefert ein Feld „Titel doppelt“: vier Antworten ändern sich, Gleichheit hinge an der Sichtbarkeit je Anfrage (Auskunft über Unsichtbares) und liefe an Seitengrenzen doch auseinander.

**Außerhalb des Umfangs:** verwechselbare Schriftzeichen (Homoglyphen); Live-Nachzeichnen offener Listen beim Umbenennen durch Dritte (wie heute erst beim nächsten Lesen).

**Umfang** (gezählt, WBS I0240): 7 Bubbles, Aufwand je Bubble 2 bzw. 2-4 — 5 × 2 + 2 × (2-4) = 14–18 Einheiten Untergrenze nach der Zählregel des Skills; bis Bubble geplant.
