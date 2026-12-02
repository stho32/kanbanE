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
- später (je eigene Karte, gleiche Version und Meldung): Elementwege Zuständige (I0106), Herkunft (I0108), Signale (I0110)

## Abhaengigkeiten

- [A00031 Aufgaben](A00031-aufgaben.md) (Eltern), [A00026 Ereignisse](A00026-ereignisse.md), [A00080 Ereignisverteiler](A00080-ereignisverteiler.md), [A00015 Rechte](A00015-rechte.md), [A00088 Klassen-Vorgabe](A00088-klassen-vorgabe.md)

## Entscheidungen

- [ADR-0048: Aufgabenfenster](../ADRs/0048-aufgabenfenster-dialog-ueber-dem-board-eine-leseantwort-je-aufgabe-patch-mit-freiwilliger-version-verweise-per-primaerschluessel-und-meldung-je-board.md) — Akzeptiert, 2026-12-02 (Entscheidungen 3–8)

## Offene Fragen

- Reicht `bearbeiten` auf einem Board der Aufgabe, oder braucht es alle? Empfehlung: eines; entscheidet der product-owner (ADR-0048, Offene Frage 1).

## Notizen / Quellen

Reihenfolge in der Transaktion: Aufgabe mit `UPDLOCK` lesen (Version, Boards über `Platz`) → Rechte → Formregeln und Klassenfrage → nur geänderte Felder schreiben, `Version + 1`, `GeaendertAm`/`GeaendertVonBenutzerId` → je geändertem Feld eine Historienzeile (Werte mit Primärschlüsseln, Beschreibung nur neu) → Commit → Meldungen. Ein unverändert mitgeschickter Wert wird nicht geprüft und schreibt nichts; ist nichts geändert: `Unveraendert`, keine Version, keine Meldung. Formregeln: ADR-0048, Festlegung 3; Beschreibung 20 000 Codepunkte (`CHECK (DATALENGTH(Text) <= 80000)`).

Erster Test (Integration gegen SQL Server, Uhr und Verteiler ersetzt): `mi` ändert den Titel von #1 mit `version: 1` → `Geaendert`, Version 2, eine Zeile `aufgabe.titel` mit alt und neu und `PersonId` von `mi`; derselbe Aufruf erneut mit `version: 1` → `Veraltet`, nichts geschrieben; Titel unverändert mit `version: 2` → `Unveraendert`, keine Zeile; liegt #1 auf zwei Boards, sieht der aufzeichnende Verteiler genau zwei Meldungen, erst nach dem Commit; ein Haken, der nach der Historienzeile wirft → keine Änderung, keine Meldung (Positivkontrolle ohne Haken). Zwei PATCH mit derselben Version nacheinander (deterministisch, ohne Threads) → ein `Geaendert`, ein `Veraltet`.

Betrieb: keine Konfiguration (Grenzen als benannte Konstanten); Protokoll `aufgabe.geaendert aufgabeId felder version` bzw. `aufgabe.abgewiesen grund`, nie Titel, Labels oder Text — nur Längen (Leitplanke 11).
