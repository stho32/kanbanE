---
id: A00124
name: Spaltenkopf-Menü und Spalte archivieren
code: wwwroot/spalten-menue.js
ebene: Komponente
eltern: A00030
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/board-sicht.js
  - Source/KanbanE.Web/wwwroot/aufgabe-neu.js
  - Source/KanbanE.BL/Boards/Bewegen/KarteBewegen.cs
verwandt:
  - A00015
  - A00033
  - A00055
  - A00080
  - A00116
  - A00123
  - A00127
  - A00128
domaene: []
---

# Spaltenkopf-Menü und Spalte archivieren

## Verantwortung

Das Menü am Kopf einer Spalte bietet je nach Recht und Zustand „Karte hinzufügen“, „Alle n Karten archivieren“, „Spalte nach links/rechts“ und „Spalten einrichten“; der Serverteil archiviert alle Karten einer Spalte in einer Transaktion und nimmt den Lauf auf Wunsch zurück.

## Schnittstellen

- eingehend (Oberfläche): Knopf im Spaltenkopf neben „+“ → `menue.oeffne` ([A00123](A00123-menue-baustein.md)) mit den Einträgen der reinen Funktion `spaltenMenueEintraege(recht, spalte, position, anzahlSpalten)`; Eintragsmatrix in ADR-0075 Entscheidung 2
- eingehend (Server): `POST /api/boards/{slug}/spalten/{id}/archivierung` mit `{ "erwartet": n }` → `200 { archiviert, lauf, aufAnderenBoards }`, `409 spalte.geaendert`, `400 sammel.zu-gross`/Eingabe, 401, 403 `anmeldung.sitzung-erforderlich`/`recht.fehlt`, 404; `DELETE /api/boards/{slug}/spalten/{id}/archivierung/{lauf}` ohne Körper → `200 { zurueckgeholt, unveraendert }`, 404; nur Administrator oder Superadmin, nur Sitzung
- ausgehend: `aufgabeNeu.oeffne(spalteId)` ([A00033](A00033-neue-aufgabe-dialog.md)); Adresse der Seite „Einrichten · Spalten“ (I0075); `spalte nach links/rechts` über `PUT /api/boards/{slug}/spalten/{id}/stelle` mit dem Zielindex aus dem frischen Stand der Sicht ([A00127](A00127-spalten-einrichten.md), [ADR-0078](../ADRs/0078-spalten-einrichten-ein-weg-je-handlung-id-bleibt-dichte-position-entfernen-nur-ohne-plaetze-obergrenze-50-nur-administrator-mit-sitzung.md)), „Spalten einrichten“ öffnet die Seite [A00128](A00128-spalten-seite-der-oberflaeche.md); Hinweis `role="status"` mit „Rückgängig“ (Muster `archiv.js`, kein Zeitablauf); nach Antwort und bei `spalte.archiviert`/`spalte.zurueckgeholt` die Spalte neu lesen (jüngste Lesung gewinnt)
- ausgehend (Server): Boardzeile sperren (`UPDLOCK, ROWLOCK`), `AufgabenArchivieren` aus dem Aufgaben-Topic (I0111; Ereignis `aufgabe.archiviert` je Aufgabe), `BoardEreignis` `spalte.archiviert`/`spalte.zurueckgeholt` (Spalte, Zahl, Lauf), nach dem Commit `IEreignisverteiler.MeldenAsync` ([A00080](A00080-ereignisverteiler.md)); Zeit über den Zeit-Provider

## Abhaengigkeiten

- [A00030 Board-Sicht der Oberfläche](A00030-board-sicht-der-oberflaeche.md), [A00123 Menü-Baustein](A00123-menue-baustein.md), [A00015 Rechte](A00015-rechte.md), [A00055 Karte bewegen](A00055-karte-bewegen.md) (Sperrreihenfolge), [A00026 Ereignisse](A00026-ereignisse.md)
- **I0243** (Verschieben und Einrichten): Ziele sind seit #75 auf `main` (`PUT …/stelle`, Seite `#/board/<slug>/spalten`), Ausführung in der Ergänzung #271 der ADR-0075
- **I0111** (Zustand „Aufgabe archiviert“, Lauf-Kennung, Platz bleibt erhalten) — fehlt heute (I0075 ist mit #75 auf `main`)

## Entscheidungen

- [ADR-0075](../ADRs/0075-kontextmenue-des-spaltenkopfs-ein-menue-baustein-fuer-alle-menues-ausgeblendet-nach-recht-deaktiviert-nach-zustand-spalte-archivieren-als-ein-weg-mit-erwartungszahl-rueckgaengig-per-lauf-kennung.md) — Vorgeschlagen, 2026-12-11

## Offene Fragen

- Sieben Fragen an den PO mit Empfehlung in ADR-0075 (Recht, Rückfrage, andere Boards, Grenze, Rückgängig nach Neuladen, links/rechts, Abschlusswechsel beim Verschieben).
- Artboard D0007: Menü des Administrators mit fünf Einträgen, Rand-Zustände mit Grund, „Eine Änderung läuft“, Hinweis „Abschlussspalte ist jetzt …“, 360 px (gestalter, vor dem Bau von I0243).
- Sperrzeit der Boardzeile bei 10 000 Karten: Messung vor Annahme der Grenze (ADR-0075 Entscheidung 4).
- Glossar „archiviert (Aufgabe)“ gegen „archiviert (Board)“ und „Archiv“ der Vision: fachspezialist.

## Notizen / Quellen

**Ist** (`main` 267e4f2e): Spaltenkopf mit Name, Zahl und „+“ (`board.recht !== "eingeladen"`), kein Menü; Aufgaben haben keinen Archivzustand, nur das Board (A00116). **Soll**: Baustein A00123 und diese Komponente in drei Teilen — Menü mit „Karte hinzufügen“ (baubar heute), Archivieren mit Rückgängig (nach I0111), Verschieben und Einrichten (nach I0075).

Erster Test (Integration gegen SQL Server): Board mit Spalte „Erledigt“ und 4 Aufgaben, `mi` Administratorin, `tk` bearbeiten, `jb` eingeladen. `mi` archiviert mit `erwartet` 4 → 200, 4 Aufgaben archiviert, 4 `aufgabe.archiviert`, 1 `spalte.archiviert`, Strom nach dem Commit; `tk` und `jb` → 403, ein Key → 403, unbekannte Spalte eines anderen Boards → 404; `erwartet` 3 → 409 ohne Änderung; Rückgängig mit dem Lauf → 4 zurück auf denselben Plätzen. Ersetzt: Uhr, aufzeichnender Verteiler. Menütest im Browser (Treiber in-process): Einträge je Stufe, „Karte hinzufügen“ öffnet den Dialog mit der Spalte vorgegeben, Hinweis „4 Karten archiviert“ mit „Rückgängig“, Fokus am Knopf der Spalte.

Betrieb: keine Konfiguration; Fehlerpfade: 401 → Anmeldeseite, 403 → Meldung „Dazu fehlt das Recht“ und Sicht neu lesen, 404 → „Board nicht mehr sichtbar“, 409 → Meldung mit neuer Zahl und Neulesen, 400 `sammel.zu-gross` → Meldung, 5xx und Netz → Meldung mit „Erneut versuchen“ (Wiederholen nach verlorener Antwort ergibt 409, nie doppelt); Protokoll `spalte.archiviert boardId spalteId anzahl lauf dauerMs` und `spalte.archivieren-abgewiesen grund=…`, nie Titel; Body-Grenze 1 KiB vor dem Puffern (413 `anfrage.zu-gross`), Grenzprobe Content-Length und chunked.

**Ergänzung #271 (I0243)**: Eintragsmatrix für „Spalte nach links/rechts“ und „Spalten einrichten“ (Administrator und Superadmin, an den Rändern deaktiviert mit „Schon die erste Spalte“ bzw. „Schon die letzte Spalte“, „Eine Änderung läuft“ während der Anfrage), Zielindex aus der Sicht beim Klick, Fehlerpfade (401, 403, 404, Netz), Hinweis beim Wechsel der Abschlussspalte und die Fokusregel stehen in der Ergänzung der ADR-0075. **Ist-Lücke**: `liesSpaltenstrukturNach` (`board-sicht.js`) ersetzt alle Bahnen und schließt das Menü ohne Fokusrückgabe; der Fokus des Menüknopfs der verschobenen Spalte muss dort gemerkt und wiederhergestellt werden (Bahn-weise gibt es das schon in `merkeFokusInDerBahn`). Erster Test: reine Funktion `spaltenMenueEintraege` je Stufe und Position, dann Browser „In Arbeit nach links“ mit Fokus am Menüknopf und Ansage „In Arbeit an Stelle 1 von 3“. Keine Angriffsmatrix: kein neuer Server-Weg.
