---
id: A00146
name: Durchgriff des Superadmin
code: KanbanE.BL/Boards/Rechte
ebene: Komponente
eltern: A00015
repo: kanbanE
status: Geplant
herkunft: code
quellen:
  - Source/KanbanE.BL/Boards/Rechte/RechteRepository.cs
  - Source/KanbanE.BL/Boards/Rechte/Sichtbarkeitsfilter.cs
  - Source/KanbanE.BL/Aufgaben/Bearbeitungsrecht.cs
  - Source/KanbanE.BL/Aufgaben/Nachtragsrecht.cs
  - Source/KanbanE.BL/Benutzer/AngemeldeterBenutzer.cs
  - Source/KanbanE.BL/Benutzer/Instanzrecht.cs
  - Source/KanbanE.BL.Tests/Architektur/ArchitekturTests.cs
verwandt:
  - A00015
  - A00111
domaene: []
---

# Durchgriff des Superadmin

## Verantwortung

Der Baustein hält fest und prüft, dass der Superadmin ohne Rechtezeile jedes aktive Board und jede Aufgabe so sieht und bearbeitet wie ein Administrator, an genau den benannten Stellen von [A00015 Rechte](A00015-rechte.md) und nirgends sonst; entschieden wird weiter dort.

## Schnittstellen

- eingehend (Bestand, I0049, I0051, I0087): das Konto-Merkmal `AngemeldeterBenutzer.IstSuperadmin` (Benutzerzeile, bei jedem Auflösen gelesen, Sitzung und Key gleich) — `RechteRepository.Darf`, `DarfAsync`, `LiesWirksameStufeAsync`, `LiesVorlagenrechtUnterSperreAsync`, `FindeSichtbaresAsync` (Stufe `Administrator` ohne Zeile), `Sichtbarkeitsfilter` (Quelle ohne `BoardRecht`, Prädikat `@IstSuperadmin = 1`), `Bearbeitungsrecht`, `Nachtragsrecht`; Instanzwege nur mit Sitzung (`Instanzrecht`)
- Test (Soll, I0093, [ADR-0091](../ADRs/0091-durchgriff-des-superadmin-ein-konto-merkmal-ohne-rechtezeilen-gilt-fuer-sitzung-und-key-auf-boards-nie-auf-der-instanzverwaltung-der-bestand-erfuellt-das-kriterium-eine-geschlossene-abtastung-und-ein-waechter-halten-es.md)): Abtastung S1 bis S6 — jeder Weg mit Wirkung `board` oder `aufgabe` als Superadmin ohne Zeile mit Sitzung und mit Key (Wegliste und Welt aus A00143 (Wirkung der Schreibwege) im Zweig `karte/89`), Lesewege und Marker aus A00144 (Sichtbarkeit der Lesewege) im Zweig `karte/90`, Kopf `X-KanbanE-Wer`, Rechtezeile für den Superadmin (409 `recht.superadmin`), gelöschte und archivierte Boards; Positivkontrolle: derselbe Lauf als Administrator mit Zeile
- Wächter (Soll): Architekturtest mit der festen Menge der 17 Dateien unter `Boards/` und `Aufgaben/`, die das Merkmal nennen (Stand `main` 3e037113, 28 Zeilen); jede weitere Datei macht ihn rot
- nicht Sache dieses Bausteins: die Entscheidung selbst ([A00015](A00015-rechte.md)), die Zugangsgrenze Sitzung/Key ([A00111](A00111-key-zugang-an-den-datenwegen.md)), die Instanzverwaltung des Superadmin ([A00051](A00051-benutzer-anlegen.md))

## Abhaengigkeiten

- [A00015 Rechte](A00015-rechte.md)
- A00143 Wirkung der Schreibwege (Zweig `karte/89`) und A00144 Sichtbarkeit der Lesewege (Zweig `karte/90`): Wegliste und Welt der Abtastung; als Links erst nach dem Merge, weil die Dateien noch nicht auf `main` liegen

## Entscheidungen

- [ADR-0091: Durchgriff des Superadmin](../ADRs/0091-durchgriff-des-superadmin-ein-konto-merkmal-ohne-rechtezeilen-gilt-fuer-sitzung-und-key-auf-boards-nie-auf-der-instanzverwaltung-der-bestand-erfuellt-das-kriterium-eine-geschlossene-abtastung-und-ein-waechter-halten-es.md) — Akzeptiert, 2026-12-13 (Konto-Merkmal ohne Zeilen; Sitzung und Key auf Boards; geschlossene Abtastung und Wächter statt Umbau; Lesen unprotokolliert, Schreiben in der Historie)

## Offene Fragen

- Bleibt der Durchgriff für den Key des Superadmin? Empfehlung ja (ADR-0091 Frage 1, an den PO).
- Kennzeichnet der Umschalter oder die Board-Kopfzeile den Durchgriff? Empfehlung nein (ADR-0091 Frage 2, an den PO).

## Notizen / Quellen

**Bestand:** Merkmal nur aus der Benutzerzeile (kein Kürzel- und kein Namensvergleich); genau ein Konto (Einrichtung, ADR-0010); keine `BoardRecht`-Zeile für den Superadmin, Vergabe an ihn 409 `recht.superadmin` (`Rechteregel.cs:74`); Übersicht kennzeichnet „über Superadmin“ (`BoarduebersichtRepository.cs:114`, Artboard D0020); PO-Entscheidung 2026-11-28 (#49): Superadmin sieht alles, nie 404 für ein vorhandenes Board.

**Hinweis (Lesefalle):** `FindeSichtbaresAsync` bildet eine fehlende Rechtezeile auf `Administrator` ab (`RechteRepository.LiesBoard`); das stimmt nur, weil allein der Superadmin ohne Zeile durch die Sichtbarkeit kommt. `AufgabeAnlegen` liest `board.Recht` unmittelbar. Ändert jemand die Sichtbarkeit (etwa eine zweite Rolle ohne Zeile), ist diese Abbildung die erste Stelle, die falsch wird; die Abtastung S1 deckt sie.

**Erster Test (Acceptance, echtes Programm, eigene Test-Datenbank):** Welt „Personal“ nur für `mi`; `sa` sucht im Umschalter „Personal“, wählt es, legt „Probe“ an ⇒ Karte in der ersten Spalte, Ereignis nennt `sa`; `jb` bekommt 404. Ersetzte Provider: keine.

**Betrieb:** kein neuer Container, keine Konfiguration; der Wächter ist der Fehlerpfad (rot im Gate). **Body-Grenze:** nicht anwendbar — kein neuer Weg.
