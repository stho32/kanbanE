---
id: A00112
name: Board umbenennen
code: KanbanE.BL/Boards/Umbenennen
ebene: Komponente
eltern: A00024
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Boards/Umbenennen/
  - Source/KanbanE.BL/Boards/BoardRepository.cs
  - Source/KanbanE.Web/Boards/Boardtitelendpunkt.cs
verwandt:
  - A00015
  - A00026
  - A00053
  - A00054
  - A00080
  - A00081
  - A00109
domaene: []
---

# Board umbenennen

## Verantwortung

Der Baustein ändert den Titel eines Boards unter Recht und Sperre, hält die Änderung als Ereignis fest und meldet sie im Strom des Boards; Slug, Kreis und Nummern berührt er nie.

## Schnittstellen

- eingehend: `BoardUmbenennen.AusfuehrenAsync(benutzer, slug, rohtitel, ct)` → `Umbenannt | Unveraendert | TitelAbgewiesen | BoardUnbekannt | KeinRecht` aus `PUT /api/boards/{slug}/titel` `{titel}` → `200 {slug, titel}`; `404 board.nicht-gefunden`, `403 recht.fehlt`, `400 board.titel-leer | -zu-lang | -ohne-adresse | -ungueltig | anfrage.ungueltig`, `413`, `415`; nur Sitzung (kein `.AuchMitKey()`, [ADR-0065](../ADRs/0065-board-umbenennen-nur-der-titel-der-slug-bleibt-adresse-und-kennung-des-eigenen-kreises-titel-nicht-eindeutig-sperre-und-letzter-schreiber-gewinnt-ereignis-und-weckruf-ohne-titel-nur-administrator-mit-sitzung-put-an-titel.md) Entscheidung 6)
- ausgehend: `BoardRepository.TitelSetzenAsync(tx, boardId, titel, benutzerId, jetzt)` ([A00024](A00024-boards.md); die einzige Schreibstelle der Spalte `Titel`, `Slug` wird nie geschrieben); Sperre der Boardzeile `UPDLOCK, ROWLOCK` wie in [A00109](A00109-boarduebergreifende-nummernkreise.md)
- ausgehend: `Rechte.FindeSichtbaresAsync` und `Darf(…, Administrator)` ([A00015](A00015-rechte.md)); `Boardtitelpruefung.Pruefe` (dieselbe Regel wie beim Anlegen)
- ausgehend: `EreignisRepository.BoardUmbenanntAnhaengenAsync(tx, …)` ([A00026](A00026-ereignisse.md)): Art `board.umbenannt`, `AlterWert`/`NeuerWert` `{titel}`; nach dem Commit `IEreignisverteiler.MeldenAsync` ([A00080](A00080-ereignisverteiler.md)); der Strom ([A00081](A00081-ereignisstrom-endpunkt.md)) trägt den Rahmen ohne Titel
- Zeit über den Zeit-Provider

## Abhaengigkeiten

- [A00024 Boards](A00024-boards.md), [A00015 Rechte](A00015-rechte.md), [A00026 Ereignisse](A00026-ereignisse.md), [A00005 Datenzugriff](A00005-datenzugriff.md), [A00021 Benutzer](A00021-benutzer.md)

## Entscheidungen

- [ADR-0065: Board umbenennen](../ADRs/0065-board-umbenennen-nur-der-titel-der-slug-bleibt-adresse-und-kennung-des-eigenen-kreises-titel-nicht-eindeutig-sperre-und-letzter-schreiber-gewinnt-ereignis-und-weckruf-ohne-titel-nur-administrator-mit-sitzung-put-an-titel.md) — Akzeptiert, 2026-12-08

## Offene Fragen

- Slug später änderbar? Empfehlung nein (ADR-0065, Frage 1 an den PO).
- Neuer Titel ohne Buchstaben/Ziffern? Empfehlung: abgewiesen wie beim Anlegen (Frage 2).
- Gleicher Titel in zwei Boards? Empfehlung erlaubt (Frage 3).
- Agent mit Key? Empfehlung nein (Frage 4).

## Notizen / Quellen

**Ist** (main ee99c894): `Board.Titel` wird bei jedem Lesen frisch gelesen (Boardsicht, Umschalter-Liste, Suche, Nummernkreisliste, „weitere Boards“ im Aufgabenfenster); der Slug ist Adresse, Kennung des eigenen Kreises (`TR_Nummernkreis_Kennung_Fest`) und Strombezug. **Soll**: der Titel ist die einzige Spalte, die sich ändert (plus `GeaendertAm`, `GeaendertVonBenutzerId`).

Ablauf in einer Transaktion: Board sperren (404, wenn nicht sichtbar oder gelöscht), Stufe prüfen (403), Alttitel lesen, ordinal vergleichen (gleich → `Unveraendert`, nichts geschrieben), `UPDATE`, Ereignis, Commit, Weckruf. Letzter Schreiber gewinnt; die Historie ist eine Kette (`alt₂ = neu₁`). Recht vor Körper (Typ 415, Größe 413, Form 400, Titel 400).

Erster Test (Integration gegen SQL Server, Uhr und aufzeichnender Verteiler ersetzt): Board `entwicklung`/„Entwicklung“ mit Administrator `mi` und zwei Aufgaben (`entwicklung#1`, `#2`); `mi` setzt „ Bau “ → `Umbenannt`, Titel „Bau“, `GET /api/boards/entwicklung` nennt Slug `entwicklung` und Titel „Bau“, die Aufgaben tragen weiter `entwicklung#1`/`#2`, die Kennung des eigenen Kreises ist `entwicklung`, genau eine Zeile `board.umbenannt` mit alt „Entwicklung“ und neu „Bau“, ein Weckruf **nach** dem Commit ohne Titel; derselbe Titel noch einmal → `Unveraendert`, keine neue Zeile, kein Weckruf; Bearbeiter und Eingeladener → `KeinRecht`, fremdes Board → `BoardUnbekannt`; Key von `mi` → 403 `anmeldung.sitzung-erforderlich`; zwei gleichzeitige Umbenennungen „A“ und „B“ → zwei Zeilen als Kette, am Ende der zuletzt gesperrte Titel.

Betrieb: kein Start, keine Konfiguration; Fehlerpfad `500` mit Protokollzeile (nie der Titel), Abweisungen als `board.umbenennen-abgewiesen grund=…`, Erfolg `board.umbenannt boardId=…`. Oberfläche: Seite „Einrichten · Allgemein“ der Navigation von D0008 (Artboard fehlt, Bedarf im Bericht der Karte); offene Boardsicht lädt bei `board.umbenannt` nur den Titel nach (Kopfzeile, Seitentitel, Umschalter, höfliche Ansage), nicht die Karten.
