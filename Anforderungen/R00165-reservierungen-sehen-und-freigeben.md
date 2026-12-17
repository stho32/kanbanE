---
id: R00165
status: In Arbeit
datum: 2026-12-15
---

# R00165: Reservierungen sehen und freigeben — Schloss an der Karte, Liste je Board, Freigeben nur der gesehenen Reservierung

## Beschreibung

Wer ein Board ansieht, erkennt an jeder Karte, ob eine Agenten-Instanz sie gerade reserviert hat, und öffnet vom Board-Kopf aus die vollständige Liste der Reservierungen des Boards mit Person, Instanz, Beginn und Ablauf. Ein Mensch mit `bearbeiten` gibt eine Reservierung dort frei, ohne Rückfrage. Freigegeben wird nur die Reservierung, die er gesehen hat: hat eine Instanz sie inzwischen verlängert oder übernommen, wird nichts freigegeben, und er sieht die neue Lage.

Diese Anforderung deckt Karte #74 (I0074) mit den Slices F0151 (Schloss und Liste lesen), F0152 (Bedingt freigeben) und F0153 (Reservierungen in der Boardsicht) ab. Nicht Teil: die Reservierung im Aufgabenfenster (I0264, PO #74 (2)), ein Sammelweg „alle freigeben“ (PO #74 (4)), der Filter `reserviert=ja|nein` (F0114), die Probe „Ziehen und Freigeben gleichzeitig“ (erst wenn I0038 und I0074 auf `main` liegen, Notiz an I0074).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (ein Kanban für Menschen und Agenten, jede Änderung sofort in allen offenen Sichten), Leitplanke 5 (deutsch, Ortszeit), 6 (Gleichberechtigung, ein Agent nie mehr als sein Benutzer), 11 (nie Eingaben im Protokoll).

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md) und [Karte](../Dokumentation/Domaenenwissen/D00007-karte.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md) (Kopf `X-KanbanE-Instanz`), [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [Recht](../Dokumentation/Domaenenwissen/D00010-recht.md)

„Reservierung“ und „Instanz-Kennung“ haben noch keinen eigenen Glossareintrag; siehe Missing-Docs.

## User Stories

Gegeben für alle Stories: die Personen und Boards aus R00145 — `mi` („Mira Imhof“) ist Mensch mit `bearbeiten` auf „Entwicklung“, `jb` („Jonas Bauer“) ist dort eingeladen, `st` hat den Key „factory“ mit der Agenten-Person `entw` (Name „Entwickler“), `tk` den Key „nacht“ mit `rev`; „Personal“ sieht `mi` nicht (auch `jb` nicht), der Superadmin `sa` sieht beide ohne eigenes Boardrecht; `entwicklung#2` „Rechnung“ liegt auf „Entwicklung“ und „Personal“, „Gehalt“ nur auf „Personal“. „Entwicklung“ hat 120 Karten in „Bereit“, darunter `entwicklung#1` „Login reparieren“. Reservierungen entstehen über `POST /api/aufgaben/{guid}/reservierung` (R00145); ein Ablauf wird im Akzeptanztest über einen zurückgeschobenen Beginn in der Test-Datenbank hergestellt. Zeiten in der Oberfläche in Ortszeit (Europe/Berlin, Winterzeit UTC+1).

### US-1

**Sehen, welche Karten reserviert sind**

Als `mi` möchte ich an jeder Karte und in einer Liste je Board sehen, welche Instanz welche Karte seit wann reserviert hat, damit ich eine liegengebliebene Reservierung erkenne, ohne jede Aufgabe einzeln zu öffnen.

**Szenario: Schloss und Liste**
- **Gegeben** `entwicklung#1` ist seit 2026-12-15T08:00:00Z von `entw` mit `lauf-7` reserviert, `entwicklung#77` (zweite Kartenseite) seit 09:30:00Z mit `lauf-8`, `entwicklung#5` seit genau 24 Stunden mit `lauf-6`
- **Wenn** `mi` um 10:00:00Z das Board, beide Kartenseiten von „Bereit“ und die Reservierungen des Boards liest
- **Dann** tragen `#1` und `#77` das Schloss mit Person `entw`, Instanz, Beginn und Ablauf (`#1`: 2026-12-16T08:00:00Z), alle übrigen Karten keins
- **Und** die Liste nennt 2 Reservierungen, zuerst `#1`, dann `#77`; `#5` fehlt

**Szenario: Eingeladene und Agenten sehen dasselbe**
- **Gegeben** die Reservierungen aus dem ersten Szenario
- **Wenn** `jb` mit Sitzung und `entw` mit Key „factory“ die Reservierungen von „Entwicklung“ lesen
- **Dann** sehen beide dieselbe Liste wie `mi`

**Szenario: Unsichtbares Board**
- **Gegeben** `mi` sieht „Personal“ nicht
- **Wenn** `mi` die Reservierungen von „Personal“ liest
- **Dann** antwortet die API 404 `board.nicht-gefunden`, dieselbe Antwort wie für ein Board, das es nicht gibt

### US-2

**Nur die gesehene Reservierung freigeben**

Als `mi` möchte ich, dass mein Freigeben nur die Reservierung löst, die ich gesehen habe, damit ich nie die frische Reservierung einer Instanz lösche, die gerade weiterarbeitet.

**Szenario: Inzwischen verlängert**
- **Gegeben** `entwicklung#1` ist seit 08:00:00Z von `lauf-7` reserviert, und `mi` hat diesen Beginn gelesen
- **Wenn** `lauf-7` um 09:00:00Z verlängert und `mi` danach mit dem gelesenen Beginn freigibt
- **Dann** antwortet die API 409 `reservierung.geaendert`, die Reservierung mit Beginn 09:00:00Z bleibt, und der Verlauf hat keinen Eintrag „freigegeben“

**Szenario: Inzwischen übernommen**
- **Gegeben** `mi` hat die Reservierung von `lauf-7` mit Beginn 2026-12-14T10:00:00Z gelesen
- **Wenn** sie um 2026-12-15T10:00:00Z abläuft, `rev` mit `lauf-8` die Karte reserviert und `mi` danach mit dem gelesenen Beginn freigibt
- **Dann** antwortet die API 409 `reservierung.geaendert`, und `lauf-8` hält die Karte

**Szenario: Mit dem aktuellen Beginn**
- **Gegeben** `entwicklung#1` ist seit 09:00:00Z von `lauf-7` reserviert, und `mi` hat diesen Beginn gelesen
- **Wenn** `mi` mit diesem Beginn freigibt
- **Dann** antwortet die API 204, die Karte ist frei, und der Verlauf hat einen Eintrag „freigegeben“ mit `mi`

**Szenario: Ungültiger Beginn**
- **Gegeben** `entwicklung#1` ist von `lauf-7` reserviert
- **Wenn** `mi` mit dem Beginn `gestern` freigibt
- **Dann** antwortet die API 400 `beginn.ungueltig`, und die Reservierung bleibt

### US-3

**Reservierungen in der Boardsicht**

Als `mi` möchte ich das Schloss auf dem Board sehen, sobald eine Instanz eine Karte reserviert, und eine Reservierung aus der Liste am Board-Kopf freigeben, damit ich ohne Werkzeug außerhalb des Boards aufräumen kann.

**Szenario: Schloss erscheint, Freigeben räumt auf**
- **Gegeben** `mi` hat „Entwicklung“ offen, keine Karte ist reserviert, der Board-Kopf zeigt „Reservierungen (0)“
- **Wenn** `entw` mit `lauf-7` um 08:00:00Z `entwicklung#1` per API reserviert
- **Dann** zeigt die Karte ohne Neuladen das Schloss mit „entw“ und dem zugänglichen Namen „Reserviert von Entwickler (entw) · Instanz lauf-7 · seit 09:00 · läuft ab 16.12.2026 09:00“, der Board-Kopf zeigt „Reservierungen (1)“
- **Und** gibt `mi` die Zeile im Fenster „Reservierungen“ frei, hört sie die Ansage „Reservierung an #1 „Login reparieren“ freigegeben.“, die Zeile und das Schloss verschwinden, und das Fenster zeigt „Keine Reservierungen auf diesem Board.“

**Szenario: Eingeladen ohne Freigeben**
- **Gegeben** `entwicklung#1` ist von `lauf-7` reserviert
- **Wenn** `jb` „Entwicklung“ öffnet und das Fenster „Reservierungen“ aufruft
- **Dann** sieht `jb` Schloss und Zeile, aber kein „Freigeben“ und keinen Hinweis darauf

**Szenario: Die Liste war veraltet**
- **Gegeben** `mi` hat das Fenster mit der Reservierung von `lauf-7` offen
- **Wenn** `lauf-8` die Karte übernimmt, bevor die Liste nachgeladen ist, und `mi` „Freigeben“ wählt
- **Dann** erscheint die Meldung „Die Reservierung hat sich inzwischen geändert. Es wurde nichts freigegeben, die Liste ist aktualisiert.“, und die Liste nennt `lauf-8`

## Funktionale Anforderungen
- Jede Karte des Boards (Boardsicht und jede Kartenseite) trägt die lebende Reservierung ihrer Aufgabe in derselben Form wie das Aufgaben-Lesen, sonst keine.
- Die Liste je Board nennt alle lebenden Reservierungen von Aufgaben mit Platz auf dem Board, unabhängig von den geladenen Kartenseiten, älteste zuerst, mit der Gesamtzahl und Seiten zu höchstens 100 Zeilen (Vorgabe 50).
- Sehen darf jeder, der das Board liest, Mensch wie Agent, Eingeladene eingeschlossen.
- Freigeben nimmt optional den gesehenen Beginn; ist die lebende Reservierung eine andere, ist die Antwort 409 `reservierung.geaendert`, und nichts wird geschrieben; ohne Beginn gilt R00145 unverändert.
- Wer freigeben darf, ändert sich nicht (R00145, PO #37 (1)); die Oberfläche zeigt „Freigeben“ nur ab `bearbeiten`.
- Die Boardsicht zeigt Schloss und Liste nach jedem Weckruf `aufgabe.geaendert` und liest am frühesten Ablauf der gezeigten Schlösser einmal nach; ob abgelaufen, entscheidet der Server.

### Wortlaute (PO #74, `AI-Team/po-entscheidungen.md` Zeile 580, wörtlich)
- Schloss an der Karte: sichtbar Symbol und Kürzel (Schloss-Symbol aus dem Symbolsatz, daneben das Kürzel, z. B. „entw“), nie nur Farbe; Tooltip und zugänglicher Name gleich: „Reserviert von {Name} ({Kürzel}) · Instanz {Kennung} · seit {Zeit} · läuft ab {Zeit}“, Zeit heute nur „14:05“, sonst „14.12.2026 14:05“.
- Zugang am Board-Kopf „Reservierungen (n)“; Fenstertitel „Reservierungen“; Spalten „Karte“ (Nummer und Titel, Link zum Aufgabenfenster), „Person“, „Instanz“, „Seit“, „Läuft ab“; Knopf „Freigeben“ mit zugänglichem Namen „Reservierung an #{Nummer} freigeben“, nur ab `bearbeiten`, bei `eingeladen` ohne Knopf und ohne Hinweis.
- Fuß: „Eine Reservierung hält 24 Stunden. Agenten lassen reservierte Karten beim Ziehen aus.“
- Leer: „Keine Reservierungen auf diesem Board.“ · Lädt: „Reservierungen werden geladen …“ · Ladefehler: „Die Reservierungen konnten nicht geladen werden.“ mit Knopf „Erneut versuchen“ · Sendet: Knopf „Gibt frei …“, gesperrt.
- Erfolg (Ansage, kein Banner): „Reservierung an #{Nummer} „{Titel}“ freigegeben.“; die Zeile verschwindet, der Zähler sinkt, der Fokus geht auf die nächste Zeile, sonst auf den Zugang.
- 409 `reservierung.geaendert` (sichtbare Meldung, `role=alert`): „Die Reservierung hat sich inzwischen geändert. Es wurde nichts freigegeben, die Liste ist aktualisiert.“
- 409 vergeben (für Menschen mit `bearbeiten` nicht erreichbar, Wortlaut für den Fall und den Zustand im Artboard): „Die Karte ist inzwischen an eine andere Instanz vergeben. Die Liste ist aktualisiert.“
- 403: „Du darfst auf diesem Board keine Reservierungen freigeben.“ · 404: „Diese Karte gibt es auf dem Board nicht mehr.“ (Liste neu laden) · Netz oder keine Antwort nach 15 s: „Das Freigeben konnte nicht bestätigt werden. Die Reservierung kann trotzdem freigegeben sein.“ · Jeder andere Fehler: „Die Reservierung konnte nicht freigegeben werden.“
- Zusatztexte des Artboards (PO #74, Zeile 581, wörtlich): Knopf des Fensters „Schließen“ (wie Escape, Fokus zurück auf den Zugang); Zählung am Seitenende „{geladen} von {anzahl}“, z. B. „50 von 53“; Knopf „Weitere laden“ lädt die nächste Seite (Vorgabe 50). Zählung und „Weitere laden“ stehen nur, solange die Antwort eine weitere Seite nennt (`weiter`); sind alle Zeilen geladen, fehlen beide.
- 401 führt zur Anmeldeseite ohne Meldung; 204 ohne Schloss zählt als Erfolg. Abgelaufene Reservierung: Schloss und Zeile verschwinden beim Nachlesen am frühesten `laeuftAb`, ohne Meldung.

## Nicht-funktionale Anforderungen
- Arbeit: das Lesen einer Spalte braucht mit und ohne Reservierung gleich viele Datenbankaufrufe; die Seitenabfrage der Liste liest höchstens `limit` + 1 Reservierungszeilen, die Anzahl höchstens so viele wie lebende, unabhängig von nicht reservierten und abgelaufenen (Zähler `ActualRowsRead` aus dem Plan, keine Wanduhr). Dafür kommt der Index `IX_AufgabeReservierung_Beginn (Beginn, AufgabeId) INCLUDE (PersonId, Instanz)` gleich mit (Migration 0056, Angriffsmatrix E3: ohne Index 5 030 gelesene Zeilen für 30 Treffer, ein Index ohne `INCLUDE` ändert den Plan nicht).
- Nebenläufigkeit: Karte, Kartenseite, Liste und Aufgaben-Lesen lesen ohne Sperrhinweis (ADR-0031) und warten nie auf ein laufendes Freigeben.
- Sicherheit: kein neuer Schreiber von `dbo.AufgabeReservierung`, kein neues Recht; 404 für unsichtbare Boards byte-gleich; `beginn` und Cursor an der Tür geprüft (400 vor der Datenbank); `409 reservierung.geaendert` erst hinter `Vergeben`, damit ein fremder Agent nichts über die Zeit erfährt und ein richtiger Beginn nie das Recht ersetzt. Reihenfolge der Abweisungen am `DELETE` (Angriffsmatrix E4): Aufgabenkennung → Körper → Kopf `X-KanbanE-Instanz` → Form von `beginn` (alles vor der Datenbank, gleich für sichtbare, unsichtbare und unbekannte Aufgaben) → sichtbar (404) → Recht (403) → Entscheidung (`OhneSchloss` 204, `Vergeben` 409) → Vergleich des `beginn` (409 `reservierung.geaendert`) → Löschen. Form von `beginn` (E2, E7): ordinal `^[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}(\.[0-9]{1,7})?(Z|[+-][0-9]{2}:[0-9]{2})$` mit ASCII-Ziffern, `-00:00` ungültig, danach exakt gelesen (Invariant) und als Zeitpunkt verglichen; der Cursor der Liste ist nicht an das Board gebunden, die Abfrage filtert auf das Board (E1). Die Antwortform `reservierung` ist genau `{person: {kuerzel, name}, instanz, beginn, laeuftAb}`, die Zeile der Liste genau `{aufgabe, nummer, titel, reservierung}`.
- Protokoll: `reservierungen.gelesen benutzerId boardId zeilen`, `aufgabe.freigegeben … ergebnis=geaendert`; die Instanz-Kennung nie im Wortlaut, nur ihre Länge (Leitplanke 11).
- Darstellung: Person, Name, Titel und Kennung nur als Text (X00013), über alle Stellen, an denen sie ins DOM gehen (Karte, Tooltip, zugänglicher Name, Fenster, Link, Ansage, Meldung); Linkziele nur aus der Aufgaben-Guid; Meldungen nur aus den festen Wortlauten, nie aus dem Körper einer Antwort; Handy ab 320 px, Bedienziele ≥ 44 px; Schloss nie nur durch Farbe.
- Beschreibung der API: Kurzform ≤ 24 576 B, Vollform ≤ 49 152 B, nie angehoben (R00134).

## Akzeptanzkriterien

### Schloss und Liste (F0151)
- [x] Gegeben `entwicklung#1` seit 2026-12-15T08:00:00Z von `entw` mit `lauf-7`, `entwicklung#77` (zweite Kartenseite) seit 09:30:00Z mit `lauf-8` und `entwicklung#5` seit genau 24 Stunden reserviert, wenn `mi` um 10:00:00Z das Board, beide Kartenseiten und die Reservierungen des Boards liest, dann tragen genau `#1` und `#77` das Schloss mit Person, Instanz, Beginn und Ablauf (Rechnung: 08:00:00Z + 24 h = 2026-12-16T08:00:00Z), und die Liste nennt die Anzahl 2, zuerst `#1`, dann `#77`.
- [x] Gegeben eine Reservierung mit Beginn 24 Stunden minus 1 Tick vor jetzt und eine mit Beginn genau 24 Stunden vor jetzt, wenn beide über das Aufgaben-Lesen, die Boardsicht, die Kartenseite und die Liste gelesen werden, dann ist die erste auf allen vier Wegen reserviert und die zweite auf keinem, mit derselben Antwort wie eine nie reservierte Aufgabe.
- [x] Gegeben drei lebende Reservierungen auf „Entwicklung“, wenn `jb` (eingeladen) und `entw` mit Key die Liste mit Seitengröße 2 lesen, dann kommt eine Seite mit 2 Zeilen und einem Verweis auf die nächste, diese mit 1 Zeile ohne Verweis, Anzahl jeweils 3; Seitengröße 0, 101 oder 200 ist 400 `lesen.limit-ungueltig`, ein veränderter Verweis 400 `lesen.cursor-ungueltig` — beides mit gleichem Körper für „Entwicklung“, „Personal“ und ein unbekanntes Board —, und mit gültiger Leseform bekommt `mi` für „Personal“ 404 `board.nicht-gefunden`, byte-gleich (Körper und Köpfe) zu einem unbekannten Board, mit Sitzung wie mit Key.
- [x] Gegeben ein Board mit 10 000 Plätzen und 5 000 abgelaufenen Reservierungen, wenn die Liste mit Seitengröße 50 bei 1, 10 und 30 lebenden Reservierungen gelesen wird, dann liest die Seitenabfrage jeweils höchstens 51 Reservierungszeilen und die Anzahl höchstens so viele wie lebende (Rechnung bei 30 lebenden: Seite ≤ 50 + 1 = 51, Anzahl ≤ 30; ohne Index heute 5 030); und eine Spalte mit 0 und mit 3 reservierten Karten braucht gleich viele Datenbankaufrufe.
- [x] Gegeben `entwicklung#2` „Rechnung“ (auf „Entwicklung“ und „Personal“) und „Gehalt“ (nur „Personal“) sind beide von `entw` mit `lauf-7` reserviert, wenn `mi` und `jb` die Liste von „Entwicklung“ und `sa` die von „Personal“ lesen, dann nennt „Entwicklung“ genau eine Zeile (`#2`) mit Anzahl 1 — „Gehalt“ fehlt in Zeilen und Anzahl —, „Personal“ zwei Zeilen mit Anzahl 2; die Karte `#2` auf „Entwicklung“ trägt das Schloss, und keine Antwort an `mi` oder `jb` nennt „Personal“.
- [x] Gegeben ein Verweis auf die nächste Seite aus der Liste von „Personal“ (gelesen von `sa`) und ein Verweis mit der Aufgabe „Gehalt“, wenn `mi` damit die Liste von „Entwicklung“ liest, dann antwortet die API 200 mit Zeilen nur von „Entwicklung“ nach dieser Position und derselben Anzahl wie ohne Verweis; ein Verweis mit einer unbekannten Aufgabe ergibt dieselbe Antwort wie einer mit „Gehalt“.
- [x] Gegeben eine lebende Reservierung, wenn Aufgaben-Lesen, Boardsicht, Kartenseite und Liste sie lesen, dann hat `reservierung` auf allen vier Wegen genau die Felder `person` (`kuerzel`, `name`), `instanz`, `beginn`, `laeuftAb` — kein `benutzer`, `benutzerId`, `personId`, `anmeldename` —, und `beginn` steht auf allen vier Wegen byte-gleich.
- [x] Gegeben `mi` hält ein Freigeben derselben Aufgabe nach dem gesperrten Lesen an (Haken `NachDemGesperrtenLesen`), wenn währenddessen `jb` Boardsicht, Kartenseite, Liste und Aufgabe liest, dann antworten alle vier, bevor das Freigeben weiterläuft.

### Bedingt freigeben (F0152)
- [x] Gegeben `mi` hat die Reservierung von `lauf-7` mit Beginn 2026-12-14T10:00:00Z gelesen, wenn sie um 2026-12-15T10:00:00Z abläuft, `lauf-8` übernimmt und `mi` danach mit dem gelesenen Beginn freigibt, dann antwortet die API 409 `reservierung.geaendert`, `lauf-8` hält die Karte, und der Verlauf hat keinen Eintrag „freigegeben“; dasselbe gilt, wenn `lauf-7` dazwischen verlängert hat.
- [x] Gegeben eine Reservierung mit Beginn `2026-12-15T08:00:00Z`, `…08:00:00.5Z` oder `…08:00:00.1234567Z`, wenn `mi` den Beginn aus der Leseantwort unverändert, mit `Z` oder mit `+00:00` geschrieben, beim Freigeben mitgibt, dann antwortet die API 204 und die Karte ist frei; ebenso für einen Beginn mit 6 Nachkommastellen (`…08:00:00.714622+00:00`, wie der Server ihn schreibt) und für denselben Zeitpunkt mit `+02:00` geschrieben (`…10:00:00+02:00`); ein um 1 Tick (100 ns) anderer Beginn ergibt 409 `reservierung.geaendert`.
- [x] Gegeben `entwicklung#1` ist von `entw` mit `lauf-7` reserviert, wenn `mi` mit einem `beginn` der Form leer, `kaputt`, nur Datum, ohne Versatz (`2026-12-15T08:00:00`), 8 Nachkommastellen, `z` klein, Leerzeichen statt `T`, Leerraum am Rand, Komma statt Punkt, `+0000`, `-00:00`, `+14:01`, `24:00:00`, `0001-01-01T00:00:00+14:00`, Kulturform (`15.12.2026 08:00:00 +00:00`), arabisch-indischen Ziffern, rohem `+` (wird zum Leerzeichen) oder zweimal (auch als `BEGINN`) freigibt, dann antwortet die API 400 `beginn.ungueltig` ohne den Wert, byte-gleich für `#1`, „Gehalt“ und eine unbekannte Aufgabe, und die Reservierung bleibt; `0001-01-01T00:00:00Z` und `9999-12-31T23:59:59.9999999Z` sind gültig und ergeben 409 `reservierung.geaendert`, nie 500.
- [x] Gegeben `entwicklung#1` ist von `entw` mit `lauf-7` reserviert, wenn `rev` mit `lauf-9` den **richtigen** Beginn mitgibt, dann antwortet die API 409 `reservierung.vergeben`, nie `geaendert` und nie 204, und die Reservierung bleibt; `jb` bekommt mit jedem gültigen Beginn 403 `recht.fehlt`; `sa` mit dem richtigen Beginn 204, mit einem alten 409 `reservierung.geaendert`.
- [x] Gegeben `entwicklung#1` ist reserviert, wenn `mi` mit `beginn=kaputt` zugleich einen Körper (`Content-Length: 16385`), einen ungültigen Kopf `X-KanbanE-Instanz: lauf 7` oder eine ungültige Aufgabenkennung sendet, dann gewinnt die frühere Prüfung: 413 mit `Connection: close`, 400 `instanz.ungueltig` bzw. 400 `aufgabe.ungueltig`; erst ohne diese Fehler 400 `beginn.ungueltig`.
- [x] Gegeben `entwicklung#1` ist von `st` mit `lauf-7` reserviert, wenn `rev` mit `lauf-9` und einem falschen Beginn freigibt, dann 409 `reservierung.vergeben` (nicht `geaendert`); gibt `mi` eine schon freie Karte mit beliebigem Beginn frei, dann 204; mit dem Beginn `gestern` 400 `beginn.ungueltig` und die Reservierung bleibt; ohne Beginn verhält sich Freigeben wie in R00145.

### Reservierungen in der Boardsicht (F0153)
- [x] Gegeben `mi` hat „Entwicklung“ offen, wenn `entw` mit `lauf-7` um 08:00:00Z `entwicklung#1` reserviert, dann zeigt die Karte ohne Neuladen das Schloss mit „entw“ und dem zugänglichen Namen „Reserviert von Entwickler (entw) · Instanz lauf-7 · seit 09:00 · läuft ab 16.12.2026 09:00“ (Rechnung: 08:00Z = 09:00 Ortszeit, Ablauf 24 h später am Folgetag), und der Board-Kopf zeigt „Reservierungen (1)“; `jb` sieht Schloss und Liste ohne „Freigeben“.
- [x] Gegeben `entwicklung#1` ist die einzige Reservierung, wenn `mi` sie in der Liste freigibt, dann hört sie „Reservierung an #1 „Login reparieren“ freigegeben.“, Zeile und Schloss verschwinden, der Board-Kopf zeigt „Reservierungen (0)“ und die Liste „Keine Reservierungen auf diesem Board.“; hat `lauf-8` vorher übernommen, erscheint stattdessen „Die Reservierung hat sich inzwischen geändert. Es wurde nichts freigegeben, die Liste ist aktualisiert.“, und die Liste nennt `lauf-8`.
- [x] Gegeben 53 lebende Reservierungen auf „Entwicklung“, wenn `mi` das Fenster „Reservierungen“ öffnet, dann stehen 50 Zeilen, die Zählung „50 von 53“ und der Knopf „Weitere laden“; danach stehen 53 Zeilen ohne Zählung und ohne „Weitere laden“, und „Schließen“ führt zum Zugang zurück.
- [x] Gegeben die Person `entw` heißt `<img src=x onerror=alert(1)>"' onmouseover=x` und `entwicklung#1` heißt `</td><svg onload=alert(1)>javascript:x`, wenn `mi` das Board mit der reservierten Karte öffnet, das Fenster aufruft und freigibt, dann erscheinen Name und Titel an jeder Stelle (Karte, Tooltip, zugänglicher Name, Fenster, Ansage) als Text: die Abtastung aller dieser Stellen findet 0 neue Elemente und 0 Ereignis-Handler, der Link der Zeile zeigt auf `#/board/entwicklung/aufgabe/{guid}`, und der zugängliche Name des Knopfs ist „Reservierung an #1 freigeben“ ohne Titel.
- [x] Gegeben `mi` hat das Board mit einer Reservierung offen, deren Ablauf erreicht wird, ohne dass jemand sie anfasst, wenn der Ablauf vorbei ist, dann verschwinden Schloss und Zeile beim nächsten Nachlesen ohne Meldung, und der Board-Kopf zeigt „Reservierungen (0)“.

## Betroffene Verzeichnisstruktur
Leseweg der Liste im Themenordner `Source/KanbanE.BL/Aufgaben/Reservierung/` (A00177: `BoardReservierungenLesen`, Leser, Leseform), das Schloss an der Karte in `Source/KanbanE.BL/Boards/Ansicht/` (`BoardleseRepository`, `Karte`, `BoardAnsehen`, `KartenSeiteLesen`); der bedingte Vergleich in `AufgabeFreigeben` (A00154); Endpunkte `Source/KanbanE.Web/Boards/Boardreservierungsendpunkt.cs` und `Source/KanbanE.Web/Aufgaben/Aufgabenreservierungsendpunkt.cs`; Oberfläche `Source/KanbanE.Web/wwwroot/board-reservierungen.js` (neu) und eine Zeile in `board-sicht.js` (`baueKarte`); Tests spiegeln die Themenordner, Akzeptanztests unter `Testfaelle/Reservierung/`. Migration `Source/KanbanE.BL/Migrationen/0056_aufgabe_reservierung_beginn.sql` (Index, idempotent; Nummer am 2026-12-15 gegen `main` und alle `karte/*` geprüft: Dateien bis 0050, 0051–0055 auf anderen Zweigen geplant — beim Merge erneut prüfen).

## Technische Überlegungen

Entscheidungen: [ADR-0119](../Dokumentation/ADRs/0119-reservierungen-sehen-und-freigeben-schloss-an-der-karte-aus-demselben-lesen-liste-je-board-als-eigener-leseweg-freigeben-nur-bedingt-auf-die-gesehene-reservierung.md) (Varianten A, F2, L1; Festlegungen 1–10; Durchsetzung; Pre-Mortem), Bausteine [A00177](../Dokumentation/Architektur/A00177-board-reservierungen.md) (Leser, „Erster Test“) und [A00178](../Dokumentation/Architektur/A00178-reservierungen-in-der-oberflaeche.md) (Oberfläche, „Erster Test“), Soll in A00154 und A00028; PO-Entscheidungen #74 (`AI-Team/po-entscheidungen.md`, Zeilen 576–580).

Artboard: `Dokumentation/Wireframes/D0007.dc.html` („Board“ samt `BoardHandy`) — der Abschnitt für Schloss, Zugang, Fenster und die Zustände leer, lädt, Ladefehler, sendet, 403, 409 vergeben, 409 geändert, Ablauf (320 px, Ziele ≥ 44 px) zeichnet der gestalter vor dem Bau von F0153; er gilt für F0153 als Vorgabe.

### Ablauf
1. **Schloss an der Karte**: `BoardAnsehen` bzw. `KartenSeiteLesen` mit `@Jetzt` aus dem `TimeProvider` → Karten-Teilabfrage mit `LEFT JOIN dbo.AufgabeReservierung r WITH (FORCESEEK) … AND {Reservierungssicht.Lebend}` und Personenjoin → `Karte.reservierung` (`Reservierungsbild?`).
2. **Liste**: `GET /api/boards/{slug}/reservierungen?nach=&limit=`
   - 2.1 Leseform prüfen (400) → Sichtbarkeit des Boards (404 byte-gleich) → Anzahl (`COUNT`) und Seite (`limit + 1`) ab Cursor (`Beginn`, `AufgabeId`).
   - 2.2 Antwort `{anzahl, reservierungen: [{aufgabe, nummer, titel, reservierung}], weiter}`; Protokoll `reservierungen.gelesen`.
3. **Freigeben**: `DELETE /api/aufgaben/{guid}/reservierung?beginn=`
   - 3.1 `beginn` an der Tür lesen (400 `beginn.ungueltig`).
   - 3.2 sichtbar (404) → Recht (403) → `Reservierungsentscheidung` (`OhneSchloss` 204, `Vergeben` 409).
   - 3.3 Neu: `beginn` gesetzt, Zeile lebend, Beginn anders ⇒ 409 `reservierung.geaendert`, nichts geschrieben; sonst löschen wie heute.
4. **Oberfläche**: `baueKarte` zeichnet das Schloss; `board-reservierungen.js` führt Zugang, Fenster und Freigeben; Weckruf `aufgabe.geaendert` → Spalte und (bei offenem Fenster oder gezeigter Anzahl) Liste nachlesen; am frühesten `laeuftAb` einmal nachlesen (frühestens alle 30 s).

### Grobentwurf

Vorplanung aus der WBS (F0151: B1764–B1771, F0152: B1772–B1776, F0153: B1777–B1782) — welche Bubbles es am Ende werden, entscheidet der entwickler:

| Bubble | Eingabe → Ausgabe | Aufwand |
|---|---|---|
| B1764 Karte trägt `reservierung` aus demselben Lesen | Board, Spalte, Cursor + jetzt → `Karte` mit `Reservierungsbild?` | 2-4 |
| B1765 Antworten Boardsicht und Kartenseite | `Karte` → JSON-Feld `reservierung` | 2 |
| B1766 Reservierungen eines Boards lesen (Repository) und Index (Migration 0056) | BoardId + jetzt + Cursor? + limit → Zeilen + Anzahl | 2-4 |
| B1767 Leseform `nach` und `limit` | Abfragewerte → Leseform oder Fehler | 2 |
| B1768 `BoardReservierungenLesen` (Interactor) | Benutzer + slug + nach? + limit? → Gefunden / NichtGefunden / FalscheLeseform | 2-4 |
| B1769 Endpunkt `GET /api/boards/{slug}/reservierungen` | HTTP → Antwort (Beschreibung vor/nach gemessen) | 2 |
| B1770 Frist gleich über alle Lesepfade | gestellte Uhr + Reservierung → Antworten aller Pfade | 2 |
| B1771 Testfälle „Schloss und Liste“ | Bausteine → API-Treiber | 2 |
| B1772 Abfrageparameter `beginn` lesen | Kopfwerte → KeinBeginn / Beginn / Ungueltig | 2 |
| B1773 Vergleich in `AufgabeFreigeben` | … + Beginn? → Freigegeben / OhneSchloss / Geaendert / Abweisung | 2-4 |
| B1774 Endpunkt `DELETE …?beginn=` | HTTP → Antwort (Beschreibung vor/nach gemessen) | 2-4 |
| B1775 Rundlauf des `beginn` | Beginn in der Test-Datenbank → Leseantwort → `DELETE` → Status | 2-4 |
| B1776 Testfälle „Bedingt freigeben“ | Bausteine → API-Treiber | 2 |
| B1777 Zeitangabe der Reservierung | Zeitpunkt + jetzt → Text | 2 |
| B1778 Schloss an der Karte | `Karte.reservierung` → DOM | 2-4 |
| B1779 Zugang „Reservierungen (n)“ und Fenster | Liste → Zugang, Fenster | 2-4 |
| B1780 Freigeben aus dem Fenster | Klick + Zeile → `DELETE` → Zustand | 2-4 |
| B1781 Nachlesen bei Weckruf und am Ablauf | Weckruf / `laeuftAb` → Nachlesen | 2-4 |
| B1782 Testfälle „Reservierungen in der Boardsicht“ | Bausteine → Browser-Treiber | 2-4 |

### Änderungen an bestehenden Klassen
- `BoardAnsehen`, `KartenSeiteLesen` — Konstruktorparameter `TimeProvider`; Start und Tests ziehen mit.
- `BoardleseRepository`, `Karte`, `Boardsichtantwort`, `Kartenseitenantwort` — Join und Feld `reservierung`.
- `AufgabeFreigeben`, `Freigabeergebnis`, `Aufgabenreservierungsendpunkt` — Parameter `beginn`, Ergebnis `Geaendert`, 409 `reservierung.geaendert`, 400 `beginn.ungueltig`.
- `board-sicht.js` — eine Zeile in `baueKarte`, Weckruf liest bei offenem Fenster die Liste mit.

## Tests
Ebenen je Kriterium (Vorschlag): F0151-Kriterien 1–4 als Integrationstest gegen die Interactors mit `GestellteUhr` (Zähler für Datenbankaufrufe und gelesene Zeilen), dazu ein Akzeptanztest über das echte Programm für Pfad, Codes, Cursor und Sicht; F0152-Kriterien als Integrationstest gegen `AufgabeFreigeben` mit deterministischem Haken (`Reservierungshaken`) statt Threads, dazu der Rundlauf über das echte Programm (Beginn in der Test-Datenbank gesetzt); F0153-Kriterien als Browser-Test mit verzögert antwortendem Fake und ein Browser-E2E gegen das echte Programm nur für das Eigene des Browsers (Weckruf ohne Neuladen, Fokus, Ansage, Fremdtext als Text, 320 px). Reine Unit-Tests: Leseform der Liste, Lesen des `beginn` (je Form eine Zeile, Tabellentest), Zeitangabe. Nachtrag aus der Angriffsmatrix: Zweitboard, fremder Verweis, Feldliste und „Lesen wartet nie“ als Integrationstest gegen die Interactors (Haken `NachDemGesperrtenLesen`, Zähler `ActualRowsRead`); Form, Reihenfolge der Abweisungen und Byte-Gleichheit als Akzeptanztest über das echte Programm (rohe Köpfe, Körper); fremder Agent und Superadmin als Integrationstest gegen `AufgabeFreigeben`; Seiten des Fensters und Fremdtext als Browser-Test mit Abtastung aller DOM-Stellen (Mutant `innerHTML` an einer Stelle wird rot), Zusatztexte mit verzögert antwortendem Fake.

## Abhängigkeiten
- Abhängig von: I0037 Reservieren und freigeben (gruen, R00145); F0153 braucht F0151 und F0152; F0153 zusätzlich das Artboard D0007 (gestalter, Freigabe product-owner).
- Blockiert: I0264 Reservierung im Aufgabenfenster zeigen.

## Offene Fragen
- keine, die diese Anforderung aufhalten; die vier Fragen der ADR-0119 hat der product-owner am 2026-12-15 entschieden (Zeilen 576–580). Planungsentscheidungen nach Empfehlung stehen in der WBS unter „Offene Fragen“, Eintrag „Reservierungen sehen und freigeben“.

## Manuelle Vorbereitungstätigkeiten
- Artboard D0007 „Board“ samt `BoardHandy` für Schloss, Zugang und Fenster (gestalter) vor dem Bau von F0153.

## Manuelle Nachbereitungstätigkeiten
- Kurz- und Vollform der Beschreibung vor und nach der Karte gemessen nennen; über 44 237 B Vollform (oder 22 118 B Kurzform) legt der Director die Karte „Beschreibung kompakter“ an, nie anheben.
- Liegen I0038 (#38) und I0074 beide auf `main`: Probe „Ziehen und Freigeben gleichzeitig“ (Notiz an I0074).

## Warum löst diese Anforderung das Problem? (Pflicht)

Seit I0037 können Agenten-Instanzen Karten reservieren, aber kein Mensch sieht es: das Schloss steht nur im Lesen einer einzelnen Aufgabe, und eine abgestürzte Instanz hält ihre Karten bis zu 24 Stunden, ohne dass jemand es bemerkt. Trägt die Karte das Schloss aus demselben Lesen wie ihre übrigen Angaben, erscheint es über den vorhandenen Weckruf in jeder offenen Sicht; die Liste je Board zeigt alle Reservierungen, auch jenseits der geladenen 50 Karten einer Spalte, älteste zuerst — genau die, die ein Mensch aufräumt. Weil das Freigeben den gesehenen Beginn mitschickt, löst der Klick nur, was der Mensch gesehen hat; eine inzwischen verlängerte oder übernommene Reservierung bleibt, und der Mensch sieht die neue Lage statt einer still gelöschten Arbeit. So wird das kooperative Schloss für Menschen sichtbar und handhabbar, ohne einen neuen Schreiber, ein neues Recht oder einen neuen Ereignistyp.

## Missing-Docs
- Glossareinträge „Reservierung“ und „Instanz-Kennung“ fehlen (wie in R00145).

## Notizen
- Verworfene Alternativen: siehe ADR-0119 — B (nur Liste, Schloss im Browser zusammengesetzt: zwei Lesungen, Flackern), C (Liste aus geladenen Karten: unvollständig über 50 Karten), D (Filter `reserviert` an der Aufgabenliste: hängt an F0114, falsche Reihenfolge, keine Anzahl), F1 (unbedingtes Freigeben: löscht Ungesehenes), F3 (Rückfrage: schützt nicht vor Veralterung), F4 (ETag: neuer Mechanismus), L2/L3 (Ort des Lesens).
- Zuschnitt: drei Features statt einer Interaction ohne Feature, weil Server-Lesen, bedingtes Freigeben und Oberfläche getrennt fertig und getrennt prüfbar werden; F0151 und F0152 sind parallel baubar, F0153 braucht beide und das Artboard.
- Grenzfälle, Mutanten („Vergleich weg“, „≤ statt <“), Kontrollpaare und Zähler stehen in den Fertig-Kriterien der Bubbles B1764–B1782 und in A00177/A00178 „Notizen“, nicht hier (Projektregel „Schlank planen“, zehn Kriterien).
- Nachtrag 2026-12-15 (planer, Lauf 74-planer-2) nach der Angriffsmatrix `Dokumentation/Sicherheit/Angriffsmatrix-I0074.md` (Muss-Zeilen A9, B3, C5, D5, D6, D8, D10, E3, G1–G3, G5, G8, H1, H2, H4; Entscheidungen E1–E7 nach Empfehlung) und der Artboard-Freigabe PO #74 Zeile 581 (Zusatztexte): Wortlaute, Nicht-funktionale Anforderungen, Kriterien F0151 (+4), F0152 (+3), F0153 (+2), Verzeichnisstruktur und Tests ergänzt; „zweimal gesendet“ steht jetzt im Kriterium der Form. Keine User Story geändert. Die Zuordnung Matrix-Zeile → Bubble steht in den Fertig-Kriterien B1764–B1782 und stimmt mit der Spalte „Bubble“ der Matrix überein.
- Umfang (gezählt nach der Regel von `/planung zaehlen`: klar 2 h, unklar 2–4 h, Richtwerte ungemessen; Stand Nachtrag): 19 Bubbles · 8 klar · 11 unklar · 38–60 h — F0151: 8 Bubbles (5 klar, 3 unklar, 16–22 h), F0152: 5 Bubbles (2 klar, 3 unklar, 10–16 h), F0153: 6 Bubbles (1 klar, 5 unklar, 12–22 h). Vorher 38–54 h; gewachsen um B1768, B1774, B1778 (je 2 → 2–4 h) durch die Muss-Zeilen der Matrix. Nicht enthalten: I0264 (nicht verfeinert).
