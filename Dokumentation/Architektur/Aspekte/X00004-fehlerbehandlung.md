---
id: X00004
name: Fehlerbehandlung
art: Aspekt
geltung: Makro
befund: Einheitlich
hausantwort: "Result-Muster in der Fachlogik, Ausnahmen nur an der Systemgrenze übersetzen (Hausvorlage `dotnet-cli-tool`)"
betrifft:
  - A00003
  - A00004
  - A00005
  - A00023
herkunft: dialog
quellen:
  - Source/KanbanE.BL/
  - Dokumentation/ADRs/0007-rechtepruefung-und-ereignisstrom.md
---

# Fehlerbehandlung

## Hausantwort

Öffentliche Operationen liefern `Result` (Erfolg oder Fehler mit Ursache) statt Ausnahmen über die Schichtgrenze; gefangen und übersetzt wird an der Systemgrenze.

## Systemantwort

- Eine einheitliche Fehlerform der API: `{fehler}` mit `400`, `401`, `403`, `404`, `409`, `429` (Fehlversuchsbremse: zusätzlich `wartezeitSekunden` im Körper und der Kopf `Retry-After`, [A00046](../A00046-fehlversuchsbremse.md)), `503`; nie `422`, nie Klartext-HTML (I0034).
- Ein Fehlercode je Ursache (Formfehler, nicht angemeldet, nicht erlaubt, nicht gefunden, Konflikt, Grenze, Flut), damit die Oberfläche dieselbe Ursache gleich behandelt.
- Startfehler sind eigene Wege mit fester Liste ([ADR-0011](../../ADRs/0011-start-verweigern-exit-codes-und-reihenfolge.md), Typ `Startcode` in [A00023](../A00023-start.md)): 0 Ende, 1 unerwarteter Fehler, 2 Konfiguration oder Zertifikate, 3 Migration, 4 Port belegt, 5 Datenbank nicht erreichbar; jeweils eine Zeile `kanbanE: Start verweigert (<code>): <text>` auf stderr, kein Port geöffnet (I0002). Codes werden nie umnummeriert.
- Kein stiller Ersatzwert: ein Fehler, der eine Aktion verhindert, wird gemeldet (Antwort oder Meldung in der Oberfläche), nie verschluckt.

## Abweichungen

Keine — geplant.

## Offene Fragen

- Keine.

## Notizen / Quellen

Durchsetzung (Makro): Integrationstest je Fehlerart am echten Programm (Exit 4 bei belegtem Port, Exit 3 bei gescheiterter Migration, 403 auf fremdes Board, 409 auf doppeltes Kürzel, 503 bei Flut); die Oberfläche zeigt die Meldung aus `{fehler}` wörtlich (I0072: „Keine Verbindung zum Server — nichts geändert.").
