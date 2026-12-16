---
id: A00182
name: Aufgaben gesammelt anlegen
code: KanbanE.BL/Aufgaben/Sammeln
ebene: Komponente
eltern: A00031
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Aufgaben/Sammeln/
  - Source/KanbanE.BL/Aufgaben/AufgabeAnlegen.cs
  - Source/KanbanE.Web/Aufgaben/
verwandt:
  - A00033
  - A00080
  - A00152
  - A00153
  - A00155
  - A00159
domaene: []
---

# Aufgaben gesammelt anlegen

## Verantwortung

Der Baustein legt die Zeilen einer Liste als Aufgaben auf einem Board in einem Aufruf an, alles oder nichts, mit den Regeln und Antworten des Einzelwegs je Zeile, Nummern in Zeilenfolge und einem Schlüssel je Zeile, der den Aufruf wiederholbar macht.

## Schnittstellen

- Datenhoheit: kein eigener Bestand; der Baustein schreibt dieselben Zeilen wie [A00031](A00031-aufgaben.md) beim Einzelanlegen (Aufgabe, Zuständigkeiten, Platz, Ereignisse, Felder, `dbo.AufgabeSchluessel`, Nummer) und ist neben `AufgabeAnlegen` der zweite Schreiber **derselben Zeilen** — Ausnahme von „ein Schreiber je Bestand“, bewacht durch den Äquivalenztest (Notizen); beide rufen dieselben reinen Regeln.
- eingehend: `AufgabenGesammeltAnlegen.AusfuehrenAsync(AngemeldeterBenutzer, byte[] koerper, ct)` → `Angelegt(Zeilen) | NurTreffer(Zeilen) | ZuViele | Leer | Doppelt(i) | AnfrageUngueltig | OhneSichtbaresBoard | OhneBearbeitungsrecht | EintragAbgelehnt(i, Code) | Konflikt` aus `POST /api/aufgaben/mehrere` (dünner Adapter, `.AuchMitKey()`, `.Wirkung(Wirkungen.BoardBearbeiten)`; Körper `{"board", "spalte"?, "zustaendige"?, "schnelleingabe"?, "aufgaben": [Text | {"titel", "key"?, "zustaendige"?, "klasse"?, "labels"?, "faellig"?, "herkunft"?}]}` höchstens 8 MiB vor dem Puffern); Antwort `201` (mindestens eine Zeile neu) oder `200` (alles Treffer) mit `{"board", "spalte": {"id","name"}, "aufgaben": [{"id","nummer","titel","neu"}]}` in Zeilenfolge; Codes: die des Einzelwegs je Zeile mit `eintrag`, dazu `400 sammel.zu-gross | sammel.leer | sammel.doppelt | anfrage.ungueltig | board.fehlt`, `403 recht.fehlt`, `404 board.nicht-gefunden`, `409 sammel.konflikt`, `413 anfrage.zu-gross`, `415 anfrage.kein-json`
- eingehend (Vorschau, Feature danach): `AufgabenGesammeltAnlegenVorschau.PruefeAsync(...)` aus `POST /api/aufgaben/mehrere/vorschau` (nur Sitzung); Trockenlauf desselben Interactors, Antwort mit **allen** Fehlern je Zeile
- ausgehend (rein, unverändert): `Aufgabeneingabepruefung`, `Schluesselregel`, `Schnelleingabezerlegung`, `Schnelleingabebildner`, `Anlagezusammenfuehrung`, `Gesendetefelder` ([A00159](A00159-schnelleingabe.md))
- ausgehend (Ressourcenzugriff, neu): Mengenform des Schreibkerns (Aufgaben, Zuständigkeiten, Plätze in Zeilenfolge von oben, `aufgabe.angelegt` und Zugang, Felder, Herkunft) und `Nummernreservierung` (`Letzte = Letzte + N`, danach mengenweises Eintragen) über [A00005](A00005-datenzugriff.md), nach den Regeln von [A00152](A00152-sammelrahmen.md); `SchluesselRepository.SucheMengeAsync/FuegeMengeEinAsync` ([A00155](A00155-aufgabe-schluessel.md)); `Schnelleingabenachschlag.LiesAsync` mit einer Liste von Zerlegungen
- ausgehend: je Board eine Meldung `aufgaben.angelegt` (Board, Zahl, keine Kennungen) an [A00080](A00080-ereignisverteiler.md) nach dem Commit; die Oberfläche (`strom.js`) liest bei dieser Art ihr Board neu

## Abhaengigkeiten

- [A00031 Aufgaben](A00031-aufgaben.md) (Eltern), [A00152 Sammelrahmen](A00152-sammelrahmen.md), [A00155 Aufgabe Schlüssel](A00155-aufgabe-schluessel.md), [A00159 Schnelleingabe](A00159-schnelleingabe.md), [A00025 Nummernkreise](A00025-nummernkreise.md), [A00032 Platzierung](A00032-platzierung.md), [A00015 Rechte](A00015-rechte.md), [A00143 Wirkung der Schreibwege](A00143-wirkung-der-schreibwege.md), [A00026 Ereignisse](A00026-ereignisse.md), [A00080 Ereignisverteiler](A00080-ereignisverteiler.md)
- Oberfläche: [A00033 Neue-Aufgabe-Dialog](A00033-neue-aufgabe-dialog.md) (Listenform); Archiv (I0111, geplant): `AufgabeZurueckholen` für archivierte Treffer

## Entscheidungen

- [ADR-0122: Mehrere Aufgaben aus einer Liste](../ADRs/0122-mehrere-aufgaben-aus-einer-liste-ein-weg-auf-dem-sammelrahmen-ein-board-je-aufruf-mengenform-nummern-in-zeilenfolge-schluessel-je-zeile-erster-fehler-eine-meldung-je-board.md) — Akzeptiert, 2026-12-16 (Maß-Proben im ersten Bau-Schritt, drei Fragen an den PO)
- [ADR-0098](../ADRs/0098-sammelanfragen-in-einer-transaktion-ein-rahmen-fuer-alle-sammelwege-gesammelt-aendern-ueber-patch-api-aufgaben-mengenform-mit-den-regeln-des-einzelwegs-sperren-aufsteigend-in-bloecken-fehlerfeld-eintrag-eine-meldung-je-board.md) (Rahmen), [ADR-0100](../ADRs/0100-idempotent-anlegen-ueber-einen-fremdschluessel-schluessel-an-der-karte-auf-dem-board-eigene-tabelle-mit-fremdschluessel-auf-den-platz-die-datenbank-entscheidet-den-wettlauf-wiederholung-liest-nur-und-ignoriert-den-inhalt.md) (Schlüssel)

## Offene Fragen

- Reihenfolge im Board: erste Zeile oben (Empfehlung ja)? Entscheidet der product-owner (ADR-0122, Frage 1).
- Derselbe Schlüssel zweimal in einer Liste: 400 `sammel.doppelt` (Empfehlung ja)? Entscheidet der product-owner (ADR-0122, Frage 2).
- Schlüssel je Zeile in der Listenform des Dialogs (Empfehlung ja)? Entscheidet der product-owner (ADR-0122, Frage 3).

## Notizen / Quellen

Reihenfolge des Wegs (ADR-0098 Entscheidung 4, ADR-0122 Entscheidung 3): 401 → 415 → 413 → UTF-8 und JSON-Tür → Zählung von `aufgaben` (`sammel.zu-gross` bei mehr als 5000, `sammel.leer`) → strenge Wurzel → Recht vor Wert (Board sichtbar 404, `bearbeiten` 403) → Form aller Zeilen → `sammel.doppelt` (Schlüssel nach Speicherform) → **eine Transaktion**: Board aktiv, Spalte, Nachschlag in drei Mengenabfragen, je Zeile Zusammenführung (der erste Fehler beendet), Schlüssel aufsteigend, Schreiben, **Nummernkreis zuletzt** → Commit → Meldung.

Erster Test (Integration gegen SQL Server, Uhr, GUID-Folge und Verteiler ersetzt, `mi` mit `bearbeiten` auf „Entwicklung“, Zähler 0): (1) Zeilen „A“, „B“, „C“ → 201, Nummern 1, 2, 3, „A“ oben, je Aufgabe die Zeilen des Einzelwegs, **eine** Meldung `aufgaben.angelegt` mit Zahl 3 nach dem Commit; (2) „A“, „B“, Titel aus 201 Zeichen → 400 `titel.ungueltig`, `eintrag: 2`, 0 Aufgaben, 0 Verlaufszeilen, Zähler unverändert, 0 Meldungen; (3) wie (2) mit Haken nach dem ersten Schreibblock → nichts steht (Mutant: Commit je Block → rot); (4) 5001 Zeilen → `sammel.zu-gross`, Zähler der Datenbankaufrufe **0**; (5) dieselbe Liste mit `key` je Zeile zweimal → 201, dann 200 mit `neu: false`, gleiche GUIDs, Zähler +3; (6) Äquivalenz: jede Abtastung einzeln über `POST /api/aufgaben` und als Liste mit einem Eintrag → gleicher Status, Code, Zustand, Zeilen. Ersetzte Provider: Uhr (`TimeProvider`), GUID-Folge, `IEreignisverteiler`; Haken an `Sammelhaken` (Blöcke des Anlegens, `NachDerReservierung`, `NachDerSchluesselsuche`).

Maß-Proben im ersten Bau-Schritt (je höchstens eine halbe Stunde, Wegwerf-Datenbank, vor den Kriterien): (a) V1 (Schleife über den Schreibkern) an 500 und 5000 Zeilen, Zeit und Anweisungen — unter 5 s trägt V1 und die Mengenform entfällt; (b) zwei Listen mit 200 gemeinsamen Schlüsseln gegenläufig, 100 Wiederholungen, 0 × 500; (c) Plätze von 1, 10, 1000 Zeilen strikt in Zeilenfolge von oben (`NEXT VALUE FOR … OVER (ORDER BY … DESC)` oder `sp_sequence_get_range`), Zähler nur über der Reservierung gesperrt (Dauer bis Commit bei 5000 Zeilen unter 200 ms).

Betrieb: kein Start, keine Konfiguration, keine Migration. Fehlerpfad: Codes oben; ein Datenbankfehler ist 500 `server.fehler` mit Protokollzeile, der Aufruf hinterlässt nichts ([X00004](Aspekte/X00004-fehlerbehandlung.md)); Verklemmung einmal wiederholt, danach 409 `sammel.konflikt`. Protokoll: `sammel.abgewiesen grund eintrag`, `sammel.geschrieben art=anlegen eintraege neu benutzerId`, nie ein Titel oder Schlüssel ([X00001](Aspekte/X00001-logging-und-diagnose.md)). Last: Körper bis 8 MiB, Anweisungen je Aufruf unabhängig von der Zahl der Zeilen; die Schranke je Key bringt I0047 (Hinweis: Zeilenzahl als Gewicht).

Angriffsfläche (Matrix nötig, Label `sicherheit`): Zeilen S1–S12 in ADR-0122, Abschnitt Konsequenzen.

Oberfläche: Listenform des Dialogs, Vorschau und `strom.js`-Meldung gehören zu A00033 und einem eigenen Feature; Artboard D0010 ergänzt der gestalter vor dem Bau (Zustände Listenform, Vorschau je Zeile, Fehler mit Zeilennummer, Ergebnis „3 Aufgaben angelegt“, über der Grenze, unbestätigter Ausgang; 1120 und 360 px).
