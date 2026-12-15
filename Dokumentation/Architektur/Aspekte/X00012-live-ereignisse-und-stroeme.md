---
id: X00012
name: Live-Ereignisse und Ströme
art: Aspekt
geltung: Makro
befund: Uneinheitlich
hausantwort: ""
betrifft:
  - A00026
  - A00055
  - A00079
  - A00080
  - A00081
  - A00084
  - A00099
  - A00100
  - A00173
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Ereignisse/IEreignisverteiler.cs
  - Source/KanbanE.Web/Start/Webanwendung.cs
  - Dokumentation/ADRs/0007-rechtepruefung-und-ereignisstrom.md
  - Dokumentation/ADRs/0030-info-bereich-am-board-text-je-board-eigener-markdown-renderer-live-ueber-den-gemeinsamen-ereignisstrom-und-lage-je-betrachter.md
---

# Live-Ereignisse und Ströme

## Hausantwort

Keine — der Katalog lässt das je System entscheiden; entschieden ist es in [ADR-0007](../../ADRs/0007-rechtepruefung-und-ereignisstrom.md) (Richtung) und [ADR-0030](../../ADRs/0030-info-bereich-am-board-text-je-board-eigener-markdown-renderer-live-ueber-den-gemeinsamen-ereignisstrom-und-lage-je-betrachter.md) (Strom-Kern): Server-Sent Events, ein Verteiler im Prozess, Ereignisse als Weckruf ohne Inhalt.

## Systemantwort

- **Ein Verteiler, ein Strom.** Jede schreibende Integration meldet ihr Ereignis **nach dem Commit** an dieselbe `IEreignisverteiler`-Instanz ([A00080](../A00080-ereignisverteiler.md)); `GET /api/ereignisse?board=<slug>` ([A00081](../A00081-ereignisstrom-endpunkt.md)) reicht es an die offenen Ströme dieses Boards. Kein Nachspielen: nach einem Abriss verbindet die Sicht neu und liest nach ([A00084](../A00084-strom-anschluss-der-oberflaeche.md)).
- **Das Ereignis trägt keinen Inhalt** (`id`, `art`, `board`, `zeit`); die Sicht liest über ihre Lese-API nach, die die Rechte frisch prüft. Ein entzogenes Recht beendet den Strom beim nächsten Herzschlag (20 s).
- **Grenzen**: Abo-Kanal 32 Plätze (voll heißt Abo schließen), höchstens 10 Ströme je Benutzer (503 `Retry-After`; Standard, seit I0047 Einstellung `benutzer-stroeme`, [ADR-0115](../../ADRs/0115-flut-begrenzen-gleitendes-fenster-je-key-nach-dem-ausweis-vor-wer-kopf-und-koerper-ein-503-ohne-orakel-grenzen-als-startkonfiguration-stromgrenze-wird-einstellung-sitzungen-ungezaehlt.md)), Herzschlag 20 s, der Strom hängt an `RequestAborted` und `ApplicationStopping`.
- Ereignisse ohne Historienzeile (Bedienzustand, überschreibbarer Inhalt) tragen ihre `Nr` aus `dbo.EreignisNr` und werden gemeldet wie die übrigen (`aufgabe.umgeordnet`, `info.geaendert`).
- **Ereignisse einer Aufgabe auf mehreren Boards** ([ADR-0048](../../ADRs/0048-aufgabenfenster-dialog-ueber-dem-board-eine-leseantwort-je-aufgabe-patch-mit-freiwilliger-version-verweise-per-primaerschluessel-und-meldung-je-board.md), Entscheidung 7): die Integration liest in der Transaktion die Boards der Aufgabe und meldet nach dem Commit je Board einmal `aufgabe.geaendert` (Weckruf mit `aufgabe`); eine Aufgabe ohne Board meldet nichts, bis der Strom über alle sichtbaren Boards (I0159) kommt.

## Abweichungen

- A00055, `Source/KanbanE.Web/Start/Webanwendung.cs` (`BindeEndpunkteAn`): `BoardAnlegen`, `AufgabeAnlegen` und `KarteBewegen` bekommen je ein eigenes `new LeererEreignisverteiler()` — es gibt keinen gemeinsamen Verteiler und keinen Strom; eine Änderung erreicht heute keine zweite Sicht.
- A00026: `IEreignisverteiler` hat nur die Umsetzung „macht nichts“ im Host und eine aufzeichnende im Integrationstest; die Umsetzung für den Strom entsteht mit [ADR-0030](../../ADRs/0030-info-bereich-am-board-text-je-board-eigener-markdown-renderer-live-ueber-den-gemeinsamen-ereignisstrom-und-lage-je-betrachter.md).

## Offene Fragen

- Keine; der Strom über alle sichtbaren Boards (I0159), die Ereignisse der Karten (I0070), der sichtbare Abriss (I0071) und die Einstellung der Grenzen (I0047) ergänzen den Kern.

## Notizen / Quellen

Durchsetzung (Makro): (a) Integrationstest über den echten Programmstart — `PUT …/info` und ein Kartenzug erreichen **denselben** offenen Strom, ein Strom auf ein anderes Board bekommt keines; Mutant „`new LeererEreignisverteiler()` an einer Stelle“ → rot; (b) aufzeichnender Verteiler sieht die Zeile beim Aufruf (nach dem Commit), je geändertem Text genau ein Aufruf, je 409, 503, 400 keiner; (c) Test „Server stoppen mit offenen Strömen unter 2 s“ (Mutant: Bindung an `ApplicationStopping` entfernt → 30 s); (d) Überlauf schließt das Abo, kein Wachstum; (e) Review-Punkt des architektur-reviewer bei jeder neuen Ereignisart: Weckruf ohne Inhalt. Probe: ADR-0030, Abschnitt „Erprobt“.
