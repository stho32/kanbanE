---
id: D00041
name: Kürzel
status: Aktiv
sprache: de
verwandt: [D00008, D00014, D00040, D00042, D00055, D00056, D00057]
gebiet: Zugang und Rechte
code: [Kuerzel, dbo.Person.Kuerzel, Kuerzelregel, KanbanE.BL.Personen.Kuerzelwechsel, Kuerzelwechselregel, KuerzelAendern]
---

# Kürzel

## Definition

Das Kürzel ist die kurze, instanzweit eindeutige Kennung einer Person, unabhängig davon, ob sie Mensch oder Agent ist. Nur der Superadmin mit Sitzung darf es ändern, und erst nachdem er die Folgenwarnung gesehen und den Wechsel ausdrücklich bestätigt hat. Ein einmal vergebenes Kürzel wird nie wieder frei, auch nicht für dieselbe Person.

## ELI14

Eine Person kann von `jb` zu `jbx` wechseln und behält ihre Aufgaben, aber `jb` darf danach niemand mehr verwenden, um die Person auszuwählen.

## Bestandteile

- 1 bis 8 Zeichen aus `a–z` und `0–9`
- aktueller Wert: `Kuerzel` an `dbo.Person`; in der API `kuerzel`

## Beziehungen

- gehört zu genau einer [Person](D00040-person.md), nicht zum [Benutzer](D00042-benutzer.md)
- ist unabhängig vom [Anmeldenamen](D00014-anmeldename.md), auch wenn beide denselben Text haben
- Beim Wechsel entscheidet der [Superadmin](D00008-superadmin.md) nach der [Folgenwarnung](D00055-folgenwarnung.md); der bisherige Wert wird zum [abgelösten Kürzel](D00056-abgeloestes-kuerzel.md).

## Wechselwirkungen

- Die Oberfläche und die API lösen das aktuelle Kürzel zur Person auf; bei der Auflösung wird binär und ohne Auffüllen verglichen. Eine [Erwähnung](D00057-erwaehnung.md) wie `@jb` im Freitext ist kein solcher Verweis.
- Datenbankverweise verwenden Primärschlüssel statt Kürzel, etwa `Person.Id` für Zuständigkeiten und Registerzuordnungen. Neue Ereignisse verweisen ebenfalls per Id; alte Ereignisse bleiben unverändert.
- Stilllegen oder Löschen des zugehörigen Benutzers gibt das Kürzel nicht frei. Das personengebundene Kürzelregister sichert die Nichtwiedervergabe auch nach einem Wechsel.

## Vorkommen in Anforderungen

- [R00012 Benutzer anlegen](../../Anforderungen/R00012-benutzer-anlegen.md)
- [R00044 Verweise per Primärschlüssel](../../Anforderungen/R00044-verweise-per-primaerschluessel.md)
- [R00052 Kürzel ändern mit Folgenwarnung](../../Anforderungen/R00052-kuerzel-aendern-mit-folgenwarnung.md)

## Notizen / Quellen

- Abgrenzung: Hier geht es um das Kürzel einer Person, nicht um ein Anwendungskürzel aus dem Anwendungsregister (z. B. `kd` in `kd:I0007`) und nicht um den Namen zur Anzeige.
- Bestätigt: [Q03 Betreiberantwort F07](../Vorgaenger/kanband/offene-fragen.md) (Form, Eindeutigkeit und Trennung vom Anmeldenamen); [Q01 Auftrag](../Auftrag/kanbanE-auftrag.md), „Personen“ und „Benutzer löschen“ (Person bleibt erhalten).
- Bestätigt: R00052, „Funktionale Anforderungen“, K1–K6; [PO #202](../../AI-Team/po-entscheidungen.md), 2026-12-03, Zeilen 161–164. R00044, „Funktionale Anforderungen“, legt die Verweise per Primärschlüssel fest.
- Nicht verwenden: „unveränderliches Kürzel“ oder „Kürzel nicht änderbar“ — die frühere Regel aus ADR-0020 und PO #94 ist insoweit überholt.
- Beobachtet: `Kuerzelwechsel` ist der Namensraum bzw. Themenordner, nicht die in R00052 entworfene Klasse. Die Prüfung heißt `Kuerzelwechselregel`, der Interactor `KuerzelAendern`.
- Oberfläche (de): „Kürzel“, „Kürzel ändern“, „Neues Kürzel“ und im Benutzerverlauf z. B. „Kürzel geändert: jb → jbx“. Hinweis beim Anlegen: „Kürzel später nur mit Folgen änderbar; ein früheres Kürzel wird nie wieder frei.“ (PO #202; Artboards D0015 und D0004).
