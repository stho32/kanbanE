---
id: A00147
name: Aufgabe Commit-Verweise
code: KanbanE.BL/Aufgaben/Commits
ebene: Komponente
eltern: A00031
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Aufgaben/Commits/
  - Source/KanbanE.Web/Aufgaben/
verwandt:
  - A00026
  - A00080
  - A00089
  - A00098
  - A00099
  - A00114
domaene: []
---

# Aufgabe Commit-Verweise

## Verantwortung

Der Baustein hinterlegt Verweise `<kürzel>:<hash>` auf Commits an einer Aufgabe, je Aufruf alles oder nichts, ohne den Commit zu prüfen.

## Schnittstellen

- Datenhoheit: der Baustein ist der einzige Schreiber von `dbo.AufgabeCommit`.
- eingehend: `CommitsHinterlegen.AusfuehrenAsync(AngemeldeterBenutzer, Aufgabenkennung, IReadOnlyList<string> elemente, ct)` → `Hinterlegt(Aufgabenbild) | Unveraendert(Aufgabenbild) | CommitsUngueltig | ZuVieleImAufruf | AnwendungUnbekannt | ZuVieleAnDerAufgabe | NichtGefunden | OhneBearbeitungsrecht` aus `POST /api/aufgaben/{guid}/commits` (dünner Adapter `Aufgabencommitendpunkt`, `.AuchMitKey()`, `.Wirkung(Wirkungen.AufgabeBearbeiten)` ab ADR-0088, Körper `{"commits": ["kd:3f2a9c1", …]}` höchstens 64 KiB vor dem Puffern); Antwort `200` mit der Leseantwort ([A00098](A00098-aufgabe-lesen.md)), auch bei `Unveraendert`; Codes `400 aufgabe.ungueltig | anfrage.ungueltig | commits.ungueltig | commits.zu-viele | commits.anwendung-unbekannt`, `403 recht.fehlt`, `404 aufgabe.nicht-gefunden`, `408`, `413 anfrage.zu-gross`, `415 anfrage.kein-json`
- ausgehend: `dbo.AufgabeCommit (AufgabeId, Nr, AnwendungId, Hash)` über [A00005 Datenzugriff](A00005-datenzugriff.md), eigenes Repository `AufgabeCommitRepository` im Topic (einziger Schreiber); `Bearbeitungsrecht` über [A00015 Rechte](A00015-rechte.md); Sperre der Aufgabe über `AufgabenRepository.SperreStandAsync` (ohne `ErhoeheStandAsync`: **kein** Versionssprung)
- ausgehend: Frage an [A00089 Anwendungsregister](A00089-anwendungsregister.md) „Ids dieser Kürzel“ (eine Abfrage je Aufruf, `Anwendungsauskunft`), Sperre je beteiligter Anwendung in aufsteigender Id (`AnwendungRepository.SperreAsync`)
- ausgehend: eine Historienzeile `aufgabe.commits` je Aufruf mit Neuem (`EreignisRepository`, Werte per `anwendungId`, nie Kürzel), nach dem Commit je Board einmal `aufgabe.geaendert` an [A00080](A00080-ereignisverteiler.md)
- rein: `Commitverweis.Pruefe(element)` (Kürzel nach `Anwendungskuerzel`, Hash `[0-9a-f]{7,64}`, nie gefaltet) und `Commitverweis.Deckt(a, b)` (gleiche Anwendung, einer der Hashes Präfix des anderen)
- Lesen (Leser, kein Schreiber): [A00098](A00098-aufgabe-lesen.md) liefert `commits: [{anwendung, hash}]` nach `Nr` mit dem heutigen Kürzel (`JOIN dbo.Anwendung`) und nimmt `commits` in `ansichten` auf, sobald ein Verweis besteht (`Ansichtenliste.Rechne` mit Befund `{hatKosten, hatCommits, hatLaeufe}`)
- Zähler (Leser des Topics Anwendungsregister): `AnwendungRepository` zählt beim Entfernen `DISTINCT AufgabeId` über `AufgabeHerkunft` **und** `AufgabeCommit` (nur lesend, wie bisher für die Herkunft)

## Abhaengigkeiten

- [A00031 Aufgaben](A00031-aufgaben.md) (Eltern), [A00005 Datenzugriff](A00005-datenzugriff.md), [A00015 Rechte](A00015-rechte.md), [A00026 Ereignisse](A00026-ereignisse.md), [A00080 Ereignisverteiler](A00080-ereignisverteiler.md), [A00089 Anwendungsregister](A00089-anwendungsregister.md), [A00098 Aufgabe lesen](A00098-aufgabe-lesen.md) (Antwort)

## Entscheidungen

- [ADR-0092: Commit-Verweise hinterlegen](../ADRs/0092-commit-verweise-hinterlegen-eigene-tabelle-je-aufgabe-mit-anwendungs-id-und-hash-ein-sammelweg-alles-oder-nichts-praefix-gilt-als-doppelt-ohne-versionssprung-mit-historienzeile-und-meldung.md) — Akzeptiert, 2026-12-13 (Fragen an den PO mit Empfehlung)
- [ADR-0049: Verweise per Primärschlüssel](../ADRs/0049-verweise-per-primaerschluessel-zustaendige-per-person-id-anwendung-mit-surrogat-id-ereignisse-neu-per-id-altform-bleibt-schemaregel-als-architekturtest.md) — Akzeptiert, 2026-12-02 (Festlegungen 2, 3, 5)
- [ADR-0040: Register der Anwendungen](../ADRs/0040-register-der-anwendungen-pflegen-eigene-tabelle-kuerzel-fest-repository-text-nie-aufgerufen-lesen-fuer-jeden-pflegen-nur-superadmin-und-entfernen-nur-ohne-gebundene-boards.md) — Akzeptiert, 2026-12-01 (I0122 ist einer der drei Leser)
- [ADR-0064: Mit API-Key aufrufen](../ADRs/0064-mit-api-key-aufrufen-datenwege-einzeln-per-auchmitkey-nach-regel-rechte-des-eigentuemers-key-schema-und-zugangsgrenze-in-der-beschreibung-strom-eigene-interaction.md) (Regel für `.AuchMitKey()`)

## Offene Fragen

- Wortlaut der Meldung „Anwendung in Gebrauch“ mit Commit-Verweisen und Sperren des Entfernens trotz Artboard-Satz „bleiben stehen“? Empfehlung: Wortlaut „… in Herkunft oder Commit-Verweisen. Entferne zuerst diese Verweise.“, Entfernen sperren; entscheidet der product-owner (ADR-0092, Fragen 1 und 2).
- Obergrenzen 500 je Aufruf und je Aufgabe, 64 KiB Körper: Empfehlung ja; entscheidet der product-owner (ADR-0092, Frage 3).

## Notizen / Quellen

Reihenfolge der Transaktion (Muster der Herkunft, ADR-0092 Festlegung 5): Form und Körper und Register vor der Datenbank → Aufgabe mit `UPDLOCK` → sichtbar (sonst 404, byte-gleich) → Recht (403) → Anwendungen in aufsteigender Id sperren → Bestand lesen (eine Abfrage) → je Element `Deckt` gegen Bestand und bisher Angenommene → Obergrenze → alle Neuen mit einer Anweisung einfügen → Historienzeile → Commit → Meldungen. Kein `Version + 1`, kein `GeaendertAm` an der Aufgabe; ohne Neues schreibt der Aufruf nichts (keine Zeile, keine Historie, keine Meldung).

Erster Test (Integration gegen SQL Server, Uhr und Verteiler ersetzt, Register mit `kd` und `gw`, `mi` mit `bearbeiten` auf „Entwicklung“, Aufgabe #1): (1) `["kd:3f2a9c1", "xx:9c6b91f"]` → `AnwendungUnbekannt`, **0 Zeilen**, 0 Historienzeilen, 0 Meldungen, Version unverändert; (2) `["kd:3f2a9c1"]` → `Hinterlegt`, eine Zeile mit `AnwendungId` von `kd` und Hash `3f2a9c1` („wie er kam“), Version unverändert, eine Historienzeile `aufgabe.commits` ohne Kürzel im Wert, je Board eine Meldung erst nach dem Commit, `ansichten` = inhalt, zeiten, details, commits, verlauf (ein Aufruf ohne Verweis davor: ohne `commits`); (3) derselbe Aufruf noch einmal → `Unveraendert`, Zeilen, Historie und Meldungen +0; (4) `["kd:3f2a9c1d44e0"]` (Präfix gedeckt) und danach `["kd:3f2a9c"]` (6 Zeichen → `CommitsUngueltig`) → nichts; `["gw:3f2a9c1"]` → neu (andere Anwendung). Kontrollpaare: 6/7 und 64/65 Zeichen, `3F2A9C1` (Großbuchstabe), `kd:3f2a9c1:ab`, `:3f2a9c1`, `kd:`, `[]`, Element keine Zeichenkette; 500 Verweise gehen, der 501. in einem Aufruf und der 501. an der Aufgabe nicht (nichts gespeichert; derselbe Aufruf an der Grenze noch einmal → 200). Absteigende Aufnahme (`b…`, dann `a…`) → Leseantwort zeigt `b…` zuerst. Nach Kürzelwechsel `kd` → `kx`: Leseantwort zeigt `kx:3f2a9c1`, geänderte Zeilen in `AufgabeCommit` = 0, derselbe Aufruf mit `kd:` → 400 `commits.anwendung-unbekannt`. `jb` (eingeladen) → 403, ohne Sicht 404 byte-gleich zu „unbekannt“. Anwendung mit **nur** Commit-Verweisen entfernen → 409 `anwendung.verwendet`, kein 500 (auch mit Haken zwischen Zählung und Löschen). Zähler: Datenbankaufrufe gleich bei 1, 10, 100, 500 Verweisen.

Vorbereitung für I0123 und I0124 (nicht in dieser Karte gebaut): I0123 baut `POST …/commits/ersetzen` mit Paaren `{alt, neu}` auf dieselbe Tabelle: `UPDATE` der Zeile mit `Nr` unverändert („an den Plätzen der alten“), dieselbe Form und `Deckt`-Regel, dieselbe Reihenfolge der Abweisungen und Sperren; 1–500 Paare, eine Kette (`neu` eines Paares ist `alt` eines anderen) oder ein Tausch sind `400`; Historie `aufgabe.commits-ersetzt` mit Paaren (nie umschreiben). Offen für den architekt von I0123: ob `alt` einen gespeicherten Hash auch als Präfix trifft (Empfehlung: ja, über `Deckt`) und was ein `neu` bewirkt, das schon an der Aufgabe steht (Empfehlung: `400`, nie still zusammenlegen). I0124 baut `DELETE …/commits/{element}` (Element wie bei der Herkunft aus dem rohen Request-Ziel) und den Reiter (Zahl am Reiter aus `commits.length`, Hashes kopieren, Eintragen über denselben `POST`); Artboard D0013 steht noch aus (gestalter).

Betrieb: kein Start, keine Konfiguration. Fehlerpfad: Codes oben, Datenbankfehler 500 mit Protokollzeile ([X00004](Aspekte/X00004-fehlerbehandlung.md)); Protokoll `aufgabe.commits aufgabeId angefragt neu uebersprungen benutzerId` bzw. `aufgabe.abgewiesen grund`, nie Hash oder Kürzel ([X00001](Aspekte/X00001-logging-und-diagnose.md)). Last: ein Aufruf nimmt eine Sperre der Aufgabe und je Anwendung eine Zeilensperre, liest höchstens 500 Zeilen und schreibt mit einer Anweisung; die Schranke je Key bringt I0047.
