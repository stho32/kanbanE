---
id: R00142
status: Erledigt
datum: 2026-12-14
---

# R00142: Tastenkürzel ein- und ausschalten

## Beschreibung

Ein angemeldeter Benutzer schaltet die Tastenkürzel aus einzelnen Zeichen und die Folgen wie `g p` für sein Konto aus und wieder ein: unter „Anzeige“ im Kontomenü oder in der Kürzelhilfe. Ausgeschaltet löst an keinem Ort und in keinem Browser eine einzelne Zeichentaste etwas aus; Kombinationen mit Strg oder Alt sowie Tab, Esc, Enter und Pfeile wirken weiter, und die Hilfe mit dem Schalter bleibt ohne Zeichentaste erreichbar. Vorgegeben ist „an“; die Wahl wirkt sofort und springt zurück, wenn sie nicht gesichert werden kann.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 7 „vollständig per Tastatur, barrierefrei“ (WCAG 2.1.4 „Character Key Shortcuts“, Level A).

### Domänenbezug
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md)
- [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md)

„Kürzel“ meint in dieser Anforderung immer ein **Tastenkürzel**, nie das Kürzel einer Person ([D00041](../Dokumentation/Domaenenwissen/D00041-kuerzel.md)); Benutzer werden mit ihrem Kürzel genannt (`sa`, `mi`, `jb`). **Zeichenkürzel** heißt ein Tastenkürzel, von dem mindestens ein Teil ein einzelnes Zeichen ohne Strg oder Alt ist (`b`, `n`, `?`, `g p`, im Aufgabenfenster `e b s k m`).

## User Stories

### US-1
**Zeichenkürzel ausschalten**

Als Bearbeiterin `mi`, die mit Sprachsteuerung arbeitet, möchte ich die Tastenkürzel aus einzelnen Zeichen ausschalten, damit ein gesprochenes Wort nicht ungewollt Aktionen auslöst.

**Szenario: Ausschalten wirkt sofort und überall**
- **Gegeben** `mi` ist angemeldet, ihre Tastenkürzel sind „an“ (Vorgabe), sie sieht das Board „Entwicklung“
- **Wenn** sie unter „Anzeige“ im Kontomenü den Schalter „Einzelne Zeichen und Folgen“ auf „aus“ stellt und danach `b`, `n` und `g p` drückt
- **Dann** öffnet sich weder der Board-Umschalter noch „Neue Aufgabe“ noch die Seite „Benutzer“
- **Und** nach der Anmeldung in einem anderen Browser ist der Schalter dort „aus“, und dieselben Tasten bewirken nichts

**Szenario: Kombinationen und benannte Tasten bleiben**
- **Gegeben** die Tastenkürzel von `mi` sind „aus“, sie hat „Neue Aufgabe“ über den Knopf geöffnet und den Titel „Bericht prüfen“ eingegeben
- **Wenn** sie `Strg+Enter` drückt
- **Dann** ist die Aufgabe „Bericht prüfen“ angelegt
- **Und** im Aufgabenfenster von `entwicklung#1` bewegt Tab den Fokus, und Esc schließt das Fenster

**Szenario: Sichern schlägt fehl**
- **Gegeben** die Tastenkürzel von `mi` sind „an“, und der Server kann die Wahl nicht sichern
- **Wenn** sie den Schalter auf „aus“ stellt
- **Dann** steht „Nicht gespeichert“ mit „Tastenkürzel bleiben an.“, der Schalter steht wieder auf „an“
- **Und** `b` öffnet den Board-Umschalter

### US-2
**Keine Zeichentaste an irgendeinem Ort**

Als Bearbeiterin `mi` mit ausgeschalteten Tastenkürzeln möchte ich mich darauf verlassen, dass an keinem Ort eine einzelne Zeichentaste etwas auslöst, damit ich nicht jede Seite einzeln prüfen muss.

**Szenario: Aufgabenfenster**
- **Gegeben** die Tastenkürzel von `mi` sind „aus“, sie ist für `entwicklung#1` nicht zuständig und hat dessen Aufgabenfenster offen
- **Wenn** sie `e`, `b`, `s`, `k` und `m` drückt
- **Dann** ist kein Feld in Bearbeitung, `mi` ist nicht Zuständige, und nichts ist gesendet
- **Und** Esc schließt das Aufgabenfenster

**Szenario: Folge beginnt nicht**
- **Gegeben** die Tastenkürzel von `mi` sind „aus“, sie sieht das Board „Entwicklung“
- **Wenn** sie `g` drückt
- **Dann** erscheint keine Marke „g …“, und ein folgendes `p` öffnet nichts

### US-3
**Die Wahl hängt am Konto**

Als Bearbeiterin `mi`, die an zwei Geräten arbeitet, möchte ich, dass meine Wahl an meinem Konto gespeichert ist und nur sie ändert, damit ich sie nicht je Gerät treffen muss und mein Thema erhalten bleibt.

**Szenario: Wahl gilt in jeder Sitzung von `mi`, nicht für `jb`**
- **Gegeben** `mi` hat das Thema „Dunkel“ gewählt, `jb` hat nie etwas gewählt
- **Wenn** `mi` die Tastenkürzel ausschaltet
- **Dann** nennt jede Sitzung von `mi` die Tastenkürzel „aus“ und das Thema „Dunkel“
- **Und** `jb` hat weiter „an“

**Szenario: Ungültige Änderung**
- **Gegeben** die Tastenkürzel von `mi` sind „an“
- **Wenn** eine Änderung mit dem Wert `"false"` (Text statt Wahrheitswert) oder mit der Angabe zweimal eintrifft
- **Dann** wird sie abgewiesen, und die Tastenkürzel von `mi` sind weiter „an“

### US-4
**Zurückschalten ohne Zeichentaste**

Als Bearbeiterin `mi`, die nur Tab, Enter und Esc benutzt, möchte ich den Schalter über die Kürzelhilfe erreichen, damit ich die Kürzel wieder einschalten kann, obwohl `?` ausgeschaltet ist.

**Szenario: Kontomenü öffnet die Hilfe am Schalter**
- **Gegeben** die Tastenkürzel von `mi` sind „aus“
- **Wenn** sie nur mit Tab und Enter im Kontomenü „Tastenkürzel“ wählt
- **Dann** öffnet sich die Kürzelhilfe, der Fokus liegt auf dem Schalter „Einzelne Zeichen und Folgen“ im Zustand „aus“
- **Und** die Liste nennt weiter alle Kürzel, die Zeichenkürzel mit dem Zusatz „aus“, `Strg+Enter` ohne Zusatz

**Szenario: Beide Schalter zeigen dasselbe**
- **Gegeben** die Kürzelhilfe von `mi` ist über das Kontomenü geöffnet, die Tastenkürzel sind „aus“
- **Wenn** sie mit der Leertaste auf „an“ stellt und die Hilfe mit Esc schließt
- **Dann** zeigt der Schalter unter „Anzeige“ „an“, und `b` öffnet den Board-Umschalter

**Szenario: `?` öffnet zum Nachlesen**
- **Gegeben** die Tastenkürzel von `mi` sind „an“
- **Wenn** sie `?` drückt
- **Dann** liegt der Fokus auf der Überschrift „Tastenkürzel“, und der Schalter ist mit Tab erreichbar

## Funktionale Anforderungen
- Die Wahl „Tastenkürzel an/aus“ gilt je Benutzer, ist ohne gespeicherte Wahl „an“ und gilt in jeder Sitzung und jedem Browser des Benutzers.
- Eine Änderung der Wahl ändert nur diese Wahl; das Thema bleibt, und gleichzeitige Änderungen verschiedener Vorlieben gehen nicht verloren.
- Eine Änderung mit falschem Typ, doppelter, unbekannter oder fehlender Angabe wird abgewiesen, ohne etwas zu ändern.
- Ob ein Tastenkürzel ein Zeichenkürzel ist, folgt aus seiner Tastenkombination; es gibt keine zweite Liste, die gepflegt werden muss.
- Ausgeschaltet lösen Zeichenkürzel und Folgen nichts aus; Kombinationen mit Strg oder Alt, benannte Tasten und Tasten an einem Bedienelement mit Fokus wirken weiter.
- Die Kürzelhilfe trägt den Schalter, ist über das Kontomenü ohne Zeichentaste erreichbar und nennt bei „aus“ alle Kürzel, die Zeichenkürzel mit Zusatz „aus“.
- Die Wahl wirkt sofort; scheitert das Sichern, kehren Schalter und Wirkung zum letzten gesicherten Stand zurück, und „Nicht gespeichert“ steht sichtbar.

## Nicht-funktionale Anforderungen
- Barrierefreiheit: WCAG 2.1.4 Level A durch Abschalten; Schalter mit Zustandswort „an“/„aus“ (ohne Farbe lesbar), Meldung „Nicht gespeichert“ wird angesagt; der Rückweg geht nur mit Tab, Enter und Esc.
- Sicherheit: kein neuer Weg und kein neues Recht; der Schalter ist eine Bedienhilfe, kein Schutz. Die Eingabeform des bestehenden Wegs zum Ändern der Vorlieben wird strenger (Typ, doppelte Angaben); die für I0254 ergänzten Zeilen der Angriffsmatrix-I0163 gelten als Abnahme.
- Breite: Schalter in „Anzeige“ und in der Hilfe bei 360 und 1120 px, hell und dunkel, ohne Querscrollen.

## Akzeptanzkriterien

### Wahl je Benutzer (F0109)
- [x] Gegeben `mi` hat nie eine Wahl getroffen, wenn ihre Vorlieben gelesen werden, dann sind die Tastenkürzel „an“.
- [x] Gegeben `mi` hat das Thema „Dunkel“, wenn sie die Tastenkürzel ausschaltet, dann nennt eine zweite Sitzung von `mi` „aus“ und „Dunkel“, und `jb` hat weiter „an“.
- [x] Gegeben `mi` hat „an“, wenn eine Änderung mit `"false"`, `1` oder `null` als Wert, mit doppelter Angabe, mit einer unbekannten Angabe oder ohne Angabe eintrifft, dann wird sie als ungültige Anfrage abgewiesen, und `mi` hat weiter „an“.
- [x] Gegeben ein Benutzer ohne gespeicherte Vorlieben, wenn gleichzeitig das Thema „Hell“ und „Tastenkürzel aus“ gesetzt werden, dann gelten danach beide (eine gespeicherte Wahl mit „Hell“ und „aus“), keine Änderung scheitert.
- [x] Gegeben ein Zugang mit Key statt Sitzung, wenn er die Tastenkürzel ändern will, dann wird er abgewiesen (Sitzung erforderlich).

### Wirkung an jedem Ort (F0110)
- [x] Gegeben die Tastenkürzel sind „aus“, wenn an Board, Aufgabenfenster, „Benutzer“, „Alle Boards“, „Einrichten“ und „Neue Aufgabe“ die Taste jedes dort registrierten Zeichenkürzels gedrückt wird, dann löst keines aus; mit „an“ lösen dieselben aus (Abtastung über alle registrierten Kürzel, nicht über Beispiele).
- [x] Gegeben die Tastenkürzel sind „aus“, wenn `g` gedrückt wird, dann beginnt keine Folge, und ein folgendes `p` bewirkt nichts.
- [x] Gegeben die Tastenkürzel sind „aus“, wenn `Strg+Enter` in „Neue Aufgabe“ oder Esc im Aufgabenfenster gedrückt wird, dann wirken sie wie bei „an“.
- [x] Gegeben ein Kürzel `x`, das später registriert wird, wenn die Tastenkürzel „aus“ sind, dann löst `x` nichts aus, ohne dass eine Liste angepasst wird.

### Schalter (F0111)
- [x] Gegeben `mi` mit „an“ am Board, wenn sie unter „Anzeige“ auf „aus“ stellt, dann bewirken `b`, `n` und `g p` sofort nichts, ohne Neuladen.
- [x] Gegeben `mi` hat in einem Browser „aus“ gewählt, wenn sie sich in einem anderen Browser anmeldet, dann ist der Schalter dort „aus“, und `b`, `n`, `g p` bewirken nichts.
- [x] Gegeben das Sichern scheitert, wenn `mi` von „an“ auf „aus“ stellt, dann steht „Nicht gespeichert“ mit „Tastenkürzel bleiben an.“, der Schalter steht auf „an“, und `b` wirkt.
- [x] Gegeben `mi` hat „aus“, wenn sie nur mit Tab und Enter im Kontomenü „Tastenkürzel“ wählt, dann liegt der Fokus in der Kürzelhilfe auf dem Schalter, und mit der Leertaste und Esc ist „an“ gewählt und die Hilfe geschlossen.
- [x] Gegeben `mi` hat „an“, wenn sie `?` drückt, dann liegt der Fokus auf der Überschrift der Kürzelhilfe.
- [x] Gegeben `sa` hat „aus“ und öffnet die Kürzelhilfe am Board, wenn er die Liste liest, dann stehen `n`, `b`, „g dann b“, „g dann p“, „g dann e“ und `?` mit dem Zusatz „aus“ da und nichts fehlt gegenüber „an“.
- [x] Gegeben `mi` stellt den Schalter in der Kürzelhilfe um, wenn sie danach „Anzeige“ öffnet, dann zeigt der Schalter dort denselben Stand.

## Betroffene Verzeichnisstruktur
Server: Migration in `Source/KanbanE.BL/Migrationen/`, Topic Vorlieben in `Source/KanbanE.BL/Vorlieben/` (`VorliebenSetzen`, `Vorliebenfeld`, `Anzeigevorlieben`, `IVorliebenzugriff`, `VorliebenRepository`), Adapter in `Source/KanbanE.Web/Vorlieben/` und die `Werantwort`. Oberfläche in `Source/KanbanE.Web/wwwroot/`: `tasten.js`, `vorlieben.js`, `anzeige.js`, `kuerzelhilfe.js`, `anmeldung.js`. Tests in `Source/KanbanE.AcceptanceTests/Testfaelle/Vorlieben/` (API, Integration, Browser des Schalters) und `Testfaelle/Oberflaeche/` (`Treiber/Tastenprobe.cs`, Abtasttest).

## Technische Überlegungen

### Ablauf
1. **Lesen** — `GET /api/wer` liefert `vorlieben: { thema, tastenkuerzel }`; `vorlieben.anwenden(satz)` setzt den Schalter und `tasten.setzeZeichenkuerzel`; ein fehlendes Feld heißt „an“
2. **Wählen** — Schalter in „Anzeige“ oder in der Hilfe
   - 2.1 sofort anwenden: Zustand des Felds, Register, beide Schalter (ein Beobachter)
   - 2.2 `PATCH /api/wer/vorlieben` mit nur `{ "tastenkuerzel": false }`; eine Reihe je Feld, die jüngste Wahl gewinnt
   - 2.3 Fehler (nicht 200, Antwort passt nicht): zurück auf den letzten bestätigten Stand, Register mit, Ereignis `nicht-gespeichert` mit `feld`
3. **Tastendruck** — `verarbeiteTaste` verwirft bei „aus“ jeden Eintrag mit `zeichen` vor dem Folgenstart; Umlegen verwirft eine laufende Folge
4. **Server** — `VorliebenSetzen` prüft Form und Typ vor jedem Zugriff, `VorliebenRepository` ändert nur die gesendeten Spalten

### Grobentwurf (Vorplanung, Bubbles B1445–B1456 der WBS; welche es am Ende werden, entscheidet der entwickler)

**Wichtige Einstiegsstellen:** Migration `0046_benutzervorliebe_tastenkuerzel.sql` (Nummer beim Bau über `main` und alle `karte/*` neu prüfen, I0069 legt ebenfalls eine Spalte an); Interactor `VorliebenSetzen` und `PATCH /api/wer/vorlieben`; Tastenregister `tasten.js` (A00034); `vorlieben.js` (A00108); Kürzelhilfe `kuerzelhilfe.js` (A00149); Kontomenü in `anmeldung.js`.

F0109 Wahl „Tastenkürzel“ je Benutzer sichern und lesen:
- B1445 Migration Spalte `Tastenkuerzel` — Schema 0045 → Schema mit `Tastenkuerzel BIT NOT NULL DEFAULT 1`
- B1446 Änderung prüfen: mehrere typisierte Felder — gesendete Felder → Teiländerung oder Ablehnung
- B1447 Teiländerung speichern — `BenutzerId` + Teiländerung → vollständiger Satz
- B1448 `GET /api/wer` und `PATCH` nennen `tastenkuerzel` — Sitzung + Körper → Antwort bzw. Ablehnung

F0110 Ausgeschaltete Zeichenkürzel lösen an keinem Ort aus:
- B1449 Register: Zeichenkürzel ableiten — Eintrag → Eintrag mit `zeichen`
- B1450 Register: Schalter für Zeichenkürzel — keydown, Schalter → ausgelöster Eintrag oder keiner
- B1451 Register: „aus“ in `geltende()` und `registrierte()` — Register-Zustand → Zeilen mit `ausgeschaltet`
- B1452 Abtasttest „kein Zeichenkürzel bei aus“ — Orte × Einträge × Schalter → Abweichungsliste (leer)

F0111 Schalter „Tastenkürzel“ in „Anzeige“ und in der Kürzelhilfe:
- B1453 `vorlieben.js` je Feld — Wahl bzw. Satz → Zustand je Feld, Register, Ereignis
- B1454 Gruppe „Tastenkürzel“ in „Anzeige“ — Wahl → `kanbanE.vorlieben`
- B1455 Schalterzeile der Kürzelhilfe, Fokus je Öffnungsweg — Öffnungsweg, Feld → Zeile, Fokus, Zusatz „aus“
- B1456 Testfall „Aus in einem anderen Browser“ — drei Browserkontexte → Befund

Elemente:
- `Vorliebenfeld` (DTO, immutable) — gesendetes Feld mit Name, Art des Werts und Wert (Text oder Wahrheitswert)
- `Vorliebenaenderung` (DTO, immutable) — Teiländerung `{ Thema?, Tastenkuerzel? }`, mindestens eines gesetzt
- `VorliebenSetzen` (Interactor, Integration) — prüft Form und Typ, setzt die Teiländerung
  - `Task<Vorliebenergebnis> SetzeAsync(int benutzerId, IReadOnlyList<Vorliebenfeld> felder, CancellationToken ct)`
- `IVorliebenzugriff` (Ressource) — `Task<Anzeigevorlieben> SetzeAsync(int benutzerId, Vorliebenaenderung aenderung, DateTimeOffset jetzt, CancellationToken ct)`
- `Anzeigevorlieben` (DTO) — `Thema`, `Tastenkuerzel`
- `tasten` (Register, bestehend) — neu `setzeZeichenkuerzel(an)`, `registrierte()`; Eintrag mit abgeleitetem `zeichen`; `geltende()` mit `ausgeschaltet`
- `vorlieben` (Browser-Modul, bestehend) — Zustand je Feld, `tastenkuerzel()`, `waehleTastenkuerzel(an)`; `beobachte` liefert `{ art, feld, … }`
- `kuerzelhilfe.oeffne({ aufSchalter })` (bestehend, erweitert)

Entscheidung und Varianten: [ADR-0096](../Dokumentation/ADRs/0096-tastenkuerzel-ein-und-ausschalten-spalte-je-benutzer-wirkung-im-register-aus-der-kombination-abgeleitet-patch-mit-mehreren-typisierten-feldern-schalter-in-anzeige-und-kuerzelhilfe.md), Aspekt [X00016](../Dokumentation/Architektur/Aspekte/X00016-ein-zeichen-kuerzel.md), Bausteine A00034, A00107, A00108, A00149 (Abschnitte „Soll (I0254, ADR-0096)“). Artboard: `Dokumentation/Wireframes/D0018.dc.html`, Abschnitte `#anzeige-tasten` (an, aus, Speicherfehler mit Rücksprung) und `#kh-tasten` (an, aus, Speicherfehler, Fokus je Öffnungsweg); freigegeben vom product-owner 2026-12-14 mit Änderung: `d` entfällt überall, der Absatz „Nur als Kennzeichnungsbeispiel … `d` aus“ in `#kh-tasten` gilt nicht, die Wortlaute sind fest.

### Änderungen an bestehenden Klassen
- `VorliebenSetzen`, `Vorliebenfeld`, `Anzeigevorlieben`, `IVorliebenzugriff`, `VorliebenRepository`: mehrere typisierte Felder, Teiländerung
- `Vorliebenendpunkt`, `Vorliebenantwort`, `Werantwort`: Feld `tastenkuerzel`, Weitergabe von Typ und doppelten Angaben; Protokollzeile mit den gesendeten Feldnamen
- `tasten.js`: `zeichen`, `setzeZeichenkuerzel`, `ausgeschaltet` in `geltende()`, `registrierte()`; `registriere` weist unbekannte Modifikatoren ab
- `vorlieben.js`: Zustand je Feld; `anzeige.js`: Gruppe „Tastenkürzel“; `kuerzelhilfe.js`: Schalterzeile, Zusatz „aus“, `aufSchalter`; `anmeldung.js`: Kontomenü-Eintrag ruft `oeffne({ aufSchalter: true })`; `aria-keyshortcuts` mit Ein-Zeichen-Wert bei „aus“ entfernt

## Tests
Ebenen je Kriterium (Vorschlag; der entwickler nennt die gewählte im Bericht):
- **Wahl je Benutzer**: Einheit gegen den Interactor `VorliebenSetzen` mit Fake-Zugriff (Form, Typ, Doppelte, 0 Zugriffe bei Ablehnung); Integration gegen SQL Server (Migration, Teiländerung, Rennprobe); Akzeptanztest über den API-Treiber für Sitzung, Key, Statuscodes, Körpergrenze.
- **Wirkung an jedem Ort**: Einheit im Browser ohne Programm über die `Tastenprobe` (Ableitung, Schalter, Folge, `geltende()`) mit Mutant „Folgenpräfix nicht geprüft“; Browser-Abtasttest im Programm als Allquantor mit Positivkontrolle (Browser-Eigenes: echte Tasten).
- **Schalter**: Modultest `vorlieben.js` mit verzögert antwortendem Fake; Browser-Tests für Schalter, Fokus je Öffnungsweg, Meldung, Breite; ein E2E-Testfall für den Kriteriumssatz „anderer Browser“. Wächter gegen Rückschritt beim Thema: `ThemaStartBrowserTests`, `ThemaImAnderenBrowserTests`.
- Erster Test der Karte: B1449 in der `Tastenprobe`.

## Umfang
Gezählt aus der WBS (Richtwerte, ungemessen):
- F0109: 4 Bubbles · 2 klar (2 h je) · 2 unklar (2–4 h je)
- F0110: 4 Bubbles · 3 klar · 1 unklar
- F0111: 4 Bubbles · 2 klar · 2 unklar
- I0254 gesamt: 12 Bubbles · Rest 14 h klar + 10–20 h unklar · keine Ausbaustufe

## Abhängigkeiten
- Abhängig von: I0161 Hauptnavigation und Seitenkürzel (grün, R00139); I0162 Kürzelhilfe (grün, R00140); I0163 Thema und Anzeige-Vorlieben je Benutzer (grün, R00099)
- Innerhalb: F0111 braucht F0109 und F0110; F0109 und F0110 sind parallel baubar
- Blockiert: keine Interaction. I0069 „Signale oben“ hängt sich an denselben mehrfeldigen Weg und dieselbe Tabelle; wer später auf `main` kommt, nummeriert die Migration neu und führt die Feldliste zusammen.

## Offene Fragen
- keine an den Auftraggeber. Vor dem Bau: der security-reviewer ergänzt die Angriffsmatrix-I0163 um die Zeilen für I0254 (Typstrenge, doppelte Felder, Teilfeld-Rennen); sie sind Fertig-Kriterium von B1446–B1448.

## Manuelle Vorbereitungstätigkeiten
- keine

## Manuelle Nachbereitungstätigkeiten
- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute löst jede einzelne Zeichentaste außerhalb von Eingabefeldern eine Aktion aus (`b`, `n`, `g p`, `?`, im Aufgabenfenster `e b s k m`), und niemand kann das abstellen; wer mit Sprachsteuerung arbeitet, löst damit ungewollt Aktionen aus, was WCAG 2.1.4 auf Level A verbietet. Wenn das Tastenregister selbst aus der Kombination erkennt, was ein Zeichenkürzel ist, und es bei „aus“ verwirft, dann wirkt der Schalter auf alle heutigen und künftigen Kürzel an der einen Stelle, durch die sie alle laufen, ohne dass ein Modul daran denken muss. Weil die Wahl am Konto gespeichert ist, gilt sie in jedem Browser, und Hilfstechnik muss sie nicht je Gerät treffen. Der Zugang über das Kontomenü mit Fokus auf dem Schalter verhindert, dass sich jemand ausschließt, wenn `?` selbst aus ist. Der Hebel liegt im Register und nicht in den Modulen: eine Abfrage in jedem Modul liefe beim nächsten Kürzel auseinander, und nur der Abtasttest über alle registrierten Einträge macht das prüfbar.

## Missing-Docs
- keine

## Notizen
- „Umbelegen“ (die zweite Möglichkeit aus WCAG 2.1.4) ist nicht Umfang; die Ableitung im Register ist der Ansatzpunkt für später.
- Ein zweiter Tab desselben Browsers übernimmt die Wahl erst beim nächsten Seitenstart oder Anmelden (ADR-0096, akzeptierte Schwäche 1); kein Kriterium verlangt mehr.
- Der Schalter gilt je Benutzer, nicht je Gerät (ADR-0096, akzeptierte Schwäche 4).
- `d` gibt es nicht (PO #162 (3), Freigabe #298): kein `d` im Bau, in Tests, im Hilfetext oder in Beispieldaten.
- Verworfene Alternativen (ADR-0096): Wahl nur im Gerätespeicher, weil sie in einem anderen Browser nicht gälte; eine JSON-Spalte für alle Einstellungen, weil ADR-0060 sie verworfen hat; jedes Modul fragt die Wahl selbst ab, weil eine vergessene Stelle unbemerkt wirksam bliebe; Einträge bei „aus“ aus- und einhängen, weil das Register zustandsbehaftet und rennanfällig würde; Fokus beim Öffnen immer auf dem Schalter, weil das Nachlesen über `?` die Überschrift braucht (PO #298 (2)).
