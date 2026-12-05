---
id: R00055
status: Neu
datum: 2026-12-03
---

# R00055: Zuständige im Dialog wählen

## Beschreibung

Im Fenster „Neue Aufgabe“ findet die Anlegende Zuständige über die Personensuche, statt Kürzel auswendig zu kennen: Sie tippt einen Teil von Kürzel oder Name, sieht höchstens 20 passende Personen mit Name, Kürzel und Art (Agent, Mensch, abgebildet) und übernimmt eine davon per Pfeiltasten und Enter oder per Maus. Das Feld bleibt eine Liste von Kürzeln mit Komma; die Vorbelegung mit dem eigenen Kürzel und das direkte Tippen bekannter Kürzel bleiben wie bisher.

Zahlt ein auf: [Vision](R00000-vision.md) — Auftrag „Die Auswahl von Zuständigen sucht in den Personen, statt alle zu zeigen“, Zielbild 7 (vollständig per Tastatur, barrierefrei).

Die Anforderung klammert die Interaction **I0193** „Zuständige im Dialog wählen“ der WBS (Dialog D0010 Neue Aufgabe, Karte #194). Sie ist der zweite Verbraucher der Personensuche (I0191, R00038, ADR-0044) neben I0106 „Zuständige setzen“ im Aufgabenfenster.

### Domänenbezug
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md)
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)

„Zuständige“ fehlt im Domänenwissen weiter (wie in R00009 vermerkt).

## User Stories

### US-1
**Treffer statt Freitext**

Als Benutzerin `mi` (kein Superadmin), die eine Aufgabe für einen Agenten anlegt, möchte ich beim Tippen eines Namensteils die passenden Personen mit Name und Kürzel angeboten bekommen, damit ich kein Kürzel nachschlagen muss und nicht aus 300 Personen eine Liste durchsuche.

**Szenario: Treffer zu „ent“**
- **Gegeben** 300 Personen, darunter der Agent `entw` „Entwickler“, `ck` „Clara Kentner“ und `vl` „Vincent Lohr“; alle übrigen 297 enthalten „ent“ weder im Kürzel noch im Namen
- **Und** `mi` hat auf „Entwicklung“ den Dialog „Neue Aufgabe“ geöffnet; im Feld „Zuständige“ steht die Vorbelegung `mi`
- **Wenn** sie hinter `mi` „, ent“ tippt
- **Dann** bietet das Feld „Entwickler · entw · Agent“, „Clara Kentner · ck · Mensch“ und „Vincent Lohr · vl · Mensch“ in dieser Reihenfolge an
- **Und** die Ansage lautet „3 Treffer.“; keine der übrigen 297 Personen erscheint

**Szenario: mehr als 20 Treffer**
- **Gegeben** 25 Personen, deren Name „ent“ enthält
- **Wenn** `mi` „ent“ ins Feld „Zuständige“ tippt
- **Dann** bietet das Feld 20 Personen an, und die Ansage lautet „Mehr als 20 Treffer. Die ersten 20 werden angezeigt. Grenze die Suche ein.“

### US-2
**Wählen per Tastatur und Maus**

Als Benutzerin `mi`, die den Dialog ohne Maus bedient, möchte ich einen Treffer mit Pfeiltasten und Enter übernehmen und die Auswahl mit Esc schließen, ohne dabei versehentlich anzulegen oder den Dialog zu verlieren, damit das Anlegen per Tastatur so schnell bleibt wie heute.

**Szenario: Pfeil und Enter**
- **Gegeben** das Feld „Zuständige“ zeigt „mi, ent“ und bietet die drei Treffer aus US-1 an
- **Wenn** `mi` einmal Pfeil nach unten und dann Enter drückt
- **Dann** steht „mi, entw, “ im Feld, die Auswahl ist zu, der Dialog bleibt offen, und es ist noch keine Aufgabe angelegt
- **Und** nach Strg+Enter liegt die Aufgabe oben in „Zu erledigen“, ihre Karte nennt `mi` und `entw`

**Szenario: Esc schließt erst die Auswahl**
- **Gegeben** das Feld bietet die Treffer zu „ent“ an
- **Wenn** `mi` Esc drückt
- **Dann** ist die Auswahl zu, „mi, ent“ steht unverändert im Feld, und der Dialog ist offen
- **Und** ein zweites Esc schließt den Dialog ohne Aufgabe

### US-3
**Bekannte Kürzel weiter tippen**

Als Benutzerin `mi`, die die Kürzel ihres Teams kennt, möchte ich Kürzel wie bisher direkt eintragen und sofort anlegen, ohne einen Treffer wählen zu müssen, damit die Auswahl mich nicht bremst.

**Szenario: getippt ohne Wahl**
- **Gegeben** `mi` tippt „mi, ck“ und wählt keinen Treffer
- **Wenn** sie mit Strg+Enter anlegt, während die Auswahl noch offen ist
- **Dann** ist die Auswahl zu, und die Karte nennt `mi` und `ck`

**Szenario: unbekanntes Kürzel**
- **Gegeben** `mi` tippt „mi, xy“; es gibt keine Person `xy`
- **Wenn** sie anlegt
- **Dann** entsteht keine Aufgabe, am Feld „Zuständige“ steht „Mindestens ein Kürzel ist unbekannt.“, Titel und Kürzel bleiben stehen

### US-4
**Verlässliche Auswahl bei langsamer oder gestörter Suche**

Als Benutzerin `mi` möchte ich, dass die Auswahl immer zu dem passt, was gerade im Feld steht, und dass eine gestörte Suche das Anlegen nicht verhindert, damit ich nie eine falsche Person übernehme.

**Szenario: späte Antwort**
- **Gegeben** die Suche nach „e“ antwortet 2 s später als die Suche nach „ent“
- **Wenn** `mi` erst „e“ tippt und nach einer Pause „nt“ ergänzt
- **Dann** zeigt die Auswahl die drei Treffer zu „ent“ und behält sie, nachdem die Antwort zu „e“ eingetroffen ist

**Szenario: Suche nicht erreichbar**
- **Gegeben** die Personensuche antwortet mit einem Serverfehler
- **Wenn** `mi` „, ent“ tippt
- **Dann** steht am Feld der Hinweis „Die Suche ist gerade nicht erreichbar. Du kannst bekannte Kürzel trotzdem eingeben.“
- **Und** „mi, entw“ getippt lässt sich trotzdem anlegen

## Funktionale Anforderungen
- Das Feld „Zuständige“ sucht nach dem Kürzelstück, in dem der Cursor steht (Text zwischen den Kommas), über `GET /api/personen-suche`.
- Ein leeres Kürzelstück und eines über 64 Zeichen lösen keine Suche aus.
- Die Wahl eines Treffers ersetzt das Kürzelstück durch dessen Kürzel; ein schon eingetragenes Kürzel wird nicht doppelt eingetragen.
- Beim Öffnen der Auswahl ist kein Treffer aktiv; Pfeil nach unten aktiviert den ersten, Pfeil nach oben auf dem ersten nimmt die Aktivierung zurück (Fokus im Feld), Pfeil nach unten auf dem letzten bleibt dort.
- Ändert sich das Kürzelstück, schließt die Auswahl sofort, bis die Antwort zum neuen Stück eintrifft; es gibt keine Anzeige „Suche läuft“, und nie ist ein Treffer zu einem alten Stück wählbar.
- Jeder Treffer steht wörtlich „<Name> · <Kürzel> · <Art>“; die Art wie auf der Seite „Personen“ („Agent“, „Mensch“, „abgebildet“); für Hilfsmittel lautet der Optionstext „<Name>, <Kürzel>, <Art>“. Die Art bildet sich aus `art` und `mitBenutzer` des Treffers: `agent` → „Agent“; `human` mit `mitBenutzer` wahr → „Mensch“; `human` mit `mitBenutzer` falsch → „abgebildet“; fehlt `mitBenutzer` in einer Antwort, bleibt es bei „Mensch“ (PO #194, 2026-12-05).
- Die Personensuche liefert dafür je Treffer additiv `mitBenutzer` (Bedeutung und Name wie in `GET /api/personen`; R00038 berichtigt): `{treffer: [{kuerzel, name, art, mitBenutzer}], mehr}`; `anmeldename`, eine Id und der Anmeldetext kommen weiter nie vor; Reihenfolge, Grenze 20 und höchstens 21 gelesene Zeilen bleiben.
- Wortlaute (PO #194): Hilfetext „Kürzel oder Name tippen. Kürzel mit Komma trennen. Leer lassen für niemanden.“; Ansage in der Statuszeile außerhalb der Listbox „<n> Treffer.“, bei einem Treffer „1 Treffer.“; „Mehr als 20 Treffer. Die ersten 20 werden angezeigt. Grenze die Suche ein.“; „Keine Person gefunden. Versuche es mit einem anderen Kürzel oder Namen.“; „Die Suche ist gerade nicht erreichbar. Du kannst bekannte Kürzel trotzdem eingeben.“; Zeile „Esc schließt die Auswahl zuerst“ unter dem Feld nur bei offener Auswahl.
- Die Feldmeldungen des Servers (R00009, R00054) stehen wie bisher an der Stelle des Hilfetextes; die Statuszeile der Auswahl ist davon getrennt und erscheint nur mit offener Auswahl oder Hinweis.
- Enter auf einem Treffer wählt und legt nicht an; Enter ohne aktiven Treffer legt an wie bisher.
- Esc bei offener Auswahl schließt nur die Auswahl; Tab schließt sie ohne Wahl.
- Senden schickt den Feldtext so, wie er steht; Prüfung und Meldungen des Servers bleiben unverändert (R00009, R00044, R00054).
- Name und Kürzel fremder Personen erscheinen nur als Text.

## Nicht-funktionale Anforderungen
- Benutzerfreundlichkeit: Combobox nach dem WAI-ARIA-Muster „Combobox with listbox popup“ (Rolle, `aria-expanded`, `aria-activedescendant`, Ansage der Trefferzahl in einer Statuszeile); hell, dunkel, 360 und 320 px ohne abgeschnittene Auswahl.
- Performance: höchstens eine Suchanfrage je Eingabepause; je Suche höchstens 21 gelesene Zeilen (Grenze der Personensuche, B0427). Keine eigene Zeitgrenze im Gate.
- Sicherheit: kein neuer Weg, kein neues Recht; das zusätzliche Merkmal `mitBenutzer` der Suche zeigt `GET /api/personen` schon demselben Kreis (jeder Angemeldete, Sitzung oder Key), Anmeldename und Anmeldetext bleiben aus der Suche (PO #194, 2026-12-05); fremder Text nur über `textContent` (ADR-0044 Punkt 4, X00013).

## Akzeptanzkriterien

Ebene je Kriterium in Klammern (Vorschlag planer): Die Kriterien prüfen Tastatur, Fokus und DOM — Browser-Eigenes nach `gemeinsam/regeln.md` „Interactor je Interaction, E2E nur für den Hot Path“. Ein neuer Interactor entsteht nicht: Suche (`Personensuche`, I0191) und Anlegen (`AufgabeAnlegen`, I0094) sind gebaut und als Integration abgenommen; die Suche wächst nur um das Feld `mitBenutzer` (Kriterium „abgebildet“, Integration und API-Treiber).

### Treffer
- [ ] Gegeben 300 Personen, davon `entw` „Entwickler“, `ck` „Clara Kentner“ und `vl` „Vincent Lohr“ mit „ent“ in Kürzel oder Name, wenn `mi` im Dialog „Neue Aufgabe“ hinter ihrer Vorbelegung „, ent“ tippt, dann werden genau diese drei als „Entwickler · entw · Agent“, „Clara Kentner · ck · Mensch“ und „Vincent Lohr · vl · Mensch“ in dieser Reihenfolge angeboten (Kürzel-Anfang vor Name, I0191), die Ansage lautet „3 Treffer.“ (bei einem Treffer „1 Treffer.“), und keine der übrigen 297 erscheint (300 − 3 = 297); bei 25 Personen mit „ent“ im Namen werden 20 angeboten, und die Ansage lautet „Mehr als 20 Treffer. Die ersten 20 werden angezeigt. Grenze die Suche ein.“ (25 > 20); beim Öffnen ist kein Treffer aktiv, der erste Pfeil nach unten aktiviert den ersten; ohne Treffer lautet die Ansage „Keine Person gefunden. Versuche es mit einem anderen Kürzel oder Namen.“. (Browser)

- [ ] **Art „abgebildet“** (PO #194, 2026-12-05; Abnahme-Probe aus `194-ux-reviewer-1`): Gegeben drei gleichnamige Personen „Alex Beispiel“ — `ma` Mensch ohne Benutzer, `mb` Mensch mit Benutzer, `mc` Agent —, wenn `mi` im Feld „Zuständige“ nach dem Namen sucht („Alex“), dann nennen Anzeige und zugänglicher Optionsname die Arten „abgebildet“ (`ma`), „Mensch“ (`mb`) und „Agent“ (`mc`): „Alex Beispiel · ma · abgebildet“ bzw. „Alex Beispiel, ma, abgebildet“, ebenso `mb` mit „Mensch“ und `mc` mit „Agent“; heute rot bei `ma`, `mb` und `mc` sind die Kontrollen. Fehlt `mitBenutzer` in einer Antwort, steht bei `ma` „Mensch“. Die Suche selbst liefert für `ma` `mitBenutzer` falsch, für `mb` wahr, für `mc` falsch, jeder Treffer hat genau `kuerzel`, `name`, `art`, `mitBenutzer`, und kein Feld `anmeldename` und nicht der Anmeldename von `mb` kommt in der Antwort vor. (Browser für Anzeige und Optionsname; Unit bzw. Browser mit festgelegter Antwort für das fehlende Feld; Integrationstest und Akzeptanztest über den API-Treiber für die Suchantwort)

### Wählen
- [ ] Gegeben die Vorbelegung `mi` und die drei Treffer zu „ent“, wenn `mi` mit Pfeil nach unten „Entwickler“ ansteuert und Enter drückt, dann steht „mi, entw, “ im Feld, die Auswahl ist zu, der Dialog offen und noch keine Aufgabe angelegt; nach Strg+Enter nennt die Karte `mi` und `entw`; ein Klick auf „Clara Kentner“ setzt ebenso `ck`, und „JB“ getippt mit Wahl von „Jonas Bauer“ setzt `jb` in Kleinbuchstaben. (Browser)
- [ ] Gegeben die offene Auswahl zu „ent“, wenn `mi` Esc drückt, dann ist nur die Auswahl zu, „mi, ent“ steht unverändert, und der Dialog ist offen; ein zweites Esc schließt den Dialog ohne Aufgabe; Tab schließt die Auswahl ebenso ohne Wahl. (Browser)

### Getippt wie bisher
- [ ] Gegeben `mi` tippt „mi, xy“ ohne Wahl (es gibt keine Person `xy`), wenn sie mit Strg+Enter anlegt, auch bei offener Auswahl, dann entsteht keine Aufgabe, und am Feld steht „Mindestens ein Kürzel ist unbekannt.“; „mi, ck“ ohne Wahl legt die Aufgabe mit `mi` und `ck` an. (Browser; die Prüfung des Servers ist als Integration aus R00009 abgenommen)

### Veraltete Antworten und Störungen
- [ ] Gegeben die Suche nach „e“ antwortet 2 s später als die nach „ent“, wenn `mi` „e“ tippt und nach der Eingabepause „nt“ ergänzt, dann zeigt die Auswahl die drei Treffer zu „ent“ und behält sie nach dem Eintreffen der Antwort zu „e“; ändert sich das Stück, ist die Auswahl bis zur passenden Antwort zu (keine Anzeige „Suche läuft“, nie ein Treffer zu einem alten Stück); schließt sie den Dialog oder legt sie an, während eine Suche läuft, erscheint danach keine Auswahl. (Browser, gegen den echten Server mit verzögerter Antwort, mit Kontrollpaar ohne Verzögerung)
- [ ] Gegeben die Suche ist nicht erreichbar (Serverfehler oder Netzabbruch) bzw. eine Person heißt `<img src=x onerror=…>`, wenn `mi` „, ent“ bzw. „img“ tippt, dann steht am Feld der Hinweis „Die Suche ist gerade nicht erreichbar. Du kannst bekannte Kürzel trotzdem eingeben.“, und die Aufgabe mit getipptem „mi, entw“ wird trotzdem angelegt, bzw. der Name erscheint als Text, ohne dass ein Skript läuft. (Browser)

## Betroffene Verzeichnisstruktur

- Oberfläche: neues Modul `Source/KanbanE.Web/wwwroot/personen-auswahl.js` (Kürzelstück, Suche mit Wache, Combobox; I0106 nutzt es wieder), Verdrahtung in `aufgabe-neu.js`, Markup in `index.html`, Gestaltung in `aufgabe-neu.css` bzw. einer eigenen `personen-auswahl.css`.
- Logik und Server: Suchvertrag additiv um `mitBenutzer` (PO #194, 2026-12-05; R00038 berichtigt) — Treffer und Lesefrage der Personensuche im Topic `Personen` (`Source/KanbanE.BL/Personen/Verzeichnis/`: `Personentreffer`, `PersonenverzeichnisRepository`), Antwort in `Source/KanbanE.Web/Personen/Personenendpunkt.cs` samt API-Beschreibung; `POST /api/aufgaben` bleibt.
- Tests: `Source/KanbanE.AcceptanceTests/Testfaelle/Aufgaben/` (Browser), Modultest für das Kürzelstück wie B0128; Suche: `Source/KanbanE.BL.IntegrationTests/Personen/Verzeichnis/` und `Testfaelle/Personen/` mit Treiber `PersonenApi` (Antwortform mit `mitBenutzer`).

## Technische Überlegungen

### Ablauf
1. **Öffnen** des Dialogs: Vorbelegung wie bisher (`belegeZustaendigeVor`), Auswahl zu, Suchzustand leer.
2. **Eingabe** im Feld „Zuständige“:
   - 2.1 Kürzelstück am Cursor bestimmen (B0648); leer oder über 64 Einheiten → Auswahl zu, keine Anfrage.
   - 2.2 nach der Eingabepause `GET /api/personen-suche?q=<Stück>` mit neuer Kennung (B0649).
   - 2.3 Antwort mit alter Kennung oder nach Schließen/Senden → verwerfen.
   - 2.4 200 → Treffer zeigen, Zahl ansagen; 401 → Anmeldeseite; sonst Hinweis „Suche nicht erreichbar“.
3. **Bedienen** der Auswahl (B0650): ↓/↑ aktive Option; Enter oder Klick → Kürzelstück ersetzen (B0648), Auswahl zu, Fokus im Feld; Esc → nur Auswahl zu (`cancel` des `<dialog>` abfangen); Tab → Auswahl zu.
4. **Senden** (B0651): Auswahl zu, laufende Suche verwerfen, Feldtext unverändert über `zerlegeKuerzel` → `POST /api/aufgaben`.

Datenfluss der WBS (I0193, Vorplanung — welche Bubbles es am Ende werden, entscheidet der entwickler):

| Bubble | Eingabe → Ausgabe |
|---|---|
| B0648 Kürzelstück am Cursor bestimmen und ersetzen | Feldtext + Cursor → `Kuerzelstueck`; Feldtext + Stück + Kürzel → neuer Feldtext + Cursor |
| B0649 Personen zum Kürzelstück suchen | `Kuerzelstueck` → `GET /api/personen-suche` mit Kennung → `Personentreffer` oder Suchzustand |
| B0650 Trefferliste als Combobox bedienen | `Personentreffer` + Taste/Zeiger → Liste, aktive Option, Ansage; Wahl → Feldtext |
| B0651 Auswahl in den Dialog „Neue Aufgabe“ einbauen | Dialogzustand → Feld als Combobox; Senden unverändert |
| B0652 Testsprache, Treiber und Testfälle | Bausteine → Browser-Treiber (Dialog aus B0130, `Personenanlage` aus B0426) |
| B0896 Suchtreffer mit `mitBenutzer`, Art „abgebildet“ (Nacharbeit, PO #194 2026-12-05) | Suchtext → Treffer `{kuerzel, name, art, mitBenutzer}`; `art` + `mitBenutzer` → Art-Text „Agent“/„Mensch“/„abgebildet“ |

Artboard: `Dokumentation/Wireframes/D0010.dc.html` — für I0193 gelten die neuen Zustände des Felds „Zuständige“ (Auswahl offen mit aktivem Treffer, mehr als 20, keine Person gefunden, Suche nicht erreichbar) und der Hilfetext; gezeichnet vom gestalter (961cd68), frei gegeben vom product-owner mit Ergänzungen (PO #194, `AI-Team/po-entscheidungen.md`); der gezeichnete Zustand „Drei Treffer“ mit aktivem Entwickler zeigt den Zustand nach dem ersten Pfeil nach unten; die Gegen-Skizze `#zustaendige-auswahl-chips` ist Vergleich, kein Zustand.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `aufgabe-neu.js` bindet die Auswahl beim Öffnen an das Feld `aufgabe-zustaendige` und setzt sie bei Schließen und Senden zurück; `index.html` bekommt Liste, Statuszeile und Hinweis neben dem Feld.

- `kanbanE.personenAuswahl` (Modul, `personen-auswahl.js`) — Combobox für Kürzellisten über der Personensuche; eine Instanz je Feld.
  - `binde(feldDomElement, listeDomElement, statusDomElement)` → Auswahl mit `setzeZurueck()`, `schliesse()`, `istOffen()`
  - `kuerzelstueckAmCursor(text, cursor)` → `{ text, anfang, ende }` oder `null` (pur)
  - `ersetzeKuerzelstueck(text, stueck, kuerzel)` → `{ text, cursor }` (pur)
- Kennungswache als Zähler im Modul (wie `suchKennung` in `board-rechte.js`).

### Änderungen an bestehenden Klassen

- `aufgabe-neu.js`: `oeffne` (Auswahl zurücksetzen), `schliesse`/`close`-Hörer und `zeigeSenden` (Auswahl schließen, Suche verwerfen), `cancel`-Hörer (Esc bei offener Auswahl nicht als Dialog-Abbruch); `zeigeAntwortfehler` bleibt unberührt.
- `index.html`: Feld „Zuständige“ mit `role=combobox` und zugehöriger Liste, Statuszeile, Hinweis; Hilfetext nach Artboard.

### Bauhinweise für den entwickler

- **Reihenfolge mit #134** (I0134, `karte/134`, R00054): beide ändern `aufgabe-neu.js` und `D0010.dc.html`. #194 braucht #134 nicht und darf vorher bauen. #194 fasst `zeigeAntwortfehler` nicht an (dort setzt #134 die Meldung `zustaendige.stillgelegt`), #134 fasst das Feld-Markup nicht an. Wer als Zweiter auf `main` kommt, rebast und behält beide Teile; im Artboard sind beide Abschnitte Zusätze (Inhaltsverzeichnis und eigene `<section>`).
- **Stillgelegte** fehlen schon heute in der Suche (`StillgelegtAm IS NULL`, B0411); hier kein Filter und kein Test darauf, die Abweisung beim Anlegen gehört I0134.
- **Vorbild statt Kopie**: Combobox der Benutzersuche in `board-rechte.js` (`sucheJetzt`, `wendeSuchantwortAn`, `bildeSuchstatus`, `aria-activedescendant`) und `board-wechsel.js`; Gemeinsames in `personen-auswahl.js`, nicht ein drittes Mal kopieren. I0106 (Aufgabenfenster) bindet dasselbe Modul.
- **Tastenregister** (`tasten.js`, B0128): Strg+Enter und Umschalt+Strg+Enter bleiben Einträge des Orts `aufgabe-neu`; Pfeile, Enter und Esc der Auswahl behandelt das Feld selbst (`preventDefault`), ohne einen eigenen Dokument-Hörer.
- **Kürzel binär** (R00044, #201): die Wahl setzt das Kürzel aus der Antwort, wie es dort steht (klein); getippte Großbuchstaben bleiben getippt und werden wie bisher abgewiesen.
- **Prüfliste Oberfläche** (`AI-Team/entwickler.md`): veraltete Antworten (Kennungswache mit verzögerter älterer und sofortiger neuerer Anfrage), Fokus bleibt im Dialog, Senden einmal, späte Antworten nach dem Weggehen zeigen nichts, Fremdtext nur über `textContent`.
- Server-Code nur für das additive Feld `mitBenutzer` der Suche (B0896): Lesefrage, Treffer, Antwort, API-Beschreibung und die Tests der Suche (Integration, API-Treiber), in denen bisher „kein `mitBenutzer`“ geprüft wird — dort bleibt „kein `anmeldename`, kein Anmeldetext“; keine Migration, kein neuer Weg; keine Angriffsmatrix nötig (Merkmal ist über `GET /api/personen` schon demselben Kreis offen, PO #194, 2026-12-05).

## Tests

Nach `~/.claude/skills/test-pyramide/SKILL.md`.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- `kuerzelstueckAmCursor`, `ersetzeKuerzelstueck` — reine Textfunktionen, Modultest ohne Browser (Beispiele in B0648).

**Integration:** Suche mit `mitBenutzer` (B0896: Mensch ohne und mit Benutzer, Agent; höchstens 21 gelesene Zeilen bleiben); Anlegen (B0125) ist abgenommen.
**E2E:** alle Kriterien im Browser gegen das echte Programm (Tastatur, Fokus, DOM, Wache), je Kriterium ein Mutant, der rot wird (Enter sendet statt zu wählen, Esc schließt den Dialog, Wache aus, `innerHTML` statt `textContent`, Auswahl bleibt beim Senden offen).

## Abhängigkeiten
- Abhängig von: R00009 Aufgabe im Dialog anlegen (I0094, gruen), R00038 Personen im Browser — Personensuche (I0191, gruen, auf `main`; Suchvertrag 2026-12-05 um `mitBenutzer` berichtigt, gebaut in B0896).
- Berührt: R00044 Verweise per Primärschlüssel (I0196, auf `main`: Kürzel binär), R00054 Person stilllegen und zurückholen (I0134, `karte/134`: Meldung am Feld „Zuständige“).
- Blockiert: keine; I0106 Zuständige setzen kann das Modul wiederverwenden.

## Offene Fragen

Keine. Beide Fragen sind entschieden (PO #194, 2026-12-03, `AI-Team/po-entscheidungen.md`):

1. ~~Mehrfachauswahl als Text oder Chips~~ — entschieden: Option A, Vervollständigung im bisherigen Textfeld. Chips (B) werden nicht gebaut und nicht als Ausbaustufe geplant.
2. ~~Art im Treffer~~ — entschieden: ja, leise und rechtsbündig neben dem Kürzel (Name · Kürzel · Art).
3. ~~Art „abgebildet“ ohne Serveränderung~~ (Widerspruch „Art wie auf der Seite Personen“ ↔ „Server: keine Änderung“, UX-Review `194-ux-reviewer-1`) — entschieden (PO #194, 2026-12-05): Option A, Suchvertrag additiv um `mitBenutzer`; nicht „nur Mensch/Agent mit Folgekarte“ (B) und nicht „ohne Art“ (C).

## Manuelle Vorbereitungstätigkeiten
- Erledigt: Artboard D0010 um die Zustände des Felds „Zuständige“ ergänzt (gestalter, 961cd68), freigegeben durch den product-owner (PO #194).

## Manuelle Nachbereitungstätigkeiten
- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist, dass der Dialog „Neue Aufgabe“ Zuständige nur als getippte Kürzel annimmt: Wer das Kürzel eines Agenten nicht im Kopf hat, muss die Seite „Personen“ öffnen, suchen und zurückkehren, und ein Tippfehler endet erst beim Anlegen in „Mindestens ein Kürzel ist unbekannt.“. Wenn das Feld beim Tippen die Personensuche fragt und Name und Kürzel anbietet, dann findet die Anlegende die Person über das, was sie weiß (den Namen), und übernimmt das richtige Kürzel mit Enter, was dazu führt, dass Aufgaben im ersten Versuch bei der richtigen Person landen. Weil das Feld ein Kürzeltext bleibt und nur das Stück am Cursor ersetzt wird, ändern sich weder die Prüfung noch die Meldungen von R00009 und R00054, und die API wächst nur um das Merkmal `mitBenutzer` der Suche, das die Liste schon zeigt — der Hebel sitzt an der einen Stelle, an der heute das Wissen fehlt. Die Begrenzung auf 20 Treffer kommt aus der Suche selbst, sodass die Auswahl auch bei 300 oder 1000 Personen nie zum Verzeichnis wird.

## Missing-Docs
- WAI-ARIA Authoring Practices, Muster „Combobox“ (https://www.w3.org/WAI/ARIA/apg/patterns/combobox/) — im Projekt nicht abgelegt; die Vorbilder `board-rechte.js` und `board-wechsel.js` setzen es schon um.

## Notizen

### Optionen

| | A Vervollständigung im Textfeld (Empfehlung) | B Eingabe-Chips (M3 „Input chips“) | C Liste der Gewählten unter dem Feld |
|---|---|---|---|
| Was sich ändert | Feld bleibt Kürzel mit Komma, die Auswahl ersetzt das Stück am Cursor | Feld wird Chips plus Suchfeld; Vorbelegung `mi` als Chip | Suchfeld plus Liste mit „Entfernen“ je Person |
| Getippte Kürzel | gelten wie bisher (Fertig-Kriterium I0193) | brauchen eine Regel, wann Text zum Chip wird | brauchen dieselbe Regel |
| Meldungen R00009/R00054 | passen unverändert („Entferne das Kürzel“) | müssen auf Chips zeigen | müssen auf Zeilen zeigen |
| Tastatur | ein Feld, Pfeile, Enter, Esc | zusätzlich Rücktaste/Pfeil links in die Chips, Entfernen je Chip | zusätzlicher Tab-Halt je Zeile |
| Kollision mit #134 | gering (nur Verdrahtung) | hoch (Feld, Meldung, Artboard neu) | hoch |
| Bubbles | 5 | Hypothese 7–8 (Chips, Entfernen, Text-zu-Chip) | Hypothese 7 |

Entscheidung A (PO #194, wie die Empfehlung des planer): Sie erfüllt das Fertig-Kriterium („die Auswahl setzt das Kürzel, ein getipptes Kürzel ohne Auswahl wird weiter wie bisher geprüft“) mit der kleinsten Änderung, die Karte zeigt ohnehin Kürzel, und das Modul passt ebenso in I0106.

### Verworfene Alternativen und Abgrenzung (mit Zielknoten)
- **Option B Chips** — zeigt die Namen der Gewählten, ändert aber Feld, Meldungen und Artboard von #134 und braucht eine eigene Regel für getippten Text; entschieden (PO #194): nicht gebaut und nicht als Ausbaustufe geplant; die Gegen-Skizze bleibt als Vergleich im Artboard.
- **Option C Liste** — mehr Tab-Halte im Dialog, der per Tastatur in Sekunden bedient werden soll.
- **Stillgelegte abweisen und Meldung am Feld** → I0134 (#134, R00054); die Suche filtert sie schon (B0411).
- **Zuständige an einer bestehenden Aufgabe ändern** → I0106 (D0011, Aufgabenfenster), nutzt `personen-auswahl.js`.
- **`@jb` im Titel als Zuständige** → I0095 Schnelleingabe mit Kürzeln.
- **Kürzel ändern zwischen Wahl und Senden** → kein eigener Fall; endet in der bestehenden Meldung „Mindestens ein Kürzel ist unbekannt.“ (I0199, #202).
- **Übersicht der Tastenkürzel** → D0018.

### Berichtigung 2026-12-05 (PO #194)

Grund: Das UX-Review (`194-ux-reviewer-1`, Muss „abgebildet“ fehlt) zeigte einen Widerspruch der Anforderung — die Art sollte „wie auf der Seite Personen“ stehen, der Server aber unverändert bleiben, und die Suche lieferte das Merkmal nicht. Entscheidung des product-owner: Option A (`AI-Team/po-entscheidungen.md`, Zeile vom 2026-12-05 „Art „abgebildet“ in der Personenauswahl“, Commit 0bc83b1a; Bericht `194-product-owner-2`). Berichtigt sind: Funktionale Anforderungen (Abbildung der Art, Suchvertrag), Sicherheit, Akzeptanzkriterium „Art abgebildet“ (neu, mit der Abnahme-Probe des UX-Reviewers wörtlich: drei gleichnamige „Alex Beispiel“, `ma` abgebildet, `mb` Mensch, `mc` Agent; Anzeige und zugänglicher Optionsname), Verzeichnisstruktur („Logik und Server: keine Änderung“ → „Suchvertrag additiv um `mitBenutzer`“), Bauhinweise, Tests, Abhängigkeiten, Offene Fragen und die Wirkungskette. R00038 ist im selben Commit berichtigt. WBS: Bubble B0896 unter I0193.
