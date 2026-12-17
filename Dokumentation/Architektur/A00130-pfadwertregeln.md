---
id: A00130
name: Pfadwertregeln
code: KanbanE.BL/Wertregeln
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: code
quellen:
  - Source/KanbanE.BL/Boards/Boardslug.cs
  - Source/KanbanE.BL/Personen/Kuerzelregel.cs
  - Source/KanbanE.BL/Benutzerverwaltung/Zielkuerzel.cs
  - Source/KanbanE.BL/Anwendungsregister/Wertregeln.cs
  - Source/KanbanE.BL/Anwendungsregister/Remotes/Remotewerte.cs
  - Source/KanbanE.BL/Nummernkreise/Nummernkreispraefix.cs
  - Source/KanbanE.BL/Klassenvorgabe/Klassenwerte.cs
  - Source/KanbanE.BL/Signale/Signalwerte.cs
  - Source/KanbanE.BL/Aufgaben/Aufgabenherkunft/Aufgabenherkunftspruefung.cs
  - Source/KanbanE.BL/Migrationen/0003_boards.sql
verwandt:
  - A00003
  - A00004
  - A00025
  - A00027
  - A00121
domaene: []
blackbox: "Pfadwert (Zeichenkette) rein, angenommen oder abgewiesen heraus; jede Regel lehnt `.`, `..` und jede Punktfolge ab."
---

# Pfadwertregeln

## Verantwortung

Jeder frei wählbare Wert, den die Oberfläche als Segment in einen Pfad setzt, hat eine Whitelist-Regel, die kein Punktzeichen zulässt. Damit kann kein Wert `.` oder `..` heißen; der Browser löst solche Segmente vor dem Senden auf (WHATWG-URL, `encodeURIComponent` lässt `.` stehen), ein Wert dieser Form wäre nie sicher adressierbar. Der Bestand erfüllt das schon (Beleg unten); neu ist nur die Absicherung gegen Rückschritt.

## Schnittstellen

Bestandsaufnahme, Stand main (Karte #276), je Wert Regel und Fundstelle:

| Pfadparameter | Regel | Ort | DB-Prüfung |
|---|---|---|---|
| `{slug}` Board | `[a-z0-9-]{1,40}`, aus dem Titel abgeleitet (`[^a-z0-9]+` → `-`); Titel `..` ergibt leeren Slug, Abweisung `OhneAdresse` | `Boardslug`, `Boardtitelpruefung` | `CK_Board_Slug` |
| `{kuerzel}` Person und Benutzer | `[a-z0-9]{1,8}` bzw. `[A-Za-z0-9]{1,8}` (Ziel) | `Kuerzelregel`, `Zielkuerzel` | `CK_Person_Kuerzel`, `CK_Kuerzelregister_Kuerzel` |
| `{kuerzel}` Anwendung, Git-Remote | `[a-z0-9]{1,8}` | `Anwendungskuerzel`, `Remotewerte` | keine (nur Anwendung) |
| `{praefix}` Nummernkreis | `[A-Z][A-Z0-9]{1,7}` | `Nummernkreispraefix` | `CK_Nummernkreis_Praefix` |
| `{schluessel}` Signal, Klasse | `[a-z]([a-z0-9-]{0,22}[a-z0-9])?` | `Signalwerte`, `Klassenwerte` | keine |
| `{element}` Herkunft | immer `<kuerzel>:<verweis>`; das `:` geht als `%3A` in den Pfad, das Element kann nie `.` sein | `Aufgabenherkunftspruefung` | keine |
| Ids (Aufgabe, Teilaufgabe, Vorgänger und andere Aufgabe in `braucht`/`verwandt`, Spalte, Key) | Guid-Form bzw. Zahl, vom Server vergeben | Kennungsklassen | Primärschlüssel |

Nicht betroffen: Anmeldename (`Benutzerangabenregel`, Rand alphanumerisch, nie Pfadsegment), Remote-Pfad `Segment(/Segment)*` (Inhalt eines JSON-Körpers, nicht der Adresse), Abfragewerte (`?neu=`, `?q=`), Fragmente (`#/board/<slug>`; Browser löst dort nichts auf).

## Abhaengigkeiten

- [A00004 Anwendung und Domäne](A00004-anwendung-und-domaene.md) — Ort der Regeln
- [A00121 Fehlerformprüfung](A00121-fehlerformpruefung.md) — Fehlercodes behalten ihre bestehende Form (ADR-0073), kein neuer Code

## Entscheidungen

Keine ADR: die Wahl (Whitelist ohne Punkt je Wert, keine zusätzliche Sonderregel für `.`/`..`) steckt im Bestand und ist keine Umkehr; die Karte #276 fügt nur den Wächter hinzu. Weitere Absicherung am Rand: Punktsegmentsperre (A00129, Karte #274).

## Soll: Wächter gegen Rückschritt

- Allquantor-Test über eine Tabelle aller Pfadwertregeln (Zeilen oben); Kandidaten `.`, `..`, `...`, `%2e`, `.a`, `a.`, `a.b`: jede Regel lehnt jeden ab.
- Routen-Test: jeder `{param}` der Routentabelle (`ApiWege`) steht in der Tabelle der Pfadwertregeln; ein neuer Parameter ohne Eintrag macht den Test rot.
- Mutant: Slug-Regel auf `[a-z0-9.-]` bzw. Kürzel auf `[a-z0-9.]` muss rot werden.

## Offene Fragen

- Soll `CK_` auch für Anwendungs-, Remote-, Signal- und Klassenschlüssel in die Datenbank (Gürtel und Hosenträger)? Heute nur die Anwendungsregel; Altbestand mit Punkt ist nicht erreichbar, solange die Regel galt (Sollte, nicht Teil der Karte).

## Notizen / Quellen

Q: Bericht der Angriffsmatrix I0244 (Fragen E1/W1), Karte #276. Belege `code` (Dateien oben); Behauptung „Altbestand unmöglich" gilt, solange die Regex nie weiter war (Historie nicht geprüft, nur Stand main).
