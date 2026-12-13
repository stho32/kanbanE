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

- eingehend: Adresse des Reiters nach „Berichte“ und vor „Rechte“ (Reiterleiste `board-einrichten-navigation` in `index.html`; der graue Platzhalter „Transkripte“ wird zum Reiter), erreichbar für Administrator und Superadmin; Bearbeiter und Eingeladene sehen den Reiter nicht
- ausgehend: `GET`, `PUT`, `DELETE /api/boards/{slug}/transkripte` ([A00106](A00106-transkripterfassung.md)); Weckruf aus dem Strom ([A00084](A00084-strom-anschluss-der-oberflaeche.md)) lädt nach; neu geladen wird auch beim Öffnen und bei Fokus (die Vorgabe der Instanz meldet keinen Weckruf)
- Bedienung: Segment „an · aus · Vorgabe (derzeit an|aus)“, Pfeiltasten; „an“ und „aus“ senden ein `PUT`, „Vorgabe“ ein `DELETE`; Sendesperre nach [A00105](A00105-sendesperre-der-masken.md); Zustand nach jedem Senden aus der Antwort (nicht optimistisch); keine Angabe von Setzer oder Zeit (die Antwort trägt beides nicht; PO #82 (a), Artboard D0008 ohne diese Zeile); erklärender Satz (gilt für dieses Board, abgelegt wird nur bei „an“ auf allen Boards der Karte, abgelegte Transkripte bleiben); Meldungen zu 400, 403, 404; kein Fremdtext ([X00013](Aspekte/X00013-darstellung-fremden-textes.md)); die Wörter `an | aus | vorgabe` stehen im Browser einmal

## Abhaengigkeiten

- [A00106](A00106-transkripterfassung.md), [A00128 Spalten-Seite](A00128-spalten-seite-der-oberflaeche.md) (gleiche Reiterleiste), [A00030](A00030-board-sicht-der-oberflaeche.md); Artboard D0008 „Einrichten · Transkripte“ (freigegeben, PO #82 (5))

## Entscheidungen

- [ADR-0087: „Transkripte erfassen“ je Board](../ADRs/0087-transkripte-erfassen-je-board-put-und-delete-an-der-adresse-des-lesewegs-wert-ist-eine-zeile-ohne-migration-nur-administrator-mit-sitzung-eigener-reiter-transkripte.md) — Akzeptiert, 2026-12-12 (Entscheidung 7)

## Offene Fragen

- keine: Frage 1 (eigener Reiter) entschieden durch PO #82 (1); Setzer und Zeit entfallen nach PO #82 (a).

## Notizen / Quellen

**Ist** (`main`): grauer Platzhalter „Transkripte“ in der Leiste, kein Schreibweg; das Artboard D0008 „Einrichten · Transkripte“ liegt vor. **Erster Test** (Browser, Muster der Boardseiten): Administratorin `mi` öffnet „Einrichten · Transkripte“ von „Entwicklung“ bei Vorgabe an → „Vorgabe (derzeit an)“ gewählt; Wahl „aus“ → genau ein `PUT`, Segment während des Sendens gesperrt, danach „aus“ (ohne Angabe von Setzer oder Zeit), nach Neuladen unverändert; Wahl „Vorgabe“ → genau ein `DELETE`; Superadmin stellt die Vorgabe um, Fokus kehrt zurück → „derzeit aus“; Bearbeiter `tk` sieht den Reiter nicht, direkter Aufruf → Meldung „kein Recht“ mit Ausweg; Pfeiltasten, hell, dunkel, 320 px; der Abtasttest B0527 erfasst die Seite ohne Änderung.
