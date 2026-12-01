---
id: R00023
status: Neu
datum: 2026-12-01
ursprung: Bug-Report
ursprungslauf: R00009
---

# R00023: Behebung der Verklemmung zwischen Board lesen und Aufgabe anlegen

## Beschreibung

Wird ein Board gelesen, während auf demselben Board Aufgaben angelegt werden, antwortet die Board-Sicht unter Last mit HTTP 500: SQL Server wählt den Leser als Opfer einer Verklemmung (Fehler 1205). Auf `main` e44d815 sind es 91–163 Antworten 500 je 90-s-Lauf, die Board-Sicht braucht im 95. Perzentil 876–2 600 ms (Lauf 176-entwickler-6, Befundkarte #184). R00009 sagt zu, dass gleichzeitige Anlegen ohne Verklemmung laufen und die Board-Sicht währenddessen antwortet — diese Zusage hält der Bestand unter Last nicht.

Erwartet: Lesen und Anlegen auf demselben Board laufen gleichzeitig ohne Fehler; die Board-Sicht zeigt den bestätigten Stand und wartet nicht auf offene Anlegen.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 1 (Menschen und Agenten gleichberechtigt über Oberfläche und API), Leitplanken 7 (Integrität) und 12 (API p95 unter 300 ms).

Die Anforderung klammert die Interaction **I0184** „Board lesen während Aufgaben angelegt werden“ der WBS (Dialog D0010, Befundkarte #184). Entwurf: ADR-0031.

### Domänenbezug
- [Board](../Dokumentation/Domaenenwissen/D00001-board.md), [Spalte](../Dokumentation/Domaenenwissen/D00003-spalte.md), [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md), [Nummernkreis](../Dokumentation/Domaenenwissen/D00005-nummernkreis.md), [Platz](../Dokumentation/Domaenenwissen/D00022-platz.md), [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)

## User Stories

### US-1
**Board lesen, während Agenten Aufgaben anlegen**

Als `mi`, die „Entwicklung“ geöffnet hat, während Agenten per API Aufgaben darauf anlegen, möchte ich, dass das Board immer antwortet, damit ich nie eine Fehlerseite statt meiner Karten sehe.

**Szenario: Anlegen offen, ein späteres Anlegen schon fertig**
- **Gegeben** „Entwicklung“ mit den Spalten „Zu erledigen“ (Aufgabe `#1`) und „In Arbeit“ (leer); ein Agent legt „A“ in „In Arbeit“ an, dessen Anlegen noch nicht abgeschlossen ist; ein zweiter Agent legt danach „B“ in „In Arbeit“ an, und das ist abgeschlossen (`#2`)
- **Wenn** `mi` das Board liest
- **Dann** antwortet das Board, ohne auf „A“ zu warten, mit `#1` in „Zu erledigen“ und `#2` „B“ in „In Arbeit“; „A“ fehlt
- **Und** nach dem Abschluss von „A“ trägt sie `#3`, und das nächste Lesen zeigt „In Arbeit“ mit `#2` „B“ oben und `#3` „A“ darunter (der Platz folgt dem Beginn des Anlegens, „B“ begann später; die Nummer folgt dem Abschluss)

### US-2
**Board unter dem Lastprofil der Agenten**

Als Agent, der per API auf einem Board liest und anlegt, möchte ich unter dem Lastprofil von 28 Clients keine Antwort 500 bekommen, damit ich nicht wiederholen oder raten muss, ob ein Board gerade lesbar ist.

**Szenario: Lastprobe der Befundkarte**
- **Gegeben** ein Board mit 1000 Aufgaben in „Zu erledigen“ und 28 parallele Clients
- **Wenn** 90 s lang je Sekunde 12 `POST /api/aufgaben` und 25 `GET /api/boards/<slug>` auf dasselbe Board laufen
- **Dann** gibt es 0 Antworten 500, 0 Einträge `sql_nummer=1205` im Log und `GET`-Board-p95 < 300 ms

### US-3
**Karte bewegen neben einem offenen Anlegen**

Als `mi` möchte ich eine Karte zwischen zwei andere ziehen können, während ein Agent in dieselbe Spalte anlegt, damit mein Zug nie mit einem Fehler endet.

**Szenario: Zug in eine Lücke, die ein offenes Anlegen belegt**
- **Gegeben** „In Arbeit“ mit drei bestätigten Karten, ein Agent legt in „In Arbeit“ an und hat den Platz zwischen der ersten und zweiten Karte bekommen, ohne abgeschlossen zu sein
- **Wenn** `mi` eine Karte aus „Zu erledigen“ auf Platz 2 von „In Arbeit“ zieht
- **Dann** endet der Zug nach dem Abschluss des Anlegens erfolgreich, beide Karten liegen auf verschiedenen Plätzen, und es gibt keine Antwort 500

## Ursachenanalyse

### Root Cause
Belegt durch den Deadlock-Graphen (`gemeinsam/scratchpad/entw1-176/lastmessung/deadlock-roh.xml` der Factory-Ablage) und die deterministische Nachstellung in ADR-0031, Abschnitt „Erprobt“ (1205 nach 2,9 s, dreimal):

- `Source/KanbanE.BL/Aufgaben/AufgabeAnlegen.cs:94` legt den Platz an (X-Sperre auf `dbo.Platz` bis zum Commit) und zieht in Zeile 97 die Nummer zuletzt (`NummernkreisRepository.NaechsteAsync`, X auf `dbo.Nummernkreis`).
- `Source/KanbanE.BL/Boards/Ansicht/BoardleseRepository.cs` (`LiesSpaltenMitErsterSeite`, über `LiesSpaltenAsync` Zeile 109) liest unter `read committed` mit Sperren je Karte `Platz`, `Aufgabe` und `LEFT JOIN dbo.Nummernkreis` und hält die S-Sperre der zuletzt gejointen Nummernkreis-Zeile, während er auf die nächste `Platz`-Zeile wartet.
- Kreis: Der Platz-Folgenwert fällt (`SEQUENCE PlatzOben`); ein später begonnenes Anlegen W2 (kleinerer Wert) wird vor dem früheren W1 fertig. Der Leser liest W2s fertige Zeile samt Nummernkreis (S), trifft auf W1s offene Platz-Zeile (wartet), W1 will den Zähler (wartet auf den Leser).
- Ausgeschlossen: mit nur einem offenen Anleger gibt es keinen Kreis, der Leser wartet nur (2,6 s) — das ist die zweite Hälfte des Befunds (p95).

### Betroffene Komponenten
- Läufer der Migrationen (`Source/KanbanE.BL/Migrationen/MigrationenEinspielen.cs`) — setzt künftig die Datenbankeinstellung
- `Source/KanbanE.BL/Boards/Platzierung/PlatzRepository.cs` — Lesungen in der schreibenden Transaktion des Bewegens
- unverändert: `BoardleseRepository`, `AufgabeAnlegen`, `NummernkreisRepository`, keine Migrationsdatei

## Lösungsvorschlag

### Langfristige Lösung
ADR-0031 Option A: `READ_COMMITTED_SNAPSHOT ON` an der Datenbank, gesetzt vom Läufer beim Start (vor dem Lesen des Journals, außerhalb jeder Transaktion, `WITH ROLLBACK IMMEDIATE`, nur wenn noch 0). Jedes Lesen ohne Hinweis liest den bestätigten Stand ohne Lesesperren — die Klasse Leser-gegen-Schreiber ist weg, nicht nur die Kante über `Nummernkreis`. Die drei Platz-Lesungen des Bewegens (`LiesBisherigenPlatz`, `LiesNachbarn`, `LiesHoechstePosition`) lesen `dbo.Platz WITH (READCOMMITTEDLOCK)` und behalten damit ihre Sperre (ADR-0031 Festlegung 2). Fehlt dem Login das Recht, verweigert der Start mit Code 3 und nennt die Einstellung.

### Alternative Ansätze
Abgewogen in ADR-0031, Abschnitt „Optionen“ (Proben dort):
- B Snapshot nur für das Board-Lesen — jeder künftige Lesepfad müsste es wissen, die Klasse bleibt offen.
- C Nummer zuerst ziehen — Anleger laufen hintereinander, Leser warten weiter (2,0 s).
- D Lesen ohne Nummernkreis-Join — Leser warten weiter auf offene Plätze (p95 1,1–2,6 s).
- E Wiederholung bei 1205 — heilt die Wartezeit nicht, bricht „keine Wiederholungsschleife“ und die Abnahme.
- F `NOLOCK`/`READPAST` — schmutzige oder fehlende Karten.

## Test-Strategie

### Unit Test zur Bug-Reproduktion
Kein Unit-Test: der Fehler entsteht nur im Zusammenspiel zweier Transaktionen auf SQL Server. Reproduktion als deterministischer Integrationstest (`KanbanE.BL.IntegrationTests`, gegen SQL Server, Test zuerst):

- Arrange: Board mit zwei Spalten, in Spalte 1 eine Aufgabe mit Nummer. W1 legt in Spalte 2 an und hält an einem Haken im Repository nach `PlatziereObenAsync`, vor `NaechsteAsync` (`TaskCompletionSource`). W2 legt danach in Spalte 2 an und wird fertig.
- Act: `BoardleseRepository.LiesSpaltenAsync` lesen, danach W1 freigeben.
- Assert: der Leser ist fertig, bevor W1 freigegeben wird (`Task.WhenAny`, Frist 5 s), ohne Ausnahme, W1 nicht in der Antwort, W2 darin; danach laufen W1 und W2 durch, die Nummern sind lückenlos.
- Rot-Beleg auf `main` vor dem Fix: Leser nach 5 s nicht fertig, nach der Freigabe `SqlException` 1205. Weichen die Ausführungspläne vom vereinfachten Schema der ADR-Probe ab, Spalte und Zeilenzahl so wählen, dass der Leser eine fertige Nummernkreis-Zeile hält, bevor er auf W1 trifft (fertige Zeile von W2 in derselben Spalte wie W1).

Die Frist 5 s ist die Grenze für „wartet auf W1“, kein Leistungsziel (gemessen: 4 ms mit Fix, Blockade ohne Fix).

### Code-Extraktion für isoliertes Testing
Keine: die Prüfung der Einstellung ist eine Abfrage, kein Rechenschritt; der Haken im Repository für W1 ist der Bestand aus B0125 (Haken an Platz und Zähler).

### Regressionstests
- Läufertests (`Migrationen/`): Datenbank mit Einstellung 0 → nach `EinspielenAsync` 1; zweiter Lauf schickt kein `ALTER`; Login ohne das Recht → `StartVerweigertException` mit Code 3 und der Einstellung im Text; mit einer zweiten offenen Verbindung gelingt das Setzen.
- Bewegen neben offenem Anleger (`Boards/KarteBewegenTests`): Werte −1024 und −3072 bestätigt, −2048 vom offenen Anleger gehalten; Zug „Platz 2“ wartet auf den Anleger und endet ohne 2627. Mutationsprobe: ohne `READCOMMITTEDLOCK` endet derselbe Test mit 2627.
- Bestand unverändert grün unter der Einstellung: ADR-0022 E3 (16 Beweger, 4 Anleger, ein Leser) und ADR-0016 (20 gleichzeitige Anleger mit Leser).

## Akzeptanzkriterien

In Klammern die vorgeschlagene Testebene; die endgültige nennt der entwickler im Bericht.

- [ ] Der Reproduktionstest ist ohne Fix rot (Leser blockiert, danach 1205) und mit Fix grün (Integrationstest gegen SQL Server, Rot-Beleg auf `main`)
- [ ] Gegeben „Entwicklung“ mit `#1` in „Zu erledigen“, ein offenes Anlegen „A“ und ein danach abgeschlossenes Anlegen „B“ (`#2`) in „In Arbeit“, wenn das Board gelesen wird, dann antwortet es vor dem Abschluss von „A“ mit `#1` und `#2`, ohne „A“; nach dem Abschluss trägt „A“ `#3` (US-1; Integrationstest gegen den Interactor `BoardAnsehen` bzw. `LiesSpaltenAsync`)
- [ ] Gegeben eine Datenbank ohne die Einstellung, wenn kanbanE startet, dann ist sie danach gesetzt; ein zweiter Start ändert nichts; ein Start mit einem Login ohne das Recht endet mit Code 3 und einer Meldung, die die Einstellung nennt; eine zweite offene Verbindung hindert das Setzen nicht (Integrationstest gegen den Läufer)
- [ ] Gegeben „In Arbeit“ mit drei Karten und einem offenen Anlegen auf dem Platz zwischen der ersten und zweiten, wenn eine Karte auf Platz 2 gezogen wird, dann endet der Zug nach dem Anlegen ohne Fehler 2627, beide Karten auf verschiedenen Plätzen; ohne Sperrhinweis an den drei Platz-Lesungen ist derselbe Test rot (US-3; Integrationstest mit Mutationsprobe)
- [ ] Gegeben ein Board mit 1000 Aufgaben in „Zu erledigen“ und 28 parallele Clients; wenn 90 s lang je Sekunde 12 `POST /api/aufgaben` und 25 `GET /api/boards/<slug>` auf dasselbe Board laufen, dann gibt es 0 Antworten 500, 0 Einträge `sql_nummer=1205` im Log und `GET`-Board-p95 < 300 ms. Heute rot: 91–163 × 500, p95 876–1345 ms (`roh-m3-H1..H4.json`). (US-2; Messung mit `lg.py`/`m3.py` gegen den gebauten Stand, kein Gate — ADR-0031 „Durchsetzung“)
- [ ] Keine neuen Fehler: alle Tests aller Ebenen grün, darunter ADR-0022 E3 und ADR-0016 unverändert

## Implementierungshinweise

Nach ADR-0031, „Festlegungen für den Bau“:
1. Neue Klasse in `Source/KanbanE.BL/Migrationen/` (z. B. `Datenbankeinstellung.StelleSicherAsync`), Aufruf in `MigrationenEinspielen.EinspielenAsync` nach `OeffneZumStartAsync`, vor `LiesJournalAsync`; Prüfen mit `SELECT is_read_committed_snapshot_on FROM sys.databases WHERE database_id = DB_ID()`, bei 0 `ALTER DATABASE CURRENT SET READ_COMMITTED_SNAPSHOT ON WITH ROLLBACK IMMEDIATE`; nicht als `.sql`-Datei, nicht in einer Transaktion (Fehler 226); Fehler als `StartVerweigertException(Startcode.Migration, …)`; eine Protokollzeile, wenn geändert wird.
2. `PlatzRepository.cs`: `WITH (READCOMMITTEDLOCK)` an `dbo.Platz` in `LiesBisherigenPlatz`, `LiesNachbarn`, `LiesHoechstePosition`.
3. Doku mit dem Bau: A00018, X00007, A00028/A00032 (ADR-0031).

Testdatenbanken bekommen die Einstellung über denselben Läufer (ADR-0031 Festlegung 5); die Lastprobe muss deshalb mit dem gebauten Stand laufen.

## Offene Fragen
- Keine, die den Bau aufhält.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist die Verklemmung Leser (S auf `Nummernkreis`, wartet auf `Platz`) gegen Anleger (X auf `Platz`, wartet auf `Nummernkreis`), die als 500 bei Menschen und Agenten ankommt. Liest die Datenbank ohne Hinweis die letzte bestätigte Zeilenversion, nimmt der Leser keine Sperren mehr und wartet auf keine offene Zeile — damit fehlt beiden Kanten des Kreises eine Hälfte, die Verklemmung kann nicht entstehen, und die Wartezeit auf offene Anlegen (Ursache des p95 von 1–2,6 s) fällt mit weg (ADR-Probe: Leser p95 20 ms statt 1,15 s). Der Hebel sitzt an der Isolationsstufe statt an einer Abfrage, weil jede andere Zeile, die der Leser hält, die nächste Kante wäre (Option D). Der Sperrhinweis an den drei Platz-Lesungen verhindert, dass der Fix im Bewegen einen neuen Fehler (2627) öffnet.

## Notizen
- Priorität: Hoch (sichtbarer Fehler 500 für Menschen und Agenten; Karte Klasse `vorrang`)
- Betroffene Nutzer/Systeme: jede Board-Sicht und jeder Agent auf einem Board, auf dem gleichzeitig angelegt wird
- Workaround: keiner; Agenten wiederholen heute nach 500
- Herkunft: Befundkarte #184 aus der ADR-Lastmessung an #176 (Lauf 176-entwickler-6), auf `main` e44d815 ohne #176 reproduziert
