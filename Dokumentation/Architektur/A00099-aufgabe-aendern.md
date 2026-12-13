---
id: A00099
name: Aufgabe ändern
code: KanbanE.BL/Aufgaben/Aendern
ebene: Komponente
eltern: A00031
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Aufgaben/Aendern/
  - Source/KanbanE.Web/Aufgaben/
verwandt:
  - A00026
  - A00080
  - A00088
  - A00098
domaene: []
---

# Aufgabe ändern

## Verantwortung

Der Baustein ändert die eigenen Felder einer Aufgabe in einer Transaktion gegen ihre Version.

## Schnittstellen

- eingehend: `AufgabeAendern.AusfuehrenAsync(AngemeldeterBenutzer, guid, Aenderungsanfrage{Titel?, Beschreibung?, Klasse?, Labels?, Faellig?, Version?}, ct)` → `Geaendert(Aufgabenbild) | Unveraendert(Aufgabenbild) | Ungueltig(Grund) | KlasseUnbekannt | NichtGefunden | OhneBearbeitungsrecht | Veraltet` aus `PATCH /api/aufgaben/{guid}` (dünner Adapter, Körper höchstens 256 KiB vor dem Puffern)
- ausgehend: `UPDATE dbo.Aufgabe … WHERE Id = @id AND (@v IS NULL OR Version = @v)` samt `AufgabeBeschreibung`, `AufgabeLabel` über das Repository des Topics [A00031](A00031-aufgaben.md) (einziger Schreiber dieser Tabellen)
- ausgehend: Frage an [A00088](A00088-klassen-vorgabe.md): „welche `KlasseId` hat dieser Schlüssel, und führt ein Board der Aufgabe ihn?“ — nie deren Tabellen
- ausgehend: je geändertem Feld `EreignisRepository.AufgabeGeaendertAnhaengenAsync(tx, …)` an [A00026](A00026-ereignisse.md); nach dem Commit je Board der Aufgabe `IEreignisverteiler.MeldenAsync(aufgabe.geaendert)` an [A00080](A00080-ereignisverteiler.md)
- ausgehend: Rechte über [A00015](A00015-rechte.md): `bearbeiten` auf mindestens einem Board der Aufgabe (ADR-0048, Entscheidung 8, Frage an den product-owner offen)
- eingehend (I0106, Soll): `AufgabeZustaendigeAendern.AusfuehrenAsync(AngemeldeterBenutzer, Aufgabenkennung, string kuerzel, Zustaendigenrichtung{Setzen|Entfernen}, ct)` → `ZustaendigeGeaendert(Aufgabenbild) | ZustaendigeUnveraendert(Aufgabenbild) | KuerzelUngueltig | PersonUnbekannt | PersonStillgelegt | ZuVieleZustaendige | NichtGefunden | OhneBearbeitungsrecht` aus `PUT` und `DELETE /api/aufgaben/{guid}/zustaendige/{kuerzel}` (Elementweg nach dem Muster der Signale, Pfad `Aufgabensignalendpunkt`; kein Körper, nur mit Sitzung); Codes `400 zustaendige.ungueltig` (Kürzelform), `zustaendige.unbekannt`, `zustaendige.stillgelegt` (nur beim Setzen einer noch nicht getragenen Person), `zustaendige.zu-viele` (21. Person, Wortlaut „Höchstens 20 Kürzel.“), `403 recht.fehlt`, `404 aufgabe.nicht-gefunden`, `408`, `413`; Antwort `200` mit der Leseantwort ([A00098](A00098-aufgabe-lesen.md))
- ausgehend (I0106, Soll): Kürzel → `PersonId` über das Topic Personen ([A00052](A00052-personen.md), `LoeseKuerzelAufAsync`, dieselbe Auflösung wie beim Anlegen) innerhalb der Transaktion; `AufgabenRepository` (einziger Schreiber von `AufgabeZustaendige`) fügt ein bzw. löscht; Historie `aufgabe.zustaendige` mit `{personId}` im neuen (Setzen) bzw. alten Wert (Entfernen), `PersonId` der Handelnden aus dem Benutzer
- Commit-Verweise (I0122) sind **keine** Elementwege dieses Bausteins, sondern eine eigene Ressource ohne Versionssprung: [A00147](A00147-aufgabe-commit-verweise.md), ADR-0092
- später (je eigene Karte, gleiche Version und Meldung): Signale (I0110) und Herkunft (I0108) — im Code gebaut (`Aufgaben/Aufgabensignale`, `Aufgaben/Aufgabenherkunft`), im Modell noch ohne eigene Bausteine

## Abhaengigkeiten

- [A00031 Aufgaben](A00031-aufgaben.md) (Eltern), [A00026 Ereignisse](A00026-ereignisse.md), [A00080 Ereignisverteiler](A00080-ereignisverteiler.md), [A00015 Rechte](A00015-rechte.md), [A00088 Klassen-Vorgabe](A00088-klassen-vorgabe.md)

## Entscheidungen

- [ADR-0048: Aufgabenfenster](../ADRs/0048-aufgabenfenster-dialog-ueber-dem-board-eine-leseantwort-je-aufgabe-patch-mit-freiwilliger-version-verweise-per-primaerschluessel-und-meldung-je-board.md) — Akzeptiert, 2026-12-02 (Entscheidungen 3–8)
- [ADR-0049: Verweise per Primärschlüssel](../ADRs/0049-verweise-per-primaerschluessel-zustaendige-per-person-id-anwendung-mit-surrogat-id-ereignisse-neu-per-id-altform-bleibt-schemaregel-als-architekturtest.md) — Akzeptiert, 2026-12-02 (Festlegungen 2, 3, 5: Zuständige per `PersonId`, API bei Kürzeln)

## Offene Fragen

- Reicht `bearbeiten` auf einem Board der Aufgabe, oder braucht es alle? Empfehlung: eines; entscheidet der product-owner (ADR-0048, Offene Frage 1).

## Notizen / Quellen

Reihenfolge in der Transaktion: Aufgabe mit `UPDLOCK` lesen (Version, Boards über `Platz`) → Rechte → Formregeln und Klassenfrage → nur geänderte Felder schreiben, `Version + 1`, `GeaendertAm`/`GeaendertVonBenutzerId` → je geändertem Feld eine Historienzeile (Werte mit Primärschlüsseln, Beschreibung nur neu) → Commit → Meldungen. Ein unverändert mitgeschickter Wert wird nicht geprüft und schreibt nichts; ist nichts geändert: `Unveraendert`, keine Version, keine Meldung. Formregeln: ADR-0048, Festlegung 3; Beschreibung 20 000 Codepunkte (`CHECK (DATALENGTH(Text) <= 80000)`).

Erster Test (Integration gegen SQL Server, Uhr und Verteiler ersetzt): `mi` ändert den Titel von #1 mit `version: 1` → `Geaendert`, Version 2, eine Zeile `aufgabe.titel` mit alt und neu und `PersonId` von `mi`; derselbe Aufruf erneut mit `version: 1` → `Veraltet`, nichts geschrieben; Titel unverändert mit `version: 2` → `Unveraendert`, keine Zeile; liegt #1 auf zwei Boards, sieht der aufzeichnende Verteiler genau zwei Meldungen, erst nach dem Commit; ein Haken, der nach der Historienzeile wirft → keine Änderung, keine Meldung (Positivkontrolle ohne Haken). Zwei PATCH mit derselben Version nacheinander (deterministisch, ohne Threads) → ein `Geaendert`, ein `Veraltet`.

Betrieb: keine Konfiguration (Grenzen als benannte Konstanten); Protokoll `aufgabe.geaendert aufgabeId felder version` bzw. `aufgabe.abgewiesen grund`, nie Titel, Labels oder Text — nur Längen (Leitplanke 11).

**Zuständige setzen (I0106, Soll)**: kein neuer Baustein, ein dritter Elementweg im Topic Aufgaben; keine eigene ADR, weil die Wahl in [ADR-0048](../ADRs/0048-aufgabenfenster-dialog-ueber-dem-board-eine-leseantwort-je-aufgabe-patch-mit-freiwilliger-version-verweise-per-primaerschluessel-und-meldung-je-board.md) (Entscheidung 3-A: Mengen mit mehreren unabhängigen Schreibern über Elementwege; Festlegung 4: Version; Entscheidung 8-A, vom product-owner endgültig bestätigt am 2026-12-02: Recht) und [ADR-0049](../ADRs/0049-verweise-per-primaerschluessel-zustaendige-per-person-id-anwendung-mit-surrogat-id-ereignisse-neu-per-id-altform-bleibt-schemaregel-als-architekturtest.md) (Festlegung 2: API bei Kürzeln, Speicher und Ereignis per `PersonId`) schon getroffen ist. Reihenfolge in der Transaktion (wie I0110): Kürzelform vor Körper vor Datenbank → Aufgabe mit `UPDLOCK` → sichtbar (sonst 404, byte-gleich) → Recht (403) → Person auflösen (unbekannt 400) → Setzen: schon getragen ⇒ `Unveraendert` (auch bei inzwischen stillgelegter Person; ein Altbestand bleibt immer entfernbar), sonst stillgelegt ⇒ 400, sonst 20er-Grenze unter der Sperre ⇒ 400, sonst einfügen; Entfernen: nicht getragen ⇒ `Unveraendert`, sonst löschen (auch die letzte Person; eine Aufgabe darf ohne Zuständige sein, ADR-0016) → bei Änderung `Version + 1`, `GeaendertAm`/`GeaendertVon`, Historienzeile, Commit, je Board einmal `aufgabe.geaendert`. Wiederholbar (zweimal PUT ⇒ zweite Antwort `Unveraendert`, keine Version, keine Meldung); kein `version` im Weg (Elementwege kennen kein Lesen-Ändern-Schreiben-Rennen). Rechte: `bearbeiten` auf einem Board der Aufgabe oder Superadmin (`Bearbeitungsrecht`); wählbar ist jede nicht stillgelegte Person der Instanz, Mensch mit oder ohne Benutzer und Agent — kein Recht an der Person nötig (Personen sind instanzweit, ADR-0044). Das Kürzel im Pfad ist das heutige; ein durch #202 abgelöstes Kürzel ist `zustaendige.unbekannt` (nicht umgeleitet, wie `X-KanbanE-Wer`, ADR-0049 Folgen), die Oberfläche liest dann nach. Mit Key erst mit I0031 (wie alle Wege dieses Topics).

Erster Test (Integration gegen SQL Server, Uhr und Verteiler ersetzt): `mi` mit `bearbeiten` setzt `kd` an #1 (nur `mi` zuständig) → `ZustaendigeGeaendert`, Version 2, `AufgabeZustaendige` mit zwei `PersonId`, eine Zeile `aufgabe.zustaendige` mit `personId` von `kd` im neuen Wert und `PersonId` von `mi` als Handelnde, der Verteiler sieht je Board eine Meldung erst nach dem Commit; zweimal Setzen ⇒ `ZustaendigeUnveraendert` ohne neue Zeile; stillgelegte Person setzen ⇒ `PersonStillgelegt`, nichts geschrieben; 20 Zuständige, die 21. ⇒ `ZuVieleZustaendige` (Kontrollpaar: 20. geht); Entfernen einer stillgelegten Zuständigen ⇒ geht; ohne Recht ⇒ `OhneBearbeitungsrecht` ohne Schreibversuch; ein Haken nach der Historienzeile, der wirft ⇒ nichts geändert (Positivkontrolle ohne Haken); zwei Setzen derselben 20. Stelle durch zwei Personen nacheinander über die Sperre (deterministisch) ⇒ eines gewinnt, die Zahl bleibt 20.

Leistung bei 300 Personen: der Weg kennt nie die Personenliste; ein Aufruf löst genau ein Kürzel auf (`UQ_Person_Kuerzel`) und zählt höchstens 20 Zeilen; die Auswahl im Fenster nutzt `GET /api/personen-suche` (höchstens 20 Treffer, nur nicht stillgelegte, [A00052](A00052-personen.md)).
