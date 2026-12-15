---
id: A00178
name: Reservierungen in der Oberfläche
code: wwwroot/board-reservierungen
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/board-sicht.js
  - Source/KanbanE.Web/wwwroot/strom.js
  - Dokumentation/Wireframes/D0007.dc.html
verwandt:
  - A00030
  - A00084
  - A00100
  - A00177
domaene:
  - D00018
---

# Reservierungen in der Oberfläche

## Verantwortung

Die Boardsicht (D0007) zeigt an jeder reservierten Karte ein Schloss, führt die Liste der Reservierungen des Boards (Person, Instanz, Beginn, Ablauf) und lässt einen Menschen mit `bearbeiten` eine Reservierung freigeben — immer mit dem Beginn, den er gesehen hat.

## Schnittstellen

- eingehend: `reservierung` an jeder Karte aus Boardsicht und Kartenseite; Zugang „Reservierungen (n)“ im Kopf des Boards (n aus `anzahl`); die Liste als Fenster
- ausgehend: `GET /api/boards/{slug}/reservierungen` ([A00177](A00177-board-reservierungen.md)); `DELETE /api/aufgaben/{guid}/reservierung?beginn=<Zeichenkette aus der Antwort, unverändert>` ([A00154](A00154-aufgabe-reservierung.md)), nie mit Instanz-Kopf; Weckruf `aufgabe.geaendert` aus dem Strom ([A00084](A00084-strom-anschluss-der-oberflaeche.md), unverändert): die Spalte der Karte wird nachgelesen (Bestand `beiAufgabenaenderung`), bei offener Liste oder gezeigter Anzahl auch die Liste (je Sicht höchstens eine Lesung gleichzeitig, die jüngste gewinnt)
- Ablauf: kein Ereignis; die Sicht merkt sich das früheste `laeuftAb` der gezeigten Schlösser und liest dann Spalten und Liste einmal nach (frühestens nach 30 s wieder), der Server entscheidet
- Bedienung: „Freigeben“ je Zeile nur ab `bearbeiten` (nicht bei `eingeladen`; Bedienung, nicht Schutz); Zustand nach dem Senden aus der Antwort, nicht optimistisch; `409 reservierung.geaendert` lädt die Liste neu und sagt es; `403` und `404` nennen den Grund; Person, Name und Kennung nur über `textContent` ([X00013](Aspekte/X00013-darstellung-fremden-textes.md)); Schloss nie nur durch Farbe unterscheidbar, zugänglicher Name „reserviert von {Kürzel}, Instanz {Kennung}“

## Abhaengigkeiten

- [A00177](A00177-board-reservierungen.md), [A00154](A00154-aufgabe-reservierung.md), [A00030 Board-Sicht](A00030-board-sicht-der-oberflaeche.md), [A00084 Strom-Anschluss](A00084-strom-anschluss-der-oberflaeche.md); Artboard D0007 „Board“ samt `BoardHandy` (gestalter zuerst, Freigabe product-owner)

## Entscheidungen

- [ADR-0119: Reservierungen sehen und freigeben](../ADRs/0119-reservierungen-sehen-und-freigeben-schloss-an-der-karte-aus-demselben-lesen-liste-je-board-als-eigener-leseweg-freigeben-nur-bedingt-auf-die-gesehene-reservierung.md) — Akzeptiert, 2026-12-15

## Offene Fragen

- Wo die Liste steht, ob das Aufgabenfenster die Reservierung auch zeigt und ob vor dem Freigeben gefragt wird: Fragen 1–3 der ADR-0119, bis zur Antwort gilt die Empfehlung (Fenster vom Board-Kopf, Aufgabenfenster unverändert, keine Rückfrage).

## Notizen / Quellen

**Ist**: D0007 kennt kein Schloss (kein Artboard mit „Reserv“/„Schloss“), die Karte zeichnet `baueKarte` ohne Reservierung. **Soll**: ein Artboard-Abschnitt (Karte mit und ohne Schloss, Liste mit den Zuständen leer, lädt, Fehler, sendet, 403, 409 vergeben, 409 geändert, Ablauf; Handybreite 320 px, Bedienziele ≥ 44 px), ein Modul `board-reservierungen.js` nach Muster der übrigen Board-Module, eine Zeile in `baueKarte`.

**Erster Test** (Browser-E2E nur für das Eigene des Browsers; die Regeln laufen im Interactor): Karte mit `reservierung` zeigt das Schloss mit dem zugänglichen Namen; Weckruf nach einem Reservieren per API zeigt es ohne Neuladen, nach „Freigeben“ ist es weg und die Liste ohne die Zeile; `jb` (eingeladen) sieht Schloss und Liste ohne „Freigeben“; ein Fremdtext-Name mit Markup erscheint als Text; `409 geändert` nach einer Übernahme dazwischen (API-Aufruf zwischen Laden und Klick) zeigt die neue Lage. Verzögert antwortender Fake für die Liste (die Aktion lädt neu).
