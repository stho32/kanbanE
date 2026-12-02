---
id: R00037
status: Neu
datum: 2026-12-02
---

# R00037: Benutzer löschen — Zugang beenden, Spur und Person bleiben (Stilllegen)

## Beschreibung

Der Superadmin löscht in den Einstellungen der Instanz einen Benutzer, der nicht mehr mitarbeiten soll („ich kann noch keine Benutzer löschen oder deaktivieren“, Betreiber 2026-12-02). „Löschen“ heißt **Stilllegen**: der Zugang endet sofort und vollständig (Sitzungen, API-Keys, Boardrechte), die Person wird stillgelegt, die Zeile des Benutzers bleibt — Aufgaben, Ereignisse und Verlauf, die ihn nennen, bleiben mit Kürzel und Name lesbar. Die Antwort und die Liste nennen die Boards, die dadurch keinen Administrator mehr haben; der Superadmin verwaltet sie, bis er einen Administrator benennt. Anmeldename und Kürzel bleiben vergeben.

Diese Anforderung deckt Karte #21 ab (I0021, ADR-0043 Frage 2 B). Sie setzt auf Liste, Suche und Dialograhmen aus R00035 (#188), auf `EntziehenAlle` und die Sperrreihenfolge aus R00040 (#87) und auf die Sitzungsauflösung aus R00039 (#17) auf. **Sie enthält Migrationen** (`Benutzer.GeloeschtAm` mit Bedingung für den Superadmin, `Person.StillgelegtAm` als Minimalumfang aus I0134). Entfernen oder Anonymisieren von Name und Anmeldename ist eine Datenschutzfrage und bleibt außerhalb.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 2 (Benutzer mit Rechten je Board, ein Superadmin für die Instanz; API-Keys erben die Rechte ihres Benutzers), Leitplanke 7 (jede schreibende Aktion eine Transaktion, die Historie wird nie geändert), 6 (Mensch und Agent gleichberechtigt: ein gelöschter Benutzer entwertet auch die Keys seiner Agenten), 3 (Oberfläche spricht nur über die REST-API; Gestaltung vor dem Bau freigegeben).

### Domänenbezug
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Administrator eines Boards](../Dokumentation/Domaenenwissen/D00009-administrator-eines-boards.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Anmeldename](../Dokumentation/Domaenenwissen/D00014-anmeldename.md)
- [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md)
- [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)

## User Stories

„Eingerichtete Instanz“ heißt: Superadmin `sa` („Superadmin“) und Ablageordner festgelegt (zentrale Hilfe der Testsprache); `mi` ist ein angemeldeter Benutzer ohne Superadmin-Recht. Benutzer, Keys, Boards und Rechte entstehen über die Wege der Anwendung (`POST /api/benutzer`, Keys, Board anlegen, Rechte vergeben); Bestände wie „45 Benutzer“ stellt die Testumgebung her.

### US-1

**Der Superadmin sperrt einem ausgeschiedenen Mitarbeiter alles auf einmal**

Als Superadmin, der die Instanz für ein Team im LAN betreibt, möchte ich einen Benutzer löschen, damit er sich nicht mehr anmelden kann, seine Agenten und Skripte keinen Zugriff mehr haben und sein Name in alten Aufgaben trotzdem lesbar bleibt.

**Szenario: `tk` wird gelöscht**
- **Gegeben** `tk` „Tom Klein“ mit Passwort, zwei offenen Sitzungen, zwei API-Keys „factory“ und „skript“, einem offenen Ereignisstrom, der Person `tk`, der zuletzt die Info von „Altsystem“ geändert hat, einziger Administrator von „Altsystem“ und „bearbeiten“ auf „Entwicklung“ (daneben `mi` als Administratorin)
- **Wenn** der Superadmin `tk` löscht
- **Dann** antwortet kanbanE mit 200 und nennt `tk` und das Board „Altsystem“ als verwaist („Entwicklung“ nicht, `mi` verwaltet es)
- **Und** beide Sitzungen und beide Keys bekommen 401, die Anmeldung von `tk` mit richtigem Namen und Passwort scheitert genauso wie mit einem erfundenen Namen, und der Strom endet spätestens beim nächsten Herzschlag
- **Und** `tk` hat auf keinem Board mehr ein Recht, die Ereignisse von „Altsystem“ und „Entwicklung“ nennen je einen Entzug, und der Info-Bereich von „Altsystem“ nennt weiter `tk` „Tom Klein“ als letzten Änderer
- **Und** die Person `tk` fehlt in der Personensuche (die Auswahl für Zuständige findet sie nicht), steht aber weiter in der Personenliste

### US-2

**Der Superadmin sieht, wer gelöscht ist und was er jetzt selbst verwaltet**

Als Superadmin möchte ich in der Liste der Benutzer erkennen, wer gelöscht ist und welche Boards deshalb ohne Administrator sind, damit ich einen neuen Administrator benenne.

**Szenario: gelöschte Zeile unten, Hinweis nur solange nötig**
- **Gegeben** 45 Benutzer (`sa` „Superadmin“, `jb` „Jonas Bauer“ und „Nutzer 01“ bis „Nutzer 43“), `jb` ist gelöscht und war einziger Administrator von „Altsystem“
- **Wenn** der Superadmin die Liste mit 40 Benutzern je Seite öffnet
- **Dann** zeigt Seite 1 „Nutzer 01“ bis „Nutzer 40“ und Seite 2 „Nutzer 41“ bis „Nutzer 43“, „Superadmin“ und zuletzt „Jonas Bauer“ (5 = 45 − 40) mit dem Zustand „gelöscht, Person stillgelegt“ und dem Hinweis „Board „Altsystem“ verwaltest du, bis ein Admin benannt ist.“
- **Und** macht er danach `ab` zum Administrator von „Altsystem“, steht der Hinweis nicht mehr in der Zeile

### US-3

**Der Superadmin sperrt sich nicht aus und löscht nicht zweimal**

Als Superadmin möchte ich, dass kanbanE mich nicht die Instanz aussperren und keinen Benutzer doppelt löschen lässt, damit ein Fehlklick keinen Schaden anrichtet.

**Szenario: Abweisungen**
- **Gegeben** `sa`, `mi` (kein Superadmin) und `jb`
- **Wenn** der Superadmin `sa` löscht, `mi` `jb` oder sich selbst löscht oder der Superadmin `jb` zweimal löscht
- **Dann** antwortet kanbanE mit 409 (Superadmin nicht löschbar), 403 und beim zweiten Löschen mit 409 (bereits gelöscht); der Benutzer `sa` bleibt, an `jb` ändert das zweite Löschen nichts

### US-4

**Der Superadmin löscht in der Maske mit Bestätigung**

Als Superadmin möchte ich in der Liste „Löschen“ wählen und vorher lesen, was geschieht, damit ich nicht aus Versehen den falschen Benutzer sperre.

**Szenario: Bestätigung und gelöschte Zeile**
- **Gegeben** die Liste mit `tk` „Tom Klein“
- **Wenn** der Superadmin in der Zeile „Löschen“ wählt und im Dialog „Tom Klein (tk) löschen?“ bestätigt
- **Dann** nennt der Dialog vorher die Folgen (Sitzungen enden, API-Keys werden widerrufen, Boardrechte werden entzogen, Person wird stillgelegt), der Fokus liegt auf „Abbrechen“, danach meldet eine Statuszeile „Tom Klein wurde gelöscht.“ und die Zeile von `tk` steht gedämpft unten

## Funktionale Anforderungen

- `DELETE /api/benutzer/{kuerzel}` löscht als Stilllegen, nur für den Superadmin und nur mit Sitzung (nie mit Key), und antwortet 200 `{kuerzel, verwaisteBoards: [{slug, titel}]}`.
- In **einer** Transaktion: Sitzungen beenden, Keys widerrufen (Zeilen bleiben), alle Boardrechte entziehen mit je einem Ereignis des Boards, Person stilllegen, `GeloeschtAm` setzen, Ereignis `benutzer.geloescht` in den Verlauf; danach Fehlversuchsbremse des Benutzers zurücksetzen.
- Der Superadmin ist nie löschbar (409, zusätzlich Bedingung in der Datenbank); ein Gelöschter ist für Anmeldung, Auflösung von Sitzung und Key, Suche und Rechtevergabe unbekannt; Anmeldename und Kürzel bleiben vergeben.
- Die Liste zeigt Gelöschte unten (aktive zuerst, dann Name, dann Kürzel) mit Zustand „gelöscht“, Löschzeitpunkt und den noch immer verwaisten Boards.
- Die Maske bietet „Löschen“ je aktiver Zeile außer der des Superadmin, mit Bestätigung und Folgenliste.

## Nicht-funktionale Anforderungen

- Sicherheit: neue Zugriffsgrenze (Zugang entziehen für fremde Benutzer). Die Zeilen I1–I15 der Angriffsmatrix `Dokumentation/Sicherheit/Angriffsmatrix-I0019-I0021.md` und F7/G7 von `Angriffsmatrix-I0087.md` werden mit dem Bau aktiviert; jede Muss-Zeile ist ein Test zuerst. Kein Zwischenspeicher der Auflösung (ADR-0042). Nie Anmeldename, Name oder Hash im Protokoll (`benutzer.geloescht kuerzel=<k>`).
- Integrität: eine Transaktion in fester Sperrreihenfolge Benutzer → Board → BoardRecht; 20 gleichzeitige Löschungen ergeben genau eine; Löschen gegen gleichzeitiges Recht-Vergeben hinterlässt kein Recht für den Gelöschten; kein SQL-Fehler 1205.
- Arbeit je Löschung: die Zahl der Abfragen hängt nicht von der Zahl der Boards des Benutzers ab, Ereignisse des Boards = Zahl der Boards (Zähler bei 1, 10 und 30 Boards); die Liste fragt die verwaisten Boards je Seite mit einem gebündelten Aufruf. Keine Wanduhr-Grenze im Gate (gemeinsames Gelerntes „Grenzen, die Arbeit begrenzen“).
- Benutzerfreundlichkeit: Bestätigung nennt Name und Folgen; „gelöscht“ ist ausgeschrieben, nicht nur an der Farbe erkennbar; vollständig per Tastatur; hell, dunkel, 360 px.

## Akzeptanzkriterien

### Zugang endet vollständig
- [ ] Gegeben `tk` mit zwei offenen Sitzungen, zwei API-Keys „factory“ und „skript“ und einem offenen Ereignisstrom, wenn der Superadmin `tk` löscht, dann bekommen beide Sitzungen und beide Keys 401 (Rumpf gleich dem eines unbekannten Ausweises), die Anmeldung mit richtigem Namen und Passwort scheitert mit derselben Antwort wie ein erfundener Name (ein Scheinhash je Versuch), der Strom endet spätestens beim nächsten Herzschlag, beide Key-Zeilen bleiben mit Widerrufszeit bestehen, und eine Anmeldung, deren Passwortprüfung vor dem Löschen endete, legt danach keine Sitzung mehr an (Haken zwischen Prüfung und Sitzungsanlage; Positivkontrolle: ohne Löschen entsteht sie). (Integration, API-Akzeptanz; I1, I4, I5, I6)

### Spur, Person und Boards
- [ ] Gegeben `tk` ist einziger Administrator von „Altsystem“, hat dort zuletzt die Info geändert, ist „bearbeiten“ auf „Entwicklung“ (neben `mi` als Administratorin) und hat die Person `tk`, wenn der Superadmin `tk` löscht, dann hat `tk` keine Boardrechte mehr (die Ereignisse von „Altsystem“ und „Entwicklung“ nennen je genau einen Entzug), die Antwort nennt `verwaisteBoards` = „Altsystem“ allein, der Info-Bereich von „Altsystem“ nennt weiter `tk` „Tom Klein“, die Personensuche `q=tk` findet keine Person, die Personenliste führt `tk` weiter, und der Superadmin sieht und verwaltet „Altsystem“ weiter, `mi` sieht es nicht. (Integration, API; I1, I9, I14)

### Abweisungen und Wettläufe
- [ ] Gegeben `sa`, `mi` und `jb`, wenn `mi` `jb` oder sich selbst löscht, dann 403 `recht.fehlt` ohne Änderung (ohne Sitzung 401, mit dem Key des Superadmin 403 `anmeldung.sitzung-erforderlich`); löscht der Superadmin `sa`, dann 409 `benutzer.superadmin-nicht-loeschbar` (und ein direktes Setzen von `GeloeschtAm` auf die Zeile des Superadmin scheitert in der Datenbank); ein unbekanntes Kürzel ergibt 404 `benutzer.unbekannt`; das zweite Löschen von `jb` ergibt 409 `benutzer.geloescht` ohne neue Ereigniszeile; 20 gleichzeitige Löschungen von `jb` ergeben genau einmal 200 und 19-mal 409, nie 500. (API-Akzeptanz, Integration; I2, I3, I6, I10, I11)

### Gelöschte sind weg, Namen bleiben vergeben
- [ ] Gegeben `tk` ist gelöscht, wenn der Superadmin einen Benutzer mit Kürzel `tk` oder mit Anmeldename `tk` anlegt, dann 409 `benutzer.kuerzel-vergeben` bzw. `benutzer.anmeldename-vergeben`; sucht `mi` als Administratorin von „Entwicklung“ nach „tk“, dann 0 Treffer, und `PUT …/rechte/tk` ergibt 404 `benutzer.unbekannt` mit gleichem Rumpf wie ein erfundenes Kürzel; wird `tk` gleichzeitig mit „Recht vergeben“ gelöscht (Haken zwischen Prüfung und Schreiben), bleiben 0 Rechtezeilen für `tk`; und jede SQL-Abfrage über `dbo.Benutzer` im Quelltext enthält die Bedingung „nicht gelöscht“ oder steht mit Begründung auf der benannten Ausnahmeliste (Abtasttest mit Positivkontrolle ≥ 17 Fundstellen). (Integration, Abtasttest; I7, I8, I9, F7, G7)

### Liste
- [ ] Gegeben 45 Benutzer (`sa` „Superadmin“, `jb` „Jonas Bauer“, „Nutzer 01“ bis „Nutzer 43“) und `jb` gelöscht, wenn der Superadmin `GET /api/benutzer?proSeite=40` ruft, dann zeigt Seite 1 „Nutzer 01“ bis „Nutzer 40“ (40) und Seite 2 „Nutzer 41“ bis „Nutzer 43“, „Superadmin“ und zuletzt „Jonas Bauer“ (5 = 45 − 40) mit `zustand` `geloescht`, `geloeschtAm` und `verwaisteBoards` (nur Boards, die durch dieses Löschen verwaist wurden und noch immer keinen Administrator haben: „Altsystem“; nach `ab` als Administrator fehlt der Eintrag); alle übrigen Einträge tragen die Felder von R00035 unverändert, und der Suchtext „bauer“ findet auch den Gelöschten. (API-Akzeptanz; I9, I14)

### Maske
- [ ] Gegeben die Liste des Superadmin, wenn er in der Zeile von `tk` „Löschen“ wählt, dann nennt der Dialog „Tom Klein (tk) löschen?“ die Folgen (Sitzungen, API-Keys, Boardrechte, Person stillgelegt) mit Fokus auf „Abbrechen“, Abbrechen und Esc ändern nichts (keine Anfrage), „Löschen“ sendet auch bei Doppelklick genau eine Anfrage (verzögerter Server), der Dialog schließt, „Tom Klein wurde gelöscht.“ steht in einer Statuszeile und die Zeile steht gedämpft unten mit „gelöscht, Person stillgelegt“ und, solange „Altsystem“ ohne Administrator ist, dem Hinweis „Board „Altsystem“ verwaltest du, bis ein Admin benannt ist.“; die Zeile des Superadmin und gelöschte Zeilen tragen kein „Löschen“; 409 `benutzer.geloescht` aktualisiert nur die Liste; bei Netzabbruch bleibt die Zeile unverändert, die Meldung steht im Dialog und ein erneutes Senden gelingt; ein Name `<img src=x onerror=…>` erscheint als Text. (Browser, nur Browser-Eigenes; I15)

## Betroffene Verzeichnisstruktur

Schnitt nach ADR-0043, A00092 und A00093:

- Topic `Benutzerverwaltung`: `Source/KanbanE.BL/Benutzerverwaltung/` — `BenutzerLoeschen` (Interactor), Ergebnis-DTOs; die Liste (B0453) wächst um Zustand, Reihenfolge und verwaiste Boards.
- Eigner: `Source/KanbanE.BL/Benutzer/` (`GeloeschtAm`, Sperre, Filter an Auflösung, Anmeldung, Sitzungssperre; `Sitzung.BeendeAlle`; `Keys/ApiKeyRepository.WiderrufeAlle`), `Source/KanbanE.BL/Boards/Rechte/` (`EntziehenAlle`), `Source/KanbanE.BL/Personen/` (`Stilllegen`, Filter der Suche).
- Migrationen: `Source/KanbanE.BL/Migrationen/` — `Benutzer.GeloeschtAm` mit `CK_Benutzer_Superadmin_nicht_geloescht` und `Person.StillgelegtAm`, Nummern beim Bau (`0013` ist auf `main` die höchste, #87 bringt `0014`).
- Host: `Source/KanbanE.Web/Benutzerverwaltung/` — Adapter für `DELETE /api/benutzer/{kuerzel}` neben Liste und Suche.
- Oberfläche: `Source/KanbanE.Web/wwwroot/benutzer.js` und `benutzer.css`.
- Tests: `Source/KanbanE.BL.Tests/Benutzerverwaltung/`, `Source/KanbanE.BL.IntegrationTests/Benutzerverwaltung/`, `Source/KanbanE.AcceptanceTests/Testfaelle/Benutzerverwaltung/` samt Testsprache und Treibern.
- Wireframe: [D0004](../Dokumentation/Wireframes/D0004.dc.html), Abschnitt „Benutzer“, `#benutzer-loeschen` und `#benutzer-geloescht` (Freigabe PO 2026-12-01) und die Notiz `#benutzer-notiz`.

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0407–B0413, B0453–B0455, I0021); welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Zeile und Zugang** (B0407, B0408)
   - 1.1 Migration `GeloeschtAm` mit Bedingung für den Superadmin; Sperre des Ziels (`UPDLOCK`), `MarkiereGeloescht`
   - 1.2 Filter `GeloeschtAm IS NULL` an Sitzungsauflösung, Schlüsselauflösung, Anmeldung (gelöscht = unbekannt, Scheinhash) und Sitzungssperre; Abtasttest über alle SQL-Texte
2. **Folgen der Eigner** (B0409, B0410, B0411)
   - 2.1 Sitzungen beenden, Keys widerrufen
   - 2.2 `EntziehenAlle` mit Ereignis je Board und Bestimmung der verwaisten Boards
   - 2.3 Person stilllegen (Spalte, Operation, Filter der Personensuche)
3. **Löschen** (B0412, B0413)
   - 3.1 `BenutzerLoeschen`: Recht → Form → Transaktion (Sperre → Sitzungen und Keys → Rechte → Person → `GeloeschtAm` → Ereignis `benutzer.geloescht`) → Commit → Bremse zurücksetzen
   - 3.2 Adapter `DELETE /api/benutzer/{kuerzel}`
4. **Liste und Maske** (B0453, B0454)
5. **Treiber und Testfälle** (B0455), geteilt mit den Karten #188, #20 und #87

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `Benutzerverwaltungsendpunkt` (Weg `MapDelete` neben Liste und Suche), `Anmeldepflicht`-Metadatum „nur Sitzung“, Zeilenaktionen in `benutzer.js`, Bindung in `Webanwendung.cs`.

- `BenutzerLoeschen` (Integration, Interactor) — `Task<Loeschergebnis> LoescheAsync(AngemeldeterBenutzer aufrufer, string kuerzel, CancellationToken ct)`; Ausgänge `Geloescht(kuerzel, verwaisteBoards)`, `KeinRecht`, `Unbekannt`, `SuperadminNichtLoeschbar`, `BereitsGeloescht`.
- `Zielbenutzer` (DTO, immutable) — Id, PersonId, Kürzel, Name, Superadmin, gelöscht.
- `Entzug` (DTO, immutable) — betroffene Boards mit alter Stufe und verwaiste Boards als benannte Collection.
- Operationen der Eigner (Ressourcenzugriff, werfen, je mit Transaktion des Aufrufers): `Benutzer.SperreNachKuerzel`, `Benutzer.MarkiereGeloescht`, `Sitzungen.BeendeAlle`, `ApiKeys.WiderrufeAlle`, `Rechte.EntziehenAlle`, `Personen.Stilllegen`.
- `BenutzerAuflisten` (bestehend) — Lesefrage ergänzt um Zustand `geloescht`, Reihenfolge „aktive zuerst“ und die verwaisten Boards je Seite.

### Änderungen an bestehenden Klassen

- Sitzungsauflösung, Schlüsselauflösung, `LiesBenutzerNachAnmeldename`, `SperreBenutzerWennHashUnveraendert`, Sperre aus B0442 (#87): Bedingung `GeloeschtAm IS NULL`.
- `Personensuche`: Bedingung „nicht stillgelegt“; die Personenliste bleibt unverändert.
- Test „Felder je Eintrag genau …“ der Liste (Matrix A6): `geloeschtAm` und `verwaisteBoards` nur bei Gelöschten.
- API-Beschreibung und `GET /api/endpunkte`: der neue Weg mit allen Fehlercodes; Abtasttest der Key-Wege bleibt unverändert (der Weg fehlt dort).

### Bauhinweise für den entwickler

- **Reihenfolge**: erst #87 (`EntziehenAlle`-Nachbar `RechtSetzen`, Sperrreihenfolge, `SperreAktivenNachKuerzel`) und #17 (Sitzungsauflösung liest die Passwortpflicht in derselben Zeile, B0433) auf `main` bringen, dann rebasen und bauen; `Sitzungen.BeendeAlle` und `Fehlversuchsbremse` zurücksetzen baut auch #20 — wer als Zweiter baut, übernimmt; ebenso Spalte und Operation der Stilllegung gegenüber #134. Die Zeilen der WBS (Bubbles unter I0021) können beim Merge textlich mit denen von #20 zusammenstoßen: beide Blöcke behalten.
- **Test zuerst**, in dieser Reihenfolge: Zeile und Sperre (Integration gegen SQL Server) → Zugang der Gelöschten mit Abtasttest (zuerst rot: der Mutant „Filter aus der Suche entfernt“) → Folgen der Eigner (Zähler: Abfragen unabhängig von der Zahl der Boards) → `BenutzerLoeschen` mit Haken statt nur Threads (Anmeldung gegen Löschen, Löschen gegen Recht vergeben) → Adapter (Akzeptanz, rohe Verbindung) → Liste → Maske (Browser). Jeder neue Test war einmal rot.
- **Matrixzeilen aktivieren**: `Angriffsmatrix-I0019-I0021.md` Zeilen I1–I15 werden Tests (Zuordnung: Zugang I1, I4, I5, I6; Spur und Boards I1, I14; Abweisungen I2, I3, I6, I10, I11; Gelöschte weg I7, I8, I9; Liste I9, I14; Maske I15; Sollte I12, I13); dazu F7 und G7 aus `Angriffsmatrix-I0087.md` (Einladen und Recht vergeben an Gelöschte, Wettlauf), die #87 mit `Assert.Ignore("vorgemerkt #21")` bzw. als Hinweis führt — jetzt scharf schalten.
- **Abtasttest** „jede SQL über `dbo.Benutzer` enthält `GeloeschtAm IS NULL` oder steht auf der Ausnahmeliste“: Abtastung über die Quelltexte der Topics `Benutzer`, `Benutzerverwaltung`, `Boards` und `Personen`; Ausnahmeliste benannt und begründet (Liste, Spur der Namen wie `BoardInfoRepository`, Merkmal der Personenliste, Verlauf); Positivkontrolle ≥ 17 Fundstellen (gezählt auf `main` am 2026-12-02: 17 Zeilen mit `dbo.Benutzer` in 7 Dateien, ohne die Fundstellen aus #87).
- **Ströme**: der offene Ereignisstrom endet am nächsten Herzschlag (≤ 20 s, A00081), weil die Sitzung weg ist; die Reihenfolge „erst `Abonniere`, dann Sichtbarkeit prüfen“ (Hinweis Ent3 der Matrix von #87) gilt für beide Karten.
- **Zeiten und Zuständigkeiten** gibt es im Code noch nicht (I0106, I0114 rot): die Spur wird heute über den Info-Bereich des Boards und die Personenliste geprüft; die Kriterien „Zeit und Zuständigkeit bleiben lesbar“ nehmen die Karten auf, die sie bauen.
- **Anmeldename im Log**: Protokollzeilen nennen nur das Kürzel; Probe: Markenwort `marke-login-21` als Anmeldename, Protokoll durchsuchen (Positivkontrolle: Marke steht in der Datenbank).
- **Erst zeichnen**: Artboard und Freigabe liegen vor; fehlende Zustände „sendet“ und „fehlgeschlagen“ des Löschens wie `#benutzer-sendet` und `#benutzer-fehlgeschlagen` des Anlegens.

## Tests

Nach Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- Abbildung des Zustands (`aktiv`, `muss-passwort-aendern`, `geloescht`) und die Reihenfolge „aktive zuerst, Name, Kürzel“ als Sortierschlüssel, falls als reine Funktion geführt.

**Integration:** Lesefragen und Operationen der Eigner gegen SQL Server mit Zählern (Abfragen je Aufruf, unabhängig von der Zahl der Boards bei 1, 10, 30); `BenutzerLoeschen` mit Haken (Anmeldung gegen Löschen, Löschen gegen Recht vergeben), 20 gleichzeitigen Aufrufen, Rollback je Schritt (Sollte) und aufzeichnendem Verteiler; Abtasttest der SQL-Texte.
**E2E:** API-Akzeptanz für Kriterien 1 bis 5 (Statuscodes, Reihenfolge der Abweisungen, Felder, rohe Verbindung für Pfade und Köpfe); Browser nur für Browser-Eigenes im Kriterium „Maske“ (Fokus, Esc, Doppelklick, Text statt Markup, Darstellung).

## Abhängigkeiten

- Abhängig von: R00012 Benutzer anlegen (I0019, auf `main`); R00035 Liste, Suche und Maske (I0185–I0187, auf `main`: Liste, Dialograhmen, `Benutzerverwaltung`); R00040 Rechte vergeben und entziehen (I0087, #87 in Arbeit: Sperrreihenfolge, `EntziehenAlle`-Nachbar, Matrix F7/G7); R00039 Vergebenes Passwort ersetzen (I0017, #17 in Arbeit: dieselbe Sitzungsauflösung); API-Keys (I0028, auf `main`: `WiderrufenAm`); ADR-0043, A00092, A00093.
- Berührt parallel: Karte #20 (R00036: `Sitzungen.BeendeAlle`, Bremse zurücksetzen, Zeilenaktionen, Verlauf zeigt `benutzer.geloescht`; „Passwort neu setzen“ prüft unter der Zeilensperre auch „nicht gelöscht“), Karte #134 (I0134: Zurückholen, `zustand` der Personenliste; übernimmt Spalte und Operation).
- Blockiert: nichts hart; I0106 und I0114 nehmen „Zuständigkeit und Zeit eines Gelöschten bleiben lesbar“ als Kriterium auf.

## Offene Fragen

Keine blockierenden; vorläufig gilt jeweils die Empfehlung (planer, Karte #21):

- **Wiederherstellen** (Betreiber): „löschen oder deaktivieren“ — ADR-0043 und das Artboard kennen nur Stilllegen ohne „Rückgängig“. Empfehlung: so lassen; ein Zurückholen wäre eine eigene Interaction (Vorbild I0134 für Personen) und wird nur auf Wunsch geplant.
- **Datenschutz**: ob Name und Anmeldename eines Gelöschten später entfernt oder anonymisiert werden, ist nicht entschieden (Sammelkarte „Ohne Mensch nicht lösbar“, #192); bis dahin gilt das Stilllegen ohne Anonymisierung.
- **Artboard**: die Zustände „sendet“ und „fehlgeschlagen“ für das Löschen sind nicht gezeichnet. Empfehlung: das Muster des Anlegens übernehmen, der ux-reviewer prüft; kein neuer Gestalterlauf.
- **Zeiten und Zuständigkeiten** im Fertig-Kriterium der Karte sind erst mit I0106 und I0114 herstellbar; heute prüft das Kriterium „Spur, Person und Boards“ den Info-Bereich und die Personenliste. Empfehlung: so lassen, die beiden Karten nehmen den Satz auf.
- **Laufende Timer** der Person beim Stilllegen beenden (A00092): noch ohne Gegenstand, entscheidet die Karte, die Zeiten baut (Empfehlung: beenden, Zeit bleibt gebucht).
- **Glossar** (fachspezialist): „verwaistes Board“ (Board ohne Administrator) und „Stilllegen“ eines Benutzers stehen nicht als eigene Einträge (D00042 trägt „löschen“ und „stillgelegt“).

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem?

Auslöser: der Betreiber meldete am 2026-12-02, dass er keine Benutzer löschen oder deaktivieren kann; ein ausgeschiedener Mitarbeiter behält heute Anmeldung, Keys und Boardrechte, und es gibt weder Weg noch Knopf. Wählt der Superadmin „Löschen“ und bestätigt die Folgen, endet in einer Transaktion jeder Zugang (Sitzungen, Keys, Rechte), die Person verschwindet aus der Auswahl für Zuständige, und die Zeile bleibt mit „gelöscht“ in der Liste — also verliert keine alte Aufgabe, kein Ereignis und keine Zeit ihren Urheber. Dass der Superadmin Boards ohne Administrator sofort sieht und selbst verwalten kann, verhindert, dass das Löschen eines einzigen Administrators ein Board unbedienbar zurücklässt. Hebel ist das Stilllegen statt des harten Löschens: zehn Fremdschlüssel bleiben gültig, der Zugang ist an einer Stelle zu (Filter plus Abtasttest), und die datenschutzrechtliche Frage bleibt eine eigene Entscheidung.

## Missing-Docs

- Keine.

## Notizen

**Optionen des Schnitts** (Skill `optionen-vor-entscheidung`; die technischen Optionen — Löschen als Zeile entfernen, Stilllegen oder Anonymisieren; Wohnort der Fachlogik — stehen mit Begründung in ADR-0043 Fragen 2 und 3):

| | A: eine Interaction mit API, Liste und Maske (gewählt) | B: API und Liste jetzt, Maske als eigene Interaction (Vorbild I0187) | C: je Folge ein Slice (Zugang, Rechte, Person) |
|---|---|---|---|
| Nutzbar nach dem ersten Slice | der Betreiber löscht im Browser | nur per API-Aufruf von Hand, genau der Zustand, über den er klagte | halber Zugang: Sitzung weg, Rechte bleiben |
| Parallel baubar | Zeile, Zugang und Folgen ja, Maske nach der Liste | Maske parallel zum Rest | nein, eine Transaktion |
| Größe | 10 Bubbles, über der Faustregel 8 | 8 und 2 Bubbles | 3–4 Bubbles je Slice, aber jeder für sich unsicher |
| Risiko | größerer Bau; Artboard-Lücke („sendet“, „fehlgeschlagen“) | die Maske wird wieder vertagt | verletzt Leitplanke 7 (eine Aktion, eine Transaktion) |

Empfehlung und Entscheidung: A — der Betreiber will im Browser löschen, die Maske war schon einmal vertagt. B bleibt als Schnittoption in der WBS-Notiz stehen, falls die Maske sich verzögert.

**Optionen für die Stilllegung der Person** (Director-Frage dieser Karte):

| | A: minimal mitbringen (gewählt) | B: auf #134 warten | C: löschen ohne Stilllegen der Person |
|---|---|---|---|
| Betreiber kann löschen | sofort | erst nach #134 | sofort |
| Fertig-Kriterium „Person stillgelegt“ | erfüllt | erfüllt | verletzt |
| Doppelter Bau | Spalte und Operation einmal; #134 übernimmt | keiner | keiner, später Nachzug |

Empfehlung: A — Spalte `StillgelegtAm`, `Stilllegen` und der Filter der Personensuche sind klein (B0411, 2 Stunden), der Rest von I0134 bleibt dort.

**Verworfene Alternativen:**
- Zeile hart löschen: zehn Fremdschlüssel (Aufgaben, Info, Ablage, Signale, Rechte, Personen) würden Urheber verlieren; widerspricht dem Fertig-Kriterium und dem Artboard.
- Name und Anmeldename sofort anonymisieren: zerstört die Lesbarkeit alter Aufgaben und ist eine Datenschutzentscheidung (Sammelkarte), nicht dieser Karte.
- Anmeldename nach dem Löschen wieder freigeben: zwei Zeilen gleichen Namens machen Protokoll und Verlauf mehrdeutig (PO 2026-12-01: bleibt vergeben).
- „Passwort neu setzen“ und Löschen auf einem Weg: zwei Rechtefragen auf einer Adresse (ADR-0018, ADR-0043).

**Außerhalb dieser Anforderung:** Wiederherstellen eines Gelöschten, Zurückholen der Person und Zeilenaktion der Personenliste (I0134), Spalten „Boards“ und „API-Keys“ der Liste (I0087, I0028), Anzeige des Verlaufs mit `benutzer.geloescht` (I0020, #20), Zeiten und Zuständigkeiten (I0106, I0114), Entfernen oder Anonymisieren von Name und Anmeldename (Datenschutz, Sammelkarte), Löschen oder Ersetzen des Superadmin (Notweg am Server, I0010).

**Umfang** (`/planung zaehlen I0021`, gezählt aus der Hypothesen-Zählung der Untergrenzen, ungemessen): 10 Bubbles (B0407–B0413, B0453–B0455), davon 3 Standardmuster (2 h) und 7 unklar (2–4 h): 20–34 h (3 × 2 + 7 × 2–4 = 6 + 14–28). Richtwerte, keine gemessene Dauer; über der Faustregel von 8 Bubbles, begründet in der WBS-Notiz von I0021. Nicht bis Bubble geplant: nichts; nicht enthalten: ein Gestalterlauf (Artboard liegt vor), die Karten I0020, I0134, I0106, I0114.
