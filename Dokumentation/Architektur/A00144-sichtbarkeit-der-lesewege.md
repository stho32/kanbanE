---
id: A00144
name: Sichtbarkeit der Lesewege
code: KanbanE.Web/Api/Wegmetadaten.cs
ebene: Komponente
eltern: A00003
repo: kanbanE
status: Geplant
herkunft: code
quellen:
  - Source/KanbanE.Web/Api/Wegmetadaten.cs
  - Source/KanbanE.Web/Api/Wegliste.cs
  - Source/KanbanE.BL/Boards/Rechte/Sichtbarkeitsfilter.cs
  - Source/KanbanE.BL/Boards/Rechte/RechteRepository.cs
  - Source/KanbanE.BL/Boards/Platzierung/PlatzRepository.cs
  - Source/KanbanE.BL/Aufgaben/Lesen/AufgabeLesen.cs
  - Source/KanbanE.BL.Tests/Architektur/BoardzustandFilterSqlTests.cs
verwandt:
  - A00015
  - A00053
  - A00081
  - A00131
domaene: []
---

# Sichtbarkeit der Lesewege

## Verantwortung

Der Baustein macht die Reichweite jedes Lesewegs der API (Board, Aufgabe, Menge der sichtbaren Boards, Instanz, jeder Angemeldete, eigene Daten, anonym) zur Pflichtangabe des Wegs und prüft an der Ausgabe, dass ein Benutzer ohne Recht nichts von einem verborgenen Board erfährt; entschieden wird weiter allein in den Interactors über [A00015 Rechte](A00015-rechte.md).

## Schnittstellen

- eingehend (Soll, I0090, [ADR-0089](../ADRs/0089-nur-sichtbares-ueberall-jeder-weg-auch-jeder-lesende-nennt-seine-wirkung-nicht-sichtbar-heisst-404-wie-nicht-vorhanden-ein-sichtbarkeitstest-liest-jede-ausgabe-mit-marker-und-differenz.md)): dieselbe Pflichtangabe `wirkung` wie bei den Schreibwegen (Soll aus I0089, ADR-0088, Baustein A00143 im Zweig `karte/89`), ausgedehnt auf `GET` mit den Werten `board`, `aufgabe`, `sichtbare`, `instanz`, `offen`, `eigen`, `anonym`; `GET /api/endpunkte` nennt sie je Weg
- ausgehend (Soll): Startprüfung — ein Weg ohne Wirkung verweigert den Start; Fangweg und Dateiausgabe sind ausgenommen
- Test (Soll): Sichtbarkeitstest S1–S6 (Adresse gleich nicht vorhanden, Mengen und Zähler, Strom, Markerscan über alle `GET`, Differenz mit und ohne verborgenes Board, Entzug) und Browserprobe mit Markerscan der Seite; feste Liste der bewussten Ausnahmen (unten)
- nicht Sache dieses Bausteins: die Sichtbarkeit selbst (`Sichtbarkeitsfilter`, `RechteRepository.FindeSichtbaresAsync`, `PlatzRepository.LiesSichtbareDerAufgabeAsync`), der Strom ([A00081](A00081-ereignisstrom-endpunkt.md)), die Zugangsgrenze Sitzung/Key ([A00111](A00111-key-zugang-an-den-datenwegen.md))

## Abhaengigkeiten

- [A00015 Rechte](A00015-rechte.md)
- [A00003 Host und API](A00003-host-und-api.md)
- [A00062 API-Beschreibung](A00062-api-beschreibung.md)

## Entscheidungen

- [ADR-0089: Nur Sichtbares, überall](../ADRs/0089-nur-sichtbares-ueberall-jeder-weg-auch-jeder-lesende-nennt-seine-wirkung-nicht-sichtbar-heisst-404-wie-nicht-vorhanden-ein-sichtbarkeitstest-liest-jede-ausgabe-mit-marker-und-differenz.md) — Akzeptiert, 2026-12-12 (Wirkung für jeden Weg; nicht sichtbar heißt 404; Sichtbarkeitstest mit Marker und Differenz)

## Offene Fragen

- Das Fertig-Kriterium von I0090 sagt 403 für den direkten Aufruf, der Bestand antwortet 404 (kein Existenzorakel): Frage 1 an den PO in ADR-0089, Empfehlung 404.
- Ereignisnummer und globale Aufgabennummern als bekannter Seitenkanal: Frage 2 an den PO, Empfehlung akzeptieren.

## Notizen / Quellen

**Inventur der Lesewege (Bestand, `main` 8475fe4e, 35 `MapGet`; Sichtbarkeit belegt durch Lesen, nicht durch Abtastung)**

| Gruppe | Weg | Sichtbarkeit entschieden in | Nicht sichtbar |
|---|---|---|---|
| board | `GET /api/boards/{slug}` | `BoardAnsehen.cs:21` → `RechteRepository.FindeSichtbaresAsync` | 404 `board.nicht-gefunden` |
| board | `GET /api/boards/{slug}/spalten/{id}/karten` | `KartenSeiteLesen.cs:29` | 404 `board.nicht-gefunden` |
| board | `GET /api/boards/{slug}/info` | `BoardInfoLesen.cs:13` | 404 |
| board | `GET /api/boards/{slug}/transkripte` | `BoardTranskriptLesen.cs:22` | 404 |
| board (Stufe Administrator) | `GET /api/boards/{slug}/rechte` | `RechteLesen.cs:14`, Stufe `:20` | 404 `board.unbekannt`; sichtbar, aber kein Administrator: 403 |
| board (Stufe Administrator) | `GET /api/boards/{slug}/loeschfolgen` | `Boardloeschzugang.cs:57-66` unter der Sperre | 404 `board.unbekannt`; sichtbar, kein Administrator: 403 |
| board (Strom) | `GET /api/ereignisse?board=` | `BoardstromAbonnieren.cs:27` (zweimal: vor und nach dem Abonnieren), Herzschlag und `recht.*` | 404 ohne Strom; Entzug: Schlussrahmen `zugriff.beendet` |
| aufgabe | `GET /api/aufgaben/{guid}` | `AufgabeLesen.cs:50` → `PlatzRepository.LiesSichtbareDerAufgabeAsync`; Rückverweis `:75-82` | 404 `aufgabe.nicht-gefunden` (auch Adresse im eigenen Kreis) |
| aufgabe | `GET /api/aufgaben/{guid}/kommentare` | `KommentareLesen.cs:45` | 404 `aufgabe.nicht-gefunden` |
| sichtbare | `GET /api/boards` (Liste, `q`, Sortierung, Seite) | `Sichtbarkeitsfilter.QuelleFuerSuperadmin` / `QuelleMitBoardrecht` (`BoardsuchRepository.cs:32-33`); „zuletzt benutzt“ `BoardnutzungRepository.cs:29` | nicht in der Menge, `gesamt` zählt nur Sichtbare |
| sichtbare | `GET /api/board-uebersicht` (Rolle, Kartenzahl, Archivzahl) | `BoarduebersichtRepository.cs:82-84`, `BoardarchivAnzahlRepository.cs:10` | nicht in der Menge |
| sichtbare | `GET /api/archivierte-boards` | `ArchivierteBoardsRepository.cs:14` (Administrator oder Superadmin) | nicht in der Menge |
| instanz (Superadmin) | `GET /api/benutzer`, `/api/benutzer/{kuerzel}/verlauf`, `/api/nummernkreise` (nennt alle Boardtitel), `/api/ablage`, `/api/personen/{kuerzel}/kuerzel-folgen`, `/api/anwendungen/{kuerzel}/kuerzel-folgen` (zählt Aufgaben aller Boards) | `Instanzrecht` vor dem Lesen | 403 `recht.fehlt` |
| offen (jeder Angemeldete, keine Boardinhalte) | `GET /api/benutzer-suche`, `/api/personen`, `/api/personen-suche`, `/api/signale`, `/api/klassen`, `/api/anwendungen` (Liste und Einzel), `/api/git-remotes`, `/api/transkripte/vorgabe` | Verzeichnisse der Instanz | — |
| eigen | `GET /api/wer`, `GET /api/wer/keys` | Aufrufer | — |
| anonym | `GET /`+Dateien, `/api/endpunkte` (3 Wege), `/api/instanz`, `/api/zertifikat` | — | — |

Wege der noch nicht gemergten Zweige (`karte/77` Klassen des Boards, `/78` Anwendungen je Board, `/79` Termine, `/80` und `/81` Berichte, `/82` Transkripte): jeder trägt beim Merge die Wirkung `board` (oder `sichtbare`) und erscheint in der Welt des Tests.

**Feste Liste der bewussten Ausnahmen (Soll, Begründung je Zeile; Frage 2 an den PO):**

| Ausnahme | Grund |
|---|---|
| Ereignisnummer `data.id` im Strom | globale Sequenz `dbo.EreignisNr`; Lücken zeigen Schreibaktivität anderswo, keinen Inhalt |
| Nummer einer Aufgabe in einem **globalen** Nummernkreis (R00100) | der Kreis läuft über mehrere Boards; Lücken zeigen Aufgaben fremder Boards, keinen Titel |
| Personen, Benutzer-Suche, Klassen, Signale, Anwendungen, Remotes, Transkriptvorgabe | instanzweite Verzeichnisse für jeden Angemeldeten (R00054); heute ohne Bezug zu einem Board (nach `karte/77` und `/78` wird die Klassen- und Anwendungsliste je Board gelesen und fällt unter `board`) |

**Erster Test (Acceptance, echtes Programm, eigene Test-Datenbank):** Welt „Entwicklung“ (`jb` eingeladen) und „Personal“ (`jb` ohne Recht) mit einem Marker in jedem Textfeld, eine Aufgabe auf beiden Boards; `GET /api/boards?q=<Marker>` als `jb` ⇒ 200 mit `eintraege` leer und `gesamt` 0, derselbe Aufruf als `mi` ⇒ ein Eintrag; `GET /api/boards/personal` als `jb` ⇒ Antwort byte-gleich der für `/api/boards/gibt-es-nicht` (bis auf Datum und Anfragekennung). Ersetzte Provider: keine, echter Einstieg.

**Betrieb:** Start verweigert einen Weg ohne Wirkung (Fehlerpfad: `StartVerweigertException` mit dem Namen des Wegs); kein neuer Container, keine Konfiguration.

**Body-Grenze:** nicht anwendbar — die Lesewege lesen keinen Anfragekörper; die Wirkung ist Metadatum, keine neue Eingabe.
