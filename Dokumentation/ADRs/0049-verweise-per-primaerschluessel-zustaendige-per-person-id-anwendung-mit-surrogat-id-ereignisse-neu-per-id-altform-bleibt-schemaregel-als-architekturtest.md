# ADR-0049: Verweise per Primärschlüssel — Zuständige per PersonId, Anwendung mit Surrogat-Id, Ereignisse neu per Id (Altform bleibt), Schemaregel als Architekturtest

**Status**: Akzeptiert (Fragen 1–3 gelten nach Empfehlung bis zur Antwort)
**Datum**: 2026-12-02
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #201)
**Kontext-Anforderung**: — (Karte #201, Auftrag des Betreibers 2026-12-02; Factory-Regel „Datenmodell“; Folgeaufgaben aus ADR-0048 auf `karte/52`, `karte/99`, `karte/102`)
**Erprobt durch**: Schema-Probe des architekt gegen eine eigene Wegwerf-Datenbank auf der lokalen SQL-Server-Instanz (Migrationen 0001–0014 von `main` a5b6011, Testbestand, Entwurf der Migration, Schemaregel vorher/nachher, Mutant, Abbruch); Ergebnis unter „Erprobt“

## Kontext

Der Betreiber (2026-12-02, wörtlich): „Innerhalb der Datenbank sollte niemals per Kürzel verwiesen werden. Für sowas gibt es Primärschlüssel. Also bitte umstellen.“ Die Factory-Regel dazu: Fremdschlüssel, Verknüpfungstabellen und gespeicherte Ereignisinhalte zeigen auf den Surrogat-Primärschlüssel; das Kürzel ist ein eindeutiges, änderbares Attribut. Ob ein Kürzel geändert wird, entscheidet der Benutzer nach einer Folgenwarnung (Karte #202).

Fundstellen im Bestand (`main` a5b6011; Abtastung aller Migrationen `0001`–`0014`, aller SQL-Konstanten in `KanbanE.BL` und der Diffs von `karte/21`, `karte/197`, `karte/99`, `karte/102`):

| Ort | Art | Bestand | Beleg |
|---|---|---|---|
| `dbo.AufgabeZustaendige` | Verknüpfung | PK `(AufgabeId, Kuerzel)`, `FK_AufgabeZustaendige_Person` auf `Person(Kuerzel)` (eindeutiger Schlüssel, nicht PK), Index `IX_AufgabeZustaendige_Kuerzel` | `0006_aufgabe.sql`; Schreiber `Aufgaben/AufgabenRepository.cs:15`; Leser `Boards/Ansicht/BoardleseRepository.cs:28` (`STRING_AGG(z.Kuerzel)`) |
| `dbo.Anwendung` | Stammdaten | PK `Kuerzel` (BIN2); noch kein Fremdschlüssel darauf, I0078 (Bindung) und I0108 (Herkunft) brächten den ersten | `0013_anwendung.sql`; ADR-0040 |
| `dbo.Signal`, `dbo.Klassenvorgabe` | Stammdaten | PK `Schluessel`; noch kein Fremdschlüssel darauf | `0010`, `0011`; ADR-0048 Entscheidung 5 ordnet ihre Identität I0110 bzw. I0101 zu |
| `aufgabe.angelegt` (`AufgabeEreignis.NeuerWert`) | Ereignisinhalt | `{"titel","zustaendige":["mi",…],"boardId","spalteId"}` — Zuständige als Kürzel | `Ereignisse/EreignisRepository.cs:54` |
| `board.angelegt` (`BoardEreignis.NeuerWert`) | Ereignisinhalt | `{"slug","titel"}` — Slug als fachlicher Schlüssel; die Zeile trägt `BoardId` schon als Spalte | `Ereignisse/EreignisRepository.cs:138` |
| `benutzer.angelegt` (`BenutzerEreignis.NeuerWert`) | Ereignisinhalt | `{"kuerzel":…}`; die Zeile trägt `BetroffenerBenutzerId` schon als Spalte | `Benutzer/BenutzerRepository.cs:236` |
| `recht.gewaehrt/geaendert/entzogen` | Ereignisinhalt | auf `main` schon `{"benutzerId","stufe"}`; Zeilen aus Zwischenständen von #87 können `{"kuerzel","stufe"}` tragen (Kommentar Director an #201, 09:07) | `Ereignisse/EreignisRepository.cs:125` |
| `info.geaendert` | Meldung | **keine** Historienzeile, nur `Nr` aus `EreignisNr`; `BoardInfo` verweist per `GeaendertVonBenutzerId`/`GeaendertVonPersonId` — kein Befund | `Boards/Info/BoardInfoRepository.cs:95` |
| `benutzer.geloescht` (`karte/21`) | Ereignisinhalt | schon per Id (`verwaisteBoardIds`) — konform | Diff `main...karte/21` |
| `Nummernkreis.Kennung` | Attribut | Kopie des Slugs beim Anlegen, Anzeige-Präfix der Nummer, kein Verweis (kein Join auf `Board.Slug`) — kein Befund | `Nummernkreise/NummernkreisRepository.cs:36` |
| Protokollzeilen (`anwendung.*`, `benutzer.*` mit `kuerzel`) | Log, nicht Datenbank | außerhalb der Regel | `X00001` |
| API-Pfade und -Antworten mit `{kuerzel}`/`{slug}` | Schnittstelle | bleiben (Karte #201: „keine Änderung an der API-Form“); Auflösung Kürzel → Id am Eingang | Karte #201, Umfang |

Zwänge: die Demo-Instanz hat echte Testdaten — kein Datenverlust; jede Migration läuft in genau einer Transaktion des Läufers ohne eigene Transaktionssteuerung ([A00018](../Architektur/A00018-migrationen.md)); Historientabellen sind unveränderlich (`INSTEAD OF`-Trigger, [ADR-0014](0014-historie-als-anhaengende-ereignisse-neben-dem-zustand.md)). Offene Zweige bringen eigene Migrationen: `karte/197` → `0015_ablage_zeilen.sql`, `karte/21` → `0016_benutzer_geloescht_person_stillgelegt.sql`; der Läufer spielt jede nicht im Journal stehende Datei in Nummernfolge ein und verträgt Lücken (`AusstehendeMigrationenBestimmen.cs`).

## Qualitätsziele und Szenarien

1. **Integrität bei Umbenennung** — Ändert der Superadmin (nach #202) das Kürzel `pk` in `pko`, ändert sich genau eine Zeile in `dbo.Person`; alle Zuständigkeiten, Register-Bindungen und Verlaufszeilen zeigen danach `pko`, ohne dass eine zweite Tabelle geschrieben wird. Maß: geänderte Zeilen außerhalb `Person` (und der Altkürzel-Tabelle aus #202) = 0.
2. **Datenerhalt der Migration** — Auf der Demo-Datenbank ist nach der Migration jede Zuständigkeit und jede Anwendung unverändert lesbar; bricht die Migration ab, steht der Ausgangsstand und der Start wird mit Code 3 verweigert. Maß: Anzahl und Inhalt vorher = nachher; nach Abbruch keine Schemaänderung.
3. **Nachvollziehbarkeit** — Eine Ereigniszeile wird nie umgeschrieben; eine alte Zeile bleibt lesbar, auch wenn sie noch die Kürzel-Form trägt.
4. **Durchsetzung** — Ein neuer Fremdschlüssel auf eine Kürzel-, Slug- oder Schlüsselspalte macht das Gate rot, bevor er eine Karte verlässt.

## Optionen

### Entscheidung 1: Umfang und Weg

**A: Eine Umbaukarte jetzt (#201), eine Migration `0017` für alle Tabellen mit Verweis-Bedarf (`AufgabeZustaendige`, `Anwendung`); neue Ereignisse per Id; `Signal` und `Klassenvorgabe` bekommen ihre Identität mit der ersten Karte, die auf sie verweist (I0110, I0101, wie ADR-0048); Schemaregel als Architekturtest mit befristeter, benannter Ausnahmeliste.**
- Vorteile: der einzige heutige Fremdschlüssel auf ein Kürzel verschwindet vor I0106 (Zuständige setzen), I0078 (Bindung) und I0108 (Herkunft), die sonst weitere Verweise auf Kürzel bauten; eine Migration, ein Migrationstest, ein Merge; `Signal`/`Klassenvorgabe` haben schon eine `Position IDENTITY` — eine zweite Identitätsspalte geht nicht, ihr Umbau braucht den Entwurf aus ADR-0048 (`dbo.Klasse`) und gehört zu dessen Karte.
- Schwäche: bis I0101/I0110 tragen zwei Tabellen einen fachlichen Primärschlüssel (als Ausnahme im Test sichtbar).

**B: Alles in #201, auch `Signal`/`Klassenvorgabe` und das Umschreiben der alten Ereigniswerte (Trigger in der Migration aussetzen).**
- Vorteile: danach eine einzige Form überall; kein Leser muss zwei Formen kennen; keine Ausnahmeliste.
- Schwäche: greift in die Entwürfe von I0101/I0110 vor (Tabellen neu bauen wegen `Position IDENTITY`); das Aussetzen des Unveränderlichkeits-Triggers in einer Migration bricht das Versprechen „Historie nur ergänzen“ (ADR-0014) und ist auf der Demo nicht rückgängig zu machen; Kürzel alter Ereignisse lassen sich nur über den heutigen Personenbestand auflösen — ein inzwischen nicht mehr vorhandenes Kürzel wäre verloren.

**C: Schrittweise je Fachkarte (Strangler): `AufgabeZustaendige` mit I0106, `Anwendung` mit I0078/I0108, Ereignisse je Schreiber bei Berührung; jetzt nur der Schematest.**
- Vorteile: keine eigene Umbaukarte; jede Änderung reist mit ihrem fachlichen Anlass.
- Schwäche: #202 (Kürzel ändern) wartet auf drei Fachkarten; der Test braucht lange eine Ausnahmeliste mit dem heute einzigen echten Befund; jede Fachkarte trägt eine Datenmigration der Demo mit.

### Entscheidung 2: Alte Ereigniswerte

**A: Bleiben unverändert; jeder Leser eines Ereignisinhalts kennt beide Formen; die Altform wird über das Kürzel aufgelöst (heutiges Kürzel, nach #202 auch abgelöste Kürzel), sonst als gespeicherter Text gezeigt.**
- Vorteile: Historie bleibt unveränderlich; kein Trigger wird angefasst; heute gibt es **keinen** Leser der betroffenen Inhalte im Produktivcode (`aufgabe.angelegt`, `board.angelegt`, `recht.*` werden nur von Tests gelesen; der Benutzerverlauf zeigt aus `NeuerWert` nur ganze Zahlen, `Verlaufszusatz.cs`) — die Zweiform kostet erst mit dem ersten Leser (I0113 Verlauf der Aufgabe, Board-Verlauf).
- Schwäche: jeder künftige Leser trägt einen Zweig für die Altform, dauerhaft.

**B: Migration schreibt die Altform um (Trigger aus, `UPDATE`, Trigger an).**
- Vorteile: eine Form.
- Schwäche: siehe 1-B; Zeilen mit einem Kürzel ohne Person blieben trotzdem übrig.

**C: Altform bleibt, die Migration hängt je alter Zeile ein Korrekturereignis mit Ids an.**
- Vorteile: Historie bleibt nur ergänzt, Leser nehmen die Korrektur.
- Schwäche: verdoppelt Verlaufseinträge; Leser müssen Korrektur und Original paaren — mehr Logik als die Zweiform aus 2-A.

### Entscheidung 3: Form der neuen Ereigniswerte

**A: Bezug in der Spalte, wo die Zeile eine hat; sonst neuer Feldname mit `Id`/`Ids`, damit Alt- und Neuform am Feldnamen unterscheidbar sind, nicht am Typ.** `aufgabe.angelegt` → `{"titel","zustaendigeIds":[int],"boardId","spalteId"}`; `board.angelegt` → `{"titel"}` (Board über `BoardId`); `benutzer.angelegt` → `{}` (Person über `BetroffenerBenutzerId` → `Benutzer.PersonId`); `recht.*` bleibt `{"benutzerId","stufe"}`.
- Vorteile: ein Leser entscheidet am Feldnamen; kein Feld doppelt zur Spalte; der Benutzerverlauf zeigt nichts Neues (er zeigte `{kuerzel}` schon nie; eine `personId` erschiene dort als Zahl).
- Schwäche: der Slug beim Anlegen eines Boards steht nicht mehr im Ereignis — ändert sich der Slug je, braucht das ein eigenes Ereignis alt → neu (Karte, die den Slug änderbar macht).

**B: Gleicher Feldname, Typ wechselt (`"zustaendige":[3,7]`).**
- Vorteil: kürzer.
- Schwäche: Leser muss am JSON-Typ unterscheiden; ein Mischfehler (`["3"]`) bleibt unbemerkt.

**C: Id und Kürzel als Momentaufnahme (`[{"personId":3,"kuerzel":"mi"}]`).**
- Vorteil: Verlauf zeigt das Kürzel zum Zeitpunkt ohne Join.
- Schwäche: speichert genau das, was die Regel verbietet, nur zusätzlich; nach Umbenennung zwei Wahrheiten.

## Entscheidung

**Gewählt: 1-A, 2-A, 3-A.**

Was überwiegt: der heute einzige Fremdschlüssel auf ein Kürzel liegt im Kern (Zuständige) und drei geplante Karten (I0106, I0078, I0108) würden weitere bauen — eine kleine Umbaukarte jetzt kostet eine Migration und einen Leser-Join, spart drei Fachkarten die Datenmigration und macht #202 zu einer Ein-Zeilen-Änderung samt Verlauf. Die Historie bleibt nur ergänzend; die Zweiform alter Ereigniswerte kostet erst, wenn es einen Leser gibt, und dann einen Zweig.

Was ich bewusst in Kauf nehme:

- `Signal.Schluessel` und `Klassenvorgabe.Schluessel` bleiben Primärschlüssel bis I0110 bzw. I0101 — als Ausnahme im Schematest mit Kartennummer; die Ausnahme fällt mit der Karte, sonst wird der Test rot (Ausnahme ohne Befund = rot).
- Jeder künftige Leser von `aufgabe.angelegt`, `board.angelegt`, `benutzer.angelegt`, `recht.*` kennt die Altform.
- Die Reihenfolge der neuen `Anwendung.Id` hat keine Bedeutung (Vergabe beim `ADD … IDENTITY` in Speicherreihenfolge).

## Festlegungen

1. **Migration `0017_verweise_per_primaerschluessel.sql`** (Nummer reserviert: `0015` ist `karte/197`, `0016` ist `karte/21`; beide berühren weder `AufgabeZustaendige` noch `Anwendung`, die Reihenfolge des Einspielens ist darum gleichgültig). Ein Batch ohne `GO`, Spalten-Neuzugriffe über `EXEC` (Muster `0004`, `0014`), die Transaktion stellt der Läufer:
   - `AufgabeZustaendige`: `ADD PersonId INT NULL` → `UPDATE … JOIN dbo.Person p ON p.Kuerzel = z.Kuerzel` (gleiche Kollation wie der bisherige Fremdschlüssel) → bleibt eine Zeile ohne Person: `THROW 51017, N'migration.zustaendige-ohne-person'` (Start verweigert, Code 3, nichts verloren) → alten FK, PK und `IX_AufgabeZustaendige_Kuerzel` entfernen → `PersonId NOT NULL` → `PK_AufgabeZustaendige (AufgabeId, PersonId)`, `FK_AufgabeZustaendige_Person (PersonId) → Person(Id)` → `DROP COLUMN Kuerzel` → `IX_AufgabeZustaendige_Person (PersonId, AufgabeId)`.
   - `Anwendung`: `DROP CONSTRAINT PK_Anwendung` → `ADD Id INT NOT NULL IDENTITY(1, 1)` → `PK_Anwendung PRIMARY KEY CLUSTERED (Id)`, `UQ_Anwendung_Kuerzel UNIQUE (Kuerzel)`; Spalte `Kuerzel` behält `Latin1_General_100_BIN2`. Der Name `PK_Anwendung` bleibt, damit der Sperrhinweis `INDEX(PK_Anwendung)` im Register weiter die ganze Tabelle sperrt (Obergrenze 50).
   - Kein Trigger wird angefasst; `TR_Person_KuerzelFest` bleibt bis #202.
   „Idempotent“ heißt hier: ein zweiter Start spielt nichts mehr ein (Journal), ein abgebrochener Lauf hinterlässt den Ausgangsstand (Transaktion) — geprobt, siehe „Erprobt“.
2. **Schreib- und Lesewege (Topic Aufgaben, Personen)**: die API bleibt bei Kürzeln. `Personen` beantwortet statt „welche Kürzel sind unbekannt“ die Frage „welche Ids haben diese Kürzel“ (Vergleich weiter `Latin1_General_100_BIN2`, `MI` bleibt unbekannt); `Aufgaben` speichert `PersonId`; die Boardsicht aggregiert `p.Kuerzel` über `JOIN dbo.Person p ON p.Id = z.PersonId` (Reihenfolge nach Kürzel wie heute). `Anwendungsauskunft` behält die Kürzel-Schnittstelle; Bindung (I0078) und Herkunft (I0108) verweisen auf `Anwendung.Id`.
3. **Ereignisse**: neue Werte nach 3-A; der Leser-Vertrag für die Altform (2-A) gilt ab dem ersten Leser und steht als Kriterium an I0113 und am Board-Verlauf. Altformen: `aufgabe.angelegt.zustaendige: [string]`, `board.angelegt.slug`, `benutzer.angelegt.kuerzel`, `recht.*.kuerzel`.
4. **Schemaregel (Architekturtest, Integrationsebene, echte Datenbank nach allen Migrationen)** — eine Abfrage, leer = grün:
   - jeder Fremdschlüssel zeigt auf den **Primärschlüssel** der Zieltabelle (`sys.foreign_keys.key_index_id` → `sys.indexes.is_primary_key = 1`);
   - keine Fremdschlüsselspalte heißt `*Kuerzel*`, `*Slug*`, `*Schluessel*`, `*Kennung*`;
   - kein Primärschlüssel auf einer Spalte `*Kuerzel*`, `*Slug*`, `*Schluessel*` — außer der Ausnahmeliste `Signal.Schluessel (#110 I0110)`, `Klassenvorgabe.Schluessel (#101 I0101)`; eine Ausnahme ohne Befund ist ebenfalls rot.
   Positivkontrolle im Test: ein Mutant-Fremdschlüssel auf `Person(Kuerzel)` in einer Wegwerf-Datenbank macht die Abfrage rot.
5. **Abtasttest der Ereigniswerte**: nach den Schreibwegen jeder Art (`aufgabe.angelegt`, `board.angelegt`, `benutzer.angelegt`, `recht.*`, und jeder künftigen) enthält kein `NeuerWert`/`AlterWert` einen Schlüssel `kuerzel`, `slug` oder `zustaendige`; die Liste der Arten kommt aus den Schreibstellen, nicht aus Beispielen (Allquantor).

## Erprobt

Wegwerf-Datenbank `arch201_probe` auf der lokalen Instanz, Migrationen `0001`–`0014` von `main` je in einer Transaktion, Bestand: drei Personen (`sa`, `mi`, Agent `kd`), zwei Aufgaben mit drei Zuständigkeiten, zwei Anwendungen (`kd`, `gw`), ein `aufgabe.angelegt` in Altform.

- Schemaregel **vor** der Migration: `fk-nicht-auf-pk:FK_AufgabeZustaendige_Person`, `fk-spalte-fachlich:…Kuerzel`, `pk-fachlich:AufgabeZustaendige.Kuerzel`, `pk-fachlich:Anwendung.Kuerzel`, `pk-fachlich:Signal.Schluessel`, `pk-fachlich:Klassenvorgabe.Schluessel` (rot, wie erwartet).
- Migrationsentwurf mit erzwungenem Fehler am Ende: Ausgangsstand bleibt (`Kuerzel` da, `PersonId` und `Anwendung.Id` nicht da).
- Migrationsentwurf echt: Schemaregel nur noch mit den zwei Ausnahmen; Zuständigkeiten `11111111:kd`, `11111111:mi`, `22222222:mi` über den Join lesbar; Anwendungen `gw`/`kd` mit Name und Repository-Text unverändert; Altform-Ereignis unverändert.
- Mutant (Fremdschlüssel auf `Person(Kuerzel)`): Schemaregel wieder rot.

Entwurf und Probe liegen in der Ablage des architekt (`gemeinsam/scratchpad/arch-201/` der Factory), nicht im Projekt; der entwickler baut die Migration selbst, test-zuerst.

## Konsequenzen

**Positiv:**
- #202 ändert ein Kürzel mit einer Zeile in `Person` (plus Altkürzel und Ereignis), ohne Zuständigkeiten oder Bindungen anzufassen.
- I0106, I0078, I0108 bauen ihre Verweise gleich per Id.
- Die Regel hat eine Durchsetzung (Makro, [X00005](../Architektur/Aspekte/X00005-datenzugriff.md)).

**Negativ / Inkauf zu nehmen:**
- Boardsicht liest Zuständige mit einem Join mehr (Index `IX_AufgabeZustaendige_Person`, Person-PK); keine Messung nötig — dieselbe Zeilenzahl, Nachschlag über den gruppierten PK.
- Bestehende Migrationstests, die das Schema nach allen Migrationen festhalten (`AufgabeMigrationTests`: Index `IX_AufgabeZustaendige_Kuerzel`, PK `AufgabeId,Kuerzel`), werden auf den neuen Stand umgeschrieben; Tests, die den Stand **nach 0006** prüfen, bleiben.
- ADR-0048 (Entscheidung 5, Festlegung 5: „`Anwendung.Id` (I0108) entsteht mit ihrer Karte“) ist für die Anwendung durch diese ADR überholt: die Id entsteht mit #201; I0108 nutzt sie nur.

**Folgen für #202 (Kürzel ändern mit Folgenwarnung):**
- `TR_Person_KuerzelFest` entfällt erst mit #202 (eigene Migration), nicht hier.
- #202 braucht eine Tabelle der abgelösten Kürzel (Vorschlag `dbo.PersonAltkuerzel (Id PK, Kuerzel UNIQUE BIN2, PersonId FK → Person.Id, AbgeloestAm)`), weil das alte Kürzel nie wieder frei wird; dieselbe Tabelle löst Altform-Ereignisse nach einer Umbenennung auf. Die Eindeutigkeit „neues Kürzel weder in `Person` noch in den abgelösten“ prüft der Schreibweg unter Sperre.
- Folgenwarnung zählt, was **nicht** per Id hängt: Agenten mit `X-KanbanE-Wer: <alt>`, Texte mit `@alt`, gespeicherte Filter, Lesezeichen und Adressen mit `{kuerzel}`. Zuständigkeiten, Rechte, Keys, Bindungen und der Verlauf folgen ohne Zutun.
- Empfehlung für den architekt von #202: altes Kürzel im `X-KanbanE-Wer` **nicht** umleiten, sondern abweisen (ein still weiterlaufender Agent unter neuem Namen ist schwerer zu bemerken als ein Fehler); der Superadmin wird nie am Kürzel `sa` erkannt (Kommentar an #202: `istSuperadmin` aus der Liste).
- Anwendungskürzel sind nach dieser ADR technisch änderbar; ob #202 das Register mitnimmt, entscheidet #202 (Empfehlung: ja, mit derselben Folgenwarnung — Herkunftstexte `kd:I0007` in Agenten).

**Reihenfolge zu den offenen Karten:**
- `0015` (#197) und `0016` (#21): unabhängig, keine Umnummerierung nötig.
- #99 (Nacharbeit) und #102 (Detailplanung) lesen `AufgabeZustaendige.Kuerzel` (`SELECT z.Kuerzel, p.Name FROM dbo.AufgabeZustaendige z …`, Testdaten `INSERT … (AufgabeId, Kuerzel)`): wer später auf `main` kommt, stellt diese Stellen auf `PersonId` um. Empfehlung: #99 zuerst (gebaut), #201 nimmt die Lesestelle von #99 mit; #102 setzt auf #201 auf.
- Vor #201: nichts. Nach #201: I0106 (#106), I0078, I0108 (#108), #199, #200, #202.

**Folgeentscheidungen / Aufgaben:**
- [ ] Umbaukarte #201 nach den Festlegungen 1–5 (Vorschlag für Interactions und Bubbles im Bericht an den Director).
- [ ] Kriterium „Leser kennt beide Formen“ an I0113 (Verlauf der Aufgabe) und am Board-Verlauf (planer).
- [ ] Ausnahme `Signal` mit I0110, `Klassenvorgabe` mit I0101 auflösen (Test erzwingt es).
- [ ] #202: Altkürzel-Tabelle, Trigger entfernen, Folgenwarnung, Wer-Kopf mit altem Kürzel abweisen.

## Offene Fragen

1. **Umfang `Signal`/`Klassenvorgabe`** (Director): in #201 mitnehmen oder mit I0110/I0101 (Empfehlung: mit ihren Karten, Ausnahmeliste im Test). Bis zur Antwort gilt die Empfehlung.
2. **`board.angelegt` ohne Slug** (product-owner, nur falls ein Verlauf den Gründungs-Slug zeigen soll): Empfehlung: kein Slug im Ereignis; der Verlauf zeigt den heutigen Slug über `BoardId`. Bis zur Antwort gilt die Empfehlung.
3. **Reihenfolge #99/#201** (Director): Empfehlung #99 zuerst. Bis zur Antwort gilt die Empfehlung.

## Quellen / Bezüge

- Bausteine: [A00031 Aufgaben](../Architektur/A00031-aufgaben.md) (primär), [A00052 Personen](../Architektur/A00052-personen.md), [A00089 Anwendungsregister](../Architektur/A00089-anwendungsregister.md), [A00026 Ereignisse](../Architektur/A00026-ereignisse.md), [A00018 Migrationen](../Architektur/A00018-migrationen.md), Aspekt [X00005 Datenzugriff](../Architektur/Aspekte/X00005-datenzugriff.md), Wurzel [A00001](../Architektur/A00001-kanbane.md) (Makro)
- Vorher: [ADR-0014](0014-historie-als-anhaengende-ereignisse-neben-dem-zustand.md), [ADR-0016](0016-aufgabe-anlegen-aufgabe-platz-oben-zustaendige-und-dialog.md) (Zuständige über das Kürzel — für den Speicherort abgelöst, für die API-Form gültig), [ADR-0020](0020-benutzer-anlegen-person-kuerzel-anmeldename-und-erstpasswort.md), [ADR-0040](0040-register-der-anwendungen-pflegen-eigene-tabelle-kuerzel-fest-repository-text-nie-aufgerufen-lesen-fuer-jeden-pflegen-nur-superadmin-und-entfernen-nur-ohne-gebundene-boards.md), [ADR-0046](0046-rechte-vergeben-und-entziehen-ein-weg-je-berechtigtem-nur-mit-sitzung-letzter-administrator-unter-der-boardsperre-ereignisse-recht-und-strom-endet-sofort-eigenes-artboard-d0009.md), ADR-0048 (auf `karte/52`, `karte/99`, `karte/102`)
