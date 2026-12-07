---
id: R00069
status: Neu
datum: 2026-12-03
---

# R00069: Adresse im Browser liest Seite und Suchtext wie der Server

## Beschreibung

Die Seiten „Personen“ und „Benutzer“ (Einstellungen der Instanz) halten Seite und Suchtext in der Adresse, damit Neuladen, Zurück und Lesezeichen dieselbe Ansicht zeigen. Heute liest jede Seite die Adresse mit eigenen Regeln, die vom Server abweichen: „Personen“ nimmt höchstens Seite 1000 an, „Benutzer“ höchstens neun Ziffern, und ein Tab am Rand des Suchtexts verwirft den ganzen Suchtext, obwohl der Server ihn kürzt. Künftig liest eine gemeinsame Hilfe die Adresse mit denselben Spannen und derselben Lesart wie der Server; was der Server annimmt, nimmt auch die Adresse an, alles andere fällt wie bisher still auf die Vorgabe zurück.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 7 „vollständig per Tastatur, barrierefrei … auf Desktop, Tablet und Handy“ und Zielbild 1 (eine Oberfläche, die nur über die API spricht): ein Lesezeichen zeigt dieselbe Ansicht, die die API für dieselben Werte liefert.

**Eine Regel in zwei Sprachen.** Die Hilfe liegt in `maske-bausteine.js` und folgt den Regeln aus R00067 (Seite) und R00068 (Suchtext); die Grenzwerte beider Seiten werden gegeneinander geprobt ([ADR-0053](../Dokumentation/ADRs/0053-leseform-der-abfrageparameter-neutrales-topic-abfragen-suchtext-nach-der-einzeilerregel-ziffernspanne-ohne-fuehrende-null-zyklenprobe-transitiv.md), Qualitätsszenario 5). Ungültige Werte in der Adresse ergeben nie eine Fehlerseite (PO 2026-12-01, #188 und #189). Die Hinweise „Seite … gibt es nicht“ und das Verwerfen veralteter Antworten sind schon gebaut (Review #189 S2/S3, Commit 6315492) und bleiben unverändert.

### Domänenbezug
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)

## User Stories

### US-1
**Ein Lesezeichen auf eine späte Seite**

Als `mi` möchte ich, dass eine Seitennummer in der Adresse, die der Server annimmt, auch angefragt wird, damit ich bei einer Seite hinter dem Ende den Hinweis mit dem Weg zur letzten Seite sehe, statt still auf Seite 1 zu landen.

**Szenario: Seite hinter der letzten**
- **Gegeben** 45 Personen und `mi` auf „Personen“ mit 40 je Seite
- **Wenn** sie `#/personen?seite=1001` öffnet
- **Dann** steht „Seite 1001 gibt es nicht. Es gibt 2 Seiten.“ mit dem Weg zur letzten Seite
- **Und** `#/personen?seite=01` zeigt Seite 1 ohne Fehlerseite

### US-2
**Ein kopierter Suchtext mit Tab**

Als Superadmin möchte ich, dass ein Suchtext in der Adresse mit Tab oder Leerzeichen am Rand gekürzt wird wie beim Server, damit ein kopierter Link mit `%09bauer` (Tab vor „bauer“) den Benutzer `jb` „Jonas Bauer“ findet.

**Szenario: Tab am Rand**
- **Gegeben** die Benutzer `sa` und `jb` „Jonas Bauer“
- **Wenn** der Superadmin `#/instanz/benutzer?q=%09bauer` öffnet
- **Dann** steht „bauer“ im Suchfeld, und die Liste zeigt genau `jb`

**Szenario: Tab im Inneren**
- **Gegeben** dieselben Benutzer
- **Wenn** er `#/instanz/benutzer?q=bau%09er` öffnet
- **Dann** ist das Suchfeld leer, die Liste zeigt alle, und es gibt keine Fehlerseite

## Funktionale Anforderungen

- Eine Hilfe für Adresswerte liest `seite` und `q` für „Personen“ und „Benutzer“; `art` bleibt bei „Personen“ (Fachbegriff der Seite).
- Seite: gültig wie am Server (R00067) — nur ASCII-Ziffern ohne führende Null, 1 bis 2147483647, genau ein Wert; sonst Seite 1.
- Suchtext: Rand-Leerraum kürzen, dann ein Steuerzeichen → leer, länger als 64 UTF-16-Einheiten nach dem Kürzen → leer, mehr als ein Wert → leer (wie der Server, R00068); ein leerer Suchtext zeigt alle.
- Was die Hilfe als gültig liest, sendet die Seite unverändert an den Server; ungültige Werte fallen ohne Fehlerseite auf die Vorgabe zurück; der Teil nach `#` geht nie an den Server.
- Die Seiten haben keine eigenen Regeln für Seite und Suchtext neben der Hilfe.

## Nicht-funktionale Anforderungen

- Benutzerfreundlichkeit: keine Fehlerseite für Werte aus der Adresse (PO #188, #189); Hinweise und Fokus wie gebaut.
- Sicherheit: der Suchtext aus der Adresse steht als Text im Feld (wie bisher), nie als Markup.

## Akzeptanzkriterien

Je Kriterium steht in Klammern die vorgeschlagene Testebene. P8 des architekt steht in K1 bis K3; die Angaben „heute …“ stammen aus `personen.js:154–160` und `benutzer.js:108–125` auf d6ed340, nicht im Browser nachgeprobt.

### Seite
- [ ] **K1** Gegeben 45 Personen und `mi`, wenn sie `#/personen?seite=2147483647` bzw. `?seite=1001` öffnet, dann fragt die Seite genau diese Seite beim Server an und zeigt „Seite 2147483647 gibt es nicht. Es gibt 2 Seiten.“ bzw. „Seite 1001 gibt es nicht. Es gibt 2 Seiten.“ (heute Seite 1); `?seite=2147483648`, `?seite=01`, `?seite=%2B1` → Seite 1 mit Liste, ohne Fehlerseite; dasselbe auf „Benutzer“ für den Superadmin mit `?seite=2147483647` (heute Seite 1, Grenze neun Ziffern). (Browser — Adresse ist Browser-Eigenes)

### Suchtext
- [ ] **K2** Gegeben die Benutzer `sa` und `jb` „Jonas Bauer“, wenn der Superadmin `#/instanz/benutzer?q=%09bauer` öffnet, dann steht „bauer“ im Suchfeld, die Anfrage trägt `q=bauer`, und die Liste zeigt genau `jb` (heute leeres Feld und alle); `?q=bau%09er` und `?q=bauer&q=jonas` → leeres Feld, alle, keine Fehlerseite; auf „Personen“ dasselbe mit `?q=%09imhof` → „Mira Imhof“. (Browser)

### Grenzwerte beider Sprachen
- [ ] **K3** Gegeben die Grenzwerttabelle (`seite` 1, 2147483647, 2147483648, `01`, `0`; Suchtext mit 64 und 65 UTF-16-Einheiten, Tab am Rand, Tab im Inneren), wenn je Zeile die Hilfe im Browser und `GET /api/personen` mit demselben Wert gefragt werden, dann gilt je Zeile: Hilfe gültig genau dann, wenn der Server 200 mit derselben Seite bzw. demselben gekürzten Suchtext antwortet; Hilfe fällt auf die Vorgabe zurück genau dann, wenn der Server 400 antwortet; Mutant „Hilfe mit Seitengrenze 1000“ → rot. (Browser gegen den echten Server)

### Eine Stelle
- [ ] **K4** Gegeben der Quelltext der Oberfläche, wenn die Quelltextprobe läuft, dann stehen die Seitenregel und die Steuerzeichenprüfung für Adresswerte nur in `maske-bausteine.js`; Mutant „`personen.js` behält `/^[1-9][0-9]{0,3}$/`“ → rot; die Bestandstests „ältere Suche antwortet langsamer“ und „Seite hinter der letzten“ bleiben grün. (Quelltextprobe als Architekturtest; Browser-Bestand)

## Betroffene Verzeichnisstruktur

- Oberfläche: `Source/KanbanE.Web/wwwroot/maske-bausteine.js` (Hilfe), `benutzer.js` (Adresslesen), `personen.js` (Adresslesen).
- Tests: Browser `KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenImBrowserTests.cs`, `Testfaelle/Benutzerverwaltung/BenutzerverwaltungBrowserTests.cs`; Quelltextprobe in `KanbanE.BL.Tests/Architektur/` (bei R12 oder eigene, Entscheidung des entwickler).

## Technische Überlegungen

### Ablauf

Vorplanung — welche Bubbles es am Ende werden, entscheidet der entwickler.

1. **Hilfe** `kanbanE.maskenbausteine.liesAdresswerte(abfrageteil)` (Name nach `javascript-stil`)
   - 1.1 Abfrageteil in Namen und Werte zerlegen (`decodeURIComponent`, `+` als Leerzeichen; Fehler → kein Wert)
   - 1.2 Seite: ein Wert, `/^[1-9][0-9]*$/`, ≤ 2147483647 → Zahl, sonst 1
   - 1.3 Suchtext: ein Wert, Rand kürzen, `\p{Cc}` → leer, > 64 UTF-16 → leer
2. **Seiten** `benutzer.js`, `personen.js` lesen über die Hilfe; `art` bleibt in `personen.js`.
3. **Probe** Grenzwerte beider Sprachen gegen den Server.

Datenfluss der WBS (I0216, Vorplanung):

- B0747 Hilfe für Adresswerte in maske-bausteine.js (2)
- B0748 Benutzer- und Personenseite lesen die Adresse über die Hilfe (2)
- B0749 Grenzwerte beider Sprachen im Browser gegen den Server (2)

Artboards: D0015 „Personen“ und D0004 Abschnitt „Benutzer“ zeigen die Hinweise „Seite … gibt es nicht“; an ihnen ändert sich nichts.

### Grobentwurf

- Hilfe in `kanbanE.maskenbausteine` (Operation, pur) — Abfrageteil rein, `{ seite, suchtext }` mit Vorgaben raus; Spannen als Konstanten neben der Nutzung, mit Verweis auf die Serverregel.

### Änderungen an bestehenden Klassen

- `personen.js`: `liesAbfrageteil`, `gueltigerSuchtext`, `gueltigeSeite` entfallen bzw. rufen die Hilfe; `gueltigeArt` bleibt.
- `benutzer.js`: `liesAdresse` ruft die Hilfe.

## Tests

Browser für das Adresslesen (Browser-Eigenes, kein Hot Path), die Hilfe über `page.evaluate` (das Projekt hat keine JS-Einheitstests), Quelltextprobe als Architekturtest.

**Kandidaten für Unit Tests (pure Logik nach IOSP):** die Hilfe — über den Browser geprüft, weil es keinen JS-Testläufer gibt.
**Integration:** keine.
**E2E:** K1–K3 im Browser gegen das echte Programm auf eigener Test-Datenbank.

## Abhängigkeiten

- Abhängig von: I0214 Zahlen und Mehrfachwerte an jedem Leseweg gleich lesen (rot, R00067) — der Server nimmt Seite bis 2147483647 an; I0215 Suchtext an jedem Leseweg gleich lesen (rot, R00068) — Lesart des Suchtexts.
- Blockiert: —

## Offene Fragen

- Keine.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist die Regel „eine Regel in zwei Sprachen“: Browser und Server lesen dieselben Werte heute verschieden — eine Personenseite über 1000 landet im Browser auf Seite 1, obwohl der Server sie nach R00067 annimmt, und ein Tab am Rand verwirft im Browser den Suchtext, den der Server kürzen würde. Ein Mensch sieht dann eine andere Liste als ein Agent mit denselben Werten. Wenn beide Seiten im Browser eine Hilfe mit den Spannen des Servers nutzen und eine Grenzwertprobe beide Sprachen gegeneinander hält, dann fällt jede neue Abweichung im Gate auf statt beim Benutzer. Der Hebel ist die Hilfe, weil zwei Kopien der Regel genau so auseinanderliefen wie die Kopien am Server.

## Missing-Docs

- Keine.

## Notizen

- Umfang: Adresse im Browser liest Seite und Suchtext wie der Server (I0216) = 3 Bubbles: 3 Standard (~2h), 0 unklar. Rest: 6h klar · Richtwerte (ungemessen).
- Verworfene Alternativen: die Spannen per Anfrage vom Server holen (eine Anfrage mehr beim Öffnen, für zwei feste Zahlen); Adresswerte ungeprüft an den Server senden und bei 400 auf die Vorgabe gehen (eine Fehlanfrage je Lesezeichen und flackernde Ansicht).
- Bewusst außerhalb: der Board-Umschalter (sein Suchtext steht nicht in der Adresse); NFC und `Cf` im Suchtext (I0218).
- Herkunft: Karte #196; Labels `architektur` (eine Regel in zwei Sprachen), `fehlerpfad` (ungültige Adresswerte fallen auf die Vorgabe zurück, Hinweis hinter der letzten Seite bei neuen Grenzwerten).

## Ergänzungen

| Datum | Ergänzung | Grund |
|---|---|---|
| 2026-12-07 | **Ersetzt K1 und US-1 im Punkt der Adresse.** Die Seite mit Hinweis „Seite N gibt es nicht. Es gibt M Seiten.“ ist `#/benutzer?seite=…`, nicht `#/personen?seite=…`. Gegeben 45 Personen und `mi`, wenn sie `#/benutzer?seite=2147483647` bzw. `?seite=1001` öffnet, dann fragt die Seite genau diese Seite an und zeigt „Seite 2147483647 gibt es nicht. Es gibt 2 Seiten.“ bzw. „Seite 1001 gibt es nicht. Es gibt 2 Seiten.“; `?seite=2147483648`, `?seite=01`, `?seite=%2B1` → Seite 1 mit Liste, ohne Fehlerseite. Das Szenario in US-1 gilt mit `#/benutzer?seite=1001` und `#/benutzer?seite=01`. Eine Adresse `#/personen` mit Seitenzahl leitet nach R00093 auf `#/benutzer` um und trägt die Seite mit; dieser Weg ist eine Zusatzprobe, kein Ersatz. Die Zeile „dasselbe auf Benutzer für den Superadmin“ in K1 entfällt, weil die Seite jetzt eine ist. Wortlaut oben bleibt als Herkunft stehen. | R00093 (neuer, I0232 ff.) vereint „Personen“ und „Benutzer“ auf `#/benutzer`; `#/personen` ohne Seitenzahl leitet um, K1 war dort nicht erfüllbar (Planerbericht 196-planer-2, PO-Entscheidung #196 vom 2026-12-07) |
