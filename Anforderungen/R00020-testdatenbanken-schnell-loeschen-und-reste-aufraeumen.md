---
id: R00020
status: Neu
datum: 2026-11-30
---

# R00020: Testdatenbanken schnell löschen und Reste je Lauf aufräumen

## Beschreibung

Ein Test löscht seine Datenbank in Sekundenbruchteilen statt nach rund 3 Sekunden Wartezeit, auch wenn er sie über eine gepoolte Verbindung benutzt hat. Jede Test-Datenbank trägt die Kennung ihres Laufs. Nach dem Lauf steht keine Datenbank dieses Laufs mehr, sonst ist der Lauf rot. Reste abgebrochener Läufe räumt der nächste Lauf ab, sobald sie älter als 6 Stunden sind; `kanbanE_Demo` und die Datenbanken eines gleichzeitigen Laufs bleiben unberührt. Eine Vorlagen-Datenbank entsteht nicht: Sie spart auf diesem Server nichts (ADR-0028, Entscheidung 2).

Zahlt ein auf: [Vision](R00000-vision.md) — Leitplanke 10 („jeder Test gegen das echte Programm auf einer eigenen Test-Datenbank, die er anlegt und wieder löscht“). Die Anforderung ist Entwicklungs-Infrastruktur und zahlt auf keinen Zielbild-Punkt ein; sie macht das Löschen der Leitplanke billig und verlässlich. Auftrag des Betreibers (2026-11-30) zur Frage, warum die Akzeptanztests so lange dauern: „1, 2 und 3“; nach der Messung des architekt ohne Vorlage (Director 2026-11-30).

Begriffe, die das Glossar nicht führt (es führt nur Produktbegriffe):
- **Lauf**: ein Testprozess (`dotnet test` je Testprojekt). Seine **Lauf-Kennung** sind 8 Hexzeichen, einmal je Prozess gezogen.
- **Gepoolte Verbindung**: eine geschlossene Verbindung, die SqlClient im Prozess offen hält, um sie wiederzuverwenden.
- **Rest**: eine Datenbank mit dem Präfix `kanbanE_Test_`, die nach dem Ende ihres Tests noch auf dem Server steht. **Eigener Rest** trägt die Kennung des eigenen Laufs, **alter Rest** ist nach der Serveruhr älter als 6 Stunden.

## User Stories

### US-1

**Der Director bekommt das Gate schneller, weil kein Test mehr 3 Sekunden auf das Löschen wartet**

Als Director der Software-Factory, der je Karte die Integrations- und Akzeptanztests fährt, möchte ich, dass ein Test seine Datenbank ohne Wartezeit löscht, damit die Zeit je Test um rund 2 Sekunden sinkt und das Gate früher grün meldet.

**Szenario: Löschen nach benutzter Verbindung**
- **Gegeben** der Stand der Karte und eine Test-Datenbank, auf der ein Test eine Verbindung geöffnet und wieder geschlossen hat
- **Wenn** der Test seine Datenbank löscht
- **Dann** ist sie nach höchstens 1,0 s nicht mehr in der Datenbankliste des Servers (heute nach 3,1 s)

**Szenario: der Schutz fällt weg**
- **Gegeben** eine Kopie des Standes, in der das Leeren des Pools in einer der beiden `Testdatenbank`-Dateien fehlt
- **Wenn** der entwickler `dotnet test Source/KanbanE.BL.Tests` fährt
- **Dann** ist der Architekturtest R8a rot und nennt Datei und Regel

### US-2

**Der Director sieht an jedem Datenbanknamen, zu welchem Lauf er gehört**

Als Director, dessen Gates mehrerer Karten sich einen SQL Server teilen, möchte ich, dass jede Test-Datenbank die Kennung ihres Laufs im Namen trägt, damit ein Lauf seine Reste von denen eines gleichzeitigen Gates trennt.

**Szenario: zwei Tests eines Laufs**
- **Gegeben** ein Lauf des Integrationsprojekts
- **Wenn** zwei Tests je eine Datenbank anlegen
- **Dann** heißen beide `kanbanE_Test_<lauf>_<guid>` mit derselben `<lauf>` und verschiedener `<guid>`

### US-3

**Der Director findet nach einem Abbruch keine verwaisten Test-Datenbanken mehr**

Als Director, dessen Lauf abbricht (Strg-C, abgestürzter Testhost), möchte ich, dass ein späterer Lauf die Reste räumt und ein Lauf mit vergessenem Löschen rot wird, damit der Server nicht vollläuft und kein Test still eine Datenbank liegen lässt.

**Szenario: alter Rest wird geräumt**
- **Gegeben** auf dem Server eine Datenbank `kanbanE_Test_1a2b3c4d_<guid>` eines abgebrochenen Laufs, nach der Serveruhr 7 Stunden alt, und `kanbanE_Demo`
- **Wenn** der Director einen Lauf des Integrationsprojekts startet
- **Dann** ist die 7 Stunden alte Datenbank weg, und `kanbanE_Demo` steht unverändert

**Szenario: ein Test löscht nicht**
- **Gegeben** eine Kopie des Standes mit einem Test, der eine Datenbank anlegt und nicht löscht
- **Wenn** der Director diesen Lauf fährt
- **Dann** endet `dotnet test` rot mit dem Namen der Datenbank in der Meldung
- **Und** nach dem Lauf steht keine Datenbank dieses Laufs mehr auf dem Server

## Funktionale Anforderungen

- `Testdatenbank.LoeschenAsync()` (beide Kopien) leert den Verbindungspool der eigenen Datenbank (`SqlConnection.ClearPool` mit ihrer Verbindungszeichenfolge) vor `ALTER DATABASE … SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE` (ADR-0028, Entscheidung 1 A).
- Architekturtest R8a hält diese Reihenfolge in jeder Datei beider Testprojekte, die `SET SINGLE_USER` enthält.
- Test-Datenbanken heißen `kanbanE_Test_<lauf>_<guid>`: `<lauf>` 8 Hexzeichen je Testprozess, `<guid>` 32 Hexzeichen.
- Ein `[SetUpFixture]` je parallelem Testprojekt (Datenbankaufräumer, A00076):
  - vor dem ersten Test: alte Reste löschen — Präfix `kanbanE_Test_` als Zeichenvergleich, Alter = `GETDATE()` des Servers − `create_date` größer als 6 Stunden;
  - nach dem letzten Test: eigene Reste löschen und den Lauf rot machen, wenn es welche gab.
- Der Aufräumer fasst nie `kanbanE_Demo` und nie einen Namen ohne das Präfix an.
- Ein `[Explicit]`-Messtest (Kategorie `Messung`) im Integrationsprojekt gibt Median von Anlegen, Migrationen und Löschen als eine Zeile aus (ADR-0028, Entscheidung 2: Schwelle der Vorlage).

## Nicht-funktionale Anforderungen

- Performance:
  - Löschen einer Datenbank mit gepoolter Verbindung im Median ≤ 1,0 s (gemessen 171 ms, heute 3 075 ms; Grenze mit mehr als 30 % Abstand zu beiden).
  - Zeit je Test sinkt gepaart: Integration um ≥ 2,0 s, Akzeptanz-API um ≥ 1,3 s (gemessen −2,6 s bzw. −1,9 s, ADR-0028 „Erprobt“). Die Summe über die volle Suite bleibt Hochrechnung (Integration ≈ 530–600 s, Akzeptanz ≈ 840–1 330 s von 792 bzw. 5 142 s, ungemessen).
- Parallel sicher: Pool-Leeren und Namensschema haben keinen gemeinsamen Zustand außer der Lauf-Kennung, die je Prozess einmal gezogen und nur gelesen wird.
- Sicherheit: keine neue Abhängigkeit; der Aufräumer löscht nur Namen mit Präfix; `kanbanE_Demo`, Board (46767) und Demo (46780) bleiben unberührt (`AI-Team/factory.md`, „Umgebung“).

## Akzeptanzkriterien

In Klammern die vorgeschlagene Testebene; die endgültige nennt der entwickler im Bericht. Einen Interactor in `KanbanE.BL` gibt es nicht (Test-Infrastruktur ohne Fachlogik). E2E entfällt.

### Löschen

- [ ] **K1 Löschen mit gepoolter Verbindung** (Integration gegen `mssql-lokal`, je Testprojekt)
  - Gegeben 10 Test-Datenbanken, auf denen der Test je eine Verbindung geöffnet und geschlossen hat, wenn er sie nacheinander löscht, dann ist der Median ≤ 1,0 s, und keine steht mehr in `sys.databases`.
  - Gegeben 3 solche Datenbanken, wenn sie gleichzeitig gelöscht werden, dann braucht jede ≤ 1,0 s.
  - Heute rot: Median ≈ 3,1 s.
- [ ] **K2 Wächter R8a** (Einheit, Architekturtest im Kern)
  - Gegeben der echte Baum, wenn `KanbanE.BL.Tests` läuft, dann ist R8a grün; geprüft wird jede Datei beider Testprojekte mit `SET SINGLE_USER`, nicht ein Beispiel.
  - Mutanten, je rot mit Datei und Regel: `ClearPool` aus einer der beiden Dateien entfernt; `ClearPool` nach `SINGLE_USER` verschoben.
  - Heute rot: Es gibt weder den Aufruf noch den Test.

### Namen und Aufräumen

- [ ] **K3 Namensschema mit Lauf-Kennung** (Integration)
  - Gegeben ein Testprozess, wenn zwei Tests je eine Datenbank anlegen, dann passen beide Namen auf `kanbanE_Test_[0-9a-f]{8}_[0-9a-f]{32}` (54 Zeichen) mit gleicher Lauf-Kennung und verschiedener GUID.
- [ ] **K4 Reste auswählen an den Grenzen** (Einheit, Uhr als Eingabe)
  - Gegeben die Serverzeit 2026-11-30 14:00:00 und die eigene Kennung `aaaaaaaa`, wenn der Aufräumer auswählt, dann:
    - `kanbanE_Test_1a2b3c4d_…` von 07:00:00 (7 h) → alter Rest;
    - dieselbe von 07:59:59 (6 h 0 min 1 s) → alter Rest; von 08:00:00 (genau 6 h) → bleibt; von 13:00:00 (1 h) → bleibt;
    - `kanbanE_Test_aaaaaaaa_…` von 13:59:00 → eigener Rest;
    - `kanbanE_Demo`, `kanbanE_Testlauf`, `kanbanEXTest_alt` und `master`, je von 2025 → bleiben.
  - Mutante „Präfix als `LIKE 'kanbanE_Test_%'`“ → rot (`_` passt auf jedes Zeichen, `kanbanE_Testlauf` und `kanbanEXTest_alt` würden gelöscht).
  - Mutante „Uhr des Testrechners statt Serverzeit“ → rot (Serverzeit im Test um 7 h gegen die Rechneruhr versetzt).
- [ ] **K5 Alter Rest am echten Server** (Integration gegen `mssql-lokal`)
  - Gegeben eine frisch angelegte `kanbanE_Test_1a2b3c4d_<guid>` und eine frisch angelegte Datenbank des eigenen Laufs, wenn der Aufräumer mit einer Serverzeit 7 h nach `GETDATE()` läuft, dann ist die fremde weg.
  - Mit der echten Serverzeit bleibt eine frisch angelegte fremde Datenbank stehen (gleichzeitiger Lauf).
  - `kanbanE_Demo` wird in keinem Test angelegt, gelöscht oder verändert.
- [ ] **K6 Kein Rest nach dem Lauf** (Probe des entwicklers in einer Kopie des Standes, je Testprojekt)
  - Gegeben der Stand der Karte, wenn das Projekt läuft, dann ist es grün, und danach steht keine Datenbank dieses Laufs auf dem Server.
  - Positivkontrolle: Gegeben eine Kopie mit einem Test, der seine Datenbank anlegt und nicht löscht, wenn das Projekt läuft, dann endet `dotnet test` mit Ausgang ≠ 0 und dem Namen der Datenbank in der Meldung, und danach steht trotzdem keine Datenbank dieses Laufs mehr.

### Wirkung

- [ ] **K7 Zeit je Test vorher und nachher** (Probe des entwicklers, kein Dauertest)
  - Gegeben dieselben Klassen wie in ADR-0028 „Erprobt“ (42 Integrationstests, 32 API-Akzeptanztests), der Stand vor dem Pool-Leeren und der Stand der Karte, wenn beide abwechselnd mit gleichem Grad laufen und die Last je Lauf genannt ist, dann sinkt der Median je Test gepaart um ≥ 2,0 s (Integration) bzw. ≥ 1,3 s (Akzeptanz-API).
  - Rechenbeispiel: Ein Integrationstest dauert vorher 4,10 s und nachher 1,50 s im selben Paar; über alle Paare ist der Median der Senkungen 2,6 s (ADR-0028) ≥ 2,0 s → grün. Ein Median von 1,9 s wäre rot.
  - Der Bericht nennt Median und Summe je Projekt gemessen; die Summe über die volle Suite steht dort als Hochrechnung, nicht als Messung.
- [ ] **K8 Messtest der Schwelle** (Sollte; Integration, `[Explicit]`)
  - Gegeben der Server, wenn der entwickler den Messtest ausdrücklich startet, dann steht eine Zeile mit Median Anlegen, Migrationen und Löschen in ms im Testlog (10 Durchgänge).
  - Ein Gate-Lauf ohne ausdrückliche Auswahl führt ihn nicht aus.

## Betroffene Verzeichnisstruktur

- `Source/KanbanE.AcceptanceTests/Testumgebung/` und `Source/KanbanE.BL.IntegrationTests/Testhilfen/`: `Testdatenbank` (Pool, Name), Lauf-Kennung, Auswahl der Reste, Serverzugriff des Aufräumers, `[SetUpFixture]` im Wurzel-Namensraum des Projekts; je eine Kopie (kein Projektverweis zwischen Testprojekten, ADR-0009).
- Tests der Testumgebung im selben Themenordner des jeweiligen Projekts.
- `Source/KanbanE.BL.Tests/Architektur/`: Wächter R8a neben R1–R7.
- Messtest in `Source/KanbanE.BL.IntegrationTests/Testhilfen/` (Kategorie `Messung`).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0267–B0275). Welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Löschen**
   - 1.1 Zeitprobe zuerst, rot am heutigen Stand (B0267)
   - 1.2 Pool leeren in beiden `Testdatenbank` (B0268)
   - 1.3 Wächter R8a (B0269)
2. **Namen**: Lauf-Kennung je Prozess, `kanbanE_Test_<lauf>_<guid>` (B0270)
3. **Aufräumen**
   - 3.1 Reste auswählen, pur, Uhr als Eingabe (B0271)
   - 3.2 Datenbanken des Servers lesen und löschen (B0272)
   - 3.3 `[SetUpFixture]` je Testprojekt: alte Reste vorher, eigene Reste nachher mit Rot (B0273)
4. **Messen**
   - 4.1 `[Explicit]`-Messtest (B0274, Sollte)
   - 4.2 Vorher/Nachher-Probe der Zeit je Test (B0275)

Kein Artboard: D0019 hat keinen Bildschirm.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

Entscheidungen und Varianten: [ADR-0028](../Dokumentation/ADRs/0028-testdatenbank-pool-vor-dem-loeschen-leeren-vorlage-per-restore-erst-ab-schwelle-echter-weg-fuer-migrationen-und-start-aufraeumen-je-lauf.md), Entscheidungen 1 A, 5 B, 6 A. Bausteine: [A00074 Testdatenbank](../Dokumentation/Architektur/A00074-testdatenbank.md), [A00076 Datenbankaufräumer](../Dokumentation/Architektur/A00076-datenbankaufraeumer.md); Aspekt [X00010 Testdatenbank-Lebenszyklus](../Dokumentation/Architektur/Aspekte/X00010-testdatenbank-lebenszyklus.md). [A00075 Datenbankvorlage](../Dokumentation/Architektur/A00075-datenbankvorlage.md) bleibt Entwurf.

**Wichtige Einstiegsstellen:** `Testdatenbank.AnlegenAsync()`/`LoeschenAsync()` in beiden Testprojekten; das neue `[SetUpFixture]` im Wurzel-Namensraum jedes Testprojekts (Reihenfolge mit dem aus ADR-0027, Entscheidung 8); `ArchitekturTests` im Kern.

Bausteine nach Art (Namen entscheidet der entwickler):
- Lauf-Kennung (Operation, pur nach dem Ziehen): einmal je Prozess, nur gelesen.
- Auswahl der Reste (Operation, pur): Datenbankliste (Name, `create_date`) + Serverzeit + eigene Kennung → alte Reste, eigene Reste.
- Serverzugriff des Aufräumers (Operation, Ressource SQL Server): Datenbanken mit Präfix samt `GETDATE()` lesen; Namen löschen über denselben Weg wie `LoeschenAsync()`.
- Aufräumer (`[SetUpFixture]`, Integration, dünn): ruft Lesen, Auswahl, Löschen; meldet eigene Reste als Fehler.
- Wächter R8a (Operation über die `Quelltext`-Hilfe): Dateien → Verstöße mit Datei und Regel.

### Änderungen an bestehenden Klassen

- `Testdatenbank` (beide): `LoeschenAsync()` leert den Pool vorher; `AnlegenAsync()` bildet den Namen mit Lauf-Kennung; `Praefix` bleibt `kanbanE_Test_`.
- `ArchitekturTests` bzw. eine neue Datei daneben: R8a.

## Tests

Nach dem Skill `test-pyramide`, mit der Ausnahme aus ADR-0026/0027: „Interactor je Interaction“ greift nicht, weil es keine Fachlogik gibt.

**Kandidaten für Unit Tests (pure Logik nach IOSP):** Auswahl der Reste (K4), Namensbildung (Teil von K3), Wächter R8a (K2).
**Integration:** Löschen mit gepoolter Verbindung (K1), Namensschema (K3), Aufräumer am echten Server (K5), Messtest (K8) — gegen `mssql-lokal`, nie gegen `kanbanE_Demo`.
**E2E:** keine. K6 und K7 sind Proben des entwicklers, kein Dauertest.

## Abhängigkeiten

- Abhängig von: I0170 Akzeptanztests parallel ausführen (R00019, Status `rot`, liegt auf `karte/170`): Der Bau kommt nach dessen Merge, das `[SetUpFixture]` reiht sich nach ADR-0027 Entscheidung 8 ein, und K1 prüft das gleichzeitige Löschen unter Parallelität. ADR-0028 und die Bausteine liegen auf `karte/171`.
- Blockiert: keine Interaction über `Braucht`. Nach dieser Karte misst der Director `kontention` (ADR-0027) neu, und `lernen` (ADR-0026) schreibt die Klassendauern, sonst meldet `abgleichen` „veraltet“.

## Offene Fragen

- **Zeit je Test als gepaarte Senkung** (architekt): Vorschlag K3 des architekt war „Integration ≤ 1,5 s“; bei Last 6–9 sind 1,77 s gemessen. Empfehlung: gepaarte Senkung (K7), 1,5 s nur als Beobachtung. Vorläufig gilt die Empfehlung.
- **Uhr des Altersvergleichs** (architekt): Empfehlung `GETDATE()` des Servers statt „UTC“, weil `create_date` dieselbe Uhr nutzt. Vorläufig gilt die Empfehlung.
- **„`Startverweigerung` zieht mit“** (architekt): Im Quelltext legt `Startverweigerung` keine Datenbank an; nur `NurHttps` nennt einen nie angelegten Namen mit Präfix. Empfehlung: kein Kriterium; der entwickler nennt jede Stelle, die am neuen Schema vorbei anlegt. Vorläufig gilt die Empfehlung.
- **Rot im `OneTimeTearDown`** (entwickler): Wie der VSTest-Adapter einen Fehler im `OneTimeTearDown` einer SetUpFixture meldet (Ausgang, TRX), ist nicht belegt. Empfehlung: in B0273 zuerst proben; reicht es nicht, meldet der Aufräumer über einen letzten Test der Kategorie des Kerns. Entscheidet der entwickler, Nennung im Bericht.
- **Begriffe Lauf, Lauf-Kennung, Rest** (fachspezialist): fehlen im Glossar. Empfehlung: Erklärung bleibt in dieser Anforderung wie bei R00018/R00019.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Director, `AI-Team/factory.md` „Umgebung“, Zeile „Test-Datenbanken“: Namensschema `kanbanE_Test_<lauf>_<guid>`; Aufräumen nur mit dem Präfix, älter als 6 Stunden oder mit der eigenen Lauf-Kennung; `kanbanE_Demo` bleibt (ADR-0028, Konsequenzen).
- Director, nach dem Merge: `kontention` mit `messen.py` neu messen und `lernen` die Klassendauern schreiben lassen (ADR-0028, Konsequenzen; ADR-0027).

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser war die Frage des Betreibers, warum die Akzeptanztests so lange dauern; die Karte vermutete 1–2 s je Test für die Migrationen. Gemessen sind 0,63 s für Anlegen und Migrationen, aber 3,1 s für das Löschen, sobald der Test eine Verbindung auf seine Datenbank benutzt hat: SqlClient hält sie im Pool, und `SINGLE_USER … ROLLBACK IMMEDIATE` wartet darauf. Leert der Test den Pool seiner Datenbank vorher, dauert das Löschen 0,17 s (Pool leeren → kein Warten → rund 2 s weniger je Test → bei 930 Tests ein großer Teil der Gate-Zeit). Eine Vorlage setzte am kleineren Posten an und spart dort nichts (Restore 652 ms gegen 628 ms). Weil jede Karte ein Gate auf demselben Server fährt und abgebrochene Läufe heute Datenbanken liegen lassen, gehören Lauf-Kennung und Aufräumer dazu: Ohne sie wächst der Server voll, und ein Test, der nicht löscht, bleibt unsichtbar. R8a hält den Pool-Fix gegen spätere Änderungen, deren Ursache niemand mehr kennt.

## Missing-Docs

- Warum `SINGLE_USER WITH ROLLBACK IMMEDIATE` mit einer gepoolten Verbindung konstant rund 3 s wartet, ist weder in der SqlClient- noch in der SQL-Server-Dokumentation belegt (ADR-0028, Frage 3: nicht weiter klären, Director 2026-11-30). Belegt ist nur die Probe an SQL Server 2025 RTM-CU11 mit `Microsoft.Data.SqlClient` des Standes.
- Verhalten des VSTest-Adapters bei Fehlern im `OneTimeTearDown` einer SetUpFixture (Offene Fragen).

## Notizen

**Verworfene Alternativen** (Umfang; die technischen Varianten stehen in ADR-0028):
- **Vorlagen-Datenbank per Backup/Restore** (Kartentitel): verworfen bis zur Schwelle `anlegen + Migrationen` ≥ 1,2 s; Restore 652 ms gegen 628 ms heute, in echten Tests keine Besserung. K8 hält die Schwelle messbar.
- **Zwei Slices „Pool leeren“ und „Reste aufräumen“**: nicht geschnitten. Beide ändern dieselben zwei Klassen, und das Rot bei eigenen Resten trägt erst, wenn das Löschen selbst verlässlich ist; der Director gab eine Interaction vor.
- **Feste Grenze „Integration ≤ 1,5 s je Test“**: verworfen zugunsten der gepaarten Senkung (K7), weil sie an der Rechnerlast hinge (1,77 s bei Last 6–9).

**Außerhalb dieser Anforderung:** Vorlage, Hash der Migrationen, `AnlegenLeerAsync`/`AnlegenMigriertAsync`, R8b und der Ehrlichkeitstest (erst bei Bau der Vorlage); tmpfs und `DELAYED_DURABILITY` (eigene Karte bei Bedarf, nach dem Pool-Fix); Ursache der 3 s; CI bleibt unverändert (ADR-0028, Entscheidung 6).

**Umfang:** Testdatenbanken schnell löschen und Reste je Lauf aufräumen (I0171) = 9 Bubbles: 6 Standard (~2h), 3 unklar (2–4h). Rest: 12h klar + 6–12h unklar · Richtwerte (ungemessen).
