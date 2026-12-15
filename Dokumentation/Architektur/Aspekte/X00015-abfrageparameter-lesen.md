---
id: X00015
name: Abfrageparameter lesen
art: Aspekt
geltung: Makro
befund: Uneinheitlich
hausantwort: ""
betrifft:
  - A00102
  - A00092
  - A00094
  - A00028
  - A00003
  - A00093
  - A00151
  - A00167
herkunft: code
quellen:
  - Source/KanbanE.BL/Benutzerverwaltung/Suchtextregel.cs
  - Source/KanbanE.BL/Personen/Verzeichnis/Personensuchtext.cs
  - Source/KanbanE.BL/Boards/Ansicht/Leseformpruefung.cs
  - Source/KanbanE.Web/Boards/Boardleseendpunkt.cs
  - Dokumentation/ADRs/0053-leseform-der-abfrageparameter-neutrales-topic-abfragen-suchtext-nach-der-einzeilerregel-ziffernspanne-ohne-fuehrende-null-zyklenprobe-transitiv.md
---

# Abfrageparameter lesen

## Hausantwort

Keine — die Vorlage legt nur die Fehlerform fest ([X00004](X00004-fehlerbehandlung.md)); entschieden in [ADR-0053](../../ADRs/0053-leseform-der-abfrageparameter-neutrales-topic-abfragen-suchtext-nach-der-einzeilerregel-ziffernspanne-ohne-fuehrende-null-zyklenprobe-transitiv.md).

## Systemantwort

- Jeder Abfrageparameter geht als `Abfragewert` (Text, mehrfach ja/nein) in die BL; ein Mehrfachwert ist 400, nie verbunden.
- Zahlen über `Ziffernspanne` ([A00102](../A00102-abfragen.md)): nur ASCII-Ziffern ohne führende Null, Spanne je Parameter; fehlt → Vorgabe des Weges.
- Suchtexte über `Suchtext`: Rand-Leerraum gekürzt, Zeichen nach der Einzeilerregel, NFC, Länge in UTF-16 nach NFC, leer = „kein Filter“ (Liste) bzw. 400 (Suchweg).
- Rangfolge der Abweisungen je Liste: `q` → Filter → `seite` → `proSeite`; Codes `lesen.*` gehören dem Weg.
- Listen mit mehreren Filtern ([A00151](../A00151-aufgabenliste-lesen.md), Soll ADR-0097): Namen nur aus einer Positivliste, ein unbekannter Name ist 400 `lesen.filter-ungueltig` (nie ignoriert, damit ein Tippfehler nicht still die ungefilterte Liste liefert); Cursor `nach` und `limit` 1–200 wie die Kartenseiten; Rangfolge Form der Filter → `nach` → `limit` → Existenz.
- Spaltenwechsel eines Boards ([A00167](../A00167-spaltenwechsel-lesen.md), Soll ADR-0111): dieselbe Form (Positivliste `aufgabe`, `ab`, `bis`, `nachSpalte`, `nach`, `limit`; Zeitangaben nur mit Versatz); ein Filterwert ohne Treffer oder nur auf einem unsichtbaren Bestand ist eine leere Seite, nie ein 404; die Spaltenfilter heißen `nachSpalte`, damit `nach` der Cursor bleibt.
- Im Browser liest **eine** Hilfe in `maske-bausteine.js` Adresswerte mit denselben Spannen; ungültige fallen auf die Vorgabe zurück (PO 2026-12-01).

## Abweichungen

Stand `main` ec3d4d2 (und `karte/105`), bis die Schritte der ADR-0053 gebaut sind:

- A00092, `Source/KanbanE.BL/Benutzerverwaltung/Abfragewert.cs` und A00094, `Source/KanbanE.BL/Personen/Verzeichnis/Lesewert.cs`: zwei gleiche Hüllen unter zwei Namen.
- A00092, `Source/KanbanE.BL/Benutzerverwaltung/Suchtextregel.cs:9`: erst `Trim`, dann `char.IsControl` — `q=%0A` ergibt „alle“.
- A00094, `Source/KanbanE.BL/Personen/Verzeichnis/Personensuchtext.cs:11`: erst Steuerzeichen außer Tab, dann `Trim` — `q=%0A` ergibt 400.
- A00094, `Source/KanbanE.BL/Personen/Verzeichnis/Personenlistenpruefung.cs:8`: Seite höchstens 1000; Benutzer und Boards `int.MaxValue`.
- A00028, `Source/KanbanE.BL/Boards/Ansicht/Leseformpruefung.cs:93`: Suchtext ohne Zeichenprüfung, Länge in Runes (100); Rangfolge Sortierung → Seite → proSeite → Suche; `sortierung` mit leerem `q` ist 400.
- A00003, `Source/KanbanE.Web/Boards/Boardleseendpunkt.cs:195`: `werte.ToString()` verbindet Mehrfachwerte mit Komma — `q=a&q=b` sucht „a,b“.
- A00092, `Source/KanbanE.BL/Benutzerverwaltung/Verlauf/Verlaufsgrenze.cs:28`, `Benutzerlistenpruefung.cs:47`, A00094 `Personenlistenpruefung.cs:87`, A00028 `Leseformpruefung.cs:110`: vier Kopien der Zahlregel, alle nehmen führende Nullen an.
- A00003, `Source/KanbanE.Web/Aufgaben/Kommentarabfrageleser.cs` (`karte/105`): fünfte Zahlregel im Web-Adapter, ohne führende Null, Code `anfrage.ungueltig`.
- A00093, `Source/KanbanE.Web/wwwroot/benutzer.js:121` (Seite ≤ 9 Ziffern) und `personen.js:154` (Seite ≤ 1000): Adresslesen je Seite eigen; `q` ≤ 64 **vor** dem Trim, Tab am Rand fällt auf leer zurück, der Server kürzt ihn.
- Vergleich: Boards `CI_AI` (`BoardsuchRepository.cs:12`), Benutzer und Personen `CI_AS` (`BenutzerverzeichnisRepository.cs:12`, `PersonenverzeichnisRepository.cs:16`).

## Offene Fragen

- Fragen 1–4 der ADR-0053 an den product-owner; bis zur Antwort gilt die Empfehlung.

## Notizen / Quellen

Durchsetzung (Makro): (a) **R12** — Lesemuster (`TryParse` mit `NumberStyles` auf Abfragewerten, `Request.Query[` außerhalb von `Abfragewert.Aus`, `StringValues.ToString()` auf Abfrageparametern, Hüllen mit `KommtMehrfach`) in `KanbanE.BL` und `KanbanE.Web` nur unter `Abfragen/`, benannte Ausnahmen mit Grund (Ereignisstrom `board`, Namensprüfung der Kommentare); Mutant: `Verlaufsgrenze` behält `int.TryParse` → rot. (b) **R6 transitiv und Blatt** — Ringe beliebiger Länge zwischen Topics; `Abfragen` verweist nur auf `Fremdtext`. (c) **Vertragstest** über alle Wege mit `q`/`seite`/`proSeite`/`limit` (Beispieltabelle der ADR-0053, Allquantor über die Wegliste). (d) Grenzwertprobe Browser und Server. R12 ist über `main` und alle `karte/*` frei (Stand 2026-12-03, belegt bis R11 auf `karte/208`).
