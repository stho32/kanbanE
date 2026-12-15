---
id: A00156
name: Agentensperre der Board-Einstellungen
code: KanbanE.Web/Anmeldung/Anmeldepflicht.cs
ebene: Komponente
eltern: A00022
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.Web/Anmeldung/Anmeldepflicht.cs
  - Source/KanbanE.Web/Anmeldung/Keyfreigabe.cs
  - Source/KanbanE.Web/Api/Wirkungen.cs
  - Source/KanbanE.Web/Api/Wegtransformer.cs
  - Source/KanbanE.Web/Api/Werangabe.cs
  - Source/KanbanE.BL/Wege/Wegwirkung.cs
  - Source/KanbanE.BL/Benutzer/AngemeldeterBenutzer.cs
  - Source/KanbanE.BL/Boards/Einstellungen/Boardeinstellungszugang.cs
  - Source/KanbanE.BL.Tests/Architektur/HandelndePersonTests.cs
  - Source/KanbanE.AcceptanceTests/Testsprache/Api/FalscheMethode.Keys.cs
verwandt:
  - A00015
  - A00111
  - A00120
  - A00143
  - A00127
  - A00133
  - A00137
domaene:
  - D00018
  - D00019
  - D00009
---

# Agentensperre der Board-Einstellungen

## Verantwortung

Die Komponente verbietet einem Agenten, die Einstellungen eines Boards zu ändern, an einer Stelle und vor dem Lesen des Körpers: Einstellung ist, was die Wirkung eines Wegs als Schreibweg der Art Board mit Mindeststufe administrator nennt; Agent ist, wer mit einem Key und dem Kopf `X-KanbanE-Wer` als aktiver Agent handelt.

## Schnittstellen

- eingehend: `Anmeldepflicht.PruefeZulassungAsync` nach der Auflösung des Kopfes ([A00120](A00120-handelnde-person.md)): `Wegwirkung.IstEinstellung` (Art `Board`, Mindeststufe `administrator`, Schreibweg) und `AngemeldeterBenutzer.HandeltAlsAgent` (`Zugang == Key` und `Handelnde != null`) ⇒ `Zulassung.Abgewiesen(403, "agent.einstellung-gesperrt")` ([ADR-0101](../ADRs/0101-board-einstellungen-fuer-agenten-gesperrt-sperre-folgt-der-wirkung-in-der-anmeldepflicht-key-als-eigene-person-richtet-spalten-klassen-termine-und-rechte-ein-ein-praedikat-zweites-schloss.md))
- Reihenfolge: 401 → 403 `anmeldung.sitzung-erforderlich` (Weg nimmt keinen Key) → 403 Passwortpflicht → 400/403 `wer.*` → **403 `agent.einstellung-gesperrt`** → Weg (Herkunft, Pfad 400, Sicht 404, Recht 403, Typ 415, Größe 413, Form 400); die Sperre hängt nur an Kopf und Wirkung, nie am Board: byte-gleiche Antwort für sichtbare, unsichtbare, archivierte und unbekannte Boards
- eingehend (zweites Schloss): `Boardeinstellungszugang.DarfEinrichten(benutzer)` = Sitzung oder (Key und nicht `HandeltAlsAgent`), vor Adresse und Körper; Ausgang für einen Agenten ist der bestehende `SitzungErforderlich`; `RechtSetzen` und `RechtEntziehen` tragen einen werfenden Wächter mit demselben Prädikat
- ausgehend: die Beschreibung ([A00062](A00062-api-beschreibung.md)): `Wegtransformer.ErgaenzeAbweisungen` nennt 403 `agent.einstellung-gesperrt` an jedem Weg mit Key-Zugang und `IstEinstellung`, `Werangabe.Regeln` ein Satz; kein neues Feld der Kurzform
- ausgehend: Protokoll `anfrage.abgewiesen` mit Grund `agent.einstellung-gesperrt` und `KeyId`, `VermerkeNutzungAsync` ohne Person (A00110)
- Regel der Öffnung: jede Einstellung, die ein Key als eigene Person ändern darf, trägt `.AuchMitKey()` und steht in der festen Liste von `FalscheMethode.Keys.cs`; Bestand ab I0046: Spalten, Klassen, Termine, Rechte (13 Wege, [A00111](A00111-key-zugang-an-den-datenwegen.md)); alle anderen Einstellungswege bleiben nur Sitzung

## Einstellungswege (Stand `main` 77e730e6, Wirkung `BoardAdministrator`, schreibend)

| Gruppe | Wege | Key als eigene Person ab I0046 |
|---|---|---|
| Spalten ([A00127](A00127-spalten-einrichten.md)) | POST Sammlung, PUT `…/name`, PUT `…/stelle`, DELETE | ja (4) |
| Klassen ([A00133](A00133-boardklassen.md)) | POST, PUT, DELETE, PUT `klassenquelle` | ja (4) |
| Termine ([A00137](A00137-board-termine.md)) | POST, PUT, DELETE | ja (3) |
| Rechte ([A00015](A00015-rechte.md)) | PUT, DELETE `…/rechte/{kürzel}` | ja (2), PO-Frage 1 in ADR-0101 |
| Titel, Archivieren, Zurückholen, Löschen, Duplizieren, Fever, Berichtsbasis, Transkripte, Anwendungen binden und lösen | 14 Wege | nein, nur Sitzung |

Nicht Einstellung: Info-Text und Karten (Mindeststufe `bearbeiten`), Instanzvorgaben (Wirkung `Instanz`, nie Key), Rechte lesen und Löschfolgen (lesend).

## Abhaengigkeiten

- [A00022 Einrichtungssperre und Sitzung im Host](A00022-einrichtungssperre-und-sitzung-im-host.md) (Eltern; `Anmeldepflicht`)
- [A00120 Handelnde Person](A00120-handelnde-person.md) (liefert `Handelnde`), [A00143 Wirkung der Schreibwege](A00143-wirkung-der-schreibwege.md) (liefert die Wirkung)
- [A00111 Key-Zugang an den Datenwegen](A00111-key-zugang-an-den-datenwegen.md) (liefert die Freigabe je Weg)

## Entscheidungen

- [ADR-0101: Board-Einstellungen für Agenten gesperrt](../ADRs/0101-board-einstellungen-fuer-agenten-gesperrt-sperre-folgt-der-wirkung-in-der-anmeldepflicht-key-als-eigene-person-richtet-spalten-klassen-termine-und-rechte-ein-ein-praedikat-zweites-schloss.md) — Akzeptiert, 2026-12-15 (I0046)

## Offene Fragen

- Rechte für den Key als eigene Person öffnen? Empfehlung ja, wie das Kriterium (ADR-0101, Frage 1 an den PO).
- Die übrigen Einstellungswege öffnen? Empfehlung nein in I0046 (Frage 2).

## Notizen / Quellen

**Ist** (main 77e730e6): jeder Einstellungsweg ist für jeden Key zu (403 `anmeldung.sitzung-erforderlich`), das Verbot für Agenten ist ein Nebeneffekt; ein Key als eigene Person kann keine Einstellung ändern. **Soll**: die Sperre folgt der Wirkung, vier Gruppen sind für den Key als eigene Person offen.

Datenhoheit: keine Tabelle, keine Migration. **Invarianten**: (1) Rechte, Sichtbarkeit und `Instanzrecht` lesen `HandeltAlsAgent` nie (Architekturtest, erlaubte Liste leer; #44 und #45 tragen ihre Stelle mit Begründung ein); (2) die Sperre hängt nie am Board; (3) ein Weg mit der Wirkung `BoardAdministrator` und `.AuchMitKey()` ist für Agenten gesperrt, ohne dass der Weg es sagt; (4) die Grenzen der Beschreibung (24 576 B Kurzform, 49 152 B Vollform) werden nie angehoben.

Betriebsfragen: kein Start- oder Gesundheitsschritt, keine Konfiguration; Fehlerpfad wie bei der Auflösung des Kopfes (Datenbank nicht erreichbar ⇒ 503); keine Abfrage mehr je Aufruf. Erster Test siehe ADR-0101 „Erster Test“ (Wegwerf-Host mit Zählern, Nähte `Schluesselaufloesung` und `Handelndenaufloesung`). Nachbarn: #44 WIP-Grenze für Agenten und #45 Spalten mit Eigentümer Mensch lesen dasselbe Prädikat im Baustein; #36 Sammelanfragen und #39 Idempotent anlegen berühren die Sperre nicht (Wirkung `Aufgabe`), ein künftiger Sammelweg über Einstellungen trüge `BoardAdministrator` und wäre gesperrt.
