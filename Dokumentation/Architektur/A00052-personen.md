---
id: A00052
name: Personen
code: KanbanE.BL/Personen
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Personen/
verwandt:
  - A00021
  - A00051
  - A00026
  - A00090
  - A00092
  - A00094
domaene:
  - D00018
---

# Personen

## Verantwortung

Das Topic Personen besitzt `dbo.Person` (Kürzel, Name, Art) für die ganze Instanz und garantiert, dass ein Kürzel eindeutig ist und sich nie ändert; kein anderes Topic schreibt in die Tabelle.

## Schnittstellen

- eingehend: `Personen.Anlegen(tx, kuerzel, name, art, vonBenutzerId)` → `Id`, innerhalb der Transaktion des Aufrufers (heute `Einrichtung` für `sa`, `BenutzerAnlegen` für Menschen mit Zugang; die Anlage von Agenten und abgebildeten Menschen ohne Benutzer geht über [A00090 Person anlegen](A00090-person-anlegen.md), I0133)
- eingehend (geplant, ADR-0044): Lesefragen seitenweise und für die Suche für [A00094 Personen lesen](A00094-personen-lesen.md) (`GET /api/personen`, `GET /api/personen-suche`; Merkmal `mitBenutzer` per `LEFT JOIN dbo.Benutzer`, nur lesend)
- eingehend: Lesefragen nach Kürzel, Name und Art für `Sitzung.Aufloesen`, Zuständige (I0094), Wer-Kopf (I0032, [ADR-0072](../ADRs/0072-als-agent-handeln-wer-kopf-nur-mit-key-in-der-anmeldepflicht-aufgeloest-kuerzel-exakt-eigene-person-oder-jeder-agent-fuenf-eigene-fehlercodes-handelnde-person-neben-dem-benutzer-historie-nennt-beides.md): eine Lesefrage „Person und Kürzelregister zu diesem Kürzel“ für [A00120](A00120-handelnde-person.md), dieselbe Vergleichsfunktion wie bei Zuständigen, kein Zwischenspeicher); ab #201 (ADR-0049) für Zuständige „Ids zu diesen Kürzeln“ statt „unbekannte Kürzel“ — andere Topics speichern nur `Person.Id`
- eingehend (I0134, I0021): `Personen.Stilllegen(tx, personId)` für [A00092 Benutzerverwaltung](A00092-benutzerverwaltung.md) beim Löschen eines Benutzers; Zeiten, Zuständigkeiten und Verweise bleiben lesbar, die Person fehlt in der Auswahl
- ausgehend: Tabelle `dbo.Person` über [A00005 Datenzugriff](A00005-datenzugriff.md); kein Aufruf in `Benutzer` (die Spalte `AngelegtVonBenutzerId` ist nur eine Zahl mit Fremdschlüssel)

## Abhaengigkeiten

- [A00005 Datenzugriff](A00005-datenzugriff.md)

## Entscheidungen

- [ADR-0051: Anmeldung einrichten und entziehen — dieselbe Benutzerzeile an der Person, ein Zugangstor mit Grund, Rechte und Keys enden beim Entzug, Person bleibt aktiv](../ADRs/0051-anmeldung-einrichten-und-entziehen-gleiche-benutzerzeile-an-der-person-ein-zugangstor-mit-grund-rechte-und-keys-enden-person-bleibt-aktiv.md) — Akzeptiert, 2026-12-03
- [ADR-0020: Benutzer anlegen — Person als eigene Tabelle, Kürzel eindeutig und unveränderlich, Anmeldename mit enger Form, Erstpasswort mit Pflicht zum Ersetzen](../ADRs/0020-benutzer-anlegen-person-kuerzel-anmeldename-und-erstpasswort.md) — Akzeptiert, 2026-11-28
- [ADR-0041: Person anlegen — eigener Weg, für jeden Angemeldeten, Person ohne Benutzer, Obergrenze 1000](../ADRs/0041-person-anlegen-eigener-weg-post-api-personen-fuer-jeden-angemeldeten-person-ohne-benutzer-fuer-agenten-und-abgebildete-menschen-kuerzel-eindeutig-ueber-die-person-obergrenze-1000.md) — Akzeptiert, 2026-12-01

- [ADR-0044: Personen im Browser — Liste und Suche für jeden Angemeldeten, Maske „+ Person“](../ADRs/0044-personen-im-browser-liste-und-suche-fuer-jeden-angemeldeten-als-zwei-wege-im-topic-personen-maske-plus-person-auf-der-seite-personen.md) — Akzeptiert, 2026-12-01
- [ADR-0049: Verweise per Primärschlüssel — Zuständige per PersonId, Anwendung mit Surrogat-Id, Ereignisse neu per Id (Altform bleibt), Schemaregel als Architekturtest](../ADRs/0049-verweise-per-primaerschluessel-zustaendige-per-person-id-anwendung-mit-surrogat-id-ereignisse-neu-per-id-altform-bleibt-schemaregel-als-architekturtest.md) — Akzeptiert, 2026-12-02

## Offene Fragen

- Stilllegen (`StillgelegtAm`) kommt mit I0134; die Spalte wird dann ergänzt, nicht vorab gebaut. Die Anlage von Agenten und abgebildeten Menschen (I0133) braucht keine neue Spalte.

## Notizen / Quellen

Tabelle: `Person (Id INT IDENTITY, Kuerzel NVARCHAR(8) UQ, Name NVARCHAR(200), Art TINYINT 1 = Mensch / 2 = Agent, AngelegtAm, AngelegtVonBenutzerId NULL)`; `CK_Person_Kuerzel` mit Binärkollation (`^[a-z0-9]{1,8}$`), Trigger `TR_Person_KuerzelFest` (jede Änderung von `Kuerzel` → 51000 `person.kuerzel-fest`). `Benutzer.PersonId` (Pflicht, eindeutig) verweist auf die Person; `Benutzer.Kuerzel`/`Name` gibt es nicht mehr. Der Superadmin ist die Person `sa` der Art Mensch. Durchsetzung: Triggertest, Migrationstest (Stand 0002 mit Superadmin), Architekturtest R4 (SQL nur im Repository; `Person` schreibt nur dieses Topic), Wettlauftest in A00051.

**Kürzel ist Attribut** ([ADR-0049](../ADRs/0049-verweise-per-primaerschluessel-zustaendige-per-person-id-anwendung-mit-surrogat-id-ereignisse-neu-per-id-altform-bleibt-schemaregel-als-architekturtest.md)): kein Fremdschlüssel zeigt auf `Person.Kuerzel` (Schemaregel als Architekturtest); `UQ_Person_Kuerzel` bleibt für Eindeutigkeit und Eingangsauflösung. Der Trigger `TR_Person_KuerzelFest` bleibt bis #202 (Kürzel ändern mit Folgenwarnung), das dafür eine Tabelle abgelöster Kürzel bringt (nie wieder frei; löst auch Altform-Ereignisse auf).
