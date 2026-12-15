---
id: A00031
name: Aufgaben
code: KanbanE.BL/Aufgaben
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Aufgaben/
verwandt:
  - A00024
  - A00025
  - A00026
  - A00032
  - A00114
  - A00147
  - A00151
  - A00154
  - A00152
  - A00153
  - A00155
  - A00159
  - A00164
  - A00166
  - A00182
  - A00179
domaene: []
---

# Aufgaben

## Verantwortung

Das Topic Aufgaben besitzt die boardunabhängige Aufgabe (GUID, Nummer, Titel, Zuständige) und ihren Schreibweg; kein anderes Topic schreibt in `Aufgabe` und `AufgabeZustaendige`.

## Schnittstellen

- eingehend: `AufgabeAnlegen.AusfuehrenAsync(AngemeldeterBenutzer, Aufgabenanfrage{Titel, Board, Zustaendige, Spalte?}, ct)` → `AufgabeAngelegt | TitelAbgelehnt | ZustaendigeAbgelehnt | OhneBoard | OhneSichtbaresBoard | OhneBearbeitungsrecht | UnzulaessigeSpalte | UnbekannteZustaendige` aus `POST /api/aufgaben` ([A00003](A00003-host-und-api.md)); später Sammelanlegen (I0096), Duplizieren (I0097); `key` (I0039, geplant, ADR-0100): `Aufgabenanfrage` bekommt `Schluessel?`, das Ergebnis `SchluesselGetroffen` (200 mit dem gespeicherten Stand) — Komponente [A00155](A00155-aufgabe-schluessel.md); Anlegen ohne Board (I0098) in [A00164](A00164-aufgabe-ohne-board-anlegen.md) (`POST /api/aufgaben/ohne-board`, ADR-0108)
- ausgehend: Tabellen `dbo.Aufgabe` und `dbo.AufgabeZustaendige` über [A00005 Datenzugriff](A00005-datenzugriff.md) (eigenes Repository im Topic)
- ausgehend: `PlatzRepository.LiesAnlageortAsync` und `PlatziereObenAsync(tx, ort, aufgabeId)` ([A00032](A00032-platzierung.md)), `NummernkreisRepository.NaechsteAsync(tx, kreis)` ([A00025](A00025-nummernkreise.md)), `RechteRepository.FindeSichtbaresAsync(benutzer, slug)` mit `Boardstufe.Bearbeiten` ([A00015](A00015-rechte.md)), `EreignisRepository.AufgabeAngelegtAnhaengenAsync` und `ZugangAnhaengenAsync` ([A00026](A00026-ereignisse.md)); nach dem Commit `IEreignisverteiler.Melden` ([ADR-0007](../ADRs/0007-rechtepruefung-und-ereignisstrom.md))
- ausgehend: eine Frage an das Topic `Personen` („welche dieser Kürzel sind unbekannt?“, `PersonenRepository.UnbekannteKuerzelAsync`), nie die Tabelle
- eingehend (Soll, I0035, ADR-0097): `AufgabenSeiteLesen` aus `GET /api/aufgaben` ([A00151](A00151-aufgabenliste-lesen.md)); das Topic besitzt dafür die neue Spalte `Aufgabe.Eingang` (Anlagefolge, Standardwert aus `dbo.AufgabeEingang`, nach dem Anlegen unveränderlich); die Liste schreibt nichts
- eingehend (Soll, I0095, ADR-0104): `AufgabeAnlegen` nimmt zusätzlich `klasse`, `labels`, `faellig`, `herkunft` und das Flag `schnelleingabe`; bei gesetztem Flag deutet [A00159 Schnelleingabe](A00159-schnelleingabe.md) den Titel (Zerlegung und Auflösung in derselben Transaktion); der Schreibkern `Aufgabenanlegeschritt` schreibt Klasse, Labels, Fälligkeit und Herkunft mit der Historienzeile des Änderungsweges (Stand 1, keine Migration)
- Zeit und GUID über Provider
- eingehend (geplant, ADR-0048): `AufgabeLesen` aus `GET /api/aufgaben/{guid}` ([A00098](A00098-aufgabe-lesen.md)) und `AufgabeAendern` aus `PATCH /api/aufgaben/{guid}` ([A00099](A00099-aufgabe-aendern.md)); das Topic schreibt dann zusätzlich `AufgabeBeschreibung` und `AufgabeLabel` und die Spalten `Version`, `KlasseId`, `Faellig`

## Abhaengigkeiten

- [A00005 Datenzugriff](A00005-datenzugriff.md)
- [A00024 Boards](A00024-boards.md), [A00025 Nummernkreise](A00025-nummernkreise.md), [A00026 Ereignisse](A00026-ereignisse.md), [A00015 Rechte](A00015-rechte.md), [A00052 Personen](A00052-personen.md) (Zuständige); vom Topic Benutzer kommt nur der angemeldete Benutzer als Eingabe ([A00021](A00021-benutzer.md))
- Kinder (geplant): [A00098 Aufgabe lesen](A00098-aufgabe-lesen.md), [A00180 Aufgabe Verlauf](A00180-aufgabe-verlauf.md), [A00099 Aufgabe ändern](A00099-aufgabe-aendern.md), [A00104 Teilaufgabe ausgliedern](A00104-teilaufgabe-ausgliedern.md), [A00114 Fortschritt und Kurzstatus](A00114-aufgabe-fortschritt.md), [A00147 Commit-Verweise](A00147-aufgabe-commit-verweise.md), [A00151 Aufgabenliste lesen](A00151-aufgabenliste-lesen.md), [A00154 Aufgabe Reservierung](A00154-aufgabe-reservierung.md), [A00152 Sammelrahmen](A00152-sammelrahmen.md), [A00153 Aufgaben gesammelt ändern](A00153-aufgaben-gesammelt-aendern.md), [A00155 Schlüssel](A00155-aufgabe-schluessel.md), [A00159 Schnelleingabe](A00159-schnelleingabe.md), [A00164 Aufgabe ohne Board anlegen](A00164-aufgabe-ohne-board-anlegen.md), [A00166 Aufgabe Ziehen](A00166-aufgabe-ziehen.md), [A00182 Aufgaben gesammelt anlegen](A00182-aufgaben-gesammelt-anlegen.md), [A00179 Abhängigkeiten](A00179-aufgabe-abhaengigkeiten.md)

## Entscheidungen

- [ADR-0122: Mehrere Aufgaben aus einer Liste](../ADRs/0122-mehrere-aufgaben-aus-einer-liste-ein-weg-auf-dem-sammelrahmen-ein-board-je-aufruf-mengenform-nummern-in-zeilenfolge-schluessel-je-zeile-erster-fehler-eine-meldung-je-board.md) — Akzeptiert, 2026-12-16 (Art „anlegen“, [A00182](A00182-aufgaben-gesammelt-anlegen.md))

- [ADR-0098: Sammelanfragen in einer Transaktion](../ADRs/0098-sammelanfragen-in-einer-transaktion-ein-rahmen-fuer-alle-sammelwege-gesammelt-aendern-ueber-patch-api-aufgaben-mengenform-mit-den-regeln-des-einzelwegs-sperren-aufsteigend-in-bloecken-fehlerfeld-eintrag-eine-meldung-je-board.md) — Akzeptiert, 2026-12-14 (Rahmen A00152, Art A00153)
- [ADR-0016: Aufgabe im Dialog anlegen — Aufgabe und Nummer in einer Transaktion, Platz oben ohne Umnummerieren, Zuständige über das Kürzel, Tastenregister der Oberfläche](../ADRs/0016-aufgabe-anlegen-aufgabe-platz-oben-zustaendige-und-dialog.md) — Akzeptiert, 2026-11-28
- [ADR-0014: Historie — anhängende Ereignistabellen neben dem Zustand](../ADRs/0014-historie-als-anhaengende-ereignisse-neben-dem-zustand.md) — Akzeptiert, 2026-11-28
- [ADR-0013: Boards — Schlüssel und Slug, Spalten, Nummernkreis als Zählerzeile, Rechte je Board, Anlegen als eine Transaktion](../ADRs/0013-boards-schluessel-nummernkreis-rechte-und-anlegen.md) — Akzeptiert, 2026-11-28
- [ADR-0048: Aufgabenfenster — Dialog über dem Board, eine Leseantwort je Aufgabe, PATCH mit freiwilliger Version, Verweise per Primärschlüssel, Meldung je Board](../ADRs/0048-aufgabenfenster-dialog-ueber-dem-board-eine-leseantwort-je-aufgabe-patch-mit-freiwilliger-version-verweise-per-primaerschluessel-und-meldung-je-board.md) — Akzeptiert, 2026-12-02 (Lesen, Ändern, Version, Beschreibung, Verweise per Primärschlüssel)
- [ADR-0049: Verweise per Primärschlüssel — Zuständige per PersonId, Anwendung mit Surrogat-Id, Ereignisse neu per Id (Altform bleibt), Schemaregel als Architekturtest](../ADRs/0049-verweise-per-primaerschluessel-zustaendige-per-person-id-anwendung-mit-surrogat-id-ereignisse-neu-per-id-altform-bleibt-schemaregel-als-architekturtest.md) — Akzeptiert, 2026-12-02
- [ADR-0054: Zyklenfreiheit in allen Topics — Herkunft im Lesen als eigener Lesewert, R6 mit Ringsuche für alle Topics](../ADRs/0054-zyklenfreiheit-in-allen-topics-herkunft-im-lesen-als-eigener-lesewert-verweise-nur-ueber-typen-auf-oberster-ebene-vor-adr-0053.md) — Akzeptiert, 2026-12-03

- [ADR-0067: Fortschritt und Kurzstatus an der Aufgabe](../ADRs/0067-fortschritt-und-kurzstatus-an-der-aufgabe-eigene-tabelle-mit-einer-zeile-je-aufgabe-ersetzen-statt-aendern-ohne-version-und-ohne-historienzeile-eigene-meldung-aufgabe-fortschritt-und-nur-manuelles-loeschen.md) — Akzeptiert, 2026-12-08 (eigene Tabelle `AufgabeFortschritt`, ohne Version und Historie)
- [ADR-0092: Commit-Verweise hinterlegen](../ADRs/0092-commit-verweise-hinterlegen-eigene-tabelle-je-aufgabe-mit-anwendungs-id-und-hash-ein-sammelweg-alles-oder-nichts-praefix-gilt-als-doppelt-ohne-versionssprung-mit-historienzeile-und-meldung.md) — Akzeptiert, 2026-12-13 (eigene Tabelle `AufgabeCommit`, Sammelweg alles oder nichts, ohne Versionssprung, mit Historienzeile)
- [ADR-0099: Reservieren und freigeben](../ADRs/0099-reservieren-und-freigeben-eigene-tabelle-je-aufgabe-besitzer-ist-benutzer-und-instanz-ein-bedingtes-update-mit-insert-entscheidet-den-wettlauf-frist-24-stunden-kooperatives-schloss-ohne-versionssprung.md) — Akzeptiert, 2026-12-14 (eigene Tabelle `AufgabeReservierung`, Besitz je Benutzer und Kennung, Wettlauf in der Datenbank, Frist 24 h über den Provider, kooperativ, ohne Versionssprung)
- [ADR-0100: Idempotent anlegen über einen Fremdschlüssel — der Schlüssel hängt an der Karte auf einem Board, die Datenbank entscheidet den Wettlauf, eine Wiederholung liest nur](../ADRs/0100-idempotent-anlegen-ueber-einen-fremdschluessel-schluessel-an-der-karte-auf-dem-board-eigene-tabelle-mit-fremdschluessel-auf-den-platz-die-datenbank-entscheidet-den-wettlauf-wiederholung-liest-nur-und-ignoriert-den-inhalt.md) — Akzeptiert, 2026-12-14 (eigene Tabelle `AufgabeSchluessel` mit Fremdschlüssel auf den Platz, 201/200, Wettlauf über die Eindeutigkeit)

- [ADR-0104: Schnelleingabe mit Kürzeln](../ADRs/0104-schnelleingabe-mit-kuerzeln-eine-regel-auf-dem-server-vorschau-als-trockenlauf-desselben-interactors-flag-und-strukturierte-felder-an-der-api-unbekanntes-bleibt-text-folgezeilen-je-feld.md) — Akzeptiert, 2026-12-15 (eine Regel auf dem Server, Vorschau als Trockenlauf, Flag und strukturierte Felder, Folgezeilen je Feld)
- [ADR-0108: Aufgabe ohne Board — eigener Weg ohne Nummer, Nummer beim ersten Platz unter der Sperre der Aufgabenzeile, Zählerzeile bleibt, Sichtbarkeit und Maske gehören I0128](../ADRs/0108-aufgabe-ohne-board-eigener-weg-ohne-nummer-nummer-beim-ersten-platz-unter-der-sperre-der-aufgabenzeile-zaehlerzeile-bleibt-sichtbarkeit-und-maske-gehoeren-i0128.md) — Akzeptiert, 2026-12-15 (Anlegen ohne Board, Nummer beim ersten Platz; [A00164](A00164-aufgabe-ohne-board-anlegen.md))
- [ADR-0120: Abhängigkeiten zwischen Aufgaben](../ADRs/0120-abhaengigkeiten-zwei-tabellen-braucht-und-verwandt-kreispruefung-ebenenweise-mit-deckel-unter-einem-schloss-wartet-auf-beim-lesen-abgeleitet.md) — Akzeptiert, 2026-12-15 (zwei Tabellen `AufgabeBraucht`/`AufgabeVerwandt`, Kreisprüfung mit Deckel unter einem Schloss, „wartet auf“ beim Lesen abgeleitet)

## Offene Fragen

- Kürzel einer Person unveränderlich? Entschieden vom Betreiber 2026-12-02: änderbar nach Folgenwarnung (#202); die Aufgabe hängt darum per `PersonId` an der Person (ADR-0049).
- Die kleine Kürzelliste gibt es zweimal, `Aufgaben/Kuerzelliste` (Eingabe, Ergebnis `UnbekannteZustaendige`) und `Boards/Ansicht/Kartenzustaendige` (Anzeige an der Karte); bewusst nicht zusammengelegt: sie gehören verschiedenen Topics mit verschiedenem Sinn (Eingabe der Anlage gegen Anzeige einer Karte), eine gemeinsame Klasse hängte die Ansicht an die Aufgaben oder verlangte einen geteilten Kern für zehn Zeilen.
- Titel 1–200 Zeichen; der Auftrag nennt keine Grenze.
- `AufgabeZustaendige.Kuerzel` mit Fremdschlüssel auf `Person.Kuerzel` und die Kürzel im Ereigniswert von `aufgabe.angelegt` widersprechen der Betreiber-Regel 2026-12-02 (Verweise nur per Primärschlüssel); Umbaukarte vorgeschlagen (ADR-0048, Folgeaufgaben), vor I0106.

## Notizen / Quellen

Eine Transaktion, Reihenfolge: Board lesen, Spalte lesen `WITH (HOLDLOCK)` → Aufgabe und Zuständige einfügen → Platz (Folge) → Ereignis und Zugang → Zähler → Kreis und Nummer in die eigene Zeile. `Aufgabe.Id` GUID, geclustert; `NummernkreisId`/`Nummer` NULL bis zum ersten Board; `UX_Aufgabe_Nummer (NummernkreisId, Nummer) WHERE Nummer IS NOT NULL` (ein `UNIQUE` ließe nur eine Aufgabe ohne Nummer zu, Probe). Zuständige als Kürzel (≤ 8), geprüft über das Topic Personen, mit Fremdschlüssel auf `Person.Kuerzel` schon in `0006_aufgabe.sql`; `Titel` ist `NVARCHAR(400)` für höchstens 200 Codepunkte. Die API setzt bei fehlendem `zustaendige` keine Zuständigen; die Vorbelegung sendet der Dialog.

Körpergrenze: Bestand 16 KiB (`Jsonanfrage.HoechstgroesseInByte`), vor dem Lesen gesetzt; Abweisung `413 anfrage.zu-gross`; Grenzprobe fürs Gate: `Content-Length: 16385` und chunked 1 MiB.

Erster Test (Einheit, Zeit, GUID und Verteiler ersetzt): Testrepository, Benutzer `mi` mit Recht „bearbeiten“ auf `entwicklung` (leere erste Spalte), `AufgabeAnlegen` mit „Login reparieren“ und `["mi"]` → `Angelegt`, feste GUID, Nummer 1, Platz in der ersten Spalte mit dem ersten Folgenwert, Zuständige `mi`, ein Ereignis `aufgabe.angelegt`, ein Zugang, der Verteiler hat die Meldung nach dem Commit; zweite Eingabe → Nummer 2 und ein kleinerer Positionswert. Integrationstest gegen SQL Server: 20 parallele Anlegen mit jedem zehnten Rollback → Nummern `1..n`, Plätze ohne Doppel, keine Verklemmung, Zähler-UPDATEs je Anlegen = 1.

Betrieb: kein Start, keine Konfiguration. Fehlerpfad: `TitelUngueltig`/`ZustaendigeUnbekannt`/`SpalteUngueltig` → 400, `KeinRecht` → 403, `BoardNichtGefunden` → 404, Datenbankfehler → 500 mit Protokollzeile ([X00004](Aspekte/X00004-fehlerbehandlung.md)); jede Protokollzeile nennt Board, Aufgabe und Ergebnis, nie den Titel.

**Soll nach ADR-0049 (#201)**: `AufgabeZustaendige (AufgabeId, PersonId)` mit PK auf beiden und `FK_AufgabeZustaendige_Person` auf `Person(Id)`, Index `IX_AufgabeZustaendige_Person (PersonId, AufgabeId)`; Migration `0017` übernimmt den Bestand. Die API bleibt bei Kürzeln: am Eingang fragt das Topic `Personen` nach den Ids der Kürzel (Binärvergleich), gespeichert wird die Id; die Boardsicht liest das Kürzel über `JOIN dbo.Person`. `aufgabe.angelegt` schreibt `zustaendigeIds`; die Altform `zustaendige: [Kürzel]` bleibt in alten Zeilen. Ist bis zum Bau von #201: Kürzel-Spalte wie oben beschrieben (Abweichung, Befund der Schemaregel).
