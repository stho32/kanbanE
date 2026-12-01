---
id: A00093
name: Benutzer-Maske der Oberfläche
code: wwwroot/benutzer
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/benutzer.js
  - Source/KanbanE.Web/wwwroot/benutzer.css
  - Source/KanbanE.Web/wwwroot/index.html
verwandt:
  - A00092
  - A00051
  - A00041
domaene: []
---

# Benutzer-Maske der Oberfläche

## Verantwortung

Die Maske zeigt dem Superadmin unter `#/instanz/benutzer` die Benutzer der Instanz und bietet Anlegen, Passwort setzen, Löschen und den Verlauf; sie enthält keine Fachregel, nur Aufrufe der Wege aus [A00092](A00092-benutzerverwaltung.md) und [A00051](A00051-benutzer-anlegen.md).

## Schnittstellen

- eingehend: Route `#/instanz/benutzer` aus der Navigation der Instanz-Einstellungen (Eintrag „Benutzer“ wird vom ausgegrauten Text zum Link, auch in der Auswahl für schmale Fenster)
- ausgehend: `GET /api/benutzer`, `POST /api/benutzer`, `PUT …/{kuerzel}/passwort`, `DELETE …/{kuerzel}`, `GET …/{kuerzel}/verlauf`; jedes 401 führt zur Anmeldeseite (ADR-0012), jedes 403 `recht.fehlt` zeigt „Nur der Superadmin darf Benutzer verwalten.“
- Zustände je Ansicht: lädt, leer, Ladefehler, Liste; je Dialog: bereit, sendet, Feldfehler, fehlgeschlagen, erledigt (Vorlage Artboard D0004 Abschnitt „Benutzer“, Freigabe PO vor dem Bau)

## Abhaengigkeiten

- [A00092 Benutzerverwaltung](A00092-benutzerverwaltung.md); [A00006 Eingebettete Oberfläche](A00006-eingebettete-oberflaeche.md); Tastenregister ([A00034](A00034-tastenregister.md))

## Entscheidungen

- [ADR-0043](../ADRs/0043-benutzerverwaltung-im-browser-liste-und-suche-getrennt-passwort-neu-setzen-loeschen-als-stilllegen-eigenes-topic-benutzerverwaltung.md) — Akzeptiert, 2026-12-01 (Abschnitt Oberfläche)

## Offene Fragen

- „Vorschlag erzeugen“ am Passwortfeld (Zufall im Browser, 20 Zeichen) — Empfehlung ja; der gestalter zeichnet es, der PO entscheidet mit der Freigabe.

## Notizen / Quellen

Fremder Text (Name, Kürzel, Verlauf) nur als Text (X00013). Passwortfeld `type=password`, `autocomplete="new-password"`, nach Erfolg und nach jedem Fehler außer 400 geleert, nie in `localStorage`, `sessionStorage` oder den Adressverlauf. Fehlercodes (`kuerzel.ungueltig`, `benutzer.kuerzel-vergeben`, …) werden auf Feldmeldungen abgebildet; „Kürzel nicht änderbar“ steht vor dem Absenden am Feld (R00012). Löschen verlangt eine Bestätigung im Dialog, die den Namen und die Folgen nennt (Sitzungen enden, Keys werden widerrufen, Rechte werden entzogen, Person wird stillgelegt); ein 409 `benutzer.geloescht` aktualisiert die Liste, statt einen Fehler zu zeigen. Browserprobe nur für Browser-Eigenes (Markenname als Text, Tastatur Esc/Enter/Fokus, Passwortfeld leer nach Erfolg); die Abläufe laufen als Integrationstests gegen die Interactoren.
