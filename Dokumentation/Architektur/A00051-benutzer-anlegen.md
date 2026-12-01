---
id: A00051
name: Benutzer anlegen
code: KanbanE.BL/Benutzer/BenutzerAnlegen
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Benutzer/
  - Source/KanbanE.Web/Benutzer/
verwandt:
  - A00021
  - A00052
  - A00015
  - A00003
  - A00092
  - A00093
domaene:
  - D00008
  - D00014
---

# Benutzer anlegen

## Verantwortung

Die Integration `BenutzerAnlegen` legt auf Wunsch des Superadmins einen Benutzer samt seiner Person der Art Mensch in genau einer Transaktion an; sie entscheidet Recht, Form der Angaben und die Zuordnung einer Verletzung der Eindeutigkeit zu 409.

## Schnittstellen

- eingehend: `POST /api/benutzer` `{anmeldename, kuerzel, name, passwort}` aus dem Host ([A00003](A00003-host-und-api.md)) → `201 {anmeldename, kuerzel, name, art: "human"}`; 401, 403 (vor dem Lesen des Körpers), 415, 413, 400, 409 in dieser Reihenfolge ([ADR-0020](../ADRs/0020-benutzer-anlegen-person-kuerzel-anmeldename-und-erstpasswort.md))
- eingehend: `BenutzerAnlegen.AnlegenAsync(aufrufer, angaben, ct)` → `Angelegt | KeinRecht | Ungueltig(feld, code) | KuerzelVergeben | AnmeldenameVergeben`, keine Ausnahme über die Grenze
- ausgehend: `Instanzrecht.DarfBenutzerVerwalten(aufrufer)` (rein); die Formregeln für Anmeldename, Kürzel, Name und `Passwortregel` ([A00021](A00021-benutzer.md)); ein `Passworthash` je Anlegen, außerhalb der Transaktion
- ausgehend: `Personen.Anlegen(tx, kuerzel, name, Mensch, vonBenutzerId)` ([A00052](A00052-personen.md)) und der eigene Einfügebefehl für `dbo.Benutzer` in derselben Transaktion; Zeit über den Provider

## Abhaengigkeiten

- [A00021 Benutzer](A00021-benutzer.md) (Passwort, Passwortregel, Repository)
- [A00052 Personen](A00052-personen.md)
- [A00005 Datenzugriff](A00005-datenzugriff.md)

## Entscheidungen

- [ADR-0020: Benutzer anlegen — Person als eigene Tabelle, Kürzel eindeutig und unveränderlich, Anmeldename mit enger Form, Erstpasswort mit Pflicht zum Ersetzen](../ADRs/0020-benutzer-anlegen-person-kuerzel-anmeldename-und-erstpasswort.md) — Akzeptiert, 2026-11-28
- [ADR-0043: Benutzerverwaltung im Browser — Liste und Suche getrennt, Passwort neu setzen, Löschen als Stilllegen, eigenes Topic](../ADRs/0043-benutzerverwaltung-im-browser-liste-und-suche-getrennt-passwort-neu-setzen-loeschen-als-stilllegen-eigenes-topic-benutzerverwaltung.md) — Akzeptiert, 2026-12-01

## Offene Fragen

- Maske „Benutzer“ (Dialog D0004): entschieden in ADR-0043 — Karte #188 (Artboard, Liste, Anlegen) mit [A00093](A00093-benutzer-maske-der-oberflaeche.md); `BenutzerAnlegen` schreibt zusätzlich das Ereignis `benutzer.angelegt` (ersetzt „kein Ereignis“ aus ADR-0020 Punkt 9).
- Kürzel vor dem Absenden mit dem Hinweis „nicht änderbar“ anzeigen — Empfehlung ja.

## Notizen / Quellen

Ablauf: Instanzrecht → Formregeln (Anmeldename, Kürzel, Name, Passwort; erster Fehler zählt) → ein Hash → Transaktion (Person, dann Benutzer mit `MussPasswortAendern = 1`) → Verletzung 2627/2601 über den Schlüsselnamen (`UQ_Person_Kuerzel`, `UQ_Benutzer_Anmeldename`) zugeordnet, jeder andere Name ist ein echter Fehler. Formen: Kürzel `^[a-z0-9]{1,8}$`; Anmeldename ASCII-Buchstaben/Ziffern/`.`/`_`/`-`, 1–64, Rand alphanumerisch (die Kollation setzt `ß` = `ss`); Name 1–200 UTF-16-Einheiten. Körpergrenze: Bestand `Jsonanfrage` 16 KiB, 413 `anfrage.zu-gross`; Grenzprobe (Content-Length und chunked) und „403 ohne Lesen“ im Gate. Protokoll: `benutzer.angelegt kuerzel=…`, nie Passwort. Durchsetzung: Wettlauftest mit 20 Aufrufen je Schlüssel (1 Erfolg, 19 passende 409, keine Waise), Hash-Zähler (1 bei Angelegt und 409, 0 sonst), Lesezähler an `Jsonanfrage` (0 bei 403), Marke-im-Log-Test, Schematest der Schlüsselnamen.
