---
id: A00122
name: Nachtragen
code: KanbanE.BL/Ereignisse/Nachtragen
ebene: Komponente
eltern: A00026
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Ereignisse/Nachtragen/
  - Source/KanbanE.BL/Ereignisse/EreignisRepository.cs
  - Source/KanbanE.BL/Aufgaben/AufgabeAnlegen.cs
  - Source/KanbanE.BL/Boards/Bewegen/KarteBewegen.cs
  - Source/KanbanE.BL/Aufgaben/Kommentare/Kommentieren.cs
verwandt:
  - A00015
  - A00031
  - A00055
  - A00081
  - A00120
domaene:
  - D00017
  - D00015
---

# Nachtragen

## Verantwortung

Die Komponente liest den Wunsch `zeitpunkt` einer schreibenden Anfrage, entscheidet nach Recht, Uhr und Verlauf, ob und mit welchem fachlichen Zeitpunkt die Historie schreibt, und kennzeichnet die Zeile als nachgetragen; sie schreibt selbst nie in eine Tabelle.

## Schnittstellen

- eingehend: `Nachtragswunsch.Lies(JsonElement? feld)` → `kein Wunsch` (Feld fehlt oder `null`) | `Wunsch(UTC-Zeitpunkt)` | `zeitpunkt.ungueltig` (RFC 3339 mit Versatz, feste Formate mit `T` und `Z`/Versatz, 0–7 Nachkommastellen; streng: kleines `t`/`z`, Leerzeichen statt `T`, doppelter Schlüssel und Schreibvarianten des Namens sind ungültig, der Leser erkennt Doppelte selbst, weil `Jsonkoerper.LiesObjekt` sie zulässt; `null` nur an Anlegen und Bewegen „kein Wunsch“, an anderen Wegen 400 `anfrage.ungueltig`; [ADR-0074](../ADRs/0074-nachtragen-feld-zeitpunkt-im-koerper-von-anlegen-und-bewegen-nur-administrator-monoton-je-aufgabe-und-board-zukunft-mit-60-s-toleranz.md) Festlegung 3)
- eingehend: `Nachtragsentscheidung.Treffe(wunsch, geschriebenAm, darfAdministrieren)` → `Zeitangabe(Zeitpunkt, GeschriebenAm, Nachgetragen)` | `OhneRecht` (403 `zeitpunkt.recht-fehlt`) | `Zukunft` (über +60 s) | `ZuFrueh` (vor 2000-01-01Z); rein, ohne Datenbank und Uhr — beides kommt als Wert
- eingehend: `Verlaufsgrenze.PruefeAsync(tx, aufgabe, board, zeitpunkt)` → ok | `VorVerlauf` (409 `zeitpunkt.vor-verlauf`): der größte `Zeitpunkt` der `Spaltenwechsel` von Aufgabe und Board, in der Transaktion des Bewegens unter der Boardsperre gelesen; entfällt beim Anlegen (neue Aufgabe)
- ausgehend: nur Werte an `AufgabeAnlegen` ([A00031](A00031-aufgaben.md)), `KarteBewegen` ([A00055](A00055-karte-bewegen.md)) und — Soll, [ADR-0080](../ADRs/0080-kommentar-nachtragen-das-feld-zeitpunkt-am-kommentarweg-recht-an-jedem-sichtbaren-board-der-aufgabe-nicht-vor-der-anlage-der-aufgabe-eingangsreihenfolge-bleibt-migration-mit-zurueckgelegtem-trigger.md) (I0241) — `Kommentieren` (`Aufgaben/Kommentare`); die ersten zwei reichen `Zeitangabe` an `EreignisRepository` ([A00026](A00026-ereignisse.md)), `Kommentieren` an `KommentarRepository` (`dbo.AufgabeKommentar`); beide schreiben `Zeitpunkt`, `GeschriebenAm` und `Nachgetragen`
- ausgehend: die Recht-Frage beantwortet der Aufrufer mit `RechteRepository.Darf(benutzer, board, Boardstufe.Administrator)` ([A00015](A00015-rechte.md)); die Komponente liest keine Rechte
- **Soll Kommentarweg** (ADR-0080): Recht = Administrator auf mindestens einem sichtbaren Board der Aufgabe oder Superadmin (der Weg hat kein Board der Aktion; `SichtbarerPlatz.Administrierbar`); Zeitgrenze statt Verlaufsgrenze: nicht vor `aufgabe.angelegt` der Aufgabe (409 `zeitpunkt.vor-verlauf`), keine Monotonie gegen frühere Kommentare; Reihenfolge Form → Textregel → Sicht → Bearbeitungsrecht → Nachtragsrecht → Zeitinhalt → Zeitgrenze; die Abbildung `Nachtragsergebnis` → Abweisung steht an einer Stelle für alle drei Aufrufer
- Reihenfolge der Prüfungen am Weg (Bestand: Form vor Sicht, ADR-0073 Szenario 5): Form (400, ungültiger Wert für jeden, auch `ab` ohne Sicht) → Sicht (404, auch `ab` mit gültigem Wert) → Bearbeitungsrecht (403) → **Nachtragsrecht (403)** → Zeitinhalt (400) → Zustand und Verlaufsgrenze (404/409); ein Nichtadministrator erfährt nichts über Uhr, Grenzen oder Verlauf

## Abhaengigkeiten

- [A00026 Ereignisse](A00026-ereignisse.md) (Eltern; Schreiber der Historie)
- [A00015 Rechte](A00015-rechte.md) (nur als Wert `darfAdministrieren`)
- [A00031 Aufgaben](A00031-aufgaben.md), [A00055 Karte bewegen](A00055-karte-bewegen.md) (Aufrufer; je ein Weg, in I0041 genau diese zwei), `Aufgaben/Kommentare/Kommentieren` (dritter Aufrufer, I0241, ADR-0080)
- `TimeProvider` des Aufrufers (Schreibzeit), nie eine Zeit der Anfrage

## Entscheidungen

- [ADR-0074: Nachtragen mit frühem Zeitpunkt](../ADRs/0074-nachtragen-feld-zeitpunkt-im-koerper-von-anlegen-und-bewegen-nur-administrator-monoton-je-aufgabe-und-board-zukunft-mit-60-s-toleranz.md) — Akzeptiert, 2026-12-11 (I0041)
- [ADR-0080: Kommentar nachtragen](../ADRs/0080-kommentar-nachtragen-das-feld-zeitpunkt-am-kommentarweg-recht-an-jedem-sichtbaren-board-der-aufgabe-nicht-vor-der-anlage-der-aufgabe-eingangsreihenfolge-bleibt-migration-mit-zurueckgelegtem-trigger.md) — Akzeptiert, 2026-12-11 (I0241; Fragen 1–3 an den PO gelten nach Empfehlung)
- [ADR-0014](../ADRs/0014-historie-als-anhaengende-ereignisse-neben-dem-zustand.md) — Festlegungen 3, 6, 10

## Offene Fragen

- PO-Fragen 1–3 aus ADR-0074 sind beantwortet (`AI-Team/po-entscheidungen.md`, #41 I0041 (1)–(3)): Kommentieren ja, als eigene Interaction I0241 (dritter Aufrufer, ADR-0080); Archivieren und weitere Feldänderungen nein.
- ADR-0080 (I0241), an den PO, Empfehlung gilt bis zur Antwort: (1) Kommentar nicht vor der Anlage der Aufgabe — ja; (2) Recht an irgendeinem sichtbaren Board der Aufgabe — ja; (3) Marke „nachgetragen“ in der Oberfläche heute — ja, eigenes Feature.

## Notizen / Quellen

**Ist** (main 267e4f2e): kein Nachtragen; beide Zeitspalten, `Nachgetragen` und der `CHECK (Zeitpunkt <= GeschriebenAm)` bestehen in `AufgabeEreignis`, `Spaltenwechsel`, `BoardEreignis` und `BenutzerEreignis` (Migrationen 0003, 0006, 0008); `EreignisRepository` schreibt `@Jetzt` in beide und `0`; `Bewegungsform` und `Aufgabenendpunkt.LiesAnfrage` ignorieren unbekannte Felder still. **Soll**: Wunsch → Entscheidung → Zeile, ohne Migration; zwei Wege; `GeschriebenesEreignis` trägt zusätzlich `GeschriebenAm` (der Strom meldet die Schreibzeit in `zeit`).

**Wirkung außerhalb**: Berichte und Verlauf lesen den fachlichen `Zeitpunkt` (ADR-0014), zeigen daneben `geschriebenAm`, `nachgetragen`, Benutzer und Person; `Aufgabe.AngelegtAm` bleibt Schreibzeit. Nummern und Platz folgen der Schreibfolge, `Nr` auch. Die Oberfläche sendet das Feld nie.

**Erster Test** (Eingabe → Ausgabe, ersetzte Provider): Einheitstest `Nachtragsentscheidung` mit gestellter Uhr `T` — `T+61 s` Zukunft, `T+60 s` auf `T` gesetzt und `Nachgetragen 0`, `T−1 s` `Nachgetragen 1`, `1999-12-31T23:59:59Z` zu früh, ohne Recht `OhneRecht` für jeden Wert; Integrationstest gegen SQL Server: Administrator legt mit `2026-03-01T09:00:00+01:00` an → `aufgabe.angelegt` und Zugang mit `Zeitpunkt 2026-03-01T08:00:00Z`, `GeschriebenAm` = Uhr, `Nachgetragen 1`; Bewegen vor dem Zugang → 409 ohne Zeile. **Betrieb**: kein Start- oder Gesundheitsschritt, keine Konfiguration (die Untergrenze ist eine Konstante, die Toleranz 60 s ebenso); Fehlerpfad: Datenbank nicht erreichbar ⇒ 503 wie jeder Schreibweg; Protokollzeile `aufgabe.nachgetragen` ohne Zeitwert.

**Soll I0241** (Stand main 5c17af60, nicht gebaut): `dbo.AufgabeKommentar` trägt nur `Zeitpunkt` (bisher die Schreibzeit); Migration 0038 ergänzt `GeschriebenAm`, `Nachgetragen` und `CHECK (Zeitpunkt <= GeschriebenAm)`, füllt Altzeilen mit `GeschriebenAm = Zeitpunkt`, `Nachgetragen 0` und legt den Trigger `INSTEAD OF UPDATE` wieder zurück (Probe gegen eine Wegwerf-Datenbank, ADR-0080 „Erprobt durch“). Der Leser des Kommentarwegs nimmt zusätzlich das Feld `zeitpunkt` hinter der Tür `LiesObjektMitNachtrag`; die Ausnahmeliste der Wege mit Zeitpunkt (Allquantor) wird eine Konstante mit drei Wegen. Lesereihenfolge bleibt `Id`. **Erster Test** (Eingabe → Ausgabe, ersetzte Provider): Integrationstest `Kommentieren` gegen SQL Server mit gestellter Uhr `T` — Administratorin auf einem von zwei Boards der Aufgabe, Körper `{"text":"x","zeitpunkt":"2026-03-01T09:00:00+01:00"}` → Zeile mit `Zeitpunkt 2026-03-01T08:00:00Z`, `GeschriebenAm T`, `Nachgetragen 1`, Benutzer und Person der Handelnden; Bearbeiter derselben Aufgabe → 403 `zeitpunkt.recht-fehlt` ohne Zeile; `zeitpunkt` vor `aufgabe.angelegt` → 409. **Betrieb**: keine Konfiguration; Fehlerpfad Datenbank → 503 wie jeder Schreibweg; Protokollzeile `kommentar.angehaengt … nachgetragen=1` ohne Zeitwert; Migration einmalig, bricht sie ab, steht der Ausgangsstand.
