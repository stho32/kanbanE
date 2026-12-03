---
id: A00092
name: Benutzerverwaltung
code: KanbanE.BL/Benutzerverwaltung
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Benutzerverwaltung/
  - Source/KanbanE.Web/Benutzerverwaltung/
verwandt:
  - A00102
  - A00021
  - A00051
  - A00052
  - A00015
  - A00026
  - A00091
  - A00093
  - A00003
domaene:
  - D00008
  - D00014
---

# Benutzerverwaltung

## Verantwortung

Das Topic `Benutzerverwaltung` führt die Instanzfunktionen des Superadmin über Benutzer aus (auflisten, Passwort neu setzen, löschen, Verlauf lesen) und stellt die Benutzersuche für das Einladen bereit; es schreibt keine Tabelle selbst, sondern ruft die Eigner der Tabellen in einer Transaktion.

## Schnittstellen

- eingehend: `GET /api/benutzer?q=&seite=&proSeite=` → `BenutzerLesen.AusfuehrenAsync(aufrufer, form, ct)` → `Seite(eintraege, gesamt) | KeinRecht | Ungueltig(code)`; nur Superadmin, nur Sitzung ([ADR-0043](../ADRs/0043-benutzerverwaltung-im-browser-liste-und-suche-getrennt-passwort-neu-setzen-loeschen-als-stilllegen-eigenes-topic-benutzerverwaltung.md))
- eingehend: `GET /api/benutzer-suche?q=` → `Benutzersuche.AusfuehrenAsync(aufrufer, q, ct)` → `Treffer(treffer, mehr) | Ungueltig`; jeder Angemeldete, Sitzung oder Key; Felder nur Kürzel und Name; höchstens 20
- eingehend: `PUT /api/benutzer/{kuerzel}/passwort` → `PasswortSetzen.AusfuehrenAsync(aufrufer, kuerzel, rohangaben, ct)` → `Gesetzt | KeinRecht | Ungueltig(code) | Unbekannt | SuperadminNurNotweg | Geloescht`; 204 bzw. 403, 415, 413, 400, 404, 409 in dieser Reihenfolge
- eingehend: `DELETE /api/benutzer/{kuerzel}` → `BenutzerLoeschen.AusfuehrenAsync(aufrufer, kuerzel, ct)` → `Geloescht(verwaisteBoards) | KeinRecht | Ungueltig | Unbekannt | SuperadminNichtLoeschbar | BereitsGeloescht`
- eingehend: `GET /api/benutzer/{kuerzel}/verlauf?limit=` → `BenutzerVerlaufLesen` → Einträge aus `dbo.BenutzerEreignis` (neueste zuerst)
- eingehend: `POST /api/personen/{kuerzel}/anmeldung` `{anmeldename, passwort}` → `AnmeldungEinrichten` → `Eingerichtet(wiedereingerichtet) | KeinRecht | Ungueltig(code) | Unbekannt | IstAgent | Stillgelegt | HatBenutzer | Geloescht | AnmeldenameVergeben | AnmeldenameFest`; nur Superadmin, nur Sitzung ([ADR-0051](../ADRs/0051-anmeldung-einrichten-und-entziehen-gleiche-benutzerzeile-an-der-person-ein-zugangstor-mit-grund-rechte-und-keys-enden-person-bleibt-aktiv.md), #199)
- eingehend: `DELETE /api/personen/{kuerzel}/anmeldung` → `AnmeldungEntziehen` → `Entzogen(verwaisteBoards) | KeinRecht | Unbekannt | KeineAnmeldung | BereitsEntzogen | Geloescht | SuperadminAusgeschlossen`; Sitzungen, Keys, Rechte enden, Person bleibt aktiv (ADR-0051, #200)
- ausgehend: `Instanzrecht.DarfBenutzerVerwalten(aufrufer)` ([A00051](A00051-benutzer-anlegen.md)); `Passwortregel` und `Passworthash` ([A00021](A00021-benutzer.md)); `Fehlversuchsbremse` zurücksetzen nach dem Commit ([A00046](A00046-fehlversuchsbremse.md))
- ausgehend (je mit der Transaktion des Aufrufers): `Benutzer.SetzePasswort`, `Benutzer.MarkiereGeloescht`, `Sitzungen.BeendeAlle`, `ApiKeys.WiderrufeAlle` ([A00091](A00091-api-keys.md)); `Rechte.EntziehenAlle(tx, benutzerId)` → betroffene Boards ([A00015](A00015-rechte.md)); `Personen.Stilllegen(tx, personId)` ([A00052](A00052-personen.md), I0134); `BenutzerEreignis` anhängen ([A00026](A00026-ereignisse.md))
- ausgehend (Lesen): Lesefragen der Eigner für Spalte „Boards“ (`Rechte.ZaehleJeBenutzer(ids)`, ab I0087) und „API-Keys“ (`ApiKeys.ZaehleGueltigeJeBenutzer(ids)`, ab I0028), je ein gebündelter Aufruf je Seite

## Abhaengigkeiten

- [A00021 Benutzer](A00021-benutzer.md), [A00052 Personen](A00052-personen.md), [A00015 Rechte](A00015-rechte.md), [A00026 Ereignisse](A00026-ereignisse.md), [A00005 Datenzugriff](A00005-datenzugriff.md)
- Richtung: `Benutzerverwaltung` kennt alle genannten Topics, **kein** Topic kennt `Benutzerverwaltung` (Architekturtest auf die Namensräume, kein Zyklus)

## Entscheidungen

- [ADR-0053: Leseform der Abfrageparameter — neutrales Topic `Abfragen`, Suchtext nach der Einzeilerregel, Zahlen ohne führende Null, Zyklenprobe transitiv](../ADRs/0053-leseform-der-abfrageparameter-neutrales-topic-abfragen-suchtext-nach-der-einzeilerregel-ziffernspanne-ohne-fuehrende-null-zyklenprobe-transitiv.md) — Akzeptiert, 2026-12-03
- [ADR-0051: Anmeldung einrichten und entziehen — dieselbe Benutzerzeile an der Person, ein Zugangstor mit Grund, Rechte und Keys enden beim Entzug, Person bleibt aktiv](../ADRs/0051-anmeldung-einrichten-und-entziehen-gleiche-benutzerzeile-an-der-person-ein-zugangstor-mit-grund-rechte-und-keys-enden-person-bleibt-aktiv.md) — Akzeptiert, 2026-12-03
- [ADR-0045: Vergebenes Passwort ersetzen — Sperre für jeden Weg in der Anmeldepflicht, 403 `passwort.wechsel-erforderlich`, Pflichtseite, Keys gesperrt](../ADRs/0045-vergebenes-passwort-ersetzen-sperre-fuer-jeden-weg-in-der-anmeldepflicht-freigabe-je-weg-403-passwort-wechsel-erforderlich-pflichtseite-statt-dialog-und-gesperrte-keys.md) — Akzeptiert, 2026-12-02
- [ADR-0043: Benutzerverwaltung im Browser — Liste und Suche getrennt, Passwort neu setzen beendet alle Sitzungen, Löschen als Stilllegen in einer Transaktion, eigenes Topic](../ADRs/0043-benutzerverwaltung-im-browser-liste-und-suche-getrennt-passwort-neu-setzen-loeschen-als-stilllegen-eigenes-topic-benutzerverwaltung.md) — Akzeptiert, 2026-12-01

## Offene Fragen

- Anmeldename eines Gelöschten bleibt vergeben; Passwort neu setzen widerruft keine Keys; Suche für jeden Angemeldeten — alle drei mit Empfehlung an den product-owner (ADR-0043, „Fragen an den PO“).
- Laufende Timer der Person beim Löschen beenden — Operation `Personen.Stilllegen` (I0134) entscheidet; Empfehlung: beenden, Zeit bleibt gebucht.

## Notizen / Quellen

Ablauf Löschen (eine Transaktion, Sperrreihenfolge Benutzer → Board → BoardRecht): Benutzerzeile `UPDLOCK` und prüfen → Sitzungen löschen → Keys widerrufen → Rechte entziehen (je Board ein Ereignis `recht.entzogen`, verwaiste Boards = ohne Administrator) → Person stilllegen → `GeloeschtAm` → `benutzer.geloescht`; danach Bremse zurücksetzen, Ströme schließen. Ablauf Passwort neu setzen: Recht → Form → Ziel lesen → ein Hash → Transaktion (`UPDLOCK`, Hash bedingungslos, `MussPasswortAendern = 1`, alle Sitzungen weg, `benutzer.passwort-gesetzt`) → Bremse zurücksetzen. Erster Test je Integration: Interactor gegen eine Wegwerf-Datenbank mit Fake-Uhr und gezähltem Hasher (Hash-Zähler 1 bei Erfolg, 0 bei 403/400/404/409). Durchsetzung: Architekturtest „jede SQL-Abfrage über `dbo.Benutzer` mit Zugang oder Auswahl enthält `GeloeschtAm IS NULL`, Ausnahmen benannt“; Wettlauf 20 × Löschen (1 Erfolg, 19 `benutzer.geloescht`); Wettlauf Löschen × Recht vergeben (kein SQL 1205, 0 Rechte für den Gelöschten); Haken-Probe Anmeldung gegen Löschen und gegen Neusetzen; Zähler an der Suche (≤ 21 gelesene Zeilen). Betrieb: keine Konfiguration, keine neue Gesundheitsprüfung; Fehlerpfad ist 500 mit Protokollzeile, die Transaktion rollt bei jeder Ausnahme zurück (weder halb gelöscht noch halb gesetzt).
