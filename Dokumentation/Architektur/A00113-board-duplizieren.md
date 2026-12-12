---
id: A00113
name: Board duplizieren
code: KanbanE.BL/Boardkopie
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Boardkopie/
  - Source/KanbanE.Web/Boards/Boardkopieendpunkt.cs
verwandt:
  - A00024
  - A00025
  - A00015
  - A00026
  - A00079
  - A00109
  - A00111
  - A00119
domaene: []
---

# Board duplizieren

## Verantwortung

Das Topic Boardkopie legt aus einem Board, dessen Administrator der Aufrufer ist (oder als Superadmin), in einer Transaktion ein neues Board mit derselben Struktur und denselben Einstellungen an, ohne Aufgaben, Rechte und Verlauf; es besitzt keine Tabelle und keine Fachregel außer der Reihenfolge der Kopierschritte.

## Schnittstellen

- eingehend: `BoardDuplizieren.AusfuehrenAsync(benutzer, vorlageSlug, rohtitel, ct)` → `Dupliziert | TitelAbgewiesen | SlugVergeben | VorlageUnbekannt | RechtFehlt | OhneZugang` aus `POST /api/boards/{slug}/kopien` `{titel}` → `201` mit `Location` und dem Rumpf von `POST /api/boards` plus `vorlage`; `404 board.nicht-gefunden` (nicht sichtbar), `403 recht.fehlt` (sichtbar, aber nicht Administrator der Vorlage und kein Superadmin), `400 board.titel-…`, `409 board.adresse-vergeben`, `413`, `415`; Reihenfolge: 401 → 415 → 413 → 400 → 404 → 403 → 409; nur Sitzung (kein `.AuchMitKey()`, mit Key `403 anmeldung.sitzung-erforderlich`, [ADR-0066](../ADRs/0066-board-duplizieren-struktur-ohne-aufgaben-und-rechte-eigener-kreis-eine-transaktion-unter-sperre-topic-boardkopie-schemawaechter-sehen-genuegt-nur-sitzung.md) Entscheidung 5); Recht: Administrator der Vorlage oder Superadmin (Prüfung im Interactor in der Sperre der Vorlagenzeile); Einstieg in der Oberfläche („Duplizieren …“ im Umschalter) nur für diese beiden
- ausgehend, je Teil beim Besitzer (eine `INSERT … SELECT`-Anweisung, Abbildung alt→neu der Spalten als Parameter):
  - [A00024 Boards](A00024-boards.md): `BoardRepository.BoardEinfuegenAsync` (Bestand), `SpaltenKopierenAsync` (aktive Spalten, liefert die Abbildung), `BoardInfoRepository.KopierenAsync` ([A00079](A00079-board-info.md))
  - [A00025 Nummernkreise](A00025-nummernkreise.md): `EigenenAnlegenAsync` (eigener Kreis, nie die Zuordnung der Vorlage, [A00109](A00109-boarduebergreifende-nummernkreise.md))
  - Transkripterfassung: `TranskripterfassungRepository.WertKopierenAsync` (nur ein gesetzter Wert)
  - [A00015 Rechte](A00015-rechte.md): `GewaehrenAsync(Administrator)` für den Kopierer — sonst keine Zeile
  - [A00026 Ereignisse](A00026-ereignisse.md): `BoardDupliziertAnhaengenAsync` (Art `board.dupliziert`, `NeuerWert {titel, vorlageBoardId}`) in den Verlauf der Kopie; nach dem Commit `IEreignisverteiler.MeldenAsync`
  - künftig je Teil: Klassen des Boards (I0077, Entwurf in [A00133](A00133-boardklassen.md): `BoardKlassenwahl` und `BoardKlasse`, Schritte `KlassenwahlKopierenAsync`, `KlassenKopierenAsync` beim Topic `Klassenvorgabe`), Bindung ([A00135](A00135-board-anwendungen.md), I0078: `BindungenKopierenAsync`), Termine ([A00137](A00137-board-termine.md), I0079: `TermineKopierenAsync`), „Rechnen ab“ und „Erledigt heißt“ ([A00139](A00139-board-berichtsbasis.md), I0080: `BerichtsbasisKopierenAsync`, nach den Spalten, Spalte über die Abbildung), Fever-Einstellungen (I0081), Berichtsfilter (I0137, I0149), Spalteneinstellungen (I0076, in `SpaltenKopierenAsync`)
- Zeit über den Zeit-Provider

## Abhaengigkeiten

- [A00024 Boards](A00024-boards.md), [A00025 Nummernkreise](A00025-nummernkreise.md), [A00015 Rechte](A00015-rechte.md), [A00026 Ereignisse](A00026-ereignisse.md), [A00005 Datenzugriff](A00005-datenzugriff.md), [A00021 Benutzer](A00021-benutzer.md)
- Richtung nur `Boardkopie` → Besitzer; **kein Topic ruft `Boardkopie`**, nur der Host (Ring-Test R6, [ADR-0054](../ADRs/0054-zyklenfreiheit-in-allen-topics-herkunft-im-lesen-als-eigener-lesewert-verweise-nur-ueber-typen-auf-oberster-ebene-vor-adr-0053.md)); damit bleibt `Transkripterfassung` → `Boards` einseitig

## Entscheidungen

- [ADR-0066: Board duplizieren](../ADRs/0066-board-duplizieren-struktur-ohne-aufgaben-und-rechte-eigener-kreis-eine-transaktion-unter-sperre-topic-boardkopie-schemawaechter-sehen-genuegt-nur-sitzung.md) — Akzeptiert, 2026-12-08; Entscheidung 5 und Sperrenbefund nach den PO-Entscheidungen berichtigt (Lauf 84-architekt-2; der Dateiname trägt noch die erste Fassung „sehen-genuegt“, der Titel in der Datei ist berichtigt)

## Offene Fragen

Keine. Die vier Fragen an den PO sind entschieden (ADR-0066, `AI-Team/po-entscheidungen.md`): Duplizieren nur Administrator der Vorlage und Superadmin (403 `recht.fehlt` sichtbar ohne Recht, 404 nicht sichtbar); Info-Text wird mitkopiert; kein Key; eigener Nummernkreis, nie der globale der Vorlage.

**Folge der PO-Entscheidung**: Vorlagen für Nicht-Administratoren gibt es nicht; ein eigenes Recht oder ein Vorlagen-Kennzeichen wäre eine spätere Frage an den Auftraggeber, kein Teil von I0084.

## Notizen / Quellen

**Ist** (main 8e4a602a): gebaut sind `Board`, `Spalte`, `BoardRecht`, `BoardInfo`, `BoardTranskriptwert`, `Platz`, `BoardNutzung`, die Historien. **Nicht gebaut**: Spalteneinstellungen (I0076), Klassen je Board (I0077; nur die Instanzvorgabe besteht), Bindung (I0078), Termine (I0079), „Rechnen ab“/„Erledigt heißt“ (I0080), Fever-Einstellungen (I0081), Berichtsfilter (I0137, I0149). Gebaut wird zuerst der Kern mit `Spalte`, `BoardInfo`, `BoardTranskriptwert`; jeder künftige Teil ergänzt seinen Schritt.

**Reihenfolge in der Transaktion**: Kopierer sperren und auf aktiv prüfen → Boardzeile der Vorlage `UPDLOCK, ROWLOCK`, Sichtbarkeit und Gelöschtsein in der Sperre (404), danach die Stufe: Administrator oder Superadmin, sonst 403 `recht.fehlt` → eigener Kreis → Board (`UQ_Board_Slug` → `SlugVergeben`) → Spalten mit Abbildung → Info → Transkriptwert → (künftige Teile in fester Reihenfolge, Teile mit Spaltenverweis nach den Spalten) → Administratorrecht → Ereignis → Commit → Verteiler. Titel: vom Aufrufer, Regel von `Boardtitelpruefung`; die Oberfläche schlägt „<Titel> (Kopie)“ vor.

**Tabellenklassen in `Boardteile`** (Soll; der Schemawächter erzwingt die Vollständigkeit):

| Tabelle | Eintrag | Grund / Schritt |
|---|---|---|
| `Board` | neu angelegt | Titel und Slug der Kopie, eigener Kreis, Audit des Kopierers |
| `Spalte` | kopiert | nur aktive; Name, Position, künftig Einstellungen; neue Ids; Abbildung |
| `BoardInfo` | kopiert | Text, `Version = 1`, Setzer = Kopierer (Frage 2) |
| `BoardTranskriptwert` | kopiert | nur wenn gesetzt; Setzer und Zeit der Kopie |
| `BoardRecht` | nicht kopiert | Rechte gehören den Menschen; nur der Kopierer als Administrator |
| `BoardNutzung` | nicht kopiert | je Benutzer, entsteht beim Öffnen |
| `Platz` | nicht kopiert | Plätze der Aufgaben; die Kopie hat keine |
| `BoardEreignis`, `Spaltenwechsel`, `AufgabeEreignis` | nicht kopiert | Historie der Vorlage; die Kopie beginnt eine eigene |
| künftig: Klassen (eigene Zeilen), Bindung, Termine, Rechnen ab / Erledigt heißt, Fever-Einstellungen, Berichtsfilter | kopiert | mit Abbildung der Spalten, wo sie auf Spalten verweisen; „keine eigenen Klassen“ bleibt „keine eigenen“ |
| künftig: Fever-Punkte je Tag (I0146), Reservierungen (I0074), archiviert-Zustand (I0085, `ArchiviertAm`/`ArchiviertVonBenutzerId`, Migration 0035) | nicht kopiert | Verlauf, Arbeitszustand, die Kopie ist aktiv; ein archiviertes Board ist keine Vorlage (404 `VorlageUnbekannt`, [ADR-0069](../ADRs/0069-board-archivieren-und-zurueckholen-zustand-als-spalte-archiviert-heisst-verborgen-eine-quelle-der-aktivitaet-mit-waechter-nur-administrator-mit-sitzung-eigene-seite-der-archivierten.md) Frage 3) |

**Wächter schemagetrieben (ADR-0071 Entscheidung 4, mit I0086)**: `Boardteile` erfasst auch Tabellen, die nur über `dbo.Spalte` oder eine andere Boardtabelle an einem Board hängen (Hülle über `sys.foreign_keys`), und trägt je Eintrag „Beim Löschen“; Baustein [A00119](A00119-board-loeschen.md).

**Sperren (berichtigt)**: Boardzeile sperren heute schon Spaltenschreiber, `BoardNummernkreisSetzen`, `BoardUmbenennen`, **Kartenbewegungen (`PlatzRepository.SperreBoard`) und Rechte (`RechteRepository.SperreBoardzeile`, `SperreBoardsMitRechtAsync`)**. Sie warten während des Duplizierens die Dauer der Kopie (Millisekunden, bei 100 Spalten unter 1 s als Abnahme-Probe) und laufen danach ohne Fehler weiter. Offen: Deadlock mit `SperreBoardsMitRechtAsync` (mehrere Boardzeilen in einer Anweisung) — Probe im Bau, siehe ADR-0066 Entscheidung 3.

**Regeln für I0075–I0082, I0137, I0149** (Prüfpunkte im Review): (1) Wer Spalten oder Spaltenverweise ändert, sperrt die Boardzeile `UPDLOCK, ROWLOCK`; (2) Eintrag in `Boardteile` mit Grund; (3) Kopierschritt im Repository des Besitzers als eine Anweisung, Verweise auf Spalten über die Abbildung; (4) Akzeptanzzeile „Kopie trägt die Einstellung“; (5) entfällt: nur Administratoren duplizieren, sie dürfen jeden Teil lesen.

**Erster Test** (Integration gegen SQL Server, Uhr und aufzeichnender Verteiler ersetzt): Vorlage „Vorlage Projekt“ mit vier Spalten (eine entfernt), Info „Regeln“, Transkriptwert „aus“, fünf Aufgaben, `jb` und `ab` berechtigt; `mi` (Administratorin der Vorlage) dupliziert mit „Projekt Alpha“ → `Dupliziert`, Slug `projekt-alpha`, drei aktive Spalten in der Reihenfolge der Vorlage mit neuen Ids, Info „Regeln“ mit Version 1, Transkriptwert „aus“ von `mi`, eigener Kreis `eigen`/`projekt-alpha` mit `Letzte = 0`, kein `Platz`, keine Aufgabe, `mi` als einziger Administrator, ein `board.dupliziert` mit `vorlageBoardId`, die Vorlage unverändert (Zeilen aller Tabellen gleich); derselbe Titel noch einmal → `SlugVergeben` ohne neue Zeile; unbekannte und nicht sichtbare Vorlage → `VorlageUnbekannt` (byte-gleiche Antwort); der Schritt der Info scheitert (Haken) → in keiner Tabelle eine Zeile, kein Kreis; `tk` und `jb` (sichtbar, nicht Administrator) → `RechtFehlt` ohne neue Zeile in irgendeiner Tabelle; Superadmin → `Dupliziert`; Schemawächter: eine zusätzliche Tabelle mit `BoardId` ohne Eintrag macht ihn rot. Ersetzte Provider: Uhr, Verteiler.

Betrieb: kein eigener Start, keine Konfiguration; Fehlerpfad: Datenbankfehler `500` mit Protokollzeile ([X00004](Aspekte/X00004-fehlerbehandlung.md)), nie ein halbes Board; Körper höchstens 2 KiB (`413`, auch ohne `Content-Length`).
