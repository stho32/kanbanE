---
id: R00094
status: Neu
datum: 2026-12-05
---

# R00094: Benutzer auf der gemeinsamen Seite verwalten und anlegen — Zeilenaktionen, „+ Benutzer“ mit Art, Ende der alten Benutzerverwaltung

## Beschreibung

Der Superadmin verwaltet Anmeldungen dort, wo er sie sieht: auf der Seite „Benutzer“ (R00093) setzt er in der Zeile ein Passwort neu, liest den Verlauf und löscht einen Benutzer. Jeder Angemeldete legt dort über einen Dialog „+ Benutzer“ mit Art eine Person an — der Superadmin zusätzlich einen Menschen mit Anmeldung. Danach führen die Einstellungen der Instanz und alte Lesezeichen auf diese Seite, und die bisherige Benutzerverwaltung entfällt.

Die Anforderung setzt ADR-0057 (Betreiber 2026-12-05, Variante A, Festlegungen 1, 4 und 5) für das Verwalten um. **Keine neuen Wege, keine Migration**: die Dialoge rufen die bestehenden Wege (`PUT …/passwort`, `DELETE /api/benutzer/{kuerzel}`, `GET …/verlauf`, `POST /api/benutzer`, `POST /api/personen`), der Server entscheidet die Rechte wie bisher.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 2 (ein Superadmin für die Instanz), Leitplanke 3 (ein Weg für Rechte über die REST-API) und 6 (Mensch und Agent gleichberechtigt). Kein Widerspruch zur Vision.

### Domänenbezug
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Erstpasswort](../Dokumentation/Domaenenwissen/D00043-erstpasswort.md)
- [Instanzrecht](../Dokumentation/Domaenenwissen/D00044-instanzrecht.md)

## User Stories

„Die sechs Personen“ wie in R00093: `sa` (Superadmin, `superadmin`), `mi` „Mira Imhof“ (`mira`), `jb` „Jonas Bauer“ (`jbauer`), der Mensch ohne Anmeldung `pk` „Paula Koch“, der Agent `entw` „Entwickler“ und `al` „Alma Lind“ (`alind`, Benutzer gelöscht).

### US-1

**Der Superadmin verwaltet eine Anmeldung in ihrer Zeile**

Als Superadmin, dem Jonas Bauer sein Passwort vergessen hat, möchte ich in seiner Zeile auf der Seite „Benutzer“ ein neues Erstpasswort setzen, damit ich dafür nicht die Seite wechseln muss.

**Szenario: Passwort setzen, Verlauf, Löschen**
- **Gegeben** die sechs Personen; ich bin als Superadmin angemeldet
- **Wenn** ich bei „Jonas Bauer“ „Passwort setzen“ wähle und ein neues Erstpasswort sende
- **Dann** meldet sich `jbauer` damit an und muss es zuerst ändern
- **Und** „Verlauf“ bei „Jonas Bauer“ nennt danach „Passwort neu gesetzt“ mit dem Superadmin und dem Zeitpunkt; bei „Alma Lind“ öffnet „Verlauf“ auch nach dem Löschen
- **Und** „Löschen“ bei „Mira Imhof“ beendet ihre Anmeldung: ihre Zeile zeigt „gelöscht“ und steht nur noch unter „Stillgelegte“

**Szenario: Wo die Aktionen stehen**
- **Gegeben** die sechs Personen
- **Wenn** der Superadmin bzw. `mi` die Seite öffnet
- **Dann** sieht der Superadmin „Passwort setzen“ und „Löschen“ nur bei `mi` und `jb`, „Verlauf“ bei `sa`, `mi`, `jb`, `al`, bei `pk` und `entw` keine der drei; `mi` sieht keine der drei in keiner Zeile

### US-2

**Anlegen in einem Dialog mit Art**

Als Superadmin, der eine neue Kollegin aufnimmt, möchte ich auf der Seite „Benutzer“ über „+ Benutzer“ die Art „Mensch mit Anmeldung“ wählen und Kürzel, Name, Anmeldename und Erstpasswort angeben, damit ich alle Arten an einem Ort anlege.

**Szenario: Drei Arten**
- **Gegeben** die sechs Personen; ich bin als Superadmin angemeldet
- **Wenn** ich „+ Benutzer“ wähle, „Mensch mit Anmeldung“, Kürzel `lw`, Name „Lea Wolf“, Anmeldename `lwolf` und ein Erstpasswort sende
- **Dann** steht „Lea Wolf“ mit Anmeldung „mit“ in der Liste, und `lwolf` meldet sich an und muss das Passwort ändern
- **Und** mit „Mensch ohne Anmeldung“, `ub` „Udo Berg“ steht „Udo Berg“ mit Anmeldung „ohne“ in der Liste, mit „Agent“, `pruef` „Prüfagent“ steht „Prüfagent“ als Agent da

**Szenario: Mira sieht zwei Arten**
- **Gegeben** `mi` ist angemeldet
- **Wenn** sie „+ Benutzer“ wählt
- **Dann** bietet der Dialog nur „Mensch ohne Anmeldung“ und „Agent“

**Szenario: Kürzel vergeben**
- **Gegeben** es gibt `pk`
- **Wenn** der Superadmin „Mensch mit Anmeldung“ mit Kürzel `pk`, Name „Paul Kurz“, Anmeldename `pkurz` sendet
- **Dann** steht am Kürzel in Worten, dass es vergeben ist, Name und Anmeldename bleiben im Dialog, und es gibt keinen Benutzer `pkurz`

### US-3

**Ein Ort für den Superadmin**

Als Superadmin, der aus Gewohnheit in die Einstellungen der Instanz geht, möchte ich über „Benutzer“ dort auf dieselbe Seite kommen, damit es keinen zweiten Ort mit anderem Stand gibt.

**Szenario: Eintrag und Lesezeichen**
- **Gegeben** ich bin als Superadmin in den Einstellungen der Instanz
- **Wenn** ich „Benutzer“ wähle oder das Lesezeichen `#/instanz/benutzer?q=bauer&seite=2` öffne
- **Dann** zeigt kanbanE die Seite „Benutzer“ mit dem Suchtext „bauer“ auf Seite 1 und „Jonas Bauer“

## Funktionale Anforderungen

- Zeilenaktionen „Passwort setzen“, „Verlauf“, „Löschen“ auf der Seite „Benutzer“ nach den Regeln der bisherigen Benutzerverwaltung: nur in Zeilen mit Benutzer, „Passwort setzen“ und „Löschen“ nicht beim Superadmin und nicht bei Gelöschten; erkannt am Merkmal Superadmin, nie am Kürzel; nur für den Superadmin.
- Die bestehenden Dialoge (Passwort setzen, Löschen mit Hinweis auf verwaiste Boards, Verlauf) werden eingehängt, nicht neu gebaut; nach einer Aktion lädt die Liste neu und der Fokus kehrt auf den Knopf bzw. die Zeile zurück.
- Ein Dialog „+ Benutzer“ ersetzt „+ Person“ und „Benutzer anlegen“: Art „Mensch mit Anmeldung“ (nur bei Instanzrecht), „Mensch ohne Anmeldung“, „Agent“; Felder je Art; Wechsel der Art behält Kürzel und Name; genau eine Anfrage an den passenden bestehenden Weg; jeder Fehlercode beider Wege wird zur Meldung am Feld oder allgemein.
- Der Eintrag „Benutzer“ der Einstellungen der Instanz führt auf `#/benutzer`; `#/instanz/benutzer…` leitet um (Suchtext bleibt, Seite 1, Filter „Alle“); die alte Liste, Suche und Maske der Benutzerverwaltung entfallen.
- `GET /api/benutzer`, `GET /api/benutzer-suche` und alle Schreibwege bleiben unverändert.

## Nicht-funktionale Anforderungen

- Sicherheit: keine neue Zugriffsgrenze — die Oberfläche zeigt nur an, der Server weist wie bisher ab (403 für `mi` an allen Wegen der Benutzerverwaltung).
- Darstellung: Tastatur, hell und dunkel, 360 und 320 px; Wortlaute aus dem Artboard D0015, Abschnitte „Benutzer“ und „Benutzer anlegen“.

## Akzeptanzkriterien

In Klammern die vorgeschlagene Testebene; die endgültige nennt der entwickler. Heute rot: die Seite „Benutzer“ hat diese Aktionen und diesen Dialog nicht.

### In der Zeile verwalten (I0234)
- [ ] **K1** Gegeben die sechs Personen, wenn der Superadmin bzw. `mi` die Seite öffnet, dann stehen die drei Aktionen genau wie in US-1 „Wo die Aktionen stehen“ — abgetastet über alle sechs Zeilen beider Sichten. (Browser)
- [ ] **K2** Gegeben die sechs Personen, wenn der Superadmin bei `jb` ein neues Erstpasswort setzt, dann meldet sich `jbauer` damit an und muss es ändern, `jb` zeigt „muss Passwort ändern“, und „Verlauf“ bei `jb` nennt „Passwort neu gesetzt“ mit dem Superadmin. (Browser; Anmeldung über den API-Treiber)
- [ ] **K3** Gegeben die sechs Personen, wenn der Superadmin `mi` löscht, dann zeigt ihre Zeile „gelöscht“, sie steht nur unter „Stillgelegte“, `mira` kann sich nicht mehr anmelden, und „Verlauf“ bleibt bei `mi` erreichbar. (Browser; Bestand der Wege)
- [ ] **K4** Gegeben `mi` angemeldet, wenn sie die drei Wege der Benutzerverwaltung direkt ruft, dann kommt wie bisher 403. (API, Bestand)

### Anlegen mit Art (I0235)
- [ ] **K5** Gegeben die sechs Personen, wenn der Superadmin über „+ Benutzer“ `lw` „Lea Wolf“ (`lwolf`, Mensch mit Anmeldung), `ub` „Udo Berg“ (Mensch ohne Anmeldung) und `pruef` „Prüfagent“ (Agent) anlegt, dann stehen sie mit Anmeldung „mit“, „ohne“ bzw. als Agent in der Liste, und `lwolf` muss beim ersten Anmelden das Passwort ändern; je Anlegen geht genau eine Anfrage, auch bei Doppelklick und 2 s langsamem Server. (Browser mit Anfragezähler)
- [ ] **K6** Gegeben `mi` angemeldet, wenn sie „+ Benutzer“ wählt, dann bietet der Dialog nur „Mensch ohne Anmeldung“ und „Agent“. (Browser)
- [ ] **K7** Gegeben `pk`, wenn der Superadmin „Mensch mit Anmeldung“ mit Kürzel `pk` sendet, dann steht die Meldung am Kürzel, Name und Anmeldename bleiben, und es gibt keinen Benutzer `pkurz`; ebenso landet ein vergebener Anmeldename am Anmeldenamen. (Browser)

### Ein Ort (I0236)
- [ ] **K8** Gegeben der Superadmin in den Einstellungen der Instanz, wenn er „Benutzer“ wählt oder `#/instanz/benutzer?q=bauer&seite=2` öffnet, dann zeigt kanbanE die Seite „Benutzer“ mit Suchtext „bauer“ auf Seite 1 und „Jonas Bauer“, ohne zusätzlichen Verlaufseintrag. (Browser)
- [ ] **K9** Gegeben der Stand nach dieser Anforderung, wenn die Oberfläche nach Orten gesucht wird, die Benutzer listen oder „Benutzer anlegen“ anbieten, dann gibt es genau einen: die Seite „Benutzer“ (Allquantor-Probe über `wwwroot/`: `#/instanz/benutzer` nur in der Weiterleitung); `GET /api/benutzer` antwortet unverändert. (Architektur- bzw. Browser-Test; API, Bestand)

## Betroffene Verzeichnisstruktur
- Oberfläche: `Source/KanbanE.Web/wwwroot/` — neue Seite aus R00093, `benutzer-passwort.js`, `benutzer-loeschen.js`, `benutzer-verlauf.js`, `maske-bausteine.js`; `benutzer.js` (alte Verwaltung) entfällt; `index.html`, `signale.js` (Route `#/instanz/benutzer`).
- Tests: `KanbanE.AcceptanceTests/Testfaelle/Personen/` und `…/Benutzerverwaltung/` (Browser-Tests ziehen auf `#/benutzer` um).

## Technische Überlegungen

### Ablauf
1. **Zeile zeichnen**: Eintrag (mit oder ohne `anmeldung`) → Aktionsliste (Regel aus `benutzer.js`, `aktionszelle`, an einer Stelle).
2. **Aktion**: Knopf → bestehender Dialog → Weg → Liste neu → Fokus zurück (`ladeNachAktion`).
3. **Anlegen**: Rechte aus `GET /api/wer` → Arten → Felder je Art → Weg je Art → Meldung am Feld oder Liste neu.
4. **Alte Adresse**: `#/instanz/benutzer?q=…` → `#/benutzer?q=…` (ersetzt den Verlaufseintrag).

### Grobentwurf (Vorplanung, Entscheidung des entwickler)
**Wichtige Einstiegsstellen:** Zeilenaufbau der neuen Seite; `index.html` (Dialog „+ Benutzer“, Navigation der Einstellungen); Routing in `signale.js`/`seite.js`.
- Aktionsregel der Zeile (Funktion, pur) — Eintrag + Recht → Aktionen
- Dialog „+ Benutzer“ (Baustein nach dem Muster der bestehenden Masken) — Arten, Felder, Senden, Meldungstabelle beider Wege

### Vorplanung der Bubbles (WBS)
- I0234: B0917 Zeilenaktionen nach Recht und Zustand · B0918 Passwort setzen und Verlauf · B0919 Löschen · B0920 Testfälle
- I0235: B0921 Dialog mit Art und Feldern · B0922 Senden je Art · B0923 Meldungen beider Wege · B0924 Testfälle
- I0236: B0925 Eintrag der Einstellungen · B0926 Weiterleitung · B0927 Alte Benutzerverwaltung entfernen

Artboard: `Dokumentation/Wireframes/D0015.dc.html`, Abschnitte „Benutzer“ (Zeilenaktionen je Sicht) und „Benutzer anlegen“ (drei Arten, Sicht `mi`, Fehler am Feld); D0004 nur die Navigation „Benutzer“ der Einstellungen. Ausgang: D0015 `#personen-*`, D0004 `#benutzer-*`.

### Änderungen an bestehenden Klassen
- `benutzer-passwort.js`, `benutzer-loeschen.js`, `benutzer-verlauf.js`: Aufruf aus der neuen Zeile statt aus `benutzer.js`.
- `personen.js`/neue Seite: Aktionsspalte, Dialog „+ Benutzer“ statt „+ Person“.
- `benutzer.js`: entfällt (I0236).

## Tests
- **Unit:** keine neue Server-Logik.
- **Integration/API:** K4 und K9 (Teil `GET /api/benutzer`) als Bestand.
- **Browser (Browser-Eigenes: Darstellung, Fokus, Dialoge, Adresse):** K1–K3, K5–K8; die bisherigen Browser-Tests von R00035, R00036, R00037 und R00038 US-3, US-4, US-6 ziehen auf die neue Seite um.
- **Architektur:** K9 Allquantor über `wwwroot/`.

## Abhängigkeiten
- Abhängig von: R00093 (I0234 braucht I0233, I0235 braucht I0232), R00035 Benutzer auflisten und anlegen (grün), R00036 Passwort neu setzen (grün), R00037 Benutzer löschen (grün), R00038 Personen im Browser (grün).
- Blockiert: Karte #199/#200 (ADR-0051) bauen „Anmeldung einrichten/entziehen“ als Zeilenaktion der gemeinsamen Seite; der Ausweg-Text in B0680 (`karte/199`, „… auf der Seite „Personen“ …“) heißt danach „Benutzer“.

## Offene Fragen
- Zwischenstand bis I0236: zwei Orte heißen „Benutzer“. Empfehlung: hinnehmen und I0236 direkt nach I0234 und I0235 ziehen. Frage an den product-owner.
- Lesezeichen `#/instanz/benutzer?…&seite=2`: Seite 1 auf der neuen Seite (die Seitenzählung ist eine andere). Empfehlung: ja. Frage an den product-owner; bis zur Antwort gilt die Empfehlung.

## Manuelle Vorbereitungstätigkeiten
- Artboard D0015, Abschnitte „Benutzer“ und „Benutzer anlegen“ (gestalter).

## Manuelle Nachbereitungstätigkeiten
- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

R00093 macht die Personen an einem Ort sichtbar; solange Passwort setzen, Löschen und „Benutzer anlegen“ nur in den Einstellungen der Instanz stehen, muss der Superadmin für jede Handlung doch wieder die Seite wechseln, und zwei Listen mit demselben Namen zeigen verschiedene Ausschnitte. Wenn die Aktionen in der Zeile stehen und ein Dialog alle Arten anlegt, dann erledigt der Superadmin Suchen, Anlegen und Verwalten auf einer Seite (Qualitätsszenario 1 von ADR-0057: 0 Wechsel). Erst dann kann die alte Verwaltung entfallen, ohne dass etwas verloren geht, und Karte #199 baut „Anmeldung einrichten“ nur einmal. Der Hebel liegt in der Oberfläche, weil Wege und Rechte schon stimmen.

## Missing-Docs
- Keine.

## Notizen
- Verworfene Alternativen: alte Benutzerverwaltung neben der neuen Seite weiterführen (zwei Orte, zwei Stände, #199 zweimal); neuen Anlegeweg für alle Arten am Server (Bruch ohne Nutzen, die beiden Wege bestehen).
- Umfang (gezählt, `/planung zaehlen`): I0234 4 Bubbles (4 Standard), I0235 4 Bubbles (3 Standard, 1 unklar), I0236 3 Bubbles (2 Standard, 1 unklar) — 11 Bubbles; mit dem Richtwert 2 h je Standard- und 2–4 h je unklarer Bubble 22–26 h (9 × 2 + 2 × 2 bis 9 × 2 + 2 × 4); der Richtwert ist ungemessen.
