---
id: A00129
name: Punktsegmentsperre
code: KanbanE.Web/Pfad
ebene: Komponente
eltern: A00003
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/Start/Webanwendung.cs
  - Source/KanbanE.Web/Anmeldung/Herkunftspruefung.cs
verwandt:
  - A00022
  - A00027
  - A00037
  - A00063
  - A00121
domaene: []
blackbox: "Zeichenkette (Rohziel) rein, Ja oder Nein heraus; die Middleware antwortet bei Ja mit 400 pfad.ungueltig; Datenbank, Uhr und Anmeldung kommen nicht vor."
---

# Punktsegmentsperre

## Verantwortung

Die Punktsegmentsperre weist jede Anfrage ab, deren Rohziel ein Segment `.` oder `..` (auch kodiert) enthält, bevor Kestrels Normalisierung die Anfrage auf einen anderen Weg lenkt.

## Schnittstellen

- eingehend: Middleware im Host, eingehängt nach `Fehlerprotokoll` und vor `Einrichtungssperre`, `Herkunftspruefung`, `UseStaticFiles`, `UseRouting` ([ADR-0079](../ADRs/0079-punktsegmente-im-pfad-eine-sperre-am-rand-auf-dem-rohziel-vor-jeder-anderen-pruefung-400-pfad-ungueltig-fuer-jede-adresse-ein-allquantor-test-ueber-alle-wege.md))
- eingehend: reine Funktion `Pruefe(rohziel) → bool` (Treffer = abweisen), die einzige Stelle mit der Regel; liest `IHttpRequestFeature.RawTarget`
- ausgehend: 400 `{fehler: "pfad.ungueltig"}` über `Abweisung.Merke` ([A00037](A00037-abweisungsprotokoll.md)); eine Zeile `anfrage.abgewiesen`, `pfad_laenge` = Länge des Rohziels, nie ein Wert des Rohziels

## Abhaengigkeiten

- [A00003 Host und API](A00003-host-und-api.md) — Ort der Reihenfolge
- [A00037 Abweisungsprotokoll](A00037-abweisungsprotokoll.md) — Erzeugungsort der Fehlerantwort

## Entscheidungen

- [ADR-0079: Punkt-Segmente im Pfad — eine Sperre am Rand auf dem Rohziel](../ADRs/0079-punktsegmente-im-pfad-eine-sperre-am-rand-auf-dem-rohziel-vor-jeder-anderen-pruefung-400-pfad-ungueltig-fuer-jede-adresse-ein-allquantor-test-ueber-alle-wege.md) — Akzeptiert, 2026-12-11

## Offene Fragen

- HTTP/2 nutzt vermutlich denselben Parser für das Ziel; der Treiber spricht HTTP/1.1, belegt ist nur dieses.

## Notizen / Quellen

Gilt für jedes Rohziel, nicht nur `/api`: Rohziel und normalisierter Pfad beginnen verschieden (`/x/%2e%2e/api/…`). Die Regel lässt ausdrücklich durch: leere Segmente, `\`, `;`, `%2F` im Wert, Punkte in längeren Segmenten, einmal dekodierte `%252e` (Liste in der ADR, Abschnitt 2). Die Sperre ersetzt keine Formprüfung der Id im Handler (Matrix A4, Karte #34); sie verhindert nur, dass die Id das Segment des Elternwegs wird. Kestrel hat keinen Schalter gegen die Normalisierung (Option C der ADR).
