---
id: A00105
name: Sendesperre der Masken
code: maskenbausteine.sperreBeimSenden
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Aktiv
herkunft: code
quellen:
  - Source/KanbanE.Web/wwwroot/maske-bausteine.js
  - Source/KanbanE.Web/wwwroot/einrichtung.css
  - Source/KanbanE.Web/wwwroot/aufgabe-neu.css
verwandt:
  - A00034
  - A00097
domaene: []
---

# Sendesperre der Masken

## Verantwortung

Die Sendesperre hält während einer laufenden Anfrage den Fokus am Auslöser, indem sie den gesperrten Bereich ohne `disabled` unbedienbar macht.

## Schnittstellen

- eingehend: `kanbanE.maskenbausteine.sperreBeimSenden(bereichDomElement, istGesperrt, tabVerlaesstErlaubt = false)`; der Bereich ist ein Formular, ein Dialog oder ein Seitenpanel (jedes Element, das die Bedienelemente der Maske umschließt)
- Wirkung beim Sperren: `aria-busy` am Bereich; `aria-disabled="true"` an `button`, `input` der Typen `radio`, `checkbox`, `color` und an `select`; `readOnly` an Text-, Passwort-, Such-, E-Mail-, URL-, Telefon-, Zahlenfeldern und Mehrzeilenfeldern; eine Wache in der Capture-Phase des Bereichs schluckt `pointerdown`, `click`, `keydown` (außer Escape und, wo erlaubt, Tab), `change` und `submit`
- Entsperren: gibt nur frei, was die Sperre selbst gesetzt hat (dauerhaft schreibgeschützte Felder und vorher gesetzte `aria-disabled` bleiben); jeder Aufruf ist idempotent
- ausgehend: nichts; kein Netz, kein Zustand außer einer `WeakMap` je Bereich
- Pflicht der aufrufenden Maske: eine eigene Wache gegen Doppelsenden (Flag wie `sendet`), `Escape` und `cancel` des Dialogs selbst entscheiden, den Sperrzustand nie aus `disabled` lesen

## Abhaengigkeiten

- [A00006 Eingebettete Oberfläche](A00006-eingebettete-oberflaeche.md)
- [A00034 Tastenregister](A00034-tastenregister.md): Tasten, die das Register auf Dokumentebene hört, erreichen einen gesperrten Bereich nicht (die Wache hält sie in der Capture-Phase an)
- Stile: `.btn`, `.btn-sicht`, `.textknopf` mit `[aria-disabled="true"]` neben den `:disabled`-Regeln (`einrichtung.css`, `aufgabe-neu.css`)

## Entscheidungen

- Keine ADR: ein Baustein statt je Maske eine Kopie und `aria-disabled` statt `disabled` sind in PO #101 und #223 (`AI-Team/po-entscheidungen.md`) und in R00080 entschieden; die Ursache ist am Browser geprobt (`disabled` am fokussierten Knopf wirft den Fokus auf `BODY`, `aria-disabled` und `readOnly` nicht).

## Offene Fragen

- Soll im nichtmodalen Info-Editor Tab beim Speichern den Bereich verlassen dürfen (wie das Board-Popover, PO #226)? Frage 1 der Karte #224, Empfehlung ja.

## Notizen / Quellen

**Soll und Ist der Nutzer (Stand `main` 0452fa08, Karte #224):**

| Weg | Maske | Sperrt über Baustein | Beleg |
|---|---|---|---|
| 1–18 | Benutzerverwaltung, Personen, API-Keys, Klassen, Signale, Anwendungen, Board anlegen, Neue Aufgabe, Passwort ändern, Passwortpflicht, Kürzel ändern, Benutzer löschen | Ist | R00080 „Sendewege“, Aufrufe in den Masken-Skripten |
| 19 | Einrichtung „Superadmin anlegen“ | Soll (Karte #224) | `einrichtung.js:153-166` setzt `disabled` |
| 20 | Ablage „Speichern und loslegen“ | Soll | `ablage.js:112-123`, Wache `knopf.disabled` Z. 51 |
| 21 | Anmelden | Soll | `anmeldung.js:313-327` |
| 22 | Ordner ändern (Instanz-Einstellungen) | Soll | `ablage-einstellungen.js:296-308` |
| 23 | Info-Text speichern (auch „Meine Fassung speichern“) | Soll | `info-bereich.js:397-411`, kein `<form>`, Bereich `#info-editor` |
| 24 | Rechte selbst entziehen | Soll | `board-rechte.js:519-535`, Dialog ohne `<form>`, Wache `.disabled` Z. 521 |
| 25–26 (Frage 2) | Abmelden erneut, Passwortpflicht abmelden | Soll, wenn der PO es aufnimmt | `anmeldung.js:527-541` |

**Randbedingungen aus dem Code** (Fallen beim Umbau):

- Wachen, die `disabled` lesen, werden zu Flags: `ablage.js:51` (`knopf.disabled` ist dort auch das dauerhafte „kein Recht“, `ablage.js:128-129`), `board-rechte.js:521` (und `:501`, dort entfällt `disabled = false` beim Öffnen).
- `info-bereich.js` zeichnet den Editor mehrfach neu (`zeichneEditor`): der Aufruf des Bausteins gehört dorthin (idempotent), `feld.readOnly = entwurf.speichert` entfällt, sonst streiten zwei Stellen um das Merkmal.
- Dialog `rechte-selbst-dialog`: `cancel` (Esc) und „Abbrechen“ schließen heute auch während des Sendens; während des Sendens bewirkt beides nichts, entsperrt wird vor dem Schließen und in `verwirf()`.
- Einmaliges Dauer-`disabled` ohne Senden (`einrichtung.js:207-210` nach dem Abschluss, `ablage.js:128-129`, `api-keys.js:71,125,274`, `kuerzel-aendern.js` Haken-Freigabe) bleibt; es ist kein Sendeweg.
- Die Meldungen nach der Antwort haben ihr eigenes Fokusziel je Maske (Einrichtung und Anmelden: Passwortfeld, Ablage: Pfadfeld, Ordner ändern: Feld bzw. Formularmeldung, Info-Text: Meldung, Selbstentzug: Zeile der Rechte-Seite); das ändert der Umbau nicht.

Erster Test des Bausteins (unverändert aus #223): Abtastung `SendefokusBrowserTests` über die Liste der Wege in `Treiber/Sendemaske.cs`, Verzögerung 1,5 s per Route; ersetzte Provider: nur die Antwort des Servers.
