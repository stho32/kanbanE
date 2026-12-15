---
id: A00154
name: Aufgabe Reservierung
code: KanbanE.BL/Aufgaben/Reservierung
ebene: Komponente
eltern: A00031
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Aufgaben/Reservierung/
  - Source/KanbanE.Web/Aufgaben/
verwandt:
  - A00026
  - A00080
  - A00098
  - A00111
  - A00120
  - A00143
  - A00144
  - A00146
  - A00147
  - A00166
  - A00177
  - A00178
domaene:
  - D00018
---

# Aufgabe Reservierung

## Verantwortung

Der Baustein hält je Aufgabe höchstens ein Schloss für eine Instanz, entscheidet den Wettlauf zweier Instanzen in der Datenbank und löst es durch die eigene Instanz oder einen Menschen; er sperrt nichts außer Reservieren (und „Ziehen“).

## Schnittstellen

- Datenhoheit: der Baustein ist der einzige Schreiber von `dbo.AufgabeReservierung (AufgabeId, BenutzerId, PersonId, Instanz, Beginn)`; Lesen und Filter greifen nur lesend zu.
- eingehend (rein): `Instanzkennung.Lies(StringValues)` → `KeinKopf | Kennung | Ungueltig` (`^[A-Za-z0-9._-]{1,64}$`, einmal, ordinal); `Reservierungsfrist.Gilt(beginn, jetzt)` (24 h, lebend ⇔ `jetzt − beginn < 24 h`); `Reservierungsentscheidung` (wer darf lösen: `Halter` gleich oder Person der Art `Mensch`)
- eingehend (Interactor): `AufgabeReservieren.AusfuehrenAsync(AngemeldeterBenutzer, Aufgabenkennung, Instanzkennung?, ct)` → `Reserviert(Reservierungsangabe, Art: Neu|Verlaengert|Uebernommen) | Vergeben | InstanzFehlt | NichtGefunden | OhneBearbeitungsrecht` aus `POST /api/aufgaben/{guid}/reservierung` (dünner Adapter `Aufgabenreservierungsendpunkt`, `.AuchMitKey()`, `.Wirkung(Wirkungen.AufgabeBearbeiten)`, ohne Körper über `Leerkoerper`); `AufgabeFreigeben.AusfuehrenAsync(AngemeldeterBenutzer, Aufgabenkennung, Instanzkennung?, ct)` → `Freigegeben | OhneSchloss | Vergeben | NichtGefunden | OhneBearbeitungsrecht` aus `DELETE` am selben Pfad. Codes: `200` (Angabe `person {kuerzel, name}`, `instanz`, `beginn`, `laeuftAb`) bzw. `204`; `400 aufgabe.ungueltig | anfrage.ungueltig | instanz.ungueltig | instanz.fehlt`, `403 recht.fehlt`, `404 aufgabe.nicht-gefunden`, `408`, `409 reservierung.vergeben`, `413 anfrage.zu-gross`
- eingehend (Ressourcenzugriff, auch für „Ziehen“ #38 und die Archivierung I0111): `Reservierungsablage.VersucheAsync(tx, aufgabeId, halter, personId, jetzt)` → `Neu | Verlaengert | Uebernommen | Vergeben(Halter)`; `LoeseAsync(tx, aufgabeId)` für I0111 (löscht ohne Historienzeile des Bausteins, die Archivierung schreibt ihre eigene)
- ausgehend: `dbo.AufgabeReservierung` über [A00005 Datenzugriff](A00005-datenzugriff.md), eigenes Repository `AufgabeReservierungRepository` im Topic; `PlatzRepository.LiesSichtbareDerAufgabeAsync` und `Bearbeitungsrecht` über [A00015 Rechte](A00015-rechte.md); `Person.Art` der handelnden Person (eine kleine Lesefrage an das Topic Personen, nie die Tabelle der Kopfauflösung); `TimeProvider`
- ausgehend: Historienzeilen `aufgabe.reserviert` (neu, übernommen) und `aufgabe.freigegeben` (lebendes Schloss gelöst) über `EreignisRepository` (Werte `instanz`, `personId`, nie ein Kürzel), nach dem Commit je Board einmal `aufgabe.geaendert` an [A00080](A00080-ereignisverteiler.md); Verlängern und Freigeben ohne Schloss schreiben nichts
- Lesen (Leser, kein Schreiber): [A00098](A00098-aufgabe-lesen.md) liefert `reservierung` (`null` bei abgelaufener Zeile) über `LEFT JOIN` im Kopf-Lesen, `AufgabeLesen` bekommt `TimeProvider`; der Filter `reserviert=ja|nein` (F0114, ADR-0097 Nr. 7) nimmt das SQL-Fragment `Reservierungssicht.Lebend` mit `@Jetzt` aus demselben Baustein
- Kein Versionssprung, kein `GeaendertAm` an der Aufgabe (ADR-0048 Festlegung 4)
- Soll (I0074, [ADR-0119](../ADRs/0119-reservierungen-sehen-und-freigeben-schloss-an-der-karte-aus-demselben-lesen-liste-je-board-als-eigener-leseweg-freigeben-nur-bedingt-auf-die-gesehene-reservierung.md)): `DELETE …/reservierung` nimmt den optionalen Abfrageparameter `beginn` (die gesehene Reservierung): lebende Zeile mit anderem Beginn ⇒ `409 reservierung.geaendert`, nichts geschrieben; fehlerhafter Wert `400 beginn.ungueltig`; ohne Parameter unverändert. Das Lesen je Board (Liste und Schloss an der Karte) liegt in [A00177](A00177-board-reservierungen.md), die Anzeige in [A00178](A00178-reservierungen-in-der-oberflaeche.md)

## Abhaengigkeiten

- [A00031 Aufgaben](A00031-aufgaben.md) (Eltern), [A00005 Datenzugriff](A00005-datenzugriff.md), [A00015 Rechte](A00015-rechte.md), [A00026 Ereignisse](A00026-ereignisse.md), [A00080 Ereignisverteiler](A00080-ereignisverteiler.md), [A00052 Personen](A00052-personen.md) (Art der Person), [A00120 Handelnde Person](A00120-handelnde-person.md) (Person der Handlung), [A00098 Aufgabe lesen](A00098-aufgabe-lesen.md) (Anzeige)
- Nutzer (geplant): „Nächste Karte ziehen“ (I0038, [A00166](A00166-aufgabe-ziehen.md), [ADR-0110](../ADRs/0110-naechste-karte-ziehen-board-sperre-zuerst-lock-freier-vorfilter-versuch-je-kandidat-aus-adr-0099-zustaendig-ist-der-aufrufer-204-wenn-nichts-frei-ist-ein-weg-im-topic-aufgaben.md): ruft `VersucheAsync` je Kandidat unter der Boardsperre und `LiesBildAsync`; die Zeile bleibt allein von diesem Baustein beschrieben), Filter Reservierung (F0114 in I0035), Reservierungen sehen und freigeben (I0074: [A00177](A00177-board-reservierungen.md), [A00178](A00178-reservierungen-in-der-oberflaeche.md)), Archivieren (I0111)

## Entscheidungen

- [ADR-0119: Reservierungen sehen und freigeben](../ADRs/0119-reservierungen-sehen-und-freigeben-schloss-an-der-karte-aus-demselben-lesen-liste-je-board-als-eigener-leseweg-freigeben-nur-bedingt-auf-die-gesehene-reservierung.md) — Akzeptiert, 2026-12-15 (Anzeige, Liste je Board, bedingtes Freigeben)
- [ADR-0099: Reservieren und freigeben](../ADRs/0099-reservieren-und-freigeben-eigene-tabelle-je-aufgabe-besitzer-ist-benutzer-und-instanz-ein-bedingtes-update-mit-insert-entscheidet-den-wettlauf-frist-24-stunden-kooperatives-schloss-ohne-versionssprung.md) — Akzeptiert, 2026-12-14 (Fragen an den PO mit Empfehlung)
- [ADR-0049: Verweise per Primärschlüssel](../ADRs/0049-verweise-per-primaerschluessel-zustaendige-per-person-id-anwendung-mit-surrogat-id-ereignisse-neu-per-id-altform-bleibt-schemaregel-als-architekturtest.md) — Akzeptiert, 2026-12-02 (Person und Benutzer per Id)
- [ADR-0072: Als Agent handeln](../ADRs/0072-als-agent-handeln-wer-kopf-nur-mit-key-in-der-anmeldepflicht-aufgeloest-kuerzel-exakt-eigene-person-oder-jeder-agent-fuenf-eigene-fehlercodes-handelnde-person-neben-dem-benutzer-historie-nennt-beides.md) — Akzeptiert, 2026-12-11 (handelnde Person, „Mensch“)

## Offene Fragen

- Freigeben fremder Reservierungen: jeder Mensch mit `bearbeiten` (Empfehlung) oder nur Administratoren? Besitz je (Benutzer, Kennung) (Empfehlung) oder Kennung allein? Freigeben ohne Schloss `204` (Empfehlung) oder `404`? Entscheidet der product-owner (ADR-0099, Fragen 1–3); bis zur Antwort gilt die Empfehlung.
- Obergrenze der lebenden Reservierungen je Benutzer: bewusst keine (ADR-0099, Pre-Mortem 5); Früh-Indikator beobachten.

## Notizen / Quellen

**Ist** (main 7aaac5b2): kein Baustein liest `X-KanbanE-Instanz`, es gibt weder Tabelle noch Weg; `AufgabeLesen` hat keine Uhr. **Soll**: eine Migration, ein Baustein mit zwei Interactors und einer Ablage, zwei Wege, eine Leseänderung (Konstruktor, `LEFT JOIN`, Antwortfeld), zwei Historienarten, zwei Zeilen in der Wegliste (Wirkung `aufgabe`, Stufe `bearbeiten`).

Datenhoheit: `Aufgabe` gehört A00031, `Person` A00052, `Benutzer` A00021; die Reservierung liest sie, schreibt sie nie. **Invarianten**: (1) höchstens eine Zeile je Aufgabe (Primärschlüssel); (2) eine lebende Zeile ändert nur ihr Besitzer (Benutzer und Kennung) oder die Freigabe durch einen Menschen; (3) „jetzt“ kommt nur aus `TimeProvider` und steht als `@Jetzt` im SQL (Architekturtest); (4) eine abgelaufene Zeile ist für Lesen, Filter und Versuch frei, nie sichtbar; (5) die Kennung verweist auf nichts, nur auf sich; Person und Benutzer per Id; (6) kein anderer Baustein schreibt die Tabelle (Architekturtest).

**Reihenfolge der Abweisungen** (Festlegung 5 der ADR): 401 → Kennung → Körper → Form des Kopfes, wenn er da ist (400) → Transaktion: sichtbar (404) → Recht (403) → Kopf fehlt (400, nur Reservieren) → Versuch. Der Kopf-fehlt-Fehler steht hinter Sicht und Recht, damit der Allquantor-Test des Eingeladenen und der Sichtbarkeitstest ohne Kopf 403 bzw. 404 sehen.

**Erster Test** (Integration gegen SQL Server, `GestellteUhr`, Verteiler ersetzt, Benutzer `st` mit Key und Wer `entw`, Benutzer `mi` (Mensch, `bearbeiten`), `jb` (eingeladen), Aufgabe #1): (1) `st` mit `lauf-7` reserviert → `Neu`, eine Zeile mit `BenutzerId` von `st`, Person `entw`, Kennung `lauf-7`, `Beginn` = Uhr; eine Historienzeile `aufgabe.reserviert`, eine Meldung nach dem Commit; Lesen der Aufgabe zeigt `reservierung` mit Person `entw`, Kennung, `beginn`, `laeuftAb` = `beginn + 24 h`; (2) dasselbe mit `lauf-8` (anderer Key, anderer Benutzer `tk`) → `Vergeben`, 409, Zeile, Historie und Meldungen +0; (3) `st` mit `lauf-7` und Wer `reviewer` noch einmal → `Verlaengert`, `Beginn` neu, Person `reviewer`, Historie und Meldungen +0; (4) Uhr + 24 h − 1 Tick: Lesen zeigt das Schloss, `lauf-8` bekommt 409; Uhr + 24 h: Lesen zeigt `null`, byte-gleich zu einer nie reservierten Aufgabe, `lauf-8` → `Uebernommen`, eine Zeile, Historienzeile mit `AlterWert`; (5) `lauf-9` (Agent) löst `lauf-8` → 409, Zeile unverändert; `mi` → `Freigegeben`, Zeile weg, Historienzeile `aufgabe.freigegeben`, Meldung; ein zweites Lösen → `OhneSchloss`, 204, +0; (6) `jb` auf beiden Wegen mit Sitzung und Key → 403, ohne Kopf; wer die Aufgabe nicht sieht → 404 byte-gleich zu „gibt es nicht“, ohne Kopf; (7) Haken zwischen Versuch (a) und (b): ein zweiter Aufruf läuft in der Lücke durch → genau einer `Neu`, der andere `Vergeben`, eine Zeile. Ersetzte Provider: Uhr, Verteiler. Ebene: Integration gegen den Interactor (Zustand, Frist, Haken), ein Akzeptanztest über das echte Programm für Kopf, Statuscodes und Rechte (die 24 h über die Verschiebung von `Beginn` in der Test-Datenbank, kein Uhrschalter im Programm), kein Browser (die Anzeige ist I0074).

Betrieb: kein Start, keine Konfiguration; die Migration (eine Tabelle, drei Fremdschlüssel, eine Prüfbedingung) läuft beim Start, idempotent. Fehlerpfad: Codes oben, Datenbankfehler 500 mit Protokollzeile ([X00004](Aspekte/X00004-fehlerbehandlung.md)); Protokoll `aufgabe.reserviert aufgabeId benutzerId ergebnis instanzLaenge`, `aufgabe.freigegeben …`, `aufgabe.abgewiesen grund`, nie die Kennung im Wortlaut ([X00001](Aspekte/X00001-logging-und-diagnose.md)). Last: ein Aufruf nimmt keine Aufgabenzeile in die Sperre, höchstens zwei Anweisungen im Versuch, eine Zeilensperre auf der Reservierungszeile. Body-Grenze: kein Körper, `Leerkoerper` 16 KiB vor dem Puffern, `413 anfrage.zu-gross`; Grenzprobe fürs Gate `Content-Length: 16385` und chunked mit 1 MiB, je Weg.

Angriffsmatrix: nötig (Label `sicherheit`, security-reviewer vor dem Bau): neue Schreibwege mit Kopfeingabe, Sichtbarkeits- und Rechtegrenze, Wettlauf, Eingabe im Protokoll.

Vorbereitung für die Nachbarn (nicht in dieser Karte gebaut): I0038 ruft `VersucheAsync` je Kandidat und liest die Spalte mit `READPAST`; F0114 nimmt `Reservierungssicht.Lebend`; I0074 zeigt Schloss und Liste und braucht ein Artboard (D0007 kennt das Schloss nicht), die Liste je Board liest den Baustein über eine eigene Leseoperation (Index erst nach Messung); I0111 ruft `LoeseAsync` in seiner Transaktion.
