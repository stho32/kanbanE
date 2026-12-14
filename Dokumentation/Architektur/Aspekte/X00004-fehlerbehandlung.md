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
  - A00152
herkunft: dialog
quellen:
  - Source/KanbanE.BL/
  - Dokumentation/ADRs/0007-rechtepruefung-und-ereignisstrom.md
---

# Fehlerbehandlung

## Hausantwort

Öffentliche Operationen liefern `Result` (Erfolg oder Fehler mit Ursache) statt Ausnahmen über die Schichtgrenze; gefangen und übersetzt wird an der Systemgrenze.

## Systemantwort

- Eine einheitliche Fehlerform der API: `{fehler}` mit `400`, `401`, `403`, `404`, `409`, `429` (Fehlversuchsbremse: zusätzlich `wartezeitSekunden` im Körper und der Kopf `Retry-After`, [A00046](../A00046-fehlversuchsbremse.md)), `503`; nie `422`, nie Klartext-HTML (I0034, [ADR-0073](../../ADRs/0073-einheitliche-fehlerform-ein-koerper-fehler-ein-erzeugungsort-keine-framework-bindung-an-wegen-ein-allquantor-test-ueber-alle-wege.md)).
- Fehlerform nach ADR-0073: Pflichtfeld `fehler` (Code `<thema>.<grund>`, nennt das Feld), kein `feld`/`details`; Zusatzfelder nur diese: `wartezeitSekunden` (429), `slug` (`board.adresse-vergeben`), `anwendungen`/`aufgaben` (verwendet), `kuerzel` (Stilllegung), `meldung` (Zugangsdaten), `karten` (`spalte.nicht-leer`, Zahl der Plätze der Spalte, [ADR-0078](../../ADRs/0078-spalten-einrichten-ein-weg-je-handlung-id-bleibt-dichte-position-entfernen-nur-ohne-plaetze-obergrenze-50-nur-administrator-mit-sitzung.md)); `eintrag` (Ganzzahl, 0-basiert: Index des fehlerhaften Eintrags in einer Sammelanfrage, nur an Fehlern, die einem Eintrag gehören, [ADR-0098](../../ADRs/0098-sammelanfragen-in-einer-transaktion-ein-rahmen-fuer-alle-sammelwege-gesammelt-aendern-ueber-patch-api-aufgaben-mengenform-mit-den-regeln-des-einzelwegs-sperren-aufsteigend-in-bloecken-fehlerfeld-eintrag-eine-meldung-je-board.md), [A00152](../A00152-sammelrahmen.md)); nie Ausnahmeart, Meldung, Stapel, Pfad, SQL oder eingesandter Wert. Unerwartetes ist 500 `server.fehler`, nie durch Eingabe auslösbar. Durchsetzung: Allquantor-Test [A00121](../A00121-fehlerformpruefung.md), Architekturregel R12 (keine fremde Fehlerform), Start-Wächter für Handlersignaturen.
- Punkt-Segmente im Rohziel (`.`, `..`, auch kodiert) sind vor dem Routing 400 `pfad.ungueltig`, für jedes Ziel ([ADR-0079](../../ADRs/0079-punktsegmente-im-pfad-eine-sperre-am-rand-auf-dem-rohziel-vor-jeder-anderen-pruefung-400-pfad-ungueltig-fuer-jede-adresse-ein-allquantor-test-ueber-alle-wege.md), [A00129](../A00129-punktsegmentsperre.md)); Kestrel würde sie sonst zum Elternweg auflösen.
- Ein Fehlercode je Ursache (Formfehler, nicht angemeldet, nicht erlaubt, nicht gefunden, Konflikt, Grenze, Flut), damit die Oberfläche dieselbe Ursache gleich behandelt.
- Startfehler sind eigene Wege mit fester Liste ([ADR-0011](../../ADRs/0011-start-verweigern-exit-codes-und-reihenfolge.md), Typ `Startcode` in [A00023](../A00023-start.md)): 0 Ende, 1 unerwarteter Fehler, 2 Konfiguration oder Zertifikate, 3 Migration, 4 Port belegt, 5 Datenbank nicht erreichbar; jeweils eine Zeile `kanbanE: Start verweigert (<code>): <text>` auf stderr, kein Port geöffnet (I0002). Codes werden nie umnummeriert.
- Kein stiller Ersatzwert: ein Fehler, der eine Aktion verhindert, wird gemeldet (Antwort oder Meldung in der Oberfläche), nie verschluckt.

## Abweichungen

- `GET /api/boards/{slug}/spalten/{id:int}/karten` mit nicht numerischer Spalte ist 404 `weg.unbekannt` statt 400; behoben mit der Karte zu I0034, falls Frage 1 der ADR-0073 bejaht wird.
- Die Form ist heute Brauch, nicht geprüft: bis A00121, R12 und der Start-Wächter gebaut sind.

## Offene Fragen

- Keine.

## Notizen / Quellen

Durchsetzung (Makro): Integrationstest je Fehlerart am echten Programm (Exit 4 bei belegtem Port, Exit 3 bei gescheiterter Migration, 403 auf fremdes Board, 409 auf doppeltes Kürzel, 503 bei Flut); die Oberfläche zeigt die Meldung aus `{fehler}` wörtlich (I0072: „Keine Verbindung zum Server — nichts geändert.").
