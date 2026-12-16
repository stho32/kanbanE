---
id: A00152
name: Sammelrahmen
code: KanbanE.BL/Aufgaben/Sammeln
ebene: Komponente
eltern: A00031
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Aufgaben/Sammeln/
  - Source/KanbanE.Web/Aufgaben/
verwandt:
  - A00026
  - A00080
  - A00099
  - A00143
  - A00144
  - A00153
  - A00182
domaene: []
---

# Sammelrahmen

## Verantwortung

Der Baustein legt für jeden Weg über mehrere Aufgaben die gemeinsamen Regeln fest und setzt sie durch: Höchstzahl und Körpergrenze vor der Datenbank, Form und Index je Eintrag, Sperren in fester Folge, eine Transaktion, Meldungen erst nach dem Commit.

## Schnittstellen

- Datenhoheit: keine eigenen Daten; der Rahmen schreibt nichts, er ordnet das Schreiben der Arten.
- eingehend (rein): `Sammelgrenze.HoechstensEintraege` (5000) und `Sammelgrenze.HoechstensKoerperInByte` (8 MiB) — **der einzige Ort**, der beide Zahlen nennt; `Sammelzaehlung.Zaehle(bytes, feld)` zählt die Elemente eines Arrays mit `Utf8JsonReader` ohne Objekte und liefert `Gezaehlt(n) | ZuViele | Leer | Ungueltig`; `Sammelreihenfolge.Aufsteigend(ids)` sortiert und schneidet in Scheiben zu 1000
- eingehend (Ressourcenzugriff): `Mengensperre.SperreAsync(tx, ids, ct)` sperrt die Aufgabenzeilen scheibenweise aufsteigend (`UPDLOCK, HOLDLOCK`) und liefert die Stände; `Mengenplaetze.LiesAsync(tx, benutzer, ids, ct)` liefert je Aufgabe `SichtbarePlaetze` (oder die Mengenform von `Aufgabensichtbarkeit`, sobald ADR-0097 auf `main` ist)
- ausgehend: Fehlerform nach ADR-0073 mit dem Zusatzfeld `eintrag` (0-basiert) über `Abweisung.Merke`; je Board eine Meldung `aufgaben.geaendert` (Board, Zahl) an [A00080](A00080-ereignisverteiler.md), nur nach dem Commit
- Arten, die den Rahmen benutzen: [A00153](A00153-aufgaben-gesammelt-aendern.md) (I0036); geplant I0064 (bewegen, archivieren; Sperre der Boardzeile vor den Aufgabenzeilen, ADR-0075), [A00182](A00182-aufgaben-gesammelt-anlegen.md) (I0096, anlegen aus einer Liste; Nummernkreis zuletzt, Antwort 201/200 mit `neu`)

## Abhaengigkeiten

- [A00031 Aufgaben](A00031-aufgaben.md) (Eltern), [A00005 Datenzugriff](A00005-datenzugriff.md), [A00015 Rechte](A00015-rechte.md), [A00026 Ereignisse](A00026-ereignisse.md), [A00080 Ereignisverteiler](A00080-ereignisverteiler.md)

## Entscheidungen

- [ADR-0122: Mehrere Aufgaben aus einer Liste](../ADRs/0122-mehrere-aufgaben-aus-einer-liste-ein-weg-auf-dem-sammelrahmen-ein-board-je-aufruf-mengenform-nummern-in-zeilenfolge-schluessel-je-zeile-erster-fehler-eine-meldung-je-board.md) — Akzeptiert, 2026-12-16 (Art „anlegen“, [A00182](A00182-aufgaben-gesammelt-anlegen.md))

- [ADR-0098: Sammelanfragen in einer Transaktion](../ADRs/0098-sammelanfragen-in-einer-transaktion-ein-rahmen-fuer-alle-sammelwege-gesammelt-aendern-ueber-patch-api-aufgaben-mengenform-mit-den-regeln-des-einzelwegs-sperren-aufsteigend-in-bloecken-fehlerfeld-eintrag-eine-meldung-je-board.md) — Akzeptiert, 2026-12-14 (Maß-Proben im ersten Bau-Schritt, zwei Fragen an den PO)

## Offene Fragen

- Keine für den Rahmen (jede Art nennt das gezählte Feld selbst, `aenderungen` oder `aufgaben`; `Sammelzaehlung.Zaehle(bytes, feld)` kann das schon); Fragen zur Art „Felder ändern“ stehen in [A00153](A00153-aufgaben-gesammelt-aendern.md).

## Notizen / Quellen

Reihenfolge jedes Sammelwegs (ADR-0098 Entscheidung 4): 401 → 415 → 413 → UTF-8 und JSON-Tür → Zählung (`sammel.zu-gross` bei mehr als 5000, `sammel.leer`) → Form aller Einträge → `sammel.doppelt` → **eine Transaktion**: Sperren aufsteigend in Scheiben zu 1000 → je Eintrag in Anfragereihenfolge 404 → 403 → 409 → Inhalt, der erste Fehler beendet → mengenweise schreiben → Commit → Meldungen.

Erster Test (Einheit, ohne Datenbank, ohne HTTP): `Sammelzaehlung.Zaehle` über 5000, 5001, 0 Einträge, über ein Array mit verschachtelten Arrays und Zeichenketten, die `]` und `,` enthalten (Zählung nur auf Tiefe 1), und über abgeschnittenes JSON; `Sammelreihenfolge.Aufsteigend` liefert für gemischte Ids 5 Scheiben zu höchstens 1000, insgesamt aufsteigend. Ersetzte Provider: keine.

Betrieb: kein Start, keine Konfiguration; die Zahlen sind Konstanten, keine Einstellung. Fehlerpfad: Codes `sammel.zu-gross | sammel.leer | sammel.doppelt` plus die Codes der Arten; Protokoll `sammel.abgewiesen grund eintrag` und `sammel.geschrieben art eintraege geaendert benutzerId`, nie ein Wert aus dem Körper ([X00001](Aspekte/X00001-logging-und-diagnose.md)). Last: Körper bis 8 MiB (Puffer und Dokument), Anweisungen je Aufruf unabhängig von der Zahl der Einträge; die Schranke je Key bringt I0047.
