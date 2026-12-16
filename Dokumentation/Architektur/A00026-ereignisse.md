---
id: A00026
name: Ereignisse
code: KanbanE.BL/Ereignisse
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Ereignisse/
verwandt:
  - A00024
  - A00015
  - A00085
  - A00112
  - A00122
  - A00167
domaene: []
---

# Ereignisse

## Verantwortung

Das Topic Ereignisse hält jedes Ereignis einer schreibenden Aktion in der Transaktion unveränderlich fest, bevor es nach dem Commit im Strom erscheint; die Historientabellen schreibt kein anderes Topic.

## Schnittstellen

- eingehend: `Anhaengen(tx, ereignis)` aus jeder schreibenden Integration (heute `Boards`, später `Aufgaben`, `Zeiten`, …); das Ereignis trägt `Art`, Bezug (Board, Aufgabe), `Zeitpunkt` (fachlich, bei Nachtrag früher), Benutzer und die Werte der Änderung
- ausgehend: `dbo.BoardEreignis` (mit I0049), später `dbo.AufgabeEreignis` und `dbo.Spaltenwechsel` über [A00005 Datenzugriff](A00005-datenzugriff.md); `SEQUENCE dbo.EreignisNr` als gemeinsame Ordnung
- ausgehend (geplant, ADR-0030): die Umsetzung des Verteilers im Host ([A00080](A00080-ereignisverteiler.md)) und `info.geaendert` ([A00079](A00079-board-info.md)): eine Meldung ohne Historienzeile und ohne Inhalt, `Nr` aus `EreignisNr`
- ausgehend: `IEreignisverteiler.Melden(ereignis)` — von der Integration **nach** dem Commit gerufen; die Schnittstelle gehört hierher, die Umsetzung kommt mit I0070 in den Host ([A00003](A00003-host-und-api.md)), bis dahin ein Verteiler, der nichts tut
- eingehend (I0062): `WechselAnhaengen(tx, aufgabe, board, von, nach, benutzer, person)` schreibt genau eine Zeile in `Spaltenwechsel`; `GeschriebenesEreignis` trägt zusätzlich `VonSpalteId`; ein Umsortieren schreibt **keine** Historienzeile und meldet nur (`aufgabe.umgeordnet`, `Nr` aus `EreignisNr` ohne Zeile)
- eingehend (I0010, ADR-0035): `BenutzerEreignisAnhaengen(tx, …)` schreibt in `dbo.BenutzerEreignis` (Gegenstand Benutzer; `Art benutzer.passwort-notweg`, `BetroffenerBenutzerId`, Handelnder `NULL` = der Server; `NeuerWert` ohne Passwort und Hash); `INSTEAD OF`-Trigger wie die anderen Historientabellen; keine Meldung an den Verteiler
- eingehend (I0087, ADR-0046): Arten `recht.gewaehrt`, `recht.geaendert`, `recht.entzogen` in `BoardEreignis` (Ziel als `benutzerId` und Stufe in `AlterWert`/`NeuerWert`, nie ein Anmeldename; Zeilen aus Zwischenständen können noch `kuerzel` tragen, ADR-0049); der Verteiler reicht sie als Weckruf ohne Inhalt weiter, die Strom-Endpunkte prüfen darauf die Sichtbarkeit sofort ([A00081](A00081-ereignisstrom-endpunkt.md))
- eingehend (I0085, ADR-0069): `BoardArchiviertAnhaengenAsync` und `BoardZurueckgeholtAnhaengenAsync` schreiben `board.archiviert` und `board.zurueckgeholt` ohne Alt- und Neuwert (Wer und Wann stehen im Ereignis, der Zustand in `dbo.Board`); nur `board.archiviert` geht als Weckruf in den Strom ([A00116](A00116-board-archivieren.md))
- eingehend (I0083, ADR-0065): `BoardUmbenanntAnhaengenAsync(tx, …)` schreibt `board.umbenannt` in `BoardEreignis` (`AlterWert`/`NeuerWert` `{titel}`, Titel als Wert, nie ein Verweis); der Verteiler reicht sie als Weckruf ohne Titel in den Strom des Boards ([A00112](A00112-board-umbenennen.md))
- eingehend (I0075, ADR-0078): `EreignisRepository` schreibt `spalte.angelegt`, `spalte.umbenannt`, `spalte.geordnet` (volle Folge der Spalten-Ids alt und neu) `spalte.entfernt` und `spalte.eingestellt` (I0076, ADR-0103: geänderte Felder als `[alt, neu]`, die Notiz nur als Marke) in `BoardEreignis` (Werte per Id, Namen nur als Wert, eine Zeile je Handlung, nichts bei unveränderter Handlung); der Verteiler reicht jede Art als Weckruf mit dem Feld `spalte` und ohne Namen in den Strom des Boards ([A00127](A00127-spalten-einrichten.md))
- Lesen für Verlauf und Berichte: `Verlauf` und `Wechsel` (I0043, I0113) mit dem Sichtbarkeitsfilter von [A00015 Rechte](A00015-rechte.md); für den Verlauf einer Aufgabe (I0113, [ADR-0121](../ADRs/0121-verlauf-der-karte-ein-lesender-weg-je-aufgabe-aus-den-beiden-historientabellen-zur-lesezeit-nur-sichtbare-boards-feste-positivliste-der-felder-je-art-schluesselseiten-nach-fachlichem-zeitpunkt-neueste-zuerst.md)) liegt der lesende `AufgabenverlaufRepository` hier, den Interactor und die Sicht stellt [A00180 Aufgabe Verlauf](A00180-aufgabe-verlauf.md)
- ausgehend (Soll, I0043, ADR-0111): **`Wechsel` ist [A00167 Spaltenwechsel lesen](A00167-spaltenwechsel-lesen.md)** — `GET /api/boards/{slug}/spaltenwechsel`, Folge `(Zeitpunkt, Nr)`, ein Weg je Board, keine Migration; die Leser der Tabellen `BoardEreignis` und `AufgabeEreignis` (Folge `Nr`, Alt- und Neuform, `recht.*` nur für Administratoren) sind eigene Karten im selben Schnitt der Hülle (Cursor-Text, Personen- und Spaltenauflösung, Sichtbarkeit zuerst)
- eingehend (geplant, ADR-0048): `AufgabeGeaendertAnhaengenAsync(tx, …)` — je geändertem Feld eine Zeile `AufgabeEreignis` (`aufgabe.titel`, `aufgabe.beschreibung`, `aufgabe.klasse`, `aufgabe.labels`, `aufgabe.faellig`; `BoardId NULL`), Werte als JSON mit Primärschlüsseln, bei der Beschreibung nur der neue Text; Meldung `aufgabe.geaendert` je Board der Aufgabe ohne Historienzeile darüber hinaus
- eingehend (geplant, ADR-0067): Meldungsart `aufgabe.fortschritt` (Feld `aufgabe`) ohne Historienzeile, Nr aus `EreignisNr`, wie `aufgabe.umgeordnet`; schreibt [A00114](A00114-aufgabe-fortschritt.md) nach dem Commit je Board der Aufgabe

- eingehend (geplant, ADR-0074): Nachtragen — `AufgabeAngelegtAnhaengenAsync`, `ZugangAnhaengenAsync` und `WechselAnhaengenAsync` nehmen `Zeitpunkt` (fachlich), `GeschriebenAm` und `Nachgetragen` von der Komponente `Nachtragen` ([A00122](A00122-nachtragen.md)); `GeschriebenesEreignis` trägt `GeschriebenAm`, die Strommeldung nimmt es für `zeit`; keine Migration

## Abhaengigkeiten

- [A00005 Datenzugriff](A00005-datenzugriff.md) (geplant)
- [A00015 Rechte](A00015-rechte.md) (geplant; für Sichtbarkeit beim Lesen)

## Entscheidungen

- [ADR-0111: Spaltenwechsel lesen](../ADRs/0111-spaltenwechsel-lesen-ein-weg-je-board-zeitliche-folge-mit-ereignisnummer-als-tie-break-cursor-aus-zeitpunkt-und-nummer-aufloesung-je-besitzer-board-ereignisse-und-oberflaeche-als-eigene-schritte.md) — Akzeptiert, 2026-12-15 (Leser der Tabelle `Spaltenwechsel`; [A00167](A00167-spaltenwechsel-lesen.md))
- [ADR-0035: Superadmin-Passwort per Befehl neu setzen](../ADRs/0035-superadmin-passwort-per-befehl-neu-setzen-eingabe-ohne-echo-alle-sitzungen-enden-benutzerereignis-notweg.md) — Akzeptiert, 2026-12-01 (Tabelle `BenutzerEreignis`)
- [ADR-0022: Karte bewegen — Platz zwischen zwei Karten, Sperre je Board, Historie nur für den Spaltenwechsel, API mit Index, Ziehen per Zeiger](../ADRs/0022-karte-bewegen-platz-zwischen-karten-sperre-je-board-historie-nur-fuer-den-spaltenwechsel-und-ziehen-per-zeiger.md) — Akzeptiert, 2026-11-29
- [ADR-0016: Aufgabe im Dialog anlegen — Aufgabe und Nummer in einer Transaktion, Platz oben ohne Umnummerieren, Zuständige über das Kürzel, Tastenregister der Oberfläche](../ADRs/0016-aufgabe-anlegen-aufgabe-platz-oben-zustaendige-und-dialog.md) — Akzeptiert, 2026-11-28
- [ADR-0014: Historie — anhängende Ereignistabellen neben dem Zustand](../ADRs/0014-historie-als-anhaengende-ereignisse-neben-dem-zustand.md) — Akzeptiert, 2026-11-28
- [ADR-0007: Rechteprüfung an einer Stelle und Ereignisstrom](../ADRs/0007-rechtepruefung-und-ereignisstrom.md) — Akzeptiert, 2026-11-28
- [ADR-0002: Datenzugriff und Migrationen](../ADRs/0002-datenzugriff-und-migrationen.md) — Akzeptiert, 2026-11-28
- [ADR-0030: Info-Bereich am Board — ein Text je Board ohne Historie, Version statt Sperre, eigener Markdown-Renderer, live über den gemeinsamen Ereignisstrom, Lage je Betrachter](../ADRs/0030-info-bereich-am-board-text-je-board-eigener-markdown-renderer-live-ueber-den-gemeinsamen-ereignisstrom-und-lage-je-betrachter.md) — Akzeptiert, 2026-11-30 (Verteiler und Strom-Kern; `info.geaendert` ohne Historienzeile)
- [ADR-0048: Aufgabenfenster — Dialog über dem Board, eine Leseantwort je Aufgabe, PATCH mit freiwilliger Version, Verweise per Primärschlüssel, Meldung je Board](../ADRs/0048-aufgabenfenster-dialog-ueber-dem-board-eine-leseantwort-je-aufgabe-patch-mit-freiwilliger-version-verweise-per-primaerschluessel-und-meldung-je-board.md) — Akzeptiert, 2026-12-02 (Ereignisarten der Aufgabenfelder, Werte per Primärschlüssel)
- [ADR-0069: Board archivieren und zurückholen](../ADRs/0069-board-archivieren-und-zurueckholen-zustand-als-spalte-archiviert-heisst-verborgen-eine-quelle-der-aktivitaet-mit-waechter-nur-administrator-mit-sitzung-eigene-seite-der-archivierten.md) — Akzeptiert, 2026-12-09 (Arten `board.archiviert`, `board.zurueckgeholt`; [A00116](A00116-board-archivieren.md))
- [ADR-0078: Spalten einrichten](../ADRs/0078-spalten-einrichten-ein-weg-je-handlung-id-bleibt-dichte-position-entfernen-nur-ohne-plaetze-obergrenze-50-nur-administrator-mit-sitzung.md) — Akzeptiert, 2026-12-11 (Arten `spalte.angelegt|umbenannt|geordnet|entfernt`; [A00127](A00127-spalten-einrichten.md))
- [ADR-0103: Spalteneinstellungen](../ADRs/0103-spalteneinstellungen-fuenf-spalten-der-spaltentabelle-ein-teilweg-je-spalte-fehlendes-feld-bleibt-null-setzt-zurueck-farbe-aus-der-palette-eigentuemer-human-gelesen-mit-dem-boardlesen-nur-administrator-mit-sitzung.md) — Akzeptiert, 2026-12-15
- [ADR-0065: Board umbenennen](../ADRs/0065-board-umbenennen-nur-der-titel-der-slug-bleibt-adresse-und-kennung-des-eigenen-kreises-titel-nicht-eindeutig-sperre-und-letzter-schreiber-gewinnt-ereignis-und-weckruf-ohne-titel-nur-administrator-mit-sitzung-put-an-titel.md) — Akzeptiert, 2026-12-08 (Art `board.umbenannt`, Weckruf ohne Titel)
- [ADR-0049: Verweise per Primärschlüssel — Zuständige per PersonId, Anwendung mit Surrogat-Id, Ereignisse neu per Id (Altform bleibt), Schemaregel als Architekturtest](../ADRs/0049-verweise-per-primaerschluessel-zustaendige-per-person-id-anwendung-mit-surrogat-id-ereignisse-neu-per-id-altform-bleibt-schemaregel-als-architekturtest.md) — Akzeptiert, 2026-12-02

- [ADR-0121: Verlauf der Karte](../ADRs/0121-verlauf-der-karte-ein-lesender-weg-je-aufgabe-aus-den-beiden-historientabellen-zur-lesezeit-nur-sichtbare-boards-feste-positivliste-der-felder-je-art-schluesselseiten-nach-fachlichem-zeitpunkt-neueste-zuerst.md) — Vorgeschlagen, 2026-12-16 (Leser `AufgabenverlaufRepository`; [A00180](A00180-aufgabe-verlauf.md))

- [ADR-0074: Nachtragen mit frühem Zeitpunkt](../ADRs/0074-nachtragen-feld-zeitpunkt-im-koerper-von-anlegen-und-bewegen-nur-administrator-monoton-je-aufgabe-und-board-zukunft-mit-60-s-toleranz.md) — Akzeptiert, 2026-12-11 (Feld `zeitpunkt` an Anlegen und Bewegen; [A00122](A00122-nachtragen.md))

## Offene Fragen

- Keine offen. Die Spalten von `AufgabeEreignis` und `Spaltenwechsel` legt [ADR-0016](../ADRs/0016-aufgabe-anlegen-aufgabe-platz-oben-zustaendige-und-dialog.md), Punkt 6, fest. Der Verlauf einer Karte (I0043) zeigt den Zugang (`Spaltenwechsel` mit `VonSpalteId NULL`) und `aufgabe.angelegt` als **eine** Zeile.

## Notizen / Quellen

**Historie nur für den Wechsel** ([ADR-0022](../ADRs/0022-karte-bewegen-platz-zwischen-karten-sperre-je-board-historie-nur-fuer-den-spaltenwechsel-und-ziehen-per-zeiger.md)): ein Wechsel (`Von ≠ Nach`) ist eine Zeile in `Spaltenwechsel` mit `PersonId` (aus `AngemeldeterBenutzer.PersonId`, ab jetzt auch beim Anlegen); Umsortieren und der Zug an dieselbe Stelle schreiben nichts. „Rückgängig“ (I0065) ist ein neuer Zug, kein Eintrag, der einen anderen widerruft. Zeilen aus der Zeit vor I0062 tragen `PersonId = NULL`; der Leser nimmt die Person des Benutzers.

Nur anhängend: `INSTEAD OF UPDATE, DELETE`-Trigger mit `THROW`, in der Migration als `EXEC(N'CREATE TRIGGER …')` (kein `GO`). Der Trigger fängt `TRUNCATE` nicht (Probe) — zweite Linie ist ein Anwendungs-Login ohne `db_owner` (Empfehlung an den Betrieb). Eine Bewegung ist eine Zeile in `Spaltenwechsel`, kein zweites Aufgabenereignis. Bezugs-Ids ohne Fremdschlüssel, damit Ereignisse gelöschte Boards und Aufgaben überleben. Zustand trägt Audit-Spalten, ist aber nicht Quelle der Berichte.

Erster Test: Integrationstest gegen SQL Server: `Anhaengen(board.angelegt)` in einer Transaktion → eine Zeile; dieselbe Transaktion zurückgerollt → keine; `UPDATE` und `DELETE` → Fehler 50001; aufzeichnender Verteiler sieht die Zeile bereits beim Aufruf. Ersetzte Provider: Uhr, Verteiler.

**Verweise in Ereigniswerten** ([ADR-0049](../ADRs/0049-verweise-per-primaerschluessel-zustaendige-per-person-id-anwendung-mit-surrogat-id-ereignisse-neu-per-id-altform-bleibt-schemaregel-als-architekturtest.md)): ein Bezug steht in der Spalte, wo die Zeile eine hat (`BoardId`, `AufgabeId`, `BetroffenerBenutzerId`); sonst als Feld mit `Id`/`Ids` im Namen — nie Kürzel, Slug oder Schlüssel. Neue Werte: `aufgabe.angelegt` `{titel, zustaendigeIds, boardId, spalteId}`, `board.angelegt` `{titel}`, `benutzer.angelegt` `{}`, `recht.*` `{benutzerId, stufe}`. Altformen bleiben unverändert (Trigger) und jeder künftige Leser kennt sie: `zustaendige: [Kürzel]`, `slug`, `kuerzel`. Heute liest kein Produktivcode diese Inhalte; der Vertrag gilt ab I0113 und dem Board-Verlauf. Durchsetzung: Abtasttest über alle Schreibstellen (kein Schlüssel `kuerzel`, `slug`, `zustaendige` in neuen Werten).
