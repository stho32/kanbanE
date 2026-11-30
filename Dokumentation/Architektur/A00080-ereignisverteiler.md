---
id: A00080
name: Ereignisverteiler
code: KanbanE.Web/Strom/Ereignisverteiler
ebene: Komponente
eltern: A00003
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/Strom/
verwandt:
  - A00026
  - A00081
  - A00079
domaene: []
---

# Ereignisverteiler

## Verantwortung

Der Ereignisverteiler reicht jedes nach dem Commit gemeldete Ereignis an die offenen Ströme des betroffenen Boards weiter.

## Schnittstellen

- eingehend: `IEreignisverteiler.MeldenAsync(GeschriebenesEreignis)` aus jeder schreibenden Integration, erst nach dem Commit ([A00026](A00026-ereignisse.md)); der Verteiler entscheidet nichts über Rechte
- eingehend: `Anmelden(boardId, benutzerId)` → Abo mit begrenztem Kanal (32 Plätze), `Abmelden(abo)` aus [A00081](A00081-ereignisstrom-endpunkt.md)
- ausgehend: je Abo `TryWrite` auf den Kanal; ist er voll, wird das Abo geschlossen (der Strom endet, die Sicht verbindet neu und liest nach) — nie unbegrenztes Puffern

## Abhaengigkeiten

- [A00026 Ereignisse](A00026-ereignisse.md) (die Schnittstelle `IEreignisverteiler` und `GeschriebenesEreignis`)
- [A00003 Host und API](A00003-host-und-api.md)

## Entscheidungen

- [ADR-0007: Rechteprüfung an einer Stelle und Ereignisstrom](../ADRs/0007-rechtepruefung-und-ereignisstrom.md) — Akzeptiert, 2026-11-28
- [ADR-0030: Info-Bereich am Board](../ADRs/0030-info-bereich-am-board-text-je-board-eigener-markdown-renderer-live-ueber-den-gemeinsamen-ereignisstrom-und-lage-je-betrachter.md) — Akzeptiert, 2026-11-30

## Offene Fragen

- Keine; der Strom über alle sichtbaren Boards (I0159) und die Ereignisse der Karten (I0070) ergänzen den Verteiler ohne Umbau.

## Notizen / Quellen

**Eine** Instanz je Prozess, in `Webanwendung.BindeEndpunkteAn` einmal erzeugt und allen Integrationen injiziert (heute erzeugt jede ihren `LeererEreignisverteiler`, siehe [X00012](Aspekte/X00012-live-ereignisse-und-stroeme.md)). Abos in einer `ConcurrentDictionary`; Reihenfolge je Abo bleibt die der Meldung. Kein Nachspielen, kein Puffer über den Kanal hinaus (ADR-0007).

Probe (ADR-0030): 100 Abos auf Loopback, 10 000 Ereignisse in Salven, Latenz Melden bis Lesen p95 5,7 ms; nach dem Abbruch der Clients 0 Abos nach höchstens 20 ms; 200 000 Ereignisse an einen nie lesenden Abonnenten → ein Überlauf, Abo entfernt.

Erster Test (Einheit, ohne HTTP): zwei Abos auf Board 1, eines auf Board 2; ein Ereignis für Board 1 → Kanäle 1 und 2 je eins, Kanal 3 keines; 33 Ereignisse an einen nie lesenden Abonnenten → Abo geschlossen (Zähler), die anderen unberührt. Ersetzte Provider: keine (rein im Speicher).

Betrieb: kein Start, keine Konfiguration; Protokoll nur über den Endpunkt ([A00081](A00081-ereignisstrom-endpunkt.md)).
