---
id: R00095
status: Neu
datum: 2026-12-07
---

# R00095: Verwaiste Boards an gelöschten Benutzern in der Liste — dauerhaft auf der Seite „Benutzer“

## Beschreibung

Der Superadmin erkennt auf der Seite „Benutzer“ an der Zeile einer gelöschten Person, welche Boards durch dieses Löschen ohne Administrator sind und es noch immer sind — auch nach dem Neuladen, so lange, bis dort ein Administrator benannt ist. Damit gilt R00037 US-2 („in der Liste der Benutzer erkennen, wer gelöscht ist und welche Boards deshalb ohne Administrator sind“) wieder; gebaut war es nur in der alten Benutzerverwaltung, die mit I0236 (R00094) entfallen ist. Heute nennt die Seite die Boards nur einmal in der Statuszeile nach dem Löschen.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 2 (ein Superadmin für die Instanz, der die Verwaltung im Griff hat). Kein Widerspruch zur Vision.

### Domänenbezug
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Administrator (eines Boards)](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)

## User Stories

„Die sechs Personen“ wie in R00093: `sa` (Superadmin), `mi` „Mira Imhof“, `jb` „Jonas Bauer“, der Mensch ohne Anmeldung `pk` „Paula Koch“, der Agent `entw` „Entwickler“ und `al` „Alma Lind“. Dazu drei Boards: „Altsystem“ und „Archiv <b>2019</b>“ (der Titel enthält wörtlich die Zeichen `<b>` und `</b>`) mit `al` als einziger Administratorin, „Entwicklung“ mit `al` und `mi` als Administratorinnen. Der Superadmin hat `al` gelöscht.

### US-1

**Der Superadmin findet die verwaisten Boards an der gelöschten Person wieder**

Als Superadmin, der gestern Alma Lind gelöscht hat und heute einen neuen Administrator für ihre Boards benennen will, möchte ich in ihrer Zeile auf der Seite „Benutzer“ sehen, welche Boards noch ohne Administrator sind, damit ich keinen davon vergesse, auch wenn ich die Meldung nach dem Löschen nicht mehr habe.

**Szenario: Hinweis nach dem Neuladen, bis ein Administrator benannt ist**
- **Gegeben** die sechs Personen und drei Boards; `al` ist gelöscht
- **Wenn** ich als Superadmin die Seite „Benutzer“ neu lade und „Stillgelegte“ wähle
- **Dann** trägt die Zeile „Alma Lind“ die Sätze „Board „Altsystem“ verwaltest du, bis ein Admin benannt ist.“ und „Board „Archiv <b>2019</b>“ verwaltest du, bis ein Admin benannt ist.“ (in dieser Reihenfolge, der Titel wörtlich, nicht fett)
- **Und** „Entwicklung“ steht nicht dort, weil `mi` es verwaltet
- **Und** mache ich `jb` zum Administrator von „Altsystem“ und lade neu, steht nur noch der Satz zu „Archiv <b>2019</b>“

**Szenario: Nur der Superadmin mit Sitzung sieht die Boards**
- **Gegeben** die sechs Personen und drei Boards; `al` ist gelöscht
- **Wenn** `mi` die Seite „Benutzer“ öffnet
- **Dann** steht in keiner Zeile ein Satz zu einem Board, und die Liste nennt ihr keine verwaisten Boards

## Funktionale Anforderungen

- Die Personenliste nennt dem Superadmin mit Sitzung je gelöschtem Benutzer die Boards (Kurzname und Titel), die durch dieses Löschen verwaist wurden, noch bestehen und noch immer keinen Administrator haben, nach Titel geordnet (Regel wie R00037 „Liste“).
- Bei einem Gelöschten ohne solche Boards ist die Angabe leer; bei jedem nicht Gelöschten und für jeden anderen Zugang fehlt sie ganz.
- Die Seite „Benutzer“ zeigt je solchem Board in der Zeile der gelöschten Person den Satz „Board „<Titel>“ verwaltest du, bis ein Admin benannt ist.“, den Titel als Text.
- `GET /api/benutzer` bleibt für Bestandsclients unverändert.

## Nicht-funktionale Anforderungen

- Sicherheit: die Angabe folgt der bestehenden Grenze der Anmeldeangaben (nur Superadmin mit Sitzung, nie ein Key, auch nicht der des Superadmin; R00093, ADR-0057, `Angriffsmatrix-I0233.md`); die Matrix wird um das Feld erweitert, jede Zugangszeile ist ein Test zuerst. Board-Titel nie im Protokoll.
- Arbeit je Aufruf: höchstens vier Abfragen (zwei der Personenseite, eine der Anmeldungen, eine gebündelte der verwaisten Boards), unabhängig von der Zahl der Gelöschten auf der Seite und ihrer Boards; ohne Gelöschte auf der Seite keine Abfrage der Boards. Zähler am Lesepunkt, keine Wanduhr-Grenze im Gate.
- Benutzerfreundlichkeit: der Satz ist Text, nicht nur Farbe; hell, dunkel, 360 px ohne Abschneiden.

## Akzeptanzkriterien

### Sicht des Superadmin
- [x] Gegeben die sechs Personen, die drei Boards und `al` gelöscht, wenn der Superadmin mit Sitzung die Liste liest (Alle, Stillgelegte oder Suchtext „lind“), dann nennt die Zeile von `al` als verwaiste Boards „Altsystem“ und dann „Archiv <b>2019</b>“, „Entwicklung“ nicht, und keine andere Zeile nennt verwaiste Boards. (API-Akzeptanz)
- [x] Gegeben derselbe Stand, wenn der Superadmin `jb` zum Administrator von „Altsystem“ macht und die Liste erneut liest, dann nennt die Zeile von `al` nur noch „Archiv <b>2019</b>“; nach einem Administrator auch dort nennt sie keines mehr, und die Angabe ist leer. (API-Akzeptanz)
- [x] Gegeben derselbe Stand, wenn der Superadmin die Seite „Benutzer“ neu lädt, dann steht in der Zeile „Alma Lind“ je verwaistem Board der Satz „Board „<Titel>“ verwaltest du, bis ein Admin benannt ist.“, und „Archiv <b>2019</b>“ erscheint wörtlich (abgetastet über alle Zeilen). (Browser, nur Browser-Eigenes)

### Andere Zugänge
- [x] Gegeben derselbe Stand, wenn `mi` mit Sitzung, `mi` mit Key oder der Superadmin mit Key die Liste liest, dann nennt keine der sechs Zeilen verwaiste Boards (die Angabe fehlt, sie ist nicht leer); ohne Anmeldung gibt es 401. (API-Akzeptanz, Matrix je Zugang mit Positivkontrolle beim Superadmin mit Sitzung)

### Arbeit
- [x] Gegeben Seiten mit 1, 40 und 100 Einträgen, darunter 0, 1 und 30 Gelöschte mit je einem verwaisten Board und ein Gelöschter mit 30 verwaisten Boards, wenn der Superadmin mit Sitzung je Seite die Liste liest, dann zählt der Lesepunkt je Aufruf höchstens vier Abfragen und bei 0 Gelöschten höchstens drei (3 = 2 Personenseite + 1 Anmeldungen; 4 = 3 + 1 Boards). (Integration)

## Betroffene Verzeichnisstruktur

- Logik im Topic `Benutzerverwaltung`: `Source/KanbanE.BL/Benutzerverwaltung/Anmeldungen/` (Lese-Integration `PersonenlisteLesen`, Repository der Anmeldungen) und der bestehende Leser `Source/KanbanE.BL/Benutzerverwaltung/VerwaisteBoardsRepository.cs`.
- Adapter: `Source/KanbanE.Web/Personen/Personenendpunkt.cs` mit der Antwort der Anmeldungen.
- Oberfläche: `Source/KanbanE.Web/wwwroot/personen.js` bzw. `personen-anmeldung.js`.
- Tests: `Source/KanbanE.AcceptanceTests/Testfaelle/Personen/` und die Unit- und Integrationstests des Topics.

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (I0237, Bubbles B0931–B0935); welche Bubbles es am Ende werden, entscheidet der entwickler.

1. **Personenseite lesen** (bestehend, `PersonenLesen`)
2. **Anmeldungen der Seite lesen**, nur Superadmin mit Sitzung (bestehend, B0912) — erweitert um die interne Benutzerkennung (B0931)
3. **Verwaiste Boards der Gelöschten lesen** (B0932)
   - 3.1 Keine Gelöschten auf der Seite → keine Abfrage
   - 3.2 Sonst eine gebündelte Abfrage über `IVerwaisteBoardsLeser` (bestehend)
4. **Antwort bilden**: `anmeldung.verwaisteBoards` nur bei Gelöschten (B0933)
5. **Zeile zeichnen**: Satz je Board, Titel als Text (B0934)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `GET /api/personen` (Personenendpunkt); die Seite `#/benutzer`.

- `PersonenlisteLesen` (Integration, bestehend) — ergänzt nach dem Lesen der Anmeldungen die verwaisten Boards der Gelöschten; Signatur unverändert.
- `Seitenanmeldungen` (benannte Collection, bestehend) — kennt zusätzlich die Benutzerkennungen der Gelöschten.
  - `IReadOnlyCollection<int> GeloeschteBenutzerIds` (Name Vorschlag)
- `IVerwaisteBoardsLeser` / `VerwaisteBoardsRepository` (Operation, Ressource, bestehend) — unverändert wiederverwendet.
- `Anmeldedaten` (DTO, bestehend) bzw. ein Eintrag je Zeile — trägt optional `VerwaisteBoards`.

### Änderungen an bestehenden Klassen

- `AnmeldungsverzeichnisRepository`: liest zusätzlich `b.Id` (nie in der Antwort).
- `PersonenlisteLesen`: ruft den Leser der verwaisten Boards, Lesezählung um diese Abfrage erweitert.
- `Personenendpunkt` / `Personenlistemitanmeldungantwort.Anmeldungsantwort`: optionales Feld `verwaisteBoards` (`[{slug, titel}]`, fehlt bei null).
- `personen.js` bzw. `personen-anmeldung.js`: Satz je Board in der Zeile; Wortlaut an einer Stelle mit der Statuszeile nach dem Löschen (`zeigeVerwaltungserfolg`).
- Tests von I0233, die an `al` „genau vier Schlüssel“ in `anmeldung` prüfen: auf fünf umstellen.

## Tests

- **Unit:** Zusammenführen von Anmeldungen und verwaisten Boards je Zeile mit gestelltem Leser (Leser bei 0 Gelöschten nicht gerufen).
- **Integration:** gegen SQL Server — Benutzerkennung der Gelöschten, Boards nach Administrator-Wechsel, Abfragezähler (Kriterium „Arbeit“).
- **API-Akzeptanz:** Kriterien „Sicht des Superadmin“ 1–2 und „Andere Zugänge“ über den API-Treiber.
- **Browser (E2E):** nur Darstellung als Text und Neuladen (Kriterium 3); kein Hot Path.

## Abhängigkeiten

- Abhängig von: R00093 (I0233 Der Superadmin sieht in der Liste die Anmeldung, grün), R00037 (I0021 Benutzer löschen, grün)
- Blockiert: —

## Offene Fragen

- **Ort des Satzes in der Zeile** (gestalter): Artboard D0015 `#benutzer-stillgelegte` zeichnet „Alma Lind“ ohne Boards; D0004 zeigte den Satz unter „gelöscht, Person stillgelegt“. Empfehlung: gleiches Muster unter „gelöscht“; Artboard-Ergänzung vor dem Bau der Oberfläche.
- **Hinweis zusätzlich in der Rechteansicht des Boards** (product-owner, nur bei Bedarf): nicht Teil dieser Anforderung; siehe Notizen.
- **Glossar** (fachspezialist): „verwaistes Board“ steht weiter nicht als Eintrag (offen seit R00037).

## Manuelle Vorbereitungstätigkeiten

- keine

## Manuelle Nachbereitungstätigkeiten

- keine

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser: Mit I0236 ist die alte Benutzerverwaltung entfallen, die als einzige die verwaisten Boards an der gelöschten Person zeigte; seitdem sieht der Superadmin sie nur einmal in der Statuszeile nach dem Löschen (#246, Frage des ux-reviewer). Lädt er neu oder kommt er am nächsten Tag zurück, weiß er nicht mehr, welche Boards niemand verwaltet, und benennt keinen Administrator — die Boards bleiben stillschweigend beim Superadmin. Nennt die Liste die Boards an der Zeile der gelöschten Person, solange sie ohne Administrator sind, dann findet er sie dort, wo er die Löschung ohnehin sieht, und der Satz verschwindet von selbst, sobald er einen Administrator benannt hat. Der Hebel liegt an der Liste und nicht am Board, weil die Daten schon je gelöschtem Benutzer vorliegen (Ereignis `benutzer.geloescht`) und R00037 genau diese Sicht verlangt; eine zweite Stelle im Board wäre zusätzlicher Umfang ohne bisherigen Bedarf.

## Missing-Docs

- keine

## Notizen

### Verworfene Alternativen

- **Seite ruft zusätzlich `GET /api/benutzer`**: zweite Anfrage mit eigener Seitenzählung und Reihenfolge; die Zeilen passen nicht zur Personenliste, und die alte Liste soll nicht wieder Quelle der Seite werden.
- **Eigene Liste aller verwaisten Boards der Instanz** (neuer Weg): beantwortet „welche Boards haben keinen Administrator“ auch ohne Löschen, ist aber neuer Umfang mit neuer Zugriffsgrenze; R00037 verlangt die Sicht an der gelöschten Person.
- **Hinweis in der Rechteansicht des Boards** (Empfehlung 246-ux-reviewer-1): als zweiter Schritt nur auf Bedarf (PO #246, Zeile 247 der PO-Entscheidungen); die Seite „Benutzer“ genügt R00037.

### Verhältnis zu R00037

R00037 bleibt unverändert: seine Kriterien „Liste“ und „Maske“ beschreiben `GET /api/benutzer` (weiter gültig) und die alte Maske (entfallen mit R00094). Diese Anforderung trägt US-2 von R00037 auf die Seite „Benutzer“, die laut PO #246 künftig „die Liste“ ist.
