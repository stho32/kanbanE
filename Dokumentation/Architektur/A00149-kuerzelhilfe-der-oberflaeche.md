---
id: A00149
name: Kürzelhilfe der Oberfläche
code: wwwroot/kuerzelhilfe.js
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/tasten.js
  - Source/KanbanE.Web/wwwroot/aufgabe-fenster.js
  - Source/KanbanE.Web/wwwroot/menue.js
verwandt:
  - A00034
  - A00100
  - A00107
  - A00123
  - A00148
domaene: []
---

# Kürzelhilfe der Oberfläche

## Verantwortung

Der Baustein zeigt in einem Dialog genau die Tastenkürzel, die am geltenden Ort jetzt gelten, und kennt selbst weder Orte noch Kürzel.

## Schnittstellen

- eingehend: `oeffne()` vom Kürzel `?` (Register, Ort `*`, auch in Register-Fenstern) und vom Eintrag „Tastenkürzel“ im Kontomenü ([A00148](A00148-hauptnavigation-der-oberflaeche.md) kennt ihn nicht; `anmeldung.js` ruft ihn); `oeffne({ aufSchalter })`: der Eintrag im Kontomenü ruft mit `aufSchalter: true` (Fokus auf den Schalter), `?` ohne (Fokus Überschrift); I0254 stellt die Zeile „Tastenkürzel ein/aus“ in den Fußbereich (ADR-0096)
- ausgehend: `tasten.geltende()` ([A00034](A00034-tastenregister.md)) → `{ ort, titel, eintraege: [{ kombination, text, imWidget, quelle }] }` oder `null`; `tasten.oeffneFenster("kuerzelhilfe")` und `schliesseFenster`; Tastendarstellung wie [A00123](A00123-menue-baustein.md) (`<kbd aria-hidden>`, „Kürzel g dann p“ im zugänglichen Text)
- Fensterkürzel des Aufgabenfensters ([A00100](A00100-aufgabenfenster-der-oberflaeche.md)) kommen über den `abschnitt`-Vertrag (`kuerzel: { taste, text, aktion, angeboten }`), nicht über die Hilfe

## Abhaengigkeiten

- [A00034 Tastenregister der Oberfläche](A00034-tastenregister.md)
- [A00006 Eingebettete Oberfläche](A00006-eingebettete-oberflaeche.md)

## Entscheidungen

- [ADR-0094: Kürzelhilfe](../ADRs/0094-kuerzelhilfe-eigener-baustein-liest-die-liste-des-tastenregisters-fensterstapel-und-hilfe-in-jedem-register-fenster-zugang-auch-ohne-taste-fensterkuerzel-melden-die-abschnitte-an.md) — Akzeptiert, 2026-12-14
- [ADR-0096: Tastenkürzel ein- und ausschalten](../ADRs/0096-tastenkuerzel-ein-und-ausschalten-spalte-je-benutzer-wirkung-im-register-aus-der-kombination-abgeleitet-patch-mit-mehreren-typisierten-feldern-schalter-in-anzeige-und-kuerzelhilfe.md) — Akzeptiert, 2026-12-14 (Soll: Schalterzeile im Fußbereich, Fokus, Kennzeichnung „aus“)

## Offene Fragen

- Zuschnitt des Fertig-Kriteriums von I0162: Aufgabenfenster-Kürzel `t m a e b s k` sind nirgends geplant, die Aufgabenliste (I0128) und die Aktionen `t` (I0114), `a` (I0111) fehlen; Empfehlung: Hilfe, Zugang und die sechs gebauten Fensterkürzel `e b s k m` jetzt (`d` entfällt: PO #162 (3), Freigabe #298), der Rest mit seinen Interactions (Frage an product-owner und planer).
- Gestalt: Artboard D0018 „Kürzelhilfe“ fehlt; Wortlaute („Tastenkürzel“, „Hier“, „Überall“) sind bis zur Freigabe Vorschläge.

## Notizen / Quellen

**Ist** (`main` 7595d4c8): keine Hilfe, keine `?`-Behandlung; `tasten.liste(ort)` ist bis I0162 die „Kürzelhilfe“. **Soll**: dieser Baustein.

Form: modaler `<dialog id="kuerzelhilfe">`, Fokus beim Öffnen auf die Überschrift, Esc, `?` und Knopf schließen, Fokus zurück an das vorige Element; Gruppen „Hier“ (Ort) und „Überall“ (`*`); Einträge mit `giltFuer`/`imEingabefeld` als „im Bedienelement“ gekennzeichnet. Barrierefreiheit: `aria-keyshortcuts` nur am Auslöser für `?`; keine Live-Region; WCAG 2.1.4 zusammen mit dem Zugang ohne Taste und I0254.

**Soll (I0254, ADR-0096)**: Fußbereich mit der Zeile „Tastenkürzel“ (Schalter, Zustand an/aus im Text, eigene Meldung „Nicht gespeichert“, weil der Dialog modal ist); der Schalter liest und setzt über `kanbanE.vorlieben` (Feld `tastenkuerzel`) und hört `beobachte`, zeigt also immer denselben Stand wie die Gruppe in „Anzeige“; bei „aus“ bleibt die Liste vollständig, `ausgeschaltet`-Zeilen tragen den Zusatz „aus“. Probe: Kontomenü → „Tastenkürzel“ bei „aus“ → Fokus auf dem Schalter; `?` bei „an“ → Fokus auf der Überschrift; Schalter in der Hilfe umlegen → „Anzeige“ zeigt dasselbe.

Erster Test (Modul im Browser, `Tastenprobe`, ohne Programm): siehe ADR-0094, Konsequenzen. Betrieb: keine Konfiguration, kein Start; Fehlerpfad Konsole `kuerzelhilfe.eintrag-fehlgeschlagen <kombination>`. Kein Server, kein Eingabeweg: keine Angriffsmatrix nötig.
