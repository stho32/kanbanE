---
id: A00142
name: Transkripte-Reiter der Oberfläche
code: wwwroot/einrichten-transkripte
ebene: Komponente
eltern: A00006
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/wwwroot/
  - Dokumentation/Wireframes/D0008.dc.html
  - Dokumentation/Auftrag/Wireframes/BoardEinrichten.html
verwandt:
  - A00030
  - A00084
  - A00105
  - A00106
  - A00128
domaene: []
---

# Transkripte-Reiter der Oberfläche

## Verantwortung

Der Reiter „Transkripte“ unter „Einrichten“ (D0008) lässt einen Administrator wählen, ob an diesem Board Transkripte erfasst werden („an“, „aus“ oder „Vorgabe“), und nennt, was gilt und woher; ein offener Reiter lädt bei jedem Weckruf `board.transkripte-geaendert` neu.

## Schnittstellen

- eingehend: Adresse des Reiters nach „Berichte“ und vor dem Abschnitt „Board“ (Reihenfolge nach `BoardEinrichten.html`), erreichbar für Administrator und Superadmin; Bearbeiter und Eingeladene sehen den Reiter nicht
- ausgehend: `GET`, `PUT`, `DELETE /api/boards/{slug}/transkripte` ([A00106](A00106-transkripterfassung.md)); Weckruf aus dem Strom ([A00084](A00084-strom-anschluss-der-oberflaeche.md)) lädt nach; neu geladen wird auch beim Öffnen und bei Fokus (die Vorgabe der Instanz meldet keinen Weckruf)
- Bedienung: Segment „an · aus · Vorgabe (derzeit an|aus)“, Pfeiltasten; „an“ und „aus“ senden ein `PUT`, „Vorgabe“ ein `DELETE`; Sendesperre nach [A00105](A00105-sendesperre-der-masken.md); Zustand nach jedem Senden aus der Antwort (nicht optimistisch); „zuletzt gesetzt von … am …“ nur bei eigenem Wert; erklärender Satz (gilt für dieses Board, abgelegt wird nur bei „an“ auf allen Boards der Karte, abgelegte Transkripte bleiben); Meldungen zu 400, 403, 404; kein Fremdtext ([X00013](Aspekte/X00013-darstellung-fremden-textes.md)); die Wörter `an | aus | vorgabe` stehen im Browser einmal

## Abhaengigkeiten

- [A00106](A00106-transkripterfassung.md), [A00128 Spalten-Seite](A00128-spalten-seite-der-oberflaeche.md) (gleiche Reiterleiste), [A00030](A00030-board-sicht-der-oberflaeche.md); Artboard D0008 „Einrichten · Transkripte“ (gestalter, zuerst; Freigabe product-owner)

## Entscheidungen

- [ADR-0087: „Transkripte erfassen“ je Board](../ADRs/0087-transkripte-erfassen-je-board-put-und-delete-an-der-adresse-des-lesewegs-wert-ist-eine-zeile-ohne-migration-nur-administrator-mit-sitzung-eigener-reiter-transkripte.md) — Akzeptiert, 2026-12-12 (Entscheidung 7)

## Offene Fragen

- Frage 1 an den PO mit Empfehlung (ADR-0087): eigener Reiter (Empfehlung) oder Abschnitt in „Allgemein“; „Berichte“ ist durch PO #80 (5) ausgeschlossen.

## Notizen / Quellen

**Ist** (`main`): kein Reiter, kein Schreibweg; das Artboard D0008 hat keinen Abschnitt „Transkripte“. **Erster Test** (Browser, Muster der Boardseiten): Administratorin `mi` öffnet „Einrichten · Transkripte“ von „Entwicklung“ bei Vorgabe an → „Vorgabe (derzeit an)“ gewählt; Wahl „aus“ → genau ein `PUT`, Segment während des Sendens gesperrt, danach „aus“ mit `mi` und Zeit, nach Neuladen unverändert; Wahl „Vorgabe“ → genau ein `DELETE`; Superadmin stellt die Vorgabe um, Fokus kehrt zurück → „derzeit aus“; Bearbeiter `tk` sieht den Reiter nicht, direkter Aufruf → Meldung „kein Recht“ mit Ausweg; Pfeiltasten, hell, dunkel, 320 px; der Abtasttest B0527 erfasst die Seite ohne Änderung.
