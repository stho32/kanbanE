---
id: A00107
name: Vorlieben
code: KanbanE.BL/Vorlieben
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Dokumentation/ADRs/0060-anzeige-vorlieben-je-benutzer-eigene-tabelle-mit-typisierten-spalten-lesen-in-get-api-wer-aendern-per-patch-nur-mit-sitzung-thema-vor-dem-ersten-zeichnen-aus-geraetespiegel-server-gewinnt.md
  - Source/KanbanE.Web/Anmeldung/Anmeldeendpunkt.cs
verwandt:
  - A00021
  - A00108
domaene: []
---

# Vorlieben

## Verantwortung

Das Topic Vorlieben besitzt die Anzeige-Vorlieben je Benutzer (`dbo.Benutzervorliebe`: Thema, Tastenkürzel an/aus; weitere Vorlieben kommen als Spalte, die erste ist „Signale oben“ in I0069) und liest und ändert sie nur für den Benutzer der Sitzung; kein anderes Topic schreibt in seine Tabelle.

## Schnittstellen

- eingehend: `Vorlieben.Lies(benutzerId)` → `{thema: system|hell|dunkel}`; fehlende Zeile liefert die Vorgabe (`system`); `signaleOben` folgt mit I0069
- eingehend: `Vorlieben.Setze(benutzerId, thema?)` → vollständiger Satz; teilweises Ändern, Upsert mit `UPDLOCK, HOLDLOCK` (zwei erste Schreibvorgänge gleichzeitig: eine Zeile, nie 500), letzter Schreiber gewinnt je Feld, ungültiger Wert wird abgelehnt
- Host: `GET /api/wer` ergänzt `vorlieben` (Sitzung und Key; ab I0069 mit `signaleOben`); `PATCH /api/wer/vorlieben` (nur Sitzung, Key → 403 `anmeldung.sitzung-erforderlich`; 400 `anfrage.ungueltig` bei unbekanntem Feld oder leerem Körper, 400 `vorlieben.ungueltig` bei falschem Wert; 413 `anfrage.zu-gross` über `Jsonanfrage.LiesBegrenztAsync`, 16 KiB, vor dem Puffern; 415; 503 `vorlieben.ueberlastet`)
- ausgehend: nur die eigene Tabelle (Fremdschlüssel auf `dbo.Benutzer.Id`); keine Ereignisse, keine Historie, kein Verteiler (Bedienzustand nach dem Muster ADR-0015)

## Abhaengigkeiten

- [A00021 Benutzer](A00021-benutzer.md): Benutzerkennung aus der Sitzung (`Anmeldepflicht.BenutzerAus`); kein SQL in dessen Tabellen
- [A00005 Datenzugriff](A00005-datenzugriff.md)

## Entscheidungen

- [ADR-0060](../ADRs/0060-anzeige-vorlieben-je-benutzer-eigene-tabelle-mit-typisierten-spalten-lesen-in-get-api-wer-aendern-per-patch-nur-mit-sitzung-thema-vor-dem-ersten-zeichnen-aus-geraetespiegel-server-gewinnt.md) — Akzeptiert, 2026-12-08; Ergänzungsvermerk 2026-12-08: „Signale oben“ nach I0069
- [ADR-0096: Tastenkürzel ein- und ausschalten](../ADRs/0096-tastenkuerzel-ein-und-ausschalten-spalte-je-benutzer-wirkung-im-register-aus-der-kombination-abgeleitet-patch-mit-mehreren-typisierten-feldern-schalter-in-anzeige-und-kuerzelhilfe.md) — Akzeptiert, 2026-12-14 (Soll: Spalte `Tastenkuerzel`, Teiländerung mit mehreren typisierten Feldern)

## Offene Fragen

- keine; Frage 1 (Info-Lage und Ausblenden je Gerät) ist vom PO entschieden (ja).

## Notizen / Quellen

Schema: `BenutzerId INT PK/FK`, `Thema NVARCHAR(8) NOT NULL DEFAULT 'system' CHECK (Thema IN ('system','hell','dunkel'))`, `GeaendertAm DATETIMEOFFSET`; `SignaleOben BIT NOT NULL DEFAULT 0` ergänzt I0069 per Migration. Eine weitere Vorliebe ist eine Spalte mit Vorgabe (Migration), nie ein Schlüssel-Wert-Raum. Stillgelegte Benutzer behalten die Zeile.

Erster Test: Topic-Einheit mit Fake-Zugriff (fehlende Zeile → Vorgabe; ein Feld setzen lässt das andere; Wert ungültig → abgelehnt) und Integration über den Host (zwei Sitzungen derselben Person sehen denselben Satz; zwei gleichzeitige erste PATCH → eine Zeile, beide 200, `jb` sieht ihn nicht, Key 403, 413 mit Content-Length und chunked). Mutant: `WHERE BenutzerId` entfernt → rot.

**Soll (I0254, ADR-0096)**: Spalte `Tastenkuerzel BIT NOT NULL DEFAULT 1` (Migration `0046_benutzervorliebe_tastenkuerzel.sql`, Nummer beim Bau prüfen; I0069 ergänzt ebenfalls eine Spalte). `Anzeigevorlieben(Thema, Tastenkuerzel)`; `Vorliebenfeld` trägt Text oder Wahrheitswert; `VorliebenSetzen` nimmt 1–n bekannte Felder, jedes höchstens einmal, streng typisiert (`thema` Text, `tastenkuerzel` `true`/`false`; falscher Typ, doppelt, unbekannt, leer → 400 `anfrage.ungueltig`; Wert außerhalb → 400 `vorlieben.ungueltig`), Prüfung vor jedem Zugriff; das Upsert ändert nur die gesendeten Spalten und legt eine neue Zeile mit den Vorgaben der anderen an. `GET /api/wer` und `PATCH`-Antwort: `{ thema, tastenkuerzel }`. Protokollzeile nennt die gesendeten Feldnamen. Auth, Körpergrenze, Ereignislosigkeit unverändert.

Betrieb: keine Konfiguration; Protokollzeile `vorlieben.gesetzt benutzer=<id> felder=<namen>`; Datenbank nicht erreichbar → Lesen wie die übrige Anmeldung, Schreiben 503.
