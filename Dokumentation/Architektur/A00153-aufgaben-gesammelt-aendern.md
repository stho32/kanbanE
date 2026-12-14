---
id: A00153
name: Aufgaben gesammelt ändern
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
  - A00099
  - A00143
  - A00144
  - A00152
domaene: []
---

# Aufgaben gesammelt ändern

## Verantwortung

Der Baustein ändert Titel, Beschreibung, Klasse, Labels und Fälligkeit vieler Aufgaben in einem Aufruf, alles oder nichts, mit den Regeln und Antworten des Einzelwegs je Eintrag.

## Schnittstellen

- Datenhoheit: kein eigener Bestand; der Baustein schreibt dieselben Zeilen wie [A00099](A00099-aufgabe-aendern.md) (`dbo.Aufgabe`, Labels, Beschreibung, Historienzeilen) und ist neben diesem der zweite Schreiber **derselben Felder** — Ausnahme von „ein Schreiber je Bestand“, bewacht durch den Äquivalenztest (Notizen); beide rufen dieselben reinen Regeln.
- eingehend: `AufgabenGesammeltAendern.AusfuehrenAsync(AngemeldeterBenutzer, byte[] koerper, ct)` → `Geaendert(Eintraege) | Unveraendert | ZuViele | Leer | Doppelt(i) | EintragUngueltig(i, Code) | EintragNichtGefunden(i) | EintragOhneRecht(i) | EintragVeraltet(i) | KlasseUnbekannt(i)` aus `PATCH /api/aufgaben` (dünner Adapter `Aufgabensammelendpunkt`, `.AuchMitKey()`, `.Wirkung(Wirkungen.AufgabeBearbeiten)`, Körper `{"aenderungen": [{"aufgabe", "version"?, "titel"?, "beschreibung"?, "klasse"?, "labels"?, "faellig"?}]}` höchstens 8 MiB vor dem Puffern); Antwort `200 {"aufgaben": [{"aufgabe", "version", "geaendert"}]}` in Anfragereihenfolge; Codes `400 sammel.zu-gross | sammel.leer | sammel.doppelt | anfrage.ungueltig | aufgabe.ungueltig | version.ungueltig | titel.ungueltig | beschreibung.ungueltig | beschreibung.zu-lang | klasse.unbekannt | labels.ungueltig | faellig.ungueltig`, `403 recht.fehlt`, `404 aufgabe.nicht-gefunden`, `409 aufgabe.veraltet`, `413 anfrage.zu-gross`, `415 anfrage.kein-json`; jeder Code eines Eintrags trägt `eintrag`
- ausgehend (rein, unverändert aus A00099): `Aenderungsentscheidung.Entscheide`, `Feldvergleich.Vergleiche`, `Bearbeitungsrecht.Gilt`, `Formpruefung`, `Aenderungsmass`
- ausgehend (Ressourcenzugriff, neu): Mengen-Lesen der Stände (Aufgabe, Beschreibung, Klasse, Labels, Plätze) und Mengen-Schreiben (Aufgabe mit `Version + 1`, Labels, Beschreibung, Historienzeilen je Aufgabe wie `Feldhistorie`) im Topic, über [A00005](A00005-datenzugriff.md), nach den Regeln von [A00152](A00152-sammelrahmen.md)
- ausgehend: je Board eine Meldung `aufgaben.geaendert` (Zahl der geänderten Aufgaben, keine Kennungen) nach dem Commit; die Oberfläche (`strom.js`, offene Fenster) liest bei dieser Art ihr Board neu (kleine Änderung in I0036)

## Abhaengigkeiten

- [A00031 Aufgaben](A00031-aufgaben.md) (Eltern), [A00152 Sammelrahmen](A00152-sammelrahmen.md), [A00099 Aufgabe ändern](A00099-aufgabe-aendern.md) (Regeln), [A00015 Rechte](A00015-rechte.md), [A00143 Wirkung der Schreibwege](A00143-wirkung-der-schreibwege.md), [A00144 Sichtbarkeit der Lesewege](A00144-sichtbarkeit-der-lesewege.md), [A00026 Ereignisse](A00026-ereignisse.md), [A00080 Ereignisverteiler](A00080-ereignisverteiler.md)

## Entscheidungen

- [ADR-0098: Sammelanfragen in einer Transaktion](../ADRs/0098-sammelanfragen-in-einer-transaktion-ein-rahmen-fuer-alle-sammelwege-gesammelt-aendern-ueber-patch-api-aufgaben-mengenform-mit-den-regeln-des-einzelwegs-sperren-aufsteigend-in-bloecken-fehlerfeld-eintrag-eine-meldung-je-board.md) — Akzeptiert, 2026-12-14
- [ADR-0048: Aufgabenfenster](../ADRs/0048-aufgabenfenster-dialog-ueber-dem-board-eine-leseantwort-je-aufgabe-patch-mit-freiwilliger-version-verweise-per-primaerschluessel-und-meldung-je-board.md) (Festlegungen zu `version` und `null`)

## Offene Fragen

- Darf der Sammelweg die Beschreibung ändern (Empfehlung ja, Parität mit dem Einzelweg)? Entscheidet der product-owner (ADR-0098, Frage 1).
- Genügt „nicht wiederholungssicher ohne `version`“ (Empfehlung ja)? Entscheidet der product-owner (ADR-0098, Frage 2).

## Notizen / Quellen

Erster Test (Integration gegen SQL Server, Uhr und Verteiler ersetzt, `mi` mit `bearbeiten` auf „Entwicklung“, Aufgaben #1, #2, #3 mit Titeln „A“, „B“, „C“): (1) drei Einträge mit Titeln „A1“, „B1“ und einem Titel aus 201 Zeichen → `400 titel.ungueltig`, `eintrag: 2`, Titel unverändert, Versionen unverändert, **0** Historienzeilen, 0 Meldungen; (2) dieselben drei Einträge, der dritte nennt eine Aufgabe, die `mi` nicht sieht → `404 aufgabe.nicht-gefunden`, `eintrag: 2`, Körper byte-gleich mit dem einer nicht vorhandenen Aufgabe, **nichts** geändert; (3) wie (2), aber mit einem Haken, der nach dem ersten Schreibblock wirft → nichts geändert (Mutant: Commit je Block → rot); (4) drei gültige Einträge → `200`, drei Versionen +1, je Aufgabe die Historienzeilen des Einzelwegs, **eine** Meldung `aufgaben.geaendert` je Board, erst nach dem Commit; (5) 5001 Einträge → `400 sammel.zu-gross`, Zähler der Datenbankaufrufe **0**; (6) Äquivalenz: jede Änderung aus der Abtastung einzeln über `PATCH /api/aufgaben/{guid}` und als Sammel mit einem Eintrag → gleicher Status, gleicher Code, gleicher Zustand, gleiche Historienzeilen. Ersetzte Provider: Uhr (`TimeProvider`), `IEreignisverteiler`; Haken an `Sammelhaken` wie bei `Aenderungshaken`.

Angriffsfläche (Matrix nötig, Label `sicherheit`; Schreibgrenze über viele Aufgaben, jede Entscheidung des Einzelwegs wird hier für jeden Eintrag erneut getroffen): Eingeladener in einem Eintrag (403, nichts geschrieben); eine unsichtbare Aufgabe unter sichtbaren (404 byte-gleich zu „nicht vorhanden“, Differenztest mit und ohne den Eintrag); Superadmin-Durchgriff gleich dem Einzelweg; Key mit Rechten des Eigentümers, `X-KanbanE-Wer`; Zählung vor Datenbank (5001, `Content-Length` 8 MiB + 1, chunked 9 MiB, langsamer Körper 408); doppelte Aufgabe (zwei Versionen in einem Aufruf); Sperrfolge gegen Deadlock (gegenläufige Listen, 0 × 1205, nie 500); Tabellensperre durch Eskalation (`sys.dm_tran_locks`); Zeit der Antwort hängt nicht von der Sichtbarkeit ab (nur mit Wiederholungen, Zufall und Kontrollpaar werten); Speicher bei vielen gleichzeitigen 8-MiB-Körpern.

Maß-Proben im ersten Bau-Schritt (je höchstens eine halbe Stunde, Wegwerf-Datenbank, vor den Kriterien): (a) 5000 Aufgabenzeilen scheibenweise gesperrt, keine `OBJECT`-Sperre auf `dbo.Aufgabe`; (b) zwei Sitzungen, gegenläufige Listen aus 200 gemeinsamen Ids, 100 Wiederholungen, 0 × 1205; (c) 5000 Titeländerungen am Messbestand über den echten Weg, Antwortzeit und Zahl der Anweisungen (Vision 12: unter 10 s; Ziel dieser Karte unter 5 s).

Betrieb: kein Start, keine Konfiguration. Fehlerpfad: Codes oben; ein Datenbankfehler ist 500 `server.fehler` mit Protokollzeile, der Aufruf hinterlässt nichts. Lange Transaktionen über der Schwelle (1000 ms) werden mit Dauer protokolliert (I0008). Oberfläche: nur `strom.js` und die Fenster, die `aufgabe.geaendert` behandeln, nehmen `aufgaben.geaendert` auf (Board neu lesen); die Maske der Mehrfachauswahl gehört zu I0064.
