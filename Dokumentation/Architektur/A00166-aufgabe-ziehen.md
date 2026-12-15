---
id: A00166
name: Aufgabe Ziehen
code: KanbanE.BL/Aufgaben/Ziehen
ebene: Komponente
eltern: A00031
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Aufgaben/Ziehen/
  - Source/KanbanE.Web/Aufgaben/
verwandt:
  - A00015
  - A00026
  - A00032
  - A00055
  - A00080
  - A00099
  - A00120
  - A00154
domaene:
  - D00018
---

# Aufgabe Ziehen

## Verantwortung

Die Integration wählt in einer Transaktion die oberste Karte einer Spalte, die der Aufrufer halten darf, reserviert sie für ihn, macht ihn zuständig und legt sie oben in die Folgespalte; sie schreibt keinen der Bestände selbst.

## Schnittstellen

- eingehend (Interactor): `AufgabeZiehen.AusfuehrenAsync(AngemeldeterBenutzer, string slug, Ziehanfrage{Von, Nach?}, Instanzkennung?, ct)` → `Gezogen(Aufgabe, Von, Nach, Reservierungsbild) | NichtsFrei | OhneSichtbaresBoard | OhneBearbeitungsrecht | InstanzFehlt | UngueltigeSpalte | KeineFolgespalte` aus `POST /api/boards/{slug}/ziehen` (dünner Adapter `Ziehendpunkt` neben `Aufgabenreservierungsendpunkt`, `.AuchMitKey()`, `.Wirkung(Wirkungen.BoardBearbeiten)`, `Jsonanfrage` mit 16 KiB). Codes: `200` `{aufgabe, von, nach, reservierung}`, `204` ohne Körper (nichts frei, auch für den Verlierer eines Rennens), `400 anfrage.ungueltig | spalte.ungueltig | spalte.keine-folge | instanz.ungueltig | instanz.fehlt`, `403 recht.fehlt`, `404 board.nicht-gefunden` (byte-gleich), `413 anfrage.zu-gross`, `415 anfrage.kein-json`; `409` erst mit I0044.
- eingehend (reine Operationen): `Instanzkennung.Lies(StringValues)` und `Reservierungsfrist` aus [A00154](A00154-aufgabe-reservierung.md); `Spaltennamenpruefung.SindGleich` für `von` und `nach`; die Folgespalte (nächste aktive Spalte nach `Spalte.Position`) als reine Funktion über die Spaltenliste des Boards
- ausgehend (je eine bestehende Operation, nie eigenes SQL auf fremden Tabellen): `PlatzRepository.SperreBoardAsync`, `LiesZielspalteAsync` und `Platzieren.AnAsync(index 0)` ([A00055](A00055-karte-bewegen.md), [A00032](A00032-platzierung.md)); `ReservierungRepository.VersucheAsync` und `LiesBildAsync` ([A00154](A00154-aufgabe-reservierung.md)); `AufgabenRepository.SperreStandAsync`, `ZaehleZustaendigeAsync`, `FuegeZustaendigeEinAsync`, `ErhoeheStandAsync` ([A00031](A00031-aufgaben.md), I0106); `EreignisRepository` (`AufgabeReserviertAnhaengenAsync`, `AufgabeZustaendigeAnhaengenAsync`, `WechselAnhaengenAsync`); `RechteRepository` (Sicht und Stufe `bearbeiten` **am Board des Slugs**, nach der Boardsperre gelesen; nicht `Bearbeitungsrecht.Gilt`) und `RechteRepository.FindeSichtbaresAsync` ([A00015](A00015-rechte.md)); `HandelndePersonIdPflicht` ([A00120](A00120-handelnde-person.md)); `TimeProvider`
- ausgehend: nach dem Commit **eine** Meldung `aufgabe.bewegt` **nur am Zugboard** und, wenn Reservierung oder Zuständigkeit geschrieben wurden, **eine** `aufgabe.geaendert` **an jedem nicht gelöschten Board der Aufgabe** an [A00080](A00080-ereignisverteiler.md); nichts bei `204`, Abweisung oder Rollback
- Datenhoheit: keine eigene Tabelle, keine Migration; der Baustein ist **kein** Schreiber von `dbo.AufgabeReservierung`, `dbo.Platz`, `dbo.AufgabeZustaendige` oder `dbo.Aufgabe` (Architekturtest, Erweiterung der Wächter aus A00154)
- Zusatzregeln (nur genannt, nicht in dieser Karte): I0045 Entnahme aus Menschen-Spalten (`403`), I0044 WIP-Grenze der Zielspalte (`409`); beide an der Stelle `Zusatzregeln(agent)` aus A00055, vor der Auswahl

## Abhaengigkeiten

- [A00031 Aufgaben](A00031-aufgaben.md) (Eltern), [A00154 Aufgabe Reservierung](A00154-aufgabe-reservierung.md), [A00055 Karte bewegen](A00055-karte-bewegen.md), [A00032 Platzierung](A00032-platzierung.md), [A00026 Ereignisse](A00026-ereignisse.md), [A00015 Rechte](A00015-rechte.md), [A00005 Datenzugriff](A00005-datenzugriff.md)
- Nutzer (geplant): I0044 (WIP-Grenze zählt Ziehen mit), I0045 (Menschen-Spalten), I0074 (Anzeige des Schlosses), die Factory-Instanz („Nächste Karte ziehen“ je Auftrag)

## Entscheidungen

- [ADR-0110: Nächste Karte ziehen](../ADRs/0110-naechste-karte-ziehen-board-sperre-zuerst-lock-freier-vorfilter-versuch-je-kandidat-aus-adr-0099-zustaendig-ist-der-aufrufer-204-wenn-nichts-frei-ist-ein-weg-im-topic-aufgaben.md) — Akzeptiert, 2026-12-15 (zwei Fragen an den PO mit Empfehlung)
- [ADR-0099: Reservieren und freigeben](../ADRs/0099-reservieren-und-freigeben-eigene-tabelle-je-aufgabe-besitzer-ist-benutzer-und-instanz-ein-bedingtes-update-mit-insert-entscheidet-den-wettlauf-frist-24-stunden-kooperatives-schloss-ohne-versionssprung.md) — Akzeptiert, 2026-12-14 (Vertrag für „Ziehen“, Festlegung 13)
- [ADR-0022: Karte bewegen](../ADRs/0022-karte-bewegen-platz-zwischen-karten-sperre-je-board-historie-nur-fuer-den-spaltenwechsel-und-ziehen-per-zeiger.md) — Akzeptiert, 2026-11-29 (Sperre je Board, Platz oben)

## Offene Fragen

- `204` oder `404` bei „nichts zu ziehen“; Aufrufer hinzufügen oder Zuständige ersetzen — entscheidet der product-owner (ADR-0110, Fragen 1–2); bis zur Antwort gilt die Empfehlung (`204`, hinzufügen).
- Probe vor dem Merge: vier Sitzungen und drei Boards mit gegenläufiger Kartenfolge, 0 × 1205 (ADR-0110, Pre-Mortem 2, Festlegung 11); sonst neue ADR zur Sperrfolge. Die Sperrfolge gegen den Sammelweg (ADR-0098, `karte/36`) ist am Papier entschieden (Notizen); fahren muss sie der Test B8 nach dem Merge von #36.

## Notizen / Quellen

**Ist** (`main` 77e730e6): kein Weg `ziehen`; `VersucheAsync` und `LiesBildAsync` sind vorhanden (`internal`, `ReservierungRepository`), `Platzieren` und die Zuständigen-Operationen auch; eine Klassenreihenfolge oder ein Feld „gesperrt“ gibt es im Modell nicht. **Soll**: ein Interactor, ein Adapter, eine reine Folgespaltenfunktion, eine Vorfilter-Abfrage in einem Leser des Topics Aufgaben, zwei Zeilen in der Wegliste (Wirkung `board`, Stufe `bearbeiten`), keine Migration.

**Auswahl**: „oberste“ ist die kleinste `Position` in `dbo.Platz` der Spalte (die Reihenfolge des Menschen; Klasse, Signal und Label tragen keinen Rang); „frei“ heißt: keine Reservierungszeile, eine abgelaufene (`Reservierungssicht.Lebend` mit `@Jetzt`) oder die eigene (Benutzer und Kennung); „gesperrt“ ist allein die fremde lebende Reservierung. Checklisten-Teilaufgaben sind keine Karten, ausgegliederte schon. Archivierte Karten haben keinen Platz (I0111) und kommen nie vor. Eine Karte auf mehreren Boards wird auf **diesem** Board verlegt; ihre Reservierung gilt für alle.

**Sperrfolge gegen den Sammelweg** (Papierprüfung, ADR-0110 Festlegung 11): Der Sammelweg I0036 (A00152/A00153) nimmt **keine** Boardzeile, nur Aufgabenzeilen aufsteigend (Server-Ordnung) in Scheiben zu 1000; I0064 (Bewegen, Archivieren) nimmt Boards zuerst, dann Aufgaben aufsteigend. Der Zug nimmt Board → Aufgaben **in Positionsfolge, nicht nach Id**. Ein Zyklus braucht einen Zug, der eine Aufgabenzeile hält und eine zweite erwartet: Sammel hält Id 5 und wartet auf Id 9, der Zug hält Id 9 (verlorenes Rennen) und will Id 5. Das gleiche gilt Zug gegen Zug auf zwei Boards. Das Board hilft nicht: „Sammelweg sperrt Boards zuerst“ schließt den Zug-gegen-Zug-Fall nicht aus und ändert #36. **Regel**: der Zug wartet nie auf eine Aufgabenzeile, während er eine hält (erste Sperre mit Warten, jede weitere `NOWAIT`, 1222 → nächste Karte); damit steht er nie auf der Aufgabenseite einer Warteschleife, und der Sammelweg bleibt unberührt. Die ursprüngliche Karte des Sicherheits-Befunds (20 Zuständige) erledigt schon der Vorfilter. Kosten: ein Zug überspringt eine zweite Karte, die gerade ein Sammelaufruf hält (selten, Millisekunden). Verworfen: Sammelweg zuerst Boards (ändert #36, löst Zug–Zug nicht), Zug sperrt Kandidatenblock aufsteigend nach Id (bricht „oberste Karte“), Wiederholung bei 1205 (X00007: keine Wiederholungsschleife).

**Sperrfolge** (X00007): Boardzeile `UPDLOCK, ROWLOCK` (dann erst Sicht und Recht lesen) → `von`/`nach` `HOLDLOCK` → je Kandidat Aufgabenzeile `UPDLOCK` (die erste mit Warten, **jede weitere mit `NOWAIT`**, 1222 = Kandidat belegt → nächster; ADR-0110 Festlegung 11) → Reservierung (Versuch) → Zuständige → Stand → Platz → Ereignisse. **Reihenfolge der Abweisungen**: 401 → 415 → 413 → Form → Form des Instanz-Kopfes (wenn da) → Transaktion: Board sichtbar (404) → Recht (403) → Kopf fehlt (400) → Spalten (400) → Zusatzregeln → Auswahl.

**Erster Test** (Integration gegen SQL Server, `GestellteUhr`, Verteiler aufzeichnend; Board `entwicklung` mit „Bereit“ (A, B, C), „In Arbeit“ (leer), „Fertig“; Benutzer `st` mit Key und Wer `entw`, `tk` mit Key und Wer `rev`, `mi` Mensch, `jb` eingeladen): (1) `st` mit `lauf-7` zieht von „Bereit“ → 200, A liegt zuoberst in „In Arbeit“, Reservierung `Neu` (Person `entw`, `lauf-7`, `Beginn` = Uhr, `laeuftAb` = +24 h), `entw` zuständig, Stand +1, Historie `aufgabe.reserviert`, `aufgabe.zustaendige`, ein Spaltenwechsel, Meldungen `bewegt` 1 und `geaendert` 1; (2) `tk` mit `lauf-8` → B; (3) „Bereit“ mit **einer** freien Karte, zwei Aufrufe gleichzeitig über den Haken zwischen Vorfilter und Versuch (deterministisch) → einer 200, einer 204, Zeilen, Historie und Meldungen +0 beim Verlierer; (4) A fremd und lebend reserviert → der Aufruf nimmt B; A abgelaufen (Uhr +24 h) → A (`Uebernommen`); A eigen → A (`Verlaengert`, keine Reservierungshistorie); (5) `jb` ohne Instanz-Kopf → 403, `nach` fehlt und `von` ist „Fertig“ → 400 `spalte.keine-folge`; unsichtbares Board ohne Kopf → 404 byte-gleich; (6) Zuständigen-Obergrenze: A mit 20 anderen Zuständigen → vom **Vorfilter** übersprungen (keine Aufgabensperre, kein Schloss); Zähler gleich bei 0, 10, 100 solchen Karten; (7) B8: ein Sammelaufruf hält die Aufgabe mit der höheren Id, der Zug (erste Karte verloren) will sie als zweite → 1222 → nächste Karte, kein 1205; (8) Karte X auf zwei Boards, `ed` nur auf dem anderen: 403; `bewegt` nur am Zugboard, `geaendert` an beiden.

Betrieb: kein Start, keine Konfiguration, keine Migration. Fehlerpfad: Codes oben, Datenbankfehler 500 mit Protokollzeile ([X00004](Aspekte/X00004-fehlerbehandlung.md)); Protokoll `aufgabe.gezogen`, `aufgabe.ziehen-leer`, `aufgabe.ziehen-abgewiesen` mit Ids und Längen, nie Kennung oder Spaltenname ([X00001](Aspekte/X00001-logging-und-diagnose.md)). Last: höchstens 6 Anweisungen im Normalfall (Board, Sicht und Recht, Spalten, Vorfilter einschließlich Zuständigen-Prüfung, Aufgabe, Versuch 1–2, Zuständige, Stand, Platz, Historie), je verlorenes Rennen 3 mehr; der Zähler ist unabhängig von der Zahl der Karten und der Reservierungen. Body-Grenze: Bestand 16 KiB (`Jsonanfrage`), `413 anfrage.zu-gross`; Grenzprobe fürs Gate `Content-Length: 16385` und chunked mit 1 MiB.

Angriffsmatrix: nötig (Label `sicherheit`, security-reviewer vor dem Bau): neuer Schreibweg mit Kopf- und Körpereingabe, Sichtbarkeits- und Rechtegrenze, Wettlauf, Eingabe im Protokoll, Spaltenname als Eingabe (Normalisierung, Länge). Oberfläche: nicht betroffen (der Weg ist ein Agentenweg; die Karte erscheint über `aufgabe.bewegt` im bestehenden Strom; das Schloss zeigt I0074).
