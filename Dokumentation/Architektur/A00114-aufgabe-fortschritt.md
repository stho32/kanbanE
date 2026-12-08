---
id: A00114
name: Aufgabe Fortschritt und Kurzstatus
code: KanbanE.BL/Aufgaben/Fortschritt
ebene: Komponente
eltern: A00031
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Aufgaben/Fortschritt/
  - Source/KanbanE.Web/Aufgaben/
verwandt:
  - A00026
  - A00028
  - A00030
  - A00080
  - A00081
  - A00098
  - A00099
  - A00100
  - A00101
domaene: []
---

# Aufgabe Fortschritt und Kurzstatus

## Verantwortung

Der Baustein hält je Aufgabe höchstens einen flüchtigen Stand — Prozentwert und Einzeiler — und ersetzt oder löscht ihn auf Wunsch von Mensch oder Agent; er ist der einzige Schreiber von `dbo.AufgabeFortschritt`.

## Schnittstellen

- eingehend: `AufgabeFortschrittSetzen.AusfuehrenAsync(AngemeldeterBenutzer, Aufgabenkennung, Fortschrittsanfrage{Prozent?, Kurzstatus?}, ct)` → `Gesetzt(Fortschrittsbild) | Unveraendert(Fortschrittsbild) | ProzentUngueltig | KurzstatusUngueltig | Leer | NichtGefunden | OhneBearbeitungsrecht` aus `PUT /api/aufgaben/{guid}/fortschritt` (dünner Adapter `Aufgabenfortschrittsendpunkt`, `.AuchMitKey()`, Körper höchstens 4 KiB vor dem Puffern); Antwort `200 {fortschritt: {prozent, kurzstatus, gesetztAm, von}}`, Codes `400 fortschritt.prozent-ungueltig | fortschritt.kurzstatus-ungueltig | fortschritt.leer`, `403 recht.fehlt`, `404 aufgabe.nicht-gefunden`, `408`, `413`
- eingehend: `AufgabeFortschrittLoeschen.AusfuehrenAsync(AngemeldeterBenutzer, Aufgabenkennung, ct)` → `Geloescht | Unveraendert | NichtGefunden | OhneBearbeitungsrecht` aus `DELETE` auf denselben Pfad (`204`, wiederholbar)
- ausgehend: `dbo.AufgabeFortschritt` über [A00005 Datenzugriff](A00005-datenzugriff.md) (eigenes Repository im Topic); `Bearbeitungsrecht` über [A00015 Rechte](A00015-rechte.md); nach dem Commit je Board der Aufgabe `IEreignisverteiler.MeldenAsync(aufgabe.fortschritt)` mit einer Nr aus `EreignisNr` ohne Historienzeile ([A00026](A00026-ereignisse.md), [A00080](A00080-ereignisverteiler.md))
- ausgehend: Frage an [A00052 Personen](A00052-personen.md) („Kürzel und Name zu diesem Benutzer“) für `von` beim Lesen; Zeit und Einzeiler-Prüfung (`Fremdtext.Einzeiler`) über die vorhandenen Bausteine
- rein: `Fortschrittsprozent` (0–100), `Kurzstatus` (1–120 Codepunkte, Einzeiler)
- Lesen (Leser, kein Schreiber): [A00098](A00098-aufgabe-lesen.md) liefert `fortschritt` im Aufgabenbild, [A00028](A00028-board-ansehen.md) liefert `fortschritt` an der Karte — je ein `LEFT JOIN` auf den Primärschlüssel
- Oberfläche (Anzeige und Eingabe): Karte in `board-sicht.js` ([A00030](A00030-board-sicht-der-oberflaeche.md)), Abschnitt im Aufgabenfenster ([A00100](A00100-aufgabenfenster-der-oberflaeche.md)); Zuhörer `aufgabe.fortschritt` in `strom.js` ([A00084](A00084-strom-anschluss-der-oberflaeche.md))

## Abhaengigkeiten

- [A00031 Aufgaben](A00031-aufgaben.md) (Eltern), [A00005 Datenzugriff](A00005-datenzugriff.md), [A00015 Rechte](A00015-rechte.md), [A00026 Ereignisse](A00026-ereignisse.md), [A00080 Ereignisverteiler](A00080-ereignisverteiler.md), [A00052 Personen](A00052-personen.md), [A00101 Fremdtext](A00101-fremdtext.md)

## Entscheidungen

- [ADR-0067: Fortschritt und Kurzstatus an der Aufgabe](../ADRs/0067-fortschritt-und-kurzstatus-an-der-aufgabe-eigene-tabelle-mit-einer-zeile-je-aufgabe-ersetzen-statt-aendern-ohne-version-und-ohne-historienzeile-eigene-meldung-aufgabe-fortschritt-und-nur-manuelles-loeschen.md) — Akzeptiert, 2026-12-08 (Fragen an den PO mit Empfehlung)
- [ADR-0064: Mit API-Key aufrufen](../ADRs/0064-mit-api-key-aufrufen-datenwege-einzeln-per-auchmitkey-nach-regel-rechte-des-eigentuemers-key-schema-und-zugangsgrenze-in-der-beschreibung-strom-eigene-interaction.md) (Regel für `.AuchMitKey()`)

## Offene Fragen

- „Vorübergehend“: nur manuell mit sichtbarem Alter (Empfehlung) oder Frist bzw. Löschen beim Abschluss? Entscheidet der product-owner (ADR-0067, Frage 1).
- Dürfen auch Nicht-Zuständige mit `bearbeiten` setzen? Empfehlung: ja (ADR-0067, Frage 2).
- Soll die Historie je Meldung bleiben? Empfehlung: keine Zeile (ADR-0067, Frage 3).

## Notizen / Quellen

Tabelle `dbo.AufgabeFortschritt (AufgabeId PK/FK, Prozent TINYINT NULL, Kurzstatus NVARCHAR(240) NULL, GesetztAm, GesetztVonBenutzerId)`, Migration `0034_aufgabe_fortschritt.sql`; Zeile da ⇔ gesetzt; `0 %` ist gesetzt. Reihenfolge der Transaktion: Pfad und Form vor Körper vor Datenbank → Aufgabe lesen (sichtbar, sonst 404 byte-gleich) → Recht → gleicher Stand ⇒ `Unveraendert` (nichts geschrieben, keine Meldung) → `UPDATE`, sonst `INSERT` unter `HOLDLOCK` → Commit → Meldungen. Kein `Version + 1`, kein `GeaendertAm`, keine Zeile in `AufgabeEreignis`; das Fenster nimmt den Stand wie bei den Teilaufgaben ohne Versionssprung. Der Letzte gewinnt.

Erster Test (Integration gegen SQL Server, Uhr und Verteiler ersetzt): `mi` (bearbeiten auf „Entwicklung“) setzt an `entwicklung#1` `{prozent: 75, kurzstatus: "Teste Abschnitt 3"}` → `Gesetzt`, eine Zeile mit `GesetztVon` = `mi`, **Version der Aufgabe und `AufgabeEreignis` unverändert** (Zähler), der Verteiler sieht je Board eine Meldung erst nach dem Commit; derselbe Aufruf noch einmal → `Unveraendert`, keine Meldung; `{prozent: 101}`, `75.5`, `"75"`, Text mit 121 Codepunkten (auch außerhalb der Grundebene), mit Richtungszeichen oder leer → je 400 ohne Schreibversuch (Grenzen 100/101 und 120/121 als Kontrollpaare); `{}` → `fortschritt.leer`; `DELETE` → `Geloescht`, zweiter `DELETE` → `Unveraendert`; `jb` (eingeladen) → `403`, ohne Sicht `404` byte-gleich; zwei erste Schreiber über einen Haken zwischen Prüfung und `INSERT` → einer `Gesetzt`, einer `Gesetzt` (ersetzt), kein 500 (Positivkontrolle ohne Haken). Mit Key (Agent `entw`): dieselben Antworten wie mit der Sitzung.

Akzeptanz (Browser, verzögerter Fake): 50 Meldungen binnen einer Sekunde → höchstens eine laufende und eine folgende Lesung je Spalte bzw. Fenster; zweite Sitzung setzt 75 % bei gleicher Version → das offene Fenster und die Karte zeigen es ohne Neuladen; Anzeige von `<img onerror>` als Text; Karte ohne Fortschritt unverändert (Abtastung aller Karten einer Seite: nie ein Balken ohne `prozent`).

Betrieb: kein Start, keine Konfiguration. Fehlerpfad: Codes oben, Datenbankfehler 500 mit Protokollzeile ([X00004](Aspekte/X00004-fehlerbehandlung.md)); Protokoll `aufgabe.fortschritt aufgabeId prozent kurzstatusLaenge ergebnis`, nie der Text ([X00001](Aspekte/X00001-logging-und-diagnose.md)). Last: ein Schreiben ist eine Einzelzeile; die Schranke je Key und Sekunde bringt I0047.
