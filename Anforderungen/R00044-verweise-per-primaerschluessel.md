---
id: R00044
status: Erledigt
datum: 2026-12-02
---

# R00044: Verweise per Primärschlüssel

## Beschreibung

In der Datenbank verweist nichts mehr über ein Kürzel auf eine Person oder eine Anwendung. Zuständigkeiten einer Aufgabe zeigen auf die Person, die Anwendung bekommt eine eigene Identität, neu geschriebene Ereignisse nennen Ids statt Kürzel oder Slug. Der Bestand einer laufenden Instanz wird beim Update ohne Verlust übernommen. Alte Ereignisse bleiben unverändert und lesbar. An der API ändert sich nichts: Zuständige werden weiter per Kürzel genannt und angezeigt.

Auslöser ist die Vorgabe des Betreibers vom 2026-12-02: „Innerhalb der Datenbank sollte niemals per Kürzel verwiesen werden. Für sowas gibt es Primärschlüssel. Also bitte umstellen.“ Erst danach kann ein Kürzel geändert werden, ohne dass Zuständigkeiten, Bindungen oder der Verlauf brechen. Das Ändern selbst samt Folgenwarnung kommt mit Karte #202.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 4 (ein vollständiges Archiv in der Datenbank) und Leitplanke 7 (Integrität: die Historie wird nie geändert).

Die Anforderung klammert die Interaction **I0196** „Verweise per Primärschlüssel“ der WBS (Dialog D0001 Betrieb und Start, Karte #201). Die Entscheidung dazu steht in [ADR-0049](../Dokumentation/ADRs/0049-verweise-per-primaerschluessel-zustaendige-per-person-id-anwendung-mit-surrogat-id-ereignisse-neu-per-id-altform-bleibt-schemaregel-als-architekturtest.md). Eine Oberfläche gibt es nicht.

### Domänenbezug
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md), [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md), [Aufgabe](../Dokumentation/Domaenenwissen/D00006-aufgabe.md), [Board](../Dokumentation/Domaenenwissen/D00001-board.md), [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md), [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md), [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md), [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)

## User Stories

### US-1
**Zuständige hängen an der Person**

Als `mi`, die Aufgaben per Kürzel zuweist, möchte ich, dass eine Zuständigkeit an der Person hängt und nicht an ihrem Kürzel, damit eine spätere Änderung des Kürzels keiner Aufgabe ihre Zuständigen nimmt.

**Szenario: Anlegen mit zwei Zuständigen**
- **Gegeben** die Personen `mi` und Agent `kd` und das Board „Entwicklung“
- **Wenn** `mi` die Aufgabe „Login reparieren“ mit den Zuständigen `mi` und `kd` anlegt
- **Dann** zeigt die Karte die Zuständigen `kd,mi`
- **Und** jede der zwei Zuständigkeiten verweist auf die Person, nicht auf ein Kürzel

**Szenario: Unbekanntes Kürzel**
- **Gegeben** dieselben Personen
- **Wenn** `mi` eine Aufgabe mit dem Zuständigen `MI` anlegt
- **Dann** wird sie mit 400 `zustaendige.unbekannt` abgewiesen wie vor dem Update, und es entsteht keine Aufgabe

### US-2
**Update übernimmt die Zuständigen**

Als Superadmin, der die Instanz auf die neue Version hebt, möchte ich, dass jede vorhandene Zuständigkeit erhalten bleibt, damit nach dem Update niemand eine Aufgabe ohne ihre Zuständigen sieht.

**Szenario: Bestand mit drei Zuständigkeiten**
- **Gegeben** eine Instanz von vor dem Update mit `sa`, `mi` und Agent `kd`, Aufgabe 1 mit den Zuständigen `kd`, `mi` und Aufgabe 2 mit `mi`
- **Wenn** kanbanE in der neuen Version startet
- **Dann** zeigt das Board Aufgabe 1 mit `kd,mi` und Aufgabe 2 mit `mi`
- **Und** ein zweiter Start ändert nichts mehr

**Szenario: Update bricht ab**
- **Gegeben** derselbe Bestand und ein Fehler im Update
- **Wenn** kanbanE startet
- **Dann** verweigert es den Start mit Code 3, und die Datenbank steht wie vor dem Update

### US-3
**Anwendung mit eigener Identität**

Als Superadmin, der das Register der Anwendungen pflegt, möchte ich, dass eine Anwendung eine eigene Identität hat, damit spätere Bindungen von Boards und Herkünfte von Aufgaben eine Änderung ihres Kürzels überstehen.

**Szenario: Register nach dem Update**
- **Gegeben** das Register mit `kd` „kanbanD“ und `gw` „gitreviewA“ von vor dem Update
- **Wenn** kanbanE in der neuen Version startet
- **Dann** nennt das Register `gw` und `kd` mit unverändertem Namen und Repository-Text
- **Und** `kd` ein zweites Mal anzulegen wird weiter mit 409 abgewiesen

### US-4
**Neue Ereignisse verweisen per Id**

Als `mi`, die später im Verlauf nachsieht, wer was getan hat, möchte ich, dass ein Ereignis Personen und Boards über ihre Identität nennt, damit der Verlauf auch nach einer Änderung eines Kürzels oder Slugs stimmt.

**Szenario: Aufgabe angelegt**
- **Gegeben** die Personen `mi` und `kd`
- **Wenn** `mi` „Login reparieren“ mit den Zuständigen `mi` und `kd` anlegt
- **Dann** nennt das Ereignis `aufgabe.angelegt` die Zuständigen über die Ids von `kd` und `mi`, ohne Kürzel

### US-5
**Alte Ereignisse bleiben, wie sie sind**

Als Superadmin, der den Verlauf eines Benutzers liest, möchte ich alte Einträge nach dem Update unverändert sehen, damit die Historie nie umgeschrieben wird.

**Szenario: Verlauf mit alter und neuer Form**
- **Gegeben** `jb` wurde vor dem Update angelegt (Ereignis in der Kürzel-Form), `ab` danach
- **Wenn** der Superadmin die Verläufe von `jb` und `ab` liest
- **Dann** steht bei beiden „benutzer.angelegt“ mit Zeit und „Durch `sa`“
- **Und** die Ereigniszeile von `jb` ist dieselbe wie vor dem Update

## Funktionale Anforderungen
- Kein Fremdschlüssel zeigt auf etwas anderes als den Primärschlüssel seiner Zieltabelle.
- Keine Fremdschlüsselspalte und kein Primärschlüssel trägt ein Kürzel, einen Slug oder einen fachlichen Schlüssel; befristet ausgenommen sind `Signal` (bis I0110) und `Klassenvorgabe` (bis I0101).
- Zuständigkeiten verweisen auf die Person, die Anwendung hat eine eigene Id, das Kürzel der Anwendung bleibt eindeutig.
- Neu geschriebene Ereigniswerte enthalten keinen Schlüssel `kuerzel`, `slug` oder `zustaendige`.
- Alte Ereigniszeilen werden nicht verändert; wer sie liest, kennt Alt- und Neuform.
- Die API bleibt unverändert: Zuständige werden per Kürzel genannt, angezeigt und mit Binärvergleich aufgelöst.

## Nicht-funktionale Anforderungen
- Sicherheit: kein Datenverlust beim Update, Abbruch ohne Teilstand, Historie bleibt unveränderlich; die Auflösung Kürzel → Person liefert nie eine fremde Person (Angriffsmatrix durch den security-reviewer vor dem Bau).
- Performance: kein eigenes Leistungsziel. Die Board-Sicht liest die Zuständigen mit einem Nachschlag mehr über Index und Primärschlüssel; die bestehenden Grenzen (Leitplanke 12) gelten weiter.

## Akzeptanzkriterien

In Klammern die vorgeschlagene Testebene; die endgültige nennt der entwickler im Bericht. Kein Kriterium braucht einen Browser-Test (keine Oberfläche, kein Hot Path).

### Schema
- [x] Gegeben eine Datenbank nach allen Migrationen, wenn die Schemaregel läuft, dann meldet sie nichts außer den zwei befristeten Ausnahmen `Signal.Schluessel` (I0110) und `Klassenvorgabe.Schluessel` (I0101); ein zusätzlicher Fremdschlüssel auf `Person(Kuerzel)` macht sie rot, ebenso eine Ausnahme ohne Befund. Heute rot mit 4 Befunden außerhalb der Ausnahmen: `FK_AufgabeZustaendige_Person` zeigt nicht auf den Primärschlüssel, Fremdschlüsselspalte `AufgabeZustaendige.Kuerzel`, Primärschlüssel auf `AufgabeZustaendige.Kuerzel` und auf `Anwendung.Kuerzel`. (US-1, US-3; Integrationstest gegen eine echte Datenbank, Positivkontrolle in einer Wegwerf-Datenbank)

### Update auf dem Bestand
- [x] Gegeben ein Bestand von vor dem Update mit `sa`, `mi`, Agent `kd`, Aufgabe 1 mit `kd`, `mi`, Aufgabe 2 mit `mi` und den Anwendungen `kd`, `gw`, wenn kanbanE in der neuen Version startet, dann zeigt das Board Aufgabe 1 mit `kd,mi` und Aufgabe 2 mit `mi`, das Register `gw` und `kd` mit unverändertem Namen und Repository-Text. Gezählt: 3 Zuständigkeiten und 2 Anwendungen vorher, 3 und 2 nachher. (US-2, US-3; Integrationstest der Migration gegen eine echte Datenbank)
- [x] Gegeben derselbe Bestand, wenn kanbanE nach dem Update ein zweites Mal startet, dann spielt es nichts mehr ein und die Zählungen bleiben 3 und 2; bricht das Update mit einem Fehler ab, verweigert kanbanE den Start mit Code 3, und die Datenbank steht wie vorher (Zuständigkeiten über das Kürzel, Anwendung ohne eigene Id). (US-2; Integrationstest gegen den Läufer, Abbruch über einen erzwungenen Fehler am Ende der Migration)

### Ereignisse
- [x] Gegeben `mi` und Agent `kd`, wenn `mi` „Login reparieren“ mit `mi` und `kd` anlegt, `sa` das Board „Planung“ anlegt, `sa` den Benutzer `ab` anlegt und `sa` ihm ein Recht auf „Planung“ gewährt, ändert und entzieht, dann enthält keiner der neuen Ereigniswerte einen Schlüssel `kuerzel`, `slug` oder `zustaendige`, und `aufgabe.angelegt` nennt die Zuständigen als die zwei Ids von `kd` und `mi`. Abgenommen über alle Ereignisarten der Schreibstellen, nicht nur über diese Beispiele. (US-4; Integrationstest über die Interactors, Abtastung der Arten)
- [x] Gegeben Ereignisse von vor dem Update in der alten Form (`aufgabe.angelegt` mit dem Kürzel `mi`, `board.angelegt` mit dem Slug `entwicklung`, `benutzer.angelegt` von `jb` mit dem Kürzel `jb`), wenn kanbanE in der neuen Version startet und der Superadmin die Verläufe von `jb` und des danach angelegten `ab` liest, dann sind die alten Ereigniszeilen Zeichen für Zeichen gleich, Ändern und Löschen einer Ereigniszeile scheitern weiter, und beide Verläufe zeigen „benutzer.angelegt“ mit Zeit und „Durch `sa`“ ohne Zahl. (US-5; Integrationstest gegen die Datenbank und den Interactor des Benutzerverlaufs)

### Anwendungskürzel
- [x] Gegeben das Register mit `kd` und `gw` nach dem Update, wenn das Kürzel `kd` in `kx` geändert wird, dann ändert sich genau eine Zeile: das Register nennt `gw` und `kx` mit unverändertem Namen, Repository-Text und unveränderter Id, und kein Fremdschlüssel und kein Auslöser verhindert die Änderung. Einen Weg zum Ändern gibt es erst mit #202; hier wird das Kürzel in der Test-Datenbank geändert. (US-3; Integrationstest gegen eine echte Datenbank)

## Abschlussnachweis #225

Testquellen auf `main` geprüft (`be40b967`), nicht ausgeführt. **6 von 6 Kriterien belegt.** Ohne vollständigen Beleg bleibt das Kriterium offen. Die ursprünglichen Kriterien bleiben unverändert formuliert.

Die Nummern ohne `K` zählen die Kriterien der jeweiligen Gruppe von oben nach unten.

**Schema.1 — Belegt: beide befristeten Ausnahmen einschließlich Ausnahme ohne Befund ursprünglich geprüft (auf der Historie von `main`); auf dem Prüfstand sind beide entfallen, und die Schemaregel verlangt null Befunde.**

- [`Source/KanbanE.BL.IntegrationTests/Migrationen/SchemaregelTests.cs:11`](../Source/KanbanE.BL.IntegrationTests/Migrationen/SchemaregelTests.cs#L11) — `Wenn_alle_Migrationen_eingespielt_sind_dann_meldet_die_Schemaregel_keinen_Befund`
- [`Source/KanbanE.BL.IntegrationTests/Migrationen/SchemaregelTests.cs:23`](../Source/KanbanE.BL.IntegrationTests/Migrationen/SchemaregelTests.cs#L23) — `Wenn_die_Datenbank_vor_der_Verweismigration_steht_dann_meldet_die_Regel_genau_sechs_Befunde`
- [`Source/KanbanE.BL.IntegrationTests/Migrationen/SchemaregelTests.cs:82`](../Source/KanbanE.BL.IntegrationTests/Migrationen/SchemaregelTests.cs#L82) — `Wenn_ein_Verweis_auf_einen_fachlichen_Schluessel_entsteht_oder_eine_Ausnahme_wegfaellt_dann_wird_die_Regel_rot`
- `1fb4c452:Source/KanbanE.BL.IntegrationTests/Migrationen/SchemaregelTests.cs:11` — `Wenn_alle_Migrationen_eingespielt_sind_dann_meldet_die_Schemaregel_nur_die_befristeten_Ausnahmen`
- `1fb4c452:Source/KanbanE.BL.IntegrationTests/Migrationen/SchemaregelTests.cs:82` — `Wenn_ein_Verweis_auf_einen_fachlichen_Schluessel_entsteht_oder_eine_Ausnahme_wegfaellt_dann_wird_die_Regel_rot`

**Update.1 — Belegt: die drei geforderten Zuordnungen sind Teil von sechs unverändert gebliebenen Zuständigkeiten; zwei Anwendungen mit unverändertem Namen und Repository.**

- [`Source/KanbanE.BL.IntegrationTests/Migrationen/VerweismigrationTests.cs:87`](../Source/KanbanE.BL.IntegrationTests/Migrationen/VerweismigrationTests.cs#L87) — `Wenn_kanbanE_auf_dem_Bestand_startet_dann_bleiben_alle_Paare_Anwendungen_und_Ereigniszeilen_und_ein_zweiter_Start_spielt_nichts_ein`

**Update.2 — Belegt: zweites Einspielen ohne Änderung; erzwungener Abbruch mit Code 3 und unverändertem Bestand samt Schema.**

- [`Source/KanbanE.BL.IntegrationTests/Migrationen/VerweismigrationTests.cs:87`](../Source/KanbanE.BL.IntegrationTests/Migrationen/VerweismigrationTests.cs#L87) — `Wenn_kanbanE_auf_dem_Bestand_startet_dann_bleiben_alle_Paare_Anwendungen_und_Ereigniszeilen_und_ein_zweiter_Start_spielt_nichts_ein`
- [`Source/KanbanE.BL.IntegrationTests/Migrationen/VerweismigrationTests.cs:119`](../Source/KanbanE.BL.IntegrationTests/Migrationen/VerweismigrationTests.cs#L119) — `Wenn_die_Migration_nach_dem_letzten_Schritt_scheitert_dann_verweigert_kanbanE_den_Start_mit_Code_3_und_die_Datenbank_steht_wie_vorher`

**Ereignisse.1 — Belegt: Abtastung der Schreibstellen gegen die fachlichen Schlüssel, Aufgabenereignis mit den beiden Person-Ids.**

- [`Source/KanbanE.BL.IntegrationTests/Ereignisse/EreignisinhalteTests.cs:39`](../Source/KanbanE.BL.IntegrationTests/Ereignisse/EreignisinhalteTests.cs#L39) — `Wenn_jede_Schreibstelle_ein_Ereignis_schreibt_dann_enthaelt_kein_Wert_einen_Kuerzel_Slug_oder_Zustaendige_Schluessel`

**Ereignisse.2 — Belegt: bytegetreue Bestandsdaten, Trigger gegen Änderung/Löschen und gleicher lesbarer Benutzerverlauf für Alt- und Neuform.**

- [`Source/KanbanE.BL.IntegrationTests/Migrationen/VerweismigrationTests.cs:87`](../Source/KanbanE.BL.IntegrationTests/Migrationen/VerweismigrationTests.cs#L87) — `Wenn_kanbanE_auf_dem_Bestand_startet_dann_bleiben_alle_Paare_Anwendungen_und_Ereigniszeilen_und_ein_zweiter_Start_spielt_nichts_ein`
- [`Source/KanbanE.BL.IntegrationTests/Migrationen/VerweismigrationTests.cs:233`](../Source/KanbanE.BL.IntegrationTests/Migrationen/VerweismigrationTests.cs#L233) — `Wenn_nach_dem_Update_eine_alte_Ereigniszeile_geaendert_oder_geloescht_werden_soll_dann_endet_es_mit_50001`
- [`Source/KanbanE.BL.IntegrationTests/Benutzerverwaltung/BenutzerverlaufAltUndNeuformTests.cs:23`](../Source/KanbanE.BL.IntegrationTests/Benutzerverwaltung/BenutzerverlaufAltUndNeuformTests.cs#L23) — `Wenn_jb_vor_und_ab_nach_dem_Update_angelegt_wurde_dann_zeigen_beide_Verlaeufe_benutzer_angelegt_durch_sa_ohne_Zahl_und_die_alte_Zeile_bleibt`

**Anwendungskürzel.1 — Belegt: Wechsel `kd` → `kx` in genau einer Zeile, Id, Name und Repository bleiben in der Liste erhalten.**

- [`Source/KanbanE.BL.IntegrationTests/Migrationen/VerweismigrationTests.cs:204`](../Source/KanbanE.BL.IntegrationTests/Migrationen/VerweismigrationTests.cs#L204) — `Wenn_das_Kuerzel_einer_Anwendung_geaendert_wird_dann_aendert_sich_genau_eine_Zeile_und_die_Id_bleibt`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Anwendungsregister/AnwendungskuerzelApiTests.cs:138`](../Source/KanbanE.AcceptanceTests/Testfaelle/Anwendungsregister/AnwendungskuerzelApiTests.cs#L138) — `Wenn_der_Superadmin_bestaetigt_dann_wechselt_nur_das_Kuerzel_und_das_alte_bleibt_vergeben`

## Betroffene Verzeichnisstruktur
- Migration: `Source/KanbanE.BL/Migrationen/0017_verweise_per_primaerschluessel.sql` (Nummer reserviert; `0015` liegt auf `karte/197`, `0016` auf `karte/21`).
- Logik nach Themenordnern: `Source/KanbanE.BL/Personen/` (Ids zu Kürzeln), `Aufgaben/` (Zuständige speichern), `Boards/Ansicht/` (Zuständige lesen), `Ereignisse/` und `Benutzer/` (Ereigniswerte), `Anwendungsregister/` (Kürzel und Id).
- Tests spiegeln die Themenordner in `Source/KanbanE.BL.IntegrationTests/` (Schemaregel unter `Migrationen/`); Akzeptanztests von R00009 und R00032 in `Source/KanbanE.AcceptanceTests/` bleiben unverändert grün.

## Technische Überlegungen

### Ablauf
1. **Schemaregel zuerst** (Test rot auf dem heutigen Stand)
   - eine Abfrage über `sys.foreign_keys`, `sys.indexes`, `sys.columns`; Ausnahmeliste mit Kartennummer im Test
2. **Migration `0017`** in einem Batch ohne `GO`, Transaktion vom Läufer
   - 2.1 `AufgabeZustaendige`: `PersonId` ergänzen, über `Person.Kuerzel` füllen, Rest → `THROW 51017`, alten Fremdschlüssel, Primärschlüssel und Index entfernen, neuen Primärschlüssel `(AufgabeId, PersonId)`, Fremdschlüssel auf `Person(Id)`, Spalte `Kuerzel` entfernen, Index `(PersonId, AufgabeId)`
   - 2.2 `Anwendung`: `PK_Anwendung` entfernen, `Id INT IDENTITY` ergänzen, `PK_Anwendung` auf `Id`, `UQ_Anwendung_Kuerzel` (BIN2)
3. **Schreib- und Lesewege**: Kürzel am Eingang → Ids (Binärvergleich), speichern per `PersonId`, Board-Sicht holt die Kürzel über `Person`
4. **Ereigniswerte**: `aufgabe.angelegt` `{"titel","zustaendigeIds","boardId","spalteId"}`, `board.angelegt` `{"titel"}`, `benutzer.angelegt` `{}`, `recht.*` bleibt `{"benutzerId","stufe"}`
5. **Bestandstests** auf den Schemastand nach `0017`

### Grobentwurf (Vorplanung)

Die Bubbles der WBS als Datenfluss — Vorplanung, welche es am Ende werden, entscheidet der entwickler beim Bauen:

| Bubble | Eingabe → Ausgabe | Aufwand |
|---|---|---|
| B0504 Schemaregel als Architekturtest | Datenbank nach allen Migrationen → Schemabefunde (`art:objekt`) | 2 |
| B0505 Migration `0017`: Zuständige per Person-Id | `AufgabeZustaendige(AufgabeId, Kuerzel)` → `AufgabeZustaendige(AufgabeId, PersonId)` | 2-4 |
| B0506 Migration `0017`: Anwendung mit eigener Id | `Anwendung(Kuerzel PK)` → `Anwendung(Id PK, Kuerzel eindeutig)` | 2-4 |
| B0507 Zuständige per Id schreiben und lesen | Kürzelliste → Person-Ids → `AufgabeZustaendige(PersonId)`; Board-Sicht → Kürzel über `Person.Id` | 2-4 |
| B0508 Neue Ereigniswerte per Id | Schreibstelle → `NeuerWert` ohne fachlichen Schlüssel | 2 |
| B0509 Alte Ereigniswerte bleiben lesbar | Ereigniszeilen in Alt- und Neuform → Verlauf eines Benutzers | 2 |
| B0510 Bestandstests auf den Schemastand nach `0017` | Bestandstests alter Schemastand → neuer Schemastand | 2 |

**Wichtige Einstiegsstellen:** die Migration `0017` (Läufer, A00018); `PersonenRepository` (heute „welche Kürzel sind unbekannt“, künftig „welche Ids haben diese Kürzel“); `AufgabenRepository.cs:15` (Schreiber der Zuständigen); `BoardleseRepository.cs:28` (`STRING_AGG(z.Kuerzel)`); `EreignisRepository.cs:54` und `:138`, `BenutzerRepository.cs:236` (Ereigniswerte).

**Klassen-Entwurf:** keine neuen öffentlichen Typen nötig; die Schemaregel ist eine Abfrage im Integrationstest. Interactors (Aufgabe anlegen, Board anlegen, Benutzer anlegen, Rechte, Benutzerverlauf) behalten ihre Schnittstellen.

### Änderungen an bestehenden Klassen
- `PersonenRepository`: Auflösung Kürzel → Id statt Unbekannt-Liste (Binärvergleich `Latin1_General_100_BIN2` bleibt).
- `AufgabenRepository`, `BoardleseRepository`: `PersonId` statt `Kuerzel`.
- `EreignisRepository`, `BenutzerRepository`: neue Ereigniswerte nach ADR-0049 Festlegung 3.
- `AnwendungRepository`: Sperrhinweis `INDEX(PK_Anwendung)` bleibt wirksam, weil der Name bleibt; Zugriffe weiter per Kürzel an der Schnittstelle.

## Tests
Nach `~/.claude/skills/test-pyramide/SKILL.md`: jedes Kriterium als Integrationstest gegen eine echte SQL-Server-Datenbank, Test zuerst, jeder einmal rot (Schemaregel heute, Abtasttest heute an drei Schreibstellen). Positivkontrollen: Mutant-Fremdschlüssel auf `Person(Kuerzel)`, erzwungener Fehler am Ende der Migration. Unit-Tests nur, wo reine Logik entsteht (keine geplant). Kein Browser-Test. Bestand: R00009 und R00032 unverändert grün.

## Abhängigkeiten
- Abhängig von: I0094 Aufgabe im Dialog anlegen (R00009, grün), I0024 Register der Anwendungen pflegen (R00032, grün).
- Blockiert: I0106 Zuständige setzen (#106), I0078 Anwendungen binden, I0108 Herkunft setzen (#108), #199, #200, #202 Kürzel ändern mit Folgenwarnung; I0110 und I0101 heben die befristeten Ausnahmen der Schemaregel auf.
- Merge-Reihenfolge: #99 und #102 lesen `AufgabeZustaendige.Kuerzel`; wer später auf `main` kommt, stellt diese Lesestellen auf `PersonId` um (Empfehlung: #99 vor #201).

## Offene Fragen
- Keine. `board.angelegt` wurde ohne Slug umgesetzt; beim Abgleich mit #99 wurde das Lesen der Zuständigen auf `PersonId` umgestellt (`df636be3`). Die befristeten Schema-Ausnahmen sind mit I0110 und I0101 entfallen; siehe Abschlussnachweis.

## Manuelle Vorbereitungstätigkeiten
- Keine.

## Manuelle Nachbereitungstätigkeiten
- Beim ersten Start der Demo-Instanz nach dem Update die Zählungen aus Kriterium 2 einmal von Hand vergleichen (Zuständigkeiten, Anwendungen).

## Warum löst diese Anforderung das Problem? (Pflicht)

Heute hängt jede Zuständigkeit über einen Fremdschlüssel am Kürzel der Person, und die Anwendung hat ihr Kürzel als Primärschlüssel. Ein geändertes Kürzel müsste deshalb in jeder verweisenden Zeile mitgeändert werden, und in der Historie, die nie geändert werden darf, ginge das gar nicht. Zeigen die Verweise auf die Person bzw. die Anwendung, ändert eine Kürzeländerung genau eine Zeile, und alles Verweisende zeigt sofort das neue Kürzel. Das macht #202 erst möglich. Die Schemaregel als Test hält den Zustand: jede künftige Karte, die wieder per Kürzel verweisen will, wird im Gate rot, bevor der Verweis auf `main` kommt. Der Hebel liegt jetzt, weil I0106, I0078 und I0108 sonst weitere Verweise per Kürzel bauen würden, die später jeweils eine eigene Datenmigration bräuchten.

## Missing-Docs
- Glossar: „Anwendung“, „Anwendungskürzel“ fehlen (offene Frage der WBS an I0024); D00041 „Kürzel“ nennt das Kürzel unveränderlich, das ändert sich mit #202.

## Notizen
- Herkunft: Karte #201, Auftrag des Betreibers 2026-12-02; Factory-Regel „Datenmodell“ (Verweise per Primärschlüssel).
- Verworfene Alternativen (ADR-0049): alles in einer Karte samt `Signal`/`Klassenvorgabe` und Umschreiben alter Ereignisse — bricht die Unveränderlichkeit der Historie und greift den Entwürfen von I0101/I0110 vor; schrittweise je Fachkarte — #202 wartet auf drei Fachkarten, und jede trägt eine eigene Datenmigration; Korrekturereignisse statt Altform — verdoppeln den Verlauf.
- Außerhalb: das Ändern eines Kürzels samt Folgenwarnung und Tabelle der abgelösten Kürzel (#202); Leser von Alt- und Neuform im Verlauf der Karte (I0113) und im Board-Verlauf (I0043) — dort als Kriterium notiert.
- Umfang (`/planung zaehlen I0196`): Verweise per Primärschlüssel (I0196) = 7 Bubbles: 4 Standard (~2h), 3 unklar (2–4h). Rest: 8h klar + 6–12h unklar · Richtwerte (ungemessen).
