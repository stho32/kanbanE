---
id: A00135
name: Anwendungen des Boards
code: KanbanE.BL/Boards/Anwendungen
ebene: Komponente
eltern: A00024
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Anwendungsregister/AnwendungRepository.cs
  - Source/KanbanE.BL/Boardkopie/Boardteile.cs
  - Source/KanbanE.Web/Boards/Boardsichtantwort.cs
verwandt:
  - A00015
  - A00026
  - A00089
  - A00113
  - A00127
  - A00136
domaene:
  - D00008
blackbox: "Board und Kürzel rein, Zustand der Bindungen (Liste aus Kürzel und Name) heraus; lesend für jeden, der das Board sieht, dieselbe Liste."
---

# Anwendungen des Boards

## Verantwortung

Der Baustein hält je Board die Menge der gebundenen Anwendungen (Verweis per `Anwendung.Id`), bindet und löst eine Anwendung je Handlung und ist mit `Anwendungsbindungen.LiesAsync(boardId)` die eine Stelle, die sagt, woran ein Board gebunden ist; kein Board ist ohne Zeile gebunden.

## Schnittstellen

- eingehend (je Handlung ein Einstieg über dem `Boardeinstellungszugang`, [A00127](A00127-spalten-einrichten.md)): `AnwendungBinden`, `AnwendungLoesen` aus `PUT|DELETE /api/boards/{slug}/anwendungen/{kuerzel}` ([A00003](A00003-host-und-api.md)); Ausgänge `Gebunden | Geloest | Unveraendert | AnwendungUnbekannt | KeinRecht | BoardUnbekannt | OhneSitzung`; nur Sitzung, nur Administrator oder Superadmin, kein Körper; Fehler und Folge nach [ADR-0083](../ADRs/0083-anwendungen-binden-bindungstabelle-je-board-und-anwendung-ueber-die-id-ein-weg-je-bindung-nur-administrator-mit-sitzung-kopf-der-sicht-nennt-kuerzel-und-name-entfernen-zaehlt-aktive-und-archivierte-boards.md) Entscheidung 3
- eingehend (lesend): `Anwendungsbindungen.LiesAsync(boardId)` → Liste (`kuerzel`, `name`, nach Kürzel) in einer Anweisung mit Join auf `dbo.Anwendung`; Host fügt sie in `Boardsichtantwort` ein ([A00028](A00028-board-ansehen.md))
- ausgehend: `dbo.BoardAnwendung (BoardId, AnwendungId, GebundenAm, GebundenVonBenutzerId)` über [A00005](A00005-datenzugriff.md), Schreiber nur dieses Topic; Fremdschlüssel auf `dbo.Anwendung.Id` ohne Kaskade; Sperrfolge Boardzeile → Primärschlüssel der Anwendung (`UPDLOCK, HOLDLOCK`) → Bindungszeile; Recht über `Rechte.Darf(…, Administrator)` ([A00015](A00015-rechte.md)); Ereignisse `board.anwendung-gebunden|-geloest` per Id ([A00026](A00026-ereignisse.md)) und Weckruf ([A00080](A00080-ereignisverteiler.md), Rahmen ohne Inhalt)
- ausgehend (Duplizieren, [A00113](A00113-board-duplizieren.md)): `BindungenKopierenAsync` — sperrt zuerst die Anwendungen der Vorlage, dann eine `INSERT … SELECT`-Anweisung
- eingehend aus dem Register ([A00089](A00089-anwendungsregister.md)): das Entfernen einer Anwendung zählt `dbo.BoardAnwendung` (aktive und archivierte Boards getrennt, Join auf `dbo.Board` ohne Sperrhinweis), löscht Bindungen gelöschter Boards mit und meldet sonst 409 `anwendung.gebunden`

## Abhaengigkeiten

- [A00024 Boards](A00024-boards.md), [A00089 Anwendungsregister](A00089-anwendungsregister.md) (nur lesend: Id des Kürzels, Name), [A00015 Rechte](A00015-rechte.md), [A00026 Ereignisse](A00026-ereignisse.md), [A00113 Board duplizieren](A00113-board-duplizieren.md) (ruft den Kopierschritt, nie umgekehrt)
- Ring-Vorsicht ([ADR-0054](../ADRs/0054-zyklenfreiheit-in-allen-topics-herkunft-im-lesen-als-eigener-lesewert-verweise-nur-ueber-typen-auf-oberster-ebene-vor-adr-0053.md)): das Register nutzt keinen Boardtyp, nur eine SQL-Anweisung auf die Bindungstabelle (wie bei `AufgabeHerkunft`); zeigt R6 einen Ring, wird der Zugang am Host eingespeist

## Entscheidungen

- [ADR-0083: Anwendungen binden](../ADRs/0083-anwendungen-binden-bindungstabelle-je-board-und-anwendung-ueber-die-id-ein-weg-je-bindung-nur-administrator-mit-sitzung-kopf-der-sicht-nennt-kuerzel-und-name-entfernen-zaehlt-aktive-und-archivierte-boards.md) — Akzeptiert, 2026-12-12

## Offene Fragen

- Zwei Fragen an den PO mit Empfehlung in ADR-0083: mehrere Anwendungen je Board (ja), archivierte Boards halten die Anwendung fest (ja).
- Erster Test am Bau: Binden, Entfernen der Anwendung und Duplizieren in beiden Haken-Reihenfolgen, 0 verwaiste Bindungen, 0 Verklemmungen; Mutant ohne `UPDLOCK` am Primärschlüssel beim Binder.

## Notizen / Quellen

**Ist** (`main`): keine Bindung; Register und Herkunft bestehen, `AnwendungRepository` zählt Herkünfte nach dem Muster, dem die Bindung folgt. **Soll**: Migration mit einer Tabelle, kein Rückfüllen (Boards sind ungebunden). **Erster Test** (Integration gegen SQL Server): Register `kd`, `gw`; `mi` (Administrator) bindet „Entwicklung“ an `kd` → `200`, Liste `kd: kanbanD`, eine Zeile `board.anwendung-gebunden` mit Id, ein Weckruf; zweites `PUT` → `200`, nichts geschrieben; `PUT …/xx` (nicht registriert) → `400 bindung.anwendung-unbekannt`; ein ungebundenes Board bei einem Register mit einer Anwendung → Liste leer; Kürzel `kd` → `kx` (I0201) → Zeilen unverändert, Kopf nennt `kx`; `DELETE /api/anwendungen/kx` → `409 anwendung.gebunden` (`boards: 1`); Superadmin löst über `DELETE` die Bindung, danach `204`; Bearbeiter → `403 recht.fehlt`, Key → `403 anmeldung.sitzung-erforderlich`, nicht sichtbar → `404`; Kopie von „Entwicklung“ trägt `kd`. Mutanten: Bindung als Kürzeltext, Kopie ohne Bindungen, Zählen ohne archivierte Boards, Binder ohne Sperre der Anwendung, `.AuchMitKey()` am Weg. **Betrieb**: kein Start, keine Konfiguration; Fehlerpfad sind die Codes und Protokollzeilen `board.bindung` ohne Name ([X00001](Aspekte/X00001-logging-und-diagnose.md)). **Prüfpunkte für den security-reviewer**: neuer Schreibweg mit Recht (Angriffsmatrix: Key, Eingeladener, Bearbeiter, nicht sichtbares, archiviertes, gelöschtes Board, Kürzel in Pfad-Randformen, Superadmin fremdes Board, Wettlauf Binden gegen Entfernen und gegen Duplizieren, Chip-Text mit Markup im Namen).
