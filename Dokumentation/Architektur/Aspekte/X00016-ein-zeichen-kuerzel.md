---
id: X00016
name: Ein-Zeichen-Kürzel
art: Aspekt
geltung: Makro
befund: Einheitlich
hausantwort: ""
betrifft:
  - A00034
  - A00148
  - A00149
  - A00100
  - A00107
  - A00108
herkunft: code
quellen:
  - Source/KanbanE.Web/wwwroot/tasten.js
  - Source/KanbanE.Web/wwwroot/navigation.js
  - Source/KanbanE.Web/wwwroot/kuerzelhilfe.js
  - Dokumentation/ADRs/0096-tastenkuerzel-ein-und-ausschalten-spalte-je-benutzer-wirkung-im-register-aus-der-kombination-abgeleitet-patch-mit-mehreren-typisierten-feldern-schalter-in-anzeige-und-kuerzelhilfe.md
---

# Ein-Zeichen-Kürzel

## Hausantwort

Keine — die Vorlage kennt den Fall nicht; entschieden in [ADR-0096](../../ADRs/0096-tastenkuerzel-ein-und-ausschalten-spalte-je-benutzer-wirkung-im-register-aus-der-kombination-abgeleitet-patch-mit-mehreren-typisierten-feldern-schalter-in-anzeige-und-kuerzelhilfe.md) (WCAG 2.1.4, Level A).

## Systemantwort

- Jedes Tastenkürzel, das ohne Fokus an einem Bedienelement wirkt, läuft über das Tastenregister ([A00034](../A00034-tastenregister.md)); kein Modul hängt `keydown` ans Dokument.
- Ein Eintrag mit einem Teil aus einem einzelnen Zeichen ohne Strg/Alt/Meta (`b`, `n`, `?`, `g p`) ist ein Zeichenkürzel und gilt nur, wenn die Vorliebe „Tastenkürzel“ des angemeldeten Benutzers an ist (Vorgabe an; je Benutzer, [A00107](../A00107-vorlieben.md)).
- Benannte Tasten (`Escape`, `Enter`, Pfeile, `Home`, `End`, `Tab`) und Kombinationen mit Strg/Alt/Meta gelten immer; Tasten an einem Element mit Fokus (Menü, Feld, Reiterliste) sind keine Registereinträge.
- Die Hilfe ([A00149](../A00149-kuerzelhilfe-der-oberflaeche.md)) bleibt über das Kontomenü ohne Zeichentaste erreichbar und trägt den Schalter.
- Der Schalter ist eine Bedienhilfe, kein Schutz: Rechte entscheidet der Server ([X00002](X00002-benutzerrechte.md)).

## Abweichungen

Keine — heute gibt es genau einen Hörer am Dokument (`wwwroot/tasten.js`); die Wirkung „aus“ ist noch nicht gebaut (Soll aus ADR-0096, Stand `main` 2d5f3691).

## Offene Fragen

- Keine; Umbelegen statt Abschalten bleibt ein späterer Ausbau.

## Notizen / Quellen

Durchsetzung (Makro): (a) **Abtasttest** im Programm über alle registrierten Einträge jeder gebauten Seite und jedes Fensters: bei „aus“ löst keiner mit Ein-Zeichen-Teil aus, bei „an“ die Positivkontrolle; (b) **Registertest** mit Mutant (Folgenpräfix nicht geprüft → rot); (c) **Zählprobe**: `document.addEventListener("keydown"` steht in `wwwroot/*.js` nur in `tasten.js`; (d) Review-Punkt `architektur-reviewer`: neues Kürzel nur über `registriere`. Quelle: W3C, Understanding SC 2.1.4 (https://www.w3.org/WAI/WCAG21/Understanding/character-key-shortcuts.html).
