---
id: A00109
name: Boardübergreifende Nummernkreise
code: KanbanE.BL/Boards/Nummernkreiszuordnung
ebene: Komponente
eltern: A00024
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Boards/Nummernkreiszuordnung/
  - Source/KanbanE.BL/Nummernkreise/
  - Source/KanbanE.Web/Nummernkreise/
verwandt:
  - A00025
  - A00021
  - A00053
  - A00089
domaene:
  - D00005
  - D00008
---

# Boardübergreifende Nummernkreise

## Verantwortung

Das Zuordnen eines Boards zu einem globalen Nummernkreis (Superadmin) samt Liste der Kreise und ihrer Boards. Der Kreis selbst (Zählerzeile, Präfix) gehört [A00025](A00025-nummernkreise.md); die Zuordnung ist ein Attribut des Boards (`Board.StandardNummernkreisId`) und gehört deshalb `Boards`.

## Schnittstellen

- eingehend: `NummernkreisAnlegen` (`POST /api/nummernkreise`), `NummernkreiseLesen` (`GET /api/nummernkreise`), `PraefixPruefen` (`PUT /api/nummernkreise/{praefix}`: nur Abweisung) und `BoardNummernkreisSetzen` (`PUT /api/boards/{slug}/nummernkreis`); je Operation ein Einstieg, Ausgänge `Angelegt | Gesetzt | KeinRecht | PraefixUngueltig | PraefixVergeben | PraefixUnveraenderlich | KreisUnbekannt | BoardUnbekannt` ([ADR-0061](0061-boarduebergreifende-nummernkreise-praefix-fest-und-nie-wieder-frei-board-zeigt-per-id-auf-den-kreis-umstellen-wirkt-nur-auf-neue-aufgaben-eine-zaehlerzeile-je-kreis-anzeige-nach-art-pflegen-nur-superadmin-mit-sitzung.md)); Recht `Instanzrecht.DarfNummernkreisePflegen(benutzer)` (rein, `IstSuperadmin`) und Sitzung ([A00021](A00021-benutzer.md))
- ausgehend: `Nummernkreise.GlobalenAnlegen(tx, praefix)` (schreibt `dbo.Nummernkreis`), `Nummernkreise.LiesGlobale`; `dbo.Board` über das Repository des Topics `Boards`; `Ereignisse.Anhaengen(tx, "board.nummernkreis-gesetzt", …)` ([A00026](A00026-ereignisse.md)); Zeit über `TimeProvider`
- Lesen im Topic `Nummernkreise` (Anzeige): `Nummernantwort` trägt `Art`; `Anlageort`, `Kartennummer`, `AngelegteAufgabe` und `LiesKopf` führen `Art` mit

## Abhaengigkeiten

- [A00025 Nummernkreise](A00025-nummernkreise.md), [A00024 Boards](A00024-boards.md), [A00015 Rechte](A00015-rechte.md), [A00026 Ereignisse](A00026-ereignisse.md), [A00005 Datenzugriff](A00005-datenzugriff.md)
- Richtung nur `Boards` → `Nummernkreise`; `Nummernkreise` kennt keine Boards (Architekturtest, [ADR-0054](../ADRs/0054-zyklenfreiheit-in-allen-topics-herkunft-im-lesen-als-eigener-lesewert-verweise-nur-ueber-typen-auf-oberster-ebene-vor-adr-0053.md))

## Entscheidungen

- [ADR-0061](0061-boarduebergreifende-nummernkreise-praefix-fest-und-nie-wieder-frei-board-zeigt-per-id-auf-den-kreis-umstellen-wirkt-nur-auf-neue-aufgaben-eine-zaehlerzeile-je-kreis-anzeige-nach-art-pflegen-nur-superadmin-mit-sitzung.md) — Akzeptiert, 2026-12-08

**Recht und Reihenfolge** (Abgleich mit der Angriffsmatrix 2026-12-08): `Instanzrecht.DarfNummernkreisePflegen` ist das Prädikat `IstSuperadmin ∧ Zugang = Sitzung`, zusätzlich fehlt `.AuchMitKey()`; ein Architekturtest sichert beides. Abweisung je Weg: Recht → Typ (415) → Größe (413) → JSON-Form (400) → Präfix-Form (400) → Existenz (404) → Gleichheit/Vergeben (200/409).

## Offene Fragen

- Fragen 1–5 des ADR (Präfixform, Rückweg auf eigenen Kreis, Entfernen, Sammelzuordnung, Boardadministrator) — Empfehlungen gelten bis zur Antwort des PO.

## Notizen / Quellen

**Ist** (main 6d770200): `Nummernkreis` (`Art` eigen|global, `UQ (Art, Kennung)`, `CK Letzte >= 0`), `Board.StandardNummernkreisId` `NOT NULL` mit FK, `UX_Aufgabe_Nummer`; ein Vergabeort; kein Weg für `global`; Anzeige immer `kreis#nummer`.
**Soll**: eine Migration (nächste freie Nummer): `CK_Nummernkreis_Praefix` (nur `Art = 'global'`, BIN2, `^[A-Z][A-Z0-9]{1,7}$`) und `TR_Nummernkreis_Kennung_Fest` (AFTER UPDATE, mengenbasiert, wirft nur bei echter Änderung von Art oder Kennung; Vergabe mit `OUTPUT … INTO` bleibt verträglich), `TR_Nummernkreis_Global_Bleibt` (AFTER DELETE für `Art = 'global'`, E5, vom PO bestätigt); Vergleich und Auflösung ordinal (BIN2, `DATALENGTH`), Auflösung nur unter `Art = 'global'`; Ereignisart `board.nummernkreis-gesetzt` in der Liste der bekannten Schreibstellen (Architekturtest `R4_Ereigniswerte…`); `Nummernantwort(art, kreis, nummer, anzeige)` additiv, OpenAPI-Beschreibung ([A00062](A00062-api-beschreibung.md)).

Erster Test (Einheit): `Praefix.Pruefe` — `NUM`, `A1`, `AB12CD34` gültig; `num`, `N`, `1AB`, `NUM-1`, `N#M`, 9 Zeichen, leer ungültig; `Nummernanzeige.Aus(global, "NUM", 2)` → `NUM-2`, `(eigen, "einkauf", 2)` → `einkauf#2`. Ersetzte Provider: Repository (Test-Implementierung), Uhr.
Integration gegen SQL Server und Akzeptanz: Durchsetzung des ADR (Mehr-Board-Zählertest, Umstellen ohne Folgen, Trigger, Rechte mit Key und `mi`). Betrieb: kein Start, keine Konfiguration; Fehlerpfad sind die Codes (`nummernkreis.*`) und Protokollzeilen `nummernkreis.angelegt`, `board.nummernkreis-gesetzt`; nie Titel oder Aufgabeninhalt im Protokoll.
Sicherheit: neue Grenze nur als Superadmin-Schreibweg (Sitzung, Key → 403) und Seitenkanal „Zählerlücken über Boards“ (Nutzer sehen Nummern, nie Inhalte): Prüfpunkte für den security-reviewer — Weg ohne Sitzung, Key, `mi`; Präfix als Fremdtext im `textContent`; Body-Grenze (413 chunked/Content-Length); nicht sichtbare Boards in der Liste.
Oberfläche: Abschnitt „Nummernkreise“ in D0004, Baustein nach dem Muster [A00089](A00089-anwendungsregister.md); Boardsuche [A00053](A00053-boardsuche.md) zum Zuordnen; Artboard-Bedarf siehe ADR, Entscheidung 8.
