---
id: A00096
name: Rechte verwalten
code: KanbanE.BL/Boards/Rechte/Verwaltung
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Boards/Rechte/Verwaltung/
  - Source/KanbanE.Web/Boards/Rechteendpunkt.cs
verwandt:
  - A00015
  - A00026
  - A00081
  - A00092
  - A00097
  - A00003
domaene: []
---

# Rechte verwalten

## Verantwortung

Die Integrationen `RechteLesen`, `RechtSetzen` und `RechtEntziehen` lassen einen Administrator des Boards (und den Superadmin) Rechte auf diesem Board ansehen, vergeben, ändern und entziehen, und halten dabei die Regel „mindestens ein Administrator“ unter der Boardsperre ein; sie schreiben `BoardRecht` nur über [A00015 Rechte](A00015-rechte.md).

## Schnittstellen

- eingehend: `GET /api/boards/{slug}/rechte` → `RechteLesen.AusfuehrenAsync(aufrufer, slug, ct)` → `Liste(rechte) | BoardUnbekannt | KeinRecht`
- eingehend: `PUT /api/boards/{slug}/rechte/{kuerzel}` `{"stufe"}` → `RechtSetzen.AusfuehrenAsync(aufrufer, slug, kuerzel, rohangaben, ct)` → `Gesetzt(eintrag, vorher) | BoardUnbekannt | KeinRecht | Ungueltig(code) | ZielUnbekannt | Superadmin | LetzterAdministrator`; 200, 404, 403, 415, 413, 400, 404, 409 in der Reihenfolge der ADR
- eingehend: `DELETE /api/boards/{slug}/rechte/{kuerzel}` → `RechtEntziehen.AusfuehrenAsync(aufrufer, slug, kuerzel, ct)` → `Entzogen | NichtVorhanden | BoardUnbekannt | KeinRecht | ZielUnbekannt | LetzterAdministrator`; 204 für beide ersten Fälle
- alle drei Wege nur mit Sitzung (kein `.AuchMitKey()`, [ADR-0046](../ADRs/0046-rechte-vergeben-und-entziehen-ein-weg-je-berechtigtem-nur-mit-sitzung-letzter-administrator-unter-der-boardsperre-ereignisse-recht-und-strom-endet-sofort-eigenes-artboard-d0009.md))
- ausgehend: `RechteRepository` (Schreiben und Zählen auf `dbo.BoardRecht`, Spalte `StufeSeit`); `Benutzer.SperreAktivenNachKuerzel(tx, kuerzel)` und `Benutzer.LiesAnzeige(ids)` (Lesefragen des Eigners [A00021](A00021-benutzer.md), je mit der Transaktion des Aufrufers bzw. gebündelt); `Ereignisse.Anhaengen` mit `recht.gewaehrt`, `recht.geaendert`, `recht.entzogen` ([A00026](A00026-ereignisse.md)); `IEreignisverteiler.MeldenAsync` nach dem Commit
- Die Suche für das Einladen liegt in [A00092](A00092-benutzerverwaltung.md) (`GET /api/benutzer-suche`), nicht hier

## Abhaengigkeiten

- [A00015 Rechte](A00015-rechte.md), [A00021 Benutzer](A00021-benutzer.md), [A00026 Ereignisse](A00026-ereignisse.md), [A00005 Datenzugriff](A00005-datenzugriff.md)
- Richtung: `Boards` kennt `Benutzer`, nie umgekehrt; kein Topic kennt diese Integrationen

## Entscheidungen

- [ADR-0046: Rechte vergeben und entziehen](../ADRs/0046-rechte-vergeben-und-entziehen-ein-weg-je-berechtigtem-nur-mit-sitzung-letzter-administrator-unter-der-boardsperre-ereignisse-recht-und-strom-endet-sofort-eigenes-artboard-d0009.md) — Akzeptiert, 2026-12-02

## Offene Fragen

- Darf der Key eines Administrators Rechte lesen oder ändern — Empfehlung nein; Berechtigte ohne Administratorrecht sehen die Liste nicht — Empfehlung nein; Meldung im offenen Board des Entzogenen — Empfehlung ja (ADR-0046, „Fragen an den PO“).

## Notizen / Quellen

Ablauf von `RechtSetzen`: Vorprüfung ohne Sperre (Board sichtbar, Aufrufer Administrator, Körper) → Transaktion: `UPDLOCK` Ziel-Benutzer (nicht gelöscht) → `UPDLOCK` Board → Aufrufer erneut prüfen → Superadmin-Ziel abweisen → Zeile des Ziels lesen → bei Herabstufung oder Entzug einer Administrator-Zeile Zähler unter der Sperre → schreiben → ein Ereignis → Commit → melden. Gleiche Stufe oder fehlende Zeile: kein Schreiben, kein Ereignis. Körper höchstens 1 KiB (413 vor dem Puffern, auch chunked).

Erster Test (Integration gegen SQL Server, Interactor in-process, Uhr gestellt, aufzeichnender Verteiler): `mi` Administratorin von „Entwicklung“ gibt `jb` eingeladen, `tk` bearbeiten, `ab` administrator → drei Zeilen `BoardRecht` mit `StufeSeit`, drei Ereignisse `recht.gewaehrt` mit Benutzer-Id und Stufe (Wert `{"benutzerId": n, "stufe": "…"}`, nie Kürzel; nachgezogen 2026-12-02 nach der Betreiber-Regel 2026-12-02 (Factory `gemeinsam/gelerntes.md`, Abschnitt Datenmodell)); `mi` entzieht `tk` → Zeile weg, `recht.entzogen`; `tk` bekommt auf das Board 404; dieselbe Reihe mit Haken, der das Einfügen scheitern lässt → nichts. Ersetzte Provider: Uhr, Verteiler, Haken im Repository.

Betrieb: keine Konfiguration, kein Start- oder Gesundheitsschritt; Fehlerpfad 500 mit Protokollzeile (`recht.abgewiesen grund=<kein-recht|ungueltig|unbekannt|superadmin|letzter-administrator|zu-gross|kein-json>`, `recht.gewaehrt|geaendert|entzogen boardId=<n> benutzerId=<n> stufe=<s>`; nie Slug-Eingabe, Kürzel-Eingabe oder Namen im Wortlaut), die Transaktion rollt bei jeder Ausnahme zurück.
