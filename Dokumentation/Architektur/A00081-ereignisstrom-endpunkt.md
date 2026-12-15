---
id: A00081
name: Ereignisstrom-Endpunkt
code: KanbanE.Web/Strom/Stromendpunkt
ebene: Komponente
eltern: A00003
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/Strom/
verwandt:
  - A00080
  - A00084
  - A00015
domaene: []
---

# Ereignisstrom-Endpunkt

## Verantwortung

Der Endpunkt hält je Anfrage einen Server-Sent-Events-Strom zu einem Board offen, bis die Verbindung, das Recht oder der Server endet.

## Schnittstellen

- eingehend: `GET /api/ereignisse?board=<slug>` → `200 text/event-stream` (`Cache-Control: no-store`, `retry: 2000`); je Ereignis `id`, `event` (Art) und `data` `{id, art, board, zeit}` **ohne Inhalt**; Herzschlag als Kommentarzeile alle 20 s; 401 ohne Anmeldung, 404 `board.nicht-gefunden` für nicht sichtbare oder unbekannte Boards (derselbe Rumpf), 400 ohne `board`, 503 mit `Retry-After` ab dem elften offenen Strom desselben Benutzers
- Soll (I0017, ADR-0045): unter der Passwortpflicht ist der Weg gesperrt (403 `passwort.wechsel-erforderlich` vor den Köpfen des Stroms); der Herzschlag-Test liest `MussPasswortAendern` der Sitzung mit und beendet den Strom, falls es gesetzt ist (Tiefenverteidigung: das Merkmal wird nur zusammen mit dem Löschen aller Sitzungen gesetzt)
- ausgehend: `Anmelden` und `Abmelden` am [A00080 Ereignisverteiler](A00080-ereignisverteiler.md); `FindeSichtbaresAsync` an [A00015 Rechte](A00015-rechte.md) beim Verbinden und bei jedem Herzschlag
- eingehend (I0087, ADR-0046): trifft ein Weckruf `recht.gewaehrt|geaendert|entzogen` ein, läuft die Sichtbarkeitsprüfung des Herzschlags **sofort**; ist das Board nicht mehr sichtbar, schreibt der Strom einen Schlussrahmen `event: zugriff.beendet` (ohne Inhalt) statt des Weckrufs und endet mit Grund `recht` — in unter 1 s, nicht erst beim nächsten Herzschlag; sonst geht der Weckruf durch
- Soll (I0238, [ADR-0068](../ADRs/0068-ereignisstrom-mit-key-oeffnen-per-auchmitkey-herzschlag-und-rechtepruefung-ueber-eine-ausweispruefung-ohne-vermerk-und-zwischenspeicher-widerruf-spaetestens-am-herzschlag-schlussrahmen-nur-solange-der-ausweis-lebt-letzte-nutzung-nur-beim-oeffnen.md)): `.AuchMitKey()`; der Herzschlag und jede `recht.*`-Prüfung gehen über [A00115 Ausweisprüfung](A00115-ausweispruefung-im-strom.md) (Sitzung über `IdHash`, Key über `KeyId`, ohne Vermerk, ohne Zwischenspeicher); Grund `key` (Widerruf, Benutzer gelöscht) und `passwortpflicht` enden **ohne** Schlussrahmen spätestens am nächsten Herzschlag, `zugriff.beendet` bleibt dem Grund `recht` (Ausweis lebt); das Öffnen vermerkt die Nutzung, der Herzschlag nie; Plätze 10 je Benutzer gemeinsam; `strom.geoeffnet|beendet` tragen `zugang` und beim Key die `keyId`
- eingehend (I0085, [ADR-0069](../ADRs/0069-board-archivieren-und-zurueckholen-zustand-als-spalte-archiviert-heisst-verborgen-eine-quelle-der-aktivitaet-mit-waechter-nur-administrator-mit-sitzung-eigene-seite-der-archivierten.md)): trifft ein Weckruf `board.archiviert` ein, läuft die Sichtbarkeitsprüfung wie bei `recht.*` **sofort**; das Board ist nicht mehr sichtbar, also Schlussrahmen `zugriff.beendet` ohne Grund und Ende mit Grund `recht`, für jeden offenen Strom des Boards, auch den des Archivierenden; `board.zurueckgeholt` wird nicht gemeldet ([A00116](A00116-board-archivieren.md))
- ausgehend: der Strom endet bei `RequestAborted`, `ApplicationStopping`, Überlauf des Abos oder entfallenem Recht; Protokollzeilen `strom.geoeffnet` und `strom.beendet` (Grund) über [X00001](Aspekte/X00001-logging-und-diagnose.md)

## Abhaengigkeiten

- [A00080 Ereignisverteiler](A00080-ereignisverteiler.md)
- [A00015 Rechte](A00015-rechte.md)
- [A00003 Host und API](A00003-host-und-api.md)

## Entscheidungen

- [ADR-0069: Board archivieren und zurückholen](../ADRs/0069-board-archivieren-und-zurueckholen-zustand-als-spalte-archiviert-heisst-verborgen-eine-quelle-der-aktivitaet-mit-waechter-nur-administrator-mit-sitzung-eigene-seite-der-archivierten.md) — Akzeptiert, 2026-12-09 (Strom endet beim Archivieren)
- [ADR-0007: Rechteprüfung an einer Stelle und Ereignisstrom](../ADRs/0007-rechtepruefung-und-ereignisstrom.md) — Akzeptiert, 2026-11-28
- [ADR-0068: Ereignisstrom mit Key](../ADRs/0068-ereignisstrom-mit-key-oeffnen-per-auchmitkey-herzschlag-und-rechtepruefung-ueber-eine-ausweispruefung-ohne-vermerk-und-zwischenspeicher-widerruf-spaetestens-am-herzschlag-schlussrahmen-nur-solange-der-ausweis-lebt-letzte-nutzung-nur-beim-oeffnen.md) — Akzeptiert, 2026-12-08
- [ADR-0030: Info-Bereich am Board](../ADRs/0030-info-bereich-am-board-text-je-board-eigener-markdown-renderer-live-ueber-den-gemeinsamen-ereignisstrom-und-lage-je-betrachter.md) — Akzeptiert, 2026-11-30

## Offene Fragen

- Keine; der Strom über alle sichtbaren Boards (ohne `board`) gehört zu I0070/I0159, die Einstellung der Grenzen ist mit I0047 entschieden ([ADR-0115](../ADRs/0115-flut-begrenzen-gleitendes-fenster-je-key-nach-dem-ausweis-vor-wer-kopf-und-koerper-ein-503-ohne-orakel-grenzen-als-startkonfiguration-stromgrenze-wird-einstellung-sitzungen-ungezaehlt.md)), gebaut mit der Karte.

## Notizen / Quellen

Die Sichtbarkeit wird beim Verbinden und beim Herzschlag geprüft, nicht je Ereignis: das Ereignis trägt keinen Inhalt, das Lesen prüft frisch — ein entzogenes Recht beendet den Strom nach bis zu 20 s (verfeinert ADR-0007, ändert es nicht). Höchstens 10 Ströme je Benutzer — Standard, seit I0047 Einstellung `benutzer-stroeme` (1–100), Soll nach [ADR-0115](../ADRs/0115-flut-begrenzen-gleitendes-fenster-je-key-nach-dem-ausweis-vor-wer-kopf-und-koerper-ein-503-ohne-orakel-grenzen-als-startkonfiguration-stromgrenze-wird-einstellung-sitzungen-ungezaehlt.md), [A00173](A00173-flutgrenzen.md). Kestrel handelt über HTTPS `h2` aus; ein Browser hält eine Verbindung mit höchstens 100 gleichzeitigen Strömen, bei 10 je Benutzer nie erreicht (Probe: 100 von 120 verbinden, 20 warten).

Probe (ADR-0030): ohne Bindung an `ApplicationStopping` dauert `StopAsync` mit einem offenen Strom 30 002 ms (Abschaltfrist), mit Bindung 1 ms.

Erster Test (Integration gegen das echte Programm, Wegwerf-Instanz): `mi` öffnet den Strom auf „Entwicklung“, ein zweiter Benutzer ohne Recht auf „Personal“ bekommt 404 mit gleichem Rumpf wie bei unbekannter Adresse; ein `PUT …/info` → `info.geaendert` im Strom in unter 1 s; Server stoppen mit drei offenen Strömen in unter 2 s; der elfte Strom → 503 mit `Retry-After`; Recht entziehen → Strom endet beim nächsten Herzschlag (im Test 1 s). Ersetzte Provider: Herzschlag-Takt, Uhr.

Betrieb: Fehlerpfad — ein verlorener Strom räumt sein Abo selbst weg (`finally`); die Sicht erkennt den Abriss (`EventSource` verbindet neu, I0071 zeigt ihn an). Kein Inhalt, keine Boardadresse in Fehlerzeilen außer der Board-Id.
